// =============================================================================
// Azure Event Hubs - C# Code Examples for AZ-204
// NuGet packages:
//   Azure.Messaging.EventHubs
//   Azure.Messaging.EventHubs.Processor
//   Azure.Storage.Blobs (for EventProcessorClient checkpoint store)
// =============================================================================

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Consumer;
using Azure.Messaging.EventHubs.Producer;
using Azure.Messaging.EventHubs.Processor;
using Azure.Storage.Blobs;

// =============================================================================
// Example 1: Sending Events with EventHubProducerClient and EventDataBatch
// =============================================================================

public static class SendEvents
{
    public static async Task SendBatchOfEvents()
    {
        // Connection string from the Event Hubs namespace or event hub policy
        string connectionString = "Endpoint=sb://<namespace>.servicebus.windows.net/;SharedAccessKeyName=<key-name>;SharedAccessKey=<key>;EntityPath=<event-hub-name>";
        string eventHubName = "<event-hub-name>";

        // Create the producer client
        // IMPORTANT: The producer client is thread-safe and should be reused
        await using var producerClient = new EventHubProducerClient(
            connectionString,
            eventHubName);

        // Create a batch of events
        // CreateBatchAsync() creates a batch that respects the maximum size
        using EventDataBatch eventBatch = await producerClient.CreateBatchAsync();

        // Add events to the batch
        for (int i = 1; i <= 100; i++)
        {
            var eventData = new EventData(Encoding.UTF8.GetBytes($"Event {i}"));

            // TryAdd returns false if the event doesn't fit in the batch
            if (!eventBatch.TryAdd(eventData))
            {
                // If the batch is full, send it and create a new one
                Console.WriteLine($"Batch full at event {i}. Sending batch with {eventBatch.Count} events.");
                await producerClient.SendAsync(eventBatch);

                // Create a new batch and add the event that didn't fit
                using EventDataBatch newBatch = await producerClient.CreateBatchAsync();
                if (!newBatch.TryAdd(eventData))
                {
                    throw new Exception($"Event {i} is too large for an empty batch.");
                }
            }
        }

        // Send any remaining events in the batch
        if (eventBatch.Count > 0)
        {
            await producerClient.SendAsync(eventBatch);
            Console.WriteLine($"Sent final batch with {eventBatch.Count} events.");
        }
    }

    // Sending events with custom properties
    public static async Task SendEventsWithProperties()
    {
        string connectionString = "<connection-string>";
        string eventHubName = "<event-hub-name>";

        await using var producerClient = new EventHubProducerClient(connectionString, eventHubName);

        using EventDataBatch eventBatch = await producerClient.CreateBatchAsync();

        // Create event data with custom properties
        var eventData = new EventData(Encoding.UTF8.GetBytes("{\"orderId\": \"1234\", \"amount\": 99.95}"));

        // Add custom properties (metadata) to the event
        eventData.Properties["EventType"] = "OrderCreated";
        eventData.Properties["Priority"] = "High";
        eventData.Properties["Source"] = "OrderService";

        // Set content type for the body
        eventData.ContentType = "application/json";

        eventBatch.TryAdd(eventData);
        await producerClient.SendAsync(eventBatch);

        Console.WriteLine("Event with custom properties sent.");
    }
}

// =============================================================================
// Example 2: Receiving Events with EventHubConsumerClient
// =============================================================================

public static class ReceiveEvents
{
    // Simple consumer - reads from all partitions
    // NOTE: EventHubConsumerClient is suitable for diagnostics/testing
    // For production, use EventProcessorClient (Example 3)
    public static async Task ReadEventsFromAllPartitions()
    {
        string connectionString = "<connection-string>";
        string eventHubName = "<event-hub-name>";
        string consumerGroup = EventHubConsumerClient.DefaultConsumerGroupName; // "$Default"

        await using var consumerClient = new EventHubConsumerClient(
            consumerGroup,
            connectionString,
            eventHubName);

        // CancellationToken to stop reading after a timeout
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        try
        {
            // ReadEventsAsync reads from ALL partitions
            // It starts from the latest event by default
            await foreach (PartitionEvent partitionEvent in consumerClient.ReadEventsAsync(cts.Token))
            {
                string partition = partitionEvent.Partition.PartitionId;
                string body = Encoding.UTF8.GetString(partitionEvent.Data.Body.ToArray());

                Console.WriteLine($"Partition: {partition}");
                Console.WriteLine($"Sequence Number: {partitionEvent.Data.SequenceNumber}");
                Console.WriteLine($"Offset: {partitionEvent.Data.Offset}");
                Console.WriteLine($"Enqueued Time: {partitionEvent.Data.EnqueuedTime}");
                Console.WriteLine($"Body: {body}");
                Console.WriteLine("---");
            }
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine("Reading stopped after timeout.");
        }
    }

    // Read from a specific partition
    public static async Task ReadEventsFromPartition()
    {
        string connectionString = "<connection-string>";
        string eventHubName = "<event-hub-name>";
        string consumerGroup = EventHubConsumerClient.DefaultConsumerGroupName;

        await using var consumerClient = new EventHubConsumerClient(
            consumerGroup,
            connectionString,
            eventHubName);

        // Get partition IDs
        string[] partitionIds = await consumerClient.GetPartitionIdsAsync();
        Console.WriteLine($"Partitions: {string.Join(", ", partitionIds)}");

        // Read from partition "0", starting from the earliest event
        string targetPartition = partitionIds[0];
        EventPosition startPosition = EventPosition.Earliest;

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        await foreach (PartitionEvent partitionEvent in
            consumerClient.ReadEventsFromPartitionAsync(
                targetPartition,
                startPosition,
                cts.Token))
        {
            string body = Encoding.UTF8.GetString(partitionEvent.Data.Body.ToArray());
            Console.WriteLine($"[Partition {targetPartition}] {body}");
        }
    }

    // Get event hub metadata
    public static async Task GetEventHubInfo()
    {
        string connectionString = "<connection-string>";
        string eventHubName = "<event-hub-name>";

        await using var consumerClient = new EventHubConsumerClient(
            EventHubConsumerClient.DefaultConsumerGroupName,
            connectionString,
            eventHubName);

        // Get properties of the event hub
        EventHubProperties properties = await consumerClient.GetEventHubPropertiesAsync();
        Console.WriteLine($"Event Hub: {properties.Name}");
        Console.WriteLine($"Created: {properties.CreatedOn}");
        Console.WriteLine($"Partitions: {string.Join(", ", properties.PartitionIds)}");

        // Get properties of a specific partition
        foreach (string partitionId in properties.PartitionIds)
        {
            PartitionProperties partitionProps =
                await consumerClient.GetPartitionPropertiesAsync(partitionId);

            Console.WriteLine($"\nPartition {partitionId}:");
            Console.WriteLine($"  Begin Sequence: {partitionProps.BeginningSequenceNumber}");
            Console.WriteLine($"  Last Sequence: {partitionProps.LastEnqueuedSequenceNumber}");
            Console.WriteLine($"  Last Offset: {partitionProps.LastEnqueuedOffset}");
            Console.WriteLine($"  Last Enqueued: {partitionProps.LastEnqueuedTime}");
            Console.WriteLine($"  Is Empty: {partitionProps.IsEmpty}");
        }
    }
}

// =============================================================================
// Example 3: Processing Events with EventProcessorClient and Checkpointing
// =============================================================================

public static class ProcessEvents
{
    // Production-grade event processing with EventProcessorClient
    // Provides: load balancing, checkpointing, fault tolerance
    public static async Task ProcessWithCheckpointing()
    {
        string ehConnectionString = "<event-hubs-connection-string>";
        string eventHubName = "<event-hub-name>";
        string consumerGroup = EventHubConsumerClient.DefaultConsumerGroupName;

        // Blob Storage is REQUIRED for checkpointing
        string storageConnectionString = "<storage-connection-string>";
        string blobContainerName = "event-hub-checkpoints";

        // Create the blob container client for checkpoint storage
        BlobContainerClient storageClient = new BlobContainerClient(
            storageConnectionString,
            blobContainerName);

        // Ensure the container exists
        await storageClient.CreateIfNotExistsAsync();

        // Create the EventProcessorClient
        EventProcessorClient processor = new EventProcessorClient(
            storageClient,
            consumerGroup,
            ehConnectionString,
            eventHubName);

        // Counter for periodic checkpointing
        int eventsSinceLastCheckpoint = 0;
        const int checkpointInterval = 10; // Checkpoint every 10 events

        // ---------------------------------------------------------------
        // Register the event processing handler
        // ---------------------------------------------------------------
        processor.ProcessEventAsync += async (ProcessEventArgs args) =>
        {
            if (args.HasEvent)
            {
                string body = Encoding.UTF8.GetString(args.Data.Body.ToArray());
                string partition = args.Partition.PartitionId;

                Console.WriteLine($"[Partition {partition}] " +
                    $"Sequence: {args.Data.SequenceNumber}, " +
                    $"Body: {body}");

                // Process the event (your business logic here)
                await ProcessBusinessLogic(args.Data);

                // Checkpoint periodically (not after every event)
                // This balances reliability with performance
                eventsSinceLastCheckpoint++;
                if (eventsSinceLastCheckpoint >= checkpointInterval)
                {
                    // UpdateCheckpointAsync records the current position
                    // If the processor restarts, it will resume from here
                    await args.UpdateCheckpointAsync();
                    Console.WriteLine($"Checkpoint updated for partition {partition} " +
                        $"at sequence {args.Data.SequenceNumber}");
                    eventsSinceLastCheckpoint = 0;
                }
            }
        };

        // ---------------------------------------------------------------
        // Register the error handling handler
        // ---------------------------------------------------------------
        processor.ProcessErrorAsync += (ProcessErrorEventArgs args) =>
        {
            Console.WriteLine($"Error in partition {args.PartitionId}: {args.Exception.Message}");
            Console.WriteLine($"Operation: {args.Operation}");
            return Task.CompletedTask;
        };

        // ---------------------------------------------------------------
        // Start and stop processing
        // ---------------------------------------------------------------
        Console.WriteLine("Starting event processor...");
        await processor.StartProcessingAsync();

        // Run for a period of time (in production, this would run indefinitely)
        await Task.Delay(TimeSpan.FromMinutes(5));

        // Stop processing gracefully
        Console.WriteLine("Stopping event processor...");
        await processor.StopProcessingAsync();
    }

    private static async Task ProcessBusinessLogic(EventData eventData)
    {
        // Simulate processing
        await Task.Delay(10);
    }

    // EventProcessorClient with partition initialization handling
    public static async Task ProcessWithInitializationHandler()
    {
        string ehConnectionString = "<event-hubs-connection-string>";
        string eventHubName = "<event-hub-name>";
        string consumerGroup = EventHubConsumerClient.DefaultConsumerGroupName;
        string storageConnectionString = "<storage-connection-string>";
        string blobContainerName = "event-hub-checkpoints";

        BlobContainerClient storageClient = new BlobContainerClient(
            storageConnectionString, blobContainerName);

        EventProcessorClient processor = new EventProcessorClient(
            storageClient, consumerGroup, ehConnectionString, eventHubName);

        // Handle partition initialization -- set starting position
        processor.PartitionInitializingAsync += (PartitionInitializingEventArgs args) =>
        {
            // If no checkpoint exists, start from the earliest event
            // Other options: EventPosition.Latest, EventPosition.FromOffset(), etc.
            if (args.DefaultStartingPosition == default)
            {
                args.DefaultStartingPosition = EventPosition.Earliest;
            }

            Console.WriteLine($"Partition {args.PartitionId} initialized. " +
                $"Starting at: {args.DefaultStartingPosition}");

            return Task.CompletedTask;
        };

        // Handle partition closing -- cleanup resources
        processor.PartitionClosingAsync += (PartitionClosingEventArgs args) =>
        {
            Console.WriteLine($"Partition {args.PartitionId} closing. " +
                $"Reason: {args.Reason}");

            return Task.CompletedTask;
        };

        processor.ProcessEventAsync += async (ProcessEventArgs args) =>
        {
            if (args.HasEvent)
            {
                Console.WriteLine($"Event received on partition {args.Partition.PartitionId}");
                await args.UpdateCheckpointAsync();
            }
        };

        processor.ProcessErrorAsync += (ProcessErrorEventArgs args) =>
        {
            Console.WriteLine($"Error: {args.Exception.Message}");
            return Task.CompletedTask;
        };

        await processor.StartProcessingAsync();
        await Task.Delay(TimeSpan.FromMinutes(5));
        await processor.StopProcessingAsync();
    }
}

// =============================================================================
// Example 4: Partitioned Sending (Partition Key and Direct Partition)
// =============================================================================

public static class PartitionedSending
{
    // Send events with a partition key
    // Events with the same partition key go to the same partition
    // This ensures ordering for related events
    public static async Task SendWithPartitionKey()
    {
        string connectionString = "<connection-string>";
        string eventHubName = "<event-hub-name>";

        await using var producerClient = new EventHubProducerClient(connectionString, eventHubName);

        // Create a batch with a specific partition key
        // All events in this batch will go to the same partition
        var batchOptions = new CreateBatchOptions
        {
            PartitionKey = "device-001"  // All events for device-001 go to the same partition
        };

        using EventDataBatch eventBatch = await producerClient.CreateBatchAsync(batchOptions);

        // Add telemetry events for this device -- all will be ordered
        for (int i = 0; i < 10; i++)
        {
            var eventData = new EventData(Encoding.UTF8.GetBytes(
                $"{{\"deviceId\": \"device-001\", \"temperature\": {20 + i}, \"reading\": {i}}}"));
            eventData.ContentType = "application/json";

            if (!eventBatch.TryAdd(eventData))
            {
                throw new Exception("Event too large for batch.");
            }
        }

        await producerClient.SendAsync(eventBatch);
        Console.WriteLine("Sent 10 events with partition key 'device-001'.");

        // Send another batch for a different device
        var batch2Options = new CreateBatchOptions
        {
            PartitionKey = "device-002"
        };

        using EventDataBatch eventBatch2 = await producerClient.CreateBatchAsync(batch2Options);

        for (int i = 0; i < 5; i++)
        {
            eventBatch2.TryAdd(new EventData(
                Encoding.UTF8.GetBytes($"{{\"deviceId\": \"device-002\", \"humidity\": {50 + i}}}")));
        }

        await producerClient.SendAsync(eventBatch2);
        Console.WriteLine("Sent 5 events with partition key 'device-002'.");
    }

    // Send to a specific partition (direct addressing)
    // NOTE: Not recommended for most scenarios -- prefer partition keys
    public static async Task SendToSpecificPartition()
    {
        string connectionString = "<connection-string>";
        string eventHubName = "<event-hub-name>";

        await using var producerClient = new EventHubProducerClient(connectionString, eventHubName);

        // Get available partition IDs
        string[] partitionIds = await producerClient.GetPartitionIdsAsync();
        Console.WriteLine($"Available partitions: {string.Join(", ", partitionIds)}");

        // Send directly to partition "0"
        var batchOptions = new CreateBatchOptions
        {
            PartitionId = partitionIds[0]  // Direct partition addressing
        };

        using EventDataBatch eventBatch = await producerClient.CreateBatchAsync(batchOptions);

        eventBatch.TryAdd(new EventData(
            Encoding.UTF8.GetBytes("This event goes directly to partition 0")));

        await producerClient.SendAsync(eventBatch);
        Console.WriteLine($"Sent event directly to partition {partitionIds[0]}.");
    }

    // IMPORTANT: You cannot set both PartitionKey AND PartitionId
    // Setting both will throw an InvalidOperationException
    //
    // var invalidOptions = new CreateBatchOptions
    // {
    //     PartitionKey = "key",
    //     PartitionId = "0"   // ERROR: Cannot set both!
    // };
}

// =============================================================================
// Example 5: Complete Producer/Consumer Application Pattern
// =============================================================================

public static class CompleteExample
{
    private const string EhConnectionString = "<event-hubs-connection-string>";
    private const string EventHubName = "<event-hub-name>";
    private const string StorageConnectionString = "<storage-connection-string>";
    private const string BlobContainerName = "checkpoints";
    private const string ConsumerGroup = "$Default";

    public static async Task RunProducerAndConsumer()
    {
        // Start the consumer in the background
        var consumerTask = RunConsumer();

        // Wait a moment for consumer to start
        await Task.Delay(2000);

        // Run the producer
        await RunProducer();

        // Wait for the consumer to process events
        await consumerTask;
    }

    private static async Task RunProducer()
    {
        await using var producer = new EventHubProducerClient(EhConnectionString, EventHubName);

        // Send 50 events in batches
        int totalSent = 0;

        while (totalSent < 50)
        {
            using EventDataBatch batch = await producer.CreateBatchAsync();

            while (totalSent < 50)
            {
                var evt = new EventData(Encoding.UTF8.GetBytes(
                    $"{{\"eventNumber\": {totalSent + 1}, \"timestamp\": \"{DateTime.UtcNow:O}\"}}"));
                evt.ContentType = "application/json";
                evt.Properties["source"] = "demo-producer";

                if (!batch.TryAdd(evt))
                    break;

                totalSent++;
            }

            await producer.SendAsync(batch);
            Console.WriteLine($"Produced batch. Total events sent: {totalSent}");
        }
    }

    private static async Task RunConsumer()
    {
        var storageClient = new BlobContainerClient(StorageConnectionString, BlobContainerName);
        await storageClient.CreateIfNotExistsAsync();

        var processor = new EventProcessorClient(
            storageClient, ConsumerGroup, EhConnectionString, EventHubName);

        int totalProcessed = 0;

        processor.ProcessEventAsync += async (ProcessEventArgs args) =>
        {
            if (args.HasEvent)
            {
                totalProcessed++;
                string body = Encoding.UTF8.GetString(args.Data.Body.ToArray());
                Console.WriteLine($"  Consumed [{args.Partition.PartitionId}]: {body}");

                // Checkpoint every 10 events
                if (totalProcessed % 10 == 0)
                {
                    await args.UpdateCheckpointAsync();
                }
            }
        };

        processor.ProcessErrorAsync += (ProcessErrorEventArgs args) =>
        {
            Console.WriteLine($"  Error: {args.Exception.Message}");
            return Task.CompletedTask;
        };

        await processor.StartProcessingAsync();

        // Run consumer for 30 seconds
        await Task.Delay(TimeSpan.FromSeconds(30));

        await processor.StopProcessingAsync();
        Console.WriteLine($"Consumer stopped. Total processed: {totalProcessed}");
    }
}
