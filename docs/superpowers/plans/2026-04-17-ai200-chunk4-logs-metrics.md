# AI-200 Migration — Chunk 4: Logs, Metrics & Analysis (KQL + Workbooks)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Goal: Reshape `07-observability/02-logs-metrics-analysis/` to be KQL-first, add KQL deep dive, Workbooks, alert rules, action groups, diagnostic settings, retention guidance, and code-examples (KQL files).

Files to create/update: README.md, notes.md, cheat-sheet.md, practice-questions.md, hands-on-lab.md, code-examples/KqlQueries.kql

---

## Steps

## Task 6: Logs/Metrics/Analysis Reshape --- KQL and Workbooks Focus

### Context
Rewrite `07-observability/02-logs-metrics-analysis/` to shift from App Insights SDK focus to a KQL-first approach. Add KQL query depth (summarize, render, join, mv-expand, dynamic columns), Azure Monitor Workbooks, alert rules, and action groups. De-emphasize SDK instrumentation (now in OpenTelemetry topic).

### Step 6.1: Write `07-observability/02-logs-metrics-analysis/README.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/README.md` with the following content:

```markdown
# Logs, Metrics, and Analysis

## Overview

Azure Monitor provides a unified platform for collecting, analyzing, and acting on telemetry data. This topic focuses on the query and analysis side --- KQL (Kusto Query Language) for deep log analysis, Azure Monitor Workbooks for interactive dashboards, and alert rules for proactive monitoring. The instrumentation side (how telemetry gets into Azure Monitor) is covered in the OpenTelemetry topic.

## Learning Objectives

After completing this topic, you will be able to:

- Write advanced KQL queries using summarize, render, join, mv-expand, and dynamic column parsing
- Create Azure Monitor Workbooks with parameters, tiles, and linked queries
- Configure alert rules (metric, log, activity log) with action groups
- Query Application Insights data across requests, dependencies, exceptions, and traces tables
- Use Live Metrics for real-time monitoring during deployments and incidents
- Design monitoring strategies that combine metrics (fast, cheap) with logs (rich, queryable)

## Exam Relevance (AI-200)

- **Medium-high weight** --- KQL queries appear in code-based exam questions
- Expect questions on KQL operators (summarize, join, mv-expand), alert rule configuration, and Workbook features
- Know the difference between metric alerts, log alerts, and activity log alerts

## Prerequisites

- Azure subscription with Application Insights resource (workspace-based)
- Familiarity with Application Insights telemetry types
- Basic understanding of monitoring concepts

## Files in This Topic

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on KQL, Workbooks, and alerting |
| [cheat-sheet.md](cheat-sheet.md) | KQL operator reference, alert configuration, Workbook patterns |
| [practice-questions.md](practice-questions.md) | 10 multiple-choice questions with detailed explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for KQL queries and alert configuration |
| [code-examples/](code-examples/) | KQL query examples for common analysis scenarios |
```

### Step 6.2: Write `07-observability/02-logs-metrics-analysis/notes.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/notes.md` with the following content:

```markdown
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
```

### Step 6.3: Write `07-observability/02-logs-metrics-analysis/cheat-sheet.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/cheat-sheet.md` with the following content:

```markdown
# Cheat Sheet --- Logs, Metrics, and Analysis

## KQL Operator Quick Reference

| Operator | Purpose | Example |
|----------|---------|---------|
| `where` | Filter rows | `where resultCode == "500"` |
| `project` | Select columns | `project timestamp, name, duration` |
| `extend` | Add calculated columns | `extend seconds = duration / 1000` |
| `summarize` | Aggregate | `summarize count() by name` |
| `order by` | Sort | `order by duration desc` |
| `take` / `limit` | Return N rows | `take 10` |
| `join` | Combine tables | `join kind=inner (table) on key` |
| `render` | Visualize | `render timechart` |
| `mv-expand` | Expand arrays | `mv-expand items` |
| `union` | Combine result sets | `union requests, dependencies` |
| `let` | Define variables | `let threshold = 1000` |
| `distinct` | Unique values | `distinct name` |
| `top` | Top N by column | `top 10 by duration desc` |
| `count` | Count rows | `requests | count` |
| `parse` | Extract from strings | `parse message with "Order " orderId " status " status` |

## summarize Aggregation Functions

| Function | Description |
|----------|-------------|
| `count()` | Total row count |
| `countif(predicate)` | Conditional count |
| `dcount(column)` | Distinct count |
| `sum(column)` | Sum |
| `avg(column)` | Average |
| `min(column)` / `max(column)` | Min/Max |
| `percentile(column, N)` | Nth percentile |
| `stdev(column)` | Standard deviation |
| `make_list(column)` | Collect into array |
| `make_set(column)` | Collect unique into array |
| `arg_max(column, *)` | Row with max value |
| `arg_min(column, *)` | Row with min value |

## Time Functions

| Function | Description | Example |
|----------|-------------|---------|
| `ago(timespan)` | Relative time | `ago(1h)`, `ago(7d)` |
| `now()` | Current UTC time | `now()` |
| `bin(column, size)` | Time bucketing | `bin(timestamp, 5m)` |
| `startofday()` | Start of day | `startofday(timestamp)` |
| `datetime_diff()` | Time difference | `datetime_diff('minute', t1, t2)` |
| `format_datetime()` | Format output | `format_datetime(timestamp, 'yyyy-MM-dd')` |

## join Kinds

| Kind | Behavior |
|------|----------|
| `inner` | Only matching rows |
| `leftouter` | All left + matching right |
| `rightouter` | Matching left + all right |
| `fullouter` | All from both sides |
| `leftanti` | Left rows with NO match |
| `leftsemi` | Left rows WITH match (no right cols) |

## render Types

| Type | Best For |
|------|----------|
| `timechart` | Time-series data |
| `barchart` | Categorical comparison |
| `columnchart` | Vertical bar comparison |
| `piechart` | Proportions |
| `scatterchart` | Correlation |
| `areachart` | Cumulative time-series |
| `table` | Raw data |

## Application Insights Key Tables

| Table | Content |
|-------|---------|
| `requests` | Incoming HTTP requests |
| `dependencies` | Outgoing calls |
| `exceptions` | Exceptions |
| `traces` | Log messages |
| `customEvents` | Custom events |
| `customMetrics` | Custom metrics |
| `pageViews` | Browser page loads |
| `availabilityResults` | Ping test results |

## Alert Types Quick Reference

| Alert Type | Signal | Evaluation | Use Case |
|-----------|--------|-----------|----------|
| Metric | Platform/custom metrics | 1 min | CPU > 80% |
| Log | KQL query result | 1 min - 1 day | Error count > threshold |
| Activity Log | Resource events | Real-time | VM deleted |
| Smart Detection | ML anomaly | Automatic | Response time degradation |

## Alert Severity

| Level | Name | Example |
|-------|------|---------|
| 0 | Critical | Service down |
| 1 | Error | High error rate |
| 2 | Warning | Slow response time |
| 3 | Informational | Scaling event |
| 4 | Verbose | Diagnostic info |

## Action Group Actions

| Action | Description |
|--------|-------------|
| Email/SMS | Notifications |
| Azure Function | Serverless handler |
| Logic App | Workflow trigger |
| Webhook | Custom HTTP endpoint |
| ITSM | Ticket creation |
| Automation Runbook | Azure Automation |
| Event Hub | Stream to external |

## CLI Commands

```bash
# Create action group
az monitor action-group create --name myAG --resource-group myRG \
  --short-name myAG --action email admin admin@example.com

# Create metric alert
az monitor metrics alert create --name myAlert --resource-group myRG \
  --scopes <resource-id> --condition "avg requests/failed > 10" \
  --window-size 5m --evaluation-frequency 1m --severity 2

# Create log alert
az monitor scheduled-query create --name myLogAlert --resource-group myRG \
  --scopes <resource-id> --condition "count > 10" \
  --condition-query "exceptions | summarize count()" \
  --window-size 5 --evaluation-frequency 5 --severity 2

# Create diagnostic settings
az monitor diagnostic-settings create --name export \
  --resource <resource-id> \
  --storage-account <storage-id> \
  --logs '[{"categoryGroup":"allLogs","enabled":true}]'
```

## Common KQL Patterns

```kql
-- Error rate over time
requests | summarize errorRate = round(100.0 * countif(resultCode startswith "5") / count(), 2) by bin(timestamp, 5m)

-- Top 10 slowest endpoints
requests | summarize avg(duration) by name | top 10 by avg_duration desc

-- Exceptions with request context
exceptions | join kind=inner (requests) on operation_Id | project timestamp, type, outerMessage, url = name

-- Parse custom dimensions
traces | extend parsed = todynamic(customDimensions) | extend userId = tostring(parsed.UserId)
```

## Exam Gotchas

1. **Logs = KQL, Metrics = Metric Explorer** --- do not confuse the query approaches.
2. **Log alerts use KQL queries** --- metric alerts use threshold conditions.
3. **Dynamic thresholds** use ML --- no manual threshold configuration needed.
4. **Action groups** are reusable across multiple alert rules.
5. **Live Metrics do not count against billing** --- data is not stored.
6. **Ingestion sampling does NOT reduce network traffic** --- data is sent then dropped.
7. **Default retention is 90 days** for Application Insights, configurable up to 730 days.
8. **`mv-expand` creates new rows** from array elements --- row count increases.
9. **`join` default is `inner`** if kind is not specified.
10. **`bin()` is required for `render timechart`** --- it needs bucketed time data.
```

### Step 6.4: Write `07-observability/02-logs-metrics-analysis/practice-questions.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/practice-questions.md` with the following content:

```markdown
# Practice Questions --- Logs, Metrics, and Analysis

## Question 1 --- KQL Operator for Aggregation

You need to calculate the average request duration and 95th percentile per endpoint over the last hour. Which KQL operator should you use?

- A) extend
- B) project
- C) summarize
- D) join

<details>
<summary>Answer</summary>

**C) summarize**

The `summarize` operator is used for aggregation in KQL. It supports functions like `avg()`, `percentile()`, `count()`, and grouping with `by`. Example: `requests | where timestamp > ago(1h) | summarize avgDuration = avg(duration), p95 = percentile(duration, 95) by name`. `extend` adds columns but does not aggregate. `project` selects columns. `join` combines tables.

</details>

---

## Question 2 --- Join Kind Selection

You want to find all requests that did NOT have any associated exceptions. Which join kind should you use?

- A) inner
- B) leftouter
- C) leftanti
- D) leftsemi

<details>
<summary>Answer</summary>

**C) leftanti**

`leftanti` returns rows from the left table that have NO matching rows in the right table. This is the correct join for finding requests without exceptions: `requests | join kind=leftanti (exceptions) on operation_Id`. `inner` returns only matching rows. `leftouter` returns all left rows with null-filled right columns where no match exists. `leftsemi` returns left rows that DO have a match.

</details>

---

## Question 3 --- mv-expand Usage

You have a `customEvents` table where the `customDimensions` column contains a JSON array property called `Tags`. You need to analyze each tag separately. Which KQL operator should you use?

- A) extend
- B) parse
- C) mv-expand
- D) project

<details>
<summary>Answer</summary>

**C) mv-expand**

`mv-expand` (multi-value expand) creates a separate row for each element in an array. First use `extend` to parse the JSON, then `mv-expand` to expand the array: `customEvents | extend tags = todynamic(customDimensions).Tags | mv-expand tags`. This creates one row per tag, allowing per-tag analysis with `summarize`.

</details>

---

## Question 4 --- Alert Type Selection

You need to create an alert that fires when the number of exceptions in Application Insights exceeds 50 in any 10-minute window. Which alert type should you use?

- A) Metric alert with static threshold
- B) Log alert with KQL query
- C) Activity log alert
- D) Smart detection alert

<details>
<summary>Answer</summary>

**B) Log alert with KQL query**

A log alert runs a KQL query at a configured frequency and fires when the result meets the condition. The query would be: `exceptions | where timestamp > ago(10m) | summarize count()` with a condition of `count > 50`. Metric alerts work with numeric metrics, not log data. Activity log alerts monitor resource lifecycle events. Smart detection is automatic and not configurable for specific thresholds.

</details>

---

## Question 5 --- Dynamic Threshold

You want to create a metric alert for CPU usage, but the normal baseline varies significantly by time of day. What should you configure?

- A) Static threshold set to 80%
- B) Dynamic threshold
- C) Log alert with a KQL query comparing to historical averages
- D) Smart detection

<details>
<summary>Answer</summary>

**B) Dynamic threshold**

Dynamic thresholds use machine learning to learn the metric's historical pattern and detect anomalies relative to that pattern. This handles time-of-day variation without manual threshold tuning. A static threshold would either miss anomalies during low-activity periods or fire false positives during peak periods. Smart detection works on Application Insights data, not generic platform metrics like CPU.

</details>

---

## Question 6 --- Workbook Parameters

You are building an Azure Monitor Workbook that allows users to filter data by time range and specific endpoint. What Workbook feature should you use?

- A) Variables
- B) Parameters
- C) Filters
- D) Bookmarks

<details>
<summary>Answer</summary>

**B) Parameters**

Workbook parameters provide interactive controls (time range pickers, dropdowns, text inputs) that users can change to filter the displayed data. Parameters are referenced in KQL queries using curly braces: `{TimeRange:start}`, `{EndpointFilter}`. Variables, Filters, and Bookmarks are not Workbook component types.

</details>

---

## Question 7 --- Distributed Trace Query

You need to find all telemetry items (requests, dependencies, exceptions, traces) associated with a specific distributed operation. Which KQL approach should you use?

- A) Query the `requests` table and filter by `name`
- B) Use `union` across tables and filter by `operation_Id`
- C) Use `join` on the `timestamp` column
- D) Query the `traces` table which contains all telemetry types

<details>
<summary>Answer</summary>

**B) Use `union` across tables and filter by `operation_Id`**

The `operation_Id` field is the distributed trace ID shared across all telemetry types. Using `union requests, dependencies, exceptions, traces | where operation_Id == "abc123"` retrieves all correlated telemetry. Filtering by `name` would miss dependencies and exceptions. Joining on `timestamp` would produce incorrect results. The `traces` table contains only log messages, not all telemetry.

</details>

---

## Question 8 --- Action Group Configuration

You create an alert rule for high error rates. When the alert fires, you need to: (1) send an email to the ops team, (2) trigger an Azure Function to create a Jira ticket, and (3) post to a Slack webhook. How many action groups do you need?

- A) Three action groups (one per action)
- B) One action group with three actions
- C) One action group per action type (email, function, webhook)
- D) Action groups only support one action type

<details>
<summary>Answer</summary>

**B) One action group with three actions**

A single action group can contain multiple actions of different types. You can configure email, Azure Function, and webhook actions within one action group and associate it with the alert rule. Action groups support multiple action types simultaneously and are reusable across alert rules.

</details>

---

## Question 9 --- Live Metrics Billing

Your team uses Live Metrics extensively during deployments to monitor real-time request rates and errors. How does this affect your Application Insights costs?

- A) Live Metrics data is billed at standard ingestion rates
- B) Live Metrics data is not stored and does not count against billing
- C) Live Metrics data is billed at a reduced rate
- D) Live Metrics are only available on Premium workspaces

<details>
<summary>Answer</summary>

**B) Live Metrics data is not stored and does not count against billing**

Live Metrics streams data in real-time (~1-second latency) without storing it. Since the data is not ingested into the Log Analytics workspace, there is no billing impact. This makes it ideal for real-time monitoring during deployments and incidents. Live Metrics is available on all Application Insights resources regardless of workspace tier.

</details>

---

## Question 10 --- Data Retention

Your compliance team requires Application Insights data to be retained for 2 years. What is the maximum retention period configurable in Application Insights?

- A) 90 days
- B) 365 days
- C) 730 days (2 years)
- D) Unlimited

<details>
<summary>Answer</summary>

**C) 730 days (2 years)**

Workspace-based Application Insights resources can retain data for up to 730 days (2 years) by configuring the retention setting on the Log Analytics workspace. The default is 90 days. Retention beyond 90 days incurs additional costs. For longer retention, use diagnostic settings to export data to a storage account.

</details>
```

### Step 6.5: Write `07-observability/02-logs-metrics-analysis/hands-on-lab.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/hands-on-lab.md` with the following content:

```markdown
# Hands-On Lab --- Logs, Metrics, and Analysis

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- Application Insights resource with data (use the resource from the OpenTelemetry lab, or any app sending telemetry)

### Initial Setup

```bash
RESOURCE_GROUP="ai200-monitoring-lab"
LOCATION="eastus"
AI_NAME="ai200-monitoring-insights"

az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Application Insights resource
az monitor app-insights component create \
  --app $AI_NAME --location $LOCATION \
  --resource-group $RESOURCE_GROUP --application-type web
```

---

## Lab 1: KQL Queries in Application Insights

### Objective

Write KQL queries to analyze request performance, detect errors, and correlate telemetry across tables.

### Step 1.1: Basic Request Analysis

Navigate to Application Insights > Logs in the Azure portal, or use the CLI:

```bash
# Top 10 slowest requests in the last hour
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where timestamp > ago(1h)
    | top 10 by duration desc
    | project timestamp, name, duration, resultCode"
```

### Step 1.2: Error Rate Over Time

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where timestamp > ago(24h)
    | summarize
        total = count(),
        errors = countif(resultCode startswith '5'),
        errorRate = round(100.0 * countif(resultCode startswith '5') / count(), 2)
      by bin(timestamp, 1h)
    | order by timestamp asc"
```

### Step 1.3: Join Requests with Exceptions

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where resultCode startswith '5'
    | join kind=inner (
        exceptions
        | project operation_Id, exceptionType = type, exceptionMessage = outerMessage
      ) on operation_Id
    | project timestamp, url = name, resultCode, exceptionType, exceptionMessage
    | take 20"
```

### Step 1.4: Parse Custom Dimensions

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    traces
    | where timestamp > ago(1h)
    | extend parsed = todynamic(customDimensions)
    | extend category = tostring(parsed.Category)
    | where isnotempty(category)
    | summarize count() by category
    | order by count_ desc"
```

---

## Lab 2: Create Alert Rules and Action Groups

### Objective

Create an action group and configure metric and log alert rules.

### Step 2.1: Create an Action Group

```bash
az monitor action-group create \
  --name "OpsAlerts" \
  --resource-group $RESOURCE_GROUP \
  --short-name "Ops" \
  --action email ops-email ops@example.com
```

**Expected output (truncated):**
```json
{
  "name": "OpsAlerts",
  "enabled": true,
  "emailReceivers": [
    { "name": "ops-email", "emailAddress": "ops@example.com", "status": "Enabled" }
  ]
}
```

### Step 2.2: Create a Log Alert for High Exception Rate

```bash
AI_RESOURCE_ID=$(az monitor app-insights component show \
  --app $AI_NAME --resource-group $RESOURCE_GROUP --query id -o tsv)

AG_ID=$(az monitor action-group show \
  --name OpsAlerts --resource-group $RESOURCE_GROUP --query id -o tsv)

az monitor scheduled-query create \
  --name "HighExceptionRate" \
  --resource-group $RESOURCE_GROUP \
  --scopes $AI_RESOURCE_ID \
  --condition "count > 5" \
  --condition-query "exceptions | where timestamp > ago(5m) | summarize count()" \
  --window-size 5 \
  --evaluation-frequency 5 \
  --severity 2 \
  --action $AG_ID
```

### Step 2.3: Verify the Alert Rule

```bash
az monitor scheduled-query list --resource-group $RESOURCE_GROUP --output table
```

**Expected output:**
```
Name                 Severity  WindowSize  Frequency  Enabled
-------------------  --------  ----------  ---------  -------
HighExceptionRate    2         5           5          true
```

---

## Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | KQL queries: filtering, aggregation, joins, dynamic column parsing |
| Lab 2 | Action group creation, log alert rules, alert verification |
```

### Step 6.6: Write `07-observability/02-logs-metrics-analysis/code-examples/KqlQueries.kql`

- [ ] Create directory `07-observability/02-logs-metrics-analysis/code-examples/` if it does not exist and write `KqlQueries.kql`:

```kql
// KqlQueries.kql
// Common KQL query patterns for Application Insights analysis

// ===== ERROR ANALYSIS =====

// Error rate over time (5-minute buckets)
requests
| where timestamp > ago(24h)
| summarize
    total = count(),
    errors = countif(resultCode startswith "5"),
    errorRate = round(100.0 * countif(resultCode startswith "5") / count(), 2)
  by bin(timestamp, 5m)
| render timechart

// Top exceptions by type
exceptions
| where timestamp > ago(24h)
| summarize count() by type, outerMessage
| top 10 by count_
| render barchart

// Exceptions correlated with requests
requests
| where resultCode startswith "5"
| join kind=inner (
    exceptions
    | project operation_Id, exceptionType = type, message = outerMessage
  ) on operation_Id
| summarize exceptionCount = count() by name, exceptionType
| order by exceptionCount desc


// ===== PERFORMANCE ANALYSIS =====

// Slow endpoints (p95 > 2 seconds)
requests
| where timestamp > ago(1h)
| summarize
    avgDuration = avg(duration),
    p95Duration = percentile(duration, 95),
    requestCount = count()
  by name
| where p95Duration > 2000
| order by p95Duration desc

// Dependency performance breakdown
dependencies
| where timestamp > ago(1h)
| summarize
    avgDuration = avg(duration),
    p95Duration = percentile(duration, 95),
    failureRate = round(100.0 * countif(success == false) / count(), 2),
    callCount = count()
  by target, type
| order by p95Duration desc


// ===== DISTRIBUTED TRACING =====

// End-to-end trace for a specific operation
let traceId = "INSERT_OPERATION_ID_HERE";
union requests, dependencies, exceptions, traces
| where operation_Id == traceId
| project timestamp, itemType, name, duration, resultCode, message
| order by timestamp asc

// Service dependency map (which services call which)
dependencies
| where timestamp > ago(1h)
| summarize callCount = count(), avgDuration = avg(duration) by cloud_RoleName, target
| order by callCount desc


// ===== CUSTOM DIMENSIONS =====

// Parse JSON custom dimensions
traces
| where timestamp > ago(1h)
| extend parsed = todynamic(customDimensions)
| extend userId = tostring(parsed.UserId)
| extend orderId = tostring(parsed.OrderId)
| where isnotempty(orderId)
| project timestamp, message, userId, orderId

// mv-expand array properties
customEvents
| where timestamp > ago(24h)
| extend tags = todynamic(customDimensions).Tags
| where isnotempty(tags)
| mv-expand tag = tags
| summarize count() by tostring(tag)
| top 20 by count_


// ===== WORKBOOK QUERIES (with parameters) =====

// Request overview (use with TimeRange and Endpoint parameters)
// Replace {TimeRange:start}, {TimeRange:end}, {Endpoint} with actual values when running standalone
requests
| where timestamp > ago(24h)  // Replace with: between ({TimeRange:start} .. {TimeRange:end})
| summarize
    requests = count(),
    failures = countif(resultCode startswith "5"),
    avgDuration = round(avg(duration), 0),
    p95Duration = round(percentile(duration, 95), 0)
  by bin(timestamp, 1h)  // Replace with: bin(timestamp, {TimeRange:grain})
| render timechart


// ===== AVAILABILITY AND HEALTH =====

// Service health summary by role
requests
| where timestamp > ago(1h)
| summarize
    totalRequests = count(),
    errorRate = round(100.0 * countif(resultCode startswith "5") / count(), 2),
    avgDuration = round(avg(duration), 0)
  by cloud_RoleName
| extend status = case(
    errorRate > 5, "Critical",
    errorRate > 1, "Warning",
    "Healthy")
```

### Step 6.7: Commit Logs/Metrics/Analysis reshape

- [ ] Stage and commit all files in `07-observability/02-logs-metrics-analysis/`:
  ```
  git add 07-observability/02-logs-metrics-analysis/
  git commit -m "Reshape logs/metrics content for KQL and Workbooks focus (AI-200 chunk 4)"
  ```