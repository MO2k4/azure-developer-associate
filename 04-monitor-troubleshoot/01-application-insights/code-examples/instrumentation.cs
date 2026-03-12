// ============================================================================
// Application Insights SDK Instrumentation Examples for ASP.NET Core
// AZ-204 Exam Reference
// ============================================================================

// ============================================================================
// 1. Setting Up Application Insights in ASP.NET Core (Program.cs)
// ============================================================================

// --- Option A: Classic SDK Setup (Microsoft.ApplicationInsights.AspNetCore) ---

// Program.cs
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.ApplicationInsights;

var builder = WebApplication.CreateBuilder(args);

// Add Application Insights using connection string from configuration
// Connection string is read from appsettings.json or environment variable
// APPLICATIONINSIGHTS_CONNECTION_STRING
builder.Services.AddApplicationInsightsTelemetry();

// Or explicitly specify connection string
builder.Services.AddApplicationInsightsTelemetry(options =>
{
    options.ConnectionString = "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://eastus-0.in.applicationinsights.azure.com/;LiveEndpoint=https://eastus.livediagnostics.monitor.azure.com/";
});

builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
app.Run();


// --- appsettings.json configuration ---
/*
{
  "ApplicationInsights": {
    "ConnectionString": "InstrumentationKey=...;IngestionEndpoint=...;LiveEndpoint=..."
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  }
}
*/


// --- Option B: OpenTelemetry Distro Setup (Recommended for new projects) ---

// Program.cs
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Uses APPLICATIONINSIGHTS_CONNECTION_STRING environment variable by default
builder.Services.AddOpenTelemetry().UseAzureMonitor();

// Or specify connection string explicitly
builder.Services.AddOpenTelemetry().UseAzureMonitor(options =>
{
    options.ConnectionString = "InstrumentationKey=...;IngestionEndpoint=...";
});

builder.Services.AddControllers();
var app = builder.Build();
app.MapControllers();
app.Run();


// ============================================================================
// 2. Custom Telemetry with TelemetryClient
// ============================================================================

using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly TelemetryClient _telemetryClient;

    // TelemetryClient is registered by AddApplicationInsightsTelemetry()
    // and can be injected via dependency injection
    public OrdersController(TelemetryClient telemetryClient)
    {
        _telemetryClient = telemetryClient;
    }

    [HttpPost]
    public IActionResult CreateOrder(OrderRequest order)
    {
        // --- TrackEvent: Record a custom business event ---
        var eventTelemetry = new EventTelemetry("OrderCreated");
        eventTelemetry.Properties["OrderId"] = order.Id.ToString();
        eventTelemetry.Properties["CustomerTier"] = order.CustomerTier;
        eventTelemetry.Metrics["OrderTotal"] = order.Total;
        eventTelemetry.Metrics["ItemCount"] = order.Items.Count;
        _telemetryClient.TrackEvent(eventTelemetry);

        // Shorthand version with just event name
        _telemetryClient.TrackEvent("OrderCreated");

        // With properties and metrics dictionaries
        _telemetryClient.TrackEvent("OrderCreated",
            properties: new Dictionary<string, string>
            {
                { "OrderId", order.Id.ToString() },
                { "Region", order.Region }
            },
            metrics: new Dictionary<string, double>
            {
                { "OrderTotal", order.Total },
                { "ItemCount", order.Items.Count }
            });


        // --- TrackMetric: Record a custom metric value ---
        _telemetryClient.TrackMetric("OrderProcessingTime", 150.5);

        // With properties for dimensions
        var metricTelemetry = new MetricTelemetry("OrderValue", order.Total);
        metricTelemetry.Properties["Region"] = order.Region;
        _telemetryClient.TrackMetric(metricTelemetry);

        // Pre-aggregated metrics (preferred for high-volume metrics)
        // GetMetric returns a handle for efficient aggregation
        _telemetryClient.GetMetric("OrdersPerMinute").TrackValue(1);
        _telemetryClient.GetMetric("OrderValue", "Region")
            .TrackValue(order.Total, order.Region);


        // --- TrackTrace: Record diagnostic log messages ---
        _telemetryClient.TrackTrace("Processing order started",
            SeverityLevel.Information);

        _telemetryClient.TrackTrace("Order validation passed",
            SeverityLevel.Verbose,
            new Dictionary<string, string>
            {
                { "OrderId", order.Id.ToString() },
                { "ValidationResult", "Pass" }
            });


        // --- TrackException: Record exceptions ---
        try
        {
            ProcessPayment(order);
        }
        catch (Exception ex)
        {
            // Track exception with custom properties
            var exceptionTelemetry = new ExceptionTelemetry(ex);
            exceptionTelemetry.Properties["OrderId"] = order.Id.ToString();
            exceptionTelemetry.Properties["PaymentMethod"] = order.PaymentMethod;
            exceptionTelemetry.SeverityLevel = SeverityLevel.Error;
            _telemetryClient.TrackException(exceptionTelemetry);

            // Shorthand version
            _telemetryClient.TrackException(ex,
                new Dictionary<string, string>
                {
                    { "OrderId", order.Id.ToString() }
                });

            return StatusCode(500, "Payment failed");
        }


        // --- TrackDependency: Record an external dependency call ---
        var startTime = DateTime.UtcNow;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        bool success = false;

        try
        {
            // Call external service
            CallInventoryService(order);
            success = true;
        }
        catch (Exception ex)
        {
            _telemetryClient.TrackException(ex);
            success = false;
        }
        finally
        {
            timer.Stop();

            // Record the dependency call
            _telemetryClient.TrackDependency(
                dependencyTypeName: "HTTP",          // Type of dependency
                dependencyName: "InventoryService",  // Name of the dependency
                data: "https://inventory.api/check", // Command/URL
                startTime: startTime,                // When the call started
                duration: timer.Elapsed,             // How long it took
                success: success);                   // Whether it succeeded

            // Using DependencyTelemetry for more control
            var dependency = new DependencyTelemetry(
                "HTTP", "inventory-api", "CheckStock",
                "https://inventory.api/check",
                startTime, timer.Elapsed, "200", success);
            dependency.Properties["OrderId"] = order.Id.ToString();
            _telemetryClient.TrackDependency(dependency);
        }

        return Ok(new { order.Id });
    }

    private void ProcessPayment(OrderRequest order) { /* ... */ }
    private void CallInventoryService(OrderRequest order) { /* ... */ }
}


// ============================================================================
// 3. Setting Custom Properties and Measurements
// ============================================================================

// Adding custom properties to ALL telemetry items in a request scope
// is done via TelemetryInitializers (see section 4 below).

// Adding properties to individual telemetry items:
public void TrackWithCustomProperties(TelemetryClient client)
{
    // Using ISupportProperties interface (available on all telemetry types)
    var request = new RequestTelemetry();
    request.Properties["TenantId"] = "tenant-123";
    request.Properties["CorrelationId"] = Guid.NewGuid().ToString();

    // Custom measurements on events
    var evt = new EventTelemetry("FileUploaded");
    evt.Metrics["FileSizeKB"] = 2048;
    evt.Metrics["UploadDurationMs"] = 350;
    client.TrackEvent(evt);
}


// ============================================================================
// 4. Telemetry Initializers
// ============================================================================

// Telemetry initializers run on EVERY telemetry item before it is sent.
// Use them to add or modify properties on all telemetry.

using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.Extensibility;

// Custom telemetry initializer to add environment info to all telemetry
public class CustomTelemetryInitializer : ITelemetryInitializer
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CustomTelemetryInitializer(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public void Initialize(ITelemetry telemetry)
    {
        // Set cloud role name (important for Application Map)
        telemetry.Context.Cloud.RoleName = "OrderService";
        telemetry.Context.Cloud.RoleInstance = Environment.MachineName;

        // Add custom properties to all telemetry
        if (telemetry is ISupportProperties propTelemetry)
        {
            propTelemetry.Properties["Environment"] = "Production";
            propTelemetry.Properties["AppVersion"] = "2.1.0";

            // Add user info from HTTP context
            var context = _httpContextAccessor.HttpContext;
            if (context?.User?.Identity?.Name != null)
            {
                propTelemetry.Properties["AuthenticatedUser"] =
                    context.User.Identity.Name;
            }
        }
    }
}

// Register the initializer in Program.cs / Startup.cs
// builder.Services.AddSingleton<ITelemetryInitializer, CustomTelemetryInitializer>();
// builder.Services.AddHttpContextAccessor();


// ============================================================================
// 5. Telemetry Processors
// ============================================================================

// Telemetry processors can filter or modify telemetry items before they are sent.
// They form a chain -- each processor calls the next.

using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.Extensibility;

public class FilterHealthCheckProcessor : ITelemetryProcessor
{
    private readonly ITelemetryProcessor _next;

    public FilterHealthCheckProcessor(ITelemetryProcessor next)
    {
        _next = next;
    }

    public void Process(ITelemetry item)
    {
        // Filter out health check requests to reduce noise
        if (item is RequestTelemetry request)
        {
            if (request.Url?.AbsolutePath == "/health" ||
                request.Url?.AbsolutePath == "/ready")
            {
                // Returning without calling _next.Process() drops this item
                return;
            }
        }

        // Filter out successful dependency calls (only keep failures)
        if (item is DependencyTelemetry dependency)
        {
            if (dependency.Success == true && dependency.Duration.TotalMilliseconds < 100)
            {
                return; // Drop fast, successful dependency calls
            }
        }

        // Pass all other telemetry to the next processor in the chain
        _next.Process(item);
    }
}

// Register the processor in Program.cs
// builder.Services.AddApplicationInsightsTelemetryProcessor<FilterHealthCheckProcessor>();


// ============================================================================
// 6. Flushing Telemetry
// ============================================================================

// Telemetry is buffered and sent in batches. In some scenarios you need
// to flush manually to ensure all telemetry is transmitted.

public class TelemetryFlushExample
{
    private readonly TelemetryClient _telemetryClient;

    public TelemetryFlushExample(TelemetryClient telemetryClient)
    {
        _telemetryClient = telemetryClient;
    }

    public void FlushExample()
    {
        // Track some telemetry
        _telemetryClient.TrackEvent("AppShuttingDown");
        _telemetryClient.TrackMetric("FinalMetric", 42);

        // Flush forces all buffered telemetry to be sent
        // This is a synchronous call that blocks until the buffer is sent
        // (or until the timeout is reached)
        _telemetryClient.Flush();

        // IMPORTANT: Flush() is non-blocking by default.
        // Add a delay to allow time for the flush to complete,
        // especially in console apps or Azure Functions.
        Task.Delay(TimeSpan.FromSeconds(5)).Wait();
    }

    // For ASP.NET Core apps, the SDK flushes automatically on shutdown.
    // Manual flush is primarily needed for:
    // - Console applications
    // - Azure Functions
    // - Background services / worker roles
    // - Any scenario where the process might exit before the buffer is sent
}


// ============================================================================
// 7. Configuring Sampling in Code
// ============================================================================

// --- Adaptive Sampling (default, configured in Program.cs) ---
/*
builder.Services.AddApplicationInsightsTelemetry(options =>
{
    options.EnableAdaptiveSampling = true; // This is the default
});

// Fine-tune adaptive sampling
builder.Services.Configure<TelemetryConfiguration>(config =>
{
    var builder = config.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
    builder.UseAdaptiveSampling(maxTelemetryItemsPerSecond: 5);
    builder.Build();
});
*/

// --- Fixed-Rate Sampling ---
/*
builder.Services.Configure<TelemetryConfiguration>(config =>
{
    var builder = config.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
    builder.UseSampling(25); // 25% sampling rate (1 in 4 items sent)
    builder.Build();
});
*/

// --- Exclude specific telemetry types from sampling ---
/*
builder.Services.AddApplicationInsightsTelemetry();
builder.Services.Configure<TelemetryConfiguration>(config =>
{
    var processorChainBuilder = config.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
    processorChainBuilder.UseAdaptiveSampling(
        maxTelemetryItemsPerSecond: 5,
        excludedTypes: "Exception;Event"); // Never sample exceptions or events
    processorChainBuilder.Build();
});
*/


// ============================================================================
// Helper classes used in examples above
// ============================================================================

public class OrderRequest
{
    public Guid Id { get; set; }
    public string CustomerTier { get; set; } = string.Empty;
    public double Total { get; set; }
    public List<string> Items { get; set; } = new();
    public string Region { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
}
