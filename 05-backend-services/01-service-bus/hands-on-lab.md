# Hands-On Labs - Develop Message-Based Solutions

## Prerequisites

- Azure subscription
- .NET 8 SDK (or later)
- Azure CLI installed and authenticated (`az login`)
- Visual Studio Code or Visual Studio

---

## Lab 1: Create Service Bus Queue, Send and Receive Messages with .NET

### Objective
Create a Service Bus namespace and queue, then build a .NET console application to send and receive messages using PeekLock mode.

### Step 1: Create Azure Resources

```bash
# Variables
RESOURCE_GROUP="rg-servicebus-lab"
LOCATION="eastus"
NAMESPACE="sb-lab-$(date +%s)"
QUEUE_NAME="orders"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Service Bus namespace (Standard tier for full feature set)
az servicebus namespace create \
    --name $NAMESPACE \
    --resource-group $RESOURCE_GROUP \
    --sku Standard \
    --location $LOCATION

# Create a queue with dead-lettering enabled
az servicebus queue create \
    --name $QUEUE_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP \
    --max-delivery-count 5 \
    --default-message-time-to-live P1D \
    --dead-lettering-on-message-expiration true \
    --duplicate-detection-history-time-window PT10M \
    --enable-duplicate-detection true

# Get the connection string
CONNECTION_STRING=$(az servicebus namespace authorization-rule keys list \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP \
    --name RootManageSharedAccessKey \
    --query primaryConnectionString \
    --output tsv)

echo "Connection String: $CONNECTION_STRING"
```

### Step 2: Create the .NET Project

```bash
# Create project
mkdir ServiceBusLab && cd ServiceBusLab
dotnet new console
dotnet add package Azure.Messaging.ServiceBus
```

### Step 3: Write the Application Code

Replace the contents of `Program.cs`:

```csharp
using Azure.Messaging.ServiceBus;

string connectionString = "<YOUR_CONNECTION_STRING>";
string queueName = "orders";

await using ServiceBusClient client = new ServiceBusClient(connectionString);

// --- Send Messages ---
Console.WriteLine("=== Sending Messages ===");
ServiceBusSender sender = client.CreateSender(queueName);

for (int i = 1; i <= 5; i++)
{
    ServiceBusMessage message = new ServiceBusMessage($"Order #{i}: Product-{i * 100}")
    {
        Subject = "NewOrder",
        MessageId = $"order-{i}"
    };
    message.ApplicationProperties.Add("Priority", i <= 2 ? "High" : "Normal");

    await sender.SendMessageAsync(message);
    Console.WriteLine($"Sent: {message.Body}");
}

await sender.DisposeAsync();

// --- Receive Messages with PeekLock ---
Console.WriteLine("\n=== Receiving Messages (PeekLock) ===");
ServiceBusReceiver receiver = client.CreateReceiver(queueName);

for (int i = 0; i < 5; i++)
{
    ServiceBusReceivedMessage received = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(10));
    if (received == null) break;

    Console.WriteLine($"Received: {received.Body}");
    Console.WriteLine($"  MessageId: {received.MessageId}");
    Console.WriteLine($"  Subject: {received.Subject}");
    Console.WriteLine($"  DeliveryCount: {received.DeliveryCount}");
    Console.WriteLine($"  Priority: {received.ApplicationProperties["Priority"]}");

    // Complete the message (remove from queue)
    await receiver.CompleteMessageAsync(received);
    Console.WriteLine($"  --> Completed");
}

await receiver.DisposeAsync();

// --- Test Dead-Lettering ---
Console.WriteLine("\n=== Testing Dead-Lettering ===");
sender = client.CreateSender(queueName);
await sender.SendMessageAsync(new ServiceBusMessage("Bad message for DLQ"));
await sender.DisposeAsync();

receiver = client.CreateReceiver(queueName);
ServiceBusReceivedMessage badMessage = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(10));
if (badMessage != null)
{
    await receiver.DeadLetterMessageAsync(badMessage,
        deadLetterReason: "InvalidPayload",
        deadLetterErrorDescription: "Could not process this message");
    Console.WriteLine("Message sent to dead-letter queue.");
}
await receiver.DisposeAsync();

// Read from DLQ
ServiceBusReceiver dlqReceiver = client.CreateReceiver(queueName, new ServiceBusReceiverOptions
{
    SubQueue = SubQueue.DeadLetter
});

ServiceBusReceivedMessage dlqMessage = await dlqReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(10));
if (dlqMessage != null)
{
    Console.WriteLine($"DLQ Message: {dlqMessage.Body}");
    Console.WriteLine($"  Reason: {dlqMessage.DeadLetterReason}");
    Console.WriteLine($"  Description: {dlqMessage.DeadLetterErrorDescription}");
    await dlqReceiver.CompleteMessageAsync(dlqMessage);
}
await dlqReceiver.DisposeAsync();

Console.WriteLine("\nLab 1 complete!");
```

### Step 4: Run and Verify

```bash
dotnet run
```

Expected output:
- 5 messages sent with order details
- 5 messages received and completed
- 1 message dead-lettered and retrieved from the DLQ

### Step 5: Verify in Azure Portal

1. Navigate to your Service Bus namespace in the Azure Portal
2. Click on the "orders" queue
3. Confirm that Active Message Count is 0
4. Check the Dead-letter Message Count

---

## Lab 2: Implement Service Bus Topics with Filtered Subscriptions

### Objective
Create a Service Bus topic with multiple subscriptions using different filter types (SQL, Correlation, Boolean).

### Step 1: Create Topic and Subscriptions

```bash
TOPIC_NAME="product-events"

# Create the topic
az servicebus topic create \
    --name $TOPIC_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP

# Subscription 1: All events (default TrueFilter) - for audit logging
az servicebus topic subscription create \
    --name "all-events" \
    --topic-name $TOPIC_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP

# Subscription 2: High-priority only (SQL filter)
az servicebus topic subscription create \
    --name "high-priority" \
    --topic-name $TOPIC_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP

# Remove default rule and add SQL filter for high-priority
az servicebus topic subscription rule delete \
    --name '$Default' \
    --subscription-name "high-priority" \
    --topic-name $TOPIC_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP

az servicebus topic subscription rule create \
    --name "HighPriorityFilter" \
    --subscription-name "high-priority" \
    --topic-name $TOPIC_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP \
    --filter-sql-expression "Priority = 'High'"

# Subscription 3: Electronics category (Correlation filter)
az servicebus topic subscription create \
    --name "electronics" \
    --topic-name $TOPIC_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP

az servicebus topic subscription rule delete \
    --name '$Default' \
    --subscription-name "electronics" \
    --topic-name $TOPIC_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP

az servicebus topic subscription rule create \
    --name "ElectronicsFilter" \
    --subscription-name "electronics" \
    --topic-name $TOPIC_NAME \
    --namespace-name $NAMESPACE \
    --resource-group $RESOURCE_GROUP \
    --filter-sql-expression "Category = 'Electronics'"
```

### Step 2: Create the .NET Project

```bash
mkdir ServiceBusTopicLab && cd ServiceBusTopicLab
dotnet new console
dotnet add package Azure.Messaging.ServiceBus
```

### Step 3: Write the Application Code

Replace `Program.cs`:

```csharp
using Azure.Messaging.ServiceBus;

string connectionString = "<YOUR_CONNECTION_STRING>";
string topicName = "product-events";

await using ServiceBusClient client = new ServiceBusClient(connectionString);

// --- Send Messages with Different Properties ---
Console.WriteLine("=== Sending Messages to Topic ===");
ServiceBusSender sender = client.CreateSender(topicName);

var products = new[]
{
    new { Name = "Laptop", Category = "Electronics", Priority = "High", Price = 999.99 },
    new { Name = "Headphones", Category = "Electronics", Priority = "Normal", Price = 79.99 },
    new { Name = "T-Shirt", Category = "Clothing", Priority = "Normal", Price = 29.99 },
    new { Name = "Smartphone", Category = "Electronics", Priority = "High", Price = 699.99 },
    new { Name = "Novel", Category = "Books", Priority = "Low", Price = 14.99 },
};

foreach (var product in products)
{
    ServiceBusMessage message = new ServiceBusMessage($"{product.Name} - ${product.Price}")
    {
        Subject = product.Category
    };
    message.ApplicationProperties.Add("Category", product.Category);
    message.ApplicationProperties.Add("Priority", product.Priority);
    message.ApplicationProperties.Add("Price", product.Price);

    await sender.SendMessageAsync(message);
    Console.WriteLine($"Sent: {product.Name} (Category={product.Category}, Priority={product.Priority})");
}

await sender.DisposeAsync();

// Wait a moment for messages to propagate
await Task.Delay(2000);

// --- Receive from "all-events" subscription (should get ALL 5 messages) ---
Console.WriteLine("\n=== all-events subscription (TrueFilter - expects 5) ===");
await ReceiveFromSubscription(client, topicName, "all-events");

// --- Receive from "high-priority" subscription (should get 2 messages) ---
Console.WriteLine("\n=== high-priority subscription (SQL filter - expects 2) ===");
await ReceiveFromSubscription(client, topicName, "high-priority");

// --- Receive from "electronics" subscription (should get 3 messages) ---
Console.WriteLine("\n=== electronics subscription (Correlation filter - expects 3) ===");
await ReceiveFromSubscription(client, topicName, "electronics");

Console.WriteLine("\nLab 2 complete!");

static async Task ReceiveFromSubscription(ServiceBusClient client, string topicName, string subscriptionName)
{
    ServiceBusReceiver receiver = client.CreateReceiver(topicName, subscriptionName);
    int count = 0;

    while (true)
    {
        ServiceBusReceivedMessage message = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));
        if (message == null) break;

        Console.WriteLine($"  [{++count}] {message.Body} | Subject={message.Subject}");
        await receiver.CompleteMessageAsync(message);
    }

    Console.WriteLine($"  Total received: {count}");
    await receiver.DisposeAsync();
}
```

### Step 4: Run and Verify

```bash
dotnet run
```

Expected output:
- `all-events`: receives all 5 messages
- `high-priority`: receives 2 messages (Laptop, Smartphone)
- `electronics`: receives 3 messages (Laptop, Headphones, Smartphone)

---

## Lab 3: Create Queue Storage and Implement Poison Message Handling

### Objective
Create an Azure Queue Storage queue, send messages, and implement a poison message handling pattern.

### Step 1: Create Azure Resources

```bash
STORAGE_ACCOUNT="stqueuelab$(date +%s)"

# Create a storage account
az storage account create \
    --name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --sku Standard_LRS

# Get the connection string
STORAGE_CONNECTION=$(az storage account show-connection-string \
    --name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP \
    --query connectionString \
    --output tsv)

echo "Storage Connection String: $STORAGE_CONNECTION"

# Create queues via CLI
az storage queue create --name "work-items" --connection-string "$STORAGE_CONNECTION"
az storage queue create --name "work-items-poison" --connection-string "$STORAGE_CONNECTION"
```

### Step 2: Create the .NET Project

```bash
mkdir QueueStorageLab && cd QueueStorageLab
dotnet new console
dotnet add package Azure.Storage.Queues
```

### Step 3: Write the Application Code

Replace `Program.cs`:

```csharp
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

string connectionString = "<YOUR_STORAGE_CONNECTION_STRING>";
string queueName = "work-items";
string poisonQueueName = "work-items-poison";
int maxDequeueCount = 3;  // Lower threshold for demo purposes

QueueClient workQueue = new QueueClient(connectionString, queueName);
QueueClient poisonQueue = new QueueClient(connectionString, poisonQueueName);

await workQueue.CreateIfNotExistsAsync();
await poisonQueue.CreateIfNotExistsAsync();

// --- Send Messages ---
Console.WriteLine("=== Sending Messages ===");
string[] items = { "Process-Order-1", "INVALID-MESSAGE", "Process-Order-3", "Process-Order-4" };

foreach (string item in items)
{
    SendReceipt receipt = await workQueue.SendMessageAsync(item);
    Console.WriteLine($"Sent: {item} (MessageId: {receipt.MessageId})");
}

// --- Check Queue Properties ---
QueueProperties props = await workQueue.GetPropertiesAsync();
Console.WriteLine($"\nApproximate message count: {props.ApproximateMessagesCount}");

// --- Peek Without Dequeuing ---
Console.WriteLine("\n=== Peeking Messages ===");
PeekedMessage[] peeked = await workQueue.PeekMessagesAsync(maxMessages: 10);
foreach (PeekedMessage p in peeked)
{
    Console.WriteLine($"  Peeked: {p.Body} (DequeueCount: {p.DequeueCount})");
}

// --- Process with Poison Message Handling ---
Console.WriteLine("\n=== Processing Messages ===");

// Simulate multiple processing rounds to demonstrate poison messages
for (int round = 1; round <= 4; round++)
{
    Console.WriteLine($"\n--- Round {round} ---");

    QueueMessage[] messages = await workQueue.ReceiveMessagesAsync(
        maxMessages: 10,
        visibilityTimeout: TimeSpan.FromSeconds(10));

    if (messages.Length == 0)
    {
        Console.WriteLine("No messages available.");
        break;
    }

    foreach (QueueMessage message in messages)
    {
        Console.WriteLine($"  Received: {message.Body} (DequeueCount: {message.DequeueCount})");

        // Check for poison message
        if (message.DequeueCount > maxDequeueCount)
        {
            Console.WriteLine($"  --> POISON: Moving to {poisonQueueName}");
            await poisonQueue.SendMessageAsync(message.Body);
            await workQueue.DeleteMessageAsync(message.MessageId, message.PopReceipt);
            continue;
        }

        try
        {
            // Simulate processing - "INVALID-MESSAGE" always fails
            if (message.Body.ToString().Contains("INVALID"))
            {
                throw new Exception("Cannot process invalid message!");
            }

            // Process successfully
            Console.WriteLine($"  --> Processed successfully");
            await workQueue.DeleteMessageAsync(message.MessageId, message.PopReceipt);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  --> FAILED: {ex.Message} (will retry after visibility timeout)");
            // Do NOT delete - message will become visible again after timeout
        }
    }

    // Wait for visibility timeout to expire so failed messages become visible again
    if (round < 4)
    {
        Console.WriteLine("\nWaiting for visibility timeout to expire...");
        await Task.Delay(TimeSpan.FromSeconds(11));
    }
}

// --- Check Poison Queue ---
Console.WriteLine("\n=== Poison Queue Contents ===");
QueueMessage[] poisonMessages = await poisonQueue.ReceiveMessagesAsync(maxMessages: 10);
Console.WriteLine($"Poison messages: {poisonMessages.Length}");
foreach (QueueMessage pm in poisonMessages)
{
    Console.WriteLine($"  Poison: {pm.Body}");
    await poisonQueue.DeleteMessageAsync(pm.MessageId, pm.PopReceipt);
}

// --- Update a Message Demo ---
Console.WriteLine("\n=== Update Message Demo ===");
await workQueue.SendMessageAsync("Original content");
QueueMessage toUpdate = await workQueue.ReceiveMessageAsync();
if (toUpdate != null)
{
    Console.WriteLine($"Before update: {toUpdate.Body}");

    UpdateReceipt updateReceipt = await workQueue.UpdateMessageAsync(
        toUpdate.MessageId,
        toUpdate.PopReceipt,
        "Updated content!",
        TimeSpan.FromSeconds(0));  // Make immediately visible

    // Re-receive to see updated content
    await Task.Delay(1000);
    QueueMessage updated = await workQueue.ReceiveMessageAsync();
    if (updated != null)
    {
        Console.WriteLine($"After update: {updated.Body}");
        await workQueue.DeleteMessageAsync(updated.MessageId, updated.PopReceipt);
    }
}

Console.WriteLine("\nLab 3 complete!");
```

### Step 4: Run and Verify

```bash
dotnet run
```

Expected behavior:
- Round 1: "Process-Order-1", "Process-Order-3", "Process-Order-4" succeed and are deleted. "INVALID-MESSAGE" fails.
- Round 2-3: "INVALID-MESSAGE" fails again, DequeueCount increases.
- Round 4: "INVALID-MESSAGE" exceeds maxDequeueCount and is moved to the poison queue.
- Poison queue contains the "INVALID-MESSAGE".

### Step 5: Verify in Azure Portal

1. Navigate to your storage account
2. Go to "Queues" under "Data storage"
3. Verify that `work-items` is empty
4. Verify that `work-items-poison` has been processed

---

## Lab: Dead-Letter Queue Inspection and Reprocessing

### Objective

Trigger dead-lettering by exceeding MaxDeliveryCount, inspect the dead-lettered message, and reprocess it.

### Step DLQ.1: Create a Queue with Low MaxDeliveryCount

```bash
az servicebus queue create --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --name dlq-demo-queue \
  --max-delivery-count 3 \
  --enable-dead-lettering-on-message-expiration true
```

### Step DLQ.2: Send a Test Message

```bash
az servicebus queue send --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --queue-name dlq-demo-queue \
  --body "Test message for DLQ demo"
```

### Step DLQ.3: Abandon the Message 3 Times (Triggers DLQ)

```csharp
var client = new ServiceBusClient(connectionString);
var receiver = client.CreateReceiver("dlq-demo-queue");

// Abandon 3 times to trigger dead-lettering (MaxDeliveryCount = 3)
for (int i = 1; i <= 3; i++)
{
    var msg = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));
    if (msg != null)
    {
        await receiver.AbandonMessageAsync(msg);
        Console.WriteLine($"Abandoned attempt {i}, DeliveryCount: {msg.DeliveryCount}");
    }
}
```

**Expected output:**
```
Abandoned attempt 1, DeliveryCount: 1
Abandoned attempt 2, DeliveryCount: 2
Abandoned attempt 3, DeliveryCount: 3
```

### Step DLQ.4: Inspect the Dead-Letter Queue

```csharp
var dlqReceiver = client.CreateReceiver("dlq-demo-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });

var dlqMsg = await dlqReceiver.PeekMessageAsync();
Console.WriteLine($"Dead-lettered message found:");
Console.WriteLine($"  MessageId: {dlqMsg.MessageId}");
Console.WriteLine($"  DeadLetterReason: {dlqMsg.DeadLetterReason}");
Console.WriteLine($"  Body: {dlqMsg.Body}");
```

**Expected output:**
```
Dead-lettered message found:
  MessageId: <guid>
  DeadLetterReason: MaxDeliveryCountExceeded
  Body: Test message for DLQ demo
```

### Step DLQ.5: Verify DLQ Count via CLI

```bash
az servicebus queue show --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --name dlq-demo-queue \
  --query "countDetails.deadLetterMessageCount"
```

**Expected output:**
```
1
```

---

## Cleanup

```bash
# Delete the entire resource group (removes all resources)
az group delete --name $RESOURCE_GROUP --yes --no-wait

echo "Cleanup initiated. Resources will be deleted in the background."
```

This removes:
- Service Bus namespace (and all queues, topics, subscriptions)
- Storage account (and all queues)
- Resource group
