# Implement Containerized Solutions - Study Notes

## 1. Azure Container Registry (ACR)

### What is ACR?

Azure Container Registry is a managed Docker registry service for storing and managing container images and related artifacts (Helm charts, OCI artifacts). It is based on the open-source Docker Registry 2.0.

### Service Tiers

| Feature | Basic | Standard | Premium |
|---------|-------|----------|---------|
| Storage (GiB) | 10 | 100 | 500 |
| Webhooks | 2 | 10 | 500 |
| Geo-replication | No | No | Yes |
| Availability zones | No | No | Yes |
| Content trust | No | No | Yes |
| Private link | No | No | Yes |
| Customer-managed keys | No | No | Yes |
| Repository-scoped permissions | No | No | Yes |

**Exam tip:** Geo-replication and private endpoints are Premium-only features. This is a frequent exam question.

### ACR Tasks

ACR Tasks provide cloud-based container image building, testing, and patching. They eliminate the need for local Docker installations.

#### Quick Tasks

- Build a single container image on-demand without a local Docker install
- Think of it as `docker build` in the cloud
- Command: `az acr build --registry <registry> --image <image:tag> .`

#### Automatically Triggered Tasks

Tasks can be triggered by:
- **Source code update** - triggered on commit or PR to a Git repository
- **Base image update** - triggered when a base image in ACR or Docker Hub is updated
- **Schedule** - triggered on a cron schedule

#### Multi-step Tasks

- Defined in a YAML file
- Support multiple build and push operations
- Can run containers as steps
- Example steps: `build`, `push`, `cmd`

```yaml
# Example acr-task.yaml
version: v1.1.0
steps:
  - build: -t {{.Run.Registry}}/sample:{{.Run.ID}} .
  - push:
    - {{.Run.Registry}}/sample:{{.Run.ID}}
```

### Building Images with ACR

Two primary methods:

1. **az acr build** - Sends build context (source code + Dockerfile) to ACR, builds the image in the cloud
2. **ACR Tasks** - Scheduled or triggered builds using `az acr task create`

### Dockerfile Best Practices

- Use multi-stage builds to reduce image size
- Use `.dockerignore` to exclude unnecessary files
- Minimize the number of layers (combine RUN commands)
- Use specific base image tags (not `latest`)
- Place frequently changing instructions last (leverages build cache)

### Authentication Methods

| Method | When to Use |
|--------|-------------|
| **az acr login** | Interactive developer access; uses Azure AD token |
| **Service principal** | Unattended / CI/CD pipelines; uses client ID and secret |
| **Managed identity** | Azure services (ACI, AKS, App Service) pulling images |
| **Admin account** | Quick testing only; NOT recommended for production |
| **Repository-scoped token** | Granular access to specific repositories (Premium) |

**Exam tip:** Admin account is disabled by default and should only be used for testing. Service principals and managed identities are preferred for production.

### Roles for ACR Access

| Role | Pull | Push | Delete | Description |
|------|------|------|--------|-------------|
| AcrPull | Yes | No | No | Pull images only |
| AcrPush | Yes | Yes | No | Pull and push images |
| AcrDelete | No | No | Yes | Delete images |
| AcrImageSigner | No | No | No | Sign images (content trust) |
| Contributor | Yes | Yes | Yes | Full access except role assignments |
| Owner | Yes | Yes | Yes | Full access including role assignments |

### Geo-Replication (Premium Only)

- Enables a single registry to serve multiple regions
- Network-close image access reduces latency
- Single management point for all replicas
- Regional webhooks for event notifications
- Continues to work during regional outages

```bash
az acr replication create --registry myregistry --location westeurope
```

---

## 2. Azure Container Instances (ACI)

### What is ACI?

Azure Container Instances is the fastest and simplest way to run a container in Azure. It is a serverless offering -- no VM management, no orchestrator. Best for isolated containers, simple applications, task automation, and build jobs.

### Container Groups

A **container group** is a collection of containers that:
- Are scheduled on the same host machine
- Share a lifecycle, resources, local network, and storage volumes
- Similar concept to a Kubernetes pod

**Key constraints:**
- Multi-container groups are only supported on **Linux** containers
- Windows containers support only single-container instances
- Containers in a group share an IP address and port namespace
- External ports must be mapped to expose them

### Deployment Methods

#### YAML Deployment (Recommended for container groups)

```yaml
apiVersion: '2021-10-01'
location: eastus
name: myContainerGroup
properties:
  containers:
  - name: mycontainer
    properties:
      image: mcr.microsoft.com/azuredocs/aci-helloworld
      resources:
        requests:
          cpu: 1.0
          memoryInGb: 1.5
      ports:
      - port: 80
  osType: Linux
  ipAddress:
    type: Public
    ports:
    - protocol: tcp
      port: 80
    dnsNameLabel: myapp-unique
  restartPolicy: Always
type: Microsoft.ContainerInstance/containerGroups
```

```bash
az container create --resource-group myRG --file deploy-aci.yaml
```

#### ARM Template Deployment

- Use when deploying alongside other Azure resources
- More verbose than YAML but integrates with ARM/Bicep deployments

#### Azure CLI

```bash
az container create \
  --resource-group myRG \
  --name mycontainer \
  --image mcr.microsoft.com/azuredocs/aci-helloworld \
  --dns-name-label myapp-unique \
  --ports 80
```

**Exam tip:** YAML is the recommended format for deploying container groups. ARM templates are used when you need to deploy additional Azure resources alongside the container group.

### Restart Policies

| Policy | Behavior | Use Case |
|--------|----------|----------|
| **Always** (default) | Container is always restarted | Long-running services (web servers, APIs) |
| **Never** | Container runs once, never restarted | One-time batch jobs |
| **OnFailure** | Restarted only on failure (non-zero exit code) | Tasks that should retry on failure |

```bash
az container create --restart-policy OnFailure ...
```

### Environment Variables

- Set using `--environment-variables` (CLI) or in YAML/ARM templates
- **Secure environment variables** use `secureValue` instead of `value` -- values are not visible in container properties or logs

```bash
# Regular environment variable
az container create --environment-variables 'KEY1'='value1' 'KEY2'='value2' ...

# Secure environment variables (YAML)
# properties:
#   environmentVariables:
#     - name: 'SECURE_KEY'
#       secureValue: 'secret-value'
```

### Mounting Volumes

ACI supports four volume types:

| Volume Type | Description | Use Case |
|-------------|-------------|----------|
| **Azure Files** | SMB file share mounted into container | Persistent storage shared across containers |
| **emptyDir** | Temporary directory, empty at start | Scratch space, shared between containers in a group |
| **secret** | Mounts secrets as files | Certificates, credentials |
| **gitRepo** | Clones a Git repo at startup | Deploy code from Git |

**Azure Files volume mount (YAML):**

```yaml
volumes:
- name: azurefileshare
  azureFile:
    shareName: myshare
    storageAccountName: mystorageaccount
    storageAccountKey: <key>
```

**Exam tip:** Azure Files is the only option for persisting data beyond the container lifecycle. emptyDir is lost when the container group is removed.

### Resource Requests

- CPU: specified in cores (e.g., 1.0, 0.5)
- Memory: specified in GB (e.g., 1.5)
- GPU resources available in certain regions (requires YAML or ARM deployment)
- Total resources for a container group = sum of resources requested by all containers

### DNS Name Labels

- Provides a public FQDN: `<dns-name-label>.<region>.azurecontainer.io`
- Must be unique within the Azure region
- Set with `--dns-name-label` in CLI or `dnsNameLabel` in YAML

### Pulling from ACR

```bash
# Using managed identity
az container create \
  --resource-group myRG \
  --name mycontainer \
  --image myregistry.azurecr.io/myapp:latest \
  --acr-identity <managed-identity-resource-id>

# Using service principal
az container create \
  --resource-group myRG \
  --name mycontainer \
  --image myregistry.azurecr.io/myapp:latest \
  --registry-login-server myregistry.azurecr.io \
  --registry-username <sp-app-id> \
  --registry-password <sp-password>
```

---

## 3. Azure Container Apps

### What is Azure Container Apps?

Azure Container Apps is a serverless container platform built on Kubernetes (specifically Kubernetes Event-Driven Autoscaling - KEDA, Envoy proxy, and Dapr). It is designed for microservices and containerized applications that do not require direct access to Kubernetes APIs.

### Key Concepts

#### Container Apps Environment

- A secure boundary around a group of container apps
- All apps in an environment share:
  - The same virtual network
  - The same Log Analytics workspace
  - The same Dapr configuration
- Use a single environment for apps that need to communicate or share configuration
- Use separate environments for isolation

#### Revisions

- Immutable snapshots of a container app version
- Created automatically when a container app is updated with **revision-scope changes** (e.g., container image, scaling rules, Dapr settings)
- **Application-scope changes** (e.g., secrets, traffic splitting) do NOT create new revisions
- Old revisions can be retained for rollback

#### Revision Modes

| Mode | Behavior | Use Case |
|------|----------|----------|
| **Single** | Only one active revision at a time; new revision replaces old | Simple deployments |
| **Multiple** | Multiple revisions can be active simultaneously | Blue/green deployments, A/B testing, traffic splitting |

### Scaling Rules

Container Apps auto-scales based on rules. Scales to zero by default (no charges when idle).

| Rule Type | Trigger | Example |
|-----------|---------|---------|
| **HTTP** | Number of concurrent HTTP requests | Scale when > 10 concurrent requests |
| **Event-driven (KEDA)** | Azure Service Bus, Event Hubs, Kafka, etc. | Scale based on queue length |
| **CPU** | CPU utilization percentage | Scale when CPU > 70% |
| **Memory** | Memory utilization percentage | Scale when memory > 80% |
| **Custom** | Any KEDA-supported scaler | Prometheus metrics, Cron schedules |

```json
{
  "scale": {
    "minReplicas": 0,
    "maxReplicas": 10,
    "rules": [
      {
        "name": "http-rule",
        "http": {
          "metadata": {
            "concurrentRequests": "10"
          }
        }
      }
    ]
  }
}
```

**Exam tip:** Container Apps can scale to zero, which is a key differentiator from AKS. The minimum replicas default is 0. If you need at least one instance always running, set minReplicas to 1.

### Ingress Configuration

- **External ingress** - accessible from the public internet and within the environment
- **Internal ingress** - accessible only from within the environment
- Supports HTTPS by default (automatic TLS termination)
- Can configure custom domains and certificates
- Traffic splitting between revisions (percentage-based)

```bash
az containerapp ingress enable \
  --name myapp \
  --resource-group myRG \
  --type external \
  --target-port 80 \
  --transport auto
```

### Dapr Integration

Dapr (Distributed Application Runtime) provides building blocks for microservices:

- **Service invocation** - service-to-service calls with mTLS
- **State management** - pluggable state stores
- **Pub/sub messaging** - publish/subscribe pattern
- **Bindings** - trigger from or invoke external systems
- **Actors** - virtual actor pattern
- **Observability** - distributed tracing

Dapr is enabled per container app:

```bash
az containerapp create \
  --name myapp \
  --resource-group myRG \
  --environment myenv \
  --enable-dapr \
  --dapr-app-id myapp \
  --dapr-app-port 3000 \
  --dapr-app-protocol http
```

### Secrets Management

- Secrets are defined at the application level (application-scope)
- Changing secrets does NOT create a new revision
- Secrets are referenced by name in environment variables or volume mounts
- Secrets are not encrypted in transit to the app -- use HTTPS for sensitive data
- Container Apps does not support direct Key Vault references (use Dapr secret stores or managed identity to access Key Vault)

```bash
az containerapp create \
  --name myapp \
  --resource-group myRG \
  --secrets "db-conn=Server=tcp:..." \
  --env-vars "DB_CONNECTION=secretref:db-conn"
```

### Authentication (Easy Auth)

- Built-in authentication (similar to App Service)
- Supports Microsoft identity platform, Facebook, GitHub, Google, Twitter, any OpenID Connect provider
- Runs as a sidecar container -- no SDK required
- Can be configured to allow or require authentication

---

## 4. When to Use Which Service

| Scenario | Service | Reason |
|----------|---------|--------|
| Store and manage container images | **ACR** | Managed registry with build capabilities |
| Run a simple container quickly | **ACI** | Fastest path to running a container |
| Run a one-time batch job | **ACI** | Use restart policy `Never` or `OnFailure` |
| Burst from AKS | **ACI** | Virtual Kubelet enables AKS-to-ACI bursting |
| Microservices without Kubernetes complexity | **Container Apps** | Serverless, KEDA scaling, Dapr support |
| Event-driven processing | **Container Apps** | KEDA scalers, scale to zero |
| HTTP APIs and web apps | **Container Apps** | HTTP scaling, ingress, TLS |
| Full Kubernetes control / custom operators | **AKS** | Direct access to Kubernetes APIs |
| Complex multi-container orchestration | **AKS** | StatefulSets, DaemonSets, custom CRDs |
| Sidecar containers with shared network | **ACI** (simple) / **AKS** (complex) | Container groups in ACI, pods in AKS |

### Decision Flow

1. Do you need full Kubernetes API access? --> **AKS**
2. Do you need event-driven scaling, microservices, or Dapr? --> **Container Apps**
3. Do you need a simple, short-lived container? --> **ACI**
4. Do you need to store container images? --> **ACR**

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
