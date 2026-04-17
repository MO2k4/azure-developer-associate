// ============================================================================
// Durable Functions - C# Examples (Isolated Worker Model)
// AZ-204 Exam Reference
// ============================================================================

using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;
using System.Net;

namespace AzureFunctions.DurableFunctions;

// ============================================================================
// 1. Function Chaining Pattern
// ============================================================================
// Execute a sequence of functions in order, passing the output of each
// as the input to the next: F1 -> F2 -> F3 -> F4
//
// Use case: Order processing pipeline, multi-step data transformation

public class FunctionChainingExample
{
    // ORCHESTRATOR: Defines the workflow sequence
    // Must be deterministic -- no I/O, no DateTime.Now, no random
    [Function("OrderProcessingOrchestrator")]
    public static async Task<OrderResult> RunOrchestrator(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        ILogger logger = context.CreateReplaySafeLogger<FunctionChainingExample>();
        logger.LogInformation("Starting order processing orchestration.");

        // Step 1: Validate the order
        var order = context.GetInput<Order>()!;
        var validatedOrder = await context.CallActivityAsync<Order>(
            "ValidateOrder", order);

        // Step 2: Reserve inventory
        var reservation = await context.CallActivityAsync<ReservationResult>(
            "ReserveInventory", validatedOrder);

        // Step 3: Process payment
        var payment = await context.CallActivityAsync<PaymentResult>(
            "ProcessPayment", new PaymentRequest(
                validatedOrder.OrderId, validatedOrder.Total));

        // Step 4: Ship the order
        var shipment = await context.CallActivityAsync<ShipmentResult>(
            "ShipOrder", new ShipmentRequest(
                validatedOrder.OrderId, validatedOrder.ShippingAddress));

        return new OrderResult(
            validatedOrder.OrderId,
            reservation.ReservationId,
            payment.TransactionId,
            shipment.TrackingNumber,
            "Completed");
    }

    // ACTIVITY: Validate the order
    [Function("ValidateOrder")]
    public static Order ValidateOrder(
        [ActivityTrigger] Order order, FunctionContext context)
    {
        var logger = context.GetLogger("ValidateOrder");
        logger.LogInformation("Validating order: {OrderId}", order.OrderId);

        if (order.Total <= 0)
            throw new ArgumentException("Order total must be positive.");

        return order;
    }

    // ACTIVITY: Reserve inventory
    [Function("ReserveInventory")]
    public static ReservationResult ReserveInventory(
        [ActivityTrigger] Order order, FunctionContext context)
    {
        var logger = context.GetLogger("ReserveInventory");
        logger.LogInformation("Reserving inventory for order: {OrderId}", order.OrderId);

        return new ReservationResult(Guid.NewGuid().ToString(), true);
    }

    // ACTIVITY: Process payment
    [Function("ProcessPayment")]
    public static PaymentResult ProcessPayment(
        [ActivityTrigger] PaymentRequest request, FunctionContext context)
    {
        var logger = context.GetLogger("ProcessPayment");
        logger.LogInformation(
            "Processing payment for order: {OrderId}, Amount: {Amount}",
            request.OrderId, request.Amount);

        return new PaymentResult(Guid.NewGuid().ToString(), true);
    }

    // ACTIVITY: Ship the order
    [Function("ShipOrder")]
    public static ShipmentResult ShipOrder(
        [ActivityTrigger] ShipmentRequest request, FunctionContext context)
    {
        var logger = context.GetLogger("ShipOrder");
        logger.LogInformation("Shipping order: {OrderId}", request.OrderId);

        return new ShipmentResult($"TRACK-{Guid.NewGuid():N}"[..16], DateTime.UtcNow);
    }
}


// ============================================================================
// 2. Fan-Out / Fan-In Pattern
// ============================================================================
// Execute multiple activity functions in parallel, then wait for all to
// complete and aggregate the results.
//
// Use case: Parallel file processing, batch notifications, map-reduce

public class FanOutFanInExample
{
    // ORCHESTRATOR: Fan out to process files in parallel, fan in to aggregate
    [Function("ParallelFileProcessingOrchestrator")]
    public static async Task<ProcessingSummary> RunOrchestrator(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        ILogger logger = context.CreateReplaySafeLogger<FanOutFanInExample>();

        // Step 1: Get list of files to process (single activity)
        var files = await context.CallActivityAsync<List<string>>(
            "GetFilesToProcess", null);

        logger.LogInformation("Found {Count} files to process.", files.Count);

        // Step 2: Fan out -- start all file processing tasks in parallel
        var processingTasks = new List<Task<FileResult>>();
        foreach (var file in files)
        {
            // CallActivityAsync creates a task but does NOT block
            Task<FileResult> task = context.CallActivityAsync<FileResult>(
                "ProcessFile", file);
            processingTasks.Add(task);
        }

        // Step 3: Fan in -- wait for ALL tasks to complete
        FileResult[] results = await Task.WhenAll(processingTasks);

        // Step 4: Aggregate results
        var summary = new ProcessingSummary(
            TotalFiles: results.Length,
            SuccessCount: results.Count(r => r.Success),
            FailureCount: results.Count(r => !r.Success),
            TotalBytesProcessed: results.Sum(r => r.BytesProcessed));

        logger.LogInformation(
            "Processing complete. {Success}/{Total} files succeeded.",
            summary.SuccessCount, summary.TotalFiles);

        return summary;
    }

    // ACTIVITY: Get list of files to process
    [Function("GetFilesToProcess")]
    public static List<string> GetFilesToProcess(
        [ActivityTrigger] object? input, FunctionContext context)
    {
        var logger = context.GetLogger("GetFilesToProcess");
        logger.LogInformation("Retrieving file list...");

        // In a real app, this might list blobs from a container
        return new List<string>
        {
            "file1.csv", "file2.csv", "file3.csv",
            "file4.csv", "file5.csv"
        };
    }

    // ACTIVITY: Process a single file
    [Function("ProcessFile")]
    public static FileResult ProcessFile(
        [ActivityTrigger] string fileName, FunctionContext context)
    {
        var logger = context.GetLogger("ProcessFile");
        logger.LogInformation("Processing file: {FileName}", fileName);

        // Simulate file processing
        var bytesProcessed = new Random().Next(1000, 100000);

        return new FileResult(fileName, true, bytesProcessed);
    }
}


// ============================================================================
// 3. Orchestrator with Retry Policy and Sub-Orchestration
// ============================================================================
// Demonstrates retry options for activities and calling sub-orchestrations.

public class AdvancedOrchestrationExample
{
    // ORCHESTRATOR: With retry policies on activity calls
    [Function("ResilientOrchestrator")]
    public static async Task<string> RunOrchestrator(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        ILogger logger = context.CreateReplaySafeLogger<AdvancedOrchestrationExample>();

        // Define retry policy for transient failures
        var retryOptions = new TaskOptions(
            new TaskRetryOptions(new RetryPolicy(
                maxNumberOfAttempts: 3,
                firstRetryInterval: TimeSpan.FromSeconds(5),
                backoffCoefficient: 2.0)));

        // Call activity with retry -- will retry up to 3 times on failure
        var result = await context.CallActivityAsync<string>(
            "UnreliableExternalCall", "input-data", retryOptions);

        // Use deterministic time instead of DateTime.UtcNow
        var currentTime = context.CurrentUtcDateTime;
        logger.LogInformation("Activity completed at {Time}", currentTime);

        // Use deterministic GUID instead of Guid.NewGuid()
        var correlationId = context.NewGuid();
        logger.LogInformation("Correlation ID: {Id}", correlationId);

        // Call a sub-orchestration
        var subResult = await context.CallSubOrchestratorAsync<string>(
            "SubOrchestrator", $"sub-input-{correlationId}");

        return $"Main: {result}, Sub: {subResult}";
    }

    // SUB-ORCHESTRATOR
    [Function("SubOrchestrator")]
    public static async Task<string> SubOrchestrator(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<string>();
        var result = await context.CallActivityAsync<string>(
            "SubActivity", input);
        return result;
    }

    [Function("UnreliableExternalCall")]
    public static string UnreliableExternalCall(
        [ActivityTrigger] string input, FunctionContext context)
    {
        // Simulates calling an unreliable external API
        return $"Processed: {input}";
    }

    [Function("SubActivity")]
    public static string SubActivity(
        [ActivityTrigger] string input, FunctionContext context)
    {
        return $"SubResult for {input}";
    }
}


// ============================================================================
// 4. Starting an Orchestration from HTTP (Client Function)
// ============================================================================
// Client functions use [DurableClient] to start, query, and manage
// orchestration instances.

public class HttpStarterExamples
{
    // Start a new orchestration instance via HTTP POST
    [Function("StartOrderProcessing")]
    public static async Task<HttpResponseData> StartOrderProcessing(
        [HttpTrigger(AuthorizationLevel.Function, "post",
            Route = "orchestrations/order")]
        HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        FunctionContext context)
    {
        var logger = context.GetLogger("StartOrderProcessing");

        // Read the order from the HTTP request body
        var order = await req.ReadFromJsonAsync<Order>();

        // Start a new orchestration instance
        string instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
            "OrderProcessingOrchestrator", order);

        logger.LogInformation(
            "Started orchestration with ID: {InstanceId}", instanceId);

        // Return a response with status query URLs
        // The client can poll these URLs to check orchestration status
        return await client.CreateCheckStatusResponseAsync(req, instanceId);
    }

    // Start file processing orchestration with a custom instance ID
    [Function("StartFileProcessing")]
    public static async Task<HttpResponseData> StartFileProcessing(
        [HttpTrigger(AuthorizationLevel.Function, "post",
            Route = "orchestrations/files")]
        HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        FunctionContext context)
    {
        var logger = context.GetLogger("StartFileProcessing");

        // Use a custom instance ID to prevent duplicate orchestrations
        string instanceId = $"file-processing-{DateTime.UtcNow:yyyyMMdd}";

        try
        {
            instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
                "ParallelFileProcessingOrchestrator",
                null, // no input
                new StartOrchestrationOptions { InstanceId = instanceId });

            logger.LogInformation("Started file processing: {InstanceId}", instanceId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Orchestration may already be running: {Message}", ex.Message);
        }

        return await client.CreateCheckStatusResponseAsync(req, instanceId);
    }

    // Query orchestration status
    [Function("GetOrchestrationStatus")]
    public static async Task<HttpResponseData> GetOrchestrationStatus(
        [HttpTrigger(AuthorizationLevel.Function, "get",
            Route = "orchestrations/{instanceId}")]
        HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        string instanceId)
    {
        var metadata = await client.GetInstanceAsync(instanceId);

        if (metadata == null)
        {
            return req.CreateResponse(HttpStatusCode.NotFound);
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            metadata.InstanceId,
            metadata.Name,
            RuntimeStatus = metadata.RuntimeStatus.ToString(),
            metadata.CreatedAt,
            metadata.LastUpdatedAt,
            Input = metadata.SerializedInput,
            Output = metadata.SerializedOutput
        });

        return response;
    }

    // Terminate a running orchestration
    [Function("TerminateOrchestration")]
    public static async Task<HttpResponseData> TerminateOrchestration(
        [HttpTrigger(AuthorizationLevel.Admin, "post",
            Route = "orchestrations/{instanceId}/terminate")]
        HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        string instanceId)
    {
        await client.TerminateInstanceAsync(instanceId, "Terminated by admin.");

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync(
            $"Orchestration {instanceId} termination requested.");
        return response;
    }
}


// ============================================================================
// Shared Models
// ============================================================================

public record Order(
    string OrderId,
    string CustomerId,
    decimal Total,
    string ShippingAddress,
    List<OrderItem> Items);

public record OrderItem(string ProductId, int Quantity, decimal UnitPrice);

public record PaymentRequest(string OrderId, decimal Amount);
public record PaymentResult(string TransactionId, bool Success);
public record ReservationResult(string ReservationId, bool Success);
public record ShipmentRequest(string OrderId, string Address);
public record ShipmentResult(string TrackingNumber, DateTime ShippedAt);

public record OrderResult(
    string OrderId,
    string ReservationId,
    string TransactionId,
    string TrackingNumber,
    string Status);

public record FileResult(string FileName, bool Success, long BytesProcessed);

public record ProcessingSummary(
    int TotalFiles,
    int SuccessCount,
    int FailureCount,
    long TotalBytesProcessed);
