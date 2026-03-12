// =============================================================================
// Azure Queue Storage - C# Code Examples (AZ-204)
// NuGet Package: Azure.Storage.Queues
// =============================================================================

using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using System;
using System.Threading.Tasks;

// =============================================================================
// 1. Creating QueueClient and Queue
// =============================================================================

string connectionString = "DefaultEndpointsProtocol=https;AccountName=<account>;AccountKey=<key>;EndpointSuffix=core.windows.net";
string queueName = "order-processing";

// Option 1: Create QueueClient directly (creates the queue if it doesn't exist)
QueueClient queueClient = new QueueClient(connectionString, queueName);
await queueClient.CreateIfNotExistsAsync();

// Option 2: Use QueueServiceClient to manage queues
QueueServiceClient serviceClient = new QueueServiceClient(connectionString);
QueueClient queueFromService = serviceClient.GetQueueClient(queueName);
await queueFromService.CreateIfNotExistsAsync();

// Using DefaultAzureCredential (recommended for production)
// using Azure.Identity;
// QueueClient queueClient = new QueueClient(
//     new Uri($"https://<account>.queue.core.windows.net/{queueName}"),
//     new DefaultAzureCredential());

// List all queues in the storage account
Console.WriteLine("Queues in the storage account:");
await foreach (var queue in serviceClient.GetQueuesAsync())
{
    Console.WriteLine($"  - {queue.Name}");
}

// =============================================================================
// 2. Sending Messages
// =============================================================================

async Task SendMessages(QueueClient queueClient)
{
    // Send a simple string message
    await queueClient.SendMessageAsync("Hello, Queue Storage!");

    // Send with custom visibility timeout and TTL
    await queueClient.SendMessageAsync(
        messageText: "Delayed message",
        visibilityTimeout: TimeSpan.FromSeconds(30),  // Invisible for 30 seconds
        timeToLive: TimeSpan.FromHours(1)              // Expires after 1 hour
    );

    // Send a message that never expires
    await queueClient.SendMessageAsync(
        messageText: "Persistent message",
        visibilityTimeout: TimeSpan.Zero,              // Immediately visible
        timeToLive: TimeSpan.FromSeconds(-1)           // Never expires
    );

    // Send and get the receipt (contains MessageId and PopReceipt)
    SendReceipt receipt = await queueClient.SendMessageAsync("Order: 12345");
    Console.WriteLine($"MessageId: {receipt.MessageId}");
    Console.WriteLine($"PopReceipt: {receipt.PopReceipt}");
    Console.WriteLine($"InsertionTime: {receipt.InsertionTime}");
    Console.WriteLine($"ExpirationTime: {receipt.ExpirationTime}");

    // Send JSON message (manually serialize)
    string jsonMessage = System.Text.Json.JsonSerializer.Serialize(new
    {
        OrderId = "12345",
        Product = "Laptop",
        Quantity = 1
    });
    await queueClient.SendMessageAsync(jsonMessage);
}

// =============================================================================
// 3. Receiving Messages
// =============================================================================

async Task ReceiveMessages(QueueClient queueClient)
{
    // Receive a single message (default visibility timeout: 30 seconds)
    QueueMessage message = await queueClient.ReceiveMessageAsync();

    if (message != null)
    {
        Console.WriteLine($"Message: {message.Body}");
        Console.WriteLine($"MessageId: {message.MessageId}");
        Console.WriteLine($"PopReceipt: {message.PopReceipt}");
        Console.WriteLine($"DequeueCount: {message.DequeueCount}");
        Console.WriteLine($"InsertionTime: {message.InsertedOn}");
        Console.WriteLine($"ExpirationTime: {message.ExpiresOn}");
        Console.WriteLine($"NextVisibleOn: {message.NextVisibleOn}");

        // Process the message...

        // Delete the message after successful processing
        await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt);
        Console.WriteLine("Message deleted.");
    }

    // Receive with custom visibility timeout
    QueueMessage messageWithTimeout = await queueClient.ReceiveMessageAsync(
        visibilityTimeout: TimeSpan.FromMinutes(5));

    // Receive multiple messages (up to 32 at a time)
    QueueMessage[] messages = await queueClient.ReceiveMessagesAsync(maxMessages: 10);

    Console.WriteLine($"Received {messages.Length} messages.");
    foreach (QueueMessage msg in messages)
    {
        Console.WriteLine($"  [{msg.DequeueCount}] {msg.Body}");
        // Process and delete each message
        await queueClient.DeleteMessageAsync(msg.MessageId, msg.PopReceipt);
    }

    // Receive messages with custom visibility timeout
    QueueMessage[] batchWithTimeout = await queueClient.ReceiveMessagesAsync(
        maxMessages: 5,
        visibilityTimeout: TimeSpan.FromMinutes(2));
}

// =============================================================================
// 4. Peeking Messages (without dequeuing)
// =============================================================================

async Task PeekMessages(QueueClient queueClient)
{
    // Peek at the next message without removing it or changing visibility
    PeekedMessage peeked = await queueClient.PeekMessageAsync();

    if (peeked != null)
    {
        Console.WriteLine($"Peeked: {peeked.Body}");
        Console.WriteLine($"MessageId: {peeked.MessageId}");
        Console.WriteLine($"DequeueCount: {peeked.DequeueCount}");
        // Note: Peeked messages do NOT have a PopReceipt (cannot be deleted/updated)
    }

    // Peek at multiple messages (up to 32)
    PeekedMessage[] peekedMessages = await queueClient.PeekMessagesAsync(maxMessages: 10);

    Console.WriteLine($"Peeked {peekedMessages.Length} messages:");
    foreach (PeekedMessage msg in peekedMessages)
    {
        Console.WriteLine($"  {msg.Body}");
    }
}

// =============================================================================
// 5. Updating Messages
// =============================================================================

async Task UpdateMessage(QueueClient queueClient)
{
    // Receive a message
    QueueMessage message = await queueClient.ReceiveMessageAsync();

    if (message != null)
    {
        // Update the message content and reset the visibility timeout
        // This is useful for extending processing time or modifying the message
        UpdateReceipt updateReceipt = await queueClient.UpdateMessageAsync(
            message.MessageId,
            message.PopReceipt,
            messageText: "Updated message content",
            visibilityTimeout: TimeSpan.FromMinutes(5)  // Reset visibility timeout
        );

        Console.WriteLine($"Message updated. New PopReceipt: {updateReceipt.PopReceipt}");
        Console.WriteLine($"Next visible on: {updateReceipt.NextVisibleOn}");

        // Important: Use the new PopReceipt for subsequent operations
        // The old PopReceipt is no longer valid after an update
        await queueClient.DeleteMessageAsync(message.MessageId, updateReceipt.PopReceipt);
    }

    // Update only the visibility timeout (keep the same content)
    QueueMessage msg2 = await queueClient.ReceiveMessageAsync();
    if (msg2 != null)
    {
        // Pass the original body to keep it unchanged, extend visibility
        await queueClient.UpdateMessageAsync(
            msg2.MessageId,
            msg2.PopReceipt,
            visibilityTimeout: TimeSpan.FromMinutes(10));
    }
}

// =============================================================================
// 6. Deleting Messages
// =============================================================================

async Task DeleteMessages(QueueClient queueClient)
{
    // Delete a specific message (requires MessageId and PopReceipt)
    QueueMessage message = await queueClient.ReceiveMessageAsync();
    if (message != null)
    {
        await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt);
        Console.WriteLine("Message deleted.");
    }

    // Clear all messages from the queue
    await queueClient.ClearMessagesAsync();
    Console.WriteLine("All messages cleared from queue.");
}

// =============================================================================
// 7. Getting Queue Properties (Message Count)
// =============================================================================

async Task GetQueueProperties(QueueClient queueClient)
{
    QueueProperties properties = await queueClient.GetPropertiesAsync();

    // ApproximateMessagesCount - approximate number of messages in the queue
    // This is an approximation because messages may be added/removed between
    // the time the count is retrieved and when it is used
    Console.WriteLine($"Approximate message count: {properties.ApproximateMessagesCount}");
    Console.WriteLine($"Queue metadata:");
    foreach (var metadata in properties.Metadata)
    {
        Console.WriteLine($"  {metadata.Key} = {metadata.Value}");
    }
}

// =============================================================================
// 8. Poison Message Handling (Manual Implementation)
// =============================================================================

async Task ProcessWithPoisonHandling(QueueClient queueClient)
{
    const int maxDequeueCount = 5;
    string poisonQueueName = $"{queueName}-poison";

    // Create poison queue
    QueueClient poisonQueue = new QueueClient(connectionString, poisonQueueName);
    await poisonQueue.CreateIfNotExistsAsync();

    QueueMessage message = await queueClient.ReceiveMessageAsync();

    if (message != null)
    {
        // Check if this is a poison message
        if (message.DequeueCount > maxDequeueCount)
        {
            Console.WriteLine($"Poison message detected (dequeued {message.DequeueCount} times): {message.Body}");

            // Move to poison queue
            await poisonQueue.SendMessageAsync(message.Body);

            // Delete from original queue
            await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt);

            Console.WriteLine("Message moved to poison queue.");
            return;
        }

        try
        {
            // Process the message normally
            Console.WriteLine($"Processing (attempt {message.DequeueCount}): {message.Body}");

            // Simulate processing...

            // Delete on success
            await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt);
            Console.WriteLine("Message processed and deleted.");
        }
        catch (Exception ex)
        {
            // Do NOT delete the message - let it become visible again
            // after the visibility timeout expires
            Console.WriteLine($"Processing failed: {ex.Message}");
            Console.WriteLine("Message will become visible again after timeout.");
        }
    }
}

// =============================================================================
// 9. Continuous Processing Loop
// =============================================================================

async Task ContinuousProcessing(QueueClient queueClient, CancellationToken cancellationToken)
{
    const int maxDequeueCount = 5;
    QueueClient poisonQueue = new QueueClient(connectionString, $"{queueName}-poison");
    await poisonQueue.CreateIfNotExistsAsync();

    while (!cancellationToken.IsCancellationRequested)
    {
        QueueMessage[] messages = await queueClient.ReceiveMessagesAsync(
            maxMessages: 10,
            visibilityTimeout: TimeSpan.FromMinutes(1));

        if (messages.Length == 0)
        {
            // No messages available, wait before polling again
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            continue;
        }

        foreach (QueueMessage message in messages)
        {
            if (message.DequeueCount > maxDequeueCount)
            {
                await poisonQueue.SendMessageAsync(message.Body);
                await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt);
                continue;
            }

            try
            {
                // Process the message
                Console.WriteLine($"Processing: {message.Body}");
                await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                // Message will become visible again after visibility timeout
            }
        }
    }
}

// =============================================================================
// 10. Queue Management Operations
// =============================================================================

async Task ManageQueues(QueueServiceClient serviceClient)
{
    // Create a queue with metadata
    QueueClient newQueue = serviceClient.GetQueueClient("my-new-queue");
    await newQueue.CreateIfNotExistsAsync(metadata: new Dictionary<string, string>
    {
        { "environment", "production" },
        { "team", "orders" }
    });

    // Set queue metadata
    await newQueue.SetMetadataAsync(new Dictionary<string, string>
    {
        { "environment", "staging" },
        { "updated", DateTime.UtcNow.ToString("o") }
    });

    // Delete a queue
    await newQueue.DeleteIfExistsAsync();
    Console.WriteLine("Queue deleted.");
}
