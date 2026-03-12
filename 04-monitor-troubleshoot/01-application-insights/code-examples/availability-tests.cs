// ============================================================================
// Application Insights Availability Tests and Alert Rules
// AZ-204 Exam Reference
// ============================================================================

// ============================================================================
// 1. Custom Availability Test with TrackAvailability
// ============================================================================

// This approach replaces deprecated multi-step web tests.
// Use TrackAvailability() to run custom availability logic and report results
// to Application Insights.

// Common hosting options:
// - Azure Function (Timer Trigger) -- most common for exam
// - Azure WebJob
// - Any scheduled task

using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

public class AvailabilityTestFunction
{
    private readonly TelemetryClient _telemetryClient;
    private readonly HttpClient _httpClient;
    private static readonly string TestName = "OrderAPI-HealthCheck";
    private static readonly string RunLocation =
        Environment.GetEnvironmentVariable("REGION_NAME") ?? "East US";

    public AvailabilityTestFunction(
        TelemetryClient telemetryClient,
        IHttpClientFactory httpClientFactory)
    {
        _telemetryClient = telemetryClient;
        _httpClient = httpClientFactory.CreateClient();
    }

    // Timer trigger runs every 5 minutes
    [Function("AvailabilityTest")]
    public async Task Run(
        [TimerTrigger("0 */5 * * * *")] TimerInfo timer,
        ILogger log)
    {
        log.LogInformation("Running availability test: {TestName}", TestName);

        // Create the availability telemetry object
        var availability = new AvailabilityTelemetry
        {
            Name = TestName,
            RunLocation = RunLocation,
            Success = false // Default to false, set true if test passes
        };

        var stopwatch = Stopwatch.StartNew();

        try
        {
            // --- Test Step 1: Check health endpoint ---
            var healthResponse = await _httpClient.GetAsync(
                "https://myapp.azurewebsites.net/health");
            healthResponse.EnsureSuccessStatusCode();

            // --- Test Step 2: Check API endpoint ---
            var apiResponse = await _httpClient.GetAsync(
                "https://myapp.azurewebsites.net/api/orders?top=1");
            apiResponse.EnsureSuccessStatusCode();

            // --- Test Step 3: Validate response content ---
            var content = await apiResponse.Content.ReadAsStringAsync();
            if (!content.Contains("orderId"))
            {
                throw new Exception(
                    "Response does not contain expected 'orderId' field");
            }

            // --- Test Step 4: Check response time ---
            stopwatch.Stop();
            if (stopwatch.Elapsed.TotalSeconds > 10)
            {
                throw new Exception(
                    $"Response time {stopwatch.Elapsed.TotalSeconds}s exceeds 10s threshold");
            }

            // All steps passed
            availability.Success = true;
            availability.Message = "All checks passed";
        }
        catch (Exception ex)
        {
            availability.Success = false;
            availability.Message = ex.Message;

            // Track the exception separately for diagnostics
            var exceptionTelemetry = new ExceptionTelemetry(ex);
            exceptionTelemetry.Properties["TestName"] = TestName;
            exceptionTelemetry.Context.Operation.Name = TestName;
            _telemetryClient.TrackException(exceptionTelemetry);
        }
        finally
        {
            stopwatch.Stop();
            availability.Duration = stopwatch.Elapsed;
            availability.Timestamp = DateTimeOffset.UtcNow;

            // Add custom properties for analysis
            availability.Properties["TestStep"] = "Complete";
            availability.Properties["TargetUrl"] =
                "https://myapp.azurewebsites.net";

            // Report the availability result to Application Insights
            _telemetryClient.TrackAvailability(availability);

            // Flush to ensure telemetry is sent before function exits
            _telemetryClient.Flush();
        }
    }
}


// ============================================================================
// 2. Simple Availability Test (Minimal Example)
// ============================================================================

public class SimpleAvailabilityTest
{
    private readonly TelemetryClient _telemetryClient;

    public SimpleAvailabilityTest(TelemetryClient telemetryClient)
    {
        _telemetryClient = telemetryClient;
    }

    public async Task RunSimpleTest()
    {
        string testName = "Homepage-Ping";
        string url = "https://myapp.azurewebsites.net";
        var stopwatch = Stopwatch.StartNew();
        bool success = false;
        string message = "";

        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync(url);
            success = response.IsSuccessStatusCode;
            message = $"Status: {(int)response.StatusCode}";
        }
        catch (Exception ex)
        {
            message = ex.Message;
        }
        finally
        {
            stopwatch.Stop();
            _telemetryClient.TrackAvailability(
                testName,
                DateTimeOffset.UtcNow,
                stopwatch.Elapsed,
                "East US",
                success,
                message);
        }
    }
}


// ============================================================================
// 3. Availability Test with Authentication
// ============================================================================

public class AuthenticatedAvailabilityTest
{
    private readonly TelemetryClient _telemetryClient;
    private readonly HttpClient _httpClient;

    public AuthenticatedAvailabilityTest(
        TelemetryClient telemetryClient,
        IHttpClientFactory httpClientFactory)
    {
        _telemetryClient = telemetryClient;
        _httpClient = httpClientFactory.CreateClient();
    }

    public async Task RunAuthenticatedTest()
    {
        var availability = new AvailabilityTelemetry
        {
            Name = "Authenticated-API-Test",
            RunLocation = "West Europe"
        };

        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Step 1: Obtain an access token
            // In production, use Azure.Identity or MSAL
            string accessToken = await GetAccessTokenAsync();

            // Step 2: Call the protected API
            var request = new HttpRequestMessage(
                HttpMethod.Get,
                "https://myapp.azurewebsites.net/api/secure/data");
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer", accessToken);

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            availability.Success = true;
            availability.Message = "Authenticated request succeeded";
        }
        catch (Exception ex)
        {
            availability.Success = false;
            availability.Message = ex.Message;
        }
        finally
        {
            stopwatch.Stop();
            availability.Duration = stopwatch.Elapsed;
            availability.Timestamp = DateTimeOffset.UtcNow;
            _telemetryClient.TrackAvailability(availability);
            _telemetryClient.Flush();
        }
    }

    private async Task<string> GetAccessTokenAsync()
    {
        // Placeholder -- use Azure.Identity DefaultAzureCredential
        // or MSAL ConfidentialClientApplication in production
        await Task.CompletedTask;
        return "sample-token";
    }
}


// ============================================================================
// 4. Programmatic Alert Rule Creation using Azure Management SDK
// ============================================================================

// NuGet packages required:
// - Azure.ResourceManager
// - Azure.ResourceManager.Monitor
// - Azure.Identity

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.Monitor;
using Azure.ResourceManager.Monitor.Models;
using Azure.ResourceManager.Resources;

public class AlertRuleManager
{
    private readonly ArmClient _armClient;

    public AlertRuleManager()
    {
        // Use DefaultAzureCredential for authentication
        _armClient = new ArmClient(new DefaultAzureCredential());
    }

    /// <summary>
    /// Creates a metric alert rule that triggers when server response time
    /// exceeds a threshold.
    /// </summary>
    public async Task CreateMetricAlertAsync(
        string subscriptionId,
        string resourceGroupName,
        string alertRuleName,
        string appInsightsResourceId)
    {
        var subscription = _armClient.GetSubscriptionResource(
            new ResourceIdentifier($"/subscriptions/{subscriptionId}"));
        var resourceGroup = await subscription
            .GetResourceGroupAsync(resourceGroupName);

        var alertCollection = resourceGroup.Value.GetMetricAlerts();

        // Define the alert rule
        var alertData = new MetricAlertData(
            location: new Azure.Core.AzureLocation("global"),
            severity: 2, // 0=Critical, 1=Error, 2=Warning, 3=Informational, 4=Verbose
            isEnabled: true,
            scopes: { appInsightsResourceId },
            evaluationFrequency: TimeSpan.FromMinutes(5),
            windowSize: TimeSpan.FromMinutes(15),
            criteria: new MetricAlertSingleResourceMultipleMetricCriteria()
            // Note: In practice, set up MetricCriteria with threshold details
        );

        alertData.Description =
            "Alert when average server response time exceeds 2 seconds";

        // Create the alert
        await alertCollection.CreateOrUpdateAsync(
            WaitUntil.Completed,
            alertRuleName,
            alertData);
    }

    /// <summary>
    /// Creates an action group for alert notifications.
    /// </summary>
    public async Task CreateActionGroupAsync(
        string subscriptionId,
        string resourceGroupName,
        string actionGroupName)
    {
        var subscription = _armClient.GetSubscriptionResource(
            new ResourceIdentifier($"/subscriptions/{subscriptionId}"));
        var resourceGroup = await subscription
            .GetResourceGroupAsync(resourceGroupName);

        var actionGroupCollection = resourceGroup.Value.GetActionGroups();

        var actionGroupData = new ActionGroupData(
            new Azure.Core.AzureLocation("global"))
        {
            GroupShortName = "AppAlerts",
            IsEnabled = true
        };

        // Add email notification
        actionGroupData.EmailReceivers.Add(
            new MonitorEmailReceiver(
                "DevTeam",
                "devteam@contoso.com")
            {
                UseCommonAlertSchema = true
            });

        // Add webhook notification
        actionGroupData.WebhookReceivers.Add(
            new MonitorWebhookReceiver(
                "SlackWebhook",
                new Uri("https://hooks.slack.com/services/xxx/yyy/zzz"))
            {
                UseCommonAlertSchema = true
            });

        await actionGroupCollection.CreateOrUpdateAsync(
            WaitUntil.Completed,
            actionGroupName,
            actionGroupData);
    }
}


// ============================================================================
// 5. Azure Function Host Setup for Availability Tests
// ============================================================================

// Program.cs for an Azure Function that runs availability tests
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices(services =>
    {
        // Add Application Insights for Azure Functions
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        // Register HttpClientFactory for making HTTP calls in tests
        services.AddHttpClient();
    })
    .Build();

host.Run();
