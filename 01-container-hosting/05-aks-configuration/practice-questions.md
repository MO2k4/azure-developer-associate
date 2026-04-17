# Practice Questions - AKS Configuration

## Question 1 - ConfigMap Updates

You update a ConfigMap that is used by a running pod. The ConfigMap is mounted as a volume at `/app/config`. What happens to the running pod?

- A) The pod is automatically restarted with the new values
- B) The mounted files are updated automatically after a short delay
- C) The pod must be manually restarted to pick up the changes
- D) The update fails because ConfigMaps are immutable

<details>
<summary>Answer</summary>

**B) The mounted files are updated automatically after a short delay**

When a ConfigMap is mounted as a volume, Kubernetes automatically updates the files when the ConfigMap changes. The update is eventually consistent and may take up to the kubelet sync period (default ~60 seconds). Note: if the ConfigMap values were consumed as environment variables (not volume mounts), the pod would need to be restarted.

</details>

---

## Question 2 - Secrets Security

Your security team raises a concern that Kubernetes Secrets are not truly encrypted. You need to store database credentials in AKS with encryption at rest. What should you implement?

- A) Use Kubernetes Secrets with `stringData` for automatic encryption
- B) Enable the Azure Key Vault provider for Secrets Store CSI Driver
- C) Create a ConfigMap with the `encrypted: true` annotation
- D) Use a custom admission controller to encrypt Secret values

<details>
<summary>Answer</summary>

**B) Enable the Azure Key Vault provider for Secrets Store CSI Driver**

The Azure Key Vault provider for Secrets Store CSI Driver allows pods to mount secrets directly from Azure Key Vault, which provides true encryption at rest and access policies. Kubernetes Secrets are only base64-encoded, not encrypted. `stringData` just avoids manual encoding -- it does not add encryption. There is no `encrypted: true` annotation.

</details>

---

## Question 3 - Storage Access Modes

You have a stateful application running in AKS with three replicas. Each replica needs to read and write to the same shared file system simultaneously. Which StorageClass should you use?

- A) managed-csi
- B) managed-csi-premium
- C) azurefile-csi
- D) default

<details>
<summary>Answer</summary>

**C) azurefile-csi**

Azure Files supports ReadWriteMany (RWX) access mode, allowing multiple pods across multiple nodes to mount the same file share for read/write operations. Azure Disk-based StorageClasses (`managed-csi`, `managed-csi-premium`) only support ReadWriteOnce (RWO) -- a single node can mount them at a time. The `default` StorageClass in AKS is `managed-csi`, which is also RWO.

</details>

---

## Question 4 - Resource Limits

A container in your AKS pod is being terminated repeatedly with an OOMKilled status. The container's resource specification shows `requests.memory: 128Mi` and `limits.memory: 256Mi`. What is happening?

- A) The container is using more CPU than its limit
- B) The container is using more memory than 256Mi and Kubernetes is killing it
- C) The node is running out of disk space
- D) The container's requests exceed the namespace's ResourceQuota

<details>
<summary>Answer</summary>

**B) The container is using more memory than 256Mi and Kubernetes is killing it**

OOMKilled (Out of Memory Killed) occurs when a container exceeds its memory limit. Kubernetes terminates the container when it tries to allocate more memory than the specified limit (256Mi in this case). CPU exceeding its limit is throttled, not killed. The solution is to either increase the memory limit or optimize the application's memory usage.

</details>

---

## Question 5 - Taints and Tolerations

You have a dedicated node pool for GPU workloads with the taint `gpu=true:NoSchedule`. A developer deploys a pod with the following toleration:

```yaml
tolerations:
- key: "gpu"
  operator: "Equal"
  value: "true"
  effect: "NoSchedule"
```

The pod is scheduled on a non-GPU node. Why?

- A) The toleration syntax is incorrect
- B) Tolerations only permit scheduling on tainted nodes; they do not guarantee it
- C) The taint effect should be NoExecute, not NoSchedule
- D) The pod needs a `nodeAffinity` rule to override the default scheduler

<details>
<summary>Answer</summary>

**B) Tolerations only permit scheduling on tainted nodes; they do not guarantee it**

A toleration allows a pod to be scheduled on a tainted node, but it does not attract the pod to that node. The Kubernetes scheduler may still place the pod on any eligible node, including non-tainted ones. To ensure the pod runs on the GPU node pool, combine the toleration with a `nodeSelector` (e.g., `nodeSelector: { agentpool: gpupool }`) or node affinity.

</details>

---

## Question 6 - PersistentVolume Reclaim Policy

You delete a PersistentVolumeClaim that was using the default `managed-csi` StorageClass. What happens to the underlying Azure Managed Disk?

- A) The disk is retained and must be manually deleted
- B) The disk is deleted automatically
- C) The disk is archived to a different storage account
- D) The disk is detached but remains in the resource group

<details>
<summary>Answer</summary>

**B) The disk is deleted automatically**

The default reclaim policy for AKS built-in StorageClasses is `Delete`. When the PVC is deleted, the PersistentVolume and the underlying Azure Managed Disk are also deleted. If you need to retain data, change the reclaim policy to `Retain` or create a custom StorageClass with `reclaimPolicy: Retain`.

</details>

---

## Question 7 - Node Pools

You need to run a mix of workloads in AKS: system-critical Kubernetes components and resource-intensive application workloads. The application workloads require high-memory VMs. What is the recommended approach?

- A) Use a single system node pool with large VMs
- B) Create a system node pool for Kubernetes components and a user node pool with high-memory VMs
- C) Create two system node pools with different VM sizes
- D) Use node labels on the system pool to schedule application workloads

<details>
<summary>Answer</summary>

**B) Create a system node pool for Kubernetes components and a user node pool with high-memory VMs**

Best practice is to separate system and user workloads into different node pools. The system pool runs Kubernetes system pods (CoreDNS, metrics-server) on standard VMs. User pools run application workloads and can use specialized VM sizes. This isolates system components from application workload resource pressure and allows independent scaling.

</details>

---

## Question 8 - ConfigMap vs Secret

You need to store the following configuration for a microservice: a database connection string, a logging level, and an API endpoint URL. Which Kubernetes objects should you use?

- A) Store everything in a single ConfigMap
- B) Store the connection string in a Secret; store logging level and API URL in a ConfigMap
- C) Store everything in a single Secret
- D) Store each value in a separate ConfigMap

<details>
<summary>Answer</summary>

**B) Store the connection string in a Secret; store logging level and API URL in a ConfigMap**

Database connection strings contain sensitive information (server address, credentials) and should be stored in a Secret. Logging level and API endpoint URLs are non-sensitive configuration data suitable for a ConfigMap. Storing everything in a ConfigMap exposes sensitive data. Storing everything in a Secret is unnecessarily restrictive for non-sensitive values.

</details>

---

## Question 9 - ResourceQuota

You enable a ResourceQuota on the `staging` namespace that sets `requests.cpu: 4` and `limits.cpu: 8`. A developer tries to deploy a pod without specifying resource requests or limits. What happens?

- A) The pod is deployed with default resource values
- B) The pod deployment is rejected
- C) The pod uses unlimited resources until the namespace quota is reached
- D) The pod is deployed but flagged with a warning

<details>
<summary>Answer</summary>

**B) The pod deployment is rejected**

When a ResourceQuota is active in a namespace, all pods MUST specify resource requests and limits for the resources constrained by the quota. If a pod does not specify them, the API server rejects the pod creation. To avoid this, create a LimitRange in the namespace to set default resource values for containers that do not specify them.

</details>

---

## Question 10 - Volume Claim Templates

You are deploying a database cluster with three replicas in AKS. Each replica needs its own dedicated persistent storage volume. Which Kubernetes resource should you use?

- A) Deployment with a shared PVC
- B) StatefulSet with volumeClaimTemplates
- C) DaemonSet with hostPath volumes
- D) Deployment with three separate PVCs

<details>
<summary>Answer</summary>

**B) StatefulSet with volumeClaimTemplates**

StatefulSets use `volumeClaimTemplates` to automatically create a unique PVC for each replica. Each pod gets a stable identity (e.g., `db-0`, `db-1`, `db-2`) and its own dedicated storage. A Deployment with a shared PVC would cause all replicas to share storage. A Deployment with three separate PVCs does not map PVCs to specific pods. DaemonSets run one pod per node, not a fixed number of replicas.

</details>
