# Hands-On Labs - AKS Deployment

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- kubectl installed (`az aks install-cli`)
- A terminal (bash, zsh, or PowerShell)

### Initial Setup

```bash
# Set variables used across all labs
RESOURCE_GROUP="ai200-aks-lab"
LOCATION="eastus"
ACR_NAME="ai200acr$RANDOM"
AKS_NAME="ai200-aks-cluster"

# Create the resource group
az group create --name $RESOURCE_GROUP --location $LOCATION
```

**Expected output:**
```json
{
  "id": "/subscriptions/.../resourceGroups/ai200-aks-lab",
  "location": "eastus",
  "name": "ai200-aks-lab",
  "properties": {
    "provisioningState": "Succeeded"
  }
}
```

---

## Lab 1: Create an AKS Cluster and Deploy an Application

### Objective

Create an ACR, build a container image, create an AKS cluster, and deploy the application using kubectl.

### Step 1.1: Create an ACR and Build an Image

```bash
# Create a container registry
az acr create \
  --resource-group $RESOURCE_GROUP \
  --name $ACR_NAME \
  --sku Standard

# Create a sample Dockerfile
mkdir -p /tmp/aks-lab && cd /tmp/aks-lab

cat > Dockerfile <<'EOF'
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
RUN dotnet new webapi -n AksDemo --no-https
WORKDIR /src/AksDemo
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AksDemo.dll"]
EOF

# Build the image in ACR
az acr build --registry $ACR_NAME --image aksdemo:v1 .

# Verify the image
az acr repository list --name $ACR_NAME --output table
```

**Expected output:**
```
Result
--------
aksdemo
```

### Step 1.2: Create an AKS Cluster

```bash
# Create a 2-node AKS cluster with managed identity
az aks create \
  --resource-group $RESOURCE_GROUP \
  --name $AKS_NAME \
  --node-count 2 \
  --generate-ssh-keys \
  --enable-managed-identity \
  --attach-acr $ACR_NAME
```

**Expected output (truncated):**
```json
{
  "agentPoolProfiles": [
    {
      "count": 2,
      "name": "nodepool1",
      "vmSize": "Standard_DS2_v2"
    }
  ],
  "kubernetesVersion": "1.29.x",
  "provisioningState": "Succeeded"
}
```

**Note:** Cluster creation takes 5-10 minutes.

### Step 1.3: Connect to the Cluster

```bash
# Get cluster credentials
az aks get-credentials \
  --resource-group $RESOURCE_GROUP \
  --name $AKS_NAME

# Verify connection
kubectl get nodes
```

**Expected output:**
```
NAME                                STATUS   ROLES    AGE   VERSION
aks-nodepool1-12345678-vmss000000   Ready    <none>   5m    v1.29.x
aks-nodepool1-12345678-vmss000001   Ready    <none>   5m    v1.29.x
```

### Step 1.4: Deploy the Application

```bash
# Get the ACR login server
ACR_LOGIN_SERVER=$(az acr show --name $ACR_NAME --query loginServer -o tsv)

# Create a deployment YAML
cat > /tmp/aks-lab/deployment.yaml <<EOF
apiVersion: apps/v1
kind: Deployment
metadata:
  name: aksdemo
  labels:
    app: aksdemo
spec:
  replicas: 3
  selector:
    matchLabels:
      app: aksdemo
  template:
    metadata:
      labels:
        app: aksdemo
    spec:
      containers:
      - name: aksdemo
        image: ${ACR_LOGIN_SERVER}/aksdemo:v1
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
  name: aksdemo-service
spec:
  type: LoadBalancer
  selector:
    app: aksdemo
  ports:
  - protocol: TCP
    port: 80
    targetPort: 80
EOF

# Apply the manifests
kubectl apply -f /tmp/aks-lab/deployment.yaml
```

**Expected output:**
```
deployment.apps/aksdemo created
service/aksdemo-service created
```

### Step 1.5: Verify the Deployment

```bash
# Check pods
kubectl get pods

# Check the service (wait for EXTERNAL-IP)
kubectl get svc aksdemo-service --watch
# Press Ctrl+C once EXTERNAL-IP appears
```

**Expected output:**
```
NAME              READY   STATUS    RESTARTS   AGE
aksdemo-abc123    1/1     Running   0          30s
aksdemo-def456    1/1     Running   0          30s
aksdemo-ghi789    1/1     Running   0          30s

NAME              TYPE           CLUSTER-IP   EXTERNAL-IP   PORT(S)        AGE
aksdemo-service   LoadBalancer   10.0.x.x     20.x.x.x      80:31234/TCP   60s
```

```bash
# Test the application
EXTERNAL_IP=$(kubectl get svc aksdemo-service -o jsonpath='{.status.loadBalancer.ingress[0].ip}')
curl "http://$EXTERNAL_IP/weatherforecast" 2>/dev/null | python3 -m json.tool
```

---

## Lab 2: Rolling Updates and Rollbacks

### Objective

Perform a rolling update to a new version, observe the rollout, and practice rollback.

### Step 2.1: Build a Second Image Version

```bash
cd /tmp/aks-lab

# Build v2
az acr build --registry $ACR_NAME --image aksdemo:v2 .
```

### Step 2.2: Perform a Rolling Update

```bash
# Update the deployment image
kubectl set image deployment/aksdemo aksdemo=${ACR_LOGIN_SERVER}/aksdemo:v2

# Watch the rollout
kubectl rollout status deployment/aksdemo
```

**Expected output:**
```
Waiting for deployment "aksdemo" rollout to finish: 1 out of 3 new replicas have been updated...
Waiting for deployment "aksdemo" rollout to finish: 2 out of 3 new replicas have been updated...
Waiting for deployment "aksdemo" rollout to finish: 3 out of 3 new replicas have been updated...
deployment "aksdemo" successfully rolled out
```

### Step 2.3: View Rollout History

```bash
kubectl rollout history deployment/aksdemo
```

**Expected output:**
```
deployment.apps/aksdemo
REVISION  CHANGE-CAUSE
1         <none>
2         <none>
```

### Step 2.4: Rollback to Previous Version

```bash
# Rollback to revision 1
kubectl rollout undo deployment/aksdemo

# Verify the rollback
kubectl rollout status deployment/aksdemo

# Confirm the image is back to v1
kubectl describe deployment aksdemo | grep Image
```

**Expected output:**
```
    Image:      ai200acr12345.azurecr.io/aksdemo:v1
```

---

## Lab 3: Namespaces and Scaling

### Objective

Create namespaces, deploy to them, and configure pod autoscaling.

### Step 3.1: Create Namespaces

```bash
# Create staging namespace
kubectl create namespace staging

# Create production namespace
kubectl create namespace production

# List namespaces
kubectl get namespaces
```

**Expected output:**
```
NAME              STATUS   AGE
default           Active   30m
kube-node-lease   Active   30m
kube-public       Active   30m
kube-system       Active   30m
production        Active   5s
staging           Active   10s
```

### Step 3.2: Deploy to a Namespace

```bash
# Deploy to staging
kubectl apply -f /tmp/aks-lab/deployment.yaml -n staging

# Verify pods in staging
kubectl get pods -n staging

# Verify pods in default (still running)
kubectl get pods -n default
```

### Step 3.3: Scale the Deployment

```bash
# Manual scale to 5 replicas
kubectl scale deployment aksdemo --replicas=5 -n staging

# Watch pods scale up
kubectl get pods -n staging --watch
# Press Ctrl+C once all pods are Running
```

**Expected output:**
```
NAME              READY   STATUS    RESTARTS   AGE
aksdemo-abc123    1/1     Running   0          2m
aksdemo-def456    1/1     Running   0          2m
aksdemo-ghi789    1/1     Running   0          2m
aksdemo-jkl012    1/1     Running   0          10s
aksdemo-mno345    1/1     Running   0          10s
```

### Step 3.4: Configure Horizontal Pod Autoscaler

```bash
# Create HPA -- scales between 2 and 10 pods based on CPU
kubectl autoscale deployment aksdemo \
  --min=2 --max=10 --cpu-percent=50 \
  -n staging

# Check HPA status
kubectl get hpa -n staging
```

**Expected output:**
```
NAME      REFERENCE            TARGETS   MINPODS   MAXPODS   REPLICAS   AGE
aksdemo   Deployment/aksdemo   2%/50%    2         10        5          15s
```

### Step 3.5: Enable Cluster Autoscaler

```bash
# Enable cluster autoscaler on the default node pool
az aks update \
  --resource-group $RESOURCE_GROUP \
  --name $AKS_NAME \
  --enable-cluster-autoscaler \
  --min-count 2 \
  --max-count 5

echo "Cluster autoscaler enabled: min=2, max=5 nodes"
```

---

## Cleanup

```bash
# Delete the entire resource group
az group delete --name $RESOURCE_GROUP --yes --no-wait

# Clean up local files
rm -rf /tmp/aks-lab

# Remove the kubeconfig context
kubectl config delete-context $AKS_NAME

echo "Cleanup initiated. Resource group deletion runs in the background."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | ACR creation, image build, AKS cluster creation, ACR attachment, kubectl apply, Service exposure |
| Lab 2 | Rolling updates with `kubectl set image`, rollout status, rollout history, rollback with `kubectl rollout undo` |
| Lab 3 | Namespace creation, cross-namespace deployment, manual scaling, HPA, cluster autoscaler |
