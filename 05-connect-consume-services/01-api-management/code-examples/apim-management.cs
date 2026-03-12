// Azure API Management - C# SDK Examples
// AZ-204 Exam Study Material
//
// NuGet packages required:
//   Azure.Identity
//   Azure.ResourceManager
//   Azure.ResourceManager.ApiManagement

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.ApiManagement;
using Azure.ResourceManager.ApiManagement.Models;
using Azure.ResourceManager.Resources;

// ============================================================
// EXAMPLE 1: Creating an APIM Instance
// ============================================================

public static class ApimInstanceManagement
{
    public static async Task CreateApimInstanceAsync()
    {
        // Authenticate using DefaultAzureCredential
        // This supports managed identity, VS credentials, CLI credentials, etc.
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        string subscriptionId = "your-subscription-id";
        string resourceGroupName = "rg-apim-demo";
        string serviceName = "apim-demo-instance";
        string location = "eastus";

        // Get the resource group
        SubscriptionResource subscription = await armClient.GetDefaultSubscriptionAsync();
        ResourceGroupResource resourceGroup = await subscription
            .GetResourceGroups()
            .GetAsync(resourceGroupName);

        // Define the APIM instance configuration
        var apimData = new ApiManagementServiceData(new Azure.Core.AzureLocation(location))
        {
            PublisherEmail = "admin@contoso.com",
            PublisherName = "Contoso",
            Sku = new ApiManagementServiceSkuProperties(
                ApiManagementServiceSkuType.Developer, // Tier: Developer for non-production
                capacity: 1
            ),
            // Optional: Enable managed identity
            Identity = new Azure.ResourceManager.Models.ManagedServiceIdentity(
                Azure.ResourceManager.Models.ManagedServiceIdentityType.SystemAssigned
            ),
        };

        // Create the APIM instance (this is a long-running operation, ~30-60 minutes)
        Console.WriteLine("Creating APIM instance... This may take 30-60 minutes.");
        var apimCollection = resourceGroup.GetApiManagementServices();
        var operation = await apimCollection.CreateOrUpdateAsync(
            WaitUntil.Completed,
            serviceName,
            apimData
        );

        ApiManagementServiceResource apimInstance = operation.Value;
        Console.WriteLine($"APIM instance created: {apimInstance.Data.Name}");
        Console.WriteLine($"Gateway URL: {apimInstance.Data.GatewayUri}");
        Console.WriteLine($"Developer Portal: {apimInstance.Data.DeveloperPortalUri}");
        Console.WriteLine($"Management API: {apimInstance.Data.ManagementApiUri}");
    }
}


// ============================================================
// EXAMPLE 2: Importing APIs
// ============================================================

public static class ApiImportManagement
{
    public static async Task ImportApiFromOpenApiAsync(
        ApiManagementServiceResource apimInstance)
    {
        string apiId = "petstore-api";

        // Define the API to import from an OpenAPI specification
        var apiData = new ApiCreateOrUpdateContent
        {
            // Import from OpenAPI (Swagger) URL
            Format = ContentFormat.OpenApiLink,
            Value = "https://petstore3.swagger.io/api/v3/openapi.json",

            // API configuration
            DisplayName = "Pet Store API",
            Description = "A sample Pet Store API imported from OpenAPI spec",
            Path = "petstore",               // URL suffix on the gateway
            ServiceUri = new Uri("https://petstore3.swagger.io/api/v3"),

            // Protocols
            Protocols = { ApiOperationInvokableProtocol.Https },

            // Subscription required
            IsSubscriptionRequired = true,
            SubscriptionKeyParameterNames = new SubscriptionKeyParameterNamesContract
            {
                Header = "Ocp-Apim-Subscription-Key",
                Query = "subscription-key"
            },

            // API type
            ApiType = ApiType.Http,
        };

        var apiCollection = apimInstance.GetApis();
        var result = await apiCollection.CreateOrUpdateAsync(
            WaitUntil.Completed,
            apiId,
            apiData
        );

        Console.WriteLine($"API imported: {result.Value.Data.DisplayName}");
        Console.WriteLine($"API path: {result.Value.Data.Path}");
    }

    public static async Task ImportApiFromWsdlAsync(
        ApiManagementServiceResource apimInstance)
    {
        string apiId = "calculator-soap-api";

        // Import a SOAP API from WSDL
        var apiData = new ApiCreateOrUpdateContent
        {
            Format = ContentFormat.WsdlLink,
            Value = "http://www.dneonline.com/calculator.asmx?wsdl",
            DisplayName = "Calculator SOAP API",
            Path = "calculator",
            SoapApiType = SoapApiType.SoapPassThrough,  // or SoapToRest
            Protocols = { ApiOperationInvokableProtocol.Https },
            // WSDL-specific: specify the service and endpoint
            WsdlSelector = new ApiCreateOrUpdatePropertiesWsdlSelector
            {
                WsdlServiceName = "Calculator",
                WsdlEndpointName = "CalculatorSoap"
            }
        };

        var result = await apimInstance.GetApis().CreateOrUpdateAsync(
            WaitUntil.Completed,
            apiId,
            apiData
        );

        Console.WriteLine($"SOAP API imported: {result.Value.Data.DisplayName}");
    }

    public static async Task ListAllApisAsync(
        ApiManagementServiceResource apimInstance)
    {
        Console.WriteLine("APIs in APIM instance:");
        await foreach (var api in apimInstance.GetApis().GetAllAsync())
        {
            Console.WriteLine($"  - {api.Data.DisplayName} (Path: /{api.Data.Path})");
            Console.WriteLine($"    Service URL: {api.Data.ServiceUri}");
            Console.WriteLine($"    Subscription required: {api.Data.IsSubscriptionRequired}");

            // List operations for this API
            await foreach (var operation in api.GetApiOperations().GetAllAsync())
            {
                Console.WriteLine($"      {operation.Data.Method} {operation.Data.UrlTemplate} - {operation.Data.DisplayName}");
            }
        }
    }
}


// ============================================================
// EXAMPLE 3: Managing Subscriptions
// ============================================================

public static class SubscriptionManagement
{
    public static async Task CreateSubscriptionAsync(
        ApiManagementServiceResource apimInstance)
    {
        string subscriptionId = "sub-developer-01";

        // Create a subscription scoped to all APIs
        var subscriptionData = new ApiManagementSubscriptionCreateOrUpdateContent
        {
            DisplayName = "Developer Subscription",
            // Scope options:
            // All APIs: /apis
            // Single API: /apis/{api-id}
            // Product: /products/{product-id}
            Scope = "/apis",
            State = SubscriptionState.Active,
            AllowTracing = true
        };

        var result = await apimInstance.GetApiManagementSubscriptions()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                subscriptionId,
                subscriptionData
            );

        Console.WriteLine($"Subscription created: {result.Value.Data.DisplayName}");
        // Note: Primary and secondary keys are auto-generated
    }

    public static async Task CreateProductScopedSubscriptionAsync(
        ApiManagementServiceResource apimInstance)
    {
        string subscriptionId = "sub-premium-user";

        var subscriptionData = new ApiManagementSubscriptionCreateOrUpdateContent
        {
            DisplayName = "Premium User Subscription",
            Scope = "/products/premium-product",  // Scoped to a specific product
            State = SubscriptionState.Active,
        };

        var result = await apimInstance.GetApiManagementSubscriptions()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                subscriptionId,
                subscriptionData
            );

        Console.WriteLine($"Product subscription created: {result.Value.Data.DisplayName}");
    }

    public static async Task ListSubscriptionsAsync(
        ApiManagementServiceResource apimInstance)
    {
        Console.WriteLine("Subscriptions:");
        await foreach (var sub in apimInstance.GetApiManagementSubscriptions().GetAllAsync())
        {
            Console.WriteLine($"  - {sub.Data.DisplayName}");
            Console.WriteLine($"    Scope: {sub.Data.Scope}");
            Console.WriteLine($"    State: {sub.Data.State}");
            Console.WriteLine($"    Created: {sub.Data.CreatedOn}");
        }
    }

    public static async Task RegenerateSubscriptionKeyAsync(
        ApiManagementServiceResource apimInstance,
        string subscriptionId)
    {
        var subscription = await apimInstance.GetApiManagementSubscriptions()
            .GetAsync(subscriptionId);

        // Regenerate primary key
        await subscription.Value.RegeneratePrimaryKeyAsync();
        Console.WriteLine("Primary key regenerated.");

        // Regenerate secondary key
        await subscription.Value.RegenerateSecondaryKeyAsync();
        Console.WriteLine("Secondary key regenerated.");
    }
}


// ============================================================
// EXAMPLE 4: Configuring Products
// ============================================================

public static class ProductManagement
{
    public static async Task CreateProductAsync(
        ApiManagementServiceResource apimInstance)
    {
        string productId = "premium-product";

        var productData = new ApiManagementProductData
        {
            DisplayName = "Premium API Product",
            Description = "Access to all premium APIs with higher rate limits",
            IsSubscriptionRequired = true,
            IsApprovalRequired = true,   // Admin must approve subscriptions
            SubscriptionsLimit = 5,       // Max 5 subscriptions per user
            State = ApiManagementProductState.Published,
            Terms = "By subscribing, you agree to our terms of service."
        };

        var result = await apimInstance.GetApiManagementProducts()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                productId,
                productData
            );

        Console.WriteLine($"Product created: {result.Value.Data.DisplayName}");
    }

    public static async Task AddApiToProductAsync(
        ApiManagementServiceResource apimInstance,
        string productId,
        string apiId)
    {
        // Get the product
        var product = await apimInstance.GetApiManagementProducts()
            .GetAsync(productId);

        // Add an API to the product
        var result = await product.Value.GetProductApis()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                apiId
            );

        Console.WriteLine($"API '{apiId}' added to product '{productId}'");
    }

    public static async Task ConfigureProductPolicyAsync(
        ApiManagementServiceResource apimInstance,
        string productId)
    {
        var product = await apimInstance.GetApiManagementProducts()
            .GetAsync(productId);

        // Set a policy on the product (applies to all APIs in the product)
        string policyXml = @"
        <policies>
            <inbound>
                <base />
                <rate-limit calls=""100"" renewal-period=""60"" />
                <quota calls=""10000"" renewal-period=""604800"" />
                <set-header name=""X-Product"" exists-action=""override"">
                    <value>Premium</value>
                </set-header>
            </inbound>
            <backend>
                <base />
            </backend>
            <outbound>
                <base />
            </outbound>
            <on-error>
                <base />
            </on-error>
        </policies>";

        var policyData = new PolicyContractData
        {
            Value = policyXml,
            Format = PolicyContentFormat.Xml
        };

        await product.Value.GetApiManagementProductPolicy()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                PolicyName.Policy,
                policyData
            );

        Console.WriteLine($"Policy applied to product '{productId}'");
    }

    public static async Task AddGroupToProductAsync(
        ApiManagementServiceResource apimInstance,
        string productId,
        string groupId)
    {
        // Control visibility by adding groups
        // Built-in groups: administrators, developers, guests
        var product = await apimInstance.GetApiManagementProducts()
            .GetAsync(productId);

        await product.Value.GetProductGroups()
            .CreateOrUpdateAsync(
                WaitUntil.Completed,
                groupId
            );

        Console.WriteLine($"Group '{groupId}' added to product '{productId}'");
    }

    public static async Task ListProductsWithApisAsync(
        ApiManagementServiceResource apimInstance)
    {
        Console.WriteLine("Products and their APIs:");
        await foreach (var product in apimInstance.GetApiManagementProducts().GetAllAsync())
        {
            Console.WriteLine($"\n  Product: {product.Data.DisplayName}");
            Console.WriteLine($"  State: {product.Data.State}");
            Console.WriteLine($"  Subscription Required: {product.Data.IsSubscriptionRequired}");
            Console.WriteLine($"  Approval Required: {product.Data.IsApprovalRequired}");
            Console.WriteLine($"  APIs:");

            await foreach (var api in product.GetProductApis().GetAllAsync())
            {
                Console.WriteLine($"    - {api.Data.DisplayName} (/{api.Data.Path})");
            }
        }
    }
}


// ============================================================
// Usage Example: Putting It All Together
// ============================================================

public static class Program
{
    public static async Task Main(string[] args)
    {
        var credential = new DefaultAzureCredential();
        var armClient = new ArmClient(credential);

        // Get existing APIM instance
        string subscriptionId = "your-subscription-id";
        string resourceGroupName = "rg-apim-demo";
        string serviceName = "apim-demo-instance";

        var subscription = await armClient.GetDefaultSubscriptionAsync();
        var resourceGroup = await subscription.GetResourceGroups().GetAsync(resourceGroupName);
        var apimInstance = await resourceGroup.Value.GetApiManagementServices().GetAsync(serviceName);

        // 1. Import an API
        await ApiImportManagement.ImportApiFromOpenApiAsync(apimInstance.Value);

        // 2. Create a product
        await ProductManagement.CreateProductAsync(apimInstance.Value);

        // 3. Add the API to the product
        await ProductManagement.AddApiToProductAsync(apimInstance.Value, "premium-product", "petstore-api");

        // 4. Set product policy
        await ProductManagement.ConfigureProductPolicyAsync(apimInstance.Value, "premium-product");

        // 5. Make product visible to developers group
        await ProductManagement.AddGroupToProductAsync(apimInstance.Value, "premium-product", "developers");

        // 6. Create a subscription
        await SubscriptionManagement.CreateSubscriptionAsync(apimInstance.Value);

        // 7. List everything
        await ApiImportManagement.ListAllApisAsync(apimInstance.Value);
        await ProductManagement.ListProductsWithApisAsync(apimInstance.Value);
        await SubscriptionManagement.ListSubscriptionsAsync(apimInstance.Value);

        Console.WriteLine("\nDone!");
    }
}
