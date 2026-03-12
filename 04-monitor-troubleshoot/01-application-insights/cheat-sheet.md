# Application Insights - Cheat Sheet

## Telemetry Types Summary

| Telemetry Type | TelemetryClient Method | KQL Table | Description |
|---------------|----------------------|-----------|-------------|
| Request | (auto-collected) | `requests` | Incoming HTTP requests |
| Dependency | `TrackDependency()` | `dependencies` | Outgoing calls (HTTP, SQL, etc.) |
| Exception | `TrackException()` | `exceptions` | Handled and unhandled exceptions |
| Trace | `TrackTrace()` | `traces` | Diagnostic log messages |
| Page View | `TrackPageView()` | `pageViews` | Browser page loads |
| Custom Event | `TrackEvent()` | `customEvents` | Business events you define |
| Custom Metric | `TrackMetric()` | `customMetrics` | Numeric measurements |
| Availability | `TrackAvailability()` | `availabilityResults` | Availability test results |

---

## Key KQL Operators and Functions

### Essential Operators

| Operator | Purpose | Example |
|----------|---------|---------|
| `where` | Filter rows | `requests \| where success == false` |
| `summarize` | Aggregate | `summarize count() by name` |
| `project` | Select columns | `project timestamp, name, duration` |
| `extend` | Add column | `extend durationSec = duration / 1000` |
| `order by` | Sort | `order by duration desc` |
| `take` | Limit rows | `take 10` |
| `join` | Combine tables | `join kind=inner (T2) on key` |
| `union` | Stack tables | `union requests, dependencies` |
| `render` | Visualize | `render timechart` |
| `let` | Define variable | `let threshold = 1000;` |

### Essential Functions

| Function | Purpose | Example |
|----------|---------|---------|
| `ago()` | Relative time | `ago(24h)`, `ago(7d)` |
| `bin()` | Time bucketing | `bin(timestamp, 1h)` |
| `count()` | Count rows | `summarize count()` |
| `countif()` | Conditional count | `countif(success == false)` |
| `avg()` | Average | `avg(duration)` |
| `percentile()` | Percentile | `percentile(duration, 95)` |
| `sum()` | Sum | `sum(itemCount)` |
| `tostring()` | Type conversion | `tostring(customDimensions["key"])` |
| `todynamic()` | Parse JSON | `todynamic(customDimensions)` |
| `strcat()` | String concat | `strcat(name, " - ", resultCode)` |
| `contains` | String search | `where name contains "order"` |
| `round()` | Round number | `round(avg(duration), 2)` |

---

## Availability Test Types

| Type | Use Case | Configuration | Status |
|------|----------|---------------|--------|
| **URL Ping** | Simple endpoint check | Portal / CLI | Available |
| **Standard** | HTTP checks with SSL validation, headers, POST support | Portal / CLI | Available (recommended) |
| **Custom TrackAvailability** | Complex multi-step, authenticated flows | Code (Azure Function) | Available |
| **Multi-Step Web Test** | Recorded multi-step sequences | Visual Studio | **Deprecated** |

Key points:
- Standard test is the **default recommendation** for new tests.
- Multi-step is **deprecated** -- replace with `TrackAvailability()`.
- Minimum **5 test locations** recommended.
- Frequency options: **5, 10, or 15 minutes**.

---

## Alert Types

| Alert Type | Trigger | Data Source | Use Case |
|-----------|---------|-------------|----------|
| **Metric Alert** | Metric crosses threshold | Platform/custom metrics | CPU > 80%, response time > 2s |
| **Log Alert** | KQL query returns results | Log Analytics / App Insights logs | Custom conditions, complex logic |
| **Activity Log Alert** | Azure management event | Activity log | Resource deleted, deployment failed |
| **Smart Detection** | ML anomaly detection | App Insights (automatic) | No config needed, auto-enabled |

### Alert Rule Components
- **Scope**: Target resource(s)
- **Condition**: Signal + threshold/query
- **Action Group**: Email, SMS, webhook, Azure Function, Logic App
- **Severity**: 0 (Critical) to 4 (Verbose)

---

## Sampling Types

| Type | Where | Config | Network Savings | Default | Best For |
|------|-------|--------|----------------|---------|----------|
| **Adaptive** | SDK (client) | Automatic target rate | Yes | Yes (ASP.NET Core) | Most scenarios |
| **Fixed-Rate** | SDK (client) | Set percentage (e.g., 25%) | Yes | No | Predictable volume |
| **Ingestion** | Service (server) | Portal setting | **No** | No | Can't modify app code |

Key points:
- Adaptive is **enabled by default** in ASP.NET Core.
- You can **exclude types** from sampling: `excludedTypes: "Exception;Event"`.
- Ingestion sampling does **NOT** reduce network traffic.
- Sampling preserves statistical accuracy -- related items stay together.

---

## Instrumentation Approaches

| Approach | Code Changes | Control Level | Best For |
|----------|-------------|---------------|---------|
| **Auto-instrumentation** | None | Standard telemetry only | Quick setup, App Service |
| **Classic SDK** (`Microsoft.ApplicationInsights.AspNetCore`) | Add NuGet + config | Full (custom telemetry, processors, initializers) | Existing projects |
| **OpenTelemetry Distro** (`Azure.Monitor.OpenTelemetry.AspNetCore`) | Add NuGet + config | Full + vendor-neutral | **New projects (recommended)** |

---

## Key Connection Points

| Concept | Key Property / Header |
|---------|----------------------|
| Connect to App Insights | **Connection string** (not instrumentation key) |
| Application Map identity | `cloud_RoleName` (set via telemetry initializer) |
| Distributed trace correlation | `operation_Id` (= W3C trace ID) |
| Parent-child linking | `operation_ParentId` |
| W3C header | `traceparent` header |
| Data storage | Log Analytics workspace (workspace-based) |

---

## Important Interfaces

| Interface | Purpose | Example Use |
|-----------|---------|-------------|
| `ITelemetryInitializer` | **Modify/enrich** all telemetry items | Add cloud role name, custom properties |
| `ITelemetryProcessor` | **Filter/drop** telemetry items | Exclude health checks, custom sampling |
| `ISupportProperties` | Access custom properties on telemetry | `telemetry.Properties["key"] = "value"` |

Key difference: **Initializers** enrich data, **Processors** filter data.

---

## Data Retention

| Setting | Default | Maximum |
|---------|---------|---------|
| Application Insights (workspace-based) | 90 days | 730 days (2 years) |
| Retention setting location | Log Analytics workspace | -- |
| Cost | Free up to 90 days | Additional cost beyond 90 days |

---

## Exam Gotchas

1. **Connection string vs instrumentation key**: Always use **connection string**. Instrumentation keys are deprecated.

2. **Multi-step web tests**: They are **deprecated**. The answer for complex availability tests is `TrackAvailability()`.

3. **Ingestion sampling does NOT save network bandwidth**: Data is still sent to Azure; it is just discarded at ingestion. Only adaptive and fixed-rate sampling reduce network traffic.

4. **Telemetry initializer vs processor**: Initializers **add/modify** properties. Processors **filter/drop** items. Know which to use for each scenario.

5. **Adaptive sampling is the default**: It is enabled by default in ASP.NET Core. You do not need to configure it unless you want to customize it.

6. **Flush in short-lived processes**: Always call `TelemetryClient.Flush()` in Azure Functions, console apps, and other short-lived processes. Add a brief delay after flushing.

7. **Cloud role name**: Must be set for each service/component to appear correctly on Application Map. Use a telemetry initializer.

8. **Workspace-based resources**: All new Application Insights resources are workspace-based. Classic resources are deprecated. Retention is set on the Log Analytics workspace.

9. **Live Metrics are free**: Live Metrics data is not stored and does not count toward billing.

10. **OpenTelemetry distro is the new recommended SDK**: `Azure.Monitor.OpenTelemetry.AspNetCore` replaces `Microsoft.ApplicationInsights.AspNetCore` for new projects.

11. **Smart Detection is automatic**: It is enabled by default and requires no configuration. It uses ML to detect anomalies.

12. **KQL table names**: Know the mapping -- `requests`, `dependencies`, `exceptions`, `traces`, `customEvents`, `customMetrics`, `availabilityResults`, `pageViews`.

13. **Availability test locations**: Microsoft recommends a minimum of **5** test locations.

14. **W3C TraceContext**: Application Insights uses W3C TraceContext by default for distributed tracing correlation. The `traceparent` header carries the trace ID.

15. **GetMetric() for high-volume metrics**: Use `TelemetryClient.GetMetric()` for pre-aggregated metrics instead of `TrackMetric()` for high-volume scenarios to reduce telemetry volume and cost.
