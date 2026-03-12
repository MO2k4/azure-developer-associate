# Application Insights - Comprehensive Study Notes

## 1. Azure Monitor Overview

Azure Monitor is the unified monitoring platform for Azure. It collects, analyzes, and acts on telemetry from cloud and on-premises environments.

### Core Pillars

- **Metrics**: Numerical values collected at regular intervals. Stored in a time-series database. Near real-time, lightweight. Examples: CPU percentage, request count, response time.
- **Logs**: Event data stored in Log Analytics workspaces. Queried using Kusto Query Language (KQL). Richer and more flexible than metrics but with higher latency.
- **Alerts**: Automated notifications or actions triggered when conditions are met in metrics or logs.
- **Workbooks**: Interactive reports combining text, queries, metrics, and parameters into rich visual reports.

### Data Sources

Azure Monitor collects data from:
- Application code (via Application Insights)
- Operating system (guest OS metrics/logs)
- Azure resources (platform metrics/logs)
- Azure subscriptions (activity log)
- Azure tenant (Azure AD logs)
- Custom sources (REST API, agents)

---

## 2. Application Insights

Application Insights is an extensible Application Performance Management (APM) service within Azure Monitor. It is designed for developers to monitor live applications, detect performance anomalies, diagnose issues, and understand user behavior.

### Workspace-Based Resources

- **All new Application Insights resources are workspace-based** -- they store data in a Log Analytics workspace.
- Classic (non-workspace) resources are deprecated.
- Benefits: unified log queries across multiple resources, cross-workspace queries, longer data retention options, customer-managed keys.

### Connection Strings (Replacing Instrumentation Keys)

- **Connection strings are the recommended way** to connect to Application Insights.
- They contain the ingestion endpoint and instrumentation key in a single string.
- Format: `InstrumentationKey=<key>;IngestionEndpoint=https://<region>.in.applicationinsights.azure.com/;LiveEndpoint=https://<region>.livediagnostics.monitor.azure.com/`
- Instrumentation keys alone are **deprecated** -- always use connection strings.
- Connection strings support regional endpoints, reducing cross-region data transfer.

**Exam tip**: If a question asks how to connect an application to Application Insights, the answer is "connection string," not "instrumentation key."

---

## 3. Instrumentation Approaches

### Auto-Instrumentation (Codeless / Agent-Based)

- No code changes required.
- Enable via Azure portal, ARM templates, or agents.
- Supported platforms: Azure App Service (.NET, Java, Node.js, Python), Azure VMs, Azure Functions, AKS.
- Collects standard telemetry automatically: requests, dependencies, exceptions, performance counters.
- **Preferred approach** when available -- simplest to enable.

### SDK-Based Instrumentation

- Requires adding the Application Insights SDK NuGet packages and code to your application.
- Provides full control: custom telemetry, telemetry initializers, telemetry processors, custom sampling.
- Required for: custom events, custom metrics, advanced filtering, custom properties on telemetry.
- Key packages:
  - `Microsoft.ApplicationInsights.AspNetCore` (ASP.NET Core)
  - `Microsoft.ApplicationInsights` (core SDK)
  - `Azure.Monitor.OpenTelemetry.AspNetCore` (OpenTelemetry-based, newer approach)

### When to Use Each

| Scenario | Approach |
|----------|----------|
| Quick monitoring with no code changes | Auto-instrumentation |
| Custom events and metrics | SDK-based |
| Custom telemetry processing | SDK-based |
| Azure App Service with standard telemetry needs | Auto-instrumentation |
| Full control over what is collected | SDK-based |
| OpenTelemetry standardization | SDK (OpenTelemetry distro) |

---

## 4. Telemetry Types

### Standard Telemetry

| Type | Description | KQL Table |
|------|-------------|-----------|
| **Requests** | Incoming HTTP requests to your app | `requests` |
| **Dependencies** | Outgoing calls (HTTP, SQL, Azure Storage, etc.) | `dependencies` |
| **Exceptions** | Unhandled and tracked exceptions | `exceptions` |
| **Traces** | Diagnostic log messages (ILogger, TrackTrace) | `traces` |
| **Page Views** | Browser-side page load telemetry | `pageViews` |
| **Custom Events** | User actions or business events you define | `customEvents` |
| **Custom Metrics** | Application-specific measurements | `customMetrics` |
| **Performance Counters** | CPU, memory, GC, thread counts | `performanceCounters` |
| **Availability** | Results from availability (ping) tests | `availabilityResults` |

### Telemetry Properties

Every telemetry item can carry:
- **Standard properties**: timestamp, operation ID, session ID, user ID, cloud role name, etc.
- **Custom properties**: key-value string pairs added via `TelemetryClient` or telemetry initializers.
- **Custom measurements**: key-value numeric pairs (on events and requests).

---

## 5. Application Map

- Automatically discovers the topology of your distributed application.
- Shows all components (services, databases, external dependencies) and the calls between them.
- Displays health indicators: request rates, failure rates, average response times.
- Helps identify performance bottlenecks and failure hotspots.
- Components are identified by the **cloud role name** property -- ensure each microservice sets a unique cloud role name.
- Accessible from the Application Insights resource in the Azure portal.

---

## 6. Live Metrics

- Real-time telemetry stream with approximately 1-second latency.
- Shows: incoming request rate, request duration, request failure rate, dependency call rate, dependency failure rate, exceptions.
- Includes server health metrics: CPU, memory, GC.
- Supports filtering to focus on specific operations or instances.
- Does **not** count against billing -- live metrics data is not stored or sampled.
- Useful for live deployments, incident response, and validating that instrumentation works.

---

## 7. Availability Tests

Availability tests proactively monitor your application's availability and responsiveness from multiple geographic locations.

### Test Types

| Type | Description | Status |
|------|-------------|--------|
| **URL Ping Test** | Simple HTTP request to a URL. Validates status code and optionally response body. | Available |
| **Standard Test** | Similar to URL ping but supports SSL certificate validation, proactive lifetime check, HEAD requests, custom headers, and custom data with POST requests. | Available (recommended) |
| **Custom TrackAvailability** | Code-based test using `TelemetryClient.TrackAvailability()`. For complex scenarios (multi-step, authenticated). | Available |
| **Multi-Step Web Test** | Recording of a sequence of web requests. | **Deprecated** (use TrackAvailability instead) |

### Key Configuration Options

- **Test frequency**: 5, 10, or 15 minutes.
- **Test locations**: Select from Azure datacenter locations worldwide (minimum 5 recommended).
- **Success criteria**: HTTP status code, response time threshold, content match.
- **Alerts**: Automatically triggered when test failures exceed a threshold.

### Exam Tips for Availability Tests

- Standard test is the **recommended** type for new tests.
- Multi-step web tests are **deprecated** -- if a question mentions complex multi-step scenarios, the answer is `TrackAvailability()`.
- Availability tests run from Azure infrastructure, not from your application.
- Results appear in the `availabilityResults` table in Log Analytics.

---

## 8. Alerts

### Alert Types

| Type | Trigger Source | Use Case |
|------|---------------|----------|
| **Metric Alerts** | Metric values crossing a threshold | CPU > 80%, response time > 2s |
| **Log Alerts** | KQL query results | Error count > 10 in 5 minutes |
| **Activity Log Alerts** | Azure resource lifecycle events | VM deallocated, deployment failed |
| **Smart Detection** | ML-based anomaly detection | Automatic, no configuration needed |

### Alert Rule Components

1. **Target resource**: The resource to monitor.
2. **Condition/Signal**: Metric, log query, or activity log event.
3. **Actions**: What happens when alert fires (Action Group): email, SMS, webhook, Azure Function, Logic App, ITSM.
4. **Alert rule details**: Name, severity (0-4), description, auto-resolve.

### Smart Detection

- Automatically detects performance anomalies and failure patterns.
- No configuration required -- enabled by default.
- Detects: slow response times, slow page loads, degradation in dependency response, increase in exception rates, memory leaks.
- Sends email notifications to subscription owners/contributors.

---

## 9. Log Analytics and KQL Basics

### Key Tables for Application Insights

| Table | Content |
|-------|---------|
| `requests` | Incoming HTTP requests |
| `dependencies` | Outgoing dependency calls |
| `exceptions` | Exception telemetry |
| `traces` | Log/trace messages |
| `customEvents` | Custom events |
| `customMetrics` | Custom metrics |
| `pageViews` | Browser page views |
| `availabilityResults` | Availability test results |
| `performanceCounters` | Performance counter data |
| `browserTimings` | Browser-side performance |

### Essential KQL Operators

```kql
// where - filter rows
requests | where resultCode == "500"

// summarize - aggregate data
requests | summarize count() by bin(timestamp, 1h)

// project - select/rename columns
requests | project timestamp, name, duration, resultCode

// order by / sort by - sort results
requests | order by duration desc

// take / limit - return N rows
requests | take 10

// extend - add calculated columns
requests | extend durationSeconds = duration / 1000

// join - combine tables
requests
| join kind=inner (exceptions) on operation_Id

// render - visualize results
requests
| summarize count() by bin(timestamp, 1h)
| render timechart
```

### Common KQL Functions

- `ago(1h)` -- relative time (1 hour ago)
- `bin(timestamp, 5m)` -- bucket time into intervals
- `count()`, `sum()`, `avg()`, `min()`, `max()`, `percentile()` -- aggregations
- `strcat()` -- string concatenation
- `contains`, `has`, `startswith` -- string matching
- `todynamic()` -- parse JSON strings
- `tostring()`, `toint()`, `todouble()` -- type conversions

---

## 10. Distributed Tracing

### Concepts

- Distributed tracing tracks a single user request as it flows through multiple services/components.
- Each operation gets a unique **operation ID** (also called trace ID) that correlates all telemetry items for that request.
- **Parent ID** links child operations to their parent (e.g., an outgoing dependency call linked to the incoming request).

### W3C TraceContext

- W3C TraceContext is the **standard** for distributed tracing correlation.
- Application Insights uses W3C TraceContext by default.
- HTTP headers:
  - `traceparent`: Contains trace ID, span ID, and trace flags.
  - `tracestate`: Vendor-specific trace data.
- Format of `traceparent`: `00-<trace-id>-<parent-id>-<trace-flags>` (e.g., `00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01`)

### Correlation in Application Insights

- `operation_Id` = trace ID (shared across all telemetry in one distributed operation)
- `operation_ParentId` = parent span ID
- `id` = current span ID
- Application Map uses these IDs to build the topology view.

---

## 11. Sampling

Sampling reduces telemetry volume and cost while preserving statistically accurate analysis. Three types:

### Adaptive Sampling (Default for ASP.NET / ASP.NET Core)

- Automatically adjusts the volume of telemetry sent from your app.
- Targets a configurable maximum rate (default: 5 items/second per server).
- Adapts up and down based on traffic volume.
- Preserves diagnostic accuracy by keeping related items together (e.g., request + its exceptions).
- **Enabled by default** in ASP.NET Core SDK.

### Fixed-Rate Sampling

- You set a fixed percentage (e.g., 20% means 1 in 5 items are sent).
- Configured in code or configuration.
- Both client and server use the same rate for coordinated sampling.
- Useful when you want predictable telemetry volume.

### Ingestion Sampling

- Applied at the Application Insights service endpoint (server-side).
- Configured in the Azure portal.
- Reduces stored data without changing what the SDK sends.
- Useful when you cannot modify the application but need to reduce costs.
- Applied **after** the data arrives at the ingestion endpoint.

### Sampling Comparison

| Feature | Adaptive | Fixed-Rate | Ingestion |
|---------|----------|------------|-----------|
| Where applied | SDK (client) | SDK (client) | Service (server) |
| Configuration | Automatic | Manual percentage | Portal setting |
| Predictability | Variable | Predictable | Predictable |
| Network savings | Yes | Yes | No |
| Default in ASP.NET Core | Yes | No | No |
| Coordinated client-server | No | Yes | No |

**Exam tip**: Know that adaptive sampling is the default and that ingestion sampling does NOT reduce network traffic (data is still sent, just discarded at ingestion).

---

## 12. Profiler and Snapshot Debugger

### Application Insights Profiler

- Captures performance traces for your live application.
- Shows exact code paths (hot path) and time spent in each method.
- Helps diagnose slow requests by showing method-level timing.
- Supported on: Azure App Service, Azure VMs, Azure Cloud Services, Azure Service Fabric.
- Low overhead -- designed for production use.
- Requires: Application Insights SDK and Profiler agent enabled.

### Snapshot Debugger

- Automatically collects debug snapshots when exceptions occur in production.
- Captures local variables, call stack, and parameter values at the point of the exception.
- No need to reproduce the issue -- snapshots are collected automatically.
- Supported on: .NET and .NET Core apps on Azure App Service, VMs, AKS.
- View snapshots in the Azure portal (Failures blade > select exception > Open Debug Snapshot).

---

## 13. Usage Analytics

Application Insights provides built-in usage analysis tools:

| Tool | Purpose |
|------|---------|
| **Users** | How many people use your app and its features |
| **Sessions** | How many sessions of user activity include specific pages/features |
| **Events** | How often specific pages and features are used |
| **Funnels** | Track user progression through a multi-step process (conversion rates) |
| **Cohorts** | Define reusable sets of users, sessions, events, or operations |
| **Retention** | How many users return to your app over time |
| **User Flows** | Visualize how users navigate between pages and features |
| **Impact** | How load times and other properties influence conversion rates |

---

## 14. Continuous Export and Data Retention

### Data Retention

- Default retention: **90 days**.
- Configurable up to **730 days (2 years)** in workspace-based resources (via the Log Analytics workspace retention setting).
- Retention beyond 90 days incurs additional costs.
- Different tables can have different retention periods.

### Continuous Export (Deprecated)

- Classic continuous export is **deprecated** for workspace-based resources.
- Replacement: **Diagnostic Settings** to export to:
  - Azure Storage accounts
  - Azure Event Hubs
  - Log Analytics workspace (if not already workspace-based)
- Data export from Log Analytics workspace (preview) for streaming to Event Hubs or Storage.

---

## 15. OpenTelemetry Integration with Azure Monitor

### Overview

- **OpenTelemetry** is an open-source, vendor-neutral observability framework.
- Azure Monitor provides an **OpenTelemetry distro** (distribution) that simplifies setup.
- Package: `Azure.Monitor.OpenTelemetry.AspNetCore` (for ASP.NET Core).
- This is the **recommended approach for new projects** going forward.

### Key Concepts

- **Traces** (distributed tracing) map to Application Insights requests/dependencies.
- **Metrics** map to Application Insights custom metrics.
- **Logs** map to Application Insights traces.
- The Azure Monitor exporter sends OpenTelemetry data to Application Insights.

### Setup with OpenTelemetry Distro

```csharp
// In Program.cs
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenTelemetry().UseAzureMonitor();
var app = builder.Build();
```

### Benefits

- Vendor-neutral instrumentation code.
- Rich ecosystem of community instrumentation libraries.
- Future-proof: OpenTelemetry is becoming the industry standard.
- Still sends data to Application Insights, so all portal features work.

**Exam tip**: Know that `Azure.Monitor.OpenTelemetry.AspNetCore` is the recommended package for new ASP.NET Core projects and that it replaces the classic `Microsoft.ApplicationInsights.AspNetCore` SDK.
