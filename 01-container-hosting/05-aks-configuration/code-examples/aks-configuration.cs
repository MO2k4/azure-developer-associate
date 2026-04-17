// =============================================================================
// AKS Configuration - C# SDK Examples (Kubernetes Client)
// NuGet packages required:
//   - KubernetesClient
//   - Azure.Identity
//   - Azure.ResourceManager.ContainerService
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerService;
using Azure.ResourceManager.ContainerService.Models;
using Azure.ResourceManager.Resources;

namespace AksConfigurationExamples;

// =============================================================================
// Example 1: Manage Node Pools with Labels and Taints
// =============================================================================
public class ManageNodePools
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

        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Add a user node pool with labels and taints
        var userPoolData = new ContainerServiceAgentPoolData
        {
            Count = 2,
            VmSize = "Standard_D4s_v3",
            Mode = AgentPoolMode.User,
            OSSku = ContainerServiceOSSku.Ubuntu,
            EnableAutoScaling = true,
            MinCount = 1,
            MaxCount = 5,
            MaxPods = 110,
            // Node labels for nodeSelector targeting
            NodeLabels =
            {
                { "workload-type", "compute" },
                { "team", "backend" }
            },
            // Node taints to repel non-matching pods
            NodeTaints =
            {
                "dedicated=backend:NoSchedule"
            }
        };

        var operation = await cluster
            .GetContainerServiceAgentPools()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                agentPoolName: "backendpool",
                data: userPoolData);

        Console.WriteLine($"Node pool created: {operation.Value.Data.Name}");
        Console.WriteLine($"Labels: {string.Join(", ",
            operation.Value.Data.NodeLabels.Select(l => $"{l.Key}={l.Value}"))}");
        Console.WriteLine($"Taints: {string.Join(", ",
            operation.Value.Data.NodeTaints)}");

        // List all node pools
        Console.WriteLine("\nAll node pools:");
        await foreach (var pool in cluster.GetContainerServiceAgentPools().GetAllAsync())
        {
            Console.WriteLine($"  {pool.Data.Name}:");
            Console.WriteLine($"    Mode: {pool.Data.Mode}");
            Console.WriteLine($"    VM Size: {pool.Data.VmSize}");
            Console.WriteLine($"    Count: {pool.Data.Count}");
            Console.WriteLine($"    Autoscaling: {pool.Data.EnableAutoScaling}");
            if (pool.Data.NodeLabels.Any())
            {
                Console.WriteLine($"    Labels: {string.Join(", ",
                    pool.Data.NodeLabels.Select(l => $"{l.Key}={l.Value}"))}");
            }
            if (pool.Data.NodeTaints.Any())
            {
                Console.WriteLine($"    Taints: {string.Join(", ",
                    pool.Data.NodeTaints)}");
            }
        }
    }
}

// =============================================================================
// Example 2: Enable Key Vault Secrets Store CSI Driver
// =============================================================================
public class EnableKeyVaultIntegration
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

        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Enable the Azure Key Vault Secrets Provider add-on
        var clusterData = cluster.Data;

        // Ensure AddonProfiles dictionary exists
        if (clusterData.AddonProfiles == null)
        {
            clusterData.AddonProfiles = new Dictionary<string,
                ManagedClusterAddonProfile>();
        }

        clusterData.AddonProfiles["azureKeyvaultSecretsProvider"] =
            new ManagedClusterAddonProfile(isEnabled: true)
            {
                Config =
                {
                    { "enableSecretRotation", "true" },
                    { "rotationPollInterval", "2m" }
                }
            };

        var operation = await resourceGroup
            .GetContainerServiceManagedClusters()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                resourceName: "myAKSCluster",
                data: clusterData);

        Console.WriteLine("Key Vault Secrets Provider add-on enabled.");
        Console.WriteLine("Secret rotation: enabled (poll interval: 2m)");
    }
}

// =============================================================================
// Example 3: Working with Kubernetes ConfigMaps (KubernetesClient)
// =============================================================================
/*
using k8s;
using k8s.Models;

public class ConfigMapOperations
{
    public static async Task RunAsync()
    {
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new Kubernetes(config);

        // Create a ConfigMap
        var configMap = new V1ConfigMap
        {
            Metadata = new V1ObjectMeta { Name = "app-config" },
            Data = new Dictionary<string, string>
            {
                { "DATABASE_HOST", "mydb.database.azure.com" },
                { "LOG_LEVEL", "Information" },
                { "MAX_CONNECTIONS", "100" },
                { "appsettings.json", @"{
  ""Logging"": { ""LogLevel"": { ""Default"": ""Information"" } },
  ""AllowedHosts"": ""*""
}" }
            }
        };

        var created = await client.CreateNamespacedConfigMapAsync(
            configMap, "default");
        Console.WriteLine($"ConfigMap created: {created.Metadata.Name}");

        // Read a ConfigMap
        var existing = await client.ReadNamespacedConfigMapAsync(
            "app-config", "default");
        Console.WriteLine("ConfigMap data:");
        foreach (var kvp in existing.Data)
        {
            Console.WriteLine($"  {kvp.Key}: {kvp.Value}");
        }

        // Update a ConfigMap
        existing.Data["LOG_LEVEL"] = "Debug";
        var updated = await client.ReplaceNamespacedConfigMapAsync(
            existing, "app-config", "default");
        Console.WriteLine($"\nConfigMap updated. LOG_LEVEL={updated.Data["LOG_LEVEL"]}");

        // Delete a ConfigMap
        await client.DeleteNamespacedConfigMapAsync("app-config", "default");
        Console.WriteLine("ConfigMap deleted.");
    }
}
*/

// =============================================================================
// Example 4: Working with Kubernetes Secrets (KubernetesClient)
// =============================================================================
/*
using k8s;
using k8s.Models;

public class SecretOperations
{
    public static async Task RunAsync()
    {
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new Kubernetes(config);

        // Create a Secret
        var secret = new V1Secret
        {
            Metadata = new V1ObjectMeta { Name = "db-credentials" },
            Type = "Opaque",
            StringData = new Dictionary<string, string>
            {
                // StringData accepts plain text; Kubernetes base64-encodes it
                { "username", "admin" },
                { "password", "P@ssw0rd123!" },
                { "connection-string",
                    "Server=tcp:mydb.database.azure.com;Database=mydb;" +
                    "User ID=admin;Password=P@ssw0rd123!" }
            }
        };

        var created = await client.CreateNamespacedSecretAsync(
            secret, "default");
        Console.WriteLine($"Secret created: {created.Metadata.Name}");

        // Read and decode a Secret
        var existing = await client.ReadNamespacedSecretAsync(
            "db-credentials", "default");
        Console.WriteLine("Secret data (decoded):");
        foreach (var kvp in existing.Data)
        {
            string decoded = System.Text.Encoding.UTF8.GetString(kvp.Value);
            Console.WriteLine($"  {kvp.Key}: {decoded}");
        }

        // Delete a Secret
        await client.DeleteNamespacedSecretAsync("db-credentials", "default");
        Console.WriteLine("Secret deleted.");
    }
}
*/

// =============================================================================
// Example 5: Working with PersistentVolumeClaims (KubernetesClient)
// =============================================================================
/*
using k8s;
using k8s.Models;

public class PvcOperations
{
    public static async Task RunAsync()
    {
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new Kubernetes(config);

        // Create a PVC using Azure Disk
        var pvc = new V1PersistentVolumeClaim
        {
            Metadata = new V1ObjectMeta { Name = "data-pvc" },
            Spec = new V1PersistentVolumeClaimSpec
            {
                AccessModes = new List<string> { "ReadWriteOnce" },
                StorageClassName = "managed-csi",
                Resources = new V1VolumeResourceRequirements
                {
                    Requests = new Dictionary<string, ResourceQuantity>
                    {
                        { "storage", new ResourceQuantity("10Gi") }
                    }
                }
            }
        };

        var created = await client.CreateNamespacedPersistentVolumeClaimAsync(
            pvc, "default");
        Console.WriteLine($"PVC created: {created.Metadata.Name}");
        Console.WriteLine($"Status: {created.Status.Phase}");

        // Create a pod that uses the PVC
        var pod = new V1Pod
        {
            Metadata = new V1ObjectMeta { Name = "storage-app" },
            Spec = new V1PodSpec
            {
                Containers = new List<V1Container>
                {
                    new V1Container
                    {
                        Name = "app",
                        Image = "myacr.azurecr.io/myapp:v1",
                        VolumeMounts = new List<V1VolumeMount>
                        {
                            new V1VolumeMount
                            {
                                Name = "data-volume",
                                MountPath = "/data"
                            }
                        }
                    }
                },
                Volumes = new List<V1Volume>
                {
                    new V1Volume
                    {
                        Name = "data-volume",
                        PersistentVolumeClaim = new V1PersistentVolumeClaimVolumeSource
                        {
                            ClaimName = "data-pvc"
                        }
                    }
                }
            }
        };

        await client.CreateNamespacedPodAsync(pod, "default");
        Console.WriteLine("Pod with PVC created.");

        // List PVCs
        var pvcs = await client.ListNamespacedPersistentVolumeClaimAsync("default");
        Console.WriteLine("\nPersistentVolumeClaims:");
        foreach (var p in pvcs.Items)
        {
            Console.WriteLine($"  {p.Metadata.Name}: " +
                $"status={p.Status.Phase}, " +
                $"class={p.Spec.StorageClassName}, " +
                $"capacity={p.Status.Capacity?["storage"]}");
        }
    }
}
*/
