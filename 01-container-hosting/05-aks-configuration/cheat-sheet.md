# Cheat Sheet - AKS Configuration

## ConfigMaps - Key Commands

```bash
# Create from literals
kubectl create configmap app-config \
  --from-literal=KEY1=value1 \
  --from-literal=KEY2=value2

# Create from a file
kubectl create configmap app-config --from-file=config.properties

# Create from a directory (each file becomes a key)
kubectl create configmap app-config --from-file=./config-dir/

# View ConfigMap
kubectl get configmap app-config -o yaml

# Describe ConfigMap
kubectl describe configmap app-config

# Edit ConfigMap in place
kubectl edit configmap app-config

# Delete ConfigMap
kubectl delete configmap app-config
```

## Secrets - Key Commands

```bash
# Create a generic secret from literals
kubectl create secret generic db-creds \
  --from-literal=username=admin \
  --from-literal=password='P@ss!'

# Create a Docker registry secret
kubectl create secret docker-registry acr-secret \
  --docker-server=myACR.azurecr.io \
  --docker-username=<id> \
  --docker-password=<secret>

# Create a TLS secret
kubectl create secret tls my-tls \
  --cert=tls.crt \
  --key=tls.key

# View secret (base64-encoded values)
kubectl get secret db-creds -o yaml

# Decode a secret value
kubectl get secret db-creds -o jsonpath='{.data.password}' | base64 --decode

# Delete secret
kubectl delete secret db-creds
```

## Persistent Storage - Key Commands

```bash
# List StorageClasses
kubectl get storageclass

# List PersistentVolumes
kubectl get pv

# List PersistentVolumeClaims
kubectl get pvc

# Describe a PVC (shows bound PV, events)
kubectl describe pvc data-pvc

# Delete a PVC (may delete underlying Azure resource depending on reclaim policy)
kubectl delete pvc data-pvc
```

## Node Pools - Key Commands

```bash
# Add a user node pool
az aks nodepool add --resource-group myRG --cluster-name myAKS \
  --name userpool --node-count 3 --node-vm-size Standard_D4s_v3 --mode User

# Add a node pool with labels
az aks nodepool add --resource-group myRG --cluster-name myAKS \
  --name gpupool --node-count 2 --labels workload=gpu

# Add a node pool with taints
az aks nodepool add --resource-group myRG --cluster-name myAKS \
  --name dedicated --node-count 2 --node-taints "team=backend:NoSchedule"

# Scale a node pool
az aks nodepool scale --resource-group myRG --cluster-name myAKS \
  --name userpool --node-count 5

# Update a node pool (enable autoscaler)
az aks nodepool update --resource-group myRG --cluster-name myAKS \
  --name userpool --enable-cluster-autoscaler --min-count 1 --max-count 10

# List node pools
az aks nodepool list --resource-group myRG --cluster-name myAKS -o table

# Delete a node pool
az aks nodepool delete --resource-group myRG --cluster-name myAKS \
  --name userpool
```

## Key Vault Integration

```bash
# Enable Secrets Store CSI Driver add-on
az aks enable-addons --resource-group myRG --name myAKS \
  --addons azure-keyvault-secrets-provider

# Verify the add-on
kubectl get pods -n kube-system -l app=secrets-store-csi-driver
```

## Resource Quotas and Limit Ranges

```bash
# Apply a ResourceQuota
kubectl apply -f quota.yaml -n staging

# View quotas in a namespace
kubectl get resourcequota -n staging

# Describe quota (shows usage vs hard limits)
kubectl describe resourcequota compute-quota -n staging

# Apply a LimitRange
kubectl apply -f limitrange.yaml -n staging

# View LimitRanges
kubectl get limitrange -n staging
```

---

## Important Defaults

### AKS Storage Defaults

| StorageClass | Backend | Access Mode | Reclaim Policy |
|-------------|---------|-------------|----------------|
| `managed-csi` (default) | Azure Disk SSD | ReadWriteOnce | Delete |
| `managed-csi-premium` | Azure Premium SSD | ReadWriteOnce | Delete |
| `azurefile-csi` | Azure Files Standard | ReadWriteMany | Delete |
| `azurefile-csi-premium` | Azure Files Premium | ReadWriteMany | Delete |

### Resource Unit Reference

| Unit | Meaning | Example |
|------|---------|---------|
| `m` (millicores) | 1/1000 of a CPU | `250m` = 0.25 CPU |
| `Mi` (mebibytes) | 1,048,576 bytes | `128Mi` = ~134 MB |
| `Gi` (gibibytes) | 1,073,741,824 bytes | `1Gi` = ~1.07 GB |

---

## Common Exam Gotchas and Tips

### ConfigMap and Secret Gotchas

1. **ConfigMaps are for non-sensitive data; Secrets are for sensitive data.** Do not store passwords in ConfigMaps.
2. **Secrets are base64-encoded, NOT encrypted.** Anyone with API access can decode them.
3. **Volume-mounted ConfigMaps auto-update** (with delay). Environment variable ConfigMaps do NOT auto-update -- pod restart required.
4. **ConfigMaps and Secrets are namespace-scoped.** A pod can only reference ConfigMaps/Secrets in the same namespace.
5. **Use `stringData` in Secret YAML** to avoid manually base64-encoding values. Kubernetes encodes them automatically.
6. **For true encryption**, use Azure Key Vault with the Secrets Store CSI Driver.

### Storage Gotchas

1. **Azure Disks = ReadWriteOnce only.** Only one pod (on one node) can mount at a time.
2. **Azure Files = ReadWriteMany.** Multiple pods across nodes can mount simultaneously.
3. **Default reclaim policy is Delete.** When you delete the PVC, the Azure Disk or File Share is also deleted.
4. **Dynamic provisioning** is the default. You create a PVC with a StorageClass; Kubernetes provisions the PV automatically.
5. **StatefulSets** use `volumeClaimTemplates` to create a unique PVC per replica.

### Node Pool Gotchas

1. **At least one system node pool is required.** You cannot delete the last system pool.
2. **System pools run critical pods** (CoreDNS, metrics-server). Use User pools for application workloads.
3. **Node pool VM size cannot be changed** after creation. You must create a new pool and migrate workloads.
4. **Taints repel; tolerations permit.** A toleration alone does not attract a pod to a node. Use `nodeSelector` or affinity together with tolerations.

### Resource Management Gotchas

1. **Memory over limit = OOMKill.** CPU over limit = throttled (not killed).
2. **ResourceQuota enforces total limits** per namespace. If quota is set, all pods MUST specify resource requests.
3. **LimitRange sets defaults** for containers that do not specify resources.

---

## Access Mode Quick Reference

| Storage Type | RWO | ROX | RWX |
|-------------|-----|-----|-----|
| Azure Disk (managed-csi) | Yes | No | No |
| Azure Files (azurefile-csi) | Yes | Yes | Yes |

## Taint Effect Comparison

| Effect | New Pods | Existing Pods |
|--------|----------|---------------|
| NoSchedule | Not scheduled | Unaffected |
| PreferNoSchedule | Avoid scheduling (not guaranteed) | Unaffected |
| NoExecute | Not scheduled | Evicted |
