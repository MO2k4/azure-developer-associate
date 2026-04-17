# OpenTelemetry for Azure Monitor --- Study Notes

## 1. OpenTelemetry Fundamentals

### What is OpenTelemetry?

OpenTelemetry (OTel) is a CNCF (Cloud Native Computing Foundation) project that provides a unified set of APIs, SDKs, and tools for generating, collecting, and exporting telemetry data. It is the industry-standard observability framework, replacing vendor-specific SDKs.

### Three Pillars of Observability

| Pillar | OTel Concept | Application Insights Table | Description |
|--------|-------------|--------------------------|-------------|
| **Traces** | Spans / Activities | `requests`, `dependencies` | Distributed tracing across services |
| **Metrics** | Instruments / Meters | `customMetrics`, `performanceCounters` | Numerical measurements over time |
| **Logs** | Log Records | `traces`, `exceptions` | Structured log messages |

### Key Terminology

| OTel Term | .NET Equivalent | Description |
|-----------|----------------|-------------|
| Trace | Distributed trace | End-to-end path of a request across services |
| Span | Activity | A single unit of work within a trace |
| TraceId | Activity.TraceId | Unique identifier shared across all spans in a trace |
| SpanId | Activity.SpanId | Unique identifier for a single span |
| Meter | Meter | Named grouping of instruments (metrics) |
| Instrument | Counter, Histogram, etc. | A specific metric measurement tool |
| Exporter | Exporter | Sends telemetry to a backend (Azure Monitor, Jaeger, etc.) |
| Resource | Resource | Metadata about the service (name, version, instance) |

---

## 2. Azure Monitor OpenTelemetry Distro

### What is the Distro?

The Azure Monitor OpenTelemetry Distro (`Azure.Monitor.OpenTelemetry.AspNetCore`) is a pre-configured distribution that bundles:
- The Azure Monitor exporter (sends data to Application Insights)
- Common .NET instrumentation libraries (ASP.NET Core, HttpClient, SQL Client)
- Recommended default configuration for Azure workloads

**This is the recommended approach for new .NET projects** --- it replaces the classic `Microsoft.ApplicationInsights.AspNetCore` SDK.

### Package

```
Azure.Monitor.OpenTelemetry.AspNetCore
```

### Minimal Setup

```csharp
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// One-line setup: adds traces, metrics, and logs with Azure Monitor exporter
builder.Services.AddOpenTelemetry().UseAzureMonitor();

var app = builder.Build();
app.MapGet("/", () => "Hello, OpenTelemetry!");
app.Run();
```

The connection string is read from:
1. `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable (preferred)
2. `AzureMonitor:ConnectionString` in configuration (appsettings.json)
3. Passed directly in code via `UseAzureMonitor(o => o.ConnectionString = "...")`

### What the Distro Auto-Instruments

| Signal | What is Collected | Library |
|--------|------------------|---------|
| Traces | Incoming HTTP requests | ASP.NET Core instrumentation |
| Traces | Outgoing HTTP calls | HttpClient instrumentation |
| Traces | SQL queries | SqlClient instrumentation |
| Metrics | HTTP request duration, count | ASP.NET Core metrics |
| Metrics | Runtime metrics (GC, thread pool) | Runtime instrumentation |
| Logs | ILogger output | OpenTelemetry logging provider |

---

## 3. Distributed Tracing

### Concepts

Distributed tracing tracks a request as it flows through multiple services. Each service creates one or more **spans** (called **Activities** in .NET) that are linked by a shared **trace ID**.

```
Client Request
  |
  +-- [Span: API Gateway] traceId=abc, spanId=001
       |
       +-- [Span: Order Service] traceId=abc, spanId=002, parentId=001
       |    |
       |    +-- [Span: SQL Query] traceId=abc, spanId=003, parentId=002
       |
       +-- [Span: Payment Service] traceId=abc, spanId=004, parentId=001
```

### W3C TraceContext

OpenTelemetry uses the W3C TraceContext standard for propagating trace context across service boundaries via HTTP headers:

- **`traceparent`**: `{version}-{traceId}-{parentSpanId}-{traceFlags}`
  - Example: `00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01`
- **`tracestate`**: Vendor-specific trace data (key-value pairs)

Application Insights maps these to:
- `operation_Id` = trace ID (shared across all spans in one distributed operation)
- `operation_ParentId` = parent span ID
- `id` = current span ID

### Custom Spans with ActivitySource

Create custom spans to track business-critical operations:

```csharp
using System.Diagnostics;

// Define an ActivitySource for your service (typically one per service)
private static readonly ActivitySource ActivitySource = new("MyApp.OrderService");

public async Task<Order> ProcessOrderAsync(OrderRequest request)
{
    // Start a new span (child of the current span)
    using var activity = ActivitySource.StartActivity("ProcessOrder");

    // Add attributes (tags) to the span
    activity?.SetTag("order.id", request.OrderId);
    activity?.SetTag("order.amount", request.Amount);
    activity?.SetTag("order.customer", request.CustomerId);

    // Add an event (annotation) within the span
    activity?.AddEvent(new ActivityEvent("OrderValidated"));

    var result = await SaveOrderAsync(request);

    activity?.SetTag("order.status", result.Status);

    if (result.Status == "Failed")
    {
        activity?.SetStatus(ActivityStatusCode.Error, "Order processing failed");
    }

    return result;
}
```

**Register the ActivitySource with OpenTelemetry:**

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        tracing.AddSource("MyApp.OrderService");  // Register your ActivitySource
    });
```

### Span Attributes Best Practices

- Use **semantic conventions** from OpenTelemetry (e.g., `http.request.method`, `db.system`)
- Add business-relevant attributes (e.g., `order.id`, `tenant.id`)
- Do not add high-cardinality values as attributes (e.g., full request bodies)
- Use events (`AddEvent`) for point-in-time occurrences within a span

---

## 4. Custom Metrics

### Meter and Instruments

OpenTelemetry defines several instrument types:

| Instrument | .NET Type | Use Case | Example |
|-----------|-----------|----------|---------|
| **Counter** | `Counter<T>` | Monotonically increasing value | Request count, orders processed |
| **UpDownCounter** | `UpDownCounter<T>` | Value that can increase or decrease | Active connections, queue depth |
| **Histogram** | `Histogram<T>` | Distribution of values | Request duration, payload size |
| **ObservableGauge** | `ObservableGauge<T>` | Sampled value (callback-based) | CPU usage, memory usage |
| **ObservableCounter** | `ObservableCounter<T>` | Monotonic value (callback-based) | Total bytes read |

### Creating Custom Metrics

```csharp
using System.Diagnostics.Metrics;

// Define a Meter for your service (one per logical component)
private static readonly Meter AppMeter = new("MyApp.Metrics");

// Define instruments
private static readonly Counter<long> OrdersProcessed =
    AppMeter.CreateCounter<long>("myapp.orders.processed", "orders", "Number of orders processed");

private static readonly Histogram<double> OrderProcessingDuration =
    AppMeter.CreateHistogram<double>("myapp.orders.duration", "ms", "Order processing duration");

private static readonly UpDownCounter<int> ActiveSessions =
    AppMeter.CreateUpDownCounter<int>("myapp.sessions.active", "sessions", "Active user sessions");

// Use instruments
public async Task ProcessOrder(Order order)
{
    var stopwatch = Stopwatch.StartNew();

    await DoWorkAsync(order);

    stopwatch.Stop();

    // Record metric values with optional tags
    OrdersProcessed.Add(1,
        new KeyValuePair<string, object?>("order.type", order.Type),
        new KeyValuePair<string, object?>("order.region", order.Region));

    OrderProcessingDuration.Record(stopwatch.Elapsed.TotalMilliseconds,
        new KeyValuePair<string, object?>("order.type", order.Type));
}
```

**Register the Meter with OpenTelemetry:**

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithMetrics(metrics =>
    {
        metrics.AddMeter("MyApp.Metrics");  // Register your Meter
    });
```

### Metrics in Application Insights

Custom metrics appear in the `customMetrics` table in Log Analytics:

```kql
customMetrics
| where name == "myapp.orders.processed"
| summarize total = sum(value) by bin(timestamp, 1h)
| render timechart
```

---

## 5. Logging with OpenTelemetry

### ILogger Integration

The OpenTelemetry distro automatically captures `ILogger` output and sends it to Application Insights as trace telemetry.

```csharp
public class OrderController : ControllerBase
{
    private readonly ILogger<OrderController> _logger;

    public OrderController(ILogger<OrderController> logger) => _logger = logger;

    [HttpPost]
    public IActionResult CreateOrder(OrderRequest request)
    {
        _logger.LogInformation("Creating order {OrderId} for customer {CustomerId}",
            request.OrderId, request.CustomerId);

        // Structured log parameters become custom dimensions in Application Insights
        // Accessible in KQL as customDimensions.OrderId, customDimensions.CustomerId

        return Ok();
    }
}
```

### Log Levels and Filtering

Configure log levels in `appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "MyApp": "Debug"
    }
  }
}
```

**Exam tip:** Log messages appear in the `traces` table in Application Insights (not `logs`). Exceptions appear in the `exceptions` table.

---

## 6. Exporters

### What is an Exporter?

An exporter sends collected telemetry data to a backend system. The Azure Monitor exporter sends data to Application Insights.

### Available Exporters for .NET

| Exporter | Package | Backend |
|----------|---------|---------|
| Azure Monitor | `Azure.Monitor.OpenTelemetry.Exporter` | Application Insights |
| Console | `OpenTelemetry.Exporter.Console` | Standard output (dev only) |
| OTLP | `OpenTelemetry.Exporter.OpenTelemetryProtocol` | Any OTLP-compatible backend |
| Zipkin | `OpenTelemetry.Exporter.Zipkin` | Zipkin |
| Prometheus | `OpenTelemetry.Exporter.Prometheus.AspNetCore` | Prometheus scrape endpoint |

### Multi-Exporter Configuration

Send telemetry to both Azure Monitor and console (for development):

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        tracing.AddSource("MyApp.OrderService");
        tracing.AddConsoleExporter();  // Also write to console for debugging
    })
    .WithMetrics(metrics =>
    {
        metrics.AddMeter("MyApp.Metrics");
        metrics.AddConsoleExporter();
    });
```

### OTLP Exporter

Send to any OpenTelemetry Protocol-compatible backend:

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        tracing.AddOtlpExporter(o =>
        {
            o.Endpoint = new Uri("http://localhost:4317");
            o.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.Grpc;
        });
    });
```

---

## 7. Sampling

### Why Sample?

Sampling reduces the volume of telemetry sent to the backend, controlling costs without losing statistical accuracy. OpenTelemetry supports several sampling strategies.

### Sampling Types

| Sampler | Behavior | Use Case |
|---------|----------|----------|
| **AlwaysOn** | Record all traces | Development, low-traffic apps |
| **AlwaysOff** | Record no traces | Disabled tracing |
| **TraceIdRatio** | Sample based on trace ID hash (e.g., 50%) | Production with predictable volume |
| **ParentBased** | Inherit sampling decision from parent span | Distributed systems (default) |

### Configuring Sampling

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        // Sample 25% of traces (based on trace ID hash for consistency)
        tracing.SetSampler(new TraceIdRatioBasedSampler(0.25));
    });
```

### Azure Monitor Sampling

The Azure Monitor distro applies its own sampling on top of OpenTelemetry sampling:

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor(options =>
    {
        // Configure Azure Monitor-specific sampling ratio (0.0 to 1.0)
        options.SamplingRatio = 0.5f;  // Keep 50% of telemetry
    });
```

### Sampling Considerations

- **TraceIdRatio is deterministic**: The same trace ID always gets the same sampling decision, so all spans in a trace are either all sampled or all dropped.
- **ParentBased** (default): If the parent span was sampled, children are also sampled. This preserves complete traces.
- **Azure Monitor ingestion sampling** is applied server-side --- it does not reduce network traffic.
- **Head sampling** (at span creation) is more efficient than **tail sampling** (after span completion).

### Comparison: OTel Sampling vs Application Insights Sampling

| Feature | OTel TraceIdRatio | App Insights Adaptive | App Insights Fixed-Rate | App Insights Ingestion |
|---------|-------------------|----------------------|------------------------|----------------------|
| Where applied | SDK (head) | SDK (automatic) | SDK (manual) | Server-side |
| Deterministic | Yes (trace ID) | No (adaptive) | Yes (percentage) | Yes (percentage) |
| Reduces network | Yes | Yes | Yes | No |
| Preserves traces | Yes | Partial | Yes | Yes |
| Default in distro | ParentBased | N/A (classic SDK) | N/A | N/A |

---

## 8. Resource Configuration

### Setting Service Name and Version

The **resource** identifies the service emitting telemetry. It maps to the **cloud role name** in Application Insights (used by Application Map).

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .ConfigureResource(resource =>
    {
        resource.AddService(
            serviceName: "OrderService",
            serviceVersion: "1.0.0",
            serviceInstanceId: Environment.MachineName);
    });
```

**Exam tip:** `serviceName` maps to `cloud_RoleName` in Application Insights. Each microservice should have a unique service name so they appear as separate nodes in Application Map.

### Environment Variables

| Variable | Description |
|----------|-------------|
| `OTEL_SERVICE_NAME` | Service name (alternative to code-based config) |
| `OTEL_RESOURCE_ATTRIBUTES` | Key-value resource attributes (e.g., `service.version=1.0.0`) |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Application Insights connection string |

---

## 9. OpenTelemetry in Azure Functions

### Isolated Worker Model Setup

```csharp
var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddOpenTelemetry()
            .UseAzureMonitor()
            .WithTracing(tracing =>
            {
                tracing.AddSource("MyFunctionApp");
            })
            .WithMetrics(metrics =>
            {
                metrics.AddMeter("MyFunctionApp.Metrics");
            });
    })
    .Build();

host.Run();
```

### Key Considerations for Functions

- Use the isolated worker model (in-process model does not fully support OTel)
- The `APPLICATIONINSIGHTS_CONNECTION_STRING` app setting is automatically used
- Custom spans and metrics work the same as in ASP.NET Core
- Function invocations appear as request telemetry with the function name

---

## 10. Migration from Classic SDK

### Classic SDK vs OpenTelemetry Distro

| Feature | Classic SDK | OpenTelemetry Distro |
|---------|------------|---------------------|
| Package | `Microsoft.ApplicationInsights.AspNetCore` | `Azure.Monitor.OpenTelemetry.AspNetCore` |
| Vendor lock-in | Yes (App Insights only) | No (vendor-neutral) |
| Custom telemetry | `TelemetryClient.TrackEvent()` | `ActivitySource` / `Meter` |
| Telemetry processors | `ITelemetryProcessor` | OTel Processor pipeline |
| Telemetry initializers | `ITelemetryInitializer` | Resource attributes / enrichment |
| Sampling | Adaptive / Fixed-Rate | TraceIdRatio / ParentBased |
| Status | Supported but not recommended for new projects | **Recommended for new projects** |

### Migration Steps

1. Replace `Microsoft.ApplicationInsights.AspNetCore` with `Azure.Monitor.OpenTelemetry.AspNetCore`
2. Replace `builder.Services.AddApplicationInsightsTelemetry()` with `builder.Services.AddOpenTelemetry().UseAzureMonitor()`
3. Replace `TelemetryClient.TrackEvent()` with `ActivitySource.StartActivity()` and `Meter.CreateCounter()`
4. Replace `ITelemetryInitializer` with resource attributes or enrichment
5. Replace `ITelemetryProcessor` with OpenTelemetry processor pipeline

**Exam tip:** Know that `Azure.Monitor.OpenTelemetry.AspNetCore` is the recommended package for new projects and replaces `Microsoft.ApplicationInsights.AspNetCore`.
