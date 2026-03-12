# Hands-On Labs -- Azure Cosmos DB

## Prerequisites

- Azure subscription (free tier works)
- .NET 6 SDK or later installed
- Azure CLI installed and authenticated (`az login`)
- Visual Studio Code or Visual Studio

## Lab 1: Create a Cosmos DB Account and Perform CRUD Operations

### Objective
Create an Azure Cosmos DB account with the NoSQL API, set up a database and container, and perform CRUD operations using the .NET SDK.

### Step 1: Create Resource Group and Cosmos DB Account

```bash
# Variables
RESOURCE_GROUP="rg-cosmosdb-lab"
LOCATION="eastus"
ACCOUNT_NAME="cosmos-lab-$(openssl rand -hex 4)"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Cosmos DB account (NoSQL API, Session consistency, single region)
az cosmosdb create \
    --name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --default-consistency-level Session \
    --locations regionName=$LOCATION failoverPriority=0 isZoneRedundant=false \
    --kind GlobalDocumentDB

# Retrieve the connection string (save this for later)
CONNECTION_STRING=$(az cosmosdb keys list \
    --name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --type connection-strings \
    --query "connectionStrings[0].connectionString" \
    --output tsv)

echo "Connection String: $CONNECTION_STRING"
```

### Step 2: Create a Database and Container via CLI

```bash
# Create a database with shared throughput
az cosmosdb sql database create \
    --account-name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --name ProductsDB

# Create a container with a partition key and dedicated throughput
az cosmosdb sql container create \
    --account-name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --database-name ProductsDB \
    --name Products \
    --partition-key-path "/categoryId" \
    --throughput 400
```

### Step 3: Create a .NET Console Project

```bash
# Create project
mkdir cosmos-crud-lab && cd cosmos-crud-lab
dotnet new console
dotnet add package Microsoft.Azure.Cosmos
```

### Step 4: Write the CRUD Application

Replace the contents of `Program.cs`:

```csharp
using Microsoft.Azure.Cosmos;
using System.Net;

// Replace with your connection string
string connectionString = "YOUR_CONNECTION_STRING_HERE";

// Create a singleton CosmosClient
CosmosClient client = new CosmosClient(connectionString);

// Get references to database and container
Database database = client.GetDatabase("ProductsDB");
Container container = database.GetContainer("Products");

Console.WriteLine("=== Cosmos DB CRUD Lab ===\n");

// --- CREATE ---
var product = new
{
    id = "prod-001",
    categoryId = "electronics",
    name = "Wireless Mouse",
    price = 29.99,
    inStock = true,
    tags = new[] { "peripherals", "wireless" }
};

try
{
    var createResponse = await container.CreateItemAsync(product, new PartitionKey("electronics"));
    Console.WriteLine($"CREATE: Status={createResponse.StatusCode}, RU={createResponse.RequestCharge}");
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
{
    Console.WriteLine("Item already exists, skipping create.");
}

// --- READ (Point Read) ---
var readResponse = await container.ReadItemAsync<dynamic>(
    "prod-001",
    new PartitionKey("electronics")
);
Console.WriteLine($"READ: Name={readResponse.Resource.name}, RU={readResponse.RequestCharge}");

// --- UPDATE (Replace) ---
var updatedProduct = new
{
    id = "prod-001",
    categoryId = "electronics",
    name = "Wireless Mouse Pro",
    price = 39.99,
    inStock = true,
    tags = new[] { "peripherals", "wireless", "ergonomic" }
};

var replaceResponse = await container.ReplaceItemAsync(
    updatedProduct, "prod-001", new PartitionKey("electronics")
);
Console.WriteLine($"UPDATE: Status={replaceResponse.StatusCode}, RU={replaceResponse.RequestCharge}");

// --- QUERY ---
var query = new QueryDefinition(
    "SELECT c.name, c.price FROM c WHERE c.categoryId = @cat AND c.price > @minPrice"
)
    .WithParameter("@cat", "electronics")
    .WithParameter("@minPrice", 10.00);

Console.WriteLine("\nQUERY RESULTS:");
using var iterator = container.GetItemQueryIterator<dynamic>(query);
while (iterator.HasMoreResults)
{
    var page = await iterator.ReadNextAsync();
    Console.WriteLine($"  Page RU cost: {page.RequestCharge}");
    foreach (var item in page)
    {
        Console.WriteLine($"  - {item.name}: ${item.price}");
    }
}

// --- UPSERT ---
var upsertProduct = new
{
    id = "prod-002",
    categoryId = "electronics",
    name = "USB-C Hub",
    price = 49.99,
    inStock = true
};

var upsertResponse = await container.UpsertItemAsync(
    upsertProduct, new PartitionKey("electronics")
);
Console.WriteLine($"\nUPSERT: Status={upsertResponse.StatusCode}, RU={upsertResponse.RequestCharge}");

// --- DELETE ---
var deleteResponse = await container.DeleteItemAsync<dynamic>(
    "prod-002", new PartitionKey("electronics")
);
Console.WriteLine($"DELETE: Status={deleteResponse.StatusCode}, RU={deleteResponse.RequestCharge}");

// Cleanup
client.Dispose();
Console.WriteLine("\nLab 1 complete!");
```

### Step 5: Run the Application

```bash
dotnet run
```

### Expected Output

You should see the status codes and RU charges for each operation. Notice how the point read (READ) costs significantly fewer RUs than the query.

### Cleanup

```bash
# Delete the resource group (removes all resources)
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Lab 2: Implement Change Feed Processing

### Objective
Set up a change feed processor that monitors changes in a Cosmos DB container and processes them in near real-time.

### Step 1: Create the Cosmos DB Resources

```bash
RESOURCE_GROUP="rg-changefeed-lab"
LOCATION="eastus"
ACCOUNT_NAME="cosmos-cf-$(openssl rand -hex 4)"

az group create --name $RESOURCE_GROUP --location $LOCATION

az cosmosdb create \
    --name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --default-consistency-level Session \
    --locations regionName=$LOCATION failoverPriority=0

# Create database
az cosmosdb sql database create \
    --account-name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --name ChangeFeedDB

# Create monitored container
az cosmosdb sql container create \
    --account-name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --database-name ChangeFeedDB \
    --name MonitoredContainer \
    --partition-key-path "/categoryId" \
    --throughput 400

# Create lease container (partition key MUST be /id)
az cosmosdb sql container create \
    --account-name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --database-name ChangeFeedDB \
    --name leases \
    --partition-key-path "/id" \
    --throughput 400

# Get connection string
CONNECTION_STRING=$(az cosmosdb keys list \
    --name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --type connection-strings \
    --query "connectionStrings[0].connectionString" \
    --output tsv)

echo "Connection String: $CONNECTION_STRING"
```

### Step 2: Create the .NET Project

```bash
mkdir cosmos-changefeed-lab && cd cosmos-changefeed-lab
dotnet new console
dotnet add package Microsoft.Azure.Cosmos
```

### Step 3: Write the Change Feed Processor Application

Replace `Program.cs`:

```csharp
using Microsoft.Azure.Cosmos;

string connectionString = "YOUR_CONNECTION_STRING_HERE";

CosmosClient client = new CosmosClient(connectionString);
Container monitoredContainer = client.GetContainer("ChangeFeedDB", "MonitoredContainer");
Container leaseContainer = client.GetContainer("ChangeFeedDB", "leases");

Console.WriteLine("=== Change Feed Processor Lab ===\n");

// Define the change handler
async Task HandleChangesAsync(
    ChangeFeedProcessorContext context,
    IReadOnlyCollection<dynamic> changes,
    CancellationToken cancellationToken)
{
    Console.WriteLine($"\n[Change Feed] Partition: {context.LeaseToken}");
    Console.WriteLine($"[Change Feed] {changes.Count} change(s) received:");

    foreach (var change in changes)
    {
        Console.WriteLine($"  - ID: {change.id}, Name: {change.name}");
    }
}

// Build the change feed processor
ChangeFeedProcessor processor = monitoredContainer
    .GetChangeFeedProcessorBuilder<dynamic>("labProcessor", HandleChangesAsync)
    .WithInstanceName("console-host-1")
    .WithLeaseContainer(leaseContainer)
    .WithStartTime(DateTime.UtcNow)
    .Build();

// Start the processor
await processor.StartAsync();
Console.WriteLine("Change Feed Processor started. Waiting for changes...");
Console.WriteLine("Press Enter to insert test data, or 'q' to quit.\n");

int counter = 0;
while (true)
{
    string input = Console.ReadLine()!;
    if (input.ToLower() == "q") break;

    // Insert test data to trigger the change feed
    counter++;
    var testItem = new
    {
        id = $"item-{counter}",
        categoryId = "test",
        name = $"Test Product {counter}",
        price = 10.00 * counter,
        timestamp = DateTime.UtcNow.ToString("o")
    };

    var response = await monitoredContainer.CreateItemAsync(
        testItem, new PartitionKey("test")
    );
    Console.WriteLine($"Inserted {testItem.name} (RU: {response.RequestCharge})");
    Console.WriteLine("Waiting for change feed to pick up the change...\n");
}

// Stop the processor gracefully
await processor.StopAsync();
client.Dispose();
Console.WriteLine("Change Feed Processor stopped. Lab 2 complete!");
```

### Step 4: Run and Observe

```bash
dotnet run
```

1. The processor starts and waits for changes
2. Press Enter to insert a test item
3. Within a few seconds, the change feed handler should print the change
4. Insert several items and observe the batching behavior
5. Press 'q' to quit

### Key Observations
- Changes appear in order within the same partition key
- The lease container stores checkpoints so the processor can resume
- If you restart the application, it picks up from where it left off

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Lab 3: Experiment with Consistency Levels

### Objective
Understand the impact of different consistency levels on RU cost and behavior by performing the same operations with different consistency settings.

### Step 1: Create the Cosmos DB Resources

```bash
RESOURCE_GROUP="rg-consistency-lab"
LOCATION="eastus"
LOCATION2="westus"
ACCOUNT_NAME="cosmos-con-$(openssl rand -hex 4)"

az group create --name $RESOURCE_GROUP --location $LOCATION

# Create a MULTI-REGION account for consistency testing
# Account-level consistency: Strong (allows us to relax per request)
az cosmosdb create \
    --name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --default-consistency-level Strong \
    --locations regionName=$LOCATION failoverPriority=0 \
    --locations regionName=$LOCATION2 failoverPriority=1

az cosmosdb sql database create \
    --account-name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --name ConsistencyDB

az cosmosdb sql container create \
    --account-name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --database-name ConsistencyDB \
    --name TestContainer \
    --partition-key-path "/pk" \
    --throughput 400

CONNECTION_STRING=$(az cosmosdb keys list \
    --name $ACCOUNT_NAME \
    --resource-group $RESOURCE_GROUP \
    --type connection-strings \
    --query "connectionStrings[0].connectionString" \
    --output tsv)

echo "Connection String: $CONNECTION_STRING"
```

### Step 2: Create the .NET Project

```bash
mkdir cosmos-consistency-lab && cd cosmos-consistency-lab
dotnet new console
dotnet add package Microsoft.Azure.Cosmos
```

### Step 3: Write the Consistency Comparison Application

Replace `Program.cs`:

```csharp
using Microsoft.Azure.Cosmos;

string connectionString = "YOUR_CONNECTION_STRING_HERE";

Console.WriteLine("=== Consistency Level Comparison Lab ===\n");

// Test read cost with different consistency levels
var consistencyLevels = new[]
{
    ConsistencyLevel.Strong,
    ConsistencyLevel.BoundedStaleness,
    ConsistencyLevel.Session,
    ConsistencyLevel.ConsistentPrefix,
    ConsistencyLevel.Eventual
};

// First, create a test item using a client with Strong consistency
CosmosClient setupClient = new CosmosClient(connectionString);
Container setupContainer = setupClient.GetContainer("ConsistencyDB", "TestContainer");

var testItem = new
{
    id = "consistency-test-001",
    pk = "test",
    name = "Consistency Test Item",
    value = 42
};

try
{
    await setupContainer.UpsertItemAsync(testItem, new PartitionKey("test"));
    Console.WriteLine("Test item created/updated.\n");
}
catch (Exception ex)
{
    Console.WriteLine($"Setup error: {ex.Message}");
}
setupClient.Dispose();

// Now test each consistency level
Console.WriteLine("Reading the same item with different consistency levels:\n");
Console.WriteLine($"{"Consistency Level",-25} {"Status",-10} {"RU Cost",-10}");
Console.WriteLine(new string('-', 50));

foreach (var level in consistencyLevels)
{
    try
    {
        // Create a new client for each consistency level
        CosmosClient testClient = new CosmosClient(
            connectionString,
            new CosmosClientOptions { ConsistencyLevel = level }
        );

        Container testContainer = testClient.GetContainer("ConsistencyDB", "TestContainer");

        // Perform a point read
        var response = await testContainer.ReadItemAsync<dynamic>(
            "consistency-test-001",
            new PartitionKey("test")
        );

        Console.WriteLine($"{level,-25} {response.StatusCode,-10} {response.RequestCharge,-10:F2}");
        testClient.Dispose();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{level,-25} ERROR: {ex.Message}");
    }
}

// Test query cost comparison
Console.WriteLine("\n\nQuerying with different consistency levels:\n");
Console.WriteLine($"{"Consistency Level",-25} {"Results",-10} {"RU Cost",-10}");
Console.WriteLine(new string('-', 50));

foreach (var level in consistencyLevels)
{
    try
    {
        CosmosClient queryClient = new CosmosClient(
            connectionString,
            new CosmosClientOptions { ConsistencyLevel = level }
        );

        Container queryContainer = queryClient.GetContainer("ConsistencyDB", "TestContainer");

        var query = new QueryDefinition("SELECT * FROM c WHERE c.pk = 'test'");
        double totalRU = 0;
        int count = 0;

        using var iterator = queryContainer.GetItemQueryIterator<dynamic>(query);
        while (iterator.HasMoreResults)
        {
            var page = await iterator.ReadNextAsync();
            totalRU += page.RequestCharge;
            count += page.Count;
        }

        Console.WriteLine($"{level,-25} {count,-10} {totalRU,-10:F2}");
        queryClient.Dispose();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{level,-25} ERROR: {ex.Message}");
    }
}

Console.WriteLine("\n=== Key Takeaways ===");
Console.WriteLine("1. Strong and Bounded Staleness cost ~2x RUs for reads");
Console.WriteLine("2. Session, Consistent Prefix, and Eventual cost ~1x RUs");
Console.WriteLine("3. Point reads are cheaper than queries at all consistency levels");
Console.WriteLine("\nLab 3 complete!");
```

### Step 4: Run and Compare

```bash
dotnet run
```

### Expected Observations

| Consistency Level | Point Read RU (1 KB) | Notes |
|-------------------|---------------------|-------|
| Strong | ~2 RU | 2x cost, linearizable reads |
| Bounded Staleness | ~2 RU | 2x cost, bounded lag |
| Session | ~1 RU | Default, read-your-own-writes |
| Consistent Prefix | ~1 RU | Ordered, some lag |
| Eventual | ~1 RU | Cheapest, no ordering |

### Bonus Exercise

Try the following experiments:
1. Write an item, then immediately read it with Eventual consistency -- does the read return the latest value? (Usually yes in single-region, but not guaranteed)
2. Check the account's consistency level in the portal: Settings > Default Consistency
3. Try to set a per-request consistency level stronger than the account level -- observe the error

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## General Cleanup Reminder

Always clean up your Azure resources after completing labs to avoid charges:

```bash
# List all resource groups you created
az group list --query "[?starts_with(name, 'rg-')].name" --output tsv

# Delete them
az group delete --name rg-cosmosdb-lab --yes --no-wait
az group delete --name rg-changefeed-lab --yes --no-wait
az group delete --name rg-consistency-lab --yes --no-wait
```
