# Azure API Management - Comprehensive Study Notes

## 1. API Management Overview

Azure API Management (APIM) is a hybrid, multi-cloud management platform for APIs across all environments. It consists of three main components:

### API Gateway

The API gateway is the endpoint that:

- Accepts API calls and routes them to appropriate backends
- Verifies API keys, JWT tokens, certificates, and other credentials
- Enforces usage quotas and rate limits
- Transforms requests and responses as specified by policy statements
- Caches responses to improve latency and reduce backend load
- Emits logs, metrics, and traces for monitoring and analytics

The gateway can be **managed** (hosted in Azure) or **self-hosted** (deployed as a container to your own infrastructure). Self-hosted gateways are useful for hybrid and multi-cloud scenarios.

### Management Plane

The management plane (Azure portal, REST APIs, Azure CLI, PowerShell, SDKs) is the administrative interface where you:

- Define or import API schemas
- Package APIs into products
- Set up policies (quotas, transformations, etc.)
- Manage users and access
- Get insights from analytics

### Developer Portal

The developer portal is an automatically generated, fully customizable website where API consumers can:

- Read API documentation
- Try APIs through an interactive console
- Create accounts and subscribe to get API keys
- Access analytics on their own usage

---

## 2. APIM Tiers

| Feature | Consumption | Developer | Basic | Standard | Premium |
|---------|-------------|-----------|-------|----------|---------|
| **Use Case** | Serverless, pay-per-use | Non-production, evaluation | Entry-level production | Medium-volume production | Enterprise, multi-region |
| **SLA** | 99.95% | No SLA | 99.95% | 99.95% | 99.99% |
| **Scale Units** | Auto-scale | 1 | 2 | 4 | 12 per region |
| **Multi-region** | No | No | No | No | Yes |
| **VNet Integration** | No | Yes (External) | No | No | Yes (External & Internal) |
| **Self-hosted Gateway** | No | Yes | No | No | Yes |
| **Developer Portal** | No | Yes | Yes | Yes | Yes |
| **Built-in Cache** | No | Yes | Yes | Yes | Yes |
| **Azure AD Integration** | No | Yes | No | No | Yes |
| **Availability Zones** | No | No | No | No | Yes |

### Key Exam Points on Tiers

- **Consumption tier**: No infrastructure to manage, scales automatically, billed per API call, no developer portal, limited policy support.
- **Developer tier**: Full feature set but no SLA -- only for non-production use. Supports VNet and self-hosted gateway.
- **Premium tier**: Only tier that supports multi-region deployment, VNet (both external and internal modes), availability zones, and multiple custom domain names.
- **Self-hosted gateway**: Available in Developer and Premium tiers only.

---

## 3. APIs, Products, and Subscriptions

### APIs

An API in APIM represents a set of operations that map to backend service endpoints. Each API has:

- A **display name** and **description**
- A **base URL** (the gateway URL suffix)
- A **backend service URL** (the actual endpoint)
- **Operations** (GET, POST, PUT, DELETE, etc.) with URL templates

### Products

Products are how APIs are surfaced to developers. A product:

- Contains **one or more APIs**
- Has a **title**, **description**, and **terms of use**
- Can be **Open** (no subscription required) or **Protected** (subscription required)
- Can have **approval required** or be auto-approved
- Can have **visibility** scoped to specific groups (Administrators, Developers, Guests, or custom groups)

Two default products are created:

- **Starter**: Includes a rate limit of 5 calls/minute and 100 calls/week
- **Unlimited**: No rate or quota limits

### Subscriptions

A subscription provides access credentials (subscription keys) to access products or APIs. Subscriptions can be scoped to:

- **Product scope**: Access to all APIs in the product
- **Single API scope**: Access to one specific API
- **All APIs scope**: Access to every API in the APIM instance

Each subscription has a **primary key** and a **secondary key** (for key rotation without downtime).

Subscription keys are passed via:

- **HTTP header**: `Ocp-Apim-Subscription-Key` (default)
- **Query string parameter**: `subscription-key`

---

## 4. API Import Formats

APIM supports importing APIs from multiple formats:

| Format | Description |
|--------|-------------|
| **OpenAPI (Swagger)** | JSON or YAML, versions 2.0 and 3.0. Most common import format. |
| **WADL** | Web Application Description Language (XML-based, for REST APIs) |
| **WSDL** | Web Services Description Language (for SOAP services, can be exposed as REST or pass-through SOAP) |
| **Logic App** | Import Azure Logic App as an API (via Logic App's HTTP trigger) |
| **Function App** | Import Azure Function App HTTP-triggered functions as API operations |
| **App Service** | Import Azure App Service (Web App) endpoints |
| **Container App** | Import Azure Container App endpoints |
| **GraphQL** | Import GraphQL schemas (pass-through or synthetic) |

### Key Points

- When importing WSDL, you can choose **SOAP pass-through** (preserves SOAP) or **SOAP to REST** (transforms to REST)
- Logic Apps, Function Apps, and App Services can be discovered from your Azure subscription during import
- OpenAPI is the most exam-relevant import format

---

## 5. Policies

Policies are XML statements that modify the behavior of an API at different stages of request processing. They are the most heavily tested APIM topic on the exam.

### Policy Sections (Execution Order)

```xml
<policies>
    <inbound>
        <!-- Policies applied to the incoming request -->
        <!-- Executed BEFORE the request reaches the backend -->
    </inbound>
    <backend>
        <!-- Policies applied around the forwarding of the request to the backend -->
        <base />
    </backend>
    <outbound>
        <!-- Policies applied to the outgoing response -->
        <!-- Executed AFTER the response comes from the backend -->
    </outbound>
    <on-error>
        <!-- Policies applied when an error occurs -->
        <!-- Executed when an exception is raised at any stage -->
    </on-error>
</policies>
```

### Policy Scopes (Inheritance Order)

Policies can be applied at four scopes. They are inherited in this order:

1. **Global** (All APIs)
2. **Product**
3. **API**
4. **Operation**

The `<base />` element controls where inherited (parent) policies are inserted. Placing `<base />` at the top of a section means parent policies run first; at the bottom means they run last. Removing `<base />` means no parent policies are inherited at that scope.

### Common Policies

#### Rate Limiting and Quotas

- **rate-limit** (fixed window): Limits calls per time period per subscription. Prevents usage spikes.
- **rate-limit-by-key**: Limits calls based on an arbitrary key (e.g., IP address, user identity).
- **quota**: Limits total calls and/or bandwidth over a longer renewal period per subscription.
- **quota-by-key**: Same as quota but with a custom key expression.

```xml
<!-- Rate limit: 10 calls per 60 seconds per subscription -->
<rate-limit calls="10" renewal-period="60" />

<!-- Quota: 1000 calls per 7 days per subscription -->
<quota calls="1000" renewal-period="604800" />
```

#### Authentication and Security

- **validate-jwt**: Validates a JWT token from a header or query parameter. Can check issuer, audience, claims, and signing keys.
- **authentication-certificate**: Authenticates to the backend using a client certificate.
- **authentication-managed-identity**: Authenticates to the backend using APIM's managed identity.
- **check-header**: Checks for the existence and value of an HTTP header.
- **ip-filter**: Filters (allows/denies) requests from specific IP addresses or ranges.

```xml
<!-- Validate JWT from Authorization header -->
<validate-jwt header-name="Authorization" require-scheme="Bearer">
    <issuer-signing-keys>
        <key>{{signing-key}}</key>
    </issuer-signing-keys>
    <audiences>
        <audience>your-api-audience</audience>
    </audiences>
    <issuers>
        <issuer>https://login.microsoftonline.com/{tenant-id}/v2.0</issuer>
    </issuers>
</validate-jwt>
```

#### Caching

- **cache-lookup**: Looks up a cached response in the internal APIM cache. Placed in **inbound**.
- **cache-store**: Stores a response in the cache. Placed in **outbound**.
- **cache-lookup-value**: Retrieves a cached value by key.
- **cache-store-value**: Stores a value in cache by key.
- **cache-remove-value**: Removes a cached value by key.

```xml
<!-- Inbound: look up cached response -->
<cache-lookup vary-by-developer="false" vary-by-developer-groups="false" />

<!-- Outbound: store response in cache for 60 seconds -->
<cache-store duration="60" />
```

#### Transformation

- **set-header**: Sets or removes an HTTP header on request or response.
- **set-body**: Sets the body of the request or response.
- **set-query-parameter**: Adds, modifies, or removes a query parameter.
- **rewrite-uri**: Rewrites the request URL path.
- **set-method**: Changes the HTTP method of the request.
- **set-status**: Changes the HTTP status code of the response.
- **find-and-replace**: Finds and replaces a string in the response body.
- **xml-to-json** / **json-to-xml**: Converts between XML and JSON formats.

```xml
<!-- Set a custom header -->
<set-header name="X-Custom-Header" exists-action="override">
    <value>CustomValue</value>
</set-header>

<!-- Rewrite URI: remove /api prefix before forwarding -->
<rewrite-uri template="/v2{remaining}" />
```

#### Cross-Origin Resource Sharing (CORS)

```xml
<cors allow-credentials="true">
    <allowed-origins>
        <origin>https://mywebsite.com</origin>
    </allowed-origins>
    <allowed-methods>
        <method>GET</method>
        <method>POST</method>
    </allowed-methods>
    <allowed-headers>
        <header>Authorization</header>
        <header>Content-Type</header>
    </allowed-headers>
</cors>
```

#### Mock Responses

- **mock-response**: Returns a mocked response directly, without forwarding to the backend. Useful for API prototyping.

```xml
<mock-response status-code="200" content-type="application/json" />
```

The mocked response uses the example or schema defined in the API operation's response definition.

#### Backend Service

- **set-backend-service**: Redirects the request to a different backend service.
- **forward-request**: Forwards the request to the backend (default behavior). Can set timeout.

```xml
<set-backend-service base-url="https://alternative-backend.example.com" />
```

#### External Calls

- **send-request**: Makes an HTTP request to an external service during policy execution. Useful for enriching requests with external data.
- **send-one-way-request**: Fire-and-forget HTTP request.

#### Control Flow

- **choose**: Conditional execution (like if/else).
- **retry**: Retry policy execution.
- **wait**: Waits for enclosed send-request or cache-lookup-value policies to complete.

```xml
<choose>
    <when condition="@(context.Request.Method == "POST")">
        <set-header name="X-Method" exists-action="override">
            <value>POST Detected</value>
        </set-header>
    </when>
    <otherwise>
        <set-header name="X-Method" exists-action="override">
            <value>Other</value>
        </set-header>
    </otherwise>
</choose>
```

---

## 6. Policy Expressions

Policy expressions are C# statements used within policies. They are enclosed in `@()` for single expressions or `@{}` for multi-statement blocks.

### Context Object

The `context` object is the root object available in all policy expressions:

| Property | Description |
|----------|-------------|
| `context.Request` | The incoming request |
| `context.Request.Method` | HTTP method (GET, POST, etc.) |
| `context.Request.Url` | Request URL |
| `context.Request.Headers` | Request headers collection |
| `context.Request.Body` | Request body |
| `context.Response` | The backend response (available in outbound/on-error) |
| `context.Response.StatusCode` | Response HTTP status code |
| `context.Response.Headers` | Response headers collection |
| `context.Response.Body` | Response body |
| `context.User` | The authenticated user |
| `context.Subscription` | The subscription used |
| `context.Product` | The product being accessed |
| `context.Operation` | The current operation |
| `context.Api` | The current API |
| `context.Deployment.Region` | The Azure region where the gateway is deployed |
| `context.Variables` | Custom variables set by `set-variable` policy |
| `context.LastError` | Error info (available in on-error) |

### Examples

```xml
<!-- Set header based on expression -->
<set-header name="X-Request-Time" exists-action="override">
    <value>@(DateTime.UtcNow.ToString("o"))</value>
</set-header>

<!-- Conditional policy based on query parameter -->
<set-variable name="isMobile" value="@(context.Request.Headers
    .GetValueOrDefault("User-Agent","").Contains("Mobile"))" />

<!-- Multi-statement expression for body transformation -->
<set-body>@{
    var body = context.Request.Body.As<JObject>();
    body["timestamp"] = DateTime.UtcNow.ToString();
    body["source"] = "apim";
    return body.ToString();
}</set-body>
```

### Liquid Templates

Liquid templates can be used with `set-body` for more complex transformations:

```xml
<set-body template="liquid">
{
    "items": [
        {% for item in body.results %}
        {
            "name": "{{ item.name }}",
            "id": {{ item.id }}
        }{% unless forloop.last %},{% endunless %}
        {% endfor %}
    ]
}
</set-body>
```

---

## 7. Authentication Methods

### Subscription Keys

- Default authentication method
- Two keys per subscription (primary and secondary) for rotation
- Passed via header (`Ocp-Apim-Subscription-Key`) or query string (`subscription-key`)
- Can be required at the product level or API level
- Subscriptions can be scoped to: all APIs, a single product, or a single API

### OAuth 2.0

- Configure OAuth 2.0 authorization server in APIM settings
- Use `validate-jwt` policy to validate tokens
- APIM does NOT validate tokens automatically -- you must add the policy
- Typically used with Azure AD (Entra ID) as the identity provider
- Token is passed in the `Authorization: Bearer <token>` header

### Client Certificates (Mutual TLS)

- Client sends a certificate with the request
- APIM can validate the certificate in the inbound policy
- Check thumbprint, subject, issuer, or expiration
- In Consumption tier, you must explicitly enable client certificates

```xml
<choose>
    <when condition="@(context.Request.Certificate == null ||
        context.Request.Certificate.Thumbprint != "expected-thumbprint")">
        <return-response>
            <set-status code="403" reason="Forbidden" />
        </return-response>
    </when>
</choose>
```

### Managed Identity

- APIM can use its managed identity to authenticate to backend services
- Use `authentication-managed-identity` policy to get a token for the backend

```xml
<authentication-managed-identity resource="https://management.azure.com/" />
```

---

## 8. Versioning and Revisions

### Versions

Versions allow you to present different variations of your API to developers. Versioning schemes:

| Scheme | Example |
|--------|---------|
| **URL Path** | `https://apim.azure-api.net/api/v1/resource` |
| **Query String** | `https://apim.azure-api.net/api/resource?api-version=v1` |
| **Header** | Header: `Api-Version: v1` |

- Each version is effectively a separate API with its own operations and policies
- Versions are grouped under a **Version Set**
- URL path versioning is the most common scheme

### Revisions

Revisions allow you to make non-breaking changes to an API safely:

- Make changes in a new revision without affecting the current (live) revision
- Test the new revision before making it current
- Revisions are accessed via the `Ocp-Apim-Revision` header or URL path: `;rev=2`
- When you make a revision current, you can add a **change log** entry
- Revisions are NOT visible to developers (unlike versions)

### Key Differences

| Aspect | Versions | Revisions |
|--------|----------|-----------|
| Purpose | Breaking changes, multiple API variants | Non-breaking changes, safe updates |
| Visibility | Visible to developers | Hidden from developers |
| URL | Different URL or header/query | Same URL (current revision) |
| Use Case | v1 vs v2 of an API | Bug fix, add operation, update policy |

---

## 9. Caching

### Internal Cache

- Built-in cache available in all tiers except Consumption
- Configured via `cache-lookup` (inbound) and `cache-store` (outbound) policies
- Cache key includes: subscription key, API, operation, and `vary-by` parameters
- Can vary by header, query parameter, developer, or developer groups
- Default cache duration is set in the `cache-store` policy (`duration` attribute in seconds)

### External Redis Cache

- Use an external Azure Cache for Redis instance
- Configure via the **External cache** blade in APIM
- Useful when you need more control, larger cache, or cross-region caching
- Works in all tiers including Consumption
- Same policy XML; APIM routes to Redis instead of internal cache when configured

### Cache Policy Attributes

```xml
<cache-lookup
    vary-by-developer="true|false"
    vary-by-developer-groups="true|false"
    caching-type="prefer-external|external|internal"
    downstream-caching-type="none|private|public"
    must-revalidate="true|false">
    <vary-by-header>Accept</vary-by-header>
    <vary-by-header>Authorization</vary-by-header>
    <vary-by-query-parameter>version</vary-by-query-parameter>
</cache-lookup>
```

---

## 10. Monitoring

### Azure Monitor

- APIM emits metrics: capacity, requests, duration, backend duration, failed gateway requests
- **Capacity metric**: Key metric for scaling decisions (percentage of gateway utilization)
- Diagnostic logs can be sent to Log Analytics, Storage, or Event Hubs
- **Resource logs**: GatewayLogs (request/response details), WebSocketConnectionLogs

### Application Insights

- Deep request tracing and diagnostics
- Configure in APIM settings by providing the Application Insights instrumentation key
- Can be enabled per API with configurable sampling rate
- Logs detailed information: headers, body (with configurable body size limit), timing
- Useful for debugging policy issues

### Built-in Analytics

- The APIM Analytics dashboard provides aggregated views of API usage
- Available in the Azure portal under the APIM instance

---

## 11. Backend API Configuration

### Named Values

Named values (formerly called properties) are key-value pairs stored at the APIM instance level:

- Can be **plain text**, **secret** (encrypted at rest), or **Key Vault** reference
- Referenced in policies using `{{named-value-name}}` syntax
- Useful for storing shared configuration like backend URLs, keys, connection strings
- Key Vault integration allows automatic rotation of secrets

### Backends

Backend entities represent the backend services behind your APIs:

- Configure circuit breaker, load balancing, and custom authorization
- Can reference Logic Apps, Function Apps, or custom URLs
- Simplify policy configuration by using named backends

### Certificates

- Upload client certificates for mutual TLS with backends
- Can also reference certificates from Azure Key Vault
- Used with `authentication-certificate` policy for backend authentication
- In Consumption tier, certificate management uses Key Vault exclusively

---

## 12. Developer Portal

- Auto-generated, fully customizable website
- Supports customization of layout, styling, and content via a visual editor
- Developers can: register, get subscription keys, read documentation, test APIs
- Supports Azure AD, Azure AD B2C, and basic username/password authentication
- Can be self-hosted (download the source from GitHub and host anywhere)
- Not available in the Consumption tier

---

## 13. Self-Hosted Gateway

- Deploy the APIM gateway as a Docker container or to Kubernetes
- Available in **Developer** and **Premium** tiers only
- Manages API traffic locally while maintaining connection to the cloud management plane
- Useful for hybrid and multi-cloud environments
- Requires connectivity to Azure for configuration sync, but can operate temporarily offline
- Deployed via Helm chart or YAML manifest
