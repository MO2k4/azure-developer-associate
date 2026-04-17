# Hands-On Lab --- Logs, Metrics, and Analysis

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- Application Insights resource with data (use the resource from the OpenTelemetry lab, or any app sending telemetry)

### Initial Setup

```bash
RESOURCE_GROUP="ai200-monitoring-lab"
LOCATION="eastus"
AI_NAME="ai200-monitoring-insights"

az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Application Insights resource
az monitor app-insights component create \
  --app $AI_NAME --location $LOCATION \
  --resource-group $RESOURCE_GROUP --application-type web
```

---

## Lab 1: KQL Queries in Application Insights

### Objective

Write KQL queries to analyze request performance, detect errors, and correlate telemetry across tables.

### Step 1.1: Basic Request Analysis

Navigate to Application Insights > Logs in the Azure portal, or use the CLI:

```bash
# Top 10 slowest requests in the last hour
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where timestamp > ago(1h)
    | top 10 by duration desc
    | project timestamp, name, duration, resultCode"
```

### Step 1.2: Error Rate Over Time

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where timestamp > ago(24h)
    | summarize
        total = count(),
        errors = countif(resultCode startswith '5'),
        errorRate = round(100.0 * countif(resultCode startswith '5') / count(), 2)
      by bin(timestamp, 1h)
    | order by timestamp asc"
```

### Step 1.3: Join Requests with Exceptions

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where resultCode startswith '5'
    | join kind=inner (
        exceptions
        | project operation_Id, exceptionType = type, exceptionMessage = outerMessage
      ) on operation_Id
    | project timestamp, url = name, resultCode, exceptionType, exceptionMessage
    | take 20"
```

### Step 1.4: Parse Custom Dimensions

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    traces
    | where timestamp > ago(1h)
    | extend parsed = todynamic(customDimensions)
    | extend category = tostring(parsed.Category)
    | where isnotempty(category)
    | summarize count() by category
    | order by count_ desc"
```

---

## Lab 2: Create Alert Rules and Action Groups

### Objective

Create an action group and configure metric and log alert rules.

### Step 2.1: Create an Action Group

```bash
az monitor action-group create \
  --name "OpsAlerts" \
  --resource-group $RESOURCE_GROUP \
  --short-name "Ops" \
  --action email ops-email ops@example.com
```

**Expected output (truncated):**
```json
{
  "name": "OpsAlerts",
  "enabled": true,
  "emailReceivers": [
    { "name": "ops-email", "emailAddress": "ops@example.com", "status": "Enabled" }
  ]
}
```

### Step 2.2: Create a Log Alert for High Exception Rate

```bash
AI_RESOURCE_ID=$(az monitor app-insights component show \
  --app $AI_NAME --resource-group $RESOURCE_GROUP --query id -o tsv)

AG_ID=$(az monitor action-group show \
  --name OpsAlerts --resource-group $RESOURCE_GROUP --query id -o tsv)

az monitor scheduled-query create \
  --name "HighExceptionRate" \
  --resource-group $RESOURCE_GROUP \
  --scopes $AI_RESOURCE_ID \
  --condition "count > 5" \
  --condition-query "exceptions | where timestamp > ago(5m) | summarize count()" \
  --window-size 5 \
  --evaluation-frequency 5 \
  --severity 2 \
  --action $AG_ID
```

### Step 2.3: Verify the Alert Rule

```bash
az monitor scheduled-query list --resource-group $RESOURCE_GROUP --output table
```

**Expected output:**
```
Name                 Severity  WindowSize  Frequency  Enabled
-------------------  --------  ----------  ---------  -------
HighExceptionRate    2         5           5          true
```

---

## Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | KQL queries: filtering, aggregation, joins, dynamic column parsing |
| Lab 2 | Action group creation, log alert rules, alert verification |
