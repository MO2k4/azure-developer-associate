// =============================================================================
// Azure Event Grid - C# Code Examples for AZ-204
// NuGet packages:
//   Azure.Messaging.EventGrid
//   Microsoft.Azure.WebJobs.Extensions.EventGrid (for Azure Functions)
// =============================================================================

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Azure;
using Azure.Messaging;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.EventGrid;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// =============================================================================
// Example 1: Publishing Events to a Custom Topic (EventGridEvent schema)
// =============================================================================

public static class PublishEventsToCustomTopic
{
    public static async Task PublishEventGridEvents()
    {
        // The topic endpoint URL from the Azure portal
        string topicEndpoint = "https://<topic-name>.<region>.eventgrid.azure.net/api/events";

        // Access key from the Azure portal (key1 or key2)
        string topicKey = "<topic-access-key>";

        // Create the publisher client with AzureKeyCredential
        EventGridPublisherClient client = new EventGridPublisherClient(
            new Uri(topicEndpoint),
            new AzureKeyCredential(topicKey));

        // Create a list of events to publish
        List<EventGridEvent> events = new List<EventGridEvent>
        {
            new EventGridEvent(
                subject: "orders/1234",                          // Subject path
                eventType: "Contoso.Orders.OrderCreated",        // Event type
                dataVersion: "1.0",                              // Data version
                data: new                                         // Event data payload
                {
                    OrderId = "1234",
                    CustomerName = "John Doe",
                    TotalAmount = 99.95,
                    Items = new[] { "Widget A", "Widget B" }
                })
        };

        // Publish the events
        await client.SendEventsAsync(events);

        Console.WriteLine("EventGridEvent published successfully.");
    }

    // Publishing multiple events in a batch
    public static async Task PublishBatchOfEvents()
    {
        string topicEndpoint = "https://<topic-name>.<region>.eventgrid.azure.net/api/events";
        string topicKey = "<topic-access-key>";

        EventGridPublisherClient client = new EventGridPublisherClient(
            new Uri(topicEndpoint),
            new AzureKeyCredential(topicKey));

        // Create multiple events
        List<EventGridEvent> events = new List<EventGridEvent>();
        for (int i = 0; i < 10; i++)
        {
            events.Add(new EventGridEvent(
                subject: $"orders/{i}",
                eventType: "Contoso.Orders.OrderCreated",
                dataVersion: "1.0",
                data: new { OrderId = i, Status = "Created" }));
        }

        // Send all events in a single call (batched)
        await client.SendEventsAsync(events);

        Console.WriteLine($"Published {events.Count} events.");
    }
}

// =============================================================================
// Example 2: Publishing CloudEvents to a Custom Topic
// =============================================================================

public static class PublishCloudEvents
{
    public static async Task PublishCloudEvent()
    {
        // Topic must be configured with CloudEvents v1.0 input schema
        string topicEndpoint = "https://<topic-name>.<region>.eventgrid.azure.net/api/events";
        string topicKey = "<topic-access-key>";

        EventGridPublisherClient client = new EventGridPublisherClient(
            new Uri(topicEndpoint),
            new AzureKeyCredential(topicKey));

        // Create a CloudEvent
        CloudEvent cloudEvent = new CloudEvent(
            source: "/contoso/orders",                           // Source (URI)
            type: "Contoso.Orders.OrderCreated",                 // Type
            jsonSerializableData: new                             // Data payload
            {
                OrderId = "5678",
                CustomerName = "Jane Smith",
                TotalAmount = 149.99
            });

        // Optional: set additional CloudEvent properties
        cloudEvent.Subject = "orders/5678";
        cloudEvent.Time = DateTimeOffset.UtcNow;

        // Publish the CloudEvent
        await client.SendEventAsync(cloudEvent);

        Console.WriteLine("CloudEvent published successfully.");
    }

    // Publishing multiple CloudEvents
    public static async Task PublishMultipleCloudEvents()
    {
        string topicEndpoint = "https://<topic-name>.<region>.eventgrid.azure.net/api/events";
        string topicKey = "<topic-access-key>";

        EventGridPublisherClient client = new EventGridPublisherClient(
            new Uri(topicEndpoint),
            new AzureKeyCredential(topicKey));

        List<CloudEvent> events = new List<CloudEvent>
        {
            new CloudEvent(
                source: "/contoso/inventory",
                type: "Contoso.Inventory.ItemRestocked",
                jsonSerializableData: new { ItemId = "A001", Quantity = 50 }),
            new CloudEvent(
                source: "/contoso/inventory",
                type: "Contoso.Inventory.ItemLowStock",
                jsonSerializableData: new { ItemId = "B002", Quantity = 3 })
        };

        await client.SendEventsAsync(events);

        Console.WriteLine($"Published {events.Count} CloudEvents.");
    }
}

// =============================================================================
// Example 3: Handling Events in Azure Functions (EventGridTrigger)
// =============================================================================

public static class EventGridTriggerFunction
{
    // Azure Function triggered by Event Grid events
    // The EventGridTrigger automatically handles webhook validation
    [FunctionName("HandleOrderEvent")]
    public static void Run(
        [EventGridTrigger] EventGridEvent eventGridEvent,
        ILogger log)
    {
        log.LogInformation($"Event Type: {eventGridEvent.EventType}");
        log.LogInformation($"Subject: {eventGridEvent.Subject}");
        log.LogInformation($"Event Time: {eventGridEvent.EventTime}");
        log.LogInformation($"Data: {eventGridEvent.Data}");

        // Deserialize the event data to a strongly-typed object
        if (eventGridEvent.EventType == "Contoso.Orders.OrderCreated")
        {
            var orderData = eventGridEvent.Data.ToObjectFromJson<OrderCreatedData>();
            log.LogInformation($"Order {orderData.OrderId} created for {orderData.CustomerName}");

            // Process the order...
        }
    }

    // Handle CloudEvents in Azure Functions
    [FunctionName("HandleCloudEvent")]
    public static void RunCloudEvent(
        [EventGridTrigger] CloudEvent cloudEvent,
        ILogger log)
    {
        log.LogInformation($"Source: {cloudEvent.Source}");
        log.LogInformation($"Type: {cloudEvent.Type}");
        log.LogInformation($"Subject: {cloudEvent.Subject}");
        log.LogInformation($"Data: {cloudEvent.Data}");
    }

    // Handle Blob Storage events (system topic)
    [FunctionName("HandleBlobCreated")]
    public static void RunBlobCreated(
        [EventGridTrigger] EventGridEvent eventGridEvent,
        ILogger log)
    {
        if (eventGridEvent.EventType == "Microsoft.Storage.BlobCreated")
        {
            var blobData = eventGridEvent.Data.ToObjectFromJson<StorageBlobCreatedEventData>();
            log.LogInformation($"Blob created: {blobData.Url}");
            log.LogInformation($"Content type: {blobData.ContentType}");
            log.LogInformation($"Content length: {blobData.ContentLength}");
        }
    }
}

// Data model for deserialization
public class OrderCreatedData
{
    public string OrderId { get; set; }
    public string CustomerName { get; set; }
    public decimal TotalAmount { get; set; }
    public string[] Items { get; set; }
}

public class StorageBlobCreatedEventData
{
    public string Api { get; set; }
    public string Url { get; set; }
    public string ContentType { get; set; }
    public long ContentLength { get; set; }
}

// =============================================================================
// Example 4: Webhook Event Handler with Validation
// =============================================================================

public static class WebhookEventHandler
{
    // ASP.NET Core / Azure Functions HTTP trigger that handles Event Grid webhook
    // This demonstrates the manual validation handshake
    [FunctionName("WebhookHandler")]
    public static async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req,
        ILogger log)
    {
        string requestBody = await new System.IO.StreamReader(req.Body).ReadToEndAsync();

        // Check for the validation event (subscription validation handshake)
        // Event Grid sends this when creating a new subscription
        if (req.Headers.TryGetValue("aeg-event-type", out var eventType))
        {
            // ---------------------------------------------------------------
            // Step 1: Handle Subscription Validation
            // ---------------------------------------------------------------
            if (eventType == "SubscriptionValidation")
            {
                var events = JsonConvert.DeserializeObject<EventGridEvent[]>(requestBody);
                var validationEvent = events[0];

                // Extract the validation code
                var validationData = validationEvent.Data.ToObjectFromJson<SubscriptionValidationEventData>();
                string validationCode = validationData.ValidationCode;

                log.LogInformation($"Validation code: {validationCode}");

                // Respond with the validation code to complete the handshake
                return new OkObjectResult(new
                {
                    validationResponse = validationCode
                });
            }

            // ---------------------------------------------------------------
            // Step 2: Handle Notification Events
            // ---------------------------------------------------------------
            if (eventType == "Notification")
            {
                var events = JsonConvert.DeserializeObject<EventGridEvent[]>(requestBody);

                foreach (var eventGridEvent in events)
                {
                    log.LogInformation($"Received event: {eventGridEvent.EventType}");
                    log.LogInformation($"Subject: {eventGridEvent.Subject}");
                    log.LogInformation($"Data: {eventGridEvent.Data}");

                    // Process the event based on type
                    switch (eventGridEvent.EventType)
                    {
                        case "Contoso.Orders.OrderCreated":
                            var order = eventGridEvent.Data.ToObjectFromJson<OrderCreatedData>();
                            log.LogInformation($"Processing order {order.OrderId}");
                            break;

                        case "Contoso.Orders.OrderCancelled":
                            log.LogInformation("Order cancelled");
                            break;

                        default:
                            log.LogWarning($"Unknown event type: {eventGridEvent.EventType}");
                            break;
                    }
                }

                return new OkResult();
            }
        }

        return new BadRequestResult();
    }
}

public class SubscriptionValidationEventData
{
    public string ValidationCode { get; set; }
    public string ValidationUrl { get; set; }
}

// =============================================================================
// Example 5: Publishing Events with SAS Token Authentication
// =============================================================================

public static class PublishWithSasToken
{
    public static async Task PublishWithSas()
    {
        string topicEndpoint = "https://<topic-name>.<region>.eventgrid.azure.net/api/events";

        // Generate a SAS token (typically done server-side)
        // SAS token format: r={resource}&e={expiration}&s={signature}
        string topicKey = "<topic-access-key>";
        string topicHostname = "<topic-name>.<region>.eventgrid.azure.net";
        var expiry = DateTimeOffset.UtcNow.AddHours(1);

        // Use AzureSasCredential when you have a pre-generated SAS token
        string sasToken = GenerateSasToken(topicHostname, topicKey, expiry);
        EventGridPublisherClient client = new EventGridPublisherClient(
            new Uri(topicEndpoint),
            new AzureSasCredential(sasToken));

        var events = new List<EventGridEvent>
        {
            new EventGridEvent(
                subject: "auth/sas-example",
                eventType: "Contoso.Auth.SasExample",
                dataVersion: "1.0",
                data: new { Message = "Published with SAS token" })
        };

        await client.SendEventsAsync(events);
    }

    // Helper to generate SAS token
    // In practice, use the EventGrid SDK or build the token per the documentation
    private static string GenerateSasToken(string topicHostname, string key, DateTimeOffset expiry)
    {
        string encodedResource = WebUtility.UrlEncode(topicHostname);
        string expiryString = expiry.ToString("o"); // ISO 8601
        string encodedExpiry = WebUtility.UrlEncode(expiryString);

        string unsignedSas = $"r={encodedResource}&e={encodedExpiry}";

        using var hmac = new System.Security.Cryptography.HMACSHA256(Convert.FromBase64String(key));
        byte[] hash = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(unsignedSas));
        string signature = Convert.ToBase64String(hash);
        string encodedSignature = WebUtility.UrlEncode(signature);

        return $"r={encodedResource}&e={encodedExpiry}&s={encodedSignature}";
    }
}
