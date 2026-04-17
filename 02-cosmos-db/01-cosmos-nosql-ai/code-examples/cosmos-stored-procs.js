// =============================================================================
// Azure Cosmos DB -- Stored Procedures, Triggers, and UDFs (JavaScript)
// AZ-204 Exam Reference
//
// Key Points:
// - All server-side code is JavaScript
// - Stored procedures execute within a SINGLE logical partition
// - Stored procedures provide ACID transactions within that partition
// - Triggers must be explicitly specified in the request (not automatic)
// - UDFs extend the SQL query language (read-only)
// =============================================================================

// =============================================================================
// STORED PROCEDURE 1: Create a Document
// =============================================================================
// A simple stored procedure that creates a new item in the container.
// Demonstrates getContext(), getCollection(), and createDocument().

function createProduct(productToCreate) {
    var context = getContext();
    var container = context.getCollection();
    var response = context.getResponse();

    // Validate input
    if (!productToCreate) {
        throw new Error("Product document is undefined or null.");
    }

    // createDocument is asynchronous; the callback handles the result
    var accepted = container.createDocument(
        container.getSelfLink(),
        productToCreate,
        function (err, createdDoc) {
            if (err) throw new Error("Error creating document: " + err.message);
            response.setBody(createdDoc);
        }
    );

    // If the request was not accepted (e.g., timeout), throw an error
    if (!accepted) {
        throw new Error("createDocument was not accepted. Check timeout or RU limits.");
    }
}

// =============================================================================
// STORED PROCEDURE 2: Swap Two Items (Transaction Example)
// =============================================================================
// Demonstrates transactional behavior: both operations succeed or both fail.

function swapItems(item1Id, item2Id) {
    var context = getContext();
    var container = context.getCollection();
    var response = context.getResponse();

    var item1, item2;

    // Read first item
    var accept1 = container.readDocument(
        container.getAltLink() + "/docs/" + item1Id,
        {},
        function (err, doc) {
            if (err) throw new Error("Failed to read item 1: " + err.message);
            item1 = doc;

            // Read second item
            var accept2 = container.readDocument(
                container.getAltLink() + "/docs/" + item2Id,
                {},
                function (err2, doc2) {
                    if (err2) throw new Error("Failed to read item 2: " + err2.message);
                    item2 = doc2;

                    // Swap a property (e.g., price)
                    var tempPrice = item1.price;
                    item1.price = item2.price;
                    item2.price = tempPrice;

                    // Replace both items (transactional)
                    var accept3 = container.replaceDocument(
                        item1._self,
                        item1,
                        function (err3) {
                            if (err3) throw new Error("Failed to replace item 1: " + err3.message);

                            var accept4 = container.replaceDocument(
                                item2._self,
                                item2,
                                function (err4) {
                                    if (err4) throw new Error("Failed to replace item 2: " + err4.message);
                                    response.setBody({ item1: item1, item2: item2 });
                                }
                            );
                            if (!accept4) throw new Error("replaceDocument for item 2 not accepted.");
                        }
                    );
                    if (!accept3) throw new Error("replaceDocument for item 1 not accepted.");
                }
            );
            if (!accept2) throw new Error("readDocument for item 2 not accepted.");
        }
    );
    if (!accept1) throw new Error("readDocument for item 1 not accepted.");
}

// =============================================================================
// STORED PROCEDURE 3: Bulk Delete with Continuation
// =============================================================================
// Demonstrates bounded execution with continuation tokens.
// Stored procedures have a time limit; use continuation to resume.

function bulkDelete(query) {
    var context = getContext();
    var container = context.getCollection();
    var response = context.getResponse();
    var responseBody = { deleted: 0, continuation: true };

    // Query for documents to delete
    var accept = container.queryDocuments(
        container.getSelfLink(),
        query,
        {},
        function (err, documents, responseOptions) {
            if (err) throw new Error("Error querying documents: " + err.message);

            if (documents.length === 0) {
                // No more documents to delete
                responseBody.continuation = false;
                response.setBody(responseBody);
                return;
            }

            // Delete documents one by one
            tryDelete(documents, 0);
        }
    );

    if (!accept) {
        throw new Error("queryDocuments was not accepted.");
    }

    function tryDelete(documents, index) {
        if (index >= documents.length) {
            // All documents in this batch deleted
            response.setBody(responseBody);
            return;
        }

        var accepted = container.deleteDocument(
            documents[index]._self,
            {},
            function (err) {
                if (err) throw new Error("Error deleting document: " + err.message);
                responseBody.deleted++;
                tryDelete(documents, index + 1);
            }
        );

        // If not accepted (approaching time limit), return with continuation
        if (!accepted) {
            response.setBody(responseBody);
        }
    }
}

// Usage from client: call repeatedly until continuation is false
// while (result.continuation) {
//     result = await scripts.ExecuteStoredProcedureAsync("bulkDelete", partitionKey, query);
// }

// =============================================================================
// STORED PROCEDURE 4: Conditional Update
// =============================================================================
// Updates an item only if a condition is met (server-side business logic).

function conditionalUpdate(itemId, newPrice, maxAllowedPrice) {
    var context = getContext();
    var container = context.getCollection();
    var response = context.getResponse();

    var accept = container.readDocument(
        container.getAltLink() + "/docs/" + itemId,
        {},
        function (err, doc) {
            if (err) throw new Error("Error reading document: " + err.message);

            // Server-side business logic
            if (newPrice > maxAllowedPrice) {
                throw new Error(
                    "Price " + newPrice + " exceeds maximum allowed price " + maxAllowedPrice
                );
            }

            doc.price = newPrice;
            doc.lastModified = new Date().toISOString();

            var replaceAccept = container.replaceDocument(
                doc._self,
                doc,
                function (replaceErr, replacedDoc) {
                    if (replaceErr) throw new Error("Error replacing document: " + replaceErr.message);
                    response.setBody(replacedDoc);
                }
            );

            if (!replaceAccept) throw new Error("replaceDocument was not accepted.");
        }
    );

    if (!accept) throw new Error("readDocument was not accepted.");
}

// =============================================================================
// PRE-TRIGGER: Validate and Enrich Before Create
// =============================================================================
// Pre-triggers run BEFORE the operation. Use them to validate or transform
// the document before it is written.
//
// IMPORTANT: Triggers must be specified in the request options. They do NOT
// fire automatically.

function validateAndEnrich() {
    var context = getContext();
    var request = context.getRequest();
    var item = request.getBody();

    // Validate required fields
    if (!item.name) {
        throw new Error("Product name is required.");
    }

    if (!item.price || item.price <= 0) {
        throw new Error("Product price must be a positive number.");
    }

    // Enrich the document with server-side metadata
    item.createdAt = new Date().toISOString();
    item.createdBy = "system";
    item.status = item.status || "active";

    // Set the modified body back
    request.setBody(item);
}

// To use this trigger from the .NET SDK:
// var options = new ItemRequestOptions { PreTriggers = new[] { "validateAndEnrich" } };
// await container.CreateItemAsync(item, partitionKey, options);

// =============================================================================
// POST-TRIGGER: Update Metadata After Create
// =============================================================================
// Post-triggers run AFTER the operation, in the same transaction.
// If the trigger fails, the entire operation (including the main write) is rolled back.

function updateMetadata() {
    var context = getContext();
    var container = context.getCollection();
    var response = context.getResponse();
    var createdItem = response.getBody();

    // Read a metadata document and update it
    var metadataId = "metadata";
    var accept = container.readDocument(
        container.getAltLink() + "/docs/" + metadataId,
        {},
        function (err, metadataDoc) {
            if (err) throw new Error("Error reading metadata: " + err.message);

            // Update metadata
            metadataDoc.totalProducts = (metadataDoc.totalProducts || 0) + 1;
            metadataDoc.lastUpdated = new Date().toISOString();

            var replaceAccept = container.replaceDocument(
                metadataDoc._self,
                metadataDoc,
                function (replaceErr) {
                    if (replaceErr) throw new Error("Error updating metadata: " + replaceErr.message);
                }
            );

            if (!replaceAccept) throw new Error("replaceDocument not accepted.");
        }
    );

    if (!accept) throw new Error("readDocument not accepted.");
}

// To use this trigger from the .NET SDK:
// var options = new ItemRequestOptions { PostTriggers = new[] { "updateMetadata" } };
// await container.CreateItemAsync(item, partitionKey, options);

// =============================================================================
// USER-DEFINED FUNCTION (UDF): Format Price
// =============================================================================
// UDFs extend the SQL query language. They are read-only and cannot modify data.

function formatPrice(price) {
    if (typeof price !== "number") {
        throw new Error("Price must be a number.");
    }

    return "$" + price.toFixed(2);
}

// Usage in a SQL query:
// SELECT c.name, udf.formatPrice(c.price) AS formattedPrice
// FROM c
// WHERE c.categoryId = 'electronics'

// =============================================================================
// USER-DEFINED FUNCTION (UDF): Calculate Discount
// =============================================================================

function calculateDiscount(price, discountPercent) {
    if (typeof price !== "number" || typeof discountPercent !== "number") {
        throw new Error("Both price and discountPercent must be numbers.");
    }

    return price * (1 - discountPercent / 100);
}

// Usage in a SQL query:
// SELECT c.name, c.price, udf.calculateDiscount(c.price, 15) AS discountedPrice
// FROM c
// WHERE udf.calculateDiscount(c.price, 15) < 50

// =============================================================================
// USER-DEFINED FUNCTION (UDF): Check if Tag Exists
// =============================================================================

function hasTag(tags, tagToFind) {
    if (!Array.isArray(tags)) return false;

    for (var i = 0; i < tags.length; i++) {
        if (tags[i].toLowerCase() === tagToFind.toLowerCase()) {
            return true;
        }
    }
    return false;
}

// Usage in a SQL query:
// SELECT * FROM c WHERE udf.hasTag(c.tags, 'bluetooth')
