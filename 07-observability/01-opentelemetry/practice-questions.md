# Practice Questions --- OpenTelemetry for Azure Monitor

## Question 1 --- Recommended Package

You are creating a new ASP.NET Core web API and want to send telemetry to Application Insights. Which NuGet package should you use?

- A) Microsoft.ApplicationInsights.AspNetCore
- B) Azure.Monitor.OpenTelemetry.AspNetCore
- C) OpenTelemetry.Exporter.AzureMonitor
- D) Microsoft.Extensions.Logging.ApplicationInsights

<details>
<summary>Answer</summary>

**B) Azure.Monitor.OpenTelemetry.AspNetCore**

`Azure.Monitor.OpenTelemetry.AspNetCore` is the Azure Monitor OpenTelemetry Distro, which is the recommended package for new ASP.NET Core projects. It replaces the classic `Microsoft.ApplicationInsights.AspNetCore` SDK. It bundles the Azure Monitor exporter with common .NET instrumentation libraries. `OpenTelemetry.Exporter.AzureMonitor` is the exporter-only package (used for manual configuration).

</details>

---

## Question 2 --- Custom Span Creation

You need to create a custom span to track an order processing operation in your application. Which .NET type should you use?

- A) TelemetryClient
- B) ActivitySource
- C) ILogger
- D) Meter

<details>
<summary>Answer</summary>

**B) ActivitySource**

In OpenTelemetry for .NET, `ActivitySource` is used to create custom spans (Activities). You define an `ActivitySource` and call `StartActivity()` to create spans. `TelemetryClient` is from the classic Application Insights SDK. `ILogger` is for log messages. `Meter` is for custom metrics, not traces.

</details>

---

## Question 3 --- Metric Instrument Selection

You want to track the number of items currently in a processing queue. The value can increase and decrease. Which instrument type should you use?

- A) Counter<int>
- B) Histogram<int>
- C) UpDownCounter<int>
- D) ObservableGauge<int>

<details>
<summary>Answer</summary>

**C) UpDownCounter<int>**

`UpDownCounter` is designed for values that can increase and decrease, such as queue depth or active connections. `Counter` is monotonically increasing only (e.g., total requests). `Histogram` records distributions (e.g., request duration). `ObservableGauge` is callback-based for point-in-time measurements --- `UpDownCounter` is more appropriate for explicit increment/decrement operations.

</details>

---

## Question 4 --- Sampling Strategy

You want to sample 25% of traces in a distributed system with multiple services. You need to ensure that if a trace is sampled, all spans within that trace are also sampled. Which sampler should you use?

- A) AlwaysOn
- B) TraceIdRatioBasedSampler
- C) ParentBasedSampler wrapping TraceIdRatioBasedSampler
- D) Fixed-rate ingestion sampling

<details>
<summary>Answer</summary>

**C) ParentBasedSampler wrapping TraceIdRatioBasedSampler**

`ParentBasedSampler` inherits the sampling decision from the parent span, ensuring all spans in a trace are either all sampled or all dropped. When there is no parent (root span), it delegates to the inner sampler (`TraceIdRatioBasedSampler` at 25%). `TraceIdRatioBasedSampler` alone is deterministic per trace ID but does not propagate decisions across services. Ingestion sampling is server-side and does not reduce network traffic.

</details>

---

## Question 5 --- Application Map Identity

You have three microservices sending telemetry to Application Insights via OpenTelemetry. All three appear as a single node in Application Map. What should you configure?

- A) Set a unique `APPLICATIONINSIGHTS_CONNECTION_STRING` for each service
- B) Set a unique `service.name` resource attribute for each service
- C) Use a different `ActivitySource` name for each service
- D) Configure separate sampling ratios for each service

<details>
<summary>Answer</summary>

**B) Set a unique `service.name` resource attribute for each service**

The `service.name` resource attribute maps to `cloud_RoleName` in Application Insights, which Application Map uses to identify distinct nodes. Each microservice must set a unique service name using `ConfigureResource(r => r.AddService("UniqueServiceName"))`. Using different connection strings would send data to different Application Insights resources. ActivitySource names do not affect Application Map. Sampling ratios are unrelated.

</details>

---

## Question 6 --- OTel to App Insights Mapping

Where do OpenTelemetry log records (from ILogger) appear in Application Insights?

- A) The `logs` table
- B) The `traces` table
- C) The `requests` table
- D) The `customEvents` table

<details>
<summary>Answer</summary>

**B) The `traces` table**

OpenTelemetry log records captured from `ILogger` are mapped to the `traces` table in Application Insights. There is no `logs` table in Application Insights. The `requests` table stores incoming HTTP request spans. The `customEvents` table stores custom events tracked via `TelemetryClient.TrackEvent()` (classic SDK).

</details>

---

## Question 7 --- Connection String Priority

You configure the Application Insights connection string in both the `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable and in `appsettings.json`. Which one takes precedence?

- A) appsettings.json always takes precedence
- B) The environment variable takes precedence
- C) The last one configured in code takes precedence
- D) An error is thrown due to conflicting configuration

<details>
<summary>Answer</summary>

**B) The environment variable takes precedence**

The Azure Monitor OpenTelemetry Distro checks for the connection string in this priority order: (1) `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable, (2) configuration (appsettings.json), (3) code-based configuration. The environment variable takes highest precedence, which is useful for overriding in different deployment environments.

</details>

---

## Question 8 --- Registering Custom Instrumentation

You create a custom `ActivitySource` named `"MyApp.Payments"` and a custom `Meter` named `"MyApp.PaymentMetrics"`. After deploying, no custom spans or metrics appear in Application Insights. What is the most likely cause?

- A) The connection string is missing
- B) The ActivitySource and Meter are not registered with `AddSource()` and `AddMeter()`
- C) Custom instrumentation requires Premium Application Insights
- D) The sampling ratio is set to 0

<details>
<summary>Answer</summary>

**B) The ActivitySource and Meter are not registered with `AddSource()` and `AddMeter()`**

OpenTelemetry only collects telemetry from registered sources. You must call `.WithTracing(t => t.AddSource("MyApp.Payments"))` and `.WithMetrics(m => m.AddMeter("MyApp.PaymentMetrics"))` to register your custom instrumentation. Without registration, the telemetry is generated but not exported. There is no Premium Application Insights tier. If the connection string were missing, no telemetry at all would appear.

</details>

---

## Question 9 --- Distributed Tracing Correlation

In Application Insights, you query the `requests` table and see an `operation_Id` value. What does this value correspond to in OpenTelemetry?

- A) SpanId
- B) TraceId
- C) ParentSpanId
- D) InstrumentationKey

<details>
<summary>Answer</summary>

**B) TraceId**

The `operation_Id` field in Application Insights corresponds to the OpenTelemetry TraceId. It is shared across all spans (requests, dependencies) that belong to the same distributed trace. `SpanId` maps to the `id` field. `ParentSpanId` maps to `operation_ParentId`. InstrumentationKey is a connection property, not a correlation field.

</details>

---

## Question 10 --- Azure Functions OpenTelemetry

You are instrumenting an Azure Function with OpenTelemetry. Which development model should you use for full OpenTelemetry support?

- A) In-process model with Microsoft.NET.Sdk.Functions
- B) Isolated worker model with Microsoft.Azure.Functions.Worker
- C) Either model supports OpenTelemetry equally
- D) Azure Functions do not support OpenTelemetry

<details>
<summary>Answer</summary>

**B) Isolated worker model with Microsoft.Azure.Functions.Worker**

The isolated worker model provides full support for OpenTelemetry because the function runs in a separate process with its own `HostBuilder`, allowing standard OpenTelemetry configuration. The in-process model does not fully support OpenTelemetry due to its tight coupling with the Functions host runtime. Azure Functions do support OpenTelemetry, but only through the isolated model.

</details>
