# KQL Query Examples for Application Insights

## 1. Analyzing Request Performance

```kql
// Average response time by operation over the last 24 hours
requests
| where timestamp > ago(24h)
| summarize avgDuration = avg(duration),
            count = count(),
            p95Duration = percentile(duration, 95),
            p99Duration = percentile(duration, 99)
  by name
| order by avgDuration desc
```

```kql
// Response time trend over time (hourly buckets)
requests
| where timestamp > ago(7d)
| summarize avgDuration = avg(duration),
            requestCount = count()
  by bin(timestamp, 1h)
| render timechart
```

```kql
// Slowest requests in the last hour
requests
| where timestamp > ago(1h)
| order by duration desc
| take 20
| project timestamp, name, duration, resultCode, url,
          operation_Id, cloud_RoleName
```

```kql
// Request count and success rate by endpoint
requests
| where timestamp > ago(24h)
| summarize totalCount = count(),
            successCount = countif(success == true),
            failureCount = countif(success == false),
            successRate = round(100.0 * countif(success == true) / count(), 2)
  by name
| order by totalCount desc
```

```kql
// Server response time percentiles
requests
| where timestamp > ago(1h)
| summarize percentiles(duration, 50, 75, 90, 95, 99)
  by bin(timestamp, 5m)
| render timechart
```

---

## 2. Finding Failed Requests and Exceptions

```kql
// All failed requests (non-2xx status codes)
requests
| where timestamp > ago(24h)
| where success == false
| summarize failureCount = count() by resultCode, name
| order by failureCount desc
```

```kql
// HTTP 500 errors with details
requests
| where timestamp > ago(24h)
| where resultCode == "500"
| project timestamp, name, url, duration, operation_Id,
          customDimensions
| order by timestamp desc
```

```kql
// Top exceptions by type
exceptions
| where timestamp > ago(24h)
| summarize count() by type, outerMessage
| order by count_ desc
| take 20
```

```kql
// Exception details with stack trace
exceptions
| where timestamp > ago(1h)
| where type == "System.NullReferenceException"
| project timestamp, type, outerMessage, innermostMessage,
          details[0].parsedStack, operation_Id
| take 10
```

```kql
// Correlate failed requests with their exceptions
requests
| where timestamp > ago(24h)
| where success == false
| join kind=inner (
    exceptions
    | where timestamp > ago(24h)
  ) on operation_Id
| project timestamp, requestName = name,
          resultCode, exceptionType = type,
          exceptionMessage = outerMessage,
          operation_Id
| order by timestamp desc
```

```kql
// Exception rate trend
exceptions
| where timestamp > ago(7d)
| summarize exceptionCount = count() by bin(timestamp, 1h)
| render timechart
```

---

## 3. Dependency Analysis

```kql
// Slowest dependencies
dependencies
| where timestamp > ago(24h)
| summarize avgDuration = avg(duration),
            count = count(),
            failureRate = round(100.0 * countif(success == false) / count(), 2)
  by name, type, target
| order by avgDuration desc
```

```kql
// Failed dependency calls
dependencies
| where timestamp > ago(24h)
| where success == false
| summarize failCount = count() by name, type, target, resultCode
| order by failCount desc
```

```kql
// SQL query performance (SQL dependency type)
dependencies
| where timestamp > ago(24h)
| where type == "SQL"
| summarize avgDuration = avg(duration),
            maxDuration = max(duration),
            count = count()
  by name, data
| order by avgDuration desc
```

```kql
// HTTP dependency latency by target
dependencies
| where timestamp > ago(24h)
| where type == "HTTP"
| summarize avgDuration = avg(duration),
            p95 = percentile(duration, 95),
            calls = count(),
            failures = countif(success == false)
  by target
| order by calls desc
```

```kql
// End-to-end transaction trace (request + all dependencies)
let operationId = "abc123"; // Replace with actual operation_Id
union requests, dependencies, exceptions, traces
| where operation_Id == operationId
| order by timestamp asc
| project timestamp, itemType, name, duration, resultCode,
          success, message, type
```

---

## 4. Custom Event Queries

```kql
// Custom event counts
customEvents
| where timestamp > ago(24h)
| summarize count() by name
| order by count_ desc
```

```kql
// Custom event with properties
customEvents
| where timestamp > ago(24h)
| where name == "OrderCreated"
| extend orderId = tostring(customDimensions["OrderId"]),
         region = tostring(customDimensions["Region"]),
         orderTotal = todouble(customMeasurements["OrderTotal"])
| summarize totalOrders = count(),
            totalRevenue = sum(orderTotal),
            avgOrderValue = avg(orderTotal)
  by region
| order by totalRevenue desc
```

```kql
// Custom event trend over time
customEvents
| where timestamp > ago(7d)
| where name in ("OrderCreated", "OrderCancelled", "OrderRefunded")
| summarize count() by name, bin(timestamp, 1h)
| render timechart
```

```kql
// Funnel analysis: conversion from Browse to Purchase
let step1 = customEvents
    | where name == "ProductViewed"
    | distinct user_Id;
let step2 = customEvents
    | where name == "AddedToCart"
    | distinct user_Id;
let step3 = customEvents
    | where name == "OrderCreated"
    | distinct user_Id;
print step1_count = toscalar(step1 | count),
      step2_count = toscalar(step2 | count),
      step3_count = toscalar(step3 | count)
```

```kql
// Custom metrics analysis
customMetrics
| where timestamp > ago(24h)
| where name == "OrderProcessingTime"
| summarize avgValue = avg(value),
            maxValue = max(value),
            minValue = min(value),
            count = count()
  by bin(timestamp, 1h)
| render timechart
```

---

## 5. Availability Test Results

```kql
// Availability test results summary
availabilityResults
| where timestamp > ago(24h)
| summarize successCount = countif(success == 1),
            failureCount = countif(success == 0),
            availability = round(100.0 * countif(success == 1) / count(), 2)
  by name
```

```kql
// Availability by test location
availabilityResults
| where timestamp > ago(24h)
| summarize availability = round(100.0 * countif(success == 1) / count(), 2),
            avgDuration = avg(duration)
  by name, location
| order by availability asc
```

```kql
// Failed availability tests with details
availabilityResults
| where timestamp > ago(24h)
| where success == 0
| project timestamp, name, location, message, duration
| order by timestamp desc
```

---

## 6. Traces and Logging

```kql
// Recent trace messages by severity
traces
| where timestamp > ago(1h)
| summarize count() by severityLevel
```

```kql
// Search for specific trace messages
traces
| where timestamp > ago(24h)
| where message contains "payment" or message contains "error"
| project timestamp, message, severityLevel,
          operation_Id, cloud_RoleName
| order by timestamp desc
| take 50
```

```kql
// Correlate traces for a specific operation
traces
| where timestamp > ago(1h)
| where operation_Id == "specific-operation-id"
| order by timestamp asc
| project timestamp, message, severityLevel,
          customDimensions
```

---

## 7. Creating Alerts from Log Queries

These queries are designed to be used as the basis for log-based alert rules in Azure Monitor.

```kql
// Alert: Error rate exceeds threshold
// Use as a log alert query with threshold > 10
requests
| where timestamp > ago(5m)
| where success == false
| summarize failedCount = count()
```

```kql
// Alert: Response time degradation
// Trigger when p95 response time exceeds 3 seconds
requests
| where timestamp > ago(5m)
| summarize p95 = percentile(duration, 95)
| where p95 > 3000
```

```kql
// Alert: Exception spike detection
// Count of exceptions in the last 15 minutes
exceptions
| where timestamp > ago(15m)
| summarize exceptionCount = count() by type
| where exceptionCount > 50
```

```kql
// Alert: Dependency failure rate
// Trigger when any dependency has > 10% failure rate
dependencies
| where timestamp > ago(10m)
| summarize total = count(),
            failures = countif(success == false)
  by name
| extend failureRate = 100.0 * failures / total
| where failureRate > 10 and total > 10
```

```kql
// Alert: No availability test results (test stopped running)
availabilityResults
| where timestamp > ago(30m)
| where name == "MyAppTest"
| summarize resultCount = count()
| where resultCount == 0
```

---

## 8. Application Map Related Queries

```kql
// Cloud role names and request counts (what shows on Application Map)
requests
| where timestamp > ago(24h)
| summarize requestCount = count(),
            avgDuration = avg(duration),
            failureRate = round(100.0 * countif(success == false) / count(), 2)
  by cloud_RoleName
| order by requestCount desc
```

```kql
// Inter-service communication patterns
dependencies
| where timestamp > ago(24h)
| summarize callCount = count(),
            avgDuration = avg(duration),
            failureRate = round(100.0 * countif(success == false) / count(), 2)
  by cloud_RoleName, target, type
| order by callCount desc
```

---

## Quick Reference: Key KQL Operators for AZ-204

| Operator | Purpose | Example |
|----------|---------|---------|
| `where` | Filter rows | `where success == false` |
| `summarize` | Aggregate | `summarize count() by name` |
| `project` | Select columns | `project timestamp, name` |
| `extend` | Add calculated column | `extend ms = duration/1000` |
| `order by` | Sort | `order by duration desc` |
| `take` / `limit` | Top N rows | `take 10` |
| `join` | Combine tables | `join kind=inner (T2) on key` |
| `union` | Stack tables | `union requests, dependencies` |
| `render` | Visualize | `render timechart` |
| `bin()` | Time bucketing | `bin(timestamp, 1h)` |
| `ago()` | Relative time | `ago(24h)` |
| `count()` | Count rows | `summarize count()` |
| `countif()` | Conditional count | `countif(success == false)` |
| `percentile()` | Percentile calc | `percentile(duration, 95)` |
| `todynamic()` | Parse JSON | `todynamic(customDimensions)` |
| `tostring()` | Convert to string | `tostring(customDimensions["key"])` |
