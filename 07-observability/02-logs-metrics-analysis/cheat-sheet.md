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
