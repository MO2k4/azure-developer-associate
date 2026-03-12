// =============================================================================
// Azure Container Registry (ACR) - C# SDK Examples
// NuGet packages required:
//   - Azure.Containers.ContainerRegistry
//   - Azure.Identity
// =============================================================================

using Azure;
using Azure.Containers.ContainerRegistry;
using Azure.Identity;

namespace AcrExamples;

// =============================================================================
// Example 1: Authenticate and List Repositories
// =============================================================================
public class ListRepositories
{
    public static async Task RunAsync()
    {
        // Create a ContainerRegistryClient using DefaultAzureCredential
        // DefaultAzureCredential tries multiple auth methods: environment, managed identity,
        // Visual Studio, Azure CLI, etc.
        string registryUrl = "https://myregistry.azurecr.io";
        var client = new ContainerRegistryClient(
            new Uri(registryUrl),
            new DefaultAzureCredential());

        // List all repositories in the registry
        Console.WriteLine("Repositories in registry:");
        await foreach (string repositoryName in client.GetRepositoryNamesAsync())
        {
            Console.WriteLine($"  - {repositoryName}");
        }
    }
}

// =============================================================================
// Example 2: List Tags for a Repository
// =============================================================================
public class ListTags
{
    public static async Task RunAsync()
    {
        string registryUrl = "https://myregistry.azurecr.io";
        var client = new ContainerRegistryClient(
            new Uri(registryUrl),
            new DefaultAzureCredential());

        // Get a specific repository
        ContainerRepository repository = client.GetRepository("myapp");

        // Get repository properties
        ContainerRepositoryProperties properties = await repository.GetPropertiesAsync();
        Console.WriteLine($"Repository: {properties.Name}");
        Console.WriteLine($"Registry:   {properties.RegistryLoginServer}");
        Console.WriteLine($"Created:    {properties.CreatedOn}");

        // List all manifests (image tags) in the repository
        // Order by LastUpdatedOn descending to get the most recent first
        Console.WriteLine("\nTags:");
        await foreach (ArtifactManifestProperties manifest in
            repository.GetAllManifestPropertiesAsync(
                orderBy: ArtifactManifestOrder.LastUpdatedOnDescending))
        {
            Console.WriteLine($"  Digest: {manifest.Digest}");
            Console.WriteLine($"  Tags:   {string.Join(", ", manifest.Tags)}");
            Console.WriteLine($"  Size:   {manifest.SizeInBytes} bytes");
            Console.WriteLine($"  Last updated: {manifest.LastUpdatedOn}");
            Console.WriteLine();
        }
    }
}

// =============================================================================
// Example 3: Get Manifest Properties and Configure Tag Mutability
// =============================================================================
public class ManageArtifacts
{
    public static async Task RunAsync()
    {
        string registryUrl = "https://myregistry.azurecr.io";
        var client = new ContainerRegistryClient(
            new Uri(registryUrl),
            new DefaultAzureCredential());

        // Get a specific artifact by tag
        RegistryArtifact artifact = client.GetArtifact("myapp", "v1.0");

        // Get artifact properties
        ArtifactManifestProperties manifestProperties =
            await artifact.GetManifestPropertiesAsync();
        Console.WriteLine($"Digest: {manifestProperties.Digest}");
        Console.WriteLine($"Size: {manifestProperties.SizeInBytes}");

        // Make a tag immutable (prevent overwrites)
        // Useful for production images to ensure tag stability
        await artifact.UpdateTagPropertiesAsync("v1.0",
            new ArtifactTagProperties()
            {
                CanWrite = false,
                CanDelete = false
            });
        Console.WriteLine("Tag v1.0 is now immutable.");
    }
}

// =============================================================================
// Example 4: Delete Images (Cleanup Old Tags)
// =============================================================================
public class CleanupImages
{
    public static async Task RunAsync()
    {
        string registryUrl = "https://myregistry.azurecr.io";
        var client = new ContainerRegistryClient(
            new Uri(registryUrl),
            new DefaultAzureCredential());

        ContainerRepository repository = client.GetRepository("myapp");

        // Delete manifests older than 30 days, keeping tagged images
        DateTimeOffset cutoffDate = DateTimeOffset.UtcNow.AddDays(-30);

        await foreach (ArtifactManifestProperties manifest in
            repository.GetAllManifestPropertiesAsync(
                orderBy: ArtifactManifestOrder.LastUpdatedOnAscending))
        {
            // Only delete untagged manifests older than the cutoff
            if (manifest.Tags.Count == 0 && manifest.LastUpdatedOn < cutoffDate)
            {
                Console.WriteLine($"Deleting digest: {manifest.Digest}");
                RegistryArtifact artifact = client.GetArtifact("myapp", manifest.Digest);
                await artifact.DeleteAsync();
            }
        }

        Console.WriteLine("Cleanup complete.");
    }
}

// =============================================================================
// Example 5: Pull/Push Images Using ACR Content Client
// Working with blob and manifest content programmatically
// =============================================================================
public class ContentOperations
{
    public static async Task RunAsync()
    {
        string registryUrl = "https://myregistry.azurecr.io";

        // ContainerRegistryContentClient is used for blob and manifest operations
        var contentClient = new ContainerRegistryContentClient(
            new Uri(registryUrl),
            "myapp",
            new DefaultAzureCredential());

        // --- Upload a blob (layer) ---
        BinaryData layerContent = BinaryData.FromString("Hello, ACR!");
        UploadRegistryBlobResult uploadResult =
            await contentClient.UploadBlobAsync(layerContent);
        Console.WriteLine($"Uploaded blob digest: {uploadResult.Digest}");
        Console.WriteLine($"Uploaded blob size:   {uploadResult.SizeInBytes}");

        // --- Download a blob by digest ---
        DownloadRegistryBlobResult downloadResult =
            await contentClient.DownloadBlobContentAsync(uploadResult.Digest);
        Console.WriteLine($"Downloaded blob content: {downloadResult.Content}");

        // --- Set a manifest (tag an image) ---
        // In practice, you would construct a valid OCI manifest
        // This demonstrates the API pattern
        OciImageManifest manifest = new OciImageManifest()
        {
            SchemaVersion = 2
        };
        SetManifestResult setResult =
            await contentClient.SetManifestAsync(manifest, "latest");
        Console.WriteLine($"Manifest digest: {setResult.Digest}");

        // --- Download a manifest by tag ---
        GetManifestResult getResult =
            await contentClient.GetManifestAsync("latest");
        Console.WriteLine($"Manifest media type: {getResult.MediaType}");
    }
}

// =============================================================================
// Example 6: Building Images with ACR Tasks (using Azure CLI via Process)
// Note: There is no direct SDK for ACR Tasks build operations.
// Use Azure CLI or REST API for triggering builds.
// =============================================================================
public class AcrBuildWithCli
{
    /// <summary>
    /// Demonstrates triggering an ACR quick build using Azure CLI.
    /// In production, you would typically use Azure DevOps pipelines,
    /// GitHub Actions, or ACR Task triggers instead.
    /// </summary>
    public static async Task RunQuickBuildAsync()
    {
        // Quick build: sends local Dockerfile + context to ACR for building
        // Equivalent to: az acr build --registry myregistry --image myapp:v1 .
        var processInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "az",
            Arguments = "acr build --registry myregistry --image myapp:v1 .",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = System.Diagnostics.Process.Start(processInfo);
        if (process != null)
        {
            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            Console.WriteLine($"Build output: {output}");
            if (!string.IsNullOrEmpty(error))
                Console.WriteLine($"Build errors: {error}");
        }
    }

    /// <summary>
    /// Create a scheduled ACR Task that rebuilds when the base image updates.
    /// </summary>
    public static void ShowTaskCreationCommand()
    {
        // This CLI command creates a recurring ACR Task:
        // az acr task create \
        //   --registry myregistry \
        //   --name mytask \
        //   --image myapp:{{.Run.ID}} \
        //   --context https://github.com/myorg/myrepo.git \
        //   --file Dockerfile \
        //   --git-access-token <PAT> \
        //   --base-image-trigger-enabled true \
        //   --commit-trigger-enabled true

        Console.WriteLine("ACR Tasks are configured via Azure CLI or ARM/Bicep templates.");
        Console.WriteLine("See hands-on-lab.md for step-by-step examples.");
    }
}
