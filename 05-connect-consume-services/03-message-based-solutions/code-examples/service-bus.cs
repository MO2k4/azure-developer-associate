// =============================================================================
// Azure Service Bus - C# Code Examples (AZ-204)
// NuGet Package: Azure.Messaging.ServiceBus
// =============================================================================

using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Transactions;

// =============================================================================
// 1. Creating ServiceBusClient and ServiceBusSender
// =============================================================================

// Connection string approach
string connectionString = "Endpoint=sb://<namespace>.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=<key>";
string queueName = "orders";

// Create the client (reuse across the application lifetime)
await using ServiceBusClient client = new ServiceBusClient(connectionString);

// Create a sender for a queue
ServiceBusSender sender = client.CreateSender(queueName);

// Create a sender for a topic
ServiceBusSender topicSender = client.CreateSender("orders-topic");

// Using DefaultAzureCredential (recommended for production)
// using Azure.Identity;
// await using ServiceBusClient client = new ServiceBusClient(
//     "<namespace>.servicebus.windows.net",
//     new DefaultAzureCredential());

// =============================================================================
// 2. Sending Individual Messages
// =============================================================================

async Task SendSingleMessage(ServiceBusSender sender)
{
    // Create a message with a string body
    ServiceBusMessage message = new ServiceBusMessage("Order: 12345");

    // Set optional properties
    message.ContentType = "application/json";
    message.Subject = "NewOrder";
    message.MessageId = "unique-id-12345";
    message.TimeToLive = TimeSpan.FromMinutes(5);
    message.CorrelationId = "session-abc";

    // Add custom (application) properties - used for filtering on topics
    message.ApplicationProperties.Add("Priority", "High");
    message.ApplicationProperties.Add("Region", "US-West");

    // Send the message
    await sender.SendMessageAsync(message);
    Console.WriteLine("Message sent successfully.");
}

// =============================================================================
// 3. Sending Batch Messages
// =============================================================================

async Task SendBatchMessages(ServiceBusSender sender)
{
    // Create a batch - respects the max message size
    using ServiceBusMessageBatch batch = await sender.CreateMessageBatchAsync();

    List<string> orders = new() { "Order-1", "Order-2", "Order-3", "Order-4", "Order-5" };

    foreach (string order in orders)
    {
        // TryAddMessage returns false if the batch is full
        if (!batch.TryAddMessage(new ServiceBusMessage(order)))
        {
            // If the batch is full, send what we have and create a new batch
            await sender.SendMessagesAsync(batch);
            Console.WriteLine($"Batch of {batch.Count} messages sent.");

            // Start a new batch (need to dispose the old one first)
            // In practice, manage this with a loop or helper method
            throw new Exception($"Message '{order}' is too large for an empty batch.");
        }
    }

    // Send remaining messages in the batch
    if (batch.Count > 0)
    {
        await sender.SendMessagesAsync(batch);
        Console.WriteLine($"Batch of {batch.Count} messages sent.");
    }
}

// =============================================================================
// 4. Receiving Messages with ServiceBusReceiver - PeekLock (Default)
// =============================================================================

async Task ReceiveWithPeekLock(ServiceBusClient client)
{
    // PeekLock is the default receive mode
    ServiceBusReceiver receiver = client.CreateReceiver(queueName, new ServiceBusReceiverOptions
    {
        ReceiveMode = ServiceBusReceiveMode.PeekLock // default
    });

    // Receive a single message (waits up to the specified time)
    ServiceBusReceivedMessage message = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(30));

    if (message != null)
    {
        try
        {
            // Process the message
            string body = message.Body.ToString();
            Console.WriteLine($"Received: {body}");
            Console.WriteLine($"MessageId: {message.MessageId}");
            Console.WriteLine($"DeliveryCount: {message.DeliveryCount}");
            Console.WriteLine($"SequenceNumber: {message.SequenceNumber}");

            // Access custom properties
            if (message.ApplicationProperties.TryGetValue("Priority", out object priority))
            {
                Console.WriteLine($"Priority: {priority}");
            }

            // Complete the message - removes it from the queue
            await receiver.CompleteMessageAsync(message);
        }
        catch (Exception ex)
        {
            // Abandon the message - makes it available again, increments DeliveryCount
            await receiver.AbandonMessageAsync(message);
            Console.WriteLine($"Error processing message: {ex.Message}");
        }
    }

    // Receive multiple messages at once
    IReadOnlyList<ServiceBusReceivedMessage> messages =
        await receiver.ReceiveMessagesAsync(maxMessages: 10, maxWaitTime: TimeSpan.FromSeconds(30));

    foreach (ServiceBusReceivedMessage msg in messages)
    {
        Console.WriteLine($"Received: {msg.Body}");
        await receiver.CompleteMessageAsync(msg);
    }

    await receiver.DisposeAsync();
}

// =============================================================================
// 5. Receiving Messages - ReceiveAndDelete Mode
// =============================================================================

async Task ReceiveWithReceiveAndDelete(ServiceBusClient client)
{
    // ReceiveAndDelete: message is removed immediately upon delivery
    // No need to call CompleteAsync - message is already gone
    // Risk: if processing fails, the message is lost
    ServiceBusReceiver receiver = client.CreateReceiver(queueName, new ServiceBusReceiverOptions
    {
        ReceiveMode = ServiceBusReceiveMode.ReceiveAndDelete
    });

    ServiceBusReceivedMessage message = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(30));

    if (message != null)
    {
        // Process the message - no Complete/Abandon needed
        Console.WriteLine($"Received and deleted: {message.Body}");
        // If processing fails here, the message is LOST
    }

    await receiver.DisposeAsync();
}

// =============================================================================
// 6. Using ServiceBusProcessor for Event-Driven Processing
// =============================================================================

async Task UseProcessor(ServiceBusClient client)
{
    // The processor provides an event-driven model with automatic message pump
    ServiceBusProcessor processor = client.CreateProcessor(queueName, new ServiceBusProcessorOptions
    {
        MaxConcurrentCalls = 5,                          // Process up to 5 messages concurrently
        AutoCompleteMessages = false,                     // We will manually complete messages
        ReceiveMode = ServiceBusReceiveMode.PeekLock,
        PrefetchCount = 10,                              // Prefetch messages for better throughput
        MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(10) // Auto-renew locks up to 10 minutes
    });

    // Register the message handler
    processor.ProcessMessageAsync += async (ProcessMessageEventArgs args) =>
    {
        string body = args.Message.Body.ToString();
        Console.WriteLine($"Processing: {body}");

        // Process the message...

        // Complete the message
        await args.CompleteMessageAsync(args.Message);
    };

    // Register the error handler (required)
    processor.ProcessErrorAsync += (ProcessErrorEventArgs args) =>
    {
        Console.WriteLine($"Error: {args.Exception.Message}");
        Console.WriteLine($"Source: {args.ErrorSource}");
        Console.WriteLine($"Entity: {args.EntityPath}");
        return Task.CompletedTask;
    };

    // Start processing
    await processor.StartProcessingAsync();
    Console.WriteLine("Processor started. Press any key to stop.");
    Console.ReadKey();

    // Stop processing
    await processor.StopProcessingAsync();
    await processor.DisposeAsync();
}

// =============================================================================
// 7. Session-Based Messaging
// =============================================================================

async Task SendSessionMessages(ServiceBusSender sender)
{
    // Send messages with SessionId for ordered, grouped processing
    // The queue must have sessions enabled at creation time

    for (int i = 1; i <= 5; i++)
    {
        ServiceBusMessage message = new ServiceBusMessage($"Order item {i}")
        {
            SessionId = "order-session-001"  // All messages in the same session
        };
        await sender.SendMessageAsync(message);
    }

    // Send to a different session
    ServiceBusMessage otherMessage = new ServiceBusMessage("Different order")
    {
        SessionId = "order-session-002"
    };
    await sender.SendMessageAsync(otherMessage);
}

async Task ReceiveSessionMessages(ServiceBusClient client)
{
    // Accept a specific session
    ServiceBusSessionReceiver sessionReceiver =
        await client.AcceptSessionAsync(queueName, "order-session-001");

    // Or accept the next available session
    // ServiceBusSessionReceiver sessionReceiver =
    //     await client.AcceptNextSessionAsync(queueName);

    Console.WriteLine($"Session ID: {sessionReceiver.SessionId}");

    // Get/set session state (useful for tracking processing progress)
    BinaryData state = await sessionReceiver.GetSessionStateAsync();
    await sessionReceiver.SetSessionStateAsync(new BinaryData("processing"));

    // Receive messages from this session
    ServiceBusReceivedMessage message;
    while ((message = await sessionReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5))) != null)
    {
        Console.WriteLine($"Session: {message.SessionId}, Body: {message.Body}");
        await sessionReceiver.CompleteMessageAsync(message);
    }

    await sessionReceiver.DisposeAsync();
}

// Session processor (event-driven)
async Task UseSessionProcessor(ServiceBusClient client)
{
    ServiceBusSessionProcessor sessionProcessor = client.CreateSessionProcessor(
        queueName,
        new ServiceBusSessionProcessorOptions
        {
            MaxConcurrentSessions = 5,
            MaxConcurrentCallsPerSession = 1, // One message at a time per session
            AutoCompleteMessages = false
        });

    sessionProcessor.ProcessMessageAsync += async (ProcessSessionMessageEventArgs args) =>
    {
        Console.WriteLine($"Session: {args.Message.SessionId}, Body: {args.Message.Body}");
        await args.CompleteMessageAsync(args.Message);
    };

    sessionProcessor.ProcessErrorAsync += (ProcessErrorEventArgs args) =>
    {
        Console.WriteLine($"Error: {args.Exception.Message}");
        return Task.CompletedTask;
    };

    await sessionProcessor.StartProcessingAsync();
    Console.ReadKey();
    await sessionProcessor.StopProcessingAsync();
}

// =============================================================================
// 8. Scheduling Messages
// =============================================================================

async Task ScheduleMessages(ServiceBusSender sender)
{
    // Option 1: Set ScheduledEnqueueTimeUtc on the message
    ServiceBusMessage message1 = new ServiceBusMessage("Scheduled message via property")
    {
        ScheduledEnqueueTimeUtc = DateTimeOffset.UtcNow.AddMinutes(30)
    };
    await sender.SendMessageAsync(message1);

    // Option 2: Use ScheduleMessageAsync (returns a sequence number for cancellation)
    ServiceBusMessage message2 = new ServiceBusMessage("Scheduled message via API");
    long sequenceNumber = await sender.ScheduleMessageAsync(
        message2,
        DateTimeOffset.UtcNow.AddHours(1));

    Console.WriteLine($"Scheduled message sequence number: {sequenceNumber}");

    // Cancel a scheduled message
    await sender.CancelScheduledMessageAsync(sequenceNumber);
    Console.WriteLine("Scheduled message cancelled.");
}

// =============================================================================
// 9. Dead-Letter Queue Processing
// =============================================================================

async Task ExplicitlyDeadLetterMessage(ServiceBusClient client)
{
    ServiceBusReceiver receiver = client.CreateReceiver(queueName);
    ServiceBusReceivedMessage message = await receiver.ReceiveMessageAsync();

    if (message != null)
    {
        // Explicitly dead-letter a message with reason and description
        await receiver.DeadLetterMessageAsync(message,
            deadLetterReason: "InvalidFormat",
            deadLetterErrorDescription: "Message body could not be deserialized.");
    }

    await receiver.DisposeAsync();
}

async Task ProcessDeadLetterQueue(ServiceBusClient client)
{
    // Option 1: Use SubQueue option (recommended)
    ServiceBusReceiver dlqReceiver = client.CreateReceiver(queueName, new ServiceBusReceiverOptions
    {
        SubQueue = SubQueue.DeadLetter
    });

    // Option 2: Use the full DLQ path
    // string dlqPath = $"{queueName}/$deadletterqueue";
    // ServiceBusReceiver dlqReceiver = client.CreateReceiver(dlqPath);

    ServiceBusReceivedMessage dlqMessage;
    while ((dlqMessage = await dlqReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5))) != null)
    {
        Console.WriteLine($"Dead-lettered message: {dlqMessage.Body}");
        Console.WriteLine($"  Reason: {dlqMessage.DeadLetterReason}");
        Console.WriteLine($"  Description: {dlqMessage.DeadLetterErrorDescription}");
        Console.WriteLine($"  Source: {dlqMessage.DeadLetterSource}");
        Console.WriteLine($"  Original EnqueueTime: {dlqMessage.EnqueuedTime}");
        Console.WriteLine($"  DeliveryCount: {dlqMessage.DeliveryCount}");

        // Process or log the dead-lettered message, then complete it
        await dlqReceiver.CompleteMessageAsync(dlqMessage);
    }

    await dlqReceiver.DisposeAsync();
}

// =============================================================================
// 10. Topic/Subscription Operations
// =============================================================================

async Task SendToTopic(ServiceBusClient client)
{
    ServiceBusSender topicSender = client.CreateSender("orders-topic");

    // Send a message with properties for subscription filtering
    ServiceBusMessage message = new ServiceBusMessage("New order: Laptop")
    {
        Subject = "Electronics",
        ContentType = "application/json",
        CorrelationId = "correlation-123"
    };
    message.ApplicationProperties.Add("Region", "US-West");
    message.ApplicationProperties.Add("Priority", 1);
    message.ApplicationProperties.Add("Category", "Electronics");

    await topicSender.SendMessageAsync(message);
    await topicSender.DisposeAsync();
}

async Task ReceiveFromSubscription(ServiceBusClient client)
{
    // Receive from a specific subscription
    ServiceBusReceiver subReceiver = client.CreateReceiver(
        topicName: "orders-topic",
        subscriptionName: "us-west-subscription");

    ServiceBusReceivedMessage message = await subReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(10));

    if (message != null)
    {
        Console.WriteLine($"Subscription message: {message.Body}");
        Console.WriteLine($"Subject: {message.Subject}");
        await subReceiver.CompleteMessageAsync(message);
    }

    await subReceiver.DisposeAsync();
}

// Use processor with topic/subscription
async Task UseTopicProcessor(ServiceBusClient client)
{
    ServiceBusProcessor processor = client.CreateProcessor(
        topicName: "orders-topic",
        subscriptionName: "us-west-subscription",
        options: new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = 3,
            AutoCompleteMessages = false
        });

    processor.ProcessMessageAsync += async (ProcessMessageEventArgs args) =>
    {
        Console.WriteLine($"Topic message: {args.Message.Body}");
        await args.CompleteMessageAsync(args.Message);
    };

    processor.ProcessErrorAsync += (ProcessErrorEventArgs args) =>
    {
        Console.WriteLine($"Error: {args.Exception.Message}");
        return Task.CompletedTask;
    };

    await processor.StartProcessingAsync();
    Console.ReadKey();
    await processor.StopProcessingAsync();
}

// =============================================================================
// 11. Creating Subscription Rules/Filters (Administration Client)
// =============================================================================

async Task ManageSubscriptionFilters()
{
    var adminClient = new ServiceBusAdministrationClient(connectionString);

    // Create a subscription with a SQL filter
    var sqlFilterOptions = new CreateSubscriptionOptions("orders-topic", "high-priority")
    {
        MaxDeliveryCount = 10,
        DefaultMessageTimeToLive = TimeSpan.FromHours(1)
    };

    // SQL Filter: matches messages where Priority = 1
    var sqlRule = new CreateRuleOptions("HighPriorityRule", new SqlRuleFilter("Priority = 1"));

    await adminClient.CreateSubscriptionAsync(sqlFilterOptions, sqlRule);

    // Create a subscription with a correlation filter
    var correlationFilter = new CorrelationRuleFilter
    {
        Subject = "Electronics",
        ContentType = "application/json"
    };
    correlationFilter.ApplicationProperties.Add("Region", "US-West");

    var correlationRule = new CreateRuleOptions("ElectronicsUSWest", correlationFilter);

    await adminClient.CreateSubscriptionAsync(
        new CreateSubscriptionOptions("orders-topic", "electronics-us-west"),
        correlationRule);

    // Add a rule with a SQL filter and action
    await adminClient.CreateRuleAsync("orders-topic", "high-priority",
        new CreateRuleOptions("SetUrgent", new SqlRuleFilter("Priority = 1"))
        {
            Action = new SqlRuleAction("SET Urgent = 'true'")
        });

    // Remove the default "true" filter (receives all messages)
    await adminClient.DeleteRuleAsync("orders-topic", "high-priority", "$Default");
}
