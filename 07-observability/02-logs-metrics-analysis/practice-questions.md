# Practice Questions --- Logs, Metrics, and Analysis

## Question 1 --- KQL Operator for Aggregation

You need to calculate the average request duration and 95th percentile per endpoint over the last hour. Which KQL operator should you use?

- A) extend
- B) project
- C) summarize
- D) join

<details>
<summary>Answer</summary>

**C) summarize**

The `summarize` operator is used for aggregation in KQL. It supports functions like `avg()`, `percentile()`, `count()`, and grouping with `by`. Example: `requests | where timestamp > ago(1h) | summarize avgDuration = avg(duration), p95 = percentile(duration, 95) by name`. `extend` adds columns but does not aggregate. `project` selects columns. `join` combines tables.

</details>

---

## Question 2 --- Join Kind Selection

You want to find all requests that did NOT have any associated exceptions. Which join kind should you use?

- A) inner
- B) leftouter
- C) leftanti
- D) leftsemi

<details>
<summary>Answer</summary>

**C) leftanti**

`leftanti` returns rows from the left table that have NO matching rows in the right table. This is the correct join for finding requests without exceptions: `requests | join kind=leftanti (exceptions) on operation_Id`. `inner` returns only matching rows. `leftouter` returns all left rows with null-filled right columns where no match exists. `leftsemi` returns left rows that DO have a match.

</details>

---

## Question 3 --- mv-expand Usage

You have a `customEvents` table where the `customDimensions` column contains a JSON array property called `Tags`. You need to analyze each tag separately. Which KQL operator should you use?

- A) extend
- B) parse
- C) mv-expand
- D) project

<details>
<summary>Answer</summary>

**C) mv-expand**

`mv-expand` (multi-value expand) creates a separate row for each element in an array. First use `extend` to parse the JSON, then `mv-expand` to expand the array: `customEvents | extend tags = todynamic(customDimensions).Tags | mv-expand tags`. This creates one row per tag, allowing per-tag analysis with `summarize`.

</details>

---

## Question 4 --- Alert Type Selection

You need to create an alert that fires when the number of exceptions in Application Insights exceeds 50 in any 10-minute window. Which alert type should you use?

- A) Metric alert with static threshold
- B) Log alert with KQL query
- C) Activity log alert
- D) Smart detection alert

<details>
<summary>Answer</summary>

**B) Log alert with KQL query**

A log alert runs a KQL query at a configured frequency and fires when the result meets the condition. The query would be: `exceptions | where timestamp > ago(10m) | summarize count()` with a condition of `count > 50`. Metric alerts work with numeric metrics, not log data. Activity log alerts monitor resource lifecycle events. Smart detection is automatic and not configurable for specific thresholds.

</details>

---

## Question 5 --- Dynamic Threshold

You want to create a metric alert for CPU usage, but the normal baseline varies significantly by time of day. What should you configure?

- A) Static threshold set to 80%
- B) Dynamic threshold
- C) Log alert with a KQL query comparing to historical averages
- D) Smart detection

<details>
<summary>Answer</summary>

**B) Dynamic threshold**

Dynamic thresholds use machine learning to learn the metric's historical pattern and detect anomalies relative to that pattern. This handles time-of-day variation without manual threshold tuning. A static threshold would either miss anomalies during low-activity periods or fire false positives during peak periods. Smart detection works on Application Insights data, not generic platform metrics like CPU.

</details>

---

## Question 6 --- Workbook Parameters

You are building an Azure Monitor Workbook that allows users to filter data by time range and specific endpoint. What Workbook feature should you use?

- A) Variables
- B) Parameters
- C) Filters
- D) Bookmarks

<details>
<summary>Answer</summary>

**B) Parameters**

Workbook parameters provide interactive controls (time range pickers, dropdowns, text inputs) that users can change to filter the displayed data. Parameters are referenced in KQL queries using curly braces: `{TimeRange:start}`, `{EndpointFilter}`. Variables, Filters, and Bookmarks are not Workbook component types.

</details>

---

## Question 7 --- Distributed Trace Query

You need to find all telemetry items (requests, dependencies, exceptions, traces) associated with a specific distributed operation. Which KQL approach should you use?

- A) Query the `requests` table and filter by `name`
- B) Use `union` across tables and filter by `operation_Id`
- C) Use `join` on the `timestamp` column
- D) Query the `traces` table which contains all telemetry types

<details>
<summary>Answer</summary>

**B) Use `union` across tables and filter by `operation_Id`**

The `operation_Id` field is the distributed trace ID shared across all telemetry types. Using `union requests, dependencies, exceptions, traces | where operation_Id == "abc123"` retrieves all correlated telemetry. Filtering by `name` would miss dependencies and exceptions. Joining on `timestamp` would produce incorrect results. The `traces` table contains only log messages, not all telemetry.

</details>

---

## Question 8 --- Action Group Configuration

You create an alert rule for high error rates. When the alert fires, you need to: (1) send an email to the ops team, (2) trigger an Azure Function to create a Jira ticket, and (3) post to a Slack webhook. How many action groups do you need?

- A) Three action groups (one per action)
- B) One action group with three actions
- C) One action group per action type (email, function, webhook)
- D) Action groups only support one action type

<details>
<summary>Answer</summary>

**B) One action group with three actions**

A single action group can contain multiple actions of different types. You can configure email, Azure Function, and webhook actions within one action group and associate it with the alert rule. Action groups support multiple action types simultaneously and are reusable across alert rules.

</details>

---

## Question 9 --- Live Metrics Billing

Your team uses Live Metrics extensively during deployments to monitor real-time request rates and errors. How does this affect your Application Insights costs?

- A) Live Metrics data is billed at standard ingestion rates
- B) Live Metrics data is not stored and does not count against billing
- C) Live Metrics data is billed at a reduced rate
- D) Live Metrics are only available on Premium workspaces

<details>
<summary>Answer</summary>

**B) Live Metrics data is not stored and does not count against billing**

Live Metrics streams data in real-time (~1-second latency) without storing it. Since the data is not ingested into the Log Analytics workspace, there is no billing impact. This makes it ideal for real-time monitoring during deployments and incidents. Live Metrics is available on all Application Insights resources regardless of workspace tier.

</details>

---

## Question 10 --- Data Retention

Your compliance team requires Application Insights data to be retained for 2 years. What is the maximum retention period configurable in Application Insights?

- A) 90 days
- B) 365 days
- C) 730 days (2 years)
- D) Unlimited

<details>
<summary>Answer</summary>

**C) 730 days (2 years)**

Workspace-based Application Insights resources can retain data for up to 730 days (2 years) by configuring the retention setting on the Log Analytics workspace. The default is 90 days. Retention beyond 90 days incurs additional costs. For longer retention, use diagnostic settings to export data to a storage account.

</details>
