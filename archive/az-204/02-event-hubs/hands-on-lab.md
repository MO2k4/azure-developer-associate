# Hands-On Labs -- Azure Event Hubs (Archived from AZ-204)

> **Archive notice:** These labs were extracted from the AZ-204 event-based solutions module. Event Hubs is not part of the AI-200 exam scope.

## Prerequisites

- Azure subscription
- Azure CLI installed (`az --version`)
- .NET 8 SDK installed (`dotnet --version`)
- Visual Studio Code or Visual Studio

---

## Lab 1: Create Event Hub, Send and Receive Events with .NET SDK

### Objective

Create an Event Hubs namespace and event hub, then send and receive events using the .NET SDK with EventProcessorClient.

### Step 1: Set Up Variables

```bash
RESOURCE_GROUP="rg-eventhubs-lab"
LOCATION="eastus"
EH_NAMESPACE="ehns-lab-$RANDOM"
EH_NAME="eh-orders"
STORAGE_NAME="stehcheckpoint$RANDOM"
CONTAINER_NAME="checkpoints"

az group create --name $RESOURCE_GROUP --location $LOCATION
```

### Step 2: Create Event Hubs Namespace and Event Hub

```bash
az eventhubs namespace create \
  --name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard \
  --capacity 1

az eventhubs eventhub create \
  --name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --partition-count 4 \
  --message-retention 1

az eventhubs eventhub consumer-group create \
  --name "order-processor" \
  --eventhub-name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP

EH_CONNECTION=$(az eventhubs namespace authorization-rule keys list \
  --name RootManageSharedAccessKey \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --query "primaryConnectionString" --output tsv)

echo "Connection String: $EH_CONNECTION"
```

### Step 3: Create Storage Account for Checkpointing

```bash
az storage account create \
  --name $STORAGE_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

az storage container create \
  --name $CONTAINER_NAME \
  --account-name $STORAGE_NAME

STORAGE_CONNECTION=$(az storage account show-connection-string \
  --name $STORAGE_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "connectionString" --output tsv)
```

### Step 4: Create the .NET Console Application

```bash
mkdir EventHubsLab && cd EventHubsLab
dotnet new console --name EventHubsLab
cd EventHubsLab

dotnet add package Azure.Messaging.EventHubs
dotnet add package Azure.Messaging.EventHubs.Processor
dotnet add package Azure.Storage.Blobs
```

(See code in the original AZ-204 event-based solutions hands-on-lab for the full Program.cs)

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Lab 2: Implement Event Hubs Capture to Blob Storage

### Objective

Enable Event Hubs Capture to automatically archive events to Azure Blob Storage in Avro format.

(See the original AZ-204 event-based solutions hands-on-lab for the full lab steps)

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```
