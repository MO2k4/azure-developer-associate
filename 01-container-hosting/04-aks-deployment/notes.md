# AKS Deployment - Study Notes

## 1. Azure Kubernetes Service (AKS) Overview

### What is AKS?

Azure Kubernetes Service is a managed Kubernetes container orchestration service. Azure manages the control plane (API server, etcd, scheduler, controller manager) at no charge. You pay only for the agent nodes (VMs) that run your workloads.

### AKS Architecture

| Component | Managed By | Description |
|-----------|-----------|-------------|
| **Control plane** | Azure (free) | API server, etcd, scheduler, controller manager |
| **Node pools** | You (VM cost) | VMs that run your containerized workloads |
| **Kubelet** | Azure (on nodes) | Agent that ensures containers run in pods |
| **kube-proxy** | Azure (on nodes) | Network proxy for service networking |

**Exam tip:** You never see or manage the control plane directly. Azure handles patching, scaling, and HA for the control plane. You manage node pools and workloads.

### AKS vs Container Apps vs ACI

| Feature | AKS | Container Apps | ACI |
|---------|-----|----------------|-----|
| Kubernetes API access | Yes | No | No |
| Scale to zero | With KEDA add-on | Built-in | N/A |
| Custom operators / CRDs | Yes | No | No |
| StatefulSets / DaemonSets | Yes | No | No |
| Control plane management | Azure-managed | Fully abstracted | Fully abstracted |
| Pricing | Per-node (VM cost) | Per-second (replicas) | Per-second (CPU + memory) |
| Best for | Complex orchestration | Microservices, event-driven | Simple, isolated containers |

**Exam tip:** If a question mentions needing Kubernetes API access, custom operators, StatefulSets, DaemonSets, or direct cluster control, the answer is AKS. Container Apps is for when you want Kubernetes-style features without Kubernetes complexity.

---

## 2. Creating an AKS Cluster

### Azure CLI Cluster Creation

```bash
# Create a resource group
az group create --name myRG --location eastus

# Create an AKS cluster with default settings
az aks create \
  --resource-group myRG \
  --name myAKSCluster \
  --node-count 3 \
  --generate-ssh-keys \
  --enable-managed-identity
```

### Key Cluster Creation Options

| Parameter | Default | Description |
|-----------|---------|-------------|
| `--node-count` | 3 | Number of nodes in the default node pool |
| `--node-vm-size` | Standard_DS2_v2 | VM size for nodes |
| `--kubernetes-version` | Latest stable | Kubernetes version |
| `--network-plugin` | kubenet | Network plugin (kubenet or azure) |
| `--enable-managed-identity` | (none) | Uses managed identity for cluster operations |
| `--enable-addons` | (none) | Comma-separated add-ons (monitoring, http_application_routing, etc.) |
| `--zones` | (none) | Availability zones for node pools |
| `--max-pods` | 110 (kubenet) / 30 (azure) | Max pods per node |

### Network Plugins

| Plugin | Description | Max Pods Default | Use Case |
|--------|-------------|-----------------|----------|
| **kubenet** | Nodes get an IP from the Azure VNet subnet; pods get IPs from a logically different address space via NAT | 110 | Simple deployments, conserve IP addresses |
| **Azure CNI** | Every pod gets an IP from the VNet subnet directly | 30 | Pods need direct VNet connectivity, integration with Azure services |
| **Azure CNI Overlay** | Pods get IPs from a private CIDR overlay network | 250 | Large-scale deployments, conserve VNet IPs |

**Exam tip:** Azure CNI gives pods direct VNet IP addresses, which means they are directly reachable from other Azure resources. Kubenet uses NAT, so pods are not directly addressable from the VNet. If a question asks about pods communicating directly with Azure VNet resources, the answer is Azure CNI.

### Identity Options

| Identity | Description | Use Case |
|----------|-------------|----------|
| **System-assigned managed identity** | Auto-created, tied to cluster lifecycle | Default, simplest option |
| **User-assigned managed identity** | Pre-created, survives cluster deletion | Shared identity across resources |
| **Service principal** | Azure AD app registration | Legacy; managed identity preferred |

---

## 3. Connecting to an AKS Cluster

### Get Credentials

```bash
# Download cluster credentials to ~/.kube/config
az aks get-credentials \
  --resource-group myRG \
  --name myAKSCluster

# Verify connection
kubectl get nodes
```

**Exam tip:** `az aks get-credentials` merges the cluster config into your local kubeconfig file. After running this, `kubectl` commands target your AKS cluster.

### kubectl Basics

```bash
# View cluster info
kubectl cluster-info

# List nodes
kubectl get nodes

# List all resources in all namespaces
kubectl get all --all-namespaces

# Describe a specific resource
kubectl describe node <node-name>
```

---

## 4. Kubernetes Core Objects

### Pods

A Pod is the smallest deployable unit in Kubernetes. It wraps one or more containers that share networking and storage.

- Pods are ephemeral -- they can be terminated and recreated at any time
- Containers in a pod share localhost network and can communicate via `localhost:<port>`
- Pods get a unique IP address within the cluster
- You rarely create pods directly; you use Deployments

```yaml
apiVersion: v1
kind: Pod
metadata:
  name: my-pod
  labels:
    app: myapp
spec:
  containers:
  - name: myapp
    image: myregistry.azurecr.io/myapp:v1
    ports:
    - containerPort: 80
    resources:
      requests:
        cpu: "250m"
        memory: "128Mi"
      limits:
        cpu: "500m"
        memory: "256Mi"
```

### Deployments

A Deployment manages a set of identical pods (ReplicaSet). It provides declarative updates, rollbacks, and scaling.

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: myapp-deployment
  labels:
    app: myapp
spec:
  replicas: 3
  selector:
    matchLabels:
      app: myapp
  template:
    metadata:
      labels:
        app: myapp
    spec:
      containers:
      - name: myapp
        image: myregistry.azurecr.io/myapp:v1
        ports:
        - containerPort: 80
        resources:
          requests:
            cpu: "250m"
            memory: "128Mi"
          limits:
            cpu: "500m"
            memory: "256Mi"
```

Key Deployment fields:

| Field | Description |
|-------|-------------|
| `spec.replicas` | Desired number of pod instances |
| `spec.selector.matchLabels` | Labels used to identify which pods belong to this Deployment |
| `spec.template` | Pod template -- defines the pod specification |
| `spec.strategy` | Update strategy (RollingUpdate or Recreate) |

### Update Strategies

| Strategy | Behavior | Use Case |
|----------|----------|----------|
| **RollingUpdate** (default) | Gradually replaces old pods with new ones | Zero-downtime deployments |
| **Recreate** | Kills all old pods first, then creates new ones | When you cannot run two versions simultaneously |

RollingUpdate parameters:
- `maxSurge` -- max extra pods above desired count during update (default 25%)
- `maxUnavailable` -- max pods that can be unavailable during update (default 25%)

### Services

A Service provides stable networking for a set of pods. Pods are ephemeral but Services give them a consistent IP and DNS name.

| Service Type | Description | Use Case |
|-------------|-------------|----------|
| **ClusterIP** (default) | Internal cluster IP only | Service-to-service communication |
| **NodePort** | Exposes on each node's IP at a static port | Development, testing |
| **LoadBalancer** | Provisions an Azure Load Balancer with a public IP | Expose to internet |

```yaml
apiVersion: v1
kind: Service
metadata:
  name: myapp-service
spec:
  type: LoadBalancer
  selector:
    app: myapp
  ports:
  - protocol: TCP
    port: 80
    targetPort: 80
```

**Exam tip:** `ClusterIP` is the default Service type. If you need external access, use `LoadBalancer` (creates an Azure public IP and load balancer) or an Ingress controller. `NodePort` is rarely used in production.

### Namespaces

Namespaces provide logical isolation within a cluster. They are useful for separating environments, teams, or applications.

```bash
# List namespaces
kubectl get namespaces

# Create a namespace
kubectl create namespace staging

# Deploy to a specific namespace
kubectl apply -f deployment.yaml --namespace staging

# Set default namespace for kubectl
kubectl config set-context --current --namespace=staging
```

Default namespaces:
- `default` -- resources with no namespace specified
- `kube-system` -- Kubernetes system components
- `kube-public` -- publicly accessible resources
- `kube-node-lease` -- node heartbeat data

---

## 5. ACR Integration with AKS

### Attach ACR to AKS

The recommended way to pull images from ACR in AKS is to attach the registry. This grants the AKS managed identity the `AcrPull` role on the registry.

```bash
# Attach ACR to AKS (grants AcrPull role)
az aks update \
  --resource-group myRG \
  --name myAKSCluster \
  --attach-acr myACR

# Verify the attachment
az aks check-acr \
  --resource-group myRG \
  --name myAKSCluster \
  --acr myACR.azurecr.io
```

**Exam tip:** `az aks update --attach-acr` is the simplest and recommended method. It assigns the `AcrPull` role to the AKS cluster's managed identity. No image pull secrets needed.

### Alternative: Image Pull Secret

If you cannot use managed identity (e.g., cross-tenant), create a Kubernetes secret:

```bash
kubectl create secret docker-registry acr-secret \
  --docker-server=myACR.azurecr.io \
  --docker-username=<sp-id> \
  --docker-password=<sp-secret>
```

Then reference it in the pod spec:

```yaml
spec:
  imagePullSecrets:
  - name: acr-secret
  containers:
  - name: myapp
    image: myACR.azurecr.io/myapp:v1
```

---

## 6. Deploying Applications with kubectl

### Apply YAML Manifests

```bash
# Apply a deployment
kubectl apply -f deployment.yaml

# Apply all YAML files in a directory
kubectl apply -f ./manifests/

# Delete resources defined in a file
kubectl delete -f deployment.yaml
```

### Imperative Commands (Quick Operations)

```bash
# Create a deployment imperatively
kubectl create deployment myapp --image=myACR.azurecr.io/myapp:v1 --replicas=3

# Expose a deployment as a LoadBalancer service
kubectl expose deployment myapp --type=LoadBalancer --port=80 --target-port=80

# Scale a deployment
kubectl scale deployment myapp --replicas=5

# Update the image (triggers rolling update)
kubectl set image deployment/myapp myapp=myACR.azurecr.io/myapp:v2

# View rollout status
kubectl rollout status deployment/myapp

# Rollback to previous version
kubectl rollout undo deployment/myapp

# Rollback to a specific revision
kubectl rollout undo deployment/myapp --to-revision=2
```

**Exam tip:** `kubectl apply -f` is declarative (you declare the desired state). `kubectl create` is imperative (you tell it what to do). Declarative is preferred for production. Know both for the exam.

---

## 7. Scaling AKS

### Manual Scaling

```bash
# Scale the number of nodes in a node pool
az aks scale \
  --resource-group myRG \
  --name myAKSCluster \
  --node-count 5

# Scale a deployment (pods)
kubectl scale deployment myapp --replicas=10
```

### Cluster Autoscaler

Automatically adjusts the number of nodes based on pending pods.

```bash
# Enable cluster autoscaler on the default node pool
az aks update \
  --resource-group myRG \
  --name myAKSCluster \
  --enable-cluster-autoscaler \
  --min-count 1 \
  --max-count 10
```

### Horizontal Pod Autoscaler (HPA)

Automatically scales pods based on CPU/memory utilization or custom metrics.

```bash
# Create an HPA that scales based on CPU
kubectl autoscale deployment myapp \
  --min=2 --max=20 --cpu-percent=50
```

```yaml
apiVersion: autoscaling/v2
kind: HorizontalPodAutoscaler
metadata:
  name: myapp-hpa
spec:
  scaleTargetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: myapp
  minReplicas: 2
  maxReplicas: 20
  metrics:
  - type: Resource
    resource:
      name: cpu
      target:
        type: Utilization
        averageUtilization: 50
```

**Exam tip:** Cluster autoscaler scales nodes. HPA scales pods. They work together: HPA creates more pods, and if there are not enough nodes, the cluster autoscaler adds nodes.

---

## 8. AKS Networking Basics

### DNS and Service Discovery

Every Service gets a DNS name: `<service-name>.<namespace>.svc.cluster.local`

```bash
# From within a pod, you can reach a service by name
curl http://myapp-service.default.svc.cluster.local
# Or simply (within the same namespace)
curl http://myapp-service
```

### Ingress

An Ingress resource manages external HTTP/HTTPS access to services. It requires an Ingress controller (e.g., NGINX or Azure Application Gateway).

```yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: myapp-ingress
  annotations:
    nginx.ingress.kubernetes.io/rewrite-target: /
spec:
  ingressClassName: nginx
  rules:
  - host: myapp.example.com
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: myapp-service
            port:
              number: 80
```

### Azure Load Balancer Integration

When you create a Service of type `LoadBalancer`, AKS automatically provisions an Azure Load Balancer:

- **Standard Load Balancer** is the default (supports availability zones, outbound rules)
- A public IP is auto-assigned
- Health probes are auto-configured

---

## 9. Deployment Workflow Summary

1. Build and push image to ACR: `az acr build --registry myACR --image myapp:v1 .`
2. Attach ACR to AKS: `az aks update --attach-acr myACR`
3. Get cluster credentials: `az aks get-credentials --name myAKSCluster`
4. Apply YAML manifest: `kubectl apply -f deployment.yaml`
5. Expose with a Service: `kubectl apply -f service.yaml`
6. Verify: `kubectl get pods,svc`
7. Scale: `kubectl scale deployment myapp --replicas=5` or enable autoscaler
