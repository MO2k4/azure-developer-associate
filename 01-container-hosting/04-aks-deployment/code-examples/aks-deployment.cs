// =============================================================================
// AKS Deployment - C# SDK Examples
// NuGet packages required:
//   - Azure.ResourceManager.ContainerService
//   - Azure.Identity
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerService;
using Azure.ResourceManager.ContainerService.Models;
using Azure.ResourceManager.Resources;

namespace AksDeploymentExamples;

// =============================================================================
// Example 1: Create an AKS Cluster
// =============================================================================
public class CreateAksCluster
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

        // Define the AKS cluster
        var clusterData = new ContainerServiceManagedClusterData(
            new Azure.Core.AzureLocation("eastus"))
        {
            // Use managed identity (recommended over service principal)
            Identity = new Azure.ResourceManager.Models.ManagedServiceIdentity(
                Azure.ResourceManager.Models.ManagedServiceIdentityType.SystemAssigned),

            // DNS prefix for the cluster API server
            DnsPrefix = "myaks",

            // Kubernetes version
            KubernetesVersion = "1.29.0",

            // Default agent pool (node pool)
            AgentPoolProfiles =
            {
                new ManagedClusterAgentPoolProfile("nodepool1")
                {
                    Count = 3,
                    VmSize = "Standard_DS2_v2",
                    Mode = AgentPoolMode.System,
                    OSSku = ContainerServiceOSSku.Ubuntu,
                    // Enable cluster autoscaler
                    EnableAutoScaling = true,
                    MinCount = 1,
                    MaxCount = 5,
                    // Availability zones for high availability
                    AvailabilityZones = { "1", "2", "3" },
                    MaxPods = 110
                }
            },

            // Network profile
            NetworkProfile = new ContainerServiceNetworkProfile
            {
                NetworkPlugin = ContainerServiceNetworkPlugin.Kubenet,
                ServiceCidr = "10.0.0.0/16",
                DnsServiceIP = System.Net.IPAddress.Parse("10.0.0.10"),
                LoadBalancerSku = ContainerServiceLoadBalancerSku.Standard
            }
        };

        var operation = await resourceGroup
            .GetContainerServiceManagedClusters()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                resourceName: "myAKSCluster",
                data: clusterData);

        var cluster = operation.Value;
        Console.WriteLine($"AKS cluster created: {cluster.Data.Name}");
        Console.WriteLine($"Kubernetes version: {cluster.Data.KubernetesVersion}");
        Console.WriteLine($"FQDN: {cluster.Data.Fqdn}");
        Console.WriteLine($"Node count: {cluster.Data.AgentPoolProfiles[0].Count}");
    }
}

// =============================================================================
// Example 2: Get Cluster Credentials (kubeconfig)
// =============================================================================
public class GetClusterCredentials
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

        // Get user credentials (standard RBAC access)
        var userCredentials = await cluster.GetClusterUserCredentialsAsync();
        foreach (var kubeconfig in userCredentials.Value.Kubeconfigs)
        {
            string kubeconfigContent = System.Text.Encoding.UTF8
                .GetString(kubeconfig.Value);
            Console.WriteLine("User kubeconfig retrieved.");
            Console.WriteLine($"Kubeconfig name: {kubeconfig.Name}");

            // Write to file
            string kubeconfigPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".kube", "config");
            await File.WriteAllTextAsync(kubeconfigPath, kubeconfigContent);
            Console.WriteLine($"Kubeconfig written to: {kubeconfigPath}");
        }

        // Get admin credentials (bypasses RBAC -- use with caution)
        var adminCredentials = await cluster.GetClusterAdminCredentialsAsync();
        Console.WriteLine("Admin kubeconfig retrieved.");
    }
}

// =============================================================================
// Example 3: Manage Node Pools (Add User Pool, Scale)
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

        // Add a user node pool for application workloads
        var userPoolData = new ContainerServiceAgentPoolData
        {
            Count = 2,
            VmSize = "Standard_D4s_v3",
            Mode = AgentPoolMode.User,
            OSSku = ContainerServiceOSSku.Ubuntu,
            EnableAutoScaling = true,
            MinCount = 1,
            MaxCount = 10,
            MaxPods = 110,
            // Labels for node selection in pod specs
            NodeLabels =
            {
                { "workload-type", "compute-intensive" }
            }
        };

        var poolOperation = await cluster
            .GetContainerServiceAgentPools()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                agentPoolName: "userpool",
                data: userPoolData);

        Console.WriteLine($"User node pool created: {poolOperation.Value.Data.Name}");
        Console.WriteLine($"VM size: {poolOperation.Value.Data.VmSize}");
        Console.WriteLine($"Node count: {poolOperation.Value.Data.Count}");

        // List all node pools
        Console.WriteLine("\nAll node pools:");
        await foreach (var pool in cluster.GetContainerServiceAgentPools().GetAllAsync())
        {
            Console.WriteLine($"  {pool.Data.Name}: mode={pool.Data.Mode}, " +
                $"count={pool.Data.Count}, vmSize={pool.Data.VmSize}");
        }
    }
}

// =============================================================================
// Example 4: Attach ACR to AKS Cluster
// =============================================================================
public class AttachAcrToAks
{
    public static async Task RunAsync()
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "<subscription-id>";
        string resourceGroupName = "myResourceGroup";
        string acrResourceId =
            $"/subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}" +
            "/providers/Microsoft.ContainerRegistry/registries/myACR";

        ResourceGroupResource resourceGroup = await armClient
            .GetSubscriptionResource(new ResourceIdentifier(
                $"/subscriptions/{subscriptionId}"))
            .GetResourceGroupAsync(resourceGroupName);

        // Get the AKS cluster
        ContainerServiceManagedClusterResource cluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Get the cluster's managed identity principal ID
        string principalId = cluster.Data.IdentityProfile != null &&
            cluster.Data.IdentityProfile.ContainsKey("kubeletidentity")
            ? cluster.Data.IdentityProfile["kubeletidentity"].ObjectId.ToString()
            : cluster.Data.Identity.PrincipalId.ToString();

        Console.WriteLine($"Cluster identity principal ID: {principalId}");

        // Note: To complete the ACR attachment, you would assign the AcrPull role
        // to the cluster's identity on the ACR resource. In practice, use:
        //   az aks update --attach-acr myACR
        // The SDK equivalent requires Azure.ResourceManager.Authorization
        // to create a role assignment.

        Console.WriteLine("Use 'az aks update --attach-acr myACR' for the simplest " +
            "ACR attachment. The SDK requires creating a role assignment " +
            "with the AcrPull role.");
    }
}

// =============================================================================
// Example 5: List and Manage AKS Clusters
// =============================================================================
public class AksClusterOperations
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

        // List all AKS clusters in the resource group
        Console.WriteLine("AKS clusters:");
        await foreach (var cluster in
            resourceGroup.GetContainerServiceManagedClusters().GetAllAsync())
        {
            Console.WriteLine($"  Name: {cluster.Data.Name}");
            Console.WriteLine($"  Location: {cluster.Data.Location}");
            Console.WriteLine($"  Kubernetes version: {cluster.Data.KubernetesVersion}");
            Console.WriteLine($"  Provisioning state: {cluster.Data.ProvisioningState}");
            Console.WriteLine($"  FQDN: {cluster.Data.Fqdn}");
            Console.WriteLine($"  Node pools: {cluster.Data.AgentPoolProfiles.Count}");
            foreach (var pool in cluster.Data.AgentPoolProfiles)
            {
                Console.WriteLine($"    - {pool.Name}: {pool.Count} x {pool.VmSize}");
            }
            Console.WriteLine();
        }

        // Get a specific cluster
        ContainerServiceManagedClusterResource myCluster = await resourceGroup
            .GetContainerServiceManagedClusterAsync("myAKSCluster");

        // Stop the cluster (saves costs -- control plane is deallocated)
        await myCluster.StopAsync(WaitUntil.Completed);
        Console.WriteLine("Cluster stopped.");

        // Start the cluster
        await myCluster.StartAsync(WaitUntil.Completed);
        Console.WriteLine("Cluster started.");

        // Upgrade the cluster
        var upgradeData = myCluster.Data;
        upgradeData.KubernetesVersion = "1.30.0";
        await resourceGroup
            .GetContainerServiceManagedClusters()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                resourceName: "myAKSCluster",
                data: upgradeData);
        Console.WriteLine("Cluster upgraded to 1.30.0.");

        // Delete the cluster
        await myCluster.DeleteAsync(WaitUntil.Completed);
        Console.WriteLine("Cluster deleted.");
    }
}

// =============================================================================
// Example 6: Deploy to AKS Using Kubernetes Client (KubernetesClient)
// =============================================================================
// NuGet package: KubernetesClient
// This shows how to interact with the Kubernetes API from C#

/*
using k8s;
using k8s.Models;

public class KubernetesDeployment
{
    public static async Task RunAsync()
    {
        // Load kubeconfig (after running az aks get-credentials)
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new Kubernetes(config);

        // Create a Deployment
        var deployment = new V1Deployment
        {
            Metadata = new V1ObjectMeta
            {
                Name = "myapp",
                Labels = new Dictionary<string, string> { { "app", "myapp" } }
            },
            Spec = new V1DeploymentSpec
            {
                Replicas = 3,
                Selector = new V1LabelSelector
                {
                    MatchLabels = new Dictionary<string, string> { { "app", "myapp" } }
                },
                Template = new V1PodTemplateSpec
                {
                    Metadata = new V1ObjectMeta
                    {
                        Labels = new Dictionary<string, string> { { "app", "myapp" } }
                    },
                    Spec = new V1PodSpec
                    {
                        Containers = new List<V1Container>
                        {
                            new V1Container
                            {
                                Name = "myapp",
                                Image = "myacr.azurecr.io/myapp:v1",
                                Ports = new List<V1ContainerPort>
                                {
                                    new V1ContainerPort(80)
                                },
                                Resources = new V1ResourceRequirements
                                {
                                    Requests = new Dictionary<string, ResourceQuantity>
                                    {
                                        { "cpu", new ResourceQuantity("250m") },
                                        { "memory", new ResourceQuantity("128Mi") }
                                    },
                                    Limits = new Dictionary<string, ResourceQuantity>
                                    {
                                        { "cpu", new ResourceQuantity("500m") },
                                        { "memory", new ResourceQuantity("256Mi") }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };

        var createdDeployment = await client.CreateNamespacedDeploymentAsync(
            deployment, "default");
        Console.WriteLine($"Deployment created: {createdDeployment.Metadata.Name}");

        // Create a LoadBalancer Service
        var service = new V1Service
        {
            Metadata = new V1ObjectMeta { Name = "myapp-service" },
            Spec = new V1ServiceSpec
            {
                Type = "LoadBalancer",
                Selector = new Dictionary<string, string> { { "app", "myapp" } },
                Ports = new List<V1ServicePort>
                {
                    new V1ServicePort
                    {
                        Protocol = "TCP",
                        Port = 80,
                        TargetPort = 80
                    }
                }
            }
        };

        var createdService = await client.CreateNamespacedServiceAsync(
            service, "default");
        Console.WriteLine($"Service created: {createdService.Metadata.Name}");

        // List pods
        var pods = await client.ListNamespacedPodAsync("default",
            labelSelector: "app=myapp");
        Console.WriteLine($"\nPods ({pods.Items.Count}):");
        foreach (var pod in pods.Items)
        {
            Console.WriteLine($"  {pod.Metadata.Name}: " +
                $"{pod.Status.Phase}");
        }

        // Scale the deployment
        var scale = await client.ReadNamespacedDeploymentScaleAsync(
            "myapp", "default");
        scale.Spec.Replicas = 5;
        await client.ReplaceNamespacedDeploymentScaleAsync(
            scale, "myapp", "default");
        Console.WriteLine("\nDeployment scaled to 5 replicas.");
    }
}
*/
