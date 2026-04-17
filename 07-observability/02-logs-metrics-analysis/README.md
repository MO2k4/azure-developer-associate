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
