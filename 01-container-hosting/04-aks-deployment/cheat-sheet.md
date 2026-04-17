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
