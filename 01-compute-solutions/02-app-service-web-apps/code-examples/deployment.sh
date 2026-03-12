#!/bin/bash
# =============================================================================
# AZ-204 Study Material: Azure App Service Deployment - CLI Examples
# =============================================================================

# =============================================================================
# Variables (customize these for your environment)
# =============================================================================
RESOURCE_GROUP="az204-appservice-rg"
LOCATION="eastus"
APP_NAME="az204-webapp-$(date +%s)"  # Unique name
PLAN_NAME="az204-plan"
SLOT_NAME="staging"
RUNTIME="DOTNET:8.0"  # Use 'az webapp list-runtimes' to see all options

# =============================================================================
# 1. Creating App Service Plans and Web Apps
# =============================================================================

# Create a resource group
az group create \
  --name $RESOURCE_GROUP \
  --location $LOCATION

# Create an App Service plan (Linux, Standard S1)
az appservice plan create \
  --name $PLAN_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku S1 \
  --is-linux

# Create an App Service plan (Windows, Standard S1)
az appservice plan create \
  --name "${PLAN_NAME}-win" \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku S1

# List available runtimes (Linux)
az webapp list-runtimes --os-type linux

# List available runtimes (Windows)
az webapp list-runtimes --os-type windows

# Create a web app (Linux)
az webapp create \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --plan $PLAN_NAME \
  --runtime "$RUNTIME"

# Create a web app from a Docker container
az webapp create \
  --name "${APP_NAME}-container" \
  --resource-group $RESOURCE_GROUP \
  --plan $PLAN_NAME \
  --container-image-name "mcr.microsoft.com/dotnet/samples:aspnetapp"

# Show web app details
az webapp show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "{Name:name, State:state, URL:defaultHostName, Plan:appServicePlanId}" \
  --output table

# =============================================================================
# 2. Configuring App Settings and Connection Strings
# =============================================================================

# Set app settings (key-value pairs)
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --settings \
    MyApiEndpoint="https://api.example.com" \
    MyApiKey="abc123" \
    ASPNETCORE_ENVIRONMENT="Production"

# Set a slot-specific (sticky) app setting
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot-settings \
    SLOT_NAME="production" \
    ENVIRONMENT_LABEL="Production"

# List all app settings
az webapp config appsettings list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --output table

# Delete an app setting
az webapp config appsettings delete \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --setting-names MyApiKey

# Set a connection string
az webapp config connection-string set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --connection-string-type SQLAzure \
  --settings \
    MyDatabase="Server=tcp:myserver.database.windows.net;Database=mydb;..."

# Configure general settings
az webapp config set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --always-on true \
  --min-tls-version 1.2 \
  --http20-enabled true \
  --ftps-state Disabled

# Enable HTTPS only
az webapp update \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --https-only true

# Configure run-from-package
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --settings WEBSITE_RUN_FROM_PACKAGE="1"

# =============================================================================
# 3. Deployment Methods
# =============================================================================

# --- ZIP Deploy ---
# Deploy a ZIP file to the web app
az webapp deploy \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --src-path ./myapp.zip \
  --type zip

# Alternative: using the Kudu REST API directly
# curl -X POST -u "<username>:<password>" \
#   --data-binary @myapp.zip \
#   "https://${APP_NAME}.scm.azurewebsites.net/api/zipdeploy"

# --- Local Git Deploy ---
# Configure local Git deployment
az webapp deployment source config-local-git \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# Get the deployment URL (add as a Git remote)
GIT_URL=$(az webapp deployment source config-local-git \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query url \
  --output tsv)

echo "Git remote URL: $GIT_URL"
# Then: git remote add azure $GIT_URL && git push azure main

# Get deployment credentials
az webapp deployment list-publishing-credentials \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "{Username:publishingUserName, Password:publishingPassword}" \
  --output table

# --- GitHub Actions Deployment ---
# Configure deployment from a GitHub repository
az webapp deployment source config \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --repo-url "https://github.com/username/repo" \
  --branch main \
  --git-token "YOUR_GITHUB_TOKEN"

# --- External Git Deploy ---
az webapp deployment source config \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --repo-url "https://github.com/Azure-Samples/app-service-web-dotnet-get-started.git" \
  --branch master \
  --manual-integration

# =============================================================================
# 4. Configuring Deployment Slots
# =============================================================================

# Create a deployment slot
az webapp deployment slot create \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME

# List all deployment slots
az webapp deployment slot list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --output table

# Configure slot-specific settings on the staging slot
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME \
  --slot-settings \
    SLOT_NAME="staging" \
    ENVIRONMENT_LABEL="Staging"

# Set app settings on a slot (non-sticky)
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME \
  --settings \
    MyApiEndpoint="https://api-staging.example.com"

# Deploy to a specific slot
az webapp deploy \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME \
  --src-path ./myapp.zip \
  --type zip

# Browse the staging slot
echo "Staging URL: https://${APP_NAME}-${SLOT_NAME}.azurewebsites.net"

# =============================================================================
# 5. Performing Slot Swaps
# =============================================================================

# Swap staging to production
az webapp deployment slot swap \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME \
  --target-slot production

# Swap with preview (multi-phase swap)
# Phase 1: Apply target slot settings to source slot
az webapp deployment slot swap \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME \
  --target-slot production \
  --action preview

# Verify the staging slot now has production settings applied
# (test your app at the staging URL)
echo "Verify at: https://${APP_NAME}-${SLOT_NAME}.azurewebsites.net"

# Phase 2: Complete the swap
az webapp deployment slot swap \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME \
  --target-slot production \
  --action swap

# Cancel a multi-phase swap (revert phase 1)
az webapp deployment slot swap \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME \
  --target-slot production \
  --action reset

# Configure auto-swap on a slot (Windows only)
az webapp deployment slot auto-swap \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot $SLOT_NAME \
  --auto-swap-slot production

# =============================================================================
# 6. Traffic Routing Between Slots
# =============================================================================

# Route 20% of production traffic to staging slot
az webapp traffic-routing set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --distribution staging=20

# Route traffic to multiple slots
az webapp traffic-routing set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --distribution staging=10 testing=5

# Show current traffic routing
az webapp traffic-routing show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# Clear traffic routing (100% to production)
az webapp traffic-routing clear \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# =============================================================================
# 7. Configuring Autoscale Rules
# =============================================================================

# Enable autoscale on the App Service plan
az monitor autoscale create \
  --name "${PLAN_NAME}-autoscale" \
  --resource-group $RESOURCE_GROUP \
  --resource $PLAN_NAME \
  --resource-type "Microsoft.Web/serverFarms" \
  --min-count 1 \
  --max-count 10 \
  --count 1

# Add a scale-out rule: Scale out by 1 instance when CPU > 70% for 10 minutes
az monitor autoscale rule create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --condition "CpuPercentage > 70 avg 10m" \
  --scale out 1

# Add a scale-in rule: Scale in by 1 instance when CPU < 30% for 10 minutes
az monitor autoscale rule create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --condition "CpuPercentage < 30 avg 10m" \
  --scale in 1

# Add a scale-out rule based on memory
az monitor autoscale rule create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --condition "MemoryPercentage > 80 avg 5m" \
  --scale out 2

# Add a scale-out rule based on HTTP queue length
az monitor autoscale rule create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --condition "HttpQueueLength > 100 avg 5m" \
  --scale out 1

# Add a scale rule with a specific cool-down period (15 minutes)
az monitor autoscale rule create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --condition "CpuPercentage > 90 avg 5m" \
  --scale out 3 \
  --cooldown 15

# Add a schedule-based autoscale profile (weekdays, business hours)
az monitor autoscale profile create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --name "weekday-profile" \
  --min-count 2 \
  --max-count 10 \
  --count 4 \
  --recurrence week Mon Tue Wed Thu Fri \
  --timezone "Eastern Standard Time" \
  --start "08:00" \
  --end "18:00"

# Show autoscale settings
az monitor autoscale show \
  --name "${PLAN_NAME}-autoscale" \
  --resource-group $RESOURCE_GROUP

# List autoscale rules
az monitor autoscale rule list \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --output table

# =============================================================================
# 8. Diagnostic Logging
# =============================================================================

# Enable application logging (filesystem)
az webapp log config \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --application-logging filesystem \
  --level information

# Enable application logging (blob storage)
# az webapp log config \
#   --name $APP_NAME \
#   --resource-group $RESOURCE_GROUP \
#   --application-logging azureblobstorage \
#   --level warning

# Enable web server logging (Windows only)
az webapp log config \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --web-server-logging filesystem \
  --detailed-error-messages true \
  --failed-request-tracing true

# Stream logs in real time
az webapp log tail \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# Download log files as a ZIP
az webapp log download \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --log-file webapp_logs.zip

# =============================================================================
# 9. Custom Domains and SSL
# =============================================================================

# Add a custom domain (after DNS records are configured)
az webapp config hostname add \
  --webapp-name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --hostname "www.example.com"

# Create a managed certificate (free)
az webapp config ssl create \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --hostname "www.example.com"

# Bind an SSL certificate
# az webapp config ssl bind \
#   --name $APP_NAME \
#   --resource-group $RESOURCE_GROUP \
#   --certificate-thumbprint "<THUMBPRINT>" \
#   --ssl-type SNI

# Enable client certificate authentication
az webapp update \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --set clientCertEnabled=true \
  --set clientCertMode=Required

# =============================================================================
# 10. Networking
# =============================================================================

# Add an access restriction rule (allow specific IP)
az webapp config access-restriction add \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --rule-name "AllowOffice" \
  --action Allow \
  --ip-address "203.0.113.0/24" \
  --priority 100

# Add an access restriction rule (allow VNet subnet)
# az webapp config access-restriction add \
#   --name $APP_NAME \
#   --resource-group $RESOURCE_GROUP \
#   --rule-name "AllowVNet" \
#   --action Allow \
#   --vnet-name myVNet \
#   --subnet mySubnet \
#   --priority 200

# Show access restrictions
az webapp config access-restriction show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# Show outbound IP addresses
az webapp show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "outboundIpAddresses" \
  --output tsv

# Show all possible outbound IP addresses
az webapp show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "possibleOutboundIpAddresses" \
  --output tsv

# =============================================================================
# 11. Useful Management Commands
# =============================================================================

# Restart the web app
az webapp restart \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# Stop the web app
az webapp stop \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# Start the web app
az webapp start \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# Get the publishing profile (for CI/CD)
az webapp deployment list-publishing-profiles \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --xml

# Scale up the App Service plan
az appservice plan update \
  --name $PLAN_NAME \
  --resource-group $RESOURCE_GROUP \
  --sku P1V2

# Scale out manually (set instance count)
az appservice plan update \
  --name $PLAN_NAME \
  --resource-group $RESOURCE_GROUP \
  --number-of-workers 3

# =============================================================================
# 12. Cleanup
# =============================================================================

# Delete the resource group (and all resources in it)
az group delete \
  --name $RESOURCE_GROUP \
  --yes --no-wait
