# AI-200 Migration — Chunk 4: OpenTelemetry (new topic)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Goal: Create full 5-file topic under `07-observability/01-opentelemetry/` covering Azure Monitor OpenTelemetry Distro for .NET, custom spans, metrics, exporters, sampling, correlation, Functions support.

Files to create: README.md, notes.md, cheat-sheet.md, practice-questions.md, hands-on-lab.md, code-examples/

---

## Task 5: OpenTelemetry --- Full 5-File Creation (NEW)

### Context
Create complete new content for `07-observability/01-opentelemetry/`. This is the only entirely new topic in Chunk 4. Covers Azure Monitor OpenTelemetry Distro for .NET, custom spans/traces, metrics, exporters, correlation, distributed tracing, and sampling.

### Step 5.1: Write `07-observability/01-opentelemetry/README.md`

- [ ] Write `07-observability/01-opentelemetry/README.md` with the following content:

```markdown
# OpenTelemetry for Azure Monitor

## Overview

OpenTelemetry (OTel) is a vendor-neutral observability framework that provides standardized APIs, SDKs, and tools for generating telemetry data (traces, metrics, logs). Azure Monitor provides an OpenTelemetry distribution for .NET that simplifies sending telemetry to Application Insights while maintaining portability across observability backends.

This topic covers the Azure Monitor OpenTelemetry Distro for .NET, custom instrumentation, distributed tracing patterns, and sampling configuration --- all critical for AI-200 exam readiness.

## Learning Objectives

After completing this topic, you will be able to:

- Configure the Azure Monitor OpenTelemetry Distro in ASP.NET Core applications
- Create custom spans and traces for business-critical operations
- Implement custom metrics (counters, histograms, gauges) for application monitoring
- Configure sampling strategies to control telemetry volume and cost
- Understand distributed tracing correlation (trace ID, span ID, W3C TraceContext)
- Use exporters to route telemetry to Azure Monitor and other backends
- Diagnose distributed applications using trace correlation in Application Insights

## Exam Relevance (AI-200)

- **Medium-high weight** --- OpenTelemetry is the recommended instrumentation approach for new .NET applications
- Expect questions on distro setup, custom spans, sampling configuration, and the relationship between OTel concepts and Application Insights tables
- Code-based questions may test `ActivitySource`, `Meter`, and `UseAzureMonitor()` configuration

## Prerequisites

- .NET 8 SDK installed
- Azure subscription with Application Insights resource (workspace-based)
- Familiarity with ASP.NET Core middleware pipeline

## Files in This Topic

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on OpenTelemetry with Azure Monitor |
| [cheat-sheet.md](cheat-sheet.md) | NuGet packages, configuration patterns, key APIs |
| [practice-questions.md](practice-questions.md) | 10 multiple-choice questions with detailed explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab for instrumenting an ASP.NET Core app |
| [code-examples/](code-examples/) | C# examples for custom traces, metrics, and exporters |
```

### Step 5.2: Write `07-observability/01-opentelemetry/notes.md`

- [ ] Write `07-observability/01-opentelemetry/notes.md` with the following content:

```markdown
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
```

### Step 5.3: Write `07-observability/01-opentelemetry/cheat-sheet.md`

- [ ] Write `07-observability/01-opentelemetry/cheat-sheet.md` with the following content:

```markdown
# Cheat Sheet --- OpenTelemetry for Azure Monitor

## NuGet Packages

| Package | Purpose |
|---------|---------|
| `Azure.Monitor.OpenTelemetry.AspNetCore` | Full distro (recommended for ASP.NET Core) |
| `Azure.Monitor.OpenTelemetry.Exporter` | Exporter only (when you configure OTel manually) |
| `OpenTelemetry.Exporter.Console` | Console output (development) |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` | OTLP exporter |
| `OpenTelemetry.Instrumentation.Http` | HttpClient auto-instrumentation |
| `OpenTelemetry.Instrumentation.SqlClient` | SQL auto-instrumentation |
| `OpenTelemetry.Instrumentation.AspNetCore` | ASP.NET Core auto-instrumentation |

## Minimal Setup

```csharp
// Program.cs --- one-line setup
builder.Services.AddOpenTelemetry().UseAzureMonitor();
```

## Connection String Configuration (Priority Order)

1. `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable
2. `AzureMonitor:ConnectionString` in appsettings.json
3. Code: `UseAzureMonitor(o => o.ConnectionString = "...")`

## Custom Traces (ActivitySource)

```csharp
// Define (typically static field)
private static readonly ActivitySource Source = new("MyApp.Service");

// Use
using var activity = Source.StartActivity("OperationName");
activity?.SetTag("key", "value");
activity?.AddEvent(new ActivityEvent("EventName"));
activity?.SetStatus(ActivityStatusCode.Error, "description");

// Register
builder.Services.AddOpenTelemetry().UseAzureMonitor()
    .WithTracing(t => t.AddSource("MyApp.Service"));
```

## Custom Metrics (Meter)

```csharp
// Define
private static readonly Meter AppMeter = new("MyApp.Metrics");
private static readonly Counter<long> RequestCount = AppMeter.CreateCounter<long>("myapp.requests");
private static readonly Histogram<double> Duration = AppMeter.CreateHistogram<double>("myapp.duration", "ms");

// Use
RequestCount.Add(1, new KeyValuePair<string, object?>("route", "/api/orders"));
Duration.Record(elapsed.TotalMilliseconds);

// Register
builder.Services.AddOpenTelemetry().UseAzureMonitor()
    .WithMetrics(m => m.AddMeter("MyApp.Metrics"));
```

## Instrument Types

| Type | Direction | Example |
|------|-----------|---------|
| `Counter<T>` | Only up | Orders processed |
| `UpDownCounter<T>` | Up or down | Active connections |
| `Histogram<T>` | Distribution | Request duration |
| `ObservableGauge<T>` | Callback (snapshot) | CPU usage |
| `ObservableCounter<T>` | Callback (monotonic) | Total bytes |

## OTel to Application Insights Mapping

| OTel Concept | App Insights Table | Notes |
|-------------|-------------------|-------|
| Server span (incoming) | `requests` | HTTP requests to your app |
| Client span (outgoing) | `dependencies` | HTTP, SQL, external calls |
| Log record | `traces` | ILogger output |
| Exception | `exceptions` | Logged exceptions |
| Counter / Histogram | `customMetrics` | Custom instruments |
| Span event | Part of span in `requests`/`dependencies` | AddEvent() |

## W3C TraceContext Headers

| Header | Format | Example |
|--------|--------|---------|
| `traceparent` | `{version}-{traceId}-{spanId}-{flags}` | `00-abc123...-def456...-01` |
| `tracestate` | `key=value,key=value` | `az=abc123` |

## App Insights Correlation Fields

| Field | OTel Equivalent | Description |
|-------|----------------|-------------|
| `operation_Id` | TraceId | Shared across all spans in a trace |
| `operation_ParentId` | ParentSpanId | Parent span reference |
| `id` | SpanId | Current span identifier |
| `cloud_RoleName` | `service.name` resource | Service name in App Map |

## Sampling Configuration

```csharp
// TraceIdRatio sampling (25%)
.WithTracing(t => t.SetSampler(new TraceIdRatioBasedSampler(0.25)));

// Azure Monitor sampling ratio
.UseAzureMonitor(o => o.SamplingRatio = 0.5f);
```

## Resource Configuration

```csharp
.ConfigureResource(r => r.AddService("MyService", serviceVersion: "1.0.0"));
```

## Environment Variables

| Variable | Purpose |
|----------|---------|
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | App Insights connection |
| `OTEL_SERVICE_NAME` | Service name |
| `OTEL_RESOURCE_ATTRIBUTES` | Resource attributes |
| `OTEL_TRACES_SAMPLER` | Sampler type |
| `OTEL_TRACES_SAMPLER_ARG` | Sampler argument (e.g., ratio) |

## Common Exam Gotchas

1. **`Azure.Monitor.OpenTelemetry.AspNetCore`** is the recommended package, not `Microsoft.ApplicationInsights.AspNetCore`.
2. **ActivitySource** (not TelemetryClient) is how you create custom spans in OTel.
3. **Meter** (not TelemetryClient) is how you create custom metrics in OTel.
4. **`service.name`** maps to `cloud_RoleName` in Application Insights --- set it for Application Map.
5. **Logs go to the `traces` table** in Application Insights (not a `logs` table).
6. **TraceIdRatio sampling is deterministic** --- same trace ID always gets the same decision.
7. **ParentBased is the default sampler** --- children inherit the parent's sampling decision.
8. **Connection string** (not instrumentation key) is the correct way to connect to Application Insights.
9. **Custom spans require `AddSource()`** registration; custom metrics require `AddMeter()`.
10. **The distro auto-instruments** ASP.NET Core, HttpClient, and SqlClient without additional code.
```

### Step 5.4: Write `07-observability/01-opentelemetry/practice-questions.md`

- [ ] Write `07-observability/01-opentelemetry/practice-questions.md` with the following content:

```markdown
# Practice Questions --- OpenTelemetry for Azure Monitor

## Question 1 --- Recommended Package

You are creating a new ASP.NET Core web API and want to send telemetry to Application Insights. Which NuGet package should you use?

- A) Microsoft.ApplicationInsights.AspNetCore
- B) Azure.Monitor.OpenTelemetry.AspNetCore
- C) OpenTelemetry.Exporter.AzureMonitor
- D) Microsoft.Extensions.Logging.ApplicationInsights

<details>
<summary>Answer</summary>

**B) Azure.Monitor.OpenTelemetry.AspNetCore**

`Azure.Monitor.OpenTelemetry.AspNetCore` is the Azure Monitor OpenTelemetry Distro, which is the recommended package for new ASP.NET Core projects. It replaces the classic `Microsoft.ApplicationInsights.AspNetCore` SDK. It bundles the Azure Monitor exporter with common .NET instrumentation libraries. `OpenTelemetry.Exporter.AzureMonitor` is the exporter-only package (used for manual configuration).

</details>

---

## Question 2 --- Custom Span Creation

You need to create a custom span to track an order processing operation in your application. Which .NET type should you use?

- A) TelemetryClient
- B) ActivitySource
- C) ILogger
- D) Meter

<details>
<summary>Answer</summary>

**B) ActivitySource**

In OpenTelemetry for .NET, `ActivitySource` is used to create custom spans (Activities). You define an `ActivitySource` and call `StartActivity()` to create spans. `TelemetryClient` is from the classic Application Insights SDK. `ILogger` is for log messages. `Meter` is for custom metrics, not traces.

</details>

---

## Question 3 --- Metric Instrument Selection

You want to track the number of items currently in a processing queue. The value can increase and decrease. Which instrument type should you use?

- A) Counter<int>
- B) Histogram<int>
- C) UpDownCounter<int>
- D) ObservableGauge<int>

<details>
<summary>Answer</summary>

**C) UpDownCounter<int>**

`UpDownCounter` is designed for values that can increase and decrease, such as queue depth or active connections. `Counter` is monotonically increasing only (e.g., total requests). `Histogram` records distributions (e.g., request duration). `ObservableGauge` is callback-based for point-in-time measurements --- `UpDownCounter` is more appropriate for explicit increment/decrement operations.

</details>

---

## Question 4 --- Sampling Strategy

You want to sample 25% of traces in a distributed system with multiple services. You need to ensure that if a trace is sampled, all spans within that trace are also sampled. Which sampler should you use?

- A) AlwaysOn
- B) TraceIdRatioBasedSampler
- C) ParentBasedSampler wrapping TraceIdRatioBasedSampler
- D) Fixed-rate ingestion sampling

<details>
<summary>Answer</summary>

**C) ParentBasedSampler wrapping TraceIdRatioBasedSampler**

`ParentBasedSampler` inherits the sampling decision from the parent span, ensuring all spans in a trace are either all sampled or all dropped. When there is no parent (root span), it delegates to the inner sampler (`TraceIdRatioBasedSampler` at 25%). `TraceIdRatioBasedSampler` alone is deterministic per trace ID but does not propagate decisions across services. Ingestion sampling is server-side and does not reduce network traffic.

</details>

---

## Question 5 --- Application Map Identity

You have three microservices sending telemetry to Application Insights via OpenTelemetry. All three appear as a single node in Application Map. What should you configure?

- A) Set a unique `APPLICATIONINSIGHTS_CONNECTION_STRING` for each service
- B) Set a unique `service.name` resource attribute for each service
- C) Use a different `ActivitySource` name for each service
- D) Configure separate sampling ratios for each service

<details>
<summary>Answer</summary>

**B) Set a unique `service.name` resource attribute for each service**

The `service.name` resource attribute maps to `cloud_RoleName` in Application Insights, which Application Map uses to identify distinct nodes. Each microservice must set a unique service name using `ConfigureResource(r => r.AddService("UniqueServiceName"))`. Using different connection strings would send data to different Application Insights resources. ActivitySource names do not affect Application Map. Sampling ratios are unrelated.

</details>

---

## Question 6 --- OTel to App Insights Mapping

Where do OpenTelemetry log records (from ILogger) appear in Application Insights?

- A) The `logs` table
- B) The `traces` table
- C) The `requests` table
- D) The `customEvents` table

<details>
<summary>Answer</summary>

**B) The `traces` table**

OpenTelemetry log records captured from `ILogger` are mapped to the `traces` table in Application Insights. There is no `logs` table in Application Insights. The `requests` table stores incoming HTTP request spans. The `customEvents` table stores custom events tracked via `TelemetryClient.TrackEvent()` (classic SDK).

</details>

---

## Question 7 --- Connection String Priority

You configure the Application Insights connection string in both the `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable and in `appsettings.json`. Which one takes precedence?

- A) appsettings.json always takes precedence
- B) The environment variable takes precedence
- C) The last one configured in code takes precedence
- D) An error is thrown due to conflicting configuration

<details>
<summary>Answer</summary>

**B) The environment variable takes precedence**

The Azure Monitor OpenTelemetry Distro checks for the connection string in this priority order: (1) `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable, (2) configuration (appsettings.json), (3) code-based configuration. The environment variable takes highest precedence, which is useful for overriding in different deployment environments.

</details>

---

## Question 8 --- Registering Custom Instrumentation

You create a custom `ActivitySource` named `"MyApp.Payments"` and a custom `Meter` named `"MyApp.PaymentMetrics"`. After deploying, no custom spans or metrics appear in Application Insights. What is the most likely cause?

- A) The connection string is missing
- B) The ActivitySource and Meter are not registered with `AddSource()` and `AddMeter()`
- C) Custom instrumentation requires Premium Application Insights
- D) The sampling ratio is set to 0

<details>
<summary>Answer</summary>

**B) The ActivitySource and Meter are not registered with `AddSource()` and `AddMeter()`**

OpenTelemetry only collects telemetry from registered sources. You must call `.WithTracing(t => t.AddSource("MyApp.Payments"))` and `.WithMetrics(m => m.AddMeter("MyApp.PaymentMetrics"))` to register your custom instrumentation. Without registration, the telemetry is generated but not exported. There is no Premium Application Insights tier. If the connection string were missing, no telemetry at all would appear.

</details>

---

## Question 9 --- Distributed Tracing Correlation

In Application Insights, you query the `requests` table and see an `operation_Id` value. What does this value correspond to in OpenTelemetry?

- A) SpanId
- B) TraceId
- C) ParentSpanId
- D) InstrumentationKey

<details>
<summary>Answer</summary>

**B) TraceId**

The `operation_Id` field in Application Insights corresponds to the OpenTelemetry TraceId. It is shared across all spans (requests, dependencies) that belong to the same distributed trace. `SpanId` maps to the `id` field. `ParentSpanId` maps to `operation_ParentId`. InstrumentationKey is a connection property, not a correlation field.

</details>

---

## Question 10 --- Azure Functions OpenTelemetry

You are instrumenting an Azure Function with OpenTelemetry. Which development model should you use for full OpenTelemetry support?

- A) In-process model with Microsoft.NET.Sdk.Functions
- B) Isolated worker model with Microsoft.Azure.Functions.Worker
- C) Either model supports OpenTelemetry equally
- D) Azure Functions do not support OpenTelemetry

<details>
<summary>Answer</summary>

**B) Isolated worker model with Microsoft.Azure.Functions.Worker**

The isolated worker model provides full support for OpenTelemetry because the function runs in a separate process with its own `HostBuilder`, allowing standard OpenTelemetry configuration. The in-process model does not fully support OpenTelemetry due to its tight coupling with the Functions host runtime. Azure Functions do support OpenTelemetry, but only through the isolated model.

</details>
```

### Step 5.5: Write `07-observability/01-opentelemetry/hands-on-lab.md`

- [ ] Write `07-observability/01-opentelemetry/hands-on-lab.md` with the following content:

```markdown
# Hands-On Lab --- OpenTelemetry for Azure Monitor

## Prerequisites

- .NET 8 SDK installed
- Azure CLI installed and configured (`az login`)
- An active Azure subscription
- A terminal (bash, zsh, or PowerShell)

### Initial Setup

```bash
RESOURCE_GROUP="ai200-otel-lab"
LOCATION="eastus"

az group create --name $RESOURCE_GROUP --location $LOCATION
```

---

## Lab 1: Instrument an ASP.NET Core App with OpenTelemetry

### Objective

Create an ASP.NET Core web API, add the Azure Monitor OpenTelemetry Distro, and verify telemetry flows to Application Insights.

### Step 1.1: Create an Application Insights Resource

```bash
AI_NAME="ai200-otel-insights"

az monitor app-insights component create \
  --app $AI_NAME \
  --location $LOCATION \
  --resource-group $RESOURCE_GROUP \
  --application-type web

# Get the connection string
AI_CONNECTION=$(az monitor app-insights component show \
  --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --query connectionString -o tsv)

echo "Connection String: $AI_CONNECTION"
```

### Step 1.2: Create the ASP.NET Core Project

```bash
mkdir -p /tmp/otel-lab && cd /tmp/otel-lab
dotnet new webapi -n OTelDemo --no-https
cd OTelDemo
dotnet add package Azure.Monitor.OpenTelemetry.AspNetCore
```

### Step 1.3: Configure OpenTelemetry

Replace `Program.cs` with:

```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add OpenTelemetry with Azure Monitor
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        tracing.AddSource("OTelDemo.WeatherService");
    })
    .WithMetrics(metrics =>
    {
        metrics.AddMeter("OTelDemo.Metrics");
    })
    .ConfigureResource(resource =>
    {
        resource.AddService("OTelDemo", serviceVersion: "1.0.0");
    });

var app = builder.Build();

// Custom ActivitySource and Meter
var activitySource = new ActivitySource("OTelDemo.WeatherService");
var meter = new Meter("OTelDemo.Metrics");
var forecastCounter = meter.CreateCounter<long>("otel_demo.forecasts.generated", "forecasts");
var forecastDuration = meter.CreateHistogram<double>("otel_demo.forecasts.duration", "ms");

app.MapGet("/weatherforecast", () =>
{
    var stopwatch = Stopwatch.StartNew();

    // Create a custom span
    using var activity = activitySource.StartActivity("GenerateForecast");
    activity?.SetTag("forecast.days", 5);

    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast(
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            "Summary"
        )).ToArray();

    activity?.SetTag("forecast.count", forecast.Length);
    activity?.AddEvent(new ActivityEvent("ForecastGenerated"));

    stopwatch.Stop();

    // Record metrics
    forecastCounter.Add(1);
    forecastDuration.Record(stopwatch.Elapsed.TotalMilliseconds);

    return forecast;
});

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary);
```

### Step 1.4: Run the Application

```bash
export APPLICATIONINSIGHTS_CONNECTION_STRING="$AI_CONNECTION"
dotnet run --urls "http://localhost:5050"
```

In a separate terminal, generate some traffic:

```bash
# Send 10 requests
for i in {1..10}; do
  curl -s http://localhost:5050/weatherforecast > /dev/null
  echo "Request $i sent"
done
```

**Expected output:**
```
Request 1 sent
Request 2 sent
...
Request 10 sent
```

### Step 1.5: Verify Telemetry in Application Insights

Wait 2-3 minutes for telemetry to appear, then query:

```bash
# Check if requests are flowing (via Azure CLI)
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "requests | take 5 | project timestamp, name, duration, resultCode"
```

**Expected output (after telemetry arrives):**
```json
{
  "tables": [
    {
      "rows": [
        ["2026-01-15T10:00:00Z", "GET /weatherforecast", 12.5, "200"],
        ...
      ]
    }
  ]
}
```

### Step 1.6: Query Custom Metrics

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "customMetrics | where name startswith 'otel_demo' | summarize count() by name"
```

---

## Lab 2: Distributed Tracing Across Services

### Objective

Create two services that communicate via HTTP and observe distributed trace correlation in Application Insights.

### Step 2.1: Create a Second Service (Backend)

```bash
cd /tmp/otel-lab
dotnet new webapi -n OTelBackend --no-https
cd OTelBackend
dotnet add package Azure.Monitor.OpenTelemetry.AspNetCore
```

Replace `Program.cs`:

```csharp
using System.Diagnostics;
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(t => t.AddSource("OTelDemo.Backend"))
    .ConfigureResource(r => r.AddService("OTelDemo-Backend", serviceVersion: "1.0.0"));

var app = builder.Build();
var source = new ActivitySource("OTelDemo.Backend");

app.MapGet("/api/data", () =>
{
    using var activity = source.StartActivity("FetchData");
    activity?.SetTag("data.source", "database");

    // Simulate database call
    Thread.Sleep(Random.Shared.Next(10, 50));

    return new { Value = "Hello from backend", Timestamp = DateTime.UtcNow };
});

app.Run();
```

### Step 2.2: Update the Frontend to Call the Backend

Update `OTelDemo/Program.cs` to add an HTTP call:

```csharp
// Add HttpClient (before app.Build())
builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri("http://localhost:5051");
});

// Add a new endpoint (after existing /weatherforecast)
app.MapGet("/distributed", async (IHttpClientFactory httpFactory) =>
{
    using var activity = activitySource.StartActivity("DistributedOperation");

    var client = httpFactory.CreateClient("Backend");
    var response = await client.GetFromJsonAsync<object>("/api/data");

    activity?.SetTag("backend.response", "success");

    return new { Frontend = "OTelDemo", BackendData = response };
});
```

### Step 2.3: Run Both Services and Test

```bash
# Terminal 1: Backend
cd /tmp/otel-lab/OTelBackend
export APPLICATIONINSIGHTS_CONNECTION_STRING="$AI_CONNECTION"
dotnet run --urls "http://localhost:5051"

# Terminal 2: Frontend
cd /tmp/otel-lab/OTelDemo
export APPLICATIONINSIGHTS_CONNECTION_STRING="$AI_CONNECTION"
dotnet run --urls "http://localhost:5050"

# Terminal 3: Test
curl http://localhost:5050/distributed
```

### Step 2.4: Verify Distributed Trace Correlation

```bash
# Query for correlated requests and dependencies
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where name contains 'distributed'
    | project operation_Id, cloud_RoleName, name, duration
    | join kind=inner (dependencies | project operation_Id, cloud_RoleName, name, duration) on operation_Id
    | take 5"
```

Both the frontend request and the backend dependency should share the same `operation_Id` (trace ID).

---

## Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
rm -rf /tmp/otel-lab
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | OpenTelemetry distro setup, custom spans, custom metrics, telemetry verification |
| Lab 2 | Distributed tracing across services, W3C TraceContext correlation, Application Map |
```

### Step 5.6: Write `07-observability/01-opentelemetry/code-examples/OpenTelemetrySetup.cs`

- [ ] Create directory `07-observability/01-opentelemetry/code-examples/` if it does not exist and write `OpenTelemetrySetup.cs`:

```csharp
// OpenTelemetrySetup.cs
// Complete OpenTelemetry configuration for an ASP.NET Core application
// sending telemetry to Azure Monitor (Application Insights)

using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace OTelExample;

/// <summary>
/// Custom ActivitySource for distributed tracing.
/// Define one per logical service component.
/// </summary>
public static class Telemetry
{
    public const string ServiceName = "MyApp.OrderService";
    public const string ServiceVersion = "1.0.0";

    // ActivitySource for custom spans (traces)
    public static readonly ActivitySource ActivitySource = new(ServiceName);

    // Meter for custom metrics
    public static readonly Meter Meter = new("MyApp.Metrics");

    // Instruments
    public static readonly Counter<long> OrdersProcessed =
        Meter.CreateCounter<long>("myapp.orders.processed", "orders", "Total orders processed");

    public static readonly Histogram<double> OrderDuration =
        Meter.CreateHistogram<double>("myapp.orders.duration", "ms", "Order processing time");

    public static readonly UpDownCounter<int> ActiveOrders =
        Meter.CreateUpDownCounter<int>("myapp.orders.active", "orders", "Currently processing");
}

/// <summary>
/// Extension method to configure OpenTelemetry with Azure Monitor.
/// Call from Program.cs: builder.Services.AddAppTelemetry();
/// </summary>
public static class TelemetryExtensions
{
    public static IServiceCollection AddAppTelemetry(this IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .UseAzureMonitor()  // Sends to Application Insights via connection string
            .WithTracing(tracing =>
            {
                // Register custom ActivitySources
                tracing.AddSource(Telemetry.ServiceName);

                // Configure sampling (25% of traces)
                tracing.SetSampler(
                    new ParentBasedSampler(new TraceIdRatioBasedSampler(0.25)));
            })
            .WithMetrics(metrics =>
            {
                // Register custom Meters
                metrics.AddMeter("MyApp.Metrics");
            })
            .ConfigureResource(resource =>
            {
                // Set service identity for Application Map
                resource.AddService(
                    serviceName: Telemetry.ServiceName,
                    serviceVersion: Telemetry.ServiceVersion,
                    serviceInstanceId: Environment.MachineName);
            });

        return services;
    }
}

/// <summary>
/// Example usage in a service class demonstrating custom spans and metrics.
/// </summary>
public class OrderService
{
    private readonly ILogger<OrderService> _logger;

    public OrderService(ILogger<OrderService> logger) => _logger = logger;

    public async Task<OrderResult> ProcessOrderAsync(OrderRequest request)
    {
        // Create a custom span (child of the current span from the HTTP request)
        using var activity = Telemetry.ActivitySource.StartActivity("ProcessOrder");

        // Add business-relevant attributes to the span
        activity?.SetTag("order.id", request.OrderId);
        activity?.SetTag("order.customer_id", request.CustomerId);
        activity?.SetTag("order.amount", request.Amount);

        Telemetry.ActiveOrders.Add(1);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Structured logging --- parameters become custom dimensions in App Insights
            _logger.LogInformation("Processing order {OrderId} for customer {CustomerId}",
                request.OrderId, request.CustomerId);

            // Add a span event (point-in-time annotation)
            activity?.AddEvent(new ActivityEvent("ValidationStarted"));

            await ValidateOrderAsync(request);
            activity?.AddEvent(new ActivityEvent("ValidationCompleted"));

            var result = await SaveOrderAsync(request);

            activity?.SetTag("order.status", "completed");
            return result;
        }
        catch (Exception ex)
        {
            // Mark the span as errored
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            _logger.LogError(ex, "Failed to process order {OrderId}", request.OrderId);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            Telemetry.ActiveOrders.Add(-1);
            Telemetry.OrdersProcessed.Add(1,
                new KeyValuePair<string, object?>("order.type", request.Type));
            Telemetry.OrderDuration.Record(stopwatch.Elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>("order.type", request.Type));
        }
    }

    private Task ValidateOrderAsync(OrderRequest request) => Task.Delay(10);
    private Task<OrderResult> SaveOrderAsync(OrderRequest request)
        => Task.FromResult(new OrderResult(request.OrderId, "Completed"));
}

public record OrderRequest(string OrderId, string CustomerId, decimal Amount, string Type);
public record OrderResult(string OrderId, string Status);
```

### Step 5.7: Commit OpenTelemetry content

- [ ] Stage and commit all files in `07-observability/01-opentelemetry/`:
  ```
  git add 07-observability/01-opentelemetry/
  git commit -m "Add OpenTelemetry for Azure Monitor topic (AI-200 chunk 4)"
  ```