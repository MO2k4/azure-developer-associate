# Cheat Sheet - AKS Monitoring

## Container Insights - Key Commands

```bash
# Enable Container Insights on a new cluster
az aks create --resource-group myRG --name myAKS \
  --node-count 3 --enable-addons monitoring \
  --workspace-resource-id <workspace-id>

# Enable on an existing cluster
az aks enable-addons --resource-group myRG --name myAKS \
  --addons monitoring --workspace-resource-id <workspace-id>

# Disable Container Insights
az aks disable-addons --resource-group myRG --name myAKS --addons monitoring

# Verify the agent is running (look for omsagent DaemonSet)
kubectl get daemonset -n kube-system | grep ama
kubectl get pods -n kube-system | grep ama
```

## Prometheus Metrics - Key Commands

```bash
# Enable managed Prometheus metrics
az aks update --resource-group myRG --name myAKS \
  --enable-azure-monitor-metrics \
  --azure-monitor-workspace-resource-id <workspace-id>

# Disable Prometheus metrics
az aks update --resource-group myRG --name myAKS \
  --disable-azure-monitor-metrics
```

## Diagnostic Settings - Key Commands

```bash
# Get AKS resource ID
AKS_ID=$(az aks show --resource-group myRG --name myAKS --query id -o tsv)

# Create diagnostic settings (send control plane logs to Log Analytics)
az monitor diagnostic-settings create \
  --name aks-diag \
  --resource $AKS_ID \
  --workspace <workspace-id> \
  --logs '[
    {"category": "kube-apiserver", "enabled": true},
    {"category": "kube-audit-admin", "enabled": true},
    {"category": "kube-controller-manager", "enabled": true},
    {"category": "kube-scheduler", "enabled": true},
    {"category": "cluster-autoscaler", "enabled": true}
  ]'

# List diagnostic settings
az monitor diagnostic-settings list --resource $AKS_ID

# Delete diagnostic settings
az monitor diagnostic-settings delete --name aks-diag --resource $AKS_ID
```

## kubectl Monitoring Commands

```bash
# View pod resource usage (requires metrics-server)
kubectl top pods
kubectl top pods --all-namespaces
kubectl top pods -n <namespace>

# View node resource usage
kubectl top nodes

# View events (scheduling, pulling, errors)
kubectl get events --sort-by='.lastTimestamp'
kubectl get events -n <namespace> --sort-by='.lastTimestamp'

# View pod logs
kubectl logs <pod-name>
kubectl logs <pod-name> --follow
kubectl logs <pod-name> -c <container-name>
kubectl logs <pod-name> --previous  # logs from crashed container

# View pod details (events, conditions)
kubectl describe pod <pod-name>

# View node conditions
kubectl describe node <node-name>
```

## Log Analytics (KQL) - Quick Queries

```bash
# Open Log Analytics from Azure CLI
az monitor log-analytics workspace show \
  --resource-group myRG --workspace-name myWorkspace --query customerId -o tsv
```

```kusto
// Pods not running
KubePodInventory | where PodStatus != "Running" | take 20

// Container restarts
KubePodInventory | where ContainerRestartCount > 0
| summarize max(ContainerRestartCount) by Name, Namespace

// OOMKilled events
KubeEvents | where Reason == "OOMKilling" | take 20

// Application errors in logs
ContainerLogV2 | where LogMessage contains "error" | take 50

// Node CPU usage over time
InsightsMetrics | where Name == "node_cpu_usage_percentage"
| summarize avg(Val) by bin(TimeGenerated, 5m), Tags | render timechart

// Failed pod scheduling
KubeEvents | where Reason == "FailedScheduling" | take 20

// Image pull errors
KubeEvents | where Reason == "Failed" and Message contains "pull"
| take 20
```

---

## Important Defaults

### Container Insights Defaults

| Setting | Default |
|---------|---------|
| Agent deployment | DaemonSet (one per node) |
| Data destination | Log Analytics workspace |
| Log collection | stdout + stderr from all containers |
| Metrics interval | 60 seconds |
| Log retention | Workspace retention setting (30 days default) |

### Diagnostic Settings Defaults

| Setting | Default |
|---------|---------|
| Control plane logs | NOT collected (must enable) |
| kube-audit | Disabled (verbose, expensive) |
| Retention | Based on destination (Log Analytics or Storage) |

---

## Common Exam Gotchas and Tips

### Container Insights Gotchas

1. **Container Insights requires a Log Analytics workspace.** If not specified, a default one is created.
2. **Agent runs as a DaemonSet** -- one pod per node. If you see `ama-logs-*` pods in `kube-system`, Container Insights is enabled.
3. **ContainerLogV2 is the current table** for container logs. Older documentation may reference `ContainerLog` (deprecated).
4. **Container Insights data is queried with KQL** (Kusto Query Language), not PromQL.

### Prometheus vs Container Insights

5. **Prometheus metrics go to Azure Monitor workspace** (not Log Analytics). Query with PromQL.
6. **Container Insights goes to Log Analytics workspace.** Query with KQL.
7. **Use Grafana for Prometheus visualization.** Use Azure Workbooks for Container Insights.
8. **You can enable both** on the same cluster for comprehensive monitoring.

### Diagnostic Settings Gotchas

9. **Control plane logs are NOT collected by default.** You must explicitly create diagnostic settings.
10. **`kube-audit` is very verbose** and can be expensive. Prefer `kube-audit-admin` for reduced volume.
11. **`cluster-autoscaler` logs** are essential for debugging node scaling issues.
12. **Diagnostic settings can send to** Log Analytics, Storage Account, Event Hubs, or partner solutions.

### Alerting Gotchas

13. **Log alerts query Log Analytics** tables. Metric alerts query Azure Monitor metrics. Different alert types for different data.
14. **Recommended alerts** provide pre-configured rules for common AKS issues (OOM, failed pods, node not ready).
15. **Action groups** define notification targets (email, SMS, webhook, Logic App, Azure Function).

---

## Monitoring Stack Comparison

| Component | Data Store | Query Language | Visualization |
|-----------|-----------|----------------|---------------|
| Container Insights | Log Analytics | KQL | Azure Portal, Workbooks |
| Managed Prometheus | Azure Monitor workspace | PromQL | Azure Managed Grafana |
| Diagnostic Settings | Log Analytics / Storage | KQL | Azure Portal |
| kubectl | N/A (live) | N/A | Terminal |

## Key Log Analytics Tables

| Table | Data |
|-------|------|
| `ContainerLogV2` | Container stdout/stderr |
| `KubePodInventory` | Pod metadata and status |
| `KubeNodeInventory` | Node metadata and status |
| `KubeEvents` | Kubernetes events |
| `Perf` | Performance counters |
| `InsightsMetrics` | Prometheus-style metrics |
| `AzureDiagnostics` | Control plane logs |

## Diagnostic Log Categories

| Category | Volume | Cost Impact | When to Enable |
|----------|--------|-------------|----------------|
| kube-apiserver | Medium | Medium | API troubleshooting |
| kube-audit | Very high | High | Full security audit |
| kube-audit-admin | Medium | Medium | Admin-level audit |
| kube-controller-manager | Low | Low | Controller debugging |
| kube-scheduler | Low | Low | Scheduling issues |
| cluster-autoscaler | Low | Low | Scaling issues |
| guard | Low | Low | Auth issues |
