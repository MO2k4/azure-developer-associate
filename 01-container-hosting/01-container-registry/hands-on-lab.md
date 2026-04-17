# Hands-On Labs - Implement Containerized Solutions

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- A terminal (bash, zsh, or PowerShell)

### Initial Setup

```bash
# Set variables used across all labs
RESOURCE_GROUP="az204-containers-lab"
LOCATION="eastus"
ACR_NAME="az204acr$RANDOM"  # Must be globally unique

# Create the resource group
az group create --name $RESOURCE_GROUP --location $LOCATION
```

**Expected output:**
```json
{
  "id": "/subscriptions/.../resourceGroups/az204-containers-lab",
  "location": "eastus",
  "name": "az204-containers-lab",
  "properties": {
    "provisioningState": "Succeeded"
  }
}
```

---

## Lab 1: Build and Push a Container Image to ACR

### Objective

Create an Azure Container Registry, build a container image using ACR Tasks (no local Docker required), and manage the image.

### Step 1.1: Create an Azure Container Registry

```bash
az acr create \
  --resource-group $RESOURCE_GROUP \
  --name $ACR_NAME \
  --sku Standard \
  --admin-enabled false

echo "ACR Login Server: $(az acr show --name $ACR_NAME --query loginServer -o tsv)"
```

**Expected output:**
```json
{
  "adminUserEnabled": false,
  "creationDate": "...",
  "loginServer": "az204acr12345.azurecr.io",
  "name": "az204acr12345",
  "provisioningState": "Succeeded",
  "sku": {
    "name": "Standard",
    "tier": "Standard"
  }
}
```

### Step 1.2: Create a Sample Application

```bash
# Create a working directory
mkdir -p /tmp/acr-lab && cd /tmp/acr-lab

# Create a simple Dockerfile
cat > Dockerfile <<'EOF'
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
RUN dotnet new webapi -n SampleApi --no-https
WORKDIR /src/SampleApi
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SampleApi.dll"]
EOF

echo "Dockerfile created."
```

### Step 1.3: Build the Image Using ACR Tasks (Cloud Build)

```bash
# Build the image in the cloud using ACR Tasks
# No local Docker installation required
az acr build \
  --registry $ACR_NAME \
  --image sampleapi:v1 \
  --file Dockerfile \
  .
```

**Expected output (truncated):**
```
Packing source code into tar to upload...
Uploading archived source code from '/tmp/acr-lab'...
Sending context (1.234 KiB) to registry: az204acr12345...
Queued a build with ID: cb1
...
Step 1/9 : FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
...
Successfully built abc123def456
Successfully tagged az204acr12345.azurecr.io/sampleapi:v1
Run ID: cb1 was successful after 45s
```

### Step 1.4: List Repositories and Tags

```bash
# List repositories in the registry
az acr repository list --name $ACR_NAME --output table

# Show tags for a specific repository
az acr repository show-tags --name $ACR_NAME --repository sampleapi --output table

# Show detailed manifest information
az acr repository show-manifests --name $ACR_NAME --repository sampleapi --output table
```

**Expected output:**
```
Result
---------
sampleapi

Result
------
v1
```

### Step 1.5: Build a Second Version

```bash
# Tag a second version
az acr build \
  --registry $ACR_NAME \
  --image sampleapi:v2 \
  .

# Verify both tags exist
az acr repository show-tags --name $ACR_NAME --repository sampleapi --output table
```

**Expected output:**
```
Result
------
v1
v2
```

---

## Lab 2: Deploy a Container to ACI from ACR

### Objective

Deploy the container image built in Lab 1 to Azure Container Instances, configure environment variables, set restart policies, and mount volumes.

### Step 2.1: Enable Admin Access for Quick Testing

```bash
# Enable admin account (for lab purposes only; use managed identity in production)
az acr update --name $ACR_NAME --admin-enabled true

# Get the admin credentials
ACR_LOGIN_SERVER=$(az acr show --name $ACR_NAME --query loginServer -o tsv)
ACR_USERNAME=$(az acr credential show --name $ACR_NAME --query username -o tsv)
ACR_PASSWORD=$(az acr credential show --name $ACR_NAME --query "passwords[0].value" -o tsv)

echo "Login Server: $ACR_LOGIN_SERVER"
echo "Username: $ACR_USERNAME"
```

### Step 2.2: Deploy a Simple Container to ACI

```bash
ACI_NAME="sampleapi-container"
DNS_LABEL="sampleapi-$RANDOM"

az container create \
  --resource-group $RESOURCE_GROUP \
  --name $ACI_NAME \
  --image "$ACR_LOGIN_SERVER/sampleapi:v1" \
  --registry-login-server $ACR_LOGIN_SERVER \
  --registry-username $ACR_USERNAME \
  --registry-password $ACR_PASSWORD \
  --dns-name-label $DNS_LABEL \
  --ports 80 \
  --cpu 1 \
  --memory 1.5 \
  --restart-policy Always \
  --environment-variables 'ASPNETCORE_ENVIRONMENT'='Development'
```

**Expected output (truncated):**
```json
{
  "containers": [...],
  "dnsConfig": null,
  "id": "/subscriptions/.../containerGroups/sampleapi-container",
  "ipAddress": {
    "dnsNameLabel": "sampleapi-12345",
    "fqdn": "sampleapi-12345.eastus.azurecontainer.io",
    "ip": "20.x.x.x",
    "ports": [{"port": 80, "protocol": "TCP"}],
    "type": "Public"
  },
  "osType": "Linux",
  "provisioningState": "Succeeded",
  "restartPolicy": "Always"
}
```

### Step 2.3: Verify the Deployment

```bash
# Check container status
az container show \
  --resource-group $RESOURCE_GROUP \
  --name $ACI_NAME \
  --query "{FQDN:ipAddress.fqdn, IP:ipAddress.ip, Status:provisioningState, State:containers[0].instanceView.currentState.state}" \
  --output table

# Get the FQDN
FQDN=$(az container show --resource-group $RESOURCE_GROUP --name $ACI_NAME --query ipAddress.fqdn -o tsv)
echo "Application URL: http://$FQDN"

# Test the endpoint (may take a moment to start)
curl "http://$FQDN/weatherforecast" 2>/dev/null | python3 -m json.tool
```

### Step 2.4: View Container Logs

```bash
# Stream real-time logs
az container logs \
  --resource-group $RESOURCE_GROUP \
  --name $ACI_NAME

# Follow logs (like tail -f)
az container attach \
  --resource-group $RESOURCE_GROUP \
  --name $ACI_NAME
# Press Ctrl+C to detach
```

### Step 2.5: Deploy a Multi-Container Group Using YAML

```bash
cat > /tmp/aci-multi.yaml <<EOF
apiVersion: '2021-10-01'
location: $LOCATION
name: multi-container-group
properties:
  containers:
  - name: web-app
    properties:
      image: $ACR_LOGIN_SERVER/sampleapi:v1
      resources:
        requests:
          cpu: 0.5
          memoryInGb: 0.5
      ports:
      - port: 80
      environmentVariables:
      - name: ASPNETCORE_ENVIRONMENT
        value: Production
      - name: SECRET_VALUE
        secureValue: 'my-secret-123'
  - name: sidecar
    properties:
      image: mcr.microsoft.com/azuredocs/aci-tutorial-sidecar
      resources:
        requests:
          cpu: 0.5
          memoryInGb: 0.5
  osType: Linux
  ipAddress:
    type: Public
    ports:
    - protocol: tcp
      port: 80
    dnsNameLabel: multi-$RANDOM
  restartPolicy: Always
  imageRegistryCredentials:
  - server: $ACR_LOGIN_SERVER
    username: $ACR_USERNAME
    password: $ACR_PASSWORD
type: Microsoft.ContainerInstance/containerGroups
EOF

az container create \
  --resource-group $RESOURCE_GROUP \
  --file /tmp/aci-multi.yaml
```

### Step 2.6: Inspect the Multi-Container Group

```bash
az container show \
  --resource-group $RESOURCE_GROUP \
  --name multi-container-group \
  --query "{Name:name, Containers:containers[].name, IP:ipAddress.ip, FQDN:ipAddress.fqdn}" \
  --output table

# View logs for a specific container in the group
az container logs \
  --resource-group $RESOURCE_GROUP \
  --name multi-container-group \
  --container-name web-app
```

### Step 2.7: Stop and Delete ACI Resources

```bash
# Stop the container
az container stop \
  --resource-group $RESOURCE_GROUP \
  --name $ACI_NAME

# Delete the containers
az container delete \
  --resource-group $RESOURCE_GROUP \
  --name $ACI_NAME \
  --yes

az container delete \
  --resource-group $RESOURCE_GROUP \
  --name multi-container-group \
  --yes
```

---

## Lab 3: Create a Container App with Auto-Scaling

### Objective

Create an Azure Container Apps environment, deploy a container app with HTTP scaling rules, configure revisions, and set up traffic splitting.

### Step 3.1: Install the Container Apps CLI Extension

```bash
# Install or update the containerapp extension
az extension add --name containerapp --upgrade

# Register required resource providers (if not already registered)
az provider register --namespace Microsoft.App
az provider register --namespace Microsoft.OperationalInsights
```

### Step 3.2: Create a Container Apps Environment

```bash
ENVIRONMENT_NAME="az204-container-env"

az containerapp env create \
  --name $ENVIRONMENT_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION
```

**Expected output (truncated):**
```json
{
  "name": "az204-container-env",
  "provisioningState": "Succeeded",
  "type": "Microsoft.App/managedEnvironments",
  "properties": {
    "defaultDomain": "abc123.eastus.azurecontainerapps.io",
    "staticIp": "20.x.x.x"
  }
}
```

### Step 3.3: Deploy a Container App

```bash
APP_NAME="my-web-api"
ACR_LOGIN_SERVER=$(az acr show --name $ACR_NAME --query loginServer -o tsv)

az containerapp create \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --environment $ENVIRONMENT_NAME \
  --image "$ACR_LOGIN_SERVER/sampleapi:v1" \
  --registry-server $ACR_LOGIN_SERVER \
  --registry-username $ACR_USERNAME \
  --registry-password $ACR_PASSWORD \
  --target-port 80 \
  --ingress external \
  --min-replicas 0 \
  --max-replicas 10 \
  --cpu 0.25 \
  --memory 0.5Gi \
  --env-vars "ASPNETCORE_ENVIRONMENT=Production" \
  --query properties.configuration.ingress.fqdn \
  --output tsv
```

**Expected output:**
```
my-web-api.abc123.eastus.azurecontainerapps.io
```

### Step 3.4: Test the Deployed App

```bash
APP_FQDN=$(az containerapp show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query properties.configuration.ingress.fqdn \
  --output tsv)

echo "Application URL: https://$APP_FQDN"

# Test the endpoint
curl "https://$APP_FQDN/weatherforecast" 2>/dev/null | python3 -m json.tool
```

### Step 3.5: Configure HTTP Scaling Rules

```bash
# Update the app with specific HTTP scaling rules
az containerapp update \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --min-replicas 0 \
  --max-replicas 20 \
  --scale-rule-name http-scaling \
  --scale-rule-type http \
  --scale-rule-http-concurrency 10
```

This configures the app to:
- Scale to 0 replicas when there is no traffic
- Scale up to 20 replicas maximum
- Add a new replica for every 10 concurrent HTTP requests

### Step 3.6: Deploy a New Revision (Version 2)

```bash
# Enable multiple revision mode
az containerapp revision set-mode \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --mode multiple

# Deploy a new revision with the v2 image
az containerapp update \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --image "$ACR_LOGIN_SERVER/sampleapi:v2" \
  --revision-suffix v2
```

### Step 3.7: List Revisions

```bash
az containerapp revision list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --output table
```

**Expected output:**
```
Name                      Active    Created                   TrafficWeight
------------------------  --------  ------------------------  -------------
my-web-api--initial       True      2024-01-15T10:00:00       0
my-web-api--v2            True      2024-01-15T10:05:00       100
```

### Step 3.8: Configure Traffic Splitting

```bash
# Get revision names
REVISIONS=$(az containerapp revision list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "[].name" -o tsv)

echo "Available revisions:"
echo "$REVISIONS"

# Split traffic: 80% to v2, 20% to the first revision
REVISION_V1=$(echo "$REVISIONS" | head -1)
REVISION_V2=$(echo "$REVISIONS" | tail -1)

az containerapp ingress traffic set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --revision-weight "$REVISION_V1=20" "$REVISION_V2=80"
```

### Step 3.9: Add Labels to Revisions

```bash
# Add labels for direct revision access
az containerapp ingress traffic set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --revision-weight "$REVISION_V1=20" "$REVISION_V2=80" \
  --label-weight "stable=$REVISION_V2" "canary=$REVISION_V1"

# Access specific revision via label
echo "Stable URL: https://stable---$APP_FQDN"
echo "Canary URL: https://canary---$APP_FQDN"
```

### Step 3.10: View App Logs

```bash
# View system logs
az containerapp logs show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --type system

# View console logs
az containerapp logs show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --type console

# Follow logs in real-time
az containerapp logs show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --type console \
  --follow
```

### Step 3.11: Configure Secrets

```bash
# Add a secret
az containerapp secret set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --secrets "db-conn=Server=tcp:myserver.database.windows.net"

# List secrets (values are hidden)
az containerapp secret list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --output table

# Use secret as environment variable
az containerapp update \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --set-env-vars "DB_CONNECTION=secretref:db-conn"
```

---

## Cleanup

Remove all resources created during the labs to avoid ongoing charges.

```bash
# Delete the entire resource group (removes all resources)
az group delete \
  --name $RESOURCE_GROUP \
  --yes \
  --no-wait

# Clean up local files
rm -rf /tmp/acr-lab /tmp/aci-multi.yaml

echo "Cleanup initiated. Resource group deletion runs in the background."
```

**Expected output:**
```
Cleanup initiated. Resource group deletion runs in the background.
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | ACR creation, cloud-based image building with ACR Tasks, repository management |
| Lab 2 | ACI deployment from ACR, environment variables, restart policies, multi-container groups with YAML, container logs |
| Lab 3 | Container Apps environments, deployment, HTTP scaling, revisions, traffic splitting, secrets management |
