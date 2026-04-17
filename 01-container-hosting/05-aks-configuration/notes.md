# AKS Configuration - Study Notes

## 1. ConfigMaps

### What is a ConfigMap?

A ConfigMap stores non-confidential configuration data as key-value pairs. It decouples configuration from container images, making applications portable across environments.

### Creating ConfigMaps

#### From Literal Values

```bash
kubectl create configmap app-config \
  --from-literal=DATABASE_HOST=mydb.database.azure.com \
  --from-literal=LOG_LEVEL=Info \
  --from-literal=MAX_CONNECTIONS=100
```

#### From a File

```bash
# Create a config file
cat > app-settings.properties <<EOF
DATABASE_HOST=mydb.database.azure.com
LOG_LEVEL=Info
MAX_CONNECTIONS=100
EOF

kubectl create configmap app-config --from-file=app-settings.properties
```

#### From YAML Manifest

```yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: app-config
data:
  DATABASE_HOST: "mydb.database.azure.com"
  LOG_LEVEL: "Info"
  MAX_CONNECTIONS: "100"
  # Multi-line configuration file
  appsettings.json: |
    {
      "Logging": {
        "LogLevel": {
          "Default": "Information"
        }
      },
      "ConnectionStrings": {
        "Default": "Server=mydb.database.azure.com"
      }
    }
```

### Using ConfigMaps in Pods

#### As Environment Variables

```yaml
apiVersion: v1
kind: Pod
metadata:
  name: myapp
spec:
  containers:
  - name: myapp
    image: myapp:v1
    env:
    # Reference specific keys
    - name: DB_HOST
      valueFrom:
        configMapKeyRef:
          name: app-config
          key: DATABASE_HOST
    - name: LOG_LEVEL
      valueFrom:
        configMapKeyRef:
          name: app-config
          key: LOG_LEVEL
    # Or load all keys as env vars
    envFrom:
    - configMapRef:
        name: app-config
```

#### As Volume Mounts

```yaml
apiVersion: v1
kind: Pod
metadata:
  name: myapp
spec:
  containers:
  - name: myapp
    image: myapp:v1
    volumeMounts:
    - name: config-volume
      mountPath: /app/config
      readOnly: true
  volumes:
  - name: config-volume
    configMap:
      name: app-config
```

When mounted as a volume, each key becomes a file in the mount path. The file contents are the values.

**Exam tip:** ConfigMaps mounted as volumes are updated automatically when the ConfigMap changes (with a delay). Environment variables from ConfigMaps are NOT updated -- the pod must be restarted.

---

## 2. Secrets

### What is a Secret?

A Secret stores sensitive data such as passwords, tokens, and keys. Secrets are base64-encoded (not encrypted by default) and can be encrypted at rest with Azure Key Vault provider.

### Creating Secrets

#### From Literal Values

```bash
kubectl create secret generic db-credentials \
  --from-literal=username=admin \
  --from-literal=password='P@ssw0rd123!'
```

#### From YAML Manifest

```yaml
apiVersion: v1
kind: Secret
metadata:
  name: db-credentials
type: Opaque
data:
  # Values must be base64-encoded
  username: YWRtaW4=           # echo -n "admin" | base64
  password: UEBzc3cwcmQxMjMh   # echo -n "P@ssw0rd123!" | base64
```

Or use `stringData` for plain text (Kubernetes encodes it):

```yaml
apiVersion: v1
kind: Secret
metadata:
  name: db-credentials
type: Opaque
stringData:
  username: admin
  password: "P@ssw0rd123!"
```

### Secret Types

| Type | Description |
|------|-------------|
| `Opaque` (default) | Arbitrary user-defined data |
| `kubernetes.io/dockerconfigjson` | Docker registry credentials |
| `kubernetes.io/tls` | TLS certificate and key |
| `kubernetes.io/service-account-token` | Service account token |

### Using Secrets in Pods

#### As Environment Variables

```yaml
spec:
  containers:
  - name: myapp
    image: myapp:v1
    env:
    - name: DB_USERNAME
      valueFrom:
        secretKeyRef:
          name: db-credentials
          key: username
    - name: DB_PASSWORD
      valueFrom:
        secretKeyRef:
          name: db-credentials
          key: password
```

#### As Volume Mounts

```yaml
spec:
  containers:
  - name: myapp
    image: myapp:v1
    volumeMounts:
    - name: secret-volume
      mountPath: /mnt/secrets
      readOnly: true
  volumes:
  - name: secret-volume
    secret:
      secretName: db-credentials
```

**Exam tip:** Kubernetes Secrets are base64-encoded, not encrypted. For true encryption at rest, use the Azure Key Vault provider for Secrets Store CSI Driver. If a question asks about securely storing secrets in AKS, look for Key Vault integration answers.

### Azure Key Vault Integration (Secrets Store CSI Driver)

```bash
# Enable the Secrets Store CSI Driver add-on
az aks enable-addons \
  --resource-group myRG \
  --name myAKS \
  --addons azure-keyvault-secrets-provider
```

```yaml
# SecretProviderClass to sync Key Vault secrets
apiVersion: secrets-store.csi.x-k8s.io/v1
kind: SecretProviderClass
metadata:
  name: azure-kv-provider
spec:
  provider: azure
  parameters:
    usePodIdentity: "false"
    useVMManagedIdentity: "true"
    userAssignedIdentityID: "<managed-identity-client-id>"
    keyvaultName: "myKeyVault"
    objects: |
      array:
        - |
          objectName: db-password
          objectType: secret
          objectVersion: ""
    tenantId: "<tenant-id>"
```

---

## 3. Persistent Storage

### Storage Concepts

| Concept | Description |
|---------|-------------|
| **PersistentVolume (PV)** | A storage resource in the cluster, provisioned by admin or dynamically |
| **PersistentVolumeClaim (PVC)** | A request for storage by a pod; binds to a PV |
| **StorageClass** | Defines the type of storage (Azure Disk, Azure Files) and provisioning parameters |

### StorageClasses in AKS

AKS provides built-in StorageClasses:

| StorageClass | Backend | Access Mode | Use Case |
|-------------|---------|-------------|----------|
| `managed-csi` (default) | Azure Managed Disk (SSD) | ReadWriteOnce | Single-pod databases, stateful apps |
| `managed-csi-premium` | Azure Premium SSD | ReadWriteOnce | High-performance single-pod workloads |
| `azurefile-csi` | Azure Files (Standard) | ReadWriteMany | Shared storage across pods |
| `azurefile-csi-premium` | Azure Files (Premium) | ReadWriteMany | High-performance shared storage |

**Exam tip:** Azure Disks support only `ReadWriteOnce` -- only one pod can mount them. Azure Files supports `ReadWriteMany` -- multiple pods can mount simultaneously. If a question requires shared storage, the answer is Azure Files.

### Access Modes

| Mode | Abbreviation | Description |
|------|-------------|-------------|
| ReadWriteOnce | RWO | Single node can mount read-write |
| ReadOnlyMany | ROX | Multiple nodes can mount read-only |
| ReadWriteMany | RWX | Multiple nodes can mount read-write |

### Creating a PersistentVolumeClaim

```yaml
apiVersion: v1
kind: PersistentVolumeClaim
metadata:
  name: data-pvc
spec:
  accessModes:
  - ReadWriteOnce
  storageClassName: managed-csi
  resources:
    requests:
      storage: 10Gi
```

### Using a PVC in a Pod

```yaml
apiVersion: v1
kind: Pod
metadata:
  name: myapp
spec:
  containers:
  - name: myapp
    image: myapp:v1
    volumeMounts:
    - name: data-volume
      mountPath: /data
  volumes:
  - name: data-volume
    persistentVolumeClaim:
      claimName: data-pvc
```

### Dynamic Provisioning

When a PVC references a StorageClass, AKS automatically provisions the underlying Azure resource (disk or file share). No manual PV creation needed.

### Reclaim Policies

| Policy | Behavior |
|--------|----------|
| **Delete** (default) | PV and Azure resource are deleted when PVC is deleted |
| **Retain** | PV is kept after PVC deletion (manual cleanup required) |

---

## 4. Resource Management

### Resource Requests and Limits

```yaml
spec:
  containers:
  - name: myapp
    image: myapp:v1
    resources:
      requests:        # Guaranteed resources (used for scheduling)
        cpu: "250m"    # 250 millicores = 0.25 CPU
        memory: "128Mi"
      limits:          # Maximum resources (pod killed if exceeded for memory)
        cpu: "500m"
        memory: "256Mi"
```

| Concept | Description |
|---------|-------------|
| **Requests** | Minimum guaranteed resources. Kubernetes scheduler uses this to place pods on nodes. |
| **Limits** | Maximum resources a container can use. CPU is throttled; memory exceeding limit causes OOMKill. |

**Exam tip:** If a pod's memory exceeds its limit, Kubernetes kills it (OOMKill). If CPU exceeds the limit, the container is throttled (slowed) but not killed. Always set memory limits to prevent runaway containers.

### Resource Quotas (per Namespace)

```yaml
apiVersion: v1
kind: ResourceQuota
metadata:
  name: compute-quota
  namespace: staging
spec:
  hard:
    requests.cpu: "4"
    requests.memory: "8Gi"
    limits.cpu: "8"
    limits.memory: "16Gi"
    pods: "20"
```

### Limit Ranges (per Namespace)

Sets default and max resource values for containers:

```yaml
apiVersion: v1
kind: LimitRange
metadata:
  name: default-limits
  namespace: staging
spec:
  limits:
  - default:          # Default limits (if not specified in pod)
      cpu: "500m"
      memory: "256Mi"
    defaultRequest:   # Default requests (if not specified in pod)
      cpu: "100m"
      memory: "128Mi"
    max:              # Maximum limits any container can request
      cpu: "2"
      memory: "2Gi"
    min:              # Minimum limits any container must request
      cpu: "50m"
      memory: "64Mi"
    type: Container
```

---

## 5. Node Pools

### System vs User Node Pools

| Pool Type | Purpose | Requirements |
|-----------|---------|-------------|
| **System** | Runs Kubernetes system pods (CoreDNS, metrics-server) | At least one required per cluster |
| **User** | Runs application workloads | Optional; isolates workloads from system pods |

### Managing Node Pools

```bash
# Add a user node pool
az aks nodepool add \
  --resource-group myRG \
  --cluster-name myAKS \
  --name userpool \
  --node-count 3 \
  --node-vm-size Standard_D4s_v3 \
  --mode User

# Scale a node pool
az aks nodepool scale \
  --resource-group myRG \
  --cluster-name myAKS \
  --name userpool \
  --node-count 5

# List node pools
az aks nodepool list \
  --resource-group myRG \
  --cluster-name myAKS \
  --output table

# Delete a user node pool
az aks nodepool delete \
  --resource-group myRG \
  --cluster-name myAKS \
  --name userpool
```

### Node Labels

Labels help schedule pods onto specific node pools:

```bash
# Add labels to a node pool
az aks nodepool add \
  --resource-group myRG \
  --cluster-name myAKS \
  --name gpupool \
  --node-count 2 \
  --node-vm-size Standard_NC6 \
  --labels workload-type=gpu
```

Use in pod spec with `nodeSelector`:

```yaml
spec:
  nodeSelector:
    workload-type: gpu
  containers:
  - name: ml-training
    image: myapp:v1
```

---

## 6. Taints and Tolerations

### What are Taints?

Taints are applied to nodes to repel pods that do not tolerate them. They ensure that only specific workloads run on designated nodes.

### Taint Effects

| Effect | Behavior |
|--------|----------|
| **NoSchedule** | Pods without a matching toleration are not scheduled on the node |
| **PreferNoSchedule** | Kubernetes tries to avoid scheduling pods without a matching toleration but does not guarantee it |
| **NoExecute** | Existing pods without a matching toleration are evicted; new pods are not scheduled |

### Applying Taints

```bash
# Taint a node pool
az aks nodepool add \
  --resource-group myRG \
  --cluster-name myAKS \
  --name dedicated \
  --node-count 2 \
  --node-taints "dedicated=high-priority:NoSchedule"

# Taint a specific node with kubectl
kubectl taint nodes <node-name> dedicated=high-priority:NoSchedule

# Remove a taint (add minus sign at end)
kubectl taint nodes <node-name> dedicated=high-priority:NoSchedule-
```

### Adding Tolerations to Pods

```yaml
apiVersion: v1
kind: Pod
metadata:
  name: high-priority-app
spec:
  tolerations:
  - key: "dedicated"
    operator: "Equal"
    value: "high-priority"
    effect: "NoSchedule"
  containers:
  - name: myapp
    image: myapp:v1
```

**Exam tip:** Taints repel pods; tolerations allow pods to be scheduled on tainted nodes. A toleration does not guarantee scheduling -- it only permits it. Use `nodeSelector` or node affinity to attract pods to specific nodes.

### Common Pattern: Dedicated Node Pools

1. Create a node pool with a taint: `dedicated=team-a:NoSchedule`
2. Add a toleration to team-a pods
3. Add a `nodeSelector` to ensure team-a pods target the correct pool

This combination ensures:
- Only team-a pods run on the dedicated pool (taint repels others)
- Team-a pods actually run on the dedicated pool (nodeSelector attracts them)

---

## 7. Summary: Configuration Objects

| Object | Purpose | Scope |
|--------|---------|-------|
| ConfigMap | Non-sensitive configuration | Namespace |
| Secret | Sensitive data (base64-encoded) | Namespace |
| PersistentVolumeClaim | Storage request | Namespace |
| StorageClass | Storage provisioner definition | Cluster |
| ResourceQuota | Resource limits per namespace | Namespace |
| LimitRange | Default/max resources per container | Namespace |
