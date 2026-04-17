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
