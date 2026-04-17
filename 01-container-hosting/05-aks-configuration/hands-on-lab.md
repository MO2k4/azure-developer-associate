# Hands-On Labs - AKS Configuration

## Prerequisites

- An active Azure subscription
- An existing AKS cluster (from AKS Deployment lab or create one)
- kubectl connected to the cluster (`az aks get-credentials`)
- Azure CLI installed and configured

### Initial Setup

```bash
# Set variables
RESOURCE_GROUP="ai200-aks-lab"
AKS_NAME="ai200-aks-cluster"

# Ensure you are connected to the cluster
az aks get-credentials --resource-group $RESOURCE_GROUP --name $AKS_NAME

# Verify connection
kubectl get nodes
```

---

## Lab 1: ConfigMaps and Secrets

### Objective

Create ConfigMaps and Secrets, and consume them in pods as environment variables and volume mounts.

### Step 1.1: Create a ConfigMap

```bash
# Create a ConfigMap from literals
kubectl create configmap app-settings \
  --from-literal=LOG_LEVEL=Information \
  --from-literal=API_ENDPOINT=https://api.example.com \
  --from-literal=MAX_RETRIES=3

# Verify
kubectl get configmap app-settings -o yaml
```

**Expected output:**
```yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: app-settings
data:
  API_ENDPOINT: https://api.example.com
  LOG_LEVEL: Information
  MAX_RETRIES: "3"
```

### Step 1.2: Create a Secret

```bash
# Create a secret
kubectl create secret generic db-credentials \
  --from-literal=DB_USER=appuser \
  --from-literal=DB_PASSWORD='S3cur3P@ss!'

# Verify (values are base64-encoded)
kubectl get secret db-credentials -o yaml

# Decode a value
kubectl get secret db-credentials -o jsonpath='{.data.DB_PASSWORD}' | base64 --decode
echo ""
```

**Expected output:**
```
S3cur3P@ss!
```

### Step 1.3: Deploy a Pod Using ConfigMap and Secret

```bash
cat > /tmp/config-pod.yaml <<'EOF'
apiVersion: v1
kind: Pod
metadata:
  name: config-demo
spec:
  containers:
  - name: demo
    image: mcr.microsoft.com/azuredocs/aci-helloworld
    ports:
    - containerPort: 80
    env:
    # From ConfigMap
    - name: LOG_LEVEL
      valueFrom:
        configMapKeyRef:
          name: app-settings
          key: LOG_LEVEL
    - name: API_ENDPOINT
      valueFrom:
        configMapKeyRef:
          name: app-settings
          key: API_ENDPOINT
    # From Secret
    - name: DB_USER
      valueFrom:
        secretKeyRef:
          name: db-credentials
          key: DB_USER
    - name: DB_PASSWORD
      valueFrom:
        secretKeyRef:
          name: db-credentials
          key: DB_PASSWORD
    volumeMounts:
    - name: config-volume
      mountPath: /etc/config
      readOnly: true
  volumes:
  - name: config-volume
    configMap:
      name: app-settings
EOF

kubectl apply -f /tmp/config-pod.yaml
```

### Step 1.4: Verify the Configuration

```bash
# Wait for the pod to be running
kubectl wait --for=condition=Ready pod/config-demo --timeout=60s

# Check environment variables
kubectl exec config-demo -- env | grep -E "LOG_LEVEL|API_ENDPOINT|DB_USER|DB_PASSWORD"

# Check volume-mounted files
kubectl exec config-demo -- ls /etc/config
kubectl exec config-demo -- cat /etc/config/LOG_LEVEL
```

**Expected output:**
```
LOG_LEVEL=Information
API_ENDPOINT=https://api.example.com
DB_USER=appuser
DB_PASSWORD=S3cur3P@ss!

API_ENDPOINT
LOG_LEVEL
MAX_RETRIES
Information
```

### Step 1.5: Clean Up Lab 1

```bash
kubectl delete pod config-demo
kubectl delete configmap app-settings
kubectl delete secret db-credentials
```

---

## Lab 2: Persistent Storage

### Objective

Create a PersistentVolumeClaim, mount it in a pod, write data, and verify persistence across pod restarts.

### Step 2.1: Create a PVC Using Azure Disk

```bash
cat > /tmp/pvc-disk.yaml <<'EOF'
apiVersion: v1
kind: PersistentVolumeClaim
metadata:
  name: data-disk-pvc
spec:
  accessModes:
  - ReadWriteOnce
  storageClassName: managed-csi
  resources:
    requests:
      storage: 5Gi
EOF

kubectl apply -f /tmp/pvc-disk.yaml

# Check PVC status (should be Pending, then Bound when a pod uses it)
kubectl get pvc data-disk-pvc
```

**Expected output:**
```
NAME            STATUS    VOLUME   CAPACITY   ACCESS MODES   STORAGECLASS   AGE
data-disk-pvc   Pending                                      managed-csi    5s
```

### Step 2.2: Deploy a Pod with the PVC

```bash
cat > /tmp/storage-pod.yaml <<'EOF'
apiVersion: v1
kind: Pod
metadata:
  name: storage-demo
spec:
  containers:
  - name: demo
    image: mcr.microsoft.com/azuredocs/aci-helloworld
    volumeMounts:
    - name: data-volume
      mountPath: /data
  volumes:
  - name: data-volume
    persistentVolumeClaim:
      claimName: data-disk-pvc
EOF

kubectl apply -f /tmp/storage-pod.yaml

# Wait for pod to be ready (disk provisioning takes ~30 seconds)
kubectl wait --for=condition=Ready pod/storage-demo --timeout=120s

# Verify PVC is now Bound
kubectl get pvc data-disk-pvc
```

**Expected output:**
```
NAME            STATUS   VOLUME                                     CAPACITY   ACCESS MODES   STORAGECLASS   AGE
data-disk-pvc   Bound    pvc-abc123-def4-5678-ghij-klmnopqrstuv    5Gi        RWO            managed-csi    30s
```

### Step 2.3: Write Data and Verify Persistence

```bash
# Write data to the persistent volume
kubectl exec storage-demo -- sh -c 'echo "Data written at $(date)" > /data/test.txt'
kubectl exec storage-demo -- cat /data/test.txt

# Delete the pod (data should persist)
kubectl delete pod storage-demo

# Recreate the pod with the same PVC
kubectl apply -f /tmp/storage-pod.yaml
kubectl wait --for=condition=Ready pod/storage-demo --timeout=120s

# Verify data persisted
kubectl exec storage-demo -- cat /data/test.txt
```

**Expected output:**
```
Data written at Thu Apr 17 10:30:00 UTC 2026
```

### Step 2.4: List StorageClasses

```bash
kubectl get storageclass
```

**Expected output:**
```
NAME                    PROVISIONER          RECLAIMPOLICY   VOLUMEBINDINGMODE      AGE
azurefile-csi           file.csi.azure.com   Delete          Immediate              1h
azurefile-csi-premium   file.csi.azure.com   Delete          Immediate              1h
managed-csi (default)   disk.csi.azure.com   Delete          WaitForFirstConsumer   1h
managed-csi-premium     disk.csi.azure.com   Delete          WaitForFirstConsumer   1h
```

### Step 2.5: Clean Up Lab 2

```bash
kubectl delete pod storage-demo
kubectl delete pvc data-disk-pvc
```

---

## Lab 3: Node Pools, Taints, and Resource Management

### Objective

Create a user node pool with taints, deploy workloads with tolerations and nodeSelectors, and configure resource quotas.

### Step 3.1: Create a User Node Pool with a Taint

```bash
az aks nodepool add \
  --resource-group $RESOURCE_GROUP \
  --cluster-name $AKS_NAME \
  --name workerpool \
  --node-count 1 \
  --node-vm-size Standard_DS2_v2 \
  --mode User \
  --labels pool=worker \
  --node-taints "dedicated=worker:NoSchedule"

# Verify node pools
az aks nodepool list \
  --resource-group $RESOURCE_GROUP \
  --cluster-name $AKS_NAME \
  --output table
```

**Expected output:**
```
Name        OsType    VmSize            Count    Mode
----------  --------  ----------------  -------  ------
nodepool1   Linux     Standard_DS2_v2   2        System
workerpool  Linux     Standard_DS2_v2   1        User
```

### Step 3.2: Deploy a Pod with Toleration and nodeSelector

```bash
cat > /tmp/tainted-pod.yaml <<'EOF'
apiVersion: v1
kind: Pod
metadata:
  name: worker-app
spec:
  nodeSelector:
    pool: worker
  tolerations:
  - key: "dedicated"
    operator: "Equal"
    value: "worker"
    effect: "NoSchedule"
  containers:
  - name: app
    image: mcr.microsoft.com/azuredocs/aci-helloworld
    resources:
      requests:
        cpu: "100m"
        memory: "128Mi"
      limits:
        cpu: "250m"
        memory: "256Mi"
EOF

kubectl apply -f /tmp/tainted-pod.yaml
kubectl wait --for=condition=Ready pod/worker-app --timeout=120s

# Verify the pod is on the worker node
kubectl get pod worker-app -o wide
```

**Expected output (node name will contain "workerpool"):**
```
NAME         READY   STATUS    RESTARTS   AGE   IP          NODE
worker-app   1/1     Running   0          15s   10.x.x.x    aks-workerpool-12345678-vmss000000
```

### Step 3.3: Create a Namespace with ResourceQuota

```bash
# Create namespace
kubectl create namespace limited

# Apply ResourceQuota
cat > /tmp/quota.yaml <<'EOF'
apiVersion: v1
kind: ResourceQuota
metadata:
  name: compute-quota
  namespace: limited
spec:
  hard:
    requests.cpu: "1"
    requests.memory: "1Gi"
    limits.cpu: "2"
    limits.memory: "2Gi"
    pods: "5"
EOF

kubectl apply -f /tmp/quota.yaml

# View quota
kubectl describe resourcequota compute-quota -n limited
```

**Expected output:**
```
Name:            compute-quota
Namespace:       limited
Resource         Used   Hard
--------         ----   ----
limits.cpu       0      2
limits.memory    0      2Gi
pods             0      5
requests.cpu     0      1
requests.memory  0      1Gi
```

### Step 3.4: Deploy a Pod Within the Quota

```bash
cat > /tmp/quota-pod.yaml <<'EOF'
apiVersion: v1
kind: Pod
metadata:
  name: quota-demo
  namespace: limited
spec:
  containers:
  - name: app
    image: mcr.microsoft.com/azuredocs/aci-helloworld
    resources:
      requests:
        cpu: "200m"
        memory: "256Mi"
      limits:
        cpu: "400m"
        memory: "512Mi"
EOF

kubectl apply -f /tmp/quota-pod.yaml

# Check quota usage
kubectl describe resourcequota compute-quota -n limited
```

**Expected output (Used column now shows resource usage):**
```
Resource         Used    Hard
--------         ----    ----
limits.cpu       400m    2
limits.memory    512Mi   2Gi
pods             1       5
requests.cpu     200m    1
requests.memory  256Mi   1Gi
```

### Step 3.5: Clean Up Lab 3

```bash
kubectl delete pod worker-app
kubectl delete namespace limited
az aks nodepool delete \
  --resource-group $RESOURCE_GROUP \
  --cluster-name $AKS_NAME \
  --name workerpool \
  --yes
```

---

## Cleanup

```bash
# Clean up temporary files
rm -f /tmp/config-pod.yaml /tmp/pvc-disk.yaml /tmp/storage-pod.yaml
rm -f /tmp/tainted-pod.yaml /tmp/quota.yaml /tmp/quota-pod.yaml
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | ConfigMap and Secret creation, environment variable injection, volume mounts, decoding secrets |
| Lab 2 | PVC creation, Azure Disk dynamic provisioning, data persistence across pod restarts, StorageClass listing |
| Lab 3 | User node pools, taints and tolerations, nodeSelector, ResourceQuota enforcement |
