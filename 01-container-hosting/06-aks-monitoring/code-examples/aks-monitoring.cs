// =============================================================================
// AKS Monitoring - C# SDK Examples
// NuGet packages required:
//   - Azure.Monitor.Query
//   - Azure.ResourceManager.ContainerService
//   - Azure.Identity
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.Monitor.Query;
using Azure.Monitor.Query.Models;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerService;
using Azure.ResourceManager.Resources;

namespace AksMonitoringExamples;

// =============================================================================
// Example 1: Query Container Insights Logs with KQL
// =============================================================================
public class QueryContainerLogs
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var logsClient = new LogsQueryClient(credential);

        string workspaceId = "<log-analytics-workspace-id>"; // Customer ID (GUID)

        // Query pod inventory -- find pods not in Running state
        string query = @"
            KubePodInventory
            | where PodStatus != 'Running'
            | project TimeGenerated, PodName = Name, Namespace,
                PodStatus, ContainerRestartCount
            | order by TimeGenerated desc
            | take 20";

        Response<LogsQueryResult> response = await logsClient.QueryWorkspaceAsync(
            workspaceId,
            query,
            new QueryTimeRange(TimeSpan.FromHours(1)));

        LogsTable table = response.Value.Table;

        Console.WriteLine("Pods not in Running state:");
        Console.WriteLine($"{"Time",-25} {"Pod",-40} {"Namespace",-15} {"Status",-10} {"Restarts",-8}");
        Console.WriteLine(new string('-', 98));

        foreach (var row in table.Rows)
        {
            Console.WriteLine($"{row["TimeGenerated"],-25} " +
                $"{row["PodName"],-40} " +
                $"{row["Namespace"],-15} " +
                $"{row["PodStatus"],-10} " +
                $"{row["ContainerRestartCount"],-8}");
        }
    }
}

// =============================================================================
// Example 2: Query Container CPU and Memory Metrics
// =============================================================================
public class QueryPerformanceMetrics
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var logsClient = new LogsQueryClient(credential);

        string workspaceId = "<log-analytics-workspace-id>";

        // Query CPU usage by pod
        string cpuQuery = @"
            Perf
            | where ObjectName == 'K8SContainer'
            | where CounterName == 'cpuUsageNanoCores'
            | where TimeGenerated > ago(30m)
            | summarize AvgCPU = avg(CounterValue / 1000000.0)
                by bin(TimeGenerated, 5m), InstanceName
            | project TimeGenerated, InstanceName,
                AvgCPU_Millicores = round(AvgCPU, 2)
            | order by TimeGenerated desc";

        var cpuResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, cpuQuery, new QueryTimeRange(TimeSpan.FromMinutes(30)));

        Console.WriteLine("CPU Usage by Container (last 30 minutes):");
        foreach (var row in cpuResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["InstanceName"]} | " +
                $"{row["AvgCPU_Millicores"]}m");
        }

        // Query memory usage by pod
        string memQuery = @"
            Perf
            | where ObjectName == 'K8SContainer'
            | where CounterName == 'memoryWorkingSetBytes'
            | where TimeGenerated > ago(30m)
            | summarize AvgMemory = avg(CounterValue / 1048576.0)
                by bin(TimeGenerated, 5m), InstanceName
            | project TimeGenerated, InstanceName,
                AvgMemory_MB = round(AvgMemory, 2)
            | order by TimeGenerated desc";

        var memResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, memQuery, new QueryTimeRange(TimeSpan.FromMinutes(30)));

        Console.WriteLine("\nMemory Usage by Container (last 30 minutes):");
        foreach (var row in memResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["InstanceName"]} | " +
                $"{row["AvgMemory_MB"]}Mi");
        }
    }
}

// =============================================================================
// Example 3: Query Kubernetes Events (OOMKills, Failures)
// =============================================================================
public class QueryKubernetesEvents
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var logsClient = new LogsQueryClient(credential);

        string workspaceId = "<log-analytics-workspace-id>";

        // Query OOMKilled events
        string oomQuery = @"
            KubeEvents
            | where Reason == 'OOMKilling'
            | project TimeGenerated, Name, Namespace, Message
            | order by TimeGenerated desc
            | take 10";

        var oomResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, oomQuery, new QueryTimeRange(TimeSpan.FromHours(24)));

        Console.WriteLine("OOMKilled Events (last 24 hours):");
        if (oomResult.Value.Table.Rows.Count == 0)
        {
            Console.WriteLine("  No OOMKill events found.");
        }
        foreach (var row in oomResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["Namespace"]}/{row["Name"]} | " +
                $"{row["Message"]}");
        }

        // Query scheduling failures
        string scheduleQuery = @"
            KubeEvents
            | where Reason == 'FailedScheduling'
            | project TimeGenerated, Name, Namespace, Message
            | order by TimeGenerated desc
            | take 10";

        var scheduleResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, scheduleQuery, new QueryTimeRange(TimeSpan.FromHours(24)));

        Console.WriteLine("\nScheduling Failures (last 24 hours):");
        if (scheduleResult.Value.Table.Rows.Count == 0)
        {
            Console.WriteLine("  No scheduling failures found.");
        }
        foreach (var row in scheduleResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["Namespace"]}/{row["Name"]} | " +
                $"{row["Message"]}");
        }

        // Query image pull errors
        string pullQuery = @"
            KubeEvents
            | where Reason == 'Failed' and Message contains 'pull'
            | project TimeGenerated, Name, Namespace, Message
            | order by TimeGenerated desc
            | take 10";

        var pullResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, pullQuery, new QueryTimeRange(TimeSpan.FromHours(24)));

        Console.WriteLine("\nImage Pull Errors (last 24 hours):");
        if (pullResult.Value.Table.Rows.Count == 0)
        {
            Console.WriteLine("  No image pull errors found.");
        }
        foreach (var row in pullResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["TimeGenerated"]} | " +
                $"{row["Namespace"]}/{row["Name"]} | " +
                $"{row["Message"]}");
        }
    }
}

// =============================================================================
// Example 4: Enable Container Insights Programmatically
// =============================================================================
public class EnableContainerInsights
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";
        string workspaceResourceId =
            $"/subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}" +
            "/providers/Microsoft.OperationalInsights/workspaces/myWorkspace";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Enable the monitoring add-on
        var clusterData = cluster.Data;
        if (clusterData.AddonProfiles == null)
        {
            clusterData.AddonProfiles = new Dictionary<string,
                ManagedClusterAddonProfile>();
        }

        clusterData.AddonProfiles["omsagent"] =
            new ManagedClusterAddonProfile(isEnabled: true)
            {
                Config =
                {
                    { "logAnalyticsWorkspaceResourceID", workspaceResourceId }
                }
            };

        var operation = await resourceGroup
            .GetContainerServiceManagedClusters()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                resourceName: "myAKSCluster",
                data: clusterData);

        Console.WriteLine("Container Insights enabled.");
        Console.WriteLine($"Log Analytics workspace: {workspaceResourceId}");
    }
}

// =============================================================================
// Example 5: Query Container Application Logs
// =============================================================================
public class QueryApplicationLogs
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var logsClient = new LogsQueryClient(credential);

        string workspaceId = "<log-analytics-workspace-id>";

        // Query application logs for errors
        string errorQuery = @"
            ContainerLogV2
            | where PodName startswith 'myapp'
            | where LogMessage contains 'error' or
                    LogMessage contains 'exception' or
                    LogMessage contains 'fail'
            | project TimeGenerated, PodName, ContainerName,
                LogMessage, LogSource
            | order by TimeGenerated desc
            | take 50";

        var result = await logsClient.QueryWorkspaceAsync(
            workspaceId, errorQuery, new QueryTimeRange(TimeSpan.FromHours(6)));

        Console.WriteLine("Application Errors (last 6 hours):");
        Console.WriteLine($"Found {result.Value.Table.Rows.Count} error entries.\n");

        foreach (var row in result.Value.Table.Rows)
        {
            Console.WriteLine($"[{row["TimeGenerated"]}] " +
                $"{row["PodName"]} ({row["LogSource"]}):");
            Console.WriteLine($"  {row["LogMessage"]}");
            Console.WriteLine();
        }

        // Query log volume by pod (identify noisy pods)
        string volumeQuery = @"
            ContainerLogV2
            | where TimeGenerated > ago(1h)
            | summarize LogCount = count(),
                DataSize = sum(string_size(LogMessage))
                by PodName
            | order by DataSize desc
            | take 10";

        var volumeResult = await logsClient.QueryWorkspaceAsync(
            workspaceId, volumeQuery, new QueryTimeRange(TimeSpan.FromHours(1)));

        Console.WriteLine("Log Volume by Pod (last hour):");
        foreach (var row in volumeResult.Value.Table.Rows)
        {
            Console.WriteLine($"  {row["PodName"]}: " +
                $"{row["LogCount"]} entries, " +
                $"{Convert.ToInt64(row["DataSize"]) / 1024} KB");
        }
    }
}
