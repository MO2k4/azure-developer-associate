# Hands-On Lab -- Azure Event Grid

## Prerequisites

- Azure subscription
- Azure CLI installed
- .NET 8 SDK installed

---

## Lab: Create Event Grid Custom Topic and Subscribe with Azure Function

### Objective

Create a custom Event Grid topic, deploy an Azure Function that handles events, and publish test events.

### Step 1: Set Up Variables

```bash
RESOURCE_GROUP="rg-eventgrid-lab"
LOCATION="eastus"
TOPIC_NAME="eg-topic-lab-$RANDOM"
FUNCTION_APP_NAME="func-eghandler-$RANDOM"
STORAGE_NAME="stfunceg$RANDOM"

az group create --name $RESOURCE_GROUP --location $LOCATION
```

### Step 2: Create the Event Grid Custom Topic

```bash
az eventgrid topic create \
  --name $TOPIC_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --input-schema eventgridschema

TOPIC_ENDPOINT=$(az eventgrid topic show \
  --name $TOPIC_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "endpoint" --output tsv)

TOPIC_KEY=$(az eventgrid topic key list \
  --name $TOPIC_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "key1" --output tsv)
```

### Step 3-7: Create Function, Subscribe, Publish, Verify

(See full lab steps in the study materials. The lab creates an Azure Function with EventGridTrigger, creates an event subscription, publishes test events, and verifies delivery.)

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```
