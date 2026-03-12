# Practice Questions - Application Insights (AZ-204)

## Question 1: Connection Configuration

You are developing an ASP.NET Core web application that needs to send telemetry to Application Insights. Which of the following is the **recommended** way to configure the connection?

A. Set the `InstrumentationKey` property in `appsettings.json`
B. Set the `ConnectionString` property in the `ApplicationInsights` section of `appsettings.json`
C. Set the `APPINSIGHTS_INSTRUMENTATIONKEY` environment variable
D. Hard-code the instrumentation key in `Program.cs`

**Answer: B**

The connection string is the recommended approach, replacing the deprecated instrumentation key. Connection strings include the ingestion endpoint, which enables regional ingestion and avoids cross-region data transfer. The recommended configuration key is `ApplicationInsights:ConnectionString` in `appsettings.json` or the `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable.

---

## Question 2: Auto-Instrumentation vs SDK

Your team has an existing Java application running on Azure App Service. They want to monitor the application with Application Insights without modifying any code. What should they do?

A. Add the Application Insights SDK NuGet package to the project
B. Enable Application Insights auto-instrumentation in the Azure portal for the App Service
C. Install the Application Insights agent on the virtual machine
D. Add OpenTelemetry dependencies to the application's `pom.xml`

**Answer: B**

Auto-instrumentation (codeless monitoring) is available for Azure App Service for Java, .NET, Node.js, and Python. It can be enabled directly in the Azure portal without any code changes. It automatically collects standard telemetry such as requests, dependencies, and exceptions.

---

## Question 3: Custom Telemetry

You need to track a custom business event every time a user completes a purchase, including the purchase amount and product category. Which `TelemetryClient` method should you use?

A. `TrackMetric("Purchase", amount)`
B. `TrackTrace("Purchase completed")`
C. `TrackEvent("PurchaseCompleted", properties, metrics)`
D. `TrackDependency("Purchase", ...)`

**Answer: C**

`TrackEvent` is the correct method for tracking custom business events. It supports both custom properties (string key-value pairs like product category) and custom measurements (numeric values like purchase amount). `TrackMetric` is for standalone numeric values without the context of a business event. `TrackTrace` is for diagnostic log messages. `TrackDependency` is for tracking outgoing calls to external services.

---

## Question 4: Availability Tests

Your company requires monitoring of a multi-step business process that involves authentication, searching for a product, and completing a checkout. The deprecated multi-step web test feature was previously used. What is the recommended replacement?

A. Create multiple URL ping tests, one for each step
B. Use standard availability tests with custom headers
C. Write a custom test using `TrackAvailability()` hosted in an Azure Function
D. Use Application Insights Smart Detection

**Answer: C**

Multi-step web tests are deprecated. The recommended replacement for complex, multi-step availability testing is to write custom code that performs the test steps and reports results using `TelemetryClient.TrackAvailability()`. This is commonly hosted in an Azure Function with a Timer trigger. This approach supports authentication, multi-step flows, custom validation logic, and any scenario that the simple URL ping or standard tests cannot cover.

---

## Question 5: KQL Query

You need to find the top 10 slowest API endpoints in the last 24 hours, showing the average response time and request count. Which KQL query is correct?

A.
```kql
requests | where timestamp > ago(24h) | order by duration desc | take 10
```

B.
```kql
requests | where timestamp > ago(24h) | summarize avg(duration), count() by name | order by avg_duration desc | take 10
```

C.
```kql
dependencies | where timestamp > ago(24h) | summarize avg(duration), count() by name | order by avg_duration desc | take 10
```

D.
```kql
traces | where timestamp > ago(24h) | summarize count() by name | order by count_ desc | take 10
```

**Answer: B**

The `requests` table contains incoming HTTP request data. To find the slowest endpoints, you need to aggregate by endpoint `name`, calculate the average `duration`, and sort descending. Option A shows individual requests rather than aggregated endpoints. Option C queries `dependencies` (outgoing calls), not incoming requests. Option D queries `traces`, which are log messages.

---

## Question 6: Telemetry Initializers

You need to add the application version and environment name to every telemetry item sent to Application Insights. What should you implement?

A. A custom `ITelemetryProcessor`
B. A custom `ITelemetryInitializer`
C. A custom `ITelemetryModule`
D. Override the `TelemetryClient` class

**Answer: B**

`ITelemetryInitializer` is the correct interface for adding or modifying properties on all telemetry items. Initializers run on every telemetry item before it is sent. `ITelemetryProcessor` is used for filtering or sampling telemetry (deciding whether to send or drop items). `ITelemetryModule` is for collecting specific types of telemetry. You cannot override `TelemetryClient`.

---

## Question 7: Sampling

Your Application Insights resource is receiving too much telemetry, increasing costs. You want to reduce the volume while ensuring that exceptions are never dropped. Which sampling approach should you configure?

A. Ingestion sampling set to 50% in the Azure portal
B. Adaptive sampling with exceptions excluded from sampling
C. Fixed-rate sampling at 25%
D. Disable telemetry collection for all non-exception types

**Answer: B**

Adaptive sampling can be configured to exclude specific telemetry types from sampling. By setting `excludedTypes: "Exception"`, exceptions will never be sampled (all exceptions are always sent), while other telemetry types are subject to adaptive sampling. Ingestion sampling (A) cannot selectively exclude types. Fixed-rate sampling (C) alone does not exclude exceptions. Option D would lose valuable monitoring data.

Configuration example:
```csharp
builder.Services.Configure<TelemetryConfiguration>(config =>
{
    var chainBuilder = config.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
    chainBuilder.UseAdaptiveSampling(
        maxTelemetryItemsPerSecond: 5,
        excludedTypes: "Exception");
    chainBuilder.Build();
});
```

---

## Question 8: Distributed Tracing

In a microservices architecture, you notice that requests spanning multiple services are not being correlated in Application Insights. What should you verify?

A. All services are using the same instrumentation key
B. All services are using W3C TraceContext headers and the `operation_Id` is propagated
C. All services are in the same Azure region
D. All services are using the same Log Analytics workspace

**Answer: B**

Distributed tracing relies on correlation headers being propagated between services. Application Insights uses the W3C TraceContext standard, which propagates the `traceparent` header containing the trace ID. The trace ID becomes the `operation_Id` in Application Insights, correlating all telemetry across services. While using the same workspace (D) helps with querying, it is not required for correlation. The same instrumentation key (A) is not required -- services can use different Application Insights resources as long as correlation headers are propagated.

---

## Question 9: Alert Types

You need to create an alert that triggers when the number of HTTP 500 errors exceeds 20 in a 15-minute window. The alert should use a KQL query against Application Insights data. Which alert type should you create?

A. Metric alert
B. Log alert
C. Activity log alert
D. Smart detection alert

**Answer: B**

Log alerts are based on KQL queries run against Log Analytics / Application Insights data. They are the correct choice when you need custom query logic such as filtering by specific status codes and counting results over a time window. Metric alerts (A) work on pre-defined metrics, not custom KQL queries. Activity log alerts (C) trigger on Azure resource management events, not application telemetry. Smart detection (D) is automatic and cannot be customized with specific thresholds.

---

## Question 10: Application Map

Your Application Map shows a component labeled "Unknown" making calls to your database. What should you do to properly identify this component?

A. Set the `InstrumentationKey` property on all telemetry items
B. Configure the `cloud_RoleName` property using a telemetry initializer
C. Enable auto-instrumentation on the database
D. Add a dependency tracking module

**Answer: B**

Application Map identifies components by the `cloud_RoleName` property. When this is not set, the component appears as "Unknown." The correct fix is to create a telemetry initializer that sets `telemetry.Context.Cloud.RoleName` to a meaningful name for each service/component.

---

## Question 11: Telemetry Processors

You notice that health check endpoint requests (`/health`) are generating a large volume of telemetry in Application Insights. You want to exclude these requests from being sent. What should you implement?

A. A telemetry initializer that sets the health check URL
B. A telemetry processor that filters out requests to `/health`
C. A KQL query that excludes health checks
D. Disable the health check endpoint

**Answer: B**

`ITelemetryProcessor` is the correct mechanism for filtering (dropping) telemetry items before they are sent. By implementing a processor that checks if the request URL matches `/health` and not calling `_next.Process(item)`, those items are discarded. A telemetry initializer (A) cannot drop items, only modify them. A KQL query (C) would filter at query time but the data would still be ingested and billed. Disabling the health check (D) would remove an important operational feature.

---

## Question 12: Live Metrics

Which of the following statements about Application Insights Live Metrics is TRUE?

A. Live Metrics data is stored and available for historical queries
B. Live Metrics incurs additional charges based on data volume
C. Live Metrics shows real-time data with approximately 1-second latency and does not incur data charges
D. Live Metrics requires the Application Insights SDK and cannot work with auto-instrumentation

**Answer: C**

Live Metrics provides a real-time view of application telemetry with approximately 1-second latency. The data shown in Live Metrics is **not** stored (it is streaming-only) and does **not** count against billing. Live Metrics works with both SDK-based instrumentation and auto-instrumentation.

---

## Question 13: Data Retention

Your organization requires that Application Insights data be retained for 1 year. Your Application Insights resource is workspace-based. How should you configure this?

A. Set the retention period in the Application Insights resource settings to 365 days
B. Set the retention period in the underlying Log Analytics workspace to 365 days
C. Configure continuous export to Azure Blob Storage with a 365-day retention policy
D. This is not possible; the maximum retention is 90 days

**Answer: B**

For workspace-based Application Insights resources, data retention is configured at the Log Analytics workspace level. The default is 90 days, but it can be extended up to 730 days (2 years). Retention beyond 90 days incurs additional costs. The setting is found on the Log Analytics workspace, not on the Application Insights resource itself.

---

## Question 14: OpenTelemetry

You are starting a new ASP.NET Core project and want to use the recommended approach for Application Insights instrumentation. Which NuGet package should you use?

A. `Microsoft.ApplicationInsights`
B. `Microsoft.ApplicationInsights.AspNetCore`
C. `Azure.Monitor.OpenTelemetry.AspNetCore`
D. `OpenTelemetry.Exporter.AzureMonitor`

**Answer: C**

`Azure.Monitor.OpenTelemetry.AspNetCore` is the Azure Monitor OpenTelemetry distro and is the **recommended** package for new ASP.NET Core projects. It provides vendor-neutral OpenTelemetry instrumentation with Azure Monitor as the backend. It replaces the classic `Microsoft.ApplicationInsights.AspNetCore` SDK. The setup is: `builder.Services.AddOpenTelemetry().UseAzureMonitor();`

---

## Question 15: Flushing Telemetry

You are writing an Azure Function that processes a message and tracks a custom event with Application Insights. The function exits immediately after tracking the event. You notice that the custom event sometimes does not appear in Application Insights. What is the most likely cause and fix?

A. The instrumentation key is incorrect; verify the connection string
B. The telemetry is being sampled; disable sampling
C. The telemetry buffer has not been flushed before the function exits; call `TelemetryClient.Flush()` and add a brief delay
D. Custom events are not supported in Azure Functions

**Answer: C**

Application Insights SDK buffers telemetry and sends it in batches. In short-lived processes like Azure Functions, the process may exit before the buffer is flushed. The fix is to call `_telemetryClient.Flush()` after tracking telemetry, followed by a brief delay (e.g., `Task.Delay(TimeSpan.FromSeconds(5)).Wait()`) to allow the flush to complete. This is a common pattern in Azure Functions, console applications, and any short-lived process.
