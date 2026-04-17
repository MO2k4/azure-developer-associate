# Cheat Sheet - Implement Containerized Solutions

## Azure Container Registry (ACR) - Key CLI Commands

```bash
# Create a registry
az acr create --resource-group myRG --name myACR --sku Standard

# Login to registry (interactive)
az acr login --name myACR

# Build image in the cloud (no local Docker needed)
az acr build --registry myACR --image myapp:v1 .

# Build from a Git repo
az acr build --registry myACR --image myapp:v1 https://github.com/org/repo.git

# List repositories
az acr repository list --name myACR --output table

# List tags for a repository
az acr repository show-tags --name myACR --repository myapp --output table

# Show manifest details
az acr repository show-manifests --name myACR --repository myapp

# Delete an image
az acr repository delete --name myACR --image myapp:v1

# Create a geo-replication (Premium only)
az acr replication create --registry myACR --location westeurope

# Create an ACR Task (triggered build)
az acr task create --registry myACR --name mytask \
  --image myapp:{{.Run.ID}} \
  --context https://github.com/org/repo.git \
  --file Dockerfile \
  --git-access-token <PAT>

# Run an ACR Task manually
az acr task run --registry myACR --name mytask

# Import image from another registry
az acr import --name myACR --source mcr.microsoft.com/hello-world:latest --image hello-world:latest
```

## Azure Container Instances (ACI) - Key CLI Commands

```bash
# Create a simple container
az container create --resource-group myRG --name myContainer \
  --image mcr.microsoft.com/azuredocs/aci-helloworld \
  --dns-name-label myapp --ports 80 --cpu 1 --memory 1.5

# Create from ACR with service principal
az container create --resource-group myRG --name myContainer \
  --image myACR.azurecr.io/myapp:v1 \
  --registry-login-server myACR.azurecr.io \
  --registry-username <sp-id> --registry-password <sp-secret>

# Create from ACR with managed identity
az container create --resource-group myRG --name myContainer \
  --image myACR.azurecr.io/myapp:v1 \
  --acr-identity <identity-resource-id>

# Deploy a container group from YAML
az container create --resource-group myRG --file deploy.yaml

# Set restart policy
az container create ... --restart-policy OnFailure  # Always | Never | OnFailure

# Set environment variables
az container create ... --environment-variables 'KEY1'='value1' 'KEY2'='value2'

# Secure environment variables (YAML only - use secureValue)

# Show container details
az container show --resource-group myRG --name myContainer

# View logs
az container logs --resource-group myRG --name myContainer
az container logs --resource-group myRG --name myContainer --container-name specific-container

# Attach to container output
az container attach --resource-group myRG --name myContainer

# Execute a command in a running container
az container exec --resource-group myRG --name myContainer --exec-command "/bin/bash"

# Stop / Start / Restart
az container stop --resource-group myRG --name myContainer
az container start --resource-group myRG --name myContainer
az container restart --resource-group myRG --name myContainer

# Delete
az container delete --resource-group myRG --name myContainer --yes
```

## Azure Container Apps - Key CLI Commands

```bash
# Install/update the extension
az extension add --name containerapp --upgrade

# Create an environment
az containerapp env create --name myEnv --resource-group myRG --location eastus

# Create a container app
az containerapp create --name myApp --resource-group myRG \
  --environment myEnv \
  --image myACR.azurecr.io/myapp:v1 \
  --registry-server myACR.azurecr.io \
  --registry-username <user> --registry-password <pass> \
  --target-port 80 --ingress external \
  --min-replicas 0 --max-replicas 10 \
  --cpu 0.25 --memory 0.5Gi

# Deploy from source code (builds and deploys)
az containerapp up --name myApp --resource-group myRG \
  --environment myEnv --source .

# Update container image
az containerapp update --name myApp --resource-group myRG \
  --image myACR.azurecr.io/myapp:v2

# Set revision mode
az containerapp revision set-mode --name myApp --resource-group myRG --mode multiple

# List revisions
az containerapp revision list --name myApp --resource-group myRG --output table

# Deactivate a revision
az containerapp revision deactivate --name myApp --resource-group myRG --revision <revision-name>

# Configure traffic splitting
az containerapp ingress traffic set --name myApp --resource-group myRG \
  --revision-weight "rev1=80" "rev2=20"

# Add scaling rule (HTTP)
az containerapp update --name myApp --resource-group myRG \
  --scale-rule-name http-rule --scale-rule-type http \
  --scale-rule-http-concurrency 10

# Manage secrets
az containerapp secret set --name myApp --resource-group myRG \
  --secrets "mysecret=myvalue"
az containerapp secret list --name myApp --resource-group myRG

# Use secret as env var
az containerapp update --name myApp --resource-group myRG \
  --set-env-vars "MY_SECRET=secretref:mysecret"

# Enable Dapr
az containerapp create --name myApp --resource-group myRG \
  --environment myEnv --image myapp:v1 \
  --enable-dapr --dapr-app-id myapp --dapr-app-port 3000

# View logs
az containerapp logs show --name myApp --resource-group myRG --type console

# Delete
az containerapp delete --name myApp --resource-group myRG --yes
```

---

## Important Configuration Options and Defaults

### ACR Defaults

| Setting | Default |
|---------|---------|
| SKU | Standard (if not specified) |
| Admin account | Disabled |
| Public network access | Enabled |
| Anonymous pull | Disabled |

### ACI Defaults

| Setting | Default |
|---------|---------|
| Restart policy | Always |
| OS type | Linux |
| CPU | 1 core |
| Memory | 1.5 GB |
| IP type | None (no public IP unless ports specified) |
| Protocol | TCP |

### Container Apps Defaults

| Setting | Default |
|---------|---------|
| Revision mode | Single |
| Min replicas | 0 |
| Max replicas | 10 |
| Ingress | Disabled (must explicitly enable) |
| Transport | Auto |
| Allow insecure | false (HTTP redirects to HTTPS) |

---

## Common Exam Gotchas and Tips

### ACR Gotchas

1. **Geo-replication requires Premium tier.** Basic and Standard do not support it.
2. **Private link / private endpoints require Premium tier.**
3. **Content trust (image signing) requires Premium tier.**
4. **Admin account is disabled by default** and should only be used for testing. Managed identity and service principals are preferred.
5. **`az acr build` does NOT require Docker locally** -- the build runs in the cloud.
6. **ACR Tasks** can trigger on source code commit, base image update, or schedule.

### ACI Gotchas

1. **Multi-container groups are Linux only.** Windows supports single containers only.
2. **YAML is recommended for container groups**, not inline CLI parameters.
3. **Restart policies are set at the container GROUP level**, not individual containers.
4. **`emptyDir` volumes are temporary** -- data is lost when the container group is removed.
5. **Azure Files is the only persistent volume option** in ACI.
6. **Secure environment variables** use `secureValue` and are not shown in `az container show` output.
7. **DNS name label** creates FQDN: `<label>.<region>.azurecontainer.io`
8. **Containers in a group share** IP address, port namespace, and localhost network.

### Container Apps Gotchas

1. **Secrets are application-scope** -- changing them does NOT create a new revision.
2. **Container image changes are revision-scope** -- they DO create a new revision.
3. **Scale to zero is supported** (unlike AKS without KEDA configuration).
4. **Min replicas default is 0** -- if you need always-on, set minReplicas >= 1.
5. **Ingress is disabled by default** -- you must explicitly enable it.
6. **Internal ingress** = accessible only within the environment. **External** = public.
7. **Single revision mode** deactivates old revisions. **Multiple** keeps them active.
8. **Traffic splitting requires Multiple revision mode.**
9. **Dapr is optional** and must be explicitly enabled per app.
10. **Container Apps does not provide direct Kubernetes API access** -- use AKS if you need it.

### Choosing the Right Service

- "Simple, isolated container" = **ACI**
- "Batch job, one-time task" = **ACI** with `Never` or `OnFailure` restart policy
- "Event-driven microservices" = **Container Apps**
- "Scale to zero" = **Container Apps**
- "Full Kubernetes control" = **AKS**
- "Store container images" = **ACR**

---

## Comparison Table: ACI vs Container Apps vs AKS

| Feature | ACI | Container Apps | AKS |
|---------|-----|----------------|-----|
| **Type** | Serverless containers | Serverless container platform | Managed Kubernetes |
| **Best for** | Simple, isolated containers | Microservices, event-driven apps | Complex orchestration |
| **Scale to zero** | N/A (no scaling) | Yes | With KEDA add-on |
| **Auto-scaling** | No | Yes (HTTP, KEDA) | Yes (HPA, KEDA) |
| **Container groups / pods** | Yes (Linux only) | No (single container per app) | Yes (pods) |
| **Kubernetes API access** | No | No | Yes |
| **Dapr support** | No | Built-in | With Dapr extension |
| **Ingress / load balancing** | Public IP only | Built-in Envoy | Ingress controller |
| **Persistent storage** | Azure Files | Azure Files | Multiple options |
| **Virtual network** | Yes | Yes | Yes |
| **GPU support** | Yes | No | Yes |
| **Windows containers** | Single container only | Yes | Yes |
| **Pricing model** | Per-second (CPU + memory) | Per-second (active replicas) | Per-node (VM cost) |
| **Startup time** | Seconds | Seconds | Minutes (cluster creation) |
| **Custom domains** | Via DNS label | Built-in | Via ingress controller |
| **SSL/TLS** | Manual | Automatic | Via ingress controller |
| **Revision management** | No | Built-in | Via deployments |
| **Traffic splitting** | No | Built-in | Via service mesh |
| **CI/CD integration** | Limited | GitHub Actions, Azure DevOps | Full Kubernetes ecosystem |
| **Monitoring** | Azure Monitor | Built-in (Log Analytics) | Azure Monitor, Prometheus |

---

## Quick Decision Matrix

| Question | Answer |
|----------|--------|
| Do you need full Kubernetes API? | AKS |
| Do you need GPU? | ACI or AKS |
| Do you need event-driven scaling? | Container Apps |
| Do you need scale to zero? | Container Apps |
| Do you need a one-off batch job? | ACI |
| Do you need traffic splitting? | Container Apps |
| Do you need multi-container pods? | ACI (simple) or AKS (complex) |
| Do you need Dapr? | Container Apps (built-in) or AKS (extension) |
| Do you need StatefulSets or DaemonSets? | AKS |
| Do you need the simplest path to run a container? | ACI |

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
