# Hands-On Lab - Azure App Configuration

## Prerequisites

- Azure subscription (free tier works)
- Azure CLI installed (`az --version`)
- .NET 8 SDK installed (`dotnet --version`)
- Visual Studio Code or Visual Studio

## Lab: Set Up Azure App Configuration with Feature Flags

### Objective

Create an Azure App Configuration store, configure key-value pairs with labels, set up feature flags, and implement dynamic configuration refresh with a sentinel key.

### Step 1: Create Azure Resources

```bash
RESOURCE_GROUP="rg-ai200-appconfig-lab"
LOCATION="eastus"
APPCONFIG_NAME="appconfig-lab-$(openssl rand -hex 4)"

az group create --name $RESOURCE_GROUP --location $LOCATION

az appconfig create \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --sku Standard

# Add key-value pairs with labels
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Default)" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Dev)" --label Development --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Prod)" --label Production --yes

az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "white" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "green" --label Development --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "blue" --label Production --yes

az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:FontSize" --value "14" --yes

# Set up sentinel key
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Sentinel" --value "1" --yes

# Create feature flags
az appconfig feature set --name $APPCONFIG_NAME --feature Beta --yes
az appconfig feature enable --name $APPCONFIG_NAME --feature Beta --yes
az appconfig feature set --name $APPCONFIG_NAME --feature DarkMode --yes

APPCONFIG_CONN=$(az appconfig credential list \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --query "[?name=='Primary Read Only'].connectionString" -o tsv)

echo "Connection String: $APPCONFIG_CONN"
```

### Step 2: Create ASP.NET Core Web Application

```bash
mkdir appconfig-lab && cd appconfig-lab
dotnet new mvc
dotnet add package Microsoft.Azure.AppConfiguration.AspNetCore
dotnet add package Microsoft.FeatureManagement.AspNetCore
```

(See the AI-200 study guide for updated code examples in later chunks.)

### Step 3: Test Dynamic Refresh

```bash
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "yellow" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Sentinel" --value "2" --yes
# Wait 10 seconds, then refresh the browser
```

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```
