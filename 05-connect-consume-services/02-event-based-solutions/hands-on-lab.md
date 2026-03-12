# Hands-On Labs -- Develop Event-Based Solutions

## Prerequisites

- Azure subscription
- Azure CLI installed (`az --version`)
- .NET 8 SDK installed (`dotnet --version`)
- Visual Studio Code or Visual Studio

---

## Lab 1: Create Event Grid Custom Topic and Subscribe with Azure Function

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

# Get the topic endpoint and key
TOPIC_ENDPOINT=$(az eventgrid topic show \
  --name $TOPIC_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "endpoint" --output tsv)

TOPIC_KEY=$(az eventgrid topic key list \
  --name $TOPIC_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "key1" --output tsv)

echo "Topic Endpoint: $TOPIC_ENDPOINT"
echo "Topic Key: $TOPIC_KEY"
```

### Step 3: Create the Azure Function App

```bash
# Create storage account for the function app
az storage account create \
  --name $STORAGE_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

# Create the function app
az functionapp create \
  --name $FUNCTION_APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --storage-account $STORAGE_NAME \
  --consumption-plan-location $LOCATION \
  --runtime dotnet-isolated \
  --functions-version 4
```

### Step 4: Create the Function Code

Create a new directory and initialize the project:

```bash
mkdir EventGridFunction && cd EventGridFunction
dotnet new func --name EventGridFunction --worker-runtime dotnet-isolated
cd EventGridFunction

# Add the Event Grid extension
dotnet add package Microsoft.Azure.Functions.Worker.Extensions.EventGrid
```

Create the function file `HandleEventGridEvent.cs`:

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Azure.Messaging.EventGrid;

namespace EventGridFunction
{
    public class HandleEventGridEvent
    {
        private readonly ILogger<HandleEventGridEvent> _logger;

        public HandleEventGridEvent(ILogger<HandleEventGridEvent> logger)
        {
            _logger = logger;
        }

        [Function("HandleEventGridEvent")]
        public void Run(
            [EventGridTrigger] EventGridEvent eventGridEvent)
        {
            _logger.LogInformation("Event Type: {type}", eventGridEvent.EventType);
            _logger.LogInformation("Subject: {subject}", eventGridEvent.Subject);
            _logger.LogInformation("Data: {data}", eventGridEvent.Data.ToString());
        }
    }
}
```

Deploy the function:

```bash
func azure functionapp publish $FUNCTION_APP_NAME
```

### Step 5: Create the Event Subscription

```bash
FUNCTION_ENDPOINT="https://$FUNCTION_APP_NAME.azurewebsites.net/runtime/webhooks/eventgrid?functionName=HandleEventGridEvent&code=$(az functionapp keys list --name $FUNCTION_APP_NAME --resource-group $RESOURCE_GROUP --query "systemKeys.eventgrid_extension" --output tsv)"

az eventgrid event-subscription create \
  --name "sub-function-handler" \
  --source-resource-id $(az eventgrid topic show --name $TOPIC_NAME --resource-group $RESOURCE_GROUP --query "id" --output tsv) \
  --endpoint "$FUNCTION_ENDPOINT" \
  --endpoint-type webhook \
  --event-delivery-schema eventgridschema \
  --included-event-types "Contoso.Orders.OrderCreated" "Contoso.Orders.OrderUpdated"
```

### Step 6: Publish Test Events

```bash
# Publish an event using curl
curl -X POST "$TOPIC_ENDPOINT" \
  -H "aeg-sas-key: $TOPIC_KEY" \
  -H "Content-Type: application/json" \
  -d '[{
    "id": "'$(uuidgen)'",
    "eventType": "Contoso.Orders.OrderCreated",
    "subject": "orders/1001",
    "eventTime": "'$(date -u +%Y-%m-%dT%H:%M:%SZ)'",
    "data": {
      "orderId": "1001",
      "customerName": "Alice",
      "totalAmount": 49.99
    },
    "dataVersion": "1.0"
  }]'

echo "Event published. Check function logs."
```

### Step 7: Verify Event Delivery

```bash
# Check function invocation logs
az monitor activity-log list \
  --resource-group $RESOURCE_GROUP \
  --query "[?contains(operationName.value, 'Microsoft.EventGrid')]" \
  --output table

# Stream function logs
func azure functionapp logstream $FUNCTION_APP_NAME
```

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Lab 2: Create Event Hub, Send and Receive Events with .NET SDK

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
# Create the namespace (Standard tier for consumer groups and Capture)
az eventhubs namespace create \
  --name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard \
  --capacity 1

# Create the event hub with 4 partitions and 1-day retention
az eventhubs eventhub create \
  --name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --partition-count 4 \
  --message-retention 1

# Create a consumer group
az eventhubs eventhub consumer-group create \
  --name "order-processor" \
  --eventhub-name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP

# Get the connection string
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

# Create blob container for checkpoints
az storage container create \
  --name $CONTAINER_NAME \
  --account-name $STORAGE_NAME

STORAGE_CONNECTION=$(az storage account show-connection-string \
  --name $STORAGE_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "connectionString" --output tsv)

echo "Storage Connection: $STORAGE_CONNECTION"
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

Replace the contents of `Program.cs`:

```csharp
using System.Text;
using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Consumer;
using Azure.Messaging.EventHubs.Processor;
using Azure.Messaging.EventHubs.Producer;
using Azure.Storage.Blobs;

// Replace with your actual connection strings
string ehConnectionString = "<EVENT_HUBS_CONNECTION_STRING>";
string eventHubName = "eh-orders";
string storageConnectionString = "<STORAGE_CONNECTION_STRING>";
string blobContainerName = "checkpoints";
string consumerGroup = "order-processor";

Console.WriteLine("=== Azure Event Hubs Lab ===\n");

// --- PRODUCER: Send Events ---
Console.WriteLine("Sending events...");
await using var producer = new EventHubProducerClient(ehConnectionString, eventHubName);

// Send events with partition keys
string[] customers = { "customer-A", "customer-B", "customer-C" };

foreach (var customer in customers)
{
    using EventDataBatch batch = await producer.CreateBatchAsync(
        new CreateBatchOptions { PartitionKey = customer });

    for (int i = 1; i <= 5; i++)
    {
        var eventData = new EventData(Encoding.UTF8.GetBytes(
            $"{{\"customer\": \"{customer}\", \"orderId\": {i}, \"amount\": {i * 10.50}}}"));
        eventData.ContentType = "application/json";
        eventData.Properties["priority"] = i <= 2 ? "high" : "normal";

        if (!batch.TryAdd(eventData))
        {
            Console.WriteLine($"  Warning: Event too large for batch");
            break;
        }
    }

    await producer.SendAsync(batch);
    Console.WriteLine($"  Sent 5 events for {customer} (partition key: {customer})");
}

Console.WriteLine($"Total: {customers.Length * 5} events sent.\n");

// --- CONSUMER: Process Events with Checkpointing ---
Console.WriteLine("Starting event processor...");

var storageClient = new BlobContainerClient(storageConnectionString, blobContainerName);
await storageClient.CreateIfNotExistsAsync();

var processor = new EventProcessorClient(
    storageClient, consumerGroup, ehConnectionString, eventHubName);

int processedCount = 0;
var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

processor.ProcessEventAsync += async (ProcessEventArgs args) =>
{
    if (args.HasEvent)
    {
        string body = Encoding.UTF8.GetString(args.Data.Body.ToArray());
        string partition = args.Partition.PartitionId;
        long sequence = args.Data.SequenceNumber;

        Console.WriteLine($"  [{partition}] Seq={sequence}: {body}");

        processedCount++;

        // Checkpoint every 5 events
        if (processedCount % 5 == 0)
        {
            await args.UpdateCheckpointAsync();
            Console.WriteLine($"  >>> Checkpoint at partition {partition}, sequence {sequence}");
        }
    }
};

processor.ProcessErrorAsync += (ProcessErrorEventArgs args) =>
{
    Console.WriteLine($"  Error [{args.PartitionId}]: {args.Exception.Message}");
    return Task.CompletedTask;
};

await processor.StartProcessingAsync();

try
{
    await Task.Delay(Timeout.Infinite, cts.Token);
}
catch (TaskCanceledException) { }

await processor.StopProcessingAsync();

Console.WriteLine($"\nProcessed {processedCount} events total.");
Console.WriteLine("Lab complete!");
```

### Step 5: Run the Application

```bash
dotnet run
```

### Step 6: Verify

```bash
# Check partition information
az eventhubs eventhub show \
  --name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --query "{name:name, partitions:partitionCount, retention:messageRetentionInDays}" \
  --output table

# List consumer groups
az eventhubs eventhub consumer-group list \
  --eventhub-name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --output table
```

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Lab 3: Implement Event Hubs Capture to Blob Storage

### Objective

Enable Event Hubs Capture to automatically archive events to Azure Blob Storage in Avro format.

### Step 1: Set Up Variables

```bash
RESOURCE_GROUP="rg-ehcapture-lab"
LOCATION="eastus"
EH_NAMESPACE="ehns-capture-$RANDOM"
EH_NAME="eh-telemetry"
CAPTURE_STORAGE="stehcapture$RANDOM"
CAPTURE_CONTAINER="event-archive"

az group create --name $RESOURCE_GROUP --location $LOCATION
```

### Step 2: Create Storage Account for Capture

```bash
az storage account create \
  --name $CAPTURE_STORAGE \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

az storage container create \
  --name $CAPTURE_CONTAINER \
  --account-name $CAPTURE_STORAGE

CAPTURE_STORAGE_ID=$(az storage account show \
  --name $CAPTURE_STORAGE \
  --resource-group $RESOURCE_GROUP \
  --query "id" --output tsv)
```

### Step 3: Create Event Hub with Capture Enabled

```bash
# Create namespace
az eventhubs namespace create \
  --name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard \
  --capacity 1

# Create event hub with Capture enabled
az eventhubs eventhub create \
  --name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --partition-count 4 \
  --message-retention 1 \
  --enable-capture true \
  --capture-interval 60 \
  --capture-size-limit 10485760 \
  --destination-name "EventHubArchive.AzureBlockBlob" \
  --storage-account $CAPTURE_STORAGE_ID \
  --blob-container $CAPTURE_CONTAINER \
  --archive-name-format "{Namespace}/{EventHub}/{PartitionId}/{Year}/{Month}/{Day}/{Hour}/{Minute}/{Second}"
```

Capture configuration parameters:
- `--capture-interval 60` -- capture window of 60 seconds (range: 60-900)
- `--capture-size-limit 10485760` -- capture size window of 10 MB (range: 10485760-524288000)
- `--archive-name-format` -- naming convention for captured Avro files

### Step 4: Send Test Events

Create a quick sender application:

```bash
mkdir CaptureTest && cd CaptureTest
dotnet new console --name CaptureTest
cd CaptureTest
dotnet add package Azure.Messaging.EventHubs
```

`Program.cs`:

```csharp
using System.Text;
using System.Text.Json;
using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Producer;

string connectionString = "<EVENT_HUBS_CONNECTION_STRING>";
string eventHubName = "eh-telemetry";

await using var producer = new EventHubProducerClient(connectionString, eventHubName);

Console.WriteLine("Sending telemetry events for capture...");

// Send 500 events to ensure capture triggers
for (int batch = 0; batch < 10; batch++)
{
    using EventDataBatch eventBatch = await producer.CreateBatchAsync();

    for (int i = 0; i < 50; i++)
    {
        var telemetry = new
        {
            deviceId = $"device-{(i % 5) + 1:D3}",
            temperature = 20.0 + Random.Shared.NextDouble() * 15,
            humidity = 40.0 + Random.Shared.NextDouble() * 30,
            timestamp = DateTime.UtcNow.ToString("o")
        };

        var eventData = new EventData(
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetry)));
        eventData.ContentType = "application/json";

        if (!eventBatch.TryAdd(eventData))
            break;
    }

    await producer.SendAsync(eventBatch);
    Console.WriteLine($"  Batch {batch + 1}: Sent {eventBatch.Count} events");
}

Console.WriteLine("\n500 events sent. Wait 1-2 minutes for Capture to write files.");
Console.WriteLine("Then check the storage container for Avro files.");
```

Run the sender:

```bash
dotnet run
```

### Step 5: Verify Captured Files

Wait 1-2 minutes for the capture interval to trigger, then check the storage container:

```bash
# List captured Avro files
az storage blob list \
  --container-name $CAPTURE_CONTAINER \
  --account-name $CAPTURE_STORAGE \
  --output table \
  --query "[].{Name:name, Size:properties.contentLength, LastModified:properties.lastModified}"
```

You should see Avro files organized by the naming pattern:
`{Namespace}/{EventHub}/{PartitionId}/{Year}/{Month}/{Day}/{Hour}/{Minute}/{Second}.avro`

### Step 6: Read Captured Avro Files (Optional)

To read the Avro files, you can use the Apache Avro library:

```bash
dotnet add package Apache.Avro
dotnet add package Azure.Storage.Blobs
```

```csharp
// Snippet to download and inspect a captured Avro file
using Azure.Storage.Blobs;
using Avro.File;
using Avro.Generic;

string storageConnection = "<STORAGE_CONNECTION_STRING>";
var blobServiceClient = new BlobServiceClient(storageConnection);
var containerClient = blobServiceClient.GetBlobContainerClient("event-archive");

await foreach (var blobItem in containerClient.GetBlobsAsync())
{
    if (blobItem.Name.EndsWith(".avro"))
    {
        Console.WriteLine($"\nReading: {blobItem.Name}");

        var blobClient = containerClient.GetBlobClient(blobItem.Name);
        var download = await blobClient.DownloadAsync();

        using var reader = DataFileReader<GenericRecord>.OpenReader(download.Value.Content);
        while (reader.HasNext())
        {
            var record = reader.Next();
            var body = Encoding.UTF8.GetString((byte[])record["Body"]);
            Console.WriteLine($"  Body: {body}");
        }
    }
}
```

### Step 7: Check Capture Metrics

```bash
# View Event Hubs metrics
az monitor metrics list \
  --resource $(az eventhubs namespace show --name $EH_NAMESPACE --resource-group $RESOURCE_GROUP --query id --output tsv) \
  --metric "CapturedMessages" \
  --interval PT1M \
  --output table
```

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Summary of Key Takeaways from Labs

| Lab | Key Concepts Practiced |
|-----|----------------------|
| Lab 1 | Custom topics, event subscriptions, EventGridTrigger, webhook validation, event filtering |
| Lab 2 | EventHubProducerClient, EventProcessorClient, partition keys, checkpointing, consumer groups |
| Lab 3 | Event Hubs Capture, Avro format, time/size windows, storage archive structure |
