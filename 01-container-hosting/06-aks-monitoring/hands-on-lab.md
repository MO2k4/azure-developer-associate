# Hands-On Labs - AKS Monitoring

## Prerequisites

- An active Azure subscription
- An existing AKS cluster (from previous AKS labs or create one)
- kubectl connected to the cluster
- Azure CLI installed and configured

### Initial Setup

```bash
# Set variables
RESOURCE_GROUP="ai200-aks-lab"
AKS_NAME="ai200-aks-cluster"
LOCATION="eastus"
WORKSPACE_NAME="ai200-logs-$RANDOM"

# Ensure you are connected to the cluster
az aks get-credentials --resource-group $RESOURCE_GROUP --name $AKS_NAME

# Create a Log Analytics workspace
az monitor log-analytics workspace create \
  --resource-group $RESOURCE_GROUP \
  --workspace-name $WORKSPACE_NAME \
  --location $LOCATION

WORKSPACE_ID=$(az monitor log-analytics workspace show \
  --resource-group $RESOURCE_GROUP \
  --workspace-name $WORKSPACE_NAME \
  --query id -o tsv)

echo "Workspace ID: $WORKSPACE_ID"
```

**Expected output:**
```json
{
  "name": "ai200-logs-12345",
  "provisioningState": "Succeeded",
  "retentionInDays": 30
}
```

---

## Lab 1: Enable Container Insights and View Metrics

### Objective

Enable Container Insights, deploy an application, and query logs using KQL.

### Step 1.1: Enable Container Insights

```bash
az aks enable-addons \
  --resource-group $RESOURCE_GROUP \
  --name $AKS_NAME \
  --addons monitoring \
  --workspace-resource-id $WORKSPACE_ID
```

**Expected output (truncated):**
```json
{
  "addonProfiles": {
    "omsagent": {
      "config": {
        "logAnalyticsWorkspaceResourceID": "/subscriptions/.../workspaces/ai200-logs-12345"
      },
      "enabled": true
    }
  }
}
```

### Step 1.2: Verify the Agent is Running

```bash
# Check for the Azure Monitor Agent pods
kubectl get pods -n kube-system | grep ama

# Check the DaemonSet
kubectl get daemonset -n kube-system | grep ama
```

**Expected output:**
```
ama-logs-abc12    1/1     Running   0   2m
ama-logs-def34    1/1     Running   0   2m

NAME        DESIRED   CURRENT   READY   UP-TO-DATE   AVAILABLE   NODE SELECTOR
ama-logs    2         2         2       2             2           <none>
```

### Step 1.3: Deploy a Sample Application

```bash
cat > /tmp/monitor-app.yaml <<'EOF'
apiVersion: apps/v1
kind: Deployment
metadata:
  name: monitor-demo
spec:
  replicas: 3
  selector:
    matchLabels:
      app: monitor-demo
  template:
    metadata:
      labels:
        app: monitor-demo
    spec:
      containers:
      - name: web
        image: mcr.microsoft.com/azuredocs/aci-helloworld
        ports:
        - containerPort: 80
        resources:
          requests:
            cpu: "100m"
            memory: "128Mi"
          limits:
            cpu: "250m"
            memory: "256Mi"
---
apiVersion: v1
kind: Service
metadata:
  name: monitor-demo-svc
spec:
  type: LoadBalancer
  selector:
    app: monitor-demo
  ports:
  - port: 80
    targetPort: 80
EOF

kubectl apply -f /tmp/monitor-app.yaml
```

### Step 1.4: View Resource Usage with kubectl

```bash
# View node resource usage
kubectl top nodes

# View pod resource usage
kubectl top pods
```

**Expected output:**
```
NAME                                CPU(cores)   MEMORY(bytes)
aks-nodepool1-12345-vmss000000      125m         1200Mi
aks-nodepool1-12345-vmss000001      98m          980Mi

NAME                            CPU(cores)   MEMORY(bytes)
monitor-demo-abc123             2m           45Mi
monitor-demo-def456             1m           42Mi
monitor-demo-ghi789             2m           44Mi
```

### Step 1.5: View Events

```bash
# View recent cluster events
kubectl get events --sort-by='.lastTimestamp' | tail -20
```

**Expected output:**
```
LAST SEEN   TYPE     REASON              OBJECT                         MESSAGE
2m          Normal   Scheduled           pod/monitor-demo-abc123       Successfully assigned...
2m          Normal   Pulling             pod/monitor-demo-abc123       Pulling image...
1m          Normal   Pulled              pod/monitor-demo-abc123       Successfully pulled...
1m          Normal   Created             pod/monitor-demo-abc123       Created container web
1m          Normal   Started             pod/monitor-demo-abc123       Started container web
```

---

## Lab 2: Enable Diagnostic Settings for Control Plane Logs

### Objective

Enable control plane diagnostic logging and query API server and autoscaler logs.

### Step 2.1: Enable Diagnostic Settings

```bash
AKS_ID=$(az aks show --resource-group $RESOURCE_GROUP --name $AKS_NAME --query id -o tsv)

az monitor diagnostic-settings create \
  --name aks-control-plane-logs \
  --resource $AKS_ID \
  --workspace $WORKSPACE_ID \
  --logs '[
    {"category": "kube-apiserver", "enabled": true},
    {"category": "kube-audit-admin", "enabled": true},
    {"category": "kube-controller-manager", "enabled": true},
    {"category": "kube-scheduler", "enabled": true},
    {"category": "cluster-autoscaler", "enabled": true}
  ]'
```

**Expected output:**
```json
{
  "name": "aks-control-plane-logs",
  "logs": [
    { "category": "kube-apiserver", "enabled": true },
    { "category": "kube-audit-admin", "enabled": true },
    { "category": "kube-controller-manager", "enabled": true },
    { "category": "kube-scheduler", "enabled": true },
    { "category": "cluster-autoscaler", "enabled": true }
  ]
}
```

### Step 2.2: Verify Diagnostic Settings

```bash
az monitor diagnostic-settings list --resource $AKS_ID --output table
```

**Expected output:**
```
Name                      StorageAccountId    WorkspaceId
------------------------  ------------------  -------------------
aks-control-plane-logs                        /subscriptions/...
```

### Step 2.3: Generate Some Activity

```bash
# Scale the deployment to generate scheduler and controller events
kubectl scale deployment monitor-demo --replicas=5

# Wait a moment, then scale back down
kubectl scale deployment monitor-demo --replicas=2

# Create and delete a pod to generate API server activity
kubectl run test-pod --image=nginx --restart=Never
kubectl delete pod test-pod
```

**Note:** It takes 5-10 minutes for diagnostic logs to appear in Log Analytics.

---

## Lab 3: Query Logs with KQL

### Objective

Run KQL queries against the Container Insights and diagnostic data in Log Analytics.

**Note:** These queries can be run in the Azure portal under Log Analytics > Logs, or using the AKS cluster's Monitoring > Logs view.

### Step 3.1: Query Pod Inventory

```bash
# Open the Log Analytics query editor in the Azure portal
echo "Navigate to: Azure Portal > Log Analytics workspace > Logs"
echo "Run the following KQL queries:"
```

```kusto
// List all pods and their status
KubePodInventory
| where ClusterName contains "ai200"
| project TimeGenerated, Name, Namespace, PodStatus, ContainerRestartCount
| order by TimeGenerated desc
| take 20
```

### Step 3.2: Query Container Logs

```kusto
// View application logs from the monitor-demo pods
ContainerLogV2
| where PodName startswith "monitor-demo"
| project TimeGenerated, PodName, ContainerName, LogMessage, LogSource
| order by TimeGenerated desc
| take 50
```

### Step 3.3: Query Node Performance

```kusto
// Node CPU usage over the last hour
InsightsMetrics
| where TimeGenerated > ago(1h)
| where Name == "node_cpu_usage_percentage"
| summarize AvgCPU = avg(Val) by bin(TimeGenerated, 5m), Tags
| render timechart
```

### Step 3.4: Query Kubernetes Events

```kusto
// View recent Kubernetes events
KubeEvents
| where TimeGenerated > ago(1h)
| project TimeGenerated, Name, Namespace, Reason, Message
| order by TimeGenerated desc
| take 30
```

### Step 3.5: Query Control Plane Logs

```kusto
// View API server logs (requires diagnostic settings from Lab 2)
AzureDiagnostics
| where Category == "kube-apiserver"
| where TimeGenerated > ago(1h)
| project TimeGenerated, log_s
| order by TimeGenerated desc
| take 20
```

---

## Cleanup

```bash
# Delete the sample application
kubectl delete -f /tmp/monitor-app.yaml

# Remove diagnostic settings
AKS_ID=$(az aks show --resource-group $RESOURCE_GROUP --name $AKS_NAME --query id -o tsv)
az monitor diagnostic-settings delete --name aks-control-plane-logs --resource $AKS_ID

# Clean up temp files
rm -f /tmp/monitor-app.yaml

echo "Monitoring lab cleanup complete."
echo "Note: Container Insights add-on remains enabled. Disable with:"
echo "  az aks disable-addons --resource-group $RESOURCE_GROUP --name $AKS_NAME --addons monitoring"
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Container Insights enablement, agent verification, `kubectl top`, Kubernetes events |
| Lab 2 | Diagnostic settings for control plane logs, log category selection |
| Lab 3 | KQL queries: pod inventory, container logs, node performance, events, control plane |
