# AI-200 Migration — Chunk 2: Container Hosting (Learning Path 1)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Create full study content for AKS (3 topics), expand Container Apps with KEDA/revisions/health probes, and narrow App Service to container-only focus.

**Architecture:** Three new AKS topics get the full 5-file treatment (notes, cheat sheet, practice questions, hands-on lab, code examples). Two existing topics get targeted updates. All C# for code examples.

**Tech Stack:** Markdown, C#, Azure CLI, kubectl

**Dependencies:** Chunk 1 (Foundation) must be completed first — it creates the directory structure and migrates existing content.

---

## Task Block 1: AKS Deployment (04-aks-deployment/)

### Step 1.1 — Write `01-container-hosting/04-aks-deployment/notes.md`

- [ ] Create `01-container-hosting/04-aks-deployment/notes.md`

```markdown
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
```

### Step 1.2 — Write `01-container-hosting/04-aks-deployment/cheat-sheet.md`

- [ ] Create `01-container-hosting/04-aks-deployment/cheat-sheet.md`

```markdown
# Cheat Sheet - AKS Deployment

## AKS Cluster Management - Key CLI Commands

```bash
# Create an AKS cluster
az aks create --resource-group myRG --name myAKS \
  --node-count 3 --generate-ssh-keys --enable-managed-identity

# Create with specific VM size and Kubernetes version
az aks create --resource-group myRG --name myAKS \
  --node-count 3 --node-vm-size Standard_D4s_v3 \
  --kubernetes-version 1.29.0 --generate-ssh-keys

# Create with Azure CNI networking
az aks create --resource-group myRG --name myAKS \
  --node-count 3 --network-plugin azure \
  --vnet-subnet-id <subnet-resource-id>

# Create with monitoring enabled
az aks create --resource-group myRG --name myAKS \
  --node-count 3 --enable-addons monitoring \
  --workspace-resource-id <log-analytics-workspace-id>

# Get cluster credentials (merge into kubeconfig)
az aks get-credentials --resource-group myRG --name myAKS

# Get cluster credentials (admin, bypasses RBAC)
az aks get-credentials --resource-group myRG --name myAKS --admin

# Show cluster details
az aks show --resource-group myRG --name myAKS

# List available Kubernetes versions
az aks get-versions --location eastus --output table

# Upgrade cluster Kubernetes version
az aks upgrade --resource-group myRG --name myAKS --kubernetes-version 1.30.0

# Scale node pool
az aks scale --resource-group myRG --name myAKS --node-count 5

# Enable cluster autoscaler
az aks update --resource-group myRG --name myAKS \
  --enable-cluster-autoscaler --min-count 1 --max-count 10

# Disable cluster autoscaler
az aks update --resource-group myRG --name myAKS \
  --disable-cluster-autoscaler

# Start a stopped cluster
az aks start --resource-group myRG --name myAKS

# Stop a cluster (saves costs)
az aks stop --resource-group myRG --name myAKS

# Delete a cluster
az aks delete --resource-group myRG --name myAKS --yes
```

## ACR Integration

```bash
# Attach ACR to AKS (grants AcrPull role to managed identity)
az aks update --resource-group myRG --name myAKS --attach-acr myACR

# Detach ACR from AKS
az aks update --resource-group myRG --name myAKS --detach-acr myACR

# Verify ACR connectivity
az aks check-acr --resource-group myRG --name myAKS --acr myACR.azurecr.io

# Create image pull secret (alternative to attach-acr)
kubectl create secret docker-registry acr-secret \
  --docker-server=myACR.azurecr.io \
  --docker-username=<sp-id> \
  --docker-password=<sp-secret>
```

## kubectl - Deployments and Services

```bash
# Apply manifest (declarative)
kubectl apply -f deployment.yaml

# Apply all manifests in a directory
kubectl apply -f ./manifests/

# Create deployment (imperative)
kubectl create deployment myapp --image=myACR.azurecr.io/myapp:v1 --replicas=3

# Expose deployment as LoadBalancer
kubectl expose deployment myapp --type=LoadBalancer --port=80 --target-port=80

# Scale deployment
kubectl scale deployment myapp --replicas=5

# Update container image (triggers rolling update)
kubectl set image deployment/myapp myapp=myACR.azurecr.io/myapp:v2

# View rollout status
kubectl rollout status deployment/myapp

# View rollout history
kubectl rollout history deployment/myapp

# Rollback to previous revision
kubectl rollout undo deployment/myapp

# Rollback to specific revision
kubectl rollout undo deployment/myapp --to-revision=2

# Delete resources from file
kubectl delete -f deployment.yaml
```

## kubectl - Inspection and Debugging

```bash
# List pods (all namespaces)
kubectl get pods --all-namespaces

# List pods with more detail
kubectl get pods -o wide

# Describe a pod (events, conditions, containers)
kubectl describe pod <pod-name>

# View pod logs
kubectl logs <pod-name>

# View logs for a specific container in a multi-container pod
kubectl logs <pod-name> -c <container-name>

# Follow logs (tail -f)
kubectl logs <pod-name> --follow

# Execute a command inside a running pod
kubectl exec -it <pod-name> -- /bin/bash

# List services
kubectl get svc

# List deployments
kubectl get deployments

# List all resources
kubectl get all

# Get YAML output of a resource
kubectl get deployment myapp -o yaml
```

## kubectl - Namespaces

```bash
# List namespaces
kubectl get namespaces

# Create a namespace
kubectl create namespace staging

# Deploy to a namespace
kubectl apply -f deployment.yaml -n staging

# Set default namespace
kubectl config set-context --current --namespace=staging

# List pods in a specific namespace
kubectl get pods -n staging
```

## kubectl - Autoscaling

```bash
# Create Horizontal Pod Autoscaler
kubectl autoscale deployment myapp --min=2 --max=20 --cpu-percent=50

# View HPA status
kubectl get hpa

# Describe HPA (shows metrics and events)
kubectl describe hpa myapp

# Delete HPA
kubectl delete hpa myapp
```

---

## Important Defaults

### AKS Cluster Defaults

| Setting | Default |
|---------|---------|
| Node count | 3 |
| Node VM size | Standard_DS2_v2 |
| Network plugin | kubenet |
| Max pods per node (kubenet) | 110 |
| Max pods per node (Azure CNI) | 30 |
| OS disk size | 128 GB |
| Load balancer SKU | Standard |
| Kubernetes version | Latest stable |
| Node OS | Ubuntu Linux |

### Kubernetes Object Defaults

| Object | Default |
|--------|---------|
| Service type | ClusterIP |
| Deployment strategy | RollingUpdate |
| RollingUpdate maxSurge | 25% |
| RollingUpdate maxUnavailable | 25% |
| Pod restart policy | Always |
| Namespace | default |

---

## Common Exam Gotchas and Tips

### AKS Cluster Gotchas

1. **Control plane is free.** You pay only for agent node VMs, storage, and networking.
2. **`az aks get-credentials`** merges kubeconfig -- it does not replace it. Use `--overwrite-existing` to replace.
3. **Cluster autoscaler scales nodes; HPA scales pods.** They work together.
4. **`az aks stop`** stops the cluster to save costs. The control plane is deallocated. You cannot access the API server while stopped.
5. **`--attach-acr` is the recommended ACR integration.** It assigns AcrPull to the cluster's managed identity. No secrets needed.
6. **Managed identity is preferred over service principal.** Service principal secrets expire; managed identities do not.

### Kubernetes Object Gotchas

1. **Pods are ephemeral.** Never create standalone pods in production; use Deployments.
2. **Labels and selectors must match.** The Deployment's `selector.matchLabels` must match the pod template's `metadata.labels`.
3. **Service `selector` matches pod labels**, not Deployment labels.
4. **`kubectl apply -f` is declarative; `kubectl create` is imperative.** Apply is idempotent (safe to run repeatedly). Create fails if the resource exists.
5. **RollingUpdate is the default strategy.** Recreate kills all pods first -- use when you cannot run two versions simultaneously.
6. **`ClusterIP` is the default Service type.** If the question says "expose to the internet," use `LoadBalancer`.
7. **Namespace isolation is logical, not network-level.** Pods in different namespaces can communicate unless Network Policies restrict them.

### Scaling Gotchas

1. **HPA requires metrics-server** to be running (installed by default in AKS).
2. **HPA and manual scaling conflict.** If you set `kubectl scale` while HPA is active, HPA will override your manual setting.
3. **Cluster autoscaler respects `min-count` and `max-count`.** It will not scale below min or above max.
4. **Pending pods trigger scale-up.** If pods cannot be scheduled due to insufficient resources, the cluster autoscaler adds nodes.

---

## Network Plugin Comparison

| Feature | kubenet | Azure CNI | Azure CNI Overlay |
|---------|---------|-----------|-------------------|
| Pod IPs from VNet | No (NAT) | Yes | No (overlay CIDR) |
| Max pods default | 110 | 30 | 250 |
| VNet IP consumption | Low | High | Low |
| Direct pod-to-VNet routing | No | Yes | No |
| Network Policy support | Calico only | Azure + Calico | Azure + Calico |
| Best for | Simple, small clusters | VNet integration | Large-scale clusters |

## Service Type Comparison

| Type | Scope | Azure Resource | Use Case |
|------|-------|----------------|----------|
| ClusterIP | Internal only | None | Service-to-service |
| NodePort | Node IP + static port | None | Dev/test |
| LoadBalancer | Public/internal | Azure Load Balancer | Production external access |
| ExternalName | DNS alias | None | Map to external DNS |
```

### Step 1.3 — Write `01-container-hosting/04-aks-deployment/practice-questions.md`

- [ ] Create `01-container-hosting/04-aks-deployment/practice-questions.md`

```markdown
# Practice Questions - AKS Deployment

## Question 1 - AKS Cluster Creation

You need to create an AKS cluster that allows pods to receive IP addresses directly from an Azure Virtual Network subnet. Which network plugin should you use?

- A) kubenet
- B) Azure CNI
- C) Calico
- D) Flannel

<details>
<summary>Answer</summary>

**B) Azure CNI**

Azure CNI assigns each pod an IP address directly from the Azure VNet subnet. This means pods are directly routable from other Azure resources in the same VNet. Kubenet uses NAT and assigns pod IPs from a separate address space. Calico is a network policy provider, not a network plugin. Flannel is not a supported AKS network plugin.

</details>

---

## Question 2 - ACR Integration

You have an AKS cluster using a system-assigned managed identity and an Azure Container Registry. You need to configure AKS to pull images from ACR without managing credentials. What should you do?

- A) Enable the ACR admin account and create a Kubernetes secret
- B) Run `az aks update --attach-acr` to attach the registry
- C) Create a service principal and store credentials in Key Vault
- D) Configure a webhook in ACR to push images to AKS

<details>
<summary>Answer</summary>

**B) Run `az aks update --attach-acr` to attach the registry**

The `--attach-acr` flag assigns the `AcrPull` role to the AKS cluster's managed identity on the specified ACR. This is the recommended and simplest approach -- no secrets or credentials to manage. The admin account should not be used in production. A service principal would work but is unnecessarily complex. ACR webhooks do not push images to AKS.

</details>

---

## Question 3 - Service Types

You deploy a web application to AKS and need it to be accessible from the internet. Users will access the application via a public URL. Which Kubernetes Service type should you use?

- A) ClusterIP
- B) NodePort
- C) LoadBalancer
- D) ExternalName

<details>
<summary>Answer</summary>

**C) LoadBalancer**

A Service of type `LoadBalancer` provisions an Azure Load Balancer with a public IP address, making the application accessible from the internet. ClusterIP is internal only. NodePort exposes on the node IP at a static port, which is not suitable for production internet access. ExternalName maps a service to an external DNS name.

</details>

---

## Question 4 - Deployment Strategies

You are updating a mission-critical application in AKS. The application cannot have two different versions running simultaneously because it uses an incompatible database schema migration. Which deployment strategy should you use?

- A) RollingUpdate with maxUnavailable=0
- B) RollingUpdate with maxSurge=0
- C) Recreate
- D) Blue/green via multiple Deployments

<details>
<summary>Answer</summary>

**C) Recreate**

The Recreate strategy terminates all existing pods before creating new ones, ensuring that two versions never run simultaneously. RollingUpdate (even with maxSurge=0 or maxUnavailable=0 adjustments) still briefly runs old and new pods concurrently during the transition. Blue/green could work but requires additional configuration and is not a built-in Deployment strategy. Since the question asks about a Deployment strategy and the key requirement is no concurrent versions, Recreate is correct.

</details>

---

## Question 5 - Scaling

Your AKS application experiences variable traffic. During peak hours, pods need CPU-based autoscaling. During traffic spikes, additional nodes may be required. Which two features should you configure together?

- A) Horizontal Pod Autoscaler and cluster autoscaler
- B) Vertical Pod Autoscaler and cluster autoscaler
- C) Horizontal Pod Autoscaler and manual node scaling
- D) KEDA and manual node scaling

<details>
<summary>Answer</summary>

**A) Horizontal Pod Autoscaler and cluster autoscaler**

HPA automatically scales the number of pods based on CPU or memory metrics. When HPA creates more pods than the current nodes can accommodate, the cluster autoscaler detects pending (unschedulable) pods and adds nodes. Together, they handle both pod-level and node-level scaling automatically. VPA adjusts resource requests, not replica count. Manual node scaling would not respond automatically to traffic spikes.

</details>

---

## Question 6 - Namespaces

Your team has development and staging environments. You want to deploy the same application to both environments within a single AKS cluster, using separate configurations. What should you use?

- A) Different Kubernetes clusters
- B) Different node pools
- C) Different namespaces
- D) Different resource groups

<details>
<summary>Answer</summary>

**C) Different namespaces**

Namespaces provide logical isolation within a single cluster. You can deploy the same application with different configurations (via ConfigMaps, Secrets, or different manifests) to separate namespaces (e.g., `dev` and `staging`). Different clusters would work but are more expensive and harder to manage. Node pools control compute resources, not logical isolation. Resource groups are Azure-level, not Kubernetes-level constructs.

</details>

---

## Question 7 - kubectl Commands

You deployed version 1 of your application. After deploying version 2, users report errors. You need to quickly revert to the previous working version. Which command should you run?

- A) `kubectl delete deployment myapp && kubectl apply -f v1.yaml`
- B) `kubectl rollout undo deployment/myapp`
- C) `kubectl set image deployment/myapp myapp=myapp:v1`
- D) `kubectl rollout restart deployment/myapp`

<details>
<summary>Answer</summary>

**B) `kubectl rollout undo deployment/myapp`**

`kubectl rollout undo` reverts a Deployment to the previous revision, which is the fastest way to rollback. While `kubectl set image` to the v1 tag would work, it creates a new revision rather than reverting. Deleting and recreating the deployment causes downtime. `kubectl rollout restart` restarts pods with the current configuration and does not change the image version.

</details>

---

## Question 8 - AKS Identity

You are creating a new AKS cluster. Your organization's security policy requires that credentials used by the cluster do not expire and do not require manual rotation. Which identity type should you use?

- A) Service principal with a long-lived secret
- B) Service principal with certificate authentication
- C) System-assigned managed identity
- D) Azure AD pod identity

<details>
<summary>Answer</summary>

**C) System-assigned managed identity**

System-assigned managed identities are managed by Azure and do not have secrets that expire or need rotation. Service principals have secrets or certificates that expire and must be rotated manually. Managed identity is the recommended identity for AKS clusters. Azure AD pod identity is for pod-level identity, not cluster-level.

</details>

---

## Question 9 - Network Plugins

You are planning an AKS deployment for a large microservices application with 2,000+ pods. The application does not need pods to be directly addressable from the VNet, but you need to conserve VNet IP addresses. Which network plugin is most appropriate?

- A) kubenet
- B) Azure CNI
- C) Azure CNI Overlay
- D) Azure CNI with dynamic IP allocation

<details>
<summary>Answer</summary>

**C) Azure CNI Overlay**

Azure CNI Overlay assigns pod IPs from a private CIDR range (not the VNet subnet), conserving VNet IPs while supporting up to 250 pods per node. At 2,000+ pods, kubenet's default of 110 pods per node would work but Azure CNI Overlay supports larger scale. Standard Azure CNI would consume VNet IPs rapidly at this scale. Azure CNI Overlay is designed for exactly this scenario: large scale with IP conservation.

</details>

---

## Question 10 - Declarative vs Imperative

You manage production Kubernetes manifests in a Git repository. Your CI/CD pipeline applies changes to the AKS cluster. Which kubectl approach should the pipeline use?

- A) `kubectl create -f deployment.yaml`
- B) `kubectl apply -f deployment.yaml`
- C) `kubectl replace -f deployment.yaml`
- D) `kubectl run myapp --image=myapp:v1`

<details>
<summary>Answer</summary>

**B) `kubectl apply -f deployment.yaml`**

`kubectl apply` is the declarative approach. It compares the desired state (YAML file) with the current state and makes necessary changes. It is idempotent -- safe to run multiple times. `kubectl create` fails if the resource already exists. `kubectl replace` requires the resource to exist and replaces it entirely. `kubectl run` is imperative and does not use manifest files. For GitOps and CI/CD pipelines, `apply` is the standard practice.

</details>
```

### Step 1.4 — Write `01-container-hosting/04-aks-deployment/hands-on-lab.md`

- [ ] Create `01-container-hosting/04-aks-deployment/hands-on-lab.md`

```markdown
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
```

### Step 1.5 — Write `01-container-hosting/04-aks-deployment/code-examples/aks-deployment.cs`

- [ ] Create `01-container-hosting/04-aks-deployment/code-examples/aks-deployment.cs`

```csharp
// =============================================================================
// AKS Deployment - C# SDK Examples
// NuGet packages required:
//   - Azure.ResourceManager.ContainerService
//   - Azure.Identity
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerService;
using Azure.ResourceManager.ContainerService.Models;
using Azure.ResourceManager.Resources;

namespace AksDeploymentExamples;

// =============================================================================
// Example 1: Create an AKS Cluster
// =============================================================================
public class CreateAksCluster
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // Define the AKS cluster
        var clusterData = new ContainerServiceManagedClusterData(
            new Azure.Core.AzureLocation("eastus"))
        {
            // Use managed identity (recommended over service principal)
            Identity = new Azure.ResourceManager.Models.ManagedServiceIdentity(
                Azure.ResourceManager.Models.ManagedServiceIdentityType.SystemAssigned),

            // DNS prefix for the cluster API server
            DnsPrefix = "myaks",

            // Kubernetes version
            KubernetesVersion = "1.29.0",

            // Default agent pool (node pool)
            AgentPoolProfiles =
            {
                new ManagedClusterAgentPoolProfile("nodepool1")
                {
                    Count = 3,
                    VmSize = "Standard_DS2_v2",
                    Mode = AgentPoolMode.System,
                    OSSku = ContainerServiceOSSku.Ubuntu,
                    // Enable cluster autoscaler
                    EnableAutoScaling = true,
                    MinCount = 1,
                    MaxCount = 5,
                    // Availability zones for high availability
                    AvailabilityZones = { "1", "2", "3" },
                    MaxPods = 110
                }
            },

            // Network profile
            NetworkProfile = new ContainerServiceNetworkProfile
            {
                NetworkPlugin = ContainerServiceNetworkPlugin.Kubenet,
                ServiceCidr = "10.0.0.0/16",
                DnsServiceIP = System.Net.IPAddress.Parse("10.0.0.10"),
                LoadBalancerSku = ContainerServiceLoadBalancerSku.Standard
            }
        };

        var operation = await resourceGroup
            .GetContainerServiceManagedClusters()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                resourceName: "myAKSCluster",
                data: clusterData);

        var cluster = operation.Value;
        Console.WriteLine($"AKS cluster created: {cluster.Data.Name}");
        Console.WriteLine($"Kubernetes version: {cluster.Data.KubernetesVersion}");
        Console.WriteLine($"FQDN: {cluster.Data.Fqdn}");
        Console.WriteLine($"Node count: {cluster.Data.AgentPoolProfiles[0].Count}");
    }
}

// =============================================================================
// Example 2: Get Cluster Credentials (kubeconfig)
// =============================================================================
public class GetClusterCredentials
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Get user credentials (standard RBAC access)
        var userCredentials = await cluster.GetClusterUserCredentialsAsync();
        foreach (var kubeconfig in userCredentials.Value.Kubeconfigs)
        {
            string kubeconfigContent = System.Text.Encoding.UTF8
                .GetString(kubeconfig.Value);
            Console.WriteLine("User kubeconfig retrieved.");
            Console.WriteLine($"Kubeconfig name: {kubeconfig.Name}");

            // Write to file
            string kubeconfigPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".kube", "config");
            await File.WriteAllTextAsync(kubeconfigPath, kubeconfigContent);
            Console.WriteLine($"Kubeconfig written to: {kubeconfigPath}");
        }

        // Get admin credentials (bypasses RBAC -- use with caution)
        var adminCredentials = await cluster.GetClusterAdminCredentialsAsync();
        Console.WriteLine("Admin kubeconfig retrieved.");
    }
}

// =============================================================================
// Example 3: Manage Node Pools (Add User Pool, Scale)
// =============================================================================
public class ManageNodePools
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Add a user node pool for application workloads
        var userPoolData = new ContainerServiceAgentPoolData
        {
            Count = 2,
            VmSize = "Standard_D4s_v3",
            Mode = AgentPoolMode.User,
            OSSku = ContainerServiceOSSku.Ubuntu,
            EnableAutoScaling = true,
            MinCount = 1,
            MaxCount = 10,
            MaxPods = 110,
            // Labels for node selection in pod specs
            NodeLabels =
            {
                { "workload-type", "compute-intensive" }
            }
        };

        var poolOperation = await cluster
            .GetContainerServiceAgentPools()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                agentPoolName: "userpool",
                data: userPoolData);

        Console.WriteLine($"User node pool created: {poolOperation.Value.Data.Name}");
        Console.WriteLine($"VM size: {poolOperation.Value.Data.VmSize}");
        Console.WriteLine($"Node count: {poolOperation.Value.Data.Count}");

        // List all node pools
        Console.WriteLine("\nAll node pools:");
        await foreach (var pool in cluster.GetContainerServiceAgentPools().GetAllAsync())
        {
            Console.WriteLine($"  {pool.Data.Name}: mode={pool.Data.Mode}, " +
                $"count={pool.Data.Count}, vmSize={pool.Data.VmSize}");
        }
    }
}

// =============================================================================
// Example 4: Attach ACR to AKS Cluster
// =============================================================================
public class AttachAcrToAks
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";
        string acrResourceId =
            $"/subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}" +
            "/providers/Microsoft.ContainerRegistry/registries/myACR";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // Get the AKS cluster
        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Get the cluster's managed identity principal ID
        string principalId = cluster.Data.IdentityProfile != null &&
            cluster.Data.IdentityProfile.ContainsKey("kubeletidentity")
            ? cluster.Data.IdentityProfile["kubeletidentity"].ObjectId.ToString()
            : cluster.Data.Identity.PrincipalId.ToString();

        Console.WriteLine($"Cluster identity principal ID: {principalId}");

        // Note: To complete the ACR attachment, you would assign the AcrPull role
        // to the cluster's identity on the ACR resource. In practice, use:
        //   az aks update --attach-acr myACR
        // The SDK equivalent requires Azure.ResourceManager.Authorization
        // to create a role assignment.

        Console.WriteLine("Use 'az aks update --attach-acr myACR' for the simplest " +
            "ACR attachment. The SDK requires creating a role assignment " +
            "with the AcrPull role.");
    }
}

// =============================================================================
// Example 5: List and Manage AKS Clusters
// =============================================================================
public class AksClusterOperations
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // List all AKS clusters in the resource group
        Console.WriteLine("AKS clusters:");
        await foreach (var cluster in
            resourceGroup.GetContainerServiceManagedClusters().GetAllAsync())
        {
            Console.WriteLine($"  Name: {cluster.Data.Name}");
            Console.WriteLine($"  Location: {cluster.Data.Location}");
            Console.WriteLine($"  Kubernetes version: {cluster.Data.KubernetesVersion}");
            Console.WriteLine($"  Provisioning state: {cluster.Data.ProvisioningState}");
            Console.WriteLine($"  FQDN: {cluster.Data.Fqdn}");
            Console.WriteLine($"  Node pools: {cluster.Data.AgentPoolProfiles.Count}");
            foreach (var pool in cluster.Data.AgentPoolProfiles)
            {
                Console.WriteLine($"    - {pool.Name}: {pool.Count} x {pool.VmSize}");
            }
            Console.WriteLine();
        }

        // Get a specific cluster
        ContainerServiceManagedClusterResource myCluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Stop the cluster (saves costs -- control plane is deallocated)
        await myCluster.StopAsync(WaitUntil.Completed);
        Console.WriteLine("Cluster stopped.");

        // Start the cluster
        await myCluster.StartAsync(WaitUntil.Completed);
        Console.WriteLine("Cluster started.");

        // Upgrade the cluster
        var upgradeData = myCluster.Data;
        upgradeData.KubernetesVersion = "1.30.0";
        await resourceGroup
            .GetContainerServiceManagedClusters()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                resourceName: "myAKSCluster",
                data: upgradeData);
        Console.WriteLine("Cluster upgraded to 1.30.0.");

        // Delete the cluster
        await myCluster.DeleteAsync(WaitUntil.Completed);
        Console.WriteLine("Cluster deleted.");
    }
}

// =============================================================================
// Example 6: Deploy to AKS Using Kubernetes Client (KubernetesClient)
// =============================================================================
// NuGet package: KubernetesClient
// This shows how to interact with the Kubernetes API from C#

/*
using k8s;
using k8s.Models;

public class KubernetesDeployment
{
    public static async Task RunAsync()
    {
        // Load kubeconfig (after running az aks get-credentials)
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new Kubernetes(config);

        // Create a Deployment
        var deployment = new V1Deployment
        {
            Metadata = new V1ObjectMeta
            {
                Name = "myapp",
                Labels = new Dictionary<string, string> { { "app", "myapp" } }
            },
            Spec = new V1DeploymentSpec
            {
                Replicas = 3,
                Selector = new V1LabelSelector
                {
                    MatchLabels = new Dictionary<string, string> { { "app", "myapp" } }
                },
                Template = new V1PodTemplateSpec
                {
                    Metadata = new V1ObjectMeta
                    {
                        Labels = new Dictionary<string, string> { { "app", "myapp" } }
                    },
                    Spec = new V1PodSpec
                    {
                        Containers = new List<V1Container>
                        {
                            new V1Container
                            {
                                Name = "myapp",
                                Image = "myacr.azurecr.io/myapp:v1",
                                Ports = new List<V1ContainerPort>
                                {
                                    new V1ContainerPort(80)
                                },
                                Resources = new V1ResourceRequirements
                                {
                                    Requests = new Dictionary<string, ResourceQuantity>
                                    {
                                        { "cpu", new ResourceQuantity("250m") },
                                        { "memory", new ResourceQuantity("128Mi") }
                                    },
                                    Limits = new Dictionary<string, ResourceQuantity>
                                    {
                                        { "cpu", new ResourceQuantity("500m") },
                                        { "memory", new ResourceQuantity("256Mi") }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };

        var createdDeployment = await client.CreateNamespacedDeploymentAsync(
            deployment, "default");
        Console.WriteLine($"Deployment created: {createdDeployment.Metadata.Name}");

        // Create a LoadBalancer Service
        var service = new V1Service
        {
            Metadata = new V1ObjectMeta { Name = "myapp-service" },
            Spec = new V1ServiceSpec
            {
                Type = "LoadBalancer",
                Selector = new Dictionary<string, string> { { "app", "myapp" } },
                Ports = new List<V1ServicePort>
                {
                    new V1ServicePort
                    {
                        Protocol = "TCP",
                        Port = 80,
                        TargetPort = 80
                    }
                }
            }
        };

        var createdService = await client.CreateNamespacedServiceAsync(
            service, "default");
        Console.WriteLine($"Service created: {createdService.Metadata.Name}");

        // List pods
        var pods = await client.ListNamespacedPodAsync("default",
            labelSelector: "app=myapp");
        Console.WriteLine($"\nPods ({pods.Items.Count}):");
        foreach (var pod in pods.Items)
        {
            Console.WriteLine($"  {pod.Metadata.Name}: " +
                $"{pod.Status.Phase}");
        }

        // Scale the deployment
        var scale = await client.ReadNamespacedDeploymentScaleAsync(
            "myapp", "default");
        scale.Spec.Replicas = 5;
        await client.ReplaceNamespacedDeploymentScaleAsync(
            scale, "myapp", "default");
        Console.WriteLine("\nDeployment scaled to 5 replicas.");
    }
}
*/
```

### Step 1.6 — Update `01-container-hosting/04-aks-deployment/README.md`

- [ ] Update `01-container-hosting/04-aks-deployment/README.md`

```markdown
# AKS Deployment

## Learning Path 1: Container Hosting

### Overview

This module covers deploying applications to Azure Kubernetes Service (AKS). You will learn how to create AKS clusters, deploy applications using kubectl and YAML manifests, integrate with Azure Container Registry, configure Services for networking, use namespaces for logical isolation, and scale workloads with HPA and cluster autoscaler.

### Learning Objectives

After completing this module, you should be able to:

- Create and configure an AKS cluster using Azure CLI
- Connect to an AKS cluster and use kubectl for deployments
- Deploy applications using Deployments, Services, and YAML manifests
- Integrate AKS with Azure Container Registry for image pulling
- Use namespaces for logical isolation of workloads
- Configure scaling with Horizontal Pod Autoscaler and cluster autoscaler
- Perform rolling updates and rollbacks
- Choose the appropriate Kubernetes network plugin

### Exam Relevance

This topic falls under **Learning Path 1: Container Hosting**. Expect questions covering:

- AKS cluster creation options (network plugins, identity, node pools)
- ACR-to-AKS integration (`--attach-acr` vs image pull secrets)
- Kubernetes objects (Deployments, Services, namespaces)
- Scaling strategies (HPA, cluster autoscaler, manual)
- Rolling updates and rollbacks with kubectl

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on AKS deployment |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, defaults, and exam tips |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for cluster creation, deployment, and scaling |
| [code-examples/aks-deployment.cs](code-examples/aks-deployment.cs) | C# SDK examples for AKS management |
```

### Step 1.7 — Commit AKS Deployment topic

- [ ] Stage and commit all files in `01-container-hosting/04-aks-deployment/`

```
Commit message: Add AKS Deployment study content (notes, cheat sheet, practice questions, lab, code examples)
```

---

## Task Block 2: AKS Configuration (05-aks-configuration/)

### Step 2.1 — Write `01-container-hosting/05-aks-configuration/notes.md`

- [ ] Create `01-container-hosting/05-aks-configuration/notes.md`

```markdown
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
```

### Step 2.2 — Write `01-container-hosting/05-aks-configuration/cheat-sheet.md`

- [ ] Create `01-container-hosting/05-aks-configuration/cheat-sheet.md`

```markdown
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
```

### Step 2.3 — Write `01-container-hosting/05-aks-configuration/practice-questions.md`

- [ ] Create `01-container-hosting/05-aks-configuration/practice-questions.md`

```markdown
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
```

### Step 2.4 — Write `01-container-hosting/05-aks-configuration/hands-on-lab.md`

- [ ] Create `01-container-hosting/05-aks-configuration/hands-on-lab.md`

```markdown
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
```

### Step 2.5 — Write `01-container-hosting/05-aks-configuration/code-examples/aks-configuration.cs`

- [ ] Create `01-container-hosting/05-aks-configuration/code-examples/aks-configuration.cs`

```csharp
// =============================================================================
// AKS Configuration - C# SDK Examples (Kubernetes Client)
// NuGet packages required:
//   - KubernetesClient
//   - Azure.Identity
//   - Azure.ResourceManager.ContainerService
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerService;
using Azure.ResourceManager.ContainerService.Models;
using Azure.ResourceManager.Resources;

namespace AksConfigurationExamples;

// =============================================================================
// Example 1: Manage Node Pools with Labels and Taints
// =============================================================================
public class ManageNodePools
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Add a user node pool with labels and taints
        var userPoolData = new ContainerServiceAgentPoolData
        {
            Count = 2,
            VmSize = "Standard_D4s_v3",
            Mode = AgentPoolMode.User,
            OSSku = ContainerServiceOSSku.Ubuntu,
            EnableAutoScaling = true,
            MinCount = 1,
            MaxCount = 5,
            MaxPods = 110,
            // Node labels for nodeSelector targeting
            NodeLabels =
            {
                { "workload-type", "compute" },
                { "team", "backend" }
            },
            // Node taints to repel non-matching pods
            NodeTaints =
            {
                "dedicated=backend:NoSchedule"
            }
        };

        var operation = await cluster
            .GetContainerServiceAgentPools()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                agentPoolName: "backendpool",
                data: userPoolData);

        Console.WriteLine($"Node pool created: {operation.Value.Data.Name}");
        Console.WriteLine($"Labels: {string.Join(", ",
            operation.Value.Data.NodeLabels.Select(l => $"{l.Key}={l.Value}"))}");
        Console.WriteLine($"Taints: {string.Join(", ",
            operation.Value.Data.NodeTaints)}");

        // List all node pools
        Console.WriteLine("\nAll node pools:");
        await foreach (var pool in cluster.GetContainerServiceAgentPools().GetAllAsync())
        {
            Console.WriteLine($"  {pool.Data.Name}:");
            Console.WriteLine($"    Mode: {pool.Data.Mode}");
            Console.WriteLine($"    VM Size: {pool.Data.VmSize}");
            Console.WriteLine($"    Count: {pool.Data.Count}");
            Console.WriteLine($"    Autoscaling: {pool.Data.EnableAutoScaling}");
            if (pool.Data.NodeLabels.Any())
            {
                Console.WriteLine($"    Labels: {string.Join(", ",
                    pool.Data.NodeLabels.Select(l => $"{l.Key}={l.Value}"))}");
            }
            if (pool.Data.NodeTaints.Any())
            {
                Console.WriteLine($"    Taints: {string.Join(", ",
                    pool.Data.NodeTaints)}");
            }
        }
    }
}

// =============================================================================
// Example 2: Enable Key Vault Secrets Store CSI Driver
// =============================================================================
public class EnableKeyVaultIntegration
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Enable the Azure Key Vault Secrets Provider add-on
        var clusterData = cluster.Data;

        // Ensure AddonProfiles dictionary exists
        if (clusterData.AddonProfiles == null)
        {
            clusterData.AddonProfiles = new Dictionary<string,
                ManagedClusterAddonProfile>();
        }

        clusterData.AddonProfiles["azureKeyvaultSecretsProvider"] =
            new ManagedClusterAddonProfile(isEnabled: true)
            {
                Config =
                {
                    { "enableSecretRotation", "true" },
                    { "rotationPollInterval", "2m" }
                }
            };

        var operation = await resourceGroup
            .GetContainerServiceManagedClusters()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                resourceName: "myAKSCluster",
                data: clusterData);

        Console.WriteLine("Key Vault Secrets Provider add-on enabled.");
        Console.WriteLine("Secret rotation: enabled (poll interval: 2m)");
    }
}

// =============================================================================
// Example 3: Working with Kubernetes ConfigMaps (KubernetesClient)
// =============================================================================
/*
using k8s;
using k8s.Models;

public class ConfigMapOperations
{
    public static async Task RunAsync()
    {
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new Kubernetes(config);

        // Create a ConfigMap
        var configMap = new V1ConfigMap
        {
            Metadata = new V1ObjectMeta { Name = "app-config" },
            Data = new Dictionary<string, string>
            {
                { "DATABASE_HOST", "mydb.database.azure.com" },
                { "LOG_LEVEL", "Information" },
                { "MAX_CONNECTIONS", "100" },
                { "appsettings.json", @"{
  ""Logging"": { ""LogLevel"": { ""Default"": ""Information"" } },
  ""AllowedHosts"": ""*""
}" }
            }
        };

        var created = await client.CreateNamespacedConfigMapAsync(
            configMap, "default");
        Console.WriteLine($"ConfigMap created: {created.Metadata.Name}");

        // Read a ConfigMap
        var existing = await client.ReadNamespacedConfigMapAsync(
            "app-config", "default");
        Console.WriteLine("ConfigMap data:");
        foreach (var kvp in existing.Data)
        {
            Console.WriteLine($"  {kvp.Key}: {kvp.Value}");
        }

        // Update a ConfigMap
        existing.Data["LOG_LEVEL"] = "Debug";
        var updated = await client.ReplaceNamespacedConfigMapAsync(
            existing, "app-config", "default");
        Console.WriteLine($"\nConfigMap updated. LOG_LEVEL={updated.Data["LOG_LEVEL"]}");

        // Delete a ConfigMap
        await client.DeleteNamespacedConfigMapAsync("app-config", "default");
        Console.WriteLine("ConfigMap deleted.");
    }
}
*/

// =============================================================================
// Example 4: Working with Kubernetes Secrets (KubernetesClient)
// =============================================================================
/*
using k8s;
using k8s.Models;

public class SecretOperations
{
    public static async Task RunAsync()
    {
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new Kubernetes(config);

        // Create a Secret
        var secret = new V1Secret
        {
            Metadata = new V1ObjectMeta { Name = "db-credentials" },
            Type = "Opaque",
            StringData = new Dictionary<string, string>
            {
                // StringData accepts plain text; Kubernetes base64-encodes it
                { "username", "admin" },
                { "password", "P@ssw0rd123!" },
                { "connection-string",
                    "Server=tcp:mydb.database.azure.com;Database=mydb;" +
                    "User ID=admin;Password=P@ssw0rd123!" }
            }
        };

        var created = await client.CreateNamespacedSecretAsync(
            secret, "default");
        Console.WriteLine($"Secret created: {created.Metadata.Name}");

        // Read and decode a Secret
        var existing = await client.ReadNamespacedSecretAsync(
            "db-credentials", "default");
        Console.WriteLine("Secret data (decoded):");
        foreach (var kvp in existing.Data)
        {
            string decoded = System.Text.Encoding.UTF8.GetString(kvp.Value);
            Console.WriteLine($"  {kvp.Key}: {decoded}");
        }

        // Delete a Secret
        await client.DeleteNamespacedSecretAsync("db-credentials", "default");
        Console.WriteLine("Secret deleted.");
    }
}
*/

// =============================================================================
// Example 5: Working with PersistentVolumeClaims (KubernetesClient)
// =============================================================================
/*
using k8s;
using k8s.Models;

public class PvcOperations
{
    public static async Task RunAsync()
    {
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new Kubernetes(config);

        // Create a PVC using Azure Disk
        var pvc = new V1PersistentVolumeClaim
        {
            Metadata = new V1ObjectMeta { Name = "data-pvc" },
            Spec = new V1PersistentVolumeClaimSpec
            {
                AccessModes = new List<string> { "ReadWriteOnce" },
                StorageClassName = "managed-csi",
                Resources = new V1VolumeResourceRequirements
                {
                    Requests = new Dictionary<string, ResourceQuantity>
                    {
                        { "storage", new ResourceQuantity("10Gi") }
                    }
                }
            }
        };

        var created = await client.CreateNamespacedPersistentVolumeClaimAsync(
            pvc, "default");
        Console.WriteLine($"PVC created: {created.Metadata.Name}");
        Console.WriteLine($"Status: {created.Status.Phase}");

        // Create a pod that uses the PVC
        var pod = new V1Pod
        {
            Metadata = new V1ObjectMeta { Name = "storage-app" },
            Spec = new V1PodSpec
            {
                Containers = new List<V1Container>
                {
                    new V1Container
                    {
                        Name = "app",
                        Image = "myacr.azurecr.io/myapp:v1",
                        VolumeMounts = new List<V1VolumeMount>
                        {
                            new V1VolumeMount
                            {
                                Name = "data-volume",
                                MountPath = "/data"
                            }
                        }
                    }
                },
                Volumes = new List<V1Volume>
                {
                    new V1Volume
                    {
                        Name = "data-volume",
                        PersistentVolumeClaim = new V1PersistentVolumeClaimVolumeSource
                        {
                            ClaimName = "data-pvc"
                        }
                    }
                }
            }
        };

        await client.CreateNamespacedPodAsync(pod, "default");
        Console.WriteLine("Pod with PVC created.");

        // List PVCs
        var pvcs = await client.ListNamespacedPersistentVolumeClaimAsync("default");
        Console.WriteLine("\nPersistentVolumeClaims:");
        foreach (var p in pvcs.Items)
        {
            Console.WriteLine($"  {p.Metadata.Name}: " +
                $"status={p.Status.Phase}, " +
                $"class={p.Spec.StorageClassName}, " +
                $"capacity={p.Status.Capacity?["storage"]}");
        }
    }
}
*/
```

### Step 2.6 — Update `01-container-hosting/05-aks-configuration/README.md`

- [ ] Update `01-container-hosting/05-aks-configuration/README.md`

```markdown
# AKS Configuration

## Learning Path 1: Container Hosting

### Overview

This module covers configuring workloads in Azure Kubernetes Service. You will learn how to manage application configuration with ConfigMaps and Secrets, provision persistent storage with PVCs and StorageClasses, set resource limits and quotas, manage node pools, and use taints and tolerations for workload isolation.

### Learning Objectives

After completing this module, you should be able to:

- Create and consume ConfigMaps for non-sensitive application configuration
- Create and consume Secrets for sensitive data
- Integrate Azure Key Vault with AKS using the Secrets Store CSI Driver
- Provision persistent storage using PVCs with Azure Disk and Azure Files
- Configure resource requests, limits, quotas, and limit ranges
- Manage node pools (system vs user, labels, taints)
- Use taints and tolerations for workload isolation

### Exam Relevance

This topic falls under **Learning Path 1: Container Hosting**. Expect questions covering:

- ConfigMap vs Secret usage and when to use each
- Storage access modes (RWO vs RWX) and when to choose Azure Disk vs Azure Files
- Resource management (requests vs limits, OOMKill behavior)
- Taints, tolerations, and node selectors for workload scheduling
- Key Vault integration for secret management

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on AKS configuration |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, defaults, and exam tips |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for ConfigMaps, storage, and node pools |
| [code-examples/aks-configuration.cs](code-examples/aks-configuration.cs) | C# SDK examples for AKS configuration |
```

### Step 2.7 — Commit AKS Configuration topic

- [ ] Stage and commit all files in `01-container-hosting/05-aks-configuration/`

```
Commit message: Add AKS Configuration study content (ConfigMaps, Secrets, storage, node pools, taints)
```

---

## Task Block 3: AKS Monitoring (06-aks-monitoring/)

### Step 3.1 — Write `01-container-hosting/06-aks-monitoring/notes.md`

- [ ] Create `01-container-hosting/06-aks-monitoring/notes.md`

```markdown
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
```

### Step 3.2 — Write `01-container-hosting/06-aks-monitoring/cheat-sheet.md`

- [ ] Create `01-container-hosting/06-aks-monitoring/cheat-sheet.md`

```markdown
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
```

### Step 3.3 — Write `01-container-hosting/06-aks-monitoring/practice-questions.md`

- [ ] Create `01-container-hosting/06-aks-monitoring/practice-questions.md`

```markdown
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
```

### Step 3.4 — Write `01-container-hosting/06-aks-monitoring/hands-on-lab.md`

- [ ] Create `01-container-hosting/06-aks-monitoring/hands-on-lab.md`

```markdown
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
```

### Step 3.5 — Write `01-container-hosting/06-aks-monitoring/code-examples/aks-monitoring.cs`

- [ ] Create `01-container-hosting/06-aks-monitoring/code-examples/aks-monitoring.cs`

```csharp
// =============================================================================
// AKS Monitoring - C# SDK Examples
// NuGet packages required:
//   - Azure.Monitor.Query
//   - Azure.ResourceManager.ContainerService
//   - Azure.Identity
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.Monitor.Query;
using Azure.Monitor.Query.Models;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerService;
using Azure.ResourceManager.Resources;

namespace AksMonitoringExamples;

// =============================================================================
// Example 1: Query Container Insights Logs with KQL
// =============================================================================
public class QueryContainerLogs
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var logsClient = new LogsQueryClient(credential);

        string workspaceId = "<log-analytics-workspace-id>"; // Customer ID (GUID)

        // Query pod inventory -- find pods not in Running state
        string query = @"
            KubePodInventory
            | where PodStatus != 'Running'
            | project TimeGenerated, PodName = Name, Namespace,
                PodStatus, ContainerRestartCount
            | order by TimeGenerated desc
            | take 20";

        Response<LogsQueryResult> response = await logsClient.QueryWorkspaceAsync(
            workspaceId,
            query,
            new QueryTimeRange(TimeSpan.FromHours(1)));

        LogsTable table = response.Value.Table;

        Console.WriteLine("Pods not in Running state:");
        Console.WriteLine($"{"Time",-25} {"Pod",-40} {"Namespace",-15} {"Status",-10} {"Restarts",-8}");
        Console.WriteLine(new string('-', 98));

        foreach (var row in table.Rows)
        {
            Console.WriteLine($"{row["TimeGenerated"],-25} " +
                $"{row["PodName"],-40} " +
                $"{row["Namespace"],-15} " +
                $"{row["PodStatus"],-10} " +
                $"{row["ContainerRestartCount"],-8}");
        }
    }
}

// =============================================================================
// Example 2: Query Container CPU and Memory Metrics
// =============================================================================
public class QueryPerformanceMetrics
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var logsClient = new LogsQueryClient(credential);

        string workspaceId = "<log-analytics-workspace-id>";

        // Query CPU usage by pod
        string cpuQuery = @"
            Perf
            | where ObjectName == 'K8SContainer'
            | where CounterName == 'cpuUsageNanoCores'
            | where TimeGenerated > ago(30m)
            | summarize AvgCPU = avg(CounterValue / 1000000.0)
                by bin(TimeGenerated, 5m), InstanceName
            | project TimeGenerated, InstanceName,
                AvgCPU_Millicores = round(AvgCPU, 2)
            | order by TimeGenerated desc";

        var cpuResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, cpuQuery, new QueryTimeRange(TimeSpan.FromMinutes(30)));

        Console.WriteLine("CPU Usage by Container (last 30 minutes):");
        foreach (var row in cpuResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["InstanceName"]} | " +
                $"{row["AvgCPU_Millicores"]}m");
        }

        // Query memory usage by pod
        string memQuery = @"
            Perf
            | where ObjectName == 'K8SContainer'
            | where CounterName == 'memoryWorkingSetBytes'
            | where TimeGenerated > ago(30m)
            | summarize AvgMemory = avg(CounterValue / 1048576.0)
                by bin(TimeGenerated, 5m), InstanceName
            | project TimeGenerated, InstanceName,
                AvgMemory_MB = round(AvgMemory, 2)
            | order by TimeGenerated desc";

        var memResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, memQuery, new QueryTimeRange(TimeSpan.FromMinutes(30)));

        Console.WriteLine("\nMemory Usage by Container (last 30 minutes):");
        foreach (var row in memResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["InstanceName"]} | " +
                $"{row["AvgMemory_MB"]}Mi");
        }
    }
}

// =============================================================================
// Example 3: Query Kubernetes Events (OOMKills, Failures)
// =============================================================================
public class QueryKubernetesEvents
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var logsClient = new LogsQueryClient(credential);

        string workspaceId = "<log-analytics-workspace-id>";

        // Query OOMKilled events
        string oomQuery = @"
            KubeEvents
            | where Reason == 'OOMKilling'
            | project TimeGenerated, Name, Namespace, Message
            | order by TimeGenerated desc
            | take 10";

        var oomResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, oomQuery, new QueryTimeRange(TimeSpan.FromHours(24)));

        Console.WriteLine("OOMKilled Events (last 24 hours):");
        if (oomResult.Value.Table.Rows.Count == 0)
        {
            Console.WriteLine("  No OOMKill events found.");
        }
        foreach (var row in oomResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["Namespace"]}/{row["Name"]} | " +
                $"{row["Message"]}");
        }

        // Query scheduling failures
        string scheduleQuery = @"
            KubeEvents
            | where Reason == 'FailedScheduling'
            | project TimeGenerated, Name, Namespace, Message
            | order by TimeGenerated desc
            | take 10";

        var scheduleResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, scheduleQuery, new QueryTimeRange(TimeSpan.FromHours(24)));

        Console.WriteLine("\nScheduling Failures (last 24 hours):");
        if (scheduleResult.Value.Table.Rows.Count == 0)
        {
            Console.WriteLine("  No scheduling failures found.");
        }
        foreach (var row in scheduleResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["Namespace"]}/{row["Name"]} | " +
                $"{row["Message"]}");
        }

        // Query image pull errors
        string pullQuery = @"
            KubeEvents
            | where Reason == 'Failed' and Message contains 'pull'
            | project TimeGenerated, Name, Namespace, Message
            | order by TimeGenerated desc
            | take 10";

        var pullResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, pullQuery, new QueryTimeRange(TimeSpan.FromHours(24)));

        Console.WriteLine("\nImage Pull Errors (last 24 hours):");
        if (pullResult.Value.Table.Rows.Count == 0)
        {
            Console.WriteLine("  No image pull errors found.");
        }
        foreach (var row in pullResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["Namespace"]}/{row["Name"]} | " +
                $"{row["Message"]}");
        }
    }
}

// =============================================================================
// Example 4: Enable Container Insights Programmatically
// =============================================================================
public class EnableContainerInsights
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";
        string workspaceResourceId =
            $"/subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}" +
            "/providers/Microsoft.OperationalInsights/workspaces/myWorkspace";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Enable the monitoring add-on
        var clusterData = cluster.Data;
        if (clusterData.AddonProfiles == null)
        {
            clusterData.AddonProfiles = new Dictionary<string,
                ManagedClusterAddonProfile>();
        }

        clusterData.AddonProfiles["omsagent"] =
            new ManagedClusterAddonProfile(isEnabled: true)
            {
                Config =
                {
                    { "logAnalyticsWorkspaceResourceID", workspaceResourceId }
                }
            };

        var operation = await resourceGroup
            .GetContainerServiceManagedClusters()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                resourceName: "myAKSCluster",
                data: clusterData);

        Console.WriteLine("Container Insights enabled.");
        Console.WriteLine($"Log Analytics workspace: {workspaceResourceId}");
    }
}

// =============================================================================
// Example 5: Query Container Application Logs
// =============================================================================
public class QueryApplicationLogs
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var logsClient = new LogsQueryClient(credential);

        string workspaceId = "<log-analytics-workspace-id>";

        // Query application logs for errors
        string errorQuery = @"
            ContainerLogV2
            | where PodName startswith 'myapp'
            | where LogMessage contains 'error' or
                    LogMessage contains 'exception' or
                    LogMessage contains 'fail'
            | project TimeGenerated, PodName, ContainerName,
                LogMessage, LogSource
            | order by TimeGenerated desc
            | take 50";

        var result = await logsClient.QueryWorkspaceAsync(
            workspaceId, errorQuery, new QueryTimeRange(TimeSpan.FromHours(6)));

        Console.WriteLine("Application Errors (last 6 hours):");
        Console.WriteLine($"Found {result.Value.Table.Rows.Count} error entries.\n");

        foreach (var row in result.Value.Table.Rows)
        {
            Console.WriteLine($"[{row["TimeGenerated"]}] " +
                $"{row["PodName"]} ({row["LogSource"]}):");
            Console.WriteLine($"  {row["LogMessage"]}");
            Console.WriteLine();
        }

        // Query log volume by pod (identify noisy pods)
        string volumeQuery = @"
            ContainerLogV2
            | where TimeGenerated > ago(1h)
            | summarize LogCount = count(),
                DataSize = sum(string_size(LogMessage))
                by PodName
            | order by DataSize desc
            | take 10";

        var volumeResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, volumeQuery, new QueryTimeRange(TimeSpan.FromHours(1)));

        Console.WriteLine("Log Volume by Pod (last hour):");
        foreach (var row in volumeResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["PodName"]}: " +
                $"{row["LogCount"]} entries, " +
                $"{Convert.ToInt64(row["DataSize"]) / 1024} KB");
        }
    }
}
```

### Step 3.6 — Update `01-container-hosting/06-aks-monitoring/README.md`

- [ ] Update `01-container-hosting/06-aks-monitoring/README.md`

```markdown
# AKS Monitoring

## Learning Path 1: Container Hosting

### Overview

This module covers monitoring and observability for Azure Kubernetes Service. You will learn how to enable Container Insights for log and metric collection, configure diagnostic settings for control plane logs, write KQL queries for troubleshooting, set up Prometheus metrics with Grafana dashboards, and configure alerts for common AKS issues.

### Learning Objectives

After completing this module, you should be able to:

- Enable and configure Container Insights for an AKS cluster
- Query container logs and metrics using KQL in Log Analytics
- Configure diagnostic settings for AKS control plane logs
- Enable managed Prometheus metrics collection
- Write KQL queries for common troubleshooting scenarios
- Configure alerts for pod failures, OOMKills, and resource exhaustion
- Use Live Logs and Live Console for real-time debugging
- Choose the right monitoring tool for a given scenario

### Exam Relevance

This topic falls under **Learning Path 1: Container Hosting**. Expect questions covering:

- Container Insights vs Prometheus (data store, query language, visualization)
- Control plane log categories and when to enable each
- KQL queries for pod status, events, and performance
- Alert configuration for AKS health scenarios
- Monitoring architecture (DaemonSet agent, Log Analytics, Azure Monitor workspace)

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on AKS monitoring |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, KQL queries, and exam tips |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for Container Insights, diagnostics, and KQL |
| [code-examples/aks-monitoring.cs](code-examples/aks-monitoring.cs) | C# SDK examples for querying logs and enabling monitoring |
```

### Step 3.7 — Commit AKS Monitoring topic

- [ ] Stage and commit all files in `01-container-hosting/06-aks-monitoring/`

```
Commit message: Add AKS Monitoring study content (Container Insights, diagnostics, KQL, Prometheus, alerts)
```

---

## Task Block 4: Container Apps Expansion (03-container-apps/)

### Step 4.1 — Update `01-container-hosting/03-container-apps/notes.md`

- [ ] Append KEDA, revision management, and health probe sections to the existing `notes.md`

Append the following content to the end of the existing file (before any final `---` if present):

```markdown

---

## 5. KEDA Scalers (Deep Dive)

### What is KEDA?

KEDA (Kubernetes Event-Driven Autoscaling) is the scaling engine behind Container Apps. It allows scaling based on event sources beyond just HTTP requests.

### Azure Service Bus Scaler

```bash
az containerapp create --name bus-processor \
  --resource-group myRG --environment myEnv \
  --image myACR.azurecr.io/processor:v1 \
  --secrets "sb-conn=<service-bus-connection-string>" \
  --min-replicas 0 --max-replicas 20 \
  --scale-rule-name servicebus-rule \
  --scale-rule-type azure-servicebus \
  --scale-rule-metadata \
    queueName=orders \
    namespace=my-sb-namespace \
    messageCount=5 \
  --scale-rule-auth "connection=sb-conn"
```

Key parameters:
- `queueName` or `topicName` + `subscriptionName` -- the Service Bus entity to monitor
- `messageCount` -- target number of messages per replica (default: 5)
- `connection` -- connection string (referenced from secrets)

### Event Hubs Scaler

```bash
az containerapp update --name eh-processor \
  --resource-group myRG \
  --scale-rule-name eventhubs-rule \
  --scale-rule-type azure-eventhub \
  --scale-rule-metadata \
    consumerGroup=mygroup \
    unprocessedEventThreshold=64 \
    blobContainer=checkpoints \
  --scale-rule-auth \
    "connection=eh-conn" \
    "storageConnection=storage-conn"
```

Key parameters:
- `consumerGroup` -- Event Hub consumer group
- `unprocessedEventThreshold` -- unprocessed events per replica (default: 64)
- Requires a blob storage connection for checkpoint management

### Storage Queue Scaler

```bash
az containerapp update --name queue-worker \
  --resource-group myRG \
  --scale-rule-name queue-rule \
  --scale-rule-type azure-queue \
  --scale-rule-metadata \
    queueName=work-items \
    accountName=mystorageaccount \
    queueLength=10 \
  --scale-rule-auth "connection=storage-conn"
```

Key parameters:
- `queueName` -- Storage Queue name
- `queueLength` -- target messages per replica (default: 5)

### HTTP Scaler

```bash
az containerapp update --name web-api \
  --resource-group myRG \
  --scale-rule-name http-rule \
  --scale-rule-type http \
  --scale-rule-http-concurrency 50
```

The HTTP scaler is the only built-in scaler (not KEDA). It scales based on concurrent HTTP requests.

### Custom KEDA Scalers

Any KEDA-supported scaler can be used:

```bash
az containerapp update --name custom-app \
  --resource-group myRG \
  --scale-rule-name cron-rule \
  --scale-rule-type cron \
  --scale-rule-metadata \
    timezone=America/New_York \
    start="0 8 * * *" \
    end="0 18 * * *" \
    desiredReplicas=5
```

### KEDA Scaler Comparison

| Scaler | Metric | Default Threshold | Auth Required |
|--------|--------|-------------------|---------------|
| Azure Service Bus | Message count | 5 per replica | Connection string |
| Azure Event Hubs | Unprocessed events | 64 per replica | Connection + storage |
| Azure Storage Queue | Queue length | 5 per replica | Connection string |
| HTTP | Concurrent requests | 10 per replica | None |
| Cron | Schedule | N/A | None |
| Prometheus | Custom metric | User-defined | Endpoint URL |

**Exam tip:** HTTP scaler is built-in (not KEDA). All other scalers use KEDA. If a question mentions event-driven scaling to zero, the answer involves KEDA scalers with `minReplicas: 0`.

---

## 6. Revision Management (Deep Dive)

### Revision Lifecycle

```
Create App --> Revision 1 (active, 100% traffic)
Update image --> Revision 2 (active, 100% traffic in Single mode)
                            (configurable traffic in Multiple mode)
```

### Activation and Deactivation

```bash
# Deactivate a revision (stops all replicas, no traffic)
az containerapp revision deactivate \
  --name myApp --resource-group myRG \
  --revision myApp--rev1

# Reactivate a revision
az containerapp revision activate \
  --name myApp --resource-group myRG \
  --revision myApp--rev1

# List revisions with status
az containerapp revision list \
  --name myApp --resource-group myRG \
  --output table
```

Deactivated revisions:
- Consume no compute resources (no cost)
- Cannot receive traffic
- Retain their configuration for reactivation
- Are not deleted -- they can be reactivated

### Traffic Splitting Strategies

#### Canary Deployment

```bash
# Route 10% of traffic to the new revision
az containerapp ingress traffic set \
  --name myApp --resource-group myRG \
  --revision-weight "myApp--stable=90" "myApp--canary=10"
```

#### Blue/Green Deployment

```bash
# Route all traffic to green (new) revision
az containerapp ingress traffic set \
  --name myApp --resource-group myRG \
  --revision-weight "myApp--green=100"

# Rollback: shift all traffic back to blue
az containerapp ingress traffic set \
  --name myApp --resource-group myRG \
  --revision-weight "myApp--blue=100"
```

#### Gradual Rollout

```bash
# Phase 1: 20% to new
az containerapp ingress traffic set --name myApp --resource-group myRG \
  --revision-weight "myApp--v1=80" "myApp--v2=20"

# Phase 2: 50% to new
az containerapp ingress traffic set --name myApp --resource-group myRG \
  --revision-weight "myApp--v1=50" "myApp--v2=50"

# Phase 3: 100% to new
az containerapp ingress traffic set --name myApp --resource-group myRG \
  --revision-weight "myApp--v2=100"

# Deactivate old revision
az containerapp revision deactivate --name myApp --resource-group myRG \
  --revision myApp--v1
```

### Revision Labels

Labels provide named URLs for direct revision access:

```bash
az containerapp revision label add \
  --name myApp --resource-group myRG \
  --label stable --revision myApp--v2

# Access via: https://stable---myApp.region.azurecontainerapps.io
```

### Revision-Scope vs Application-Scope Changes

| Change Type | Creates New Revision | Examples |
|-------------|---------------------|----------|
| **Revision-scope** | Yes | Container image, environment variables, resources, scaling rules, Dapr settings |
| **Application-scope** | No | Secrets, traffic splitting rules, ingress settings, custom domains |

---

## 7. Health Probes

### Types of Health Probes

| Probe | Purpose | Failure Behavior |
|-------|---------|-----------------|
| **Liveness** | Is the container alive? | Restarts the container |
| **Readiness** | Is the container ready to serve traffic? | Removes from load balancer (no traffic) |
| **Startup** | Has the container finished starting? | Blocks liveness/readiness until success |

### Configuring Health Probes (YAML)

```yaml
properties:
  template:
    containers:
    - name: myapp
      image: myACR.azurecr.io/myapp:v1
      probes:
      - type: liveness
        httpGet:
          path: /healthz
          port: 80
        initialDelaySeconds: 10
        periodSeconds: 15
        failureThreshold: 3
        timeoutSeconds: 5
      - type: readiness
        httpGet:
          path: /ready
          port: 80
        initialDelaySeconds: 5
        periodSeconds: 10
        failureThreshold: 3
      - type: startup
        httpGet:
          path: /startup
          port: 80
        initialDelaySeconds: 0
        periodSeconds: 5
        failureThreshold: 30
        timeoutSeconds: 3
```

### Probe Mechanisms

| Mechanism | Description | Use Case |
|-----------|-------------|----------|
| **HTTP GET** | Sends HTTP request; success = 200-399 | Web APIs, HTTP services |
| **TCP Socket** | Opens TCP connection; success = connection established | Non-HTTP services (databases, message brokers) |

### Probe Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| `initialDelaySeconds` | 0 | Seconds before first probe |
| `periodSeconds` | 10 | Interval between probes |
| `timeoutSeconds` | 1 | Timeout for probe response |
| `failureThreshold` | 3 | Failures before taking action |
| `successThreshold` | 1 | Successes required after failure |

**Exam tip:** Use startup probes for slow-starting applications. Without a startup probe, the liveness probe may kill the container before it finishes starting. The startup probe delays liveness/readiness checks until the application is ready.
```

### Step 4.2 — Update `01-container-hosting/03-container-apps/cheat-sheet.md`

- [ ] Append KEDA, revision, and health probe commands to existing `cheat-sheet.md`

Append to the end of the existing file:

```markdown

---

## KEDA Scaling Rules

```bash
# Azure Service Bus scaler
az containerapp update --name myApp --resource-group myRG \
  --scale-rule-name sb-rule --scale-rule-type azure-servicebus \
  --scale-rule-metadata queueName=orders namespace=my-sb messageCount=5 \
  --scale-rule-auth "connection=sb-conn"

# Azure Event Hubs scaler
az containerapp update --name myApp --resource-group myRG \
  --scale-rule-name eh-rule --scale-rule-type azure-eventhub \
  --scale-rule-metadata consumerGroup=mygroup unprocessedEventThreshold=64 blobContainer=checkpoints \
  --scale-rule-auth "connection=eh-conn" "storageConnection=storage-conn"

# Azure Storage Queue scaler
az containerapp update --name myApp --resource-group myRG \
  --scale-rule-name queue-rule --scale-rule-type azure-queue \
  --scale-rule-metadata queueName=work-items accountName=mystorage queueLength=10 \
  --scale-rule-auth "connection=storage-conn"

# Cron scaler (scale on schedule)
az containerapp update --name myApp --resource-group myRG \
  --scale-rule-name cron-rule --scale-rule-type cron \
  --scale-rule-metadata timezone=UTC start="0 8 * * *" end="0 18 * * *" desiredReplicas=5
```

## Revision Management

```bash
# Set revision mode
az containerapp revision set-mode --name myApp --resource-group myRG --mode multiple

# List revisions
az containerapp revision list --name myApp --resource-group myRG -o table

# Deactivate a revision
az containerapp revision deactivate --name myApp --resource-group myRG --revision <name>

# Activate a revision
az containerapp revision activate --name myApp --resource-group myRG --revision <name>

# Set traffic weights (canary: 90/10)
az containerapp ingress traffic set --name myApp --resource-group myRG \
  --revision-weight "myApp--stable=90" "myApp--canary=10"

# Add a label to a revision
az containerapp revision label add --name myApp --resource-group myRG \
  --label stable --revision myApp--v2

# Remove a label
az containerapp revision label remove --name myApp --resource-group myRG --label canary

# Copy a revision (create new with modifications)
az containerapp revision copy --name myApp --resource-group myRG \
  --image myACR.azurecr.io/myapp:v3 --revision-suffix v3
```

## Health Probe Gotchas

1. **Liveness probe failure restarts the container.** Readiness probe failure removes it from load balancing.
2. **Use startup probes for slow-starting apps.** Without one, liveness probes may kill the container before it initializes.
3. **HTTP probes expect 200-399 status codes.** Any other code is a failure.
4. **TCP probes only check connection.** Use HTTP probes when you need to verify application health.
5. **Container Apps supports HTTP GET and TCP Socket probes.** Exec probes (running a command) are not supported.

## KEDA Scaler Defaults

| Scaler | Default Threshold |
|--------|-------------------|
| Azure Service Bus | 5 messages per replica |
| Azure Event Hubs | 64 unprocessed events per replica |
| Azure Storage Queue | 5 messages per replica |
| HTTP | 10 concurrent requests per replica |
```

### Step 4.3 — Update `01-container-hosting/03-container-apps/practice-questions.md`

- [ ] Append KEDA, revision, and health probe questions to existing `practice-questions.md`

Append to the end of the existing file:

```markdown

---

## Question 16 - KEDA Service Bus Scaler

You have a Container App that processes messages from an Azure Service Bus topic subscription. During idle periods, there are no messages. You want the app to scale to zero and scale up when messages arrive. Which scaling configuration should you use?

- A) HTTP scaler with min replicas 0
- B) Azure Service Bus KEDA scaler with min replicas 0
- C) CPU scaler with min replicas 0
- D) Manual scaling with 0 replicas

<details>
<summary>Answer</summary>

**B) Azure Service Bus KEDA scaler with min replicas 0**

The Azure Service Bus KEDA scaler monitors the message count in a queue or topic subscription and scales the app accordingly. With `minReplicas: 0`, the app scales to zero when there are no messages. HTTP scaler only responds to HTTP requests, not queue messages. CPU scaler reacts to CPU load, which would be zero without messages. Manual scaling does not respond to events.

</details>

---

## Question 17 - Revision Deactivation

You have a Container App in Multiple revision mode with three active revisions. You deactivate revision 2. What happens?

- A) Revision 2 is deleted permanently
- B) Revision 2's replicas are stopped and it receives no traffic, but can be reactivated
- C) All traffic is automatically redistributed to revisions 1 and 3
- D) The app switches to Single revision mode

<details>
<summary>Answer</summary>

**B) Revision 2's replicas are stopped and it receives no traffic, but can be reactivated**

Deactivating a revision stops its replicas (no compute cost) and prevents it from receiving traffic. The revision is not deleted and can be reactivated later. Traffic that was going to revision 2 is redistributed among remaining active revisions proportionally. The app remains in Multiple revision mode.

</details>

---

## Question 18 - Health Probes

Your Container App takes 60 seconds to initialize. Pods are being restarted before initialization completes. Which probe should you add?

- A) A liveness probe with a 60-second timeout
- B) A readiness probe with initialDelaySeconds of 60
- C) A startup probe with a high failureThreshold
- D) An HTTP health check on the ingress

<details>
<summary>Answer</summary>

**C) A startup probe with a high failureThreshold**

A startup probe blocks liveness and readiness probes until it succeeds. By setting a high `failureThreshold` (e.g., 30) with a `periodSeconds` of 5, you give the app 150 seconds to start. Once the startup probe succeeds, liveness and readiness probes take over. A liveness probe with a 60-second timeout still runs during startup and may kill the container. A readiness probe with delay only prevents traffic routing but does not prevent liveness kills.

</details>

---

## Question 19 - Event Hubs Scaler

You configure an Azure Event Hubs KEDA scaler for your Container App. In addition to the Event Hub connection string, what other connection is required?

- A) Azure SQL connection string for offset tracking
- B) Azure Blob Storage connection string for checkpointing
- C) Azure Cosmos DB connection string for state storage
- D) No additional connection is required

<details>
<summary>Answer</summary>

**B) Azure Blob Storage connection string for checkpointing**

The Event Hubs KEDA scaler requires a Blob Storage connection string to read consumer group checkpoint data. The scaler uses this checkpoint information to determine how many unprocessed events exist. Without it, the scaler cannot calculate the lag between processed and available events.

</details>

---

## Question 20 - Traffic Splitting

You deploy version 2 of your Container App and want to route 10% of traffic to it for testing while keeping 90% on version 1. After verifying version 2 works, you want to gradually increase traffic. Which revision mode and approach should you use?

- A) Single revision mode with a DNS-based load balancer
- B) Multiple revision mode with percentage-based traffic splitting
- C) Single revision mode with Blue/Green deployment
- D) Multiple revision mode with label-based routing only

<details>
<summary>Answer</summary>

**B) Multiple revision mode with percentage-based traffic splitting**

Multiple revision mode allows multiple revisions to be active simultaneously with traffic split by percentage. You can start at 90/10 and gradually shift to 0/100 as confidence builds. Single revision mode deactivates old revisions and does not support traffic splitting. Label-based routing provides direct access to specific revisions but does not split random traffic.

</details>
```

### Step 4.4 — Commit Container Apps expansion

- [ ] Stage and commit updated files in `01-container-hosting/03-container-apps/`

```
Commit message: Expand Container Apps content with KEDA scalers, revision management, and health probes
```

---

## Task Block 5: App Service Narrowing (02-app-service-containers/)

### Step 5.1 — Update `01-container-hosting/02-app-service-containers/notes.md`

- [ ] Edit `notes.md` to remove non-container content and focus on container deployment

Remove sections covering:
- Code-based deployments (ZIP deploy, Git deploy, FTP)
- Deployment slots for code-only scenarios
- Scaling rules not relevant to containers
- Non-container configuration (runtime stack selection for code)

Keep and ensure these sections are present:
- Custom container deployment (single and multi-container)
- Docker Compose for multi-container App Service
- ACR integration (webhooks for CI/CD, managed identity pull)
- Container-specific settings (WEBSITES_PORT, DOCKER_REGISTRY_SERVER_*)
- CI/CD for containers (ACR webhook, GitHub Actions for container builds)
- Container logging and diagnostics

**Note:** The exact edits depend on what Chunk 1 places in this file. The worker should read the file first, then remove non-container sections while preserving container-relevant content. If the file is a placeholder, create the container-focused content.

### Step 5.2 — Update `01-container-hosting/02-app-service-containers/cheat-sheet.md`

- [ ] Edit `cheat-sheet.md` to focus on container-specific CLI commands

Ensure the cheat sheet includes only these categories:
- Container deployment commands (`az webapp create --deployment-container-image-name`)
- ACR integration commands
- Multi-container (Docker Compose) deployment
- Container-specific app settings
- Container log commands

Remove any commands for:
- ZIP deploy, Git deploy, FTP deploy
- Non-container scaling rules
- Code-specific configuration

### Step 5.3 — Update `01-container-hosting/02-app-service-containers/practice-questions.md`

- [ ] Edit `practice-questions.md` to remove non-container questions and ensure all questions focus on container scenarios

Review each question. Remove questions about:
- Code deployments
- Runtime stacks (not container-based)
- Deployment slots used only for code

Ensure remaining questions cover:
- Custom container configuration
- ACR integration with App Service
- Multi-container App Service with Docker Compose
- Container-specific environment variables

### Step 5.4 — Commit App Service narrowing

- [ ] Stage and commit updated files in `01-container-hosting/02-app-service-containers/`

```
Commit message: Narrow App Service content to container-only focus (remove code deployment content)
```

---

## Completion Checklist

- [ ] **Task Block 1:** AKS Deployment -- 6 files created, 1 commit
- [ ] **Task Block 2:** AKS Configuration -- 6 files created, 1 commit
- [ ] **Task Block 3:** AKS Monitoring -- 6 files created, 1 commit
- [ ] **Task Block 4:** Container Apps Expansion -- 3 files updated, 1 commit
- [ ] **Task Block 5:** App Service Narrowing -- 3 files updated, 1 commit

**Total:** 18 new files, 6 updated files, 5 commits
