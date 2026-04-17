# Hands-On Labs - Application Insights

## Prerequisites

- Azure subscription
- Azure CLI installed (`az` command)
- .NET 8 SDK installed
- Visual Studio Code or Visual Studio

---

## Lab 1: Instrument an ASP.NET Core App with Application Insights

### Objective

Create an ASP.NET Core Web API, add Application Insights instrumentation, send custom telemetry, and verify data in the Azure portal.

### Step 1: Create Azure Resources

```bash
# Set variables
RESOURCE_GROUP="rg-appinsights-lab"
LOCATION="eastus"
APP_INSIGHTS_NAME="ai-lab-$(date +%s)"
WORKSPACE_NAME="law-lab-$(date +%s)"
APP_SERVICE_PLAN="plan-lab"
APP_NAME="app-lab-$(date +%s)"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Log Analytics workspace
az monitor log-analytics workspace create \
    --resource-group $RESOURCE_GROUP \
    --workspace-name $WORKSPACE_NAME \
    --location $LOCATION

# Get workspace ID
WORKSPACE_ID=$(az monitor log-analytics workspace show \
    --resource-group $RESOURCE_GROUP \
    --workspace-name $WORKSPACE_NAME \
    --query id -o tsv)

# Create Application Insights (workspace-based)
az monitor app-insights component create \
    --app $APP_INSIGHTS_NAME \
    --location $LOCATION \
    --resource-group $RESOURCE_GROUP \
    --workspace $WORKSPACE_ID \
    --kind web

# Get connection string
CONNECTION_STRING=$(az monitor app-insights component show \
    --app $APP_INSIGHTS_NAME \
    --resource-group $RESOURCE_GROUP \
    --query connectionString -o tsv)

echo "Connection String: $CONNECTION_STRING"
```

### Step 2: Create the ASP.NET Core Web API

```bash
# Create project
dotnet new webapi -n AppInsightsLab --use-controllers
cd AppInsightsLab

# Add Application Insights SDK
dotnet add package Microsoft.ApplicationInsights.AspNetCore
```

### Step 3: Configure Application Insights

Edit `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add Application Insights
builder.Services.AddApplicationInsightsTelemetry();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
```

Add the connection string to `appsettings.json`:

```json
{
  "ApplicationInsights": {
    "ConnectionString": "<YOUR_CONNECTION_STRING>"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  }
}
```

### Step 4: Add Custom Telemetry

Create a new controller `Controllers/OrdersController.cs`:

```csharp
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.AspNetCore.Mvc;

namespace AppInsightsLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly TelemetryClient _telemetryClient;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        TelemetryClient telemetryClient,
        ILogger<OrdersController> logger)
    {
        _telemetryClient = telemetryClient;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult GetOrders()
    {
        _telemetryClient.TrackEvent("OrdersListed");
        _logger.LogInformation("Orders endpoint called");

        return Ok(new[]
        {
            new { Id = 1, Product = "Widget", Total = 29.99 },
            new { Id = 2, Product = "Gadget", Total = 49.99 }
        });
    }

    [HttpGet("{id}")]
    public IActionResult GetOrder(int id)
    {
        if (id <= 0)
        {
            var ex = new ArgumentException("Invalid order ID");
            _telemetryClient.TrackException(ex,
                new Dictionary<string, string> { { "OrderId", id.ToString() } });
            return BadRequest("Invalid order ID");
        }

        _telemetryClient.TrackEvent("OrderViewed",
            new Dictionary<string, string> { { "OrderId", id.ToString() } },
            new Dictionary<string, double> { { "ProcessingTime", 42.5 } });

        return Ok(new { Id = id, Product = "Widget", Total = 29.99 });
    }

    [HttpPost]
    public IActionResult CreateOrder([FromBody] object order)
    {
        _telemetryClient.TrackEvent("OrderCreated",
            new Dictionary<string, string> { { "Source", "API" } },
            new Dictionary<string, double> { { "ItemCount", 1 } });

        _telemetryClient.TrackMetric("OrderValue", 29.99);
        _telemetryClient.TrackTrace("Order created successfully",
            SeverityLevel.Information);

        return Created($"/api/orders/3", new { Id = 3 });
    }

    [HttpGet("error")]
    public IActionResult SimulateError()
    {
        try
        {
            throw new InvalidOperationException(
                "Simulated error for testing Application Insights");
        }
        catch (Exception ex)
        {
            _telemetryClient.TrackException(ex);
            return StatusCode(500, "Something went wrong");
        }
    }
}
```

### Step 5: Run and Test Locally

```bash
# Run the application
dotnet run

# In another terminal, generate some traffic
curl https://localhost:5001/api/orders
curl https://localhost:5001/api/orders/1
curl https://localhost:5001/api/orders/-1
curl -X POST https://localhost:5001/api/orders -H "Content-Type: application/json" -d '{}'
curl https://localhost:5001/api/orders/error
```

### Step 6: Deploy to Azure App Service

```bash
# Create App Service plan and web app
az appservice plan create \
    --name $APP_SERVICE_PLAN \
    --resource-group $RESOURCE_GROUP \
    --sku B1 --is-linux

az webapp create \
    --name $APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --plan $APP_SERVICE_PLAN \
    --runtime "DOTNETCORE:8.0"

# Configure connection string
az webapp config appsettings set \
    --name $APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --settings APPLICATIONINSIGHTS_CONNECTION_STRING="$CONNECTION_STRING"

# Publish and deploy
dotnet publish -c Release -o ./publish
cd publish && zip -r ../deploy.zip . && cd ..
az webapp deploy --name $APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --src-path deploy.zip --type zip
```

### Step 7: Verify in Azure Portal

1. Navigate to the Application Insights resource in the Azure portal.
2. Check **Live Metrics** -- you should see incoming requests in real time.
3. Open **Application Map** -- your app and its dependencies should appear.
4. Go to **Transaction search** -- find your custom events and exceptions.
5. Open **Logs** -- run this KQL query:
   ```kql
   customEvents
   | where timestamp > ago(1h)
   | summarize count() by name
   ```

---

## Lab 2: Create Availability Tests and Alert Rules

### Objective

Create availability tests to monitor your deployed application, and set up alert rules.

### Step 1: Create a Standard Availability Test (Portal)

1. Open your Application Insights resource in the Azure portal.
2. Navigate to **Availability** under the Investigate section.
3. Click **Add Standard test**.
4. Configure:
   - **Test name**: `OrderAPI-Standard-Test`
   - **URL**: `https://<APP_NAME>.azurewebsites.net/api/orders`
   - **Test frequency**: 5 minutes
   - **Test locations**: Select at least 5 locations
   - **Success criteria**: HTTP response code equals 200
5. Click **Create**.

### Step 2: Create an Availability Test via CLI

```bash
# Create a URL ping test
az monitor app-insights web-test create \
    --resource-group $RESOURCE_GROUP \
    --name "OrderAPI-Ping-Test" \
    --defined-web-test-name "OrderAPI-Ping-Test" \
    --location $LOCATION \
    --kind "ping" \
    --frequency 300 \
    --timeout 120 \
    --enabled true \
    --locations '[{"Id":"us-fl-mia-edge"},{"Id":"us-ca-sjc-azr"},{"Id":"us-tx-sn1-azr"},{"Id":"us-il-ch1-azr"},{"Id":"emea-gb-db3-azr"}]' \
    --synthetic-monitor-id "orderapi-ping-test" \
    --web-test-kind "ping" \
    --tags "hidden-link:$(az monitor app-insights component show --app $APP_INSIGHTS_NAME --resource-group $RESOURCE_GROUP --query id -o tsv)=Resource" \
    --request-url "https://${APP_NAME}.azurewebsites.net/api/orders"
```

### Step 3: Create a Custom Availability Test with TrackAvailability

Create a new Azure Function project:

```bash
cd ~
func init AvailabilityTestFunc --dotnet --worker-runtime dotnet-isolated
cd AvailabilityTestFunc

dotnet add package Microsoft.ApplicationInsights
dotnet add package Microsoft.Azure.Functions.Worker.ApplicationInsights
```

Create `AvailabilityTest.cs`:

```csharp
using System.Diagnostics;
using System.Net.Http;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AvailabilityTestFunc;

public class AvailabilityTest
{
    private readonly TelemetryClient _telemetryClient;
    private readonly HttpClient _httpClient;

    public AvailabilityTest(
        TelemetryClient telemetryClient,
        IHttpClientFactory httpClientFactory)
    {
        _telemetryClient = telemetryClient;
        _httpClient = httpClientFactory.CreateClient();
    }

    [Function("AvailabilityTest")]
    public async Task Run([TimerTrigger("0 */5 * * * *")] TimerInfo timer,
        FunctionContext context)
    {
        var logger = context.GetLogger("AvailabilityTest");
        string testName = "OrderAPI-Custom-Test";
        string testUrl = "https://<APP_NAME>.azurewebsites.net/api/orders";

        var availability = new AvailabilityTelemetry
        {
            Name = testName,
            RunLocation = "Azure Function",
            Success = false
        };

        var sw = Stopwatch.StartNew();

        try
        {
            var response = await _httpClient.GetAsync(testUrl);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            if (content.Contains("Widget"))
            {
                availability.Success = true;
                availability.Message = "Content validation passed";
            }
            else
            {
                availability.Message = "Content validation failed";
            }
        }
        catch (Exception ex)
        {
            availability.Message = ex.Message;
            logger.LogError(ex, "Availability test failed");
        }
        finally
        {
            sw.Stop();
            availability.Duration = sw.Elapsed;
            availability.Timestamp = DateTimeOffset.UtcNow;
            _telemetryClient.TrackAvailability(availability);
            _telemetryClient.Flush();
        }
    }
}
```

### Step 4: Create an Alert Rule via CLI

```bash
# Create an action group (email notification)
az monitor action-group create \
    --resource-group $RESOURCE_GROUP \
    --name "DevTeamAlerts" \
    --short-name "DevAlerts" \
    --action email devteam devteam@example.com

# Get the Application Insights resource ID
AI_RESOURCE_ID=$(az monitor app-insights component show \
    --app $APP_INSIGHTS_NAME \
    --resource-group $RESOURCE_GROUP \
    --query id -o tsv)

# Create a metric alert for server response time
az monitor metrics alert create \
    --resource-group $RESOURCE_GROUP \
    --name "HighResponseTime" \
    --description "Alert when avg response time exceeds 2 seconds" \
    --scopes $AI_RESOURCE_ID \
    --condition "avg requests/duration > 2000" \
    --window-size 5m \
    --evaluation-frequency 1m \
    --severity 2 \
    --action "DevTeamAlerts"

# Create a metric alert for failed requests
az monitor metrics alert create \
    --resource-group $RESOURCE_GROUP \
    --name "HighFailureRate" \
    --description "Alert when failed request count exceeds 10" \
    --scopes $AI_RESOURCE_ID \
    --condition "count requests/failed > 10" \
    --window-size 5m \
    --evaluation-frequency 1m \
    --severity 1 \
    --action "DevTeamAlerts"
```

### Step 5: Verify Availability Tests

1. Wait 10-15 minutes for test results to accumulate.
2. In the Azure portal, go to your Application Insights resource.
3. Navigate to **Availability**.
4. You should see test results plotted on the scatter chart.
5. Click on a test to see results by location.
6. Run this KQL query in **Logs**:
   ```kql
   availabilityResults
   | where timestamp > ago(1h)
   | summarize successRate = round(100.0 * countif(success == 1) / count(), 2)
     by name, location
   | order by successRate asc
   ```

---

## Lab 3: Query and Analyze Telemetry Data with KQL

### Objective

Use KQL in the Application Insights Logs blade to query and analyze telemetry data.

### Step 1: Generate Test Traffic

```bash
APP_URL="https://${APP_NAME}.azurewebsites.net"

# Generate varied traffic
for i in $(seq 1 20); do
    curl -s "$APP_URL/api/orders" > /dev/null
    curl -s "$APP_URL/api/orders/$i" > /dev/null
    curl -s -X POST "$APP_URL/api/orders" \
        -H "Content-Type: application/json" -d '{}' > /dev/null
done

# Generate some errors
for i in $(seq 1 5); do
    curl -s "$APP_URL/api/orders/error" > /dev/null
    curl -s "$APP_URL/api/orders/-1" > /dev/null
done

echo "Traffic generation complete. Wait 2-3 minutes for data to appear."
```

### Step 2: Open Log Analytics

1. In the Azure portal, go to your Application Insights resource.
2. Click **Logs** under the Monitoring section.
3. Dismiss the sample query dialog.

### Step 3: Run KQL Queries

Run each query and analyze the results.

**Query 1: Request overview**

```kql
requests
| where timestamp > ago(1h)
| summarize
    totalRequests = count(),
    avgDuration = round(avg(duration), 2),
    failedCount = countif(success == false),
    successRate = round(100.0 * countif(success == true) / count(), 2)
  by name
| order by totalRequests desc
```

**Query 2: Error analysis**

```kql
requests
| where timestamp > ago(1h)
| where success == false
| join kind=leftouter (
    exceptions | where timestamp > ago(1h)
  ) on operation_Id
| project
    timestamp,
    requestName = name,
    resultCode,
    exceptionType = type1,
    exceptionMessage = outerMessage
| order by timestamp desc
```

**Query 3: Custom events analysis**

```kql
customEvents
| where timestamp > ago(1h)
| summarize count() by name
| render piechart
```

**Query 4: Response time percentiles**

```kql
requests
| where timestamp > ago(1h)
| summarize
    p50 = percentile(duration, 50),
    p90 = percentile(duration, 90),
    p95 = percentile(duration, 95),
    p99 = percentile(duration, 99)
  by bin(timestamp, 5m)
| render timechart
```

**Query 5: Custom metrics**

```kql
customMetrics
| where timestamp > ago(1h)
| where name == "OrderValue"
| summarize
    avgValue = avg(value),
    totalValue = sum(value),
    count = count()
  by bin(timestamp, 5m)
| render timechart
```

**Query 6: End-to-end transaction view**

```kql
// First, find an operation_Id from a recent request
let opId = toscalar(
    requests
    | where timestamp > ago(1h)
    | take 1
    | project operation_Id);
// Then view all related telemetry
union requests, dependencies, exceptions, traces, customEvents
| where operation_Id == opId
| order by timestamp asc
| project timestamp, itemType, name, duration, success, message
```

### Step 4: Save a Query as a Function

1. In the Logs blade, write this query:
   ```kql
   requests
   | where timestamp > ago(1h)
   | where success == false
   | summarize failureCount = count() by name, resultCode
   | order by failureCount desc
   ```
2. Click **Save** > **Save as function**.
3. Name it `FailedRequestsSummary`.
4. You can now use it as: `FailedRequestsSummary` in future queries.

### Step 5: Create a Log-Based Alert

1. In the Logs blade, write this query:
   ```kql
   exceptions
   | where timestamp > ago(5m)
   | summarize exceptionCount = count()
   ```
2. Click **New alert rule**.
3. Configure:
   - **Measurement**: Table rows > 0
   - **Evaluation period**: 5 minutes
   - **Frequency**: 5 minutes
4. Under **Actions**, select the "DevTeamAlerts" action group from Lab 2.
5. Set severity to **Warning (2)**.
6. Name the rule "Exception Detected".
7. Click **Create**.

---

## Cleanup

Remove all resources created during the labs:

```bash
# Delete the resource group (removes all resources within it)
az group delete --name $RESOURCE_GROUP --yes --no-wait

echo "Cleanup initiated. Resources will be deleted in the background."
```

---

## Key Takeaways

After completing these labs, you should be able to:

1. Set up Application Insights for an ASP.NET Core application using the connection string approach.
2. Use `TelemetryClient` to track custom events, metrics, exceptions, and traces.
3. Create availability tests (standard and custom with `TrackAvailability`).
4. Configure alert rules and action groups using the Azure CLI.
5. Write KQL queries to analyze requests, exceptions, custom events, and distributed traces.
6. Correlate telemetry across a request lifecycle using `operation_Id`.
