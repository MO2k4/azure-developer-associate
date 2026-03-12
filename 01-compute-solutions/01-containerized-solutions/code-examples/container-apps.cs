// =============================================================================
// Azure Container Apps - C# SDK Examples
// NuGet packages required:
//   - Azure.ResourceManager.AppContainers
//   - Azure.Identity
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.AppContainers;
using Azure.ResourceManager.AppContainers.Models;
using Azure.ResourceManager.Resources;

namespace ContainerAppsExamples;

// =============================================================================
// Example 1: Create a Container Apps Environment
// =============================================================================
public class CreateEnvironment
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // Define the Container Apps environment
        // An environment is the secure boundary for container apps
        var environmentData = new ContainerAppManagedEnvironmentData(
            new Azure.Core.AzureLocation("eastus"))
        {
            // Log Analytics workspace for logs and monitoring
            AppLogsConfiguration = new ContainerAppLogsConfiguration
            {
                Destination = "log-analytics",
                LogAnalyticsConfiguration = new ContainerAppLogAnalyticsConfiguration
                {
                    CustomerId = "<log-analytics-workspace-id>",
                    SharedKey = "<log-analytics-shared-key>"
                }
            },
            // Optional: configure zone redundancy for high availability
            IsZoneRedundant = false,
            // Optional: configure workload profiles (Consumption or Dedicated)
            WorkloadProfiles =
            {
                new ContainerAppWorkloadProfile("Consumption",
                    "Consumption")
            }
        };

        var operation = await resourceGroup
            .GetContainerAppManagedEnvironments()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                environmentName: "my-container-env",
                data: environmentData);

        var environment = operation.Value;
        Console.WriteLine($"Environment created: {environment.Data.Name}");
        Console.WriteLine($"Static IP: {environment.Data.StaticIP}");
        Console.WriteLine($"Default domain: {environment.Data.DefaultDomain}");
    }
}

// =============================================================================
// Example 2: Deploy a Container App
// =============================================================================
public class DeployContainerApp
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";
        string environmentId =
            $"/subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}" +
            "/providers/Microsoft.App/managedEnvironments/my-container-env";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // Define the container app
        var containerAppData = new ContainerAppData(
            new Azure.Core.AzureLocation("eastus"))
        {
            ManagedEnvironmentId = new ResourceIdentifier(environmentId),

            // App configuration (application-scope settings)
            Configuration = new ContainerAppConfiguration
            {
                // Enable external ingress (public access)
                Ingress = new ContainerAppIngressConfiguration
                {
                    External = true,
                    TargetPort = 80,
                    Transport = ContainerAppIngressTransportMethod.Auto,
                    AllowInsecure = false, // Redirect HTTP to HTTPS
                    // Traffic splitting (for blue/green or A/B testing)
                    Traffic =
                    {
                        new ContainerAppRevisionTrafficWeight
                        {
                            LatestRevision = true,
                            Weight = 100
                        }
                    }
                },
                // Secrets (referenced by env vars or volume mounts)
                Secrets =
                {
                    new ContainerAppWritableSecret
                    {
                        Name = "db-connection",
                        Value = "Server=tcp:myserver.database.windows.net;..."
                    },
                    new ContainerAppWritableSecret
                    {
                        Name = "api-key",
                        Value = "my-secret-api-key"
                    }
                },
                // ACR registry configuration
                Registries =
                {
                    new ContainerAppRegistryCredentials
                    {
                        Server = "myregistry.azurecr.io",
                        Identity = "<managed-identity-resource-id>"
                    }
                },
                // Revision mode: Single or Multiple
                ActiveRevisionsMode = ContainerAppActiveRevisionsMode.Single
            },

            // Template (revision-scope settings - changes here create new revisions)
            Template = new ContainerAppTemplate
            {
                Containers =
                {
                    new ContainerAppContainer
                    {
                        Name = "myapp",
                        Image = "myregistry.azurecr.io/myapp:v1",
                        Resources = new AppContainerResources
                        {
                            Cpu = 0.5,
                            Memory = "1Gi"
                        },
                        // Environment variables (can reference secrets)
                        Env =
                        {
                            new ContainerAppEnvironmentVariable
                            {
                                Name = "ASPNETCORE_ENVIRONMENT",
                                Value = "Production"
                            },
                            new ContainerAppEnvironmentVariable
                            {
                                Name = "DB_CONNECTION",
                                SecretRef = "db-connection" // References secret
                            },
                            new ContainerAppEnvironmentVariable
                            {
                                Name = "API_KEY",
                                SecretRef = "api-key"
                            }
                        }
                    }
                },
                // Scaling configuration
                Scale = new ContainerAppScale
                {
                    MinReplicas = 1,
                    MaxReplicas = 10,
                    Rules =
                    {
                        new ContainerAppScaleRule
                        {
                            Name = "http-scaling",
                            Http = new ContainerAppHttpScaleRule
                            {
                                Metadata =
                                {
                                    { "concurrentRequests", "50" }
                                }
                            }
                        }
                    }
                },
                // Revision suffix (optional, for naming)
                RevisionSuffix = "initial"
            }
        };

        var operation = await resourceGroup
            .GetContainerApps()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                containerAppName: "my-web-app",
                data: containerAppData);

        var containerApp = operation.Value;
        Console.WriteLine($"Container app created: {containerApp.Data.Name}");
        Console.WriteLine($"FQDN: {containerApp.Data.Configuration.Ingress.Fqdn}");
        Console.WriteLine($"Latest revision: {containerApp.Data.LatestRevisionName}");
    }
}

// =============================================================================
// Example 3: Configure Scaling Rules (HTTP, Event-Driven, Custom)
// =============================================================================
public class ConfigureScalingRules
{
    /// <summary>
    /// Creates a container app with multiple scaling rules.
    /// KEDA-based scaling supports Azure Service Bus, Event Hubs, and many more.
    /// </summary>
    public static ContainerAppScale CreateScalingConfiguration()
    {
        return new ContainerAppScale
        {
            MinReplicas = 0,  // Scale to zero when idle
            MaxReplicas = 30,
            Rules =
            {
                // HTTP scaling rule
                new ContainerAppScaleRule
                {
                    Name = "http-rule",
                    Http = new ContainerAppHttpScaleRule
                    {
                        Metadata =
                        {
                            { "concurrentRequests", "10" }
                        }
                    }
                },
                // Azure Service Bus queue scaling (KEDA)
                new ContainerAppScaleRule
                {
                    Name = "servicebus-rule",
                    Custom = new ContainerAppCustomScaleRule
                    {
                        CustomScaleRuleType = "azure-servicebus",
                        Metadata =
                        {
                            { "queueName", "my-queue" },
                            { "namespace", "my-servicebus-ns" },
                            { "messageCount", "5" }
                        },
                        Auth =
                        {
                            new ContainerAppScaleRuleAuth
                            {
                                SecretRef = "servicebus-connection",
                                TriggerParameter = "connection"
                            }
                        }
                    }
                },
                // Azure Queue Storage scaling (KEDA)
                new ContainerAppScaleRule
                {
                    Name = "queue-rule",
                    Custom = new ContainerAppCustomScaleRule
                    {
                        CustomScaleRuleType = "azure-queue",
                        Metadata =
                        {
                            { "queueName", "work-items" },
                            { "accountName", "mystorageaccount" },
                            { "queueLength", "10" }
                        },
                        Auth =
                        {
                            new ContainerAppScaleRuleAuth
                            {
                                SecretRef = "storage-connection",
                                TriggerParameter = "connection"
                            }
                        }
                    }
                }
            }
        };
    }
}

// =============================================================================
// Example 4: Manage Revisions and Traffic Splitting
// =============================================================================
public class ManageRevisions
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // Get existing container app
        ContainerAppResource containerApp = await resourceGroup
            .GetContainerAppAsync("my-web-app");

        // List all revisions
        Console.WriteLine("Revisions:");
        await foreach (ContainerAppRevisionResource revision in
            containerApp.GetContainerAppRevisions().GetAllAsync())
        {
            Console.WriteLine($"  Name: {revision.Data.Name}");
            Console.WriteLine($"  Active: {revision.Data.IsActive}");
            Console.WriteLine($"  Created: {revision.Data.CreatedOn}");
            Console.WriteLine($"  Traffic: {revision.Data.TrafficWeight}%");
            Console.WriteLine($"  Replicas: {revision.Data.Replicas}");
            Console.WriteLine($"  Health: {revision.Data.HealthState}");
            Console.WriteLine();
        }

        // Update the app to use Multiple revision mode with traffic splitting
        // This allows blue/green deployments
        var updatedData = containerApp.Data;
        updatedData.Configuration.ActiveRevisionsMode =
            ContainerAppActiveRevisionsMode.Multiple;

        // Split traffic between two revisions
        updatedData.Configuration.Ingress.Traffic.Clear();
        updatedData.Configuration.Ingress.Traffic.Add(
            new ContainerAppRevisionTrafficWeight
            {
                RevisionName = "my-web-app--v1",
                Weight = 80,
                Label = "stable"
            });
        updatedData.Configuration.Ingress.Traffic.Add(
            new ContainerAppRevisionTrafficWeight
            {
                RevisionName = "my-web-app--v2",
                Weight = 20,
                Label = "canary"
            });

        var operation = await resourceGroup
            .GetContainerApps()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                containerAppName: "my-web-app",
                data: updatedData);

        Console.WriteLine("Traffic splitting configured: 80% stable, 20% canary");

        // Deactivate an old revision
        ContainerAppRevisionResource oldRevision = await containerApp
            .GetContainerAppRevisionAsync("my-web-app--old-revision");
        await oldRevision.DeactivateRevisionAsync();
        Console.WriteLine("Old revision deactivated.");

        // Reactivate a revision
        await oldRevision.ActivateRevisionAsync();
        Console.WriteLine("Old revision reactivated.");
    }
}

// =============================================================================
// Example 5: Container App with Dapr Integration
// =============================================================================
public class CreateDaprApp
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";
        string environmentId =
            $"/subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}" +
            "/providers/Microsoft.App/managedEnvironments/my-container-env";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        var containerAppData = new ContainerAppData(
            new Azure.Core.AzureLocation("eastus"))
        {
            ManagedEnvironmentId = new ResourceIdentifier(environmentId),
            Configuration = new ContainerAppConfiguration
            {
                // Dapr configuration
                Dapr = new ContainerAppDaprConfiguration
                {
                    IsEnabled = true,
                    AppId = "order-service",
                    AppPort = 3000,
                    AppProtocol = ContainerAppProtocol.Http,
                    IsApiLoggingEnabled = true,
                    LogLevel = ContainerAppDaprLogLevel.Info
                },
                Ingress = new ContainerAppIngressConfiguration
                {
                    External = false, // Internal only (service-to-service via Dapr)
                    TargetPort = 3000,
                    Transport = ContainerAppIngressTransportMethod.Auto
                }
            },
            Template = new ContainerAppTemplate
            {
                Containers =
                {
                    new ContainerAppContainer
                    {
                        Name = "order-service",
                        Image = "myregistry.azurecr.io/order-service:v1",
                        Resources = new AppContainerResources
                        {
                            Cpu = 0.25,
                            Memory = "0.5Gi"
                        }
                    }
                },
                Scale = new ContainerAppScale
                {
                    MinReplicas = 1,
                    MaxReplicas = 5
                }
            }
        };

        var operation = await resourceGroup
            .GetContainerApps()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                containerAppName: "order-service",
                data: containerAppData);

        Console.WriteLine($"Dapr-enabled app created: {operation.Value.Data.Name}");
        Console.WriteLine($"Dapr App ID: " +
            $"{operation.Value.Data.Configuration.Dapr.AppId}");
    }
}

// =============================================================================
// Example 6: Container App Operations (List, Get, Delete)
// =============================================================================
public class ContainerAppOperations
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // List all container apps in the resource group
        Console.WriteLine("Container apps:");
        await foreach (ContainerAppResource app in
            resourceGroup.GetContainerApps().GetAllAsync())
        {
            Console.WriteLine($"  Name: {app.Data.Name}");
            Console.WriteLine($"  Location: {app.Data.Location}");
            Console.WriteLine($"  Latest Revision: {app.Data.LatestRevisionName}");
            Console.WriteLine($"  Provisioning State: {app.Data.ProvisioningState}");
            if (app.Data.Configuration?.Ingress != null)
            {
                Console.WriteLine($"  FQDN: {app.Data.Configuration.Ingress.Fqdn}");
                Console.WriteLine($"  External: {app.Data.Configuration.Ingress.External}");
            }
            Console.WriteLine();
        }

        // Get a specific container app
        ContainerAppResource specificApp = await resourceGroup
            .GetContainerAppAsync("my-web-app");
        Console.WriteLine($"App details: {specificApp.Data.Name}");

        // Delete a container app
        await specificApp.DeleteAsync(WaitUntil.Completed);
        Console.WriteLine("Container app deleted.");
    }
}
