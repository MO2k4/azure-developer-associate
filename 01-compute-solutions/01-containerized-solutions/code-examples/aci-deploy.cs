// =============================================================================
// Azure Container Instances (ACI) - C# SDK Examples
// NuGet packages required:
//   - Azure.ResourceManager.ContainerInstance
//   - Azure.Identity
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerInstance;
using Azure.ResourceManager.ContainerInstance.Models;
using Azure.ResourceManager.Resources;

namespace AciExamples;

// =============================================================================
// Example 1: Create a Simple Container Instance
// =============================================================================
public class CreateSimpleContainer
{
    public static async Task RunAsync()
    {
        // Authenticate using DefaultAzureCredential
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        // Get the resource group
        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";
        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // Define the container group
        var containerGroupData = new ContainerGroupData(
            location: new Azure.Core.AzureLocation("eastus"),
            containers: new List<ContainerInstanceContainer>
            {
                new ContainerInstanceContainer(
                    name: "mycontainer",
                    image: "mcr.microsoft.com/azuredocs/aci-helloworld",
                    resources: new ContainerResourceRequirements(
                        new ContainerResourceRequestsContent(
                            memoryInGB: 1.5,
                            cpu: 1.0)))
                {
                    Ports =
                    {
                        new ContainerPort(80)
                    }
                }
            },
            osType: ContainerInstanceOperatingSystemType.Linux)
        {
            IPAddress = new ContainerGroupIPAddress(
                ports: new List<ContainerGroupPort>
                {
                    new ContainerGroupPort(80) { Protocol = ContainerGroupNetworkProtocol.Tcp }
                },
                type: ContainerGroupIPAddressType.Public)
            {
                DnsNameLabel = "myapp-unique-dns"
            },
            RestartPolicy = ContainerGroupRestartPolicy.Always
        };

        // Create the container group
        var operation = await resourceGroup
            .GetContainerGroups()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                containerGroupName: "myContainerGroup",
                data: containerGroupData);

        ContainerGroupResource containerGroup = operation.Value;
        Console.WriteLine($"Container group created: {containerGroup.Data.Name}");
        Console.WriteLine($"FQDN: {containerGroup.Data.IPAddress.Fqdn}");
        Console.WriteLine($"IP: {containerGroup.Data.IPAddress.IP}");
        Console.WriteLine($"State: {containerGroup.Data.ProvisioningState}");
    }
}

// =============================================================================
// Example 2: Create Container with Environment Variables and Restart Policy
// =============================================================================
public class CreateContainerWithEnvVars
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

        // Create container with environment variables
        var container = new ContainerInstanceContainer(
            name: "worker-container",
            image: "myregistry.azurecr.io/worker:latest",
            resources: new ContainerResourceRequirements(
                new ContainerResourceRequestsContent(
                    memoryInGB: 2.0,
                    cpu: 1.0)))
        {
            // Regular environment variables
            EnvironmentVariables =
            {
                new ContainerEnvironmentVariable("QUEUE_NAME")
                {
                    Value = "processing-queue"
                },
                new ContainerEnvironmentVariable("MAX_RETRIES")
                {
                    Value = "3"
                },
                // Secure environment variable (value hidden from API responses and logs)
                new ContainerEnvironmentVariable("CONNECTION_STRING")
                {
                    SecureValue = "Server=tcp:myserver.database.windows.net;..."
                }
            }
        };

        var containerGroupData = new ContainerGroupData(
            location: new Azure.Core.AzureLocation("eastus"),
            containers: new List<ContainerInstanceContainer> { container },
            osType: ContainerInstanceOperatingSystemType.Linux)
        {
            // OnFailure: restart only if the container exits with non-zero exit code
            RestartPolicy = ContainerGroupRestartPolicy.OnFailure,

            // Pull image from ACR using managed identity
            ImageRegistryCredentials =
            {
                new ContainerGroupImageRegistryCredential("myregistry.azurecr.io")
                {
                    Identity = "<managed-identity-resource-id>"
                }
            }
        };

        var operation = await resourceGroup
            .GetContainerGroups()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                containerGroupName: "worker-group",
                data: containerGroupData);

        Console.WriteLine($"Container created with restart policy: " +
            $"{operation.Value.Data.RestartPolicy}");
    }
}

// =============================================================================
// Example 3: Create Container Group with Azure Files Volume Mount
// =============================================================================
public class CreateContainerWithVolumeMount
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

        // Container with a volume mount
        var container = new ContainerInstanceContainer(
            name: "file-processor",
            image: "myregistry.azurecr.io/processor:v1",
            resources: new ContainerResourceRequirements(
                new ContainerResourceRequestsContent(
                    memoryInGB: 1.5,
                    cpu: 1.0)))
        {
            Ports = { new ContainerPort(80) },
            // Mount the volume inside the container
            VolumeMounts =
            {
                new ContainerVolumeMount("datavolume", "/mnt/data")
                {
                    IsReadOnly = false
                }
            }
        };

        var containerGroupData = new ContainerGroupData(
            location: new Azure.Core.AzureLocation("eastus"),
            containers: new List<ContainerInstanceContainer> { container },
            osType: ContainerInstanceOperatingSystemType.Linux)
        {
            // Define the volume at the container group level
            Volumes =
            {
                new ContainerVolume("datavolume")
                {
                    AzureFile = new ContainerInstanceAzureFileVolume(
                        shareName: "myfileshare",
                        storageAccountName: "mystorageaccount")
                    {
                        StorageAccountKey = "<storage-account-key>"
                    }
                }
            },
            IPAddress = new ContainerGroupIPAddress(
                ports: new List<ContainerGroupPort>
                {
                    new ContainerGroupPort(80) { Protocol = ContainerGroupNetworkProtocol.Tcp }
                },
                type: ContainerGroupIPAddressType.Public),
            RestartPolicy = ContainerGroupRestartPolicy.Always
        };

        var operation = await resourceGroup
            .GetContainerGroups()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                containerGroupName: "processor-group",
                data: containerGroupData);

        Console.WriteLine($"Container group with volume mount created.");
    }
}

// =============================================================================
// Example 4: Multi-Container Group (Sidecar Pattern)
// =============================================================================
public class CreateMultiContainerGroup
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

        // Main application container
        var appContainer = new ContainerInstanceContainer(
            name: "web-app",
            image: "myregistry.azurecr.io/webapp:v1",
            resources: new ContainerResourceRequirements(
                new ContainerResourceRequestsContent(
                    memoryInGB: 1.0,
                    cpu: 0.5)))
        {
            Ports = { new ContainerPort(80) },
            VolumeMounts =
            {
                new ContainerVolumeMount("shared-logs", "/var/log/app")
            }
        };

        // Sidecar container for log shipping
        var sidecarContainer = new ContainerInstanceContainer(
            name: "log-shipper",
            image: "myregistry.azurecr.io/logshipper:v1",
            resources: new ContainerResourceRequirements(
                new ContainerResourceRequestsContent(
                    memoryInGB: 0.5,
                    cpu: 0.25)))
        {
            // Sidecar reads logs from the shared emptyDir volume
            VolumeMounts =
            {
                new ContainerVolumeMount("shared-logs", "/mnt/logs")
                {
                    IsReadOnly = true
                }
            }
        };

        var containerGroupData = new ContainerGroupData(
            location: new Azure.Core.AzureLocation("eastus"),
            containers: new List<ContainerInstanceContainer>
            {
                appContainer,
                sidecarContainer
            },
            osType: ContainerInstanceOperatingSystemType.Linux)
        {
            // emptyDir volume shared between containers
            Volumes =
            {
                new ContainerVolume("shared-logs")
                {
                    EmptyDir = BinaryData.FromObjectAsJson(new { })
                }
            },
            IPAddress = new ContainerGroupIPAddress(
                ports: new List<ContainerGroupPort>
                {
                    new ContainerGroupPort(80) { Protocol = ContainerGroupNetworkProtocol.Tcp }
                },
                type: ContainerGroupIPAddressType.Public)
            {
                DnsNameLabel = "myapp-multi"
            },
            RestartPolicy = ContainerGroupRestartPolicy.Always
        };

        var operation = await resourceGroup
            .GetContainerGroups()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                containerGroupName: "multi-container-group",
                data: containerGroupData);

        Console.WriteLine($"Multi-container group created.");
        Console.WriteLine($"Containers: {operation.Value.Data.Containers.Count}");
    }
}

// =============================================================================
// Example 5: Container Group Operations (Get Logs, Start, Stop, Delete)
// =============================================================================
public class ContainerGroupOperations
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";
        string containerGroupName = "myContainerGroup";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // Get the container group
        ContainerGroupResource containerGroup = await resourceGroup
            .GetContainerGroupAsync(containerGroupName);

        // Get container logs
        ContainerLogs logs = await containerGroup.GetLogsAsync(
            containerName: "mycontainer",
            tail: 50); // Get last 50 lines
        Console.WriteLine($"Container logs:\n{logs.Content}");

        // Stop the container group (all containers stop together)
        await containerGroup.StopAsync();
        Console.WriteLine("Container group stopped.");

        // Start the container group
        await containerGroup.StartAsync(WaitUntil.Completed);
        Console.WriteLine("Container group started.");

        // Restart the container group
        await containerGroup.RestartAsync(WaitUntil.Completed);
        Console.WriteLine("Container group restarted.");

        // Delete the container group
        await containerGroup.DeleteAsync(WaitUntil.Completed);
        Console.WriteLine("Container group deleted.");
    }
}

// =============================================================================
// Example 6: List All Container Groups in a Resource Group
// =============================================================================
public class ListContainerGroups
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

        Console.WriteLine("Container groups:");
        await foreach (ContainerGroupResource cg in
            resourceGroup.GetContainerGroups().GetAllAsync())
        {
            Console.WriteLine($"  Name: {cg.Data.Name}");
            Console.WriteLine($"  Location: {cg.Data.Location}");
            Console.WriteLine($"  OS Type: {cg.Data.OSType}");
            Console.WriteLine($"  State: {cg.Data.ProvisioningState}");
            Console.WriteLine($"  Containers: {cg.Data.Containers.Count}");
            if (cg.Data.IPAddress != null)
            {
                Console.WriteLine($"  IP: {cg.Data.IPAddress.IP}");
                Console.WriteLine($"  FQDN: {cg.Data.IPAddress.Fqdn}");
            }
            Console.WriteLine();
        }
    }
}
