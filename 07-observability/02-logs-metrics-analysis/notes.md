# Logs, Metrics, and Analysis --- Study Notes

## 1. Azure Monitor Data Platform

### Metrics vs Logs

| Aspect | Metrics | Logs |
|--------|---------|------|
| **Data type** | Numerical values at regular intervals | Structured event records |
| **Storage** | Time-series database | Log Analytics workspace |
| **Latency** | Near real-time (< 1 minute) | Minutes (ingestion + indexing) |
| **Query language** | Metric Explorer (visual) | KQL (text-based) |
| **Cost** | Lower (included for platform metrics) | Higher (per GB ingested) |
| **Retention** | 93 days (platform metrics) | 30-730 days (configurable) |
| **Best for** | Dashboards, fast alerts, trend analysis | Deep investigation, correlation, root cause analysis |

### When to Use Metrics

- Real-time dashboards and monitoring
- Threshold-based alerts (CPU > 80%)
- Trend analysis over time
- Low-latency detection (< 1 minute)

### When to Use Logs

- Detailed root-cause investigation
- Correlation across services (distributed tracing)
- Complex queries with joins and aggregations
- Long-term data retention and compliance
- Flexible ad-hoc analysis

---

## 2. KQL (Kusto Query Language) Deep Dive

### Essential Operators

#### where --- Filter Rows

```kql
requests
| where timestamp > ago(1h)
| where resultCode == "500"
| where duration > 1000
```

#### project --- Select and Rename Columns

```kql
requests
| project timestamp, name, duration, resultCode
| project-rename url = name, responseTime = duration
```

#### extend --- Add Calculated Columns

```kql
requests
| extend durationSeconds = duration / 1000.0
| extend isSlowRequest = duration > 2000
| extend dayOfWeek = dayofweek(timestamp)
```

#### summarize --- Aggregate Data

The most powerful KQL operator for analysis:

```kql
// Count requests per hour
requests
| summarize requestCount = count() by bin(timestamp, 1h)

// Average duration by endpoint
requests
| summarize avgDuration = avg(duration),
            p95Duration = percentile(duration, 95),
            requestCount = count()
  by name

// Multiple aggregations
requests
| summarize
    totalRequests = count(),
    failedRequests = countif(resultCode startswith "5"),
    avgDuration = avg(duration),
    maxDuration = max(duration),
    p99Duration = percentile(duration, 99)
  by bin(timestamp, 1h)
```

**Key aggregation functions:**
- `count()` --- total rows
- `countif(predicate)` --- conditional count
- `sum(column)` --- sum of values
- `avg(column)` --- average
- `min(column)`, `max(column)` --- min/max
- `percentile(column, N)` --- Nth percentile
- `dcount(column)` --- distinct count
- `make_list(column)` --- collect into array
- `make_set(column)` --- collect unique values into array

#### render --- Visualize Results

```kql
// Time chart
requests
| summarize count() by bin(timestamp, 1h)
| render timechart

// Bar chart
requests
| summarize count() by name
| render barchart

// Pie chart
requests
| summarize count() by resultCode
| render piechart
```

**Supported render types:** `timechart`, `barchart`, `columnchart`, `piechart`, `scatterchart`, `areachart`, `table`

#### join --- Combine Tables

```kql
// Inner join: requests with their exceptions
requests
| where resultCode startswith "5"
| join kind=inner (
    exceptions
    | project operation_Id, exceptionType = type, exceptionMessage = outerMessage
  ) on operation_Id

// Left outer join: all requests, with exceptions where they exist
requests
| join kind=leftouter (
    exceptions
    | project operation_Id, exceptionType = type
  ) on operation_Id
```

**Join kinds:**
- `inner` --- only matching rows from both sides
- `leftouter` --- all left rows, matching right rows (nulls for no match)
- `rightouter` --- all right rows, matching left rows
- `fullouter` --- all rows from both sides
- `leftanti` --- left rows with NO match in right
- `leftsemi` --- left rows WITH a match in right (no right columns)

#### mv-expand --- Expand Arrays

Expand multi-value (array) properties into separate rows:

```kql
// Expand custom dimensions
traces
| extend parsedDimensions = todynamic(customDimensions)
| mv-expand parsedDimensions
| project timestamp, message, key = tostring(bag_keys(parsedDimensions)[0])

// Expand an array property
customEvents
| extend items = todynamic(customDimensions.Items)
| mv-expand items
| project timestamp, name, item = tostring(items)
```

#### Dynamic Columns and todynamic()

Parse JSON strings into queryable dynamic objects:

```kql
// Parse custom dimensions
requests
| extend parsed = todynamic(customDimensions)
| extend userId = tostring(parsed.UserId)
| extend orderAmount = todouble(parsed.OrderAmount)
| where orderAmount > 100
| summarize count() by userId

// Access nested JSON
traces
| where message contains "order"
| extend details = todynamic(customDimensions)
| extend orderId = tostring(details.OrderId)
| extend status = tostring(details.Status)
| summarize count() by status
```

### Advanced Query Patterns

#### Error Rate Over Time

```kql
requests
| summarize
    total = count(),
    errors = countif(resultCode startswith "5")
  by bin(timestamp, 5m)
| extend errorRate = round(100.0 * errors / total, 2)
| render timechart
```

#### Slow Dependency Detection

```kql
dependencies
| where timestamp > ago(1h)
| summarize
    avgDuration = avg(duration),
    p95Duration = percentile(duration, 95),
    failureRate = round(100.0 * countif(success == false) / count(), 2)
  by target, type
| order by p95Duration desc
```

#### End-to-End Transaction Trace

```kql
// Find all telemetry for a specific operation
let operationId = "abc123";
union requests, dependencies, exceptions, traces
| where operation_Id == operationId
| project timestamp, itemType, name, duration, resultCode, message
| order by timestamp asc
```

#### Funnel Analysis (User Journey)

```kql
let step1 = customEvents | where name == "PageView_Home" | project operation_Id;
let step2 = customEvents | where name == "PageView_Product" | project operation_Id;
let step3 = customEvents | where name == "AddToCart" | project operation_Id;
let step4 = customEvents | where name == "Purchase" | project operation_Id;
print Step1 = toscalar(step1 | dcount(operation_Id)),
      Step2 = toscalar(step2 | join kind=inner step1 on operation_Id | dcount(operation_Id)),
      Step3 = toscalar(step3 | join kind=inner step2 on operation_Id | dcount(operation_Id)),
      Step4 = toscalar(step4 | join kind=inner step3 on operation_Id | dcount(operation_Id))
```

---

## 3. Application Insights Tables

### Key Tables

| Table | Content | Common Queries |
|-------|---------|---------------|
| `requests` | Incoming HTTP requests | Error rates, slow endpoints, throughput |
| `dependencies` | Outgoing calls (HTTP, SQL, etc.) | Slow dependencies, failure rates |
| `exceptions` | Caught and unhandled exceptions | Top exceptions, exception trends |
| `traces` | Log messages (ILogger, TrackTrace) | Error logs, debug messages |
| `customEvents` | Application-defined events | User actions, business events |
| `customMetrics` | Application-defined metrics | Custom counters, gauges |
| `pageViews` | Browser-side page loads | User journey, page performance |
| `availabilityResults` | Availability test results | Uptime, response times |
| `performanceCounters` | Server performance data | CPU, memory, GC |
| `browserTimings` | Browser-side performance | DOM load, network time |

### Correlation Fields

| Field | Description | Use |
|-------|-------------|-----|
| `operation_Id` | Trace ID (shared across a distributed trace) | Join across tables |
| `operation_ParentId` | Parent span ID | Build call hierarchy |
| `operation_Name` | Name of the root operation | Group related telemetry |
| `cloud_RoleName` | Service name | Filter by microservice |
| `cloud_RoleInstance` | Server instance | Filter by instance |

---

## 4. Live Metrics

- Real-time telemetry with ~1-second latency
- Displays: request rate, failure rate, dependency rate, exceptions, CPU, memory
- Supports filtering by specific operations or instances
- Does **not count against billing** --- data is streamed, not stored
- Use cases: monitoring live deployments, incident response, validating instrumentation
- Accessible from the Application Insights resource in the Azure portal

---

## 5. Azure Monitor Workbooks

### What are Workbooks?

Workbooks are interactive reports that combine text, KQL queries, metrics, and parameters into flexible dashboards. They are saved within the Application Insights or Azure Monitor resource.

### Workbook Components

| Component | Description |
|-----------|-------------|
| **Text** | Markdown-formatted explanatory text |
| **Query** | KQL query with visualization (table, chart, grid) |
| **Metric** | Azure Monitor metric with chart rendering |
| **Parameter** | Interactive dropdowns, time ranges, text inputs |
| **Link/Tab** | Navigate between sections or to other Workbooks |
| **Group** | Container for organizing components |

### Parameters

Parameters make Workbooks interactive:

```
// Time range parameter --- type: Time range
// Name: TimeRange
// Default: Last 24 hours

// Dropdown parameter from KQL query
// Name: EndpointFilter
// Type: Query
// Query:
requests
| distinct name
| order by name asc
```

Parameters are referenced in queries using curly braces: `{TimeRange:start}`, `{TimeRange:end}`, `{EndpointFilter}`

### Workbook Query Example

```kql
// Used inside a Workbook with TimeRange and EndpointFilter parameters
requests
| where timestamp between ({TimeRange:start} .. {TimeRange:end})
| where name == "{EndpointFilter}" or "{EndpointFilter}" == "All"
| summarize
    requests = count(),
    failures = countif(resultCode startswith "5"),
    avgDuration = avg(duration)
  by bin(timestamp, {TimeRange:grain})
| render timechart
```

### Tiles (Grid Visualization)

Workbooks support grid visualizations that act as tiles:

```kql
// Status tile showing service health
requests
| summarize
    totalRequests = count(),
    errorRate = round(100.0 * countif(resultCode startswith "5") / count(), 2),
    avgDuration = round(avg(duration), 0),
    p95Duration = round(percentile(duration, 95), 0)
  by cloud_RoleName
```

Configure the grid with conditional formatting (green/yellow/red based on error rate thresholds).

### Workbook Templates

Azure provides built-in templates:
- **Failure Analysis** --- top failing requests, exceptions, dependencies
- **Performance** --- request duration, dependency performance
- **Usage** --- user sessions, page views, custom events
- **Availability** --- uptime, response times across regions

---

## 6. Alert Rules

### Alert Rule Types

| Type | Signal Source | Example | Evaluation |
|------|-------------|---------|-----------|
| **Metric alert** | Platform/custom metric | CPU > 80% for 5 minutes | Every 1 minute |
| **Log alert** | KQL query result | Error count > 10 in 5 min | Configurable (1 min - 1 day) |
| **Activity log alert** | Azure activity log | VM deallocated, deployment failed | Real-time |
| **Smart detection** | ML anomaly detection | Response time degradation | Automatic |

### Metric Alerts

```bash
# Create a metric alert for high error rate
az monitor metrics alert create \
  --name "HighErrorRate" \
  --resource-group myRG \
  --scopes "/subscriptions/.../resourceGroups/myRG/providers/microsoft.insights/components/myAppInsights" \
  --condition "avg requests/failed > 10" \
  --window-size 5m \
  --evaluation-frequency 1m \
  --severity 2 \
  --action "/subscriptions/.../resourceGroups/myRG/providers/microsoft.insights/actionGroups/myActionGroup"
```

**Static vs Dynamic thresholds:**
- **Static**: Fixed threshold (e.g., > 80%)
- **Dynamic**: ML-based, adapts to historical patterns --- detects anomalies without manual threshold tuning

### Log Alerts

```bash
# Create a log alert for exceptions
az monitor scheduled-query create \
  --name "HighExceptionRate" \
  --resource-group myRG \
  --scopes "/subscriptions/.../resourceGroups/myRG/providers/microsoft.insights/components/myAppInsights" \
  --condition "count > 10" \
  --condition-query "exceptions | where timestamp > ago(5m) | summarize count()" \
  --window-size 5 \
  --evaluation-frequency 5 \
  --severity 2 \
  --action "/subscriptions/.../actionGroups/myActionGroup"
```

### Activity Log Alerts

```bash
# Alert when a resource is deleted
az monitor activity-log alert create \
  --name "ResourceDeleted" \
  --resource-group myRG \
  --scope "/subscriptions/.../resourceGroups/myRG" \
  --condition category=Administrative and operationName=Microsoft.Resources/deployments/delete \
  --action-group "/subscriptions/.../actionGroups/myActionGroup"
```

### Action Groups

Action groups define what happens when an alert fires:

| Action Type | Description |
|-------------|-------------|
| **Email/SMS** | Send notifications to specified recipients |
| **Azure Function** | Invoke a serverless function |
| **Logic App** | Trigger a Logic App workflow |
| **Webhook** | Call a custom HTTP endpoint |
| **ITSM** | Create a ticket in ITSM system |
| **Automation Runbook** | Run an Azure Automation runbook |
| **Event Hub** | Stream alerts to Event Hubs |

```bash
# Create an action group
az monitor action-group create \
  --name "CriticalAlerts" \
  --resource-group myRG \
  --short-name "Critical" \
  --action email admin admin@example.com \
  --action webhook ops-webhook "https://ops.example.com/alerts"
```

### Alert Severity Levels

| Severity | Name | Use Case |
|----------|------|----------|
| 0 | Critical | Service down, data loss |
| 1 | Error | Significant degradation |
| 2 | Warning | Potential issue detected |
| 3 | Informational | Noteworthy but not urgent |
| 4 | Verbose | Diagnostic information |

---

## 7. Diagnostic Settings

### Exporting Data

Diagnostic settings route platform logs and metrics to destinations:

| Destination | Use Case |
|-------------|----------|
| **Log Analytics workspace** | KQL queries, long-term analysis |
| **Storage account** | Long-term archival, compliance |
| **Event Hub** | Stream to external systems (SIEM, Splunk) |
| **Partner solution** | Datadog, Elastic, etc. |

```bash
# Send App Insights data to a storage account and event hub
az monitor diagnostic-settings create \
  --name "export-settings" \
  --resource "/subscriptions/.../resourceGroups/myRG/providers/microsoft.insights/components/myApp" \
  --storage-account "/subscriptions/.../storageAccounts/myStorage" \
  --event-hub-rule "/subscriptions/.../authorizationRules/RootManageSharedAccessKey" \
  --logs '[{"categoryGroup":"allLogs","enabled":true}]' \
  --metrics '[{"category":"AllMetrics","enabled":true}]'
```

---

## 8. Data Retention

| Tier | Default Retention | Maximum |
|------|------------------|---------|
| Application Insights | 90 days | 730 days (2 years) |
| Log Analytics workspace | 30 days | 730 days |
| Platform metrics | 93 days | 93 days |

- Retention beyond default incurs additional cost
- Different tables can have different retention periods
- Use diagnostic settings to archive to storage for compliance beyond 730 days
