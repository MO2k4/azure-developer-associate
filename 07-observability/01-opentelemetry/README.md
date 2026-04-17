# OpenTelemetry for Azure Monitor

## Overview

OpenTelemetry (OTel) is a vendor-neutral observability framework that provides standardized APIs, SDKs, and tools for generating telemetry data (traces, metrics, logs). Azure Monitor provides an OpenTelemetry distribution for .NET that simplifies sending telemetry to Application Insights while maintaining portability across observability backends.

This topic covers the Azure Monitor OpenTelemetry Distro for .NET, custom instrumentation, distributed tracing patterns, and sampling configuration --- all critical for AI-200 exam readiness.

## Learning Objectives

After completing this topic, you will be able to:

- Configure the Azure Monitor OpenTelemetry Distro in ASP.NET Core applications
- Create custom spans and traces for business-critical operations
- Implement custom metrics (counters, histograms, gauges) for application monitoring
- Configure sampling strategies to control telemetry volume and cost
- Understand distributed tracing correlation (trace ID, span ID, W3C TraceContext)
- Use exporters to route telemetry to Azure Monitor and other backends
- Diagnose distributed applications using trace correlation in Application Insights

## Exam Relevance (AI-200)

- **Medium-high weight** --- OpenTelemetry is the recommended instrumentation approach for new .NET applications
- Expect questions on distro setup, custom spans, sampling configuration, and the relationship between OTel concepts and Application Insights tables
- Code-based questions may test `ActivitySource`, `Meter`, and `UseAzureMonitor()` configuration

## Prerequisites

- .NET 8 SDK installed
- Azure subscription with Application Insights resource (workspace-based)
- Familiarity with ASP.NET Core middleware pipeline

## Files in This Topic

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on OpenTelemetry with Azure Monitor |
| [cheat-sheet.md](cheat-sheet.md) | NuGet packages, configuration patterns, key APIs |
| [practice-questions.md](practice-questions.md) | 10 multiple-choice questions with detailed explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab for instrumenting an ASP.NET Core app |
| [code-examples/](code-examples/) | C# examples for custom traces, metrics, and exporters |
