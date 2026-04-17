# Hands-On Labs: Azure App Service Web Apps

## Prerequisites

- Azure subscription (free trial works)
- Azure CLI installed and authenticated (`az login`)
- A terminal/shell environment

---

## Lab 1: Create and Configure an App Service Web App with Custom Settings

### Objective
Create an App Service web app, configure app settings and connection strings, enable logging, and verify the configuration is accessible from the application.

### Step 1: Set Up Variables and Resource Group

```bash
# Set variables
RESOURCE_GROUP="az204-lab-appservice-rg"
LOCATION="eastus"
PLAN_NAME="az204-lab-plan"
APP_NAME="az204-lab-app-$(date +%s)"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION
```

**Expected output:**
```json
{
  "id": "/subscriptions/.../resourceGroups/az204-lab-appservice-rg",
  "location": "eastus",
  "name": "az204-lab-appservice-rg",
  "properties": { "provisioningState": "Succeeded" }
}
```

### Step 2: Create the App Service Plan and Web App

```bash
# Create a Standard S1 App Service plan (Linux)
az appservice plan create \
  --name $PLAN_NAME \
  --resource-group $RESOURCE_GROUP \
  --sku S1 \
  --is-linux

# Create a web app with .NET 8 runtime
az webapp create \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --plan $PLAN_NAME \
  --runtime "DOTNET:8.0"

# Verify the app is running
az webapp show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "{Name:name, State:state, URL:defaultHostName}" \
  --output table
```

**Expected output:**
```
Name                     State    URL
-----------------------  -------  ------------------------------------
az204-lab-app-1234567    Running  az204-lab-app-1234567.azurewebsites.net
```

### Step 3: Configure App Settings

```bash
# Set multiple app settings
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --settings \
    APP_ENV="production" \
    API_ENDPOINT="https://api.example.com/v2" \
    MAX_RETRY_COUNT="3" \
    ENABLE_CACHING="true"

# Verify settings
az webapp config appsettings list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --output table
```

**Expected output:**
```
Name              SlotSetting    Value
----------------  -------------  --------------------------------
APP_ENV           False          production
API_ENDPOINT      False          https://api.example.com/v2
MAX_RETRY_COUNT   False          3
ENABLE_CACHING    False          true
```

### Step 4: Configure a Slot-Specific Setting

```bash
# Set a slot-specific setting (will NOT swap during slot swaps)
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot-settings \
    SLOT_IDENTIFIER="production" \
    LOGGING_LEVEL="Warning"

# Verify the slot setting flag
az webapp config appsettings list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "[?slotSetting==\`true\`].{Name:name, Value:value, SlotSetting:slotSetting}" \
  --output table
```

**Expected output:**
```
Name              Value        SlotSetting
----------------  -----------  -----------
SLOT_IDENTIFIER   production   True
LOGGING_LEVEL     Warning      True
```

### Step 5: Configure a Connection String

```bash
# Set a connection string
az webapp config connection-string set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --connection-string-type Custom \
  --settings \
    CacheConnection="redis-server.example.com:6380,password=abc,ssl=True"

# Verify
az webapp config connection-string list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --output table
```

### Step 6: Configure General Settings

```bash
# Enable HTTPS only, set TLS minimum version, enable Always On
az webapp update \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --https-only true

az webapp config set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --min-tls-version 1.2 \
  --always-on true \
  --http20-enabled true
```

### Step 7: Enable Diagnostic Logging

```bash
# Enable application logging (filesystem)
az webapp log config \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --application-logging filesystem \
  --level information

# Stream logs (run in a separate terminal; press Ctrl+C to stop)
# az webapp log tail --name $APP_NAME --resource-group $RESOURCE_GROUP
```

### Step 8: Verify by Browsing

```bash
# Open the app in a browser
echo "Browse to: https://${APP_NAME}.azurewebsites.net"

# Or use curl to check the response
curl -s -o /dev/null -w "%{http_code}" "https://${APP_NAME}.azurewebsites.net"
```

---

## Lab 2: Set Up Deployment Slots with Traffic Routing

### Objective
Create a staging deployment slot, deploy different content, configure traffic routing for a canary deployment, and perform a slot swap.

### Step 1: Create a Staging Slot

```bash
# Using the same variables from Lab 1

# Create a staging deployment slot
az webapp deployment slot create \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot staging

# Verify the slot was created
az webapp deployment slot list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --output table
```

**Expected output:**
```
Name     State    ResourceGroup
-------  -------  -------------------------
staging  Running  az204-lab-appservice-rg
```

### Step 2: Configure Slot-Specific Settings on Staging

```bash
# Set slot-specific settings on the staging slot
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot staging \
  --slot-settings \
    SLOT_IDENTIFIER="staging" \
    LOGGING_LEVEL="Debug"

# Set non-sticky settings on the staging slot
az webapp config appsettings set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot staging \
  --settings \
    API_ENDPOINT="https://api-staging.example.com/v2" \
    APP_VERSION="2.0.0-beta"

# Compare settings between production and staging
echo "=== Production Settings ==="
az webapp config appsettings list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "[].{Name:name, Value:value, Sticky:slotSetting}" \
  --output table

echo ""
echo "=== Staging Settings ==="
az webapp config appsettings list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot staging \
  --query "[].{Name:name, Value:value, Sticky:slotSetting}" \
  --output table
```

### Step 3: Deploy to the Staging Slot

```bash
# Deploy from a sample repository to the staging slot
az webapp deployment source config \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot staging \
  --repo-url "https://github.com/Azure-Samples/app-service-web-dotnet-get-started.git" \
  --branch master \
  --manual-integration

# Verify the staging slot is accessible
echo "Staging URL: https://${APP_NAME}-staging.azurewebsites.net"
curl -s -o /dev/null -w "Staging HTTP Status: %{http_code}\n" \
  "https://${APP_NAME}-staging.azurewebsites.net"
```

### Step 4: Configure Traffic Routing (Canary Deployment)

```bash
# Route 20% of production traffic to the staging slot
az webapp traffic-routing set \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --distribution staging=20

# Verify traffic routing configuration
az webapp traffic-routing show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP
```

**Expected output:**
```json
[
  {
    "actionHostName": "az204-lab-app-1234567-staging.azurewebsites.net",
    "reroutePercentage": 20.0,
    "name": "staging"
  }
]
```

### Step 5: Test Traffic Routing

```bash
# Make multiple requests and check the routing cookie
for i in {1..10}; do
  COOKIE=$(curl -s -I "https://${APP_NAME}.azurewebsites.net" 2>/dev/null \
    | grep -i "x-ms-routing-name" | head -1)
  echo "Request $i: $COOKIE"
done

# Manually opt into the staging slot
echo ""
echo "Opt into staging: https://${APP_NAME}.azurewebsites.net/?x-ms-routing-name=staging"
echo "Opt back to production: https://${APP_NAME}.azurewebsites.net/?x-ms-routing-name=self"
```

### Step 6: Perform a Swap with Preview

```bash
# Phase 1: Apply production settings to staging (preview)
az webapp deployment slot swap \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot staging \
  --target-slot production \
  --action preview

echo "Preview phase complete. Verify staging with production settings:"
echo "URL: https://${APP_NAME}-staging.azurewebsites.net"

# Check that staging now has production slot-specific settings
az webapp config appsettings list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot staging \
  --query "[?name=='SLOT_IDENTIFIER'].{Name:name, Value:value}" \
  --output table
# SLOT_IDENTIFIER should still show "staging" because it is slot-specific
```

### Step 7: Complete or Cancel the Swap

```bash
# Option A: Complete the swap
az webapp deployment slot swap \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --slot staging \
  --target-slot production \
  --action swap

echo "Swap completed!"

# Option B: Cancel the swap (uncomment to use instead)
# az webapp deployment slot swap \
#   --name $APP_NAME \
#   --resource-group $RESOURCE_GROUP \
#   --slot staging \
#   --target-slot production \
#   --action reset
# echo "Swap cancelled!"

# Verify the swap - check settings on production
az webapp config appsettings list \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "[].{Name:name, Value:value}" \
  --output table
```

### Step 8: Clear Traffic Routing

```bash
# Reset traffic routing to 100% production
az webapp traffic-routing clear \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP

# Verify
az webapp traffic-routing show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP
```

---

## Lab 3: Configure Autoscaling Rules Based on CPU Metrics

### Objective
Configure autoscale rules on the App Service plan to automatically scale out when CPU exceeds a threshold and scale in when CPU drops.

### Step 1: Enable Autoscale

```bash
# Get the App Service plan resource ID
PLAN_ID=$(az appservice plan show \
  --name $PLAN_NAME \
  --resource-group $RESOURCE_GROUP \
  --query id \
  --output tsv)

echo "Plan ID: $PLAN_ID"

# Create an autoscale setting with default profile
az monitor autoscale create \
  --name "${PLAN_NAME}-autoscale" \
  --resource-group $RESOURCE_GROUP \
  --resource $PLAN_NAME \
  --resource-type "Microsoft.Web/serverFarms" \
  --min-count 1 \
  --max-count 5 \
  --count 1
```

**Expected output:**
```json
{
  "enabled": true,
  "name": "az204-lab-plan-autoscale",
  "profiles": [
    {
      "capacity": {
        "default": "1",
        "maximum": "5",
        "minimum": "1"
      },
      "name": "default",
      "rules": []
    }
  ]
}
```

### Step 2: Add a Scale-Out Rule (CPU > 70%)

```bash
# Scale out by 1 instance when average CPU exceeds 70% over 10 minutes
az monitor autoscale rule create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --condition "CpuPercentage > 70 avg 10m" \
  --scale out 1

echo "Scale-out rule created: CPU > 70% avg over 10 min -> add 1 instance"
```

### Step 3: Add a Scale-In Rule (CPU < 30%)

```bash
# Scale in by 1 instance when average CPU drops below 30% over 10 minutes
az monitor autoscale rule create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --condition "CpuPercentage < 30 avg 10m" \
  --scale in 1

echo "Scale-in rule created: CPU < 30% avg over 10 min -> remove 1 instance"
```

### Step 4: Add a Memory-Based Scale-Out Rule

```bash
# Scale out by 2 instances when memory exceeds 80% over 5 minutes
az monitor autoscale rule create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --condition "MemoryPercentage > 80 avg 5m" \
  --scale out 2

echo "Memory scale-out rule created: Memory > 80% avg over 5 min -> add 2 instances"
```

### Step 5: Verify Autoscale Configuration

```bash
# Show the full autoscale configuration
az monitor autoscale show \
  --name "${PLAN_NAME}-autoscale" \
  --resource-group $RESOURCE_GROUP \
  --output json

# List all rules
az monitor autoscale rule list \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --output table
```

**Expected output (rules):**
```
Condition                           Scale
----------------------------------  -----------
CpuPercentage > 70.0 avg 10m       out 1
CpuPercentage < 30.0 avg 10m       in 1
MemoryPercentage > 80.0 avg 5m     out 2
```

### Step 6: Add a Schedule-Based Profile (Optional)

```bash
# Add a profile for business hours with higher minimum instances
az monitor autoscale profile create \
  --resource-group $RESOURCE_GROUP \
  --autoscale-name "${PLAN_NAME}-autoscale" \
  --name "business-hours" \
  --min-count 2 \
  --max-count 5 \
  --count 3 \
  --recurrence week Mon Tue Wed Thu Fri \
  --timezone "Eastern Standard Time" \
  --start "08:00" \
  --end "18:00"

echo "Schedule profile created: M-F 8am-6pm EST, min 2 / default 3 / max 5"
```

### Step 7: Monitor Autoscale Activity

```bash
# View autoscale activity log (recent scale events)
az monitor autoscale show \
  --name "${PLAN_NAME}-autoscale" \
  --resource-group $RESOURCE_GROUP \
  --query "{Enabled:enabled, Profiles:profiles[*].{Name:name, Min:capacity.minimum, Max:capacity.maximum, Default:capacity.default, RuleCount:length(rules)}}" \
  --output table

# Check the current instance count
az appservice plan show \
  --name $PLAN_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "{Name:name, SKU:sku.name, Workers:numberOfWorkers, MaxWorkers:maximumNumberOfWorkers}" \
  --output table
```

### Step 8: Generate Load to Test (Optional)

```bash
# Install Apache Bench if available, or use a simple loop
# This generates load to trigger the autoscale rules

echo "Generating load to test autoscale (press Ctrl+C to stop)..."
echo "Monitor in Azure Portal > App Service Plan > Scale out > Run history"

# Simple load generator (adjust URL)
# for i in {1..10000}; do
#   curl -s "https://${APP_NAME}.azurewebsites.net" > /dev/null &
# done
# wait

echo "Check the Azure portal for autoscale activity after a few minutes."
```

---

## Cleanup

Run the following commands to delete all resources created in these labs:

```bash
# Delete the resource group (removes all resources)
az group delete \
  --name $RESOURCE_GROUP \
  --yes --no-wait

echo "Resource group deletion initiated. Resources will be cleaned up in the background."
```

**Verify cleanup:**
```bash
# Check if the resource group still exists (may take a few minutes)
az group show --name $RESOURCE_GROUP 2>/dev/null \
  && echo "Still deleting..." \
  || echo "Resource group deleted successfully"
```

---

## Key Takeaways

After completing these labs, you should be comfortable with:

1. **Lab 1**: Creating App Service plans and web apps, configuring app settings (including slot-specific settings), connection strings, general settings, and diagnostic logging via the CLI.

2. **Lab 2**: Creating deployment slots, configuring slot-specific settings, setting up traffic routing for canary deployments, performing swap-with-preview, and understanding the difference between slot-specific and swappable settings.

3. **Lab 3**: Creating autoscale settings with metric-based rules (CPU, memory) and schedule-based profiles. Understanding how scale-out and scale-in rules work together, and the importance of defining both directions to avoid single-direction scaling.
