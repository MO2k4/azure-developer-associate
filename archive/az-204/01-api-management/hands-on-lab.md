# Azure API Management - Hands-On Labs

## Prerequisites

- Azure subscription with contributor access
- Azure CLI installed (`az --version` to verify)
- A REST client (curl, Postman, or VS Code REST Client extension)

---

## Lab 1: Create an APIM Instance and Import an API

### Objective

Create an Azure API Management instance in the Consumption tier, import a sample API, and test it through the gateway.

### Step 1: Set Up Environment Variables

```bash
# Set variables
RESOURCE_GROUP="rg-apim-lab"
LOCATION="eastus"
APIM_NAME="apim-lab-$(date +%s)"  # Unique name
PUBLISHER_EMAIL="admin@contoso.com"
PUBLISHER_NAME="Contoso Lab"
```

### Step 2: Create Resource Group

```bash
az group create \
    --name $RESOURCE_GROUP \
    --location $LOCATION
```

### Step 3: Create APIM Instance (Consumption Tier)

```bash
# Consumption tier provisions quickly (a few minutes)
# Developer/Standard/Premium tiers take 30-60 minutes
az apim create \
    --name $APIM_NAME \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --publisher-email $PUBLISHER_EMAIL \
    --publisher-name "$PUBLISHER_NAME" \
    --sku-name Consumption \
    --no-wait false

echo "APIM Gateway URL: https://$APIM_NAME.azure-api.net"
```

### Step 4: Import the Petstore Sample API

```bash
# Import from OpenAPI specification
az apim api import \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --api-id "petstore-api" \
    --path "petstore" \
    --display-name "Pet Store API" \
    --specification-format OpenApi \
    --specification-url "https://petstore3.swagger.io/api/v3/openapi.json" \
    --protocols https \
    --subscription-required true

# Verify the API was imported
az apim api list \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --output table
```

### Step 5: List API Operations

```bash
az apim api operation list \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --api-id "petstore-api" \
    --output table
```

### Step 6: Create a Subscription and Test

```bash
# Create a subscription scoped to all APIs
az apim subscription create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --subscription-id "test-sub-01" \
    --display-name "Test Subscription" \
    --scope "/apis" \
    --state active

# Get the subscription key
SUBSCRIPTION_KEY=$(az apim subscription show \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --subscription-id "test-sub-01" \
    --query "primaryKey" -o tsv)

echo "Subscription Key: $SUBSCRIPTION_KEY"
```

### Step 7: Test the API

```bash
# Call the API through the APIM gateway
curl -s "https://$APIM_NAME.azure-api.net/petstore/pet/findByStatus?status=available" \
    -H "Ocp-Apim-Subscription-Key: $SUBSCRIPTION_KEY" \
    | head -c 500

# Test with query string subscription key
curl -s "https://$APIM_NAME.azure-api.net/petstore/pet/findByStatus?status=available&subscription-key=$SUBSCRIPTION_KEY" \
    | head -c 500

# Test without key (should return 401)
curl -s -w "\nHTTP Status: %{http_code}\n" \
    "https://$APIM_NAME.azure-api.net/petstore/pet/findByStatus?status=available"
```

### Verification Checklist

- [ ] APIM instance is created and accessible
- [ ] API is imported with operations listed
- [ ] Subscription key authenticates successfully
- [ ] Requests without a subscription key return 401

---

## Lab 2: Apply Policies (Rate Limiting, JWT Validation, CORS)

### Objective

Apply inbound policies for rate limiting, JWT validation, and CORS to the imported API.

### Step 1: Apply a Rate Limiting Policy

Create a file named `rate-limit-policy.xml`:

```xml
<policies>
    <inbound>
        <base />
        <!-- Rate limit: 5 calls per 30 seconds per subscription -->
        <rate-limit calls="5" renewal-period="30" />
        <!-- Add a custom header with the timestamp -->
        <set-header name="X-Gateway-Time" exists-action="override">
            <value>@(DateTime.UtcNow.ToString("o"))</value>
        </set-header>
    </inbound>
    <backend>
        <base />
    </backend>
    <outbound>
        <base />
        <!-- Remove internal headers from the response -->
        <set-header name="X-Powered-By" exists-action="delete" />
    </outbound>
    <on-error>
        <base />
    </on-error>
</policies>
```

Apply the policy:

```bash
az apim api policy create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --api-id "petstore-api" \
    --xml-file rate-limit-policy.xml
```

### Step 2: Test Rate Limiting

```bash
# Make rapid calls to trigger rate limit
for i in $(seq 1 8); do
    echo "Request $i:"
    curl -s -w "HTTP Status: %{http_code}\n" \
        "https://$APIM_NAME.azure-api.net/petstore/pet/findByStatus?status=available" \
        -H "Ocp-Apim-Subscription-Key: $SUBSCRIPTION_KEY" \
        -o /dev/null
    sleep 1
done

# After exceeding 5 calls in 30 seconds, you should see HTTP 429 (Too Many Requests)
```

### Step 3: Apply a CORS Policy

Update the policy to include CORS. Create `cors-policy.xml`:

```xml
<policies>
    <inbound>
        <base />
        <rate-limit calls="5" renewal-period="30" />
        <cors allow-credentials="true">
            <allowed-origins>
                <origin>https://app.contoso.com</origin>
                <origin>http://localhost:3000</origin>
            </allowed-origins>
            <allowed-methods>
                <method>GET</method>
                <method>POST</method>
                <method>PUT</method>
                <method>DELETE</method>
                <method>OPTIONS</method>
            </allowed-methods>
            <allowed-headers>
                <header>Authorization</header>
                <header>Content-Type</header>
                <header>Accept</header>
            </allowed-headers>
            <expose-headers>
                <header>X-Total-Count</header>
            </expose-headers>
        </cors>
    </inbound>
    <backend>
        <base />
    </backend>
    <outbound>
        <base />
        <set-header name="X-Powered-By" exists-action="delete" />
    </outbound>
    <on-error>
        <base />
    </on-error>
</policies>
```

Apply the updated policy:

```bash
az apim api policy create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --api-id "petstore-api" \
    --xml-file cors-policy.xml
```

### Step 4: Test CORS

```bash
# Simulate a preflight OPTIONS request
curl -s -D - \
    "https://$APIM_NAME.azure-api.net/petstore/pet/findByStatus" \
    -X OPTIONS \
    -H "Origin: https://app.contoso.com" \
    -H "Access-Control-Request-Method: GET" \
    -H "Access-Control-Request-Headers: Authorization" \
    -H "Ocp-Apim-Subscription-Key: $SUBSCRIPTION_KEY" \
    -o /dev/null

# Look for Access-Control-Allow-Origin in the response headers
```

### Step 5: Apply JWT Validation Policy (with Azure AD)

This step requires an Azure AD (Entra ID) app registration. Create `jwt-policy.xml`:

```xml
<policies>
    <inbound>
        <base />
        <rate-limit calls="5" renewal-period="30" />
        <cors allow-credentials="true">
            <allowed-origins>
                <origin>https://app.contoso.com</origin>
                <origin>http://localhost:3000</origin>
            </allowed-origins>
            <allowed-methods>
                <method>GET</method>
                <method>POST</method>
                <method>OPTIONS</method>
            </allowed-methods>
            <allowed-headers>
                <header>Authorization</header>
                <header>Content-Type</header>
            </allowed-headers>
        </cors>
        <!--
            JWT validation - uncomment and replace values with your Azure AD config.
            For the lab, you can test by observing the 401 response.
        -->
        <!--
        <validate-jwt header-name="Authorization" require-scheme="Bearer"
            failed-validation-httpcode="401"
            failed-validation-error-message="Unauthorized">
            <openid-config url="https://login.microsoftonline.com/{your-tenant-id}/v2.0/.well-known/openid-configuration" />
            <audiences>
                <audience>api://{your-client-id}</audience>
            </audiences>
        </validate-jwt>
        -->
        <!-- Simpler alternative: check for any Authorization header -->
        <check-header name="Authorization" failed-check-httpcode="401"
            failed-check-error-message="Authorization header is required"
            ignore-case="true">
        </check-header>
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
</policies>
```

Apply and test:

```bash
az apim api policy create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --api-id "petstore-api" \
    --xml-file jwt-policy.xml

# Test without Authorization header (should get 401)
curl -s -w "\nHTTP Status: %{http_code}\n" \
    "https://$APIM_NAME.azure-api.net/petstore/pet/findByStatus?status=available" \
    -H "Ocp-Apim-Subscription-Key: $SUBSCRIPTION_KEY"

# Test with Authorization header (should succeed)
curl -s -w "\nHTTP Status: %{http_code}\n" \
    "https://$APIM_NAME.azure-api.net/petstore/pet/findByStatus?status=available" \
    -H "Ocp-Apim-Subscription-Key: $SUBSCRIPTION_KEY" \
    -H "Authorization: Bearer test-token"
```

### Verification Checklist

- [ ] Rate limiting returns 429 after exceeding the limit
- [ ] CORS preflight returns appropriate `Access-Control-*` headers
- [ ] Requests without the required Authorization header return 401

---

## Lab 3: Configure Products, Subscriptions, and Versioning

### Objective

Create products, manage subscriptions, and implement API versioning.

### Step 1: Create a Product

```bash
# Create a "Free" product (open, no approval required)
az apim product create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --product-id "free-tier" \
    --display-name "Free Tier" \
    --description "Free access with limited rate" \
    --subscription-required true \
    --approval-required false \
    --subscriptions-limit 1 \
    --state published

# Create a "Premium" product (protected, approval required)
az apim product create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --product-id "premium-tier" \
    --display-name "Premium Tier" \
    --description "Premium access with higher rate limits" \
    --subscription-required true \
    --approval-required true \
    --subscriptions-limit 5 \
    --state published

# List products
az apim product list \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --output table
```

### Step 2: Add APIs to Products

```bash
# Add the Petstore API to the Free product
az apim product api add \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --product-id "free-tier" \
    --api-id "petstore-api"

# Add the Petstore API to the Premium product
az apim product api add \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --product-id "premium-tier" \
    --api-id "petstore-api"

# List APIs in the Free product
az apim product api list \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --product-id "free-tier" \
    --output table
```

### Step 3: Apply Product-Level Policies

Create `free-tier-policy.xml`:

```xml
<policies>
    <inbound>
        <base />
        <!-- Free tier: strict rate limit -->
        <rate-limit calls="5" renewal-period="60" />
        <quota calls="100" renewal-period="604800" />
        <set-header name="X-Product-Tier" exists-action="override">
            <value>Free</value>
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
</policies>
```

Create `premium-tier-policy.xml`:

```xml
<policies>
    <inbound>
        <base />
        <!-- Premium tier: generous rate limit -->
        <rate-limit calls="100" renewal-period="60" />
        <quota calls="50000" renewal-period="604800" />
        <set-header name="X-Product-Tier" exists-action="override">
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
</policies>
```

Apply policies to products:

```bash
# Note: Product policies are applied via the Azure portal or REST API.
# The CLI does not have a direct command for product policies.
# Use the REST API:

# Get access token
ACCESS_TOKEN=$(az account get-access-token --query accessToken -o tsv)
SUBSCRIPTION_ID=$(az account show --query id -o tsv)

# Apply Free tier policy
curl -X PUT \
    "https://management.azure.com/subscriptions/$SUBSCRIPTION_ID/resourceGroups/$RESOURCE_GROUP/providers/Microsoft.ApiManagement/service/$APIM_NAME/products/free-tier/policies/policy?api-version=2022-08-01" \
    -H "Authorization: Bearer $ACCESS_TOKEN" \
    -H "Content-Type: application/json" \
    -d '{
        "properties": {
            "format": "xml",
            "value": "<policies><inbound><base /><rate-limit calls=\"5\" renewal-period=\"60\" /><quota calls=\"100\" renewal-period=\"604800\" /></inbound><backend><base /></backend><outbound><base /></outbound><on-error><base /></on-error></policies>"
        }
    }'
```

### Step 4: Create Product-Scoped Subscriptions

```bash
# Create a subscription for the Free product
az apim subscription create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --subscription-id "free-sub-01" \
    --display-name "Free Tier Subscription" \
    --scope "/products/free-tier" \
    --state active

# Get the subscription key
FREE_KEY=$(az apim subscription show \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --subscription-id "free-sub-01" \
    --query "primaryKey" -o tsv)

echo "Free tier key: $FREE_KEY"

# Test with the product subscription key
curl -s -w "\nHTTP Status: %{http_code}\n" \
    "https://$APIM_NAME.azure-api.net/petstore/pet/findByStatus?status=available" \
    -H "Ocp-Apim-Subscription-Key: $FREE_KEY" \
    | head -c 200
```

### Step 5: Create API Versions

```bash
# Create a version set (groups related API versions)
az apim api versionset create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --version-set-id "petstore-version-set" \
    --display-name "Pet Store Versions" \
    --versioning-scheme "Segment"  # URL path versioning

# Import v1 of the API with versioning
az apim api import \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --api-id "petstore-api-v1" \
    --path "petstore" \
    --display-name "Pet Store API v1" \
    --specification-format OpenApi \
    --specification-url "https://petstore3.swagger.io/api/v3/openapi.json" \
    --protocols https \
    --api-version "v1" \
    --api-version-set-id "petstore-version-set" \
    --subscription-required true

# Import v2 of the API (same spec for demo, would be different in practice)
az apim api import \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --api-id "petstore-api-v2" \
    --path "petstore" \
    --display-name "Pet Store API v2" \
    --specification-format OpenApi \
    --specification-url "https://petstore3.swagger.io/api/v3/openapi.json" \
    --protocols https \
    --api-version "v2" \
    --api-version-set-id "petstore-version-set" \
    --subscription-required true

# List APIs to see versioned APIs
az apim api list \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --output table
```

### Step 6: Test Versioned APIs

```bash
# Call v1
curl -s -w "\nHTTP Status: %{http_code}\n" \
    "https://$APIM_NAME.azure-api.net/petstore/v1/pet/findByStatus?status=available" \
    -H "Ocp-Apim-Subscription-Key: $SUBSCRIPTION_KEY" \
    | head -c 200

# Call v2
curl -s -w "\nHTTP Status: %{http_code}\n" \
    "https://$APIM_NAME.azure-api.net/petstore/v2/pet/findByStatus?status=available" \
    -H "Ocp-Apim-Subscription-Key: $SUBSCRIPTION_KEY" \
    | head -c 200
```

### Step 7: Work with Revisions

```bash
# Create a new revision of the v2 API
az apim api revision create \
    --resource-group $RESOURCE_GROUP \
    --service-name $APIM_NAME \
    --api-id "petstore-api-v2" \
    --api-revision "2" \
    --api-revision-description "Added custom header policy"

# The new revision can be tested at:
# https://$APIM_NAME.azure-api.net/petstore/v2;rev=2/pet/findByStatus?status=available

# When ready, make the revision current via the Azure portal
# or the REST API
```

### Verification Checklist

- [ ] Two products created (Free and Premium) with different configurations
- [ ] APIs are associated with products
- [ ] Product-scoped subscriptions work correctly
- [ ] Versioned APIs are accessible at `/petstore/v1/` and `/petstore/v2/`
- [ ] Revisions can be created for non-breaking changes

---

## Cleanup

Remove all resources created during the labs:

```bash
# Delete the entire resource group and all resources within it
az group delete \
    --name $RESOURCE_GROUP \
    --yes \
    --no-wait

echo "Cleanup initiated. Resources will be deleted in the background."
```

Delete local policy files:

```bash
rm -f rate-limit-policy.xml cors-policy.xml jwt-policy.xml \
    free-tier-policy.xml premium-tier-policy.xml
```
