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
