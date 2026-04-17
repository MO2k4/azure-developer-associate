# Learning Path 7: Observability

Monitor, troubleshoot, and optimize AI applications using OpenTelemetry and Azure Monitor.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [OpenTelemetry](01-opentelemetry/) | Placeholder | OTel SDK, traces, metrics, exporters |
| 02 | [Logs, Metrics, and Analysis](02-logs-metrics-analysis/) | Placeholder | Azure Monitor, KQL, dashboards, alerts |

## AI-200 Exam Relevance

Observability is significantly reshaped for AI-200. The proprietary Application Insights SDK approach from AZ-204 is replaced by OpenTelemetry as the primary instrumentation standard. Azure Monitor remains the analysis backend, but the instrumentation layer is now vendor-neutral.

## What Changed from AZ-204

- AZ-204: Application Insights SDK, availability tests, custom telemetry
- AI-200: OpenTelemetry SDK (vendor-neutral), Azure Monitor as backend, AI-specific metrics
- OpenTelemetry is entirely new -- traces, metrics, and logs via the OTel specification
