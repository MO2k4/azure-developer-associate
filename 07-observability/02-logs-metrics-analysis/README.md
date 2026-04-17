# Logs, Metrics, and Analysis

## Learning Path 7: Observability

> **Note:** This content is migrated from the AZ-204 Application Insights module. It will be reshaped to focus on Azure Monitor as the analysis backend for OpenTelemetry data in a later chunk.

### Overview

This module covers Azure Monitor and Application Insights -- the core observability platform for Azure-hosted applications. As an Azure Developer, you must know how to instrument applications, configure monitoring, query telemetry data, set up alerts, and diagnose performance issues.

Application Insights is a feature of Azure Monitor that provides application performance management (APM) for live web applications. It supports .NET, Java, Node.js, Python, and JavaScript, offering deep diagnostics and analytics capabilities.

### Learning Objectives

After studying this module, you should be able to:

- Describe Azure Monitor and its key components (metrics, logs, alerts, workbooks)
- Configure Application Insights for an application using auto-instrumentation or SDK-based approaches
- Instrument code with the Application Insights SDK to track custom telemetry
- Use connection strings to connect to Application Insights resources
- Differentiate telemetry types: requests, dependencies, exceptions, traces, page views, custom events, custom metrics
- Configure and interpret availability tests
- Create and manage alert rules (metric, log, activity log, smart detection)
- Write KQL queries to analyze Application Insights telemetry
- Understand distributed tracing concepts including W3C TraceContext and operation IDs
- Configure sampling strategies (adaptive, fixed-rate, ingestion)
- Describe the role of Profiler and Snapshot Debugger
- Integrate OpenTelemetry with Azure Monitor

### Exam Relevance

This topic falls under **"Monitor, troubleshoot, and optimize Azure solutions (5-10%)"**, specifically:

- **Implement Azure Monitor Application Insights**
  - Configure and use Application Insights
  - Instrument an app for monitoring
  - Analyze and troubleshoot by using Application Insights

Key areas that frequently appear on the AZ-204 exam:
- Setting up Application Insights with connection strings
- Choosing between auto-instrumentation and SDK-based instrumentation
- Writing custom telemetry with TelemetryClient
- Availability test types and configuration
- KQL queries against Application Insights tables
- Sampling strategies and their trade-offs

### Microsoft Learn Reference

- [Monitor app performance](https://learn.microsoft.com/en-us/training/modules/monitor-app-performance/)
- [Application Insights overview](https://learn.microsoft.com/en-us/azure/azure-monitor/app/app-insights-overview)
- [Application Insights for ASP.NET Core](https://learn.microsoft.com/en-us/azure/azure-monitor/app/asp-net-core)
- [Application Insights API for custom events and metrics](https://learn.microsoft.com/en-us/azure/azure-monitor/app/api-custom-events-metrics)
- [Log queries in Azure Monitor](https://learn.microsoft.com/en-us/azure/azure-monitor/logs/log-query-overview)

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes |
| [code-examples/instrumentation.cs](code-examples/instrumentation.cs) | C# SDK instrumentation examples |
| [code-examples/availability-tests.cs](code-examples/availability-tests.cs) | Availability test and alert rule examples |
| [code-examples/kql-queries.md](code-examples/kql-queries.md) | KQL query reference |
| [practice-questions.md](practice-questions.md) | 15 exam-style practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference for exam day |
