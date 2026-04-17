# Practice Questions - Implement Containerized Solutions

## Question 1 - ACR Tiers

Your company stores container images in Azure Container Registry. You need to ensure that container images are available in multiple Azure regions with minimal latency. Which ACR tier should you use?

- A) Basic
- B) Standard
- C) Premium
- D) Enterprise

<details>
<summary>Answer</summary>

**C) Premium**

Geo-replication is a Premium-only feature. It allows a single registry to serve multiple regions by replicating images to additional Azure regions. Basic and Standard tiers do not support geo-replication. There is no Enterprise tier for ACR.

</details>

---

## Question 2 - ACR Tasks

You need to automatically rebuild a container image whenever the base image is updated in Docker Hub. The solution must not require a local Docker installation. What should you use?

- A) Azure DevOps pipeline with Docker task
- B) ACR Task with base image trigger
- C) Azure Functions with Docker SDK
- D) GitHub Actions with ACR login action

<details>
<summary>Answer</summary>

**B) ACR Task with base image trigger**

ACR Tasks support automatic triggering when a base image is updated. This is a cloud-based build that does not require a local Docker installation. The base image trigger monitors the base image and automatically queues a build when it detects an update. While Azure DevOps and GitHub Actions can also build images, the question specifically asks for a solution without local Docker, and ACR Tasks are the native Azure solution for this scenario.

</details>

---

## Question 3 - ACI Restart Policy

You deploy a container to Azure Container Instances that processes messages from a queue. If the container crashes, it should restart. If it completes successfully, it should not restart. Which restart policy should you use?

- A) Always
- B) Never
- C) OnFailure
- D) OnSuccess

<details>
<summary>Answer</summary>

**C) OnFailure**

The `OnFailure` restart policy restarts the container only when it exits with a non-zero exit code (failure). If the container exits with exit code 0 (success), it will not restart. `Always` would restart regardless of exit code. `Never` would never restart. `OnSuccess` does not exist as a restart policy.

</details>

---

## Question 4 - ACI Volume Types

You have a multi-container group in Azure Container Instances. Two containers need to share temporary data during execution. The data does not need to persist after the container group is deleted. Which volume type should you use?

- A) Azure Files
- B) emptyDir
- C) secret
- D) gitRepo

<details>
<summary>Answer</summary>

**B) emptyDir**

An `emptyDir` volume is a temporary directory that is created when a container group starts and is shared among all containers in the group. It is ideal for sharing temporary data between sidecar containers. The data is lost when the container group is removed. Azure Files would work but is unnecessary overhead for temporary data. `secret` volumes are for mounting secrets. `gitRepo` clones a Git repository.

</details>

---

## Question 5 - ACI Container Groups

You need to deploy a multi-container group to Azure Container Instances that includes a web application and a logging sidecar. Which operating system can you use?

- A) Linux only
- B) Windows only
- C) Both Linux and Windows
- D) Neither -- ACI does not support multi-container groups

<details>
<summary>Answer</summary>

**A) Linux only**

Multi-container groups in ACI are only supported on Linux. Windows container instances support only single-container deployments. This is a frequently tested fact on the AZ-204 exam.

</details>

---

## Question 6 - Container Apps Scaling

You have an Azure Container App that processes messages from an Azure Service Bus queue. During off-peak hours, there are no messages in the queue. You want to minimize costs. What should you configure?

- A) Set minReplicas to 1 and use HTTP scaling
- B) Set minReplicas to 0 and use a KEDA Azure Service Bus scaler
- C) Set minReplicas to 0 and use HTTP scaling
- D) Set minReplicas to 1 and use a KEDA Azure Service Bus scaler

<details>
<summary>Answer</summary>

**B) Set minReplicas to 0 and use a KEDA Azure Service Bus scaler**

To minimize costs, set `minReplicas` to 0 so the app scales to zero when there are no messages. Use a KEDA-based Azure Service Bus scaler to monitor the queue and scale up when messages arrive. HTTP scaling would not work because the app is processing queue messages, not HTTP requests. Setting minReplicas to 1 would keep at least one instance running even during off-peak hours.

</details>

---

## Question 7 - Container Apps Revision Modes

You are deploying a new version of your container app and want to gradually shift traffic from the old version to the new version. Which revision mode should you use?

- A) Single revision mode
- B) Multiple revision mode
- C) Blue/green revision mode
- D) Canary revision mode

<details>
<summary>Answer</summary>

**B) Multiple revision mode**

Multiple revision mode allows you to have multiple active revisions simultaneously and split traffic between them using percentage-based weights. This enables gradual traffic shifting (canary deployments). Single revision mode deactivates old revisions immediately when a new one is created. There is no "Blue/green revision mode" or "Canary revision mode" -- these are deployment strategies implemented using Multiple revision mode.

</details>

---

## Question 8 - Container Apps Secrets

You update a secret value in your Azure Container App. What happens to the running revisions?

- A) A new revision is automatically created with the updated secret
- B) Existing revisions continue to use the old secret value until restarted
- C) All running replicas immediately receive the updated secret value
- D) The update fails because secrets are immutable

<details>
<summary>Answer</summary>

**B) Existing revisions continue to use the old secret value until restarted**

Secrets are application-scope changes and do NOT create new revisions. Existing running replicas will continue to use the old secret value. You must deploy a new revision or restart existing replicas for them to pick up the new secret value. Secrets are not immutable -- they can be updated.

</details>

---

## Question 9 - ACR Authentication

You need to configure a CI/CD pipeline in Azure DevOps to push images to Azure Container Registry. The pipeline runs on a self-hosted agent that is not an Azure resource. Which authentication method should you use?

- A) Admin account
- B) Managed identity
- C) Service principal
- D) az acr login

<details>
<summary>Answer</summary>

**C) Service principal**

Service principals are the recommended authentication method for unattended scenarios like CI/CD pipelines. Since the agent is self-hosted and not an Azure resource, managed identity is not available. Admin accounts should not be used in production. `az acr login` is for interactive developer sessions.

</details>

---

## Question 10 - ACI Deployment Format

You need to deploy a container group to Azure Container Instances that includes two containers, environment variables, volume mounts, and resource requests. You want to use the simplest deployment method. What should you use?

- A) Azure CLI with inline parameters
- B) YAML file
- C) ARM template
- D) Azure portal

<details>
<summary>Answer</summary>

**B) YAML file**

YAML is the recommended and simplest format for deploying container groups to ACI, especially for multi-container deployments with complex configurations. While ARM templates work, they are more verbose. Azure CLI inline parameters become unwieldy for complex configurations. The Azure portal has limited support for advanced container group configurations.

</details>

---

## Question 11 - Container Apps Ingress

You create an Azure Container App that should only be accessible by other container apps within the same environment. How should you configure ingress?

- A) External ingress with IP restrictions
- B) Internal ingress
- C) No ingress
- D) External ingress with a virtual network

<details>
<summary>Answer</summary>

**B) Internal ingress**

Internal ingress makes the container app accessible only from within the Container Apps environment. Other container apps in the same environment can reach it, but it is not accessible from outside. External ingress would expose it to the internet. No ingress would prevent any HTTP access. IP restrictions on external ingress would be more complex and less secure than simply using internal ingress.

</details>

---

## Question 12 - Container Apps Dapr

Your microservices application running on Azure Container Apps needs service-to-service communication with automatic mTLS encryption and service discovery. Which feature should you enable?

- A) Azure Service Bus
- B) Dapr service invocation
- C) Container Apps managed certificates
- D) Azure API Management

<details>
<summary>Answer</summary>

**B) Dapr service invocation**

Dapr (Distributed Application Runtime) provides service invocation with built-in mTLS encryption and service discovery. When Dapr is enabled on Container Apps, services can call each other using the Dapr app ID without needing to know the exact URL. Dapr automatically handles mTLS between services. While other options could provide similar functionality, Dapr is the native, built-in solution for Container Apps.

</details>

---

## Question 13 - Scenario: Choosing the Right Service

A company needs to run a containerized web API that experiences variable traffic throughout the day. During peak hours, the API handles 1000 requests per second. During off-hours (midnight to 6 AM), there is zero traffic. The company wants to minimize costs and does not need direct Kubernetes API access. Which service should they use?

- A) Azure Container Instances
- B) Azure Kubernetes Service
- C) Azure Container Apps
- D) Azure App Service (Linux containers)

<details>
<summary>Answer</summary>

**C) Azure Container Apps**

Container Apps is ideal because it supports HTTP-based auto-scaling and can scale to zero during periods of no traffic, minimizing costs. ACI does not have built-in auto-scaling. AKS provides more control but cannot scale to zero without additional configuration and the company explicitly does not need Kubernetes API access. App Service does not scale to zero. Container Apps with HTTP scaling rules is the best fit.

</details>

---

## Question 14 - ACR Image Building

You need to build a container image from source code stored in a GitHub repository. The build must run in the cloud, and you do not have Docker installed locally. Which command should you use?

- A) `docker build -t myregistry.azurecr.io/myapp:v1 .`
- B) `az acr build --registry myregistry --image myapp:v1 https://github.com/myorg/myrepo.git`
- C) `az container create --image myapp:v1`
- D) `az containerapp up --source https://github.com/myorg/myrepo.git`

<details>
<summary>Answer</summary>

**B) `az acr build --registry myregistry --image myapp:v1 https://github.com/myorg/myrepo.git`**

`az acr build` performs a cloud-based build using ACR Tasks. It can accept a remote context (GitHub URL) and does not require a local Docker installation. `docker build` requires Docker locally. `az container create` creates an ACI instance but does not build images. `az containerapp up` creates a Container App but the question asks specifically about building an image.

</details>

---

## Question 15 - ACI Persistent Storage

You run a container in Azure Container Instances that generates report files. These files must be available even after the container is stopped and restarted. Which volume type should you use?

- A) emptyDir
- B) Azure Files
- C) secret
- D) gitRepo

<details>
<summary>Answer</summary>

**B) Azure Files**

Azure Files is the only ACI volume type that persists data beyond the container lifecycle. The Azure Files share exists independently of the container, so data remains available after the container stops, restarts, or is deleted. `emptyDir` is temporary and lost when the container group is removed. `secret` volumes are for mounting sensitive values, not for persisting files. `gitRepo` is read-only and clones a repository at startup.

</details>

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
