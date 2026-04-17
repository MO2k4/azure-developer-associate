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
