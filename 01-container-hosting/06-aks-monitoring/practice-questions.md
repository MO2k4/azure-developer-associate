# Practice Questions - AKS Monitoring

## Question 1 - Container Insights

You need to monitor container CPU and memory usage for an AKS cluster and query the data using KQL. Which service should you enable?

- A) Azure Managed Prometheus
- B) Container Insights
- C) Azure Managed Grafana
- D) Azure Diagnostic Settings

<details>
<summary>Answer</summary>

**B) Container Insights**

Container Insights collects container performance metrics (CPU, memory, disk, network) and sends them to a Log Analytics workspace where they can be queried using KQL. Managed Prometheus collects metrics but uses PromQL, not KQL. Grafana is a visualization tool, not a data collection service. Diagnostic Settings collect control plane logs, not container metrics.

</details>

---

## Question 2 - Control Plane Logs

You need to troubleshoot why the AKS API server is rejecting certain requests. The cluster has Container Insights enabled. Where should you look for API server logs?

- A) ContainerLogV2 table in Log Analytics
- B) KubeEvents table in Log Analytics
- C) Enable diagnostic settings for the kube-apiserver category
- D) kubectl logs for the API server pod

<details>
<summary>Answer</summary>

**C) Enable diagnostic settings for the kube-apiserver category**

Control plane logs (including API server logs) are NOT collected by Container Insights. They require separate diagnostic settings to be enabled on the AKS resource. ContainerLogV2 contains application container logs. KubeEvents contains Kubernetes events, not API server logs. You cannot access the API server pod directly in AKS because the control plane is managed by Azure.

</details>

---

## Question 3 - Prometheus vs Container Insights

Your team uses Grafana dashboards for monitoring. They need to collect Prometheus metrics from the AKS cluster and visualize them in Grafana. Which combination should you use?

- A) Container Insights + Azure Workbooks
- B) Managed Prometheus + Azure Managed Grafana
- C) Container Insights + Azure Managed Grafana
- D) Diagnostic Settings + Azure Managed Grafana

<details>
<summary>Answer</summary>

**B) Managed Prometheus + Azure Managed Grafana**

Managed Prometheus collects Prometheus metrics and stores them in an Azure Monitor workspace. Azure Managed Grafana connects to this workspace and provides PromQL-based dashboards. Container Insights sends data to Log Analytics (KQL), which integrates best with Azure Workbooks, not Grafana. Diagnostic Settings collect control plane logs, not Prometheus metrics.

</details>

---

## Question 4 - OOMKilled Investigation

Pods in your AKS cluster are being terminated with OOMKilled status. You need to identify which pods are being killed and when. Which KQL query should you use?

- A) `ContainerLogV2 | where LogMessage contains "OOM"`
- B) `KubeEvents | where Reason == "OOMKilling"`
- C) `Perf | where CounterName == "memoryWorkingSetBytes"`
- D) `AzureDiagnostics | where Category == "kube-apiserver"`

<details>
<summary>Answer</summary>

**B) `KubeEvents | where Reason == "OOMKilling"`**

OOMKill events are recorded as Kubernetes events with the reason "OOMKilling" in the KubeEvents table. ContainerLogV2 contains application logs, which may or may not mention OOM. Perf shows memory usage metrics but does not show kill events. AzureDiagnostics contains control plane logs, not container-level events.

</details>

---

## Question 5 - Diagnostic Log Categories

You are enabling diagnostic settings for an AKS cluster. Your security team requires API audit logging but wants to minimize costs. Which log category should you enable?

- A) kube-audit
- B) kube-audit-admin
- C) kube-apiserver
- D) guard

<details>
<summary>Answer</summary>

**B) kube-audit-admin**

`kube-audit-admin` captures audit events for administrative operations only, providing security-relevant data at reduced volume and cost compared to `kube-audit`, which captures ALL API audit events (including reads) and is very verbose and expensive. `kube-apiserver` captures API server logs but is not specifically for auditing. `guard` captures Azure AD and RBAC events, which is narrower than what the security team needs.

</details>

---

## Question 6 - Live Logs

A developer needs to view real-time logs from a container running in AKS. They do not have kubectl access or cluster credentials. How can they view the logs?

- A) Use Azure CLI `az container logs` command
- B) Use the Live Logs feature in the Azure portal Container Insights view
- C) Query the ContainerLogV2 table with a time filter
- D) Enable diagnostic settings for container logs

<details>
<summary>Answer</summary>

**B) Use the Live Logs feature in the Azure portal Container Insights view**

Live Logs in the Azure portal provides real-time log streaming without needing kubectl or cluster credentials. It requires Container Insights to be enabled and appropriate Azure RBAC permissions. `az container logs` is for Azure Container Instances, not AKS. Querying ContainerLogV2 shows historical logs with a delay, not real-time. Diagnostic settings are for control plane logs.

</details>

---

## Question 7 - Metrics Server

You try to run `kubectl top pods` but receive an error: "Metrics API not available." What is the most likely cause?

- A) Container Insights is not enabled
- B) The metrics-server is not deployed
- C) Prometheus is not enabled
- D) The Log Analytics workspace is not connected

<details>
<summary>Answer</summary>

**B) The metrics-server is not deployed**

`kubectl top` requires the Kubernetes metrics-server to be running in the cluster. In AKS, the metrics-server is deployed by default, but if it was removed or is unhealthy, `kubectl top` will fail. Container Insights, Prometheus, and Log Analytics are not required for `kubectl top` -- they use the metrics-server as well but it is independent.

</details>

---

## Question 8 - Monitoring Architecture

You have an AKS cluster with Container Insights enabled. You notice `ama-logs-*` pods in the `kube-system` namespace. What is their purpose?

- A) They are the Kubernetes API server proxy pods
- B) They are the Azure Monitor Agent collecting logs and metrics from each node
- C) They are the Prometheus metrics scrapers
- D) They are the cluster autoscaler components

<details>
<summary>Answer</summary>

**B) They are the Azure Monitor Agent collecting logs and metrics from each node**

Container Insights deploys the Azure Monitor Agent (formerly OMS agent) as a DaemonSet, meaning one `ama-logs-*` pod runs on every node. These agents collect container logs, metrics, and Kubernetes metadata from each node and send them to the Log Analytics workspace. They are not API server proxies, Prometheus scrapers, or autoscaler components.

</details>

---

## Question 9 - Alert Configuration

You need to be notified when any pod in your AKS cluster remains in a Failed state for more than 5 minutes. Which alert type should you create?

- A) Metric alert on AKS pod count metric
- B) Log alert querying KubePodInventory for PodStatus == "Failed"
- C) Prometheus alert using PromQL
- D) Activity log alert for pod creation failures

<details>
<summary>Answer</summary>

**B) Log alert querying KubePodInventory for PodStatus == "Failed"**

A log alert rule queries the KubePodInventory table in Log Analytics for pods with PodStatus "Failed" over a 5-minute window. Pod status data is in Log Analytics (from Container Insights), making a KQL-based log alert the correct choice. Metric alerts work on Azure Monitor metrics, which do not expose pod status. Activity log alerts track Azure resource operations, not Kubernetes pod states.

</details>

---

## Question 10 - Node Scaling Troubleshooting

The cluster autoscaler in your AKS cluster is not adding nodes even though pods are in Pending state. Which diagnostic log category should you enable to investigate?

- A) kube-apiserver
- B) kube-scheduler
- C) cluster-autoscaler
- D) cloud-controller-manager

<details>
<summary>Answer</summary>

**C) cluster-autoscaler**

The `cluster-autoscaler` diagnostic log category captures all autoscaler decisions, including why it did or did not scale up or down. This is the primary tool for debugging autoscaler behavior. `kube-scheduler` shows scheduler decisions (which node a pod is placed on), not autoscaler decisions. `kube-apiserver` shows API requests. `cloud-controller-manager` handles Azure resource provisioning.

</details>
