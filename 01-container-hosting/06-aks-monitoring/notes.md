# AKS Monitoring - Study Notes

## 1. Azure Monitor for Containers (Container Insights)

### What is Container Insights?

Container Insights is a feature of Azure Monitor designed to monitor the performance and health of Kubernetes clusters, including AKS. It collects metrics and logs from containers, nodes, and the Kubernetes control plane.

### What It Collects

| Data Type | Examples |
|-----------|---------|
| **Node metrics** | CPU utilization, memory usage, disk I/O, network |
| **Pod metrics** | CPU/memory per pod, restart count, pod phase |
| **Container metrics** | CPU/memory per container, I/O |
| **Kubernetes events** | Pod scheduling, scaling, failures |
| **Control plane logs** | API server, scheduler, controller manager |
| **Stdout/stderr** | Application logs from container output |

### Enabling Container Insights

#### During Cluster Creation

```bash
az aks create \
  --resource-group myRG \
  --name myAKS \
  --node-count 3 \
  --enable-addons monitoring \
  --workspace-resource-id <log-analytics-workspace-id>
```

#### On an Existing Cluster

```bash
az aks enable-addons \
  --resource-group myRG \
  --name myAKS \
  --addons monitoring \
  --workspace-resource-id <log-analytics-workspace-id>
```

**Exam tip:** Container Insights requires a Log Analytics workspace. If you do not specify one, Azure creates a default workspace in the `DefaultResourceGroup-<region>` resource group.

### Architecture

Container Insights deploys a containerized OMS agent (now called Azure Monitor Agent) as a DaemonSet. This means one agent pod runs on every node in the cluster, collecting metrics and logs and forwarding them to Log Analytics.

```
Node 1: [OMS Agent] --> Log Analytics Workspace
Node 2: [OMS Agent] --> Log Analytics Workspace
Node 3: [OMS Agent] --> Log Analytics Workspace
```

---

## 2. Prometheus Metrics

### Managed Prometheus in AKS

Azure Monitor managed service for Prometheus collects Prometheus metrics from AKS clusters and stores them in an Azure Monitor workspace. This is separate from Container Insights.

```bash
# Enable Prometheus metrics collection
az aks update \
  --resource-group myRG \
  --name myAKS \
  --enable-azure-monitor-metrics \
  --azure-monitor-workspace-resource-id <azure-monitor-workspace-id>
```

### Container Insights vs Prometheus

| Feature | Container Insights | Managed Prometheus |
|---------|-------------------|-------------------|
| Data store | Log Analytics workspace | Azure Monitor workspace |
| Query language | KQL | PromQL |
| Pre-built dashboards | Azure portal, workbooks | Grafana |
| Custom metrics | Limited | Extensive (custom labels, histograms) |
| Cost model | Per GB ingested | Per samples ingested |
| Best for | Logs, events, general monitoring | Metrics, alerting, Grafana dashboards |

**Exam tip:** Container Insights sends data to Log Analytics (KQL queries). Prometheus metrics go to Azure Monitor workspace (PromQL queries, visualized in Grafana). Know which data store and query language maps to which service.

---

## 3. Diagnostic Settings

### Control Plane Logs

AKS control plane logs are not collected by default. You must enable diagnostic settings to send them to Log Analytics, a storage account, or Event Hubs.

```bash
# Get the AKS resource ID
AKS_ID=$(az aks show --resource-group myRG --name myAKS --query id -o tsv)

# Get the Log Analytics workspace ID
WORKSPACE_ID=$(az monitor log-analytics workspace show \
  --resource-group myRG --workspace-name myWorkspace --query id -o tsv)

# Enable diagnostic settings for control plane logs
az monitor diagnostic-settings create \
  --name aks-diagnostics \
  --resource $AKS_ID \
  --workspace $WORKSPACE_ID \
  --logs '[
    {"category": "kube-apiserver", "enabled": true},
    {"category": "kube-controller-manager", "enabled": true},
    {"category": "kube-scheduler", "enabled": true},
    {"category": "kube-audit", "enabled": true},
    {"category": "kube-audit-admin", "enabled": true},
    {"category": "guard", "enabled": true},
    {"category": "cluster-autoscaler", "enabled": true},
    {"category": "cloud-controller-manager", "enabled": true}
  ]'
```

### Log Categories

| Category | Description | Use Case |
|----------|-------------|----------|
| `kube-apiserver` | API server requests | Debug API errors, auth failures |
| `kube-controller-manager` | Controller loop events | Debug pod scheduling issues |
| `kube-scheduler` | Scheduler decisions | Debug pod placement issues |
| `kube-audit` | All API audit events | Security auditing (verbose) |
| `kube-audit-admin` | Admin-only audit events | Security auditing (less verbose) |
| `guard` | Azure AD and RBAC audit | Auth troubleshooting |
| `cluster-autoscaler` | Autoscaler decisions | Debug scaling issues |
| `cloud-controller-manager` | Azure resource operations | Debug Azure integration |

**Exam tip:** `kube-audit` is very verbose and can be expensive. Use `kube-audit-admin` for reduced volume. The `cluster-autoscaler` category is essential for debugging node scaling issues.

---

## 4. Log Queries (KQL)

### Container Insights Tables

| Table | Description |
|-------|-------------|
| `ContainerLogV2` | Container stdout/stderr logs |
| `Perf` | Performance counters (CPU, memory, disk, network) |
| `KubeEvents` | Kubernetes events (scheduling, pulling, scaling) |
| `KubePodInventory` | Pod metadata (name, namespace, status, node) |
| `KubeNodeInventory` | Node metadata (name, status, labels) |
| `InsightsMetrics` | Prometheus-style metrics from Container Insights |
| `AzureDiagnostics` | Control plane logs (when diagnostic settings enabled) |

### Common Log Queries

#### Pods Not in Running State

```kusto
KubePodInventory
| where ClusterName == "myAKS"
| where PodStatus != "Running"
| project TimeGenerated, PodName = Name, Namespace, PodStatus, ContainerStatus
| order by TimeGenerated desc
| take 50
```

#### Container CPU and Memory Usage

```kusto
Perf
| where ObjectName == "K8SContainer"
| where CounterName == "cpuUsageNanoCores" or CounterName == "memoryWorkingSetBytes"
| summarize AvgValue = avg(CounterValue) by bin(TimeGenerated, 5m), InstanceName, CounterName
| render timechart
```

#### Container Restart Counts

```kusto
KubePodInventory
| where ClusterName == "myAKS"
| where ContainerRestartCount > 0
| project TimeGenerated, PodName = Name, Namespace,
    ContainerName, ContainerRestartCount
| order by ContainerRestartCount desc
| take 20
```

#### Application Logs (stdout/stderr)

```kusto
ContainerLogV2
| where PodName startswith "myapp"
| where LogMessage contains "error" or LogMessage contains "exception"
| project TimeGenerated, PodName, ContainerName, LogMessage, LogSource
| order by TimeGenerated desc
| take 100
```

#### Node Resource Utilization

```kusto
InsightsMetrics
| where Name == "node_cpu_usage_percentage" or Name == "node_memory_rss_percentage"
| summarize AvgUtilization = avg(Val) by bin(TimeGenerated, 5m), Name, Tags
| render timechart
```

#### OOMKilled Containers

```kusto
KubeEvents
| where Reason == "OOMKilling"
| project TimeGenerated, Name, Namespace, Message
| order by TimeGenerated desc
```

---

## 5. Alerts

### Types of Alerts for AKS

| Alert Type | Trigger | Example |
|-----------|---------|---------|
| **Metric alerts** | Azure Monitor metric threshold | Node CPU > 80% |
| **Log alerts** | KQL query results | Pod restart count > 5 in 10 minutes |
| **Prometheus alerts** | PromQL query results | Container memory > 90% |
| **Recommended alerts** | Pre-configured by Azure | OOM killed, failed pods |

### Creating a Log Alert

```bash
# Create a log alert rule for OOMKilled events
az monitor scheduled-query create \
  --name "OOMKill Alert" \
  --resource-group myRG \
  --scopes <log-analytics-workspace-id> \
  --condition "count 'KubeEvents | where Reason == \"OOMKilling\"' > 0" \
  --condition-query "KubeEvents | where Reason == 'OOMKilling' | where TimeGenerated > ago(5m)" \
  --evaluation-frequency 5m \
  --window-size 5m \
  --severity 2 \
  --action-groups <action-group-id>
```

### Recommended Alert Rules

Azure provides pre-configured alert rules for AKS:

| Alert | Condition |
|-------|-----------|
| Pods in failed state | Pod status = Failed for > 5 minutes |
| Node not ready | Node condition NotReady for > 5 minutes |
| OOM killed containers | OOMKill events detected |
| Persistent volume usage high | PV usage > 80% |
| Disk usage high | Node disk usage > 80% |
| CPU usage high | Node CPU > 80% for 5 minutes |
| Memory usage high | Node memory > 80% for 5 minutes |

```bash
# Enable recommended alert rules
az aks update \
  --resource-group myRG \
  --name myAKS \
  --enable-managed-identity \
  --enable-addons monitoring
```

---

## 6. Live Data (Live Logs and Console)

### Live Logs

View real-time container logs directly in the Azure portal:

1. Navigate to your AKS cluster in the Azure portal
2. Go to **Monitoring > Insights**
3. Select a pod or container
4. Click **Live Logs** tab

This is equivalent to `kubectl logs --follow` but accessible from the portal without cluster credentials.

### Live Console

Connect to a running container's console from the Azure portal -- equivalent to `kubectl exec`.

**Exam tip:** Live data features require the Container Insights add-on. Live Logs shows real-time stdout/stderr. Live Console provides a shell into the container.

---

## 7. Grafana Dashboards

### Azure Managed Grafana

For Prometheus metrics visualization, Azure Managed Grafana integrates with Azure Monitor workspace.

```bash
# Create a Managed Grafana instance
az grafana create \
  --name myGrafana \
  --resource-group myRG

# Link Azure Monitor workspace as a data source
az grafana data-source create \
  --name myGrafana \
  --data-source-name "Azure Monitor" \
  --data-source-type "prometheus" \
  --url "<azure-monitor-workspace-query-endpoint>"
```

Pre-built dashboards are available for:
- Kubernetes cluster overview
- Namespace workloads
- Node resource usage
- Pod resource usage
- Networking

---

## 8. Monitoring Decision Matrix

| Question | Tool |
|----------|------|
| View container stdout/stderr logs | Container Insights (KQL) or `kubectl logs` |
| Query pod CPU/memory trends | Container Insights (KQL) or Prometheus (PromQL) |
| Visualize metrics with Grafana | Managed Prometheus + Azure Managed Grafana |
| Debug API server or scheduler | Diagnostic settings (control plane logs) |
| Set up alerts for pod failures | Azure Monitor alert rules (metric or log) |
| Real-time log streaming | Live Data (portal) or `kubectl logs --follow` |
| Debug node scaling issues | cluster-autoscaler diagnostic logs |
| Security audit API calls | kube-audit or kube-audit-admin diagnostic logs |
