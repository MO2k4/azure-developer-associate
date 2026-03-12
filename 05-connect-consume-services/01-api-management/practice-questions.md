# Azure API Management - Practice Questions

## Question 1: Policy Sections

You are configuring an API in Azure API Management. You need to validate JWT tokens before the request reaches the backend service. In which policy section should you place the `validate-jwt` policy?

A. `<backend>`
B. `<outbound>`
C. `<inbound>`
D. `<on-error>`

<details>
<summary>Show Answer</summary>

**Answer: C. `<inbound>`**

The `validate-jwt` policy must be placed in the `<inbound>` section because it needs to validate the token before the request is forwarded to the backend. If placed in another section, the unauthenticated request would already reach the backend or the validation would occur too late. The inbound section processes policies before the request reaches the backend service.
</details>

---

## Question 2: Subscription Key Delivery

A developer is calling an API through Azure API Management and receives a 401 Unauthorized response. The API requires a subscription key. Which two methods can the developer use to pass the subscription key? (Choose two.)

A. HTTP header `Authorization: Bearer <key>`
B. HTTP header `Ocp-Apim-Subscription-Key`
C. Query string parameter `subscription-key`
D. HTTP header `X-Api-Key`
E. Cookie `apim-subscription`

<details>
<summary>Show Answer</summary>

**Answer: B and C**

Azure API Management accepts subscription keys via:
- **HTTP header**: `Ocp-Apim-Subscription-Key` (default header name)
- **Query string**: `subscription-key` (default query parameter name)

These names can be customized per API, but the defaults are `Ocp-Apim-Subscription-Key` and `subscription-key`. The Authorization header is used for OAuth tokens, not subscription keys.
</details>

---

## Question 3: APIM Tiers

Your company needs to deploy Azure API Management with support for multi-region deployment and virtual network integration in internal mode. Which tier should you select?

A. Consumption
B. Developer
C. Standard
D. Premium

<details>
<summary>Show Answer</summary>

**Answer: D. Premium**

Only the Premium tier supports multi-region deployment and VNet integration in internal mode. The Developer tier supports VNet in external mode only and does not support multi-region. Standard and Basic tiers do not support VNet integration. Consumption tier supports neither VNet nor multi-region deployment.
</details>

---

## Question 4: Caching Policy Placement

You want to implement response caching in Azure API Management. Where should you place the `cache-lookup` and `cache-store` policies?

A. Both in the `<inbound>` section
B. `cache-lookup` in `<inbound>`, `cache-store` in `<outbound>`
C. Both in the `<outbound>` section
D. `cache-lookup` in `<backend>`, `cache-store` in `<outbound>`

<details>
<summary>Show Answer</summary>

**Answer: B. `cache-lookup` in `<inbound>`, `cache-store` in `<outbound>`**

The `cache-lookup` policy is placed in the **inbound** section because it checks the cache before forwarding the request to the backend. If a cached response is found, it is returned immediately without contacting the backend. The `cache-store` policy is placed in the **outbound** section because it stores the backend response in the cache after receiving it.
</details>

---

## Question 5: Products and APIs

You have created a product named "Mobile APIs" in Azure API Management. The product is configured as **Protected** with **approval required**. What does this configuration mean?

A. Only administrators can call the APIs in the product.
B. Developers must subscribe to the product and have their subscription approved by an administrator before accessing the APIs.
C. The APIs in the product require client certificate authentication.
D. The APIs are only accessible through the internal VNet.

<details>
<summary>Show Answer</summary>

**Answer: B**

A **Protected** product requires a subscription to access its APIs (as opposed to an Open product). When **approval required** is enabled, an administrator must approve each subscription request before the developer receives their subscription keys. This provides an additional layer of access control beyond simply requiring a subscription.
</details>

---

## Question 6: Policy Expressions

You need to set a custom header on the backend request that contains the caller's IP address. Which policy and expression should you use in the inbound section?

A.
```xml
<set-header name="X-Caller-IP" exists-action="override">
    <value>@(context.Response.Headers["X-Forwarded-For"])</value>
</set-header>
```

B.
```xml
<set-header name="X-Caller-IP" exists-action="override">
    <value>@(context.Request.IpAddress)</value>
</set-header>
```

C.
```xml
<set-header name="X-Caller-IP" exists-action="override">
    <value>@(context.User.Email)</value>
</set-header>
```

D.
```xml
<set-query-parameter name="X-Caller-IP" exists-action="override">
    <value>@(context.Request.IpAddress)</value>
</set-query-parameter>
```

<details>
<summary>Show Answer</summary>

**Answer: B**

`context.Request.IpAddress` returns the IP address of the caller. The `set-header` policy with `exists-action="override"` sets the header value, creating it if it does not exist or overwriting it if it does. Option A is wrong because `context.Response` is not available in the inbound section. Option C uses the user email, not the IP. Option D sets a query parameter, not a header.
</details>

---

## Question 7: API Versioning

You are implementing API versioning in Azure API Management. You want the version to be specified as part of the URL path (e.g., `/api/v1/resource`). Which versioning scheme should you select?

A. Query string
B. Header
C. URL path
D. Media type

<details>
<summary>Show Answer</summary>

**Answer: C. URL path**

Azure API Management supports three versioning schemes:
- **URL path**: Version is part of the URL (e.g., `/api/v1/resource`)
- **Query string**: Version is a query parameter (e.g., `/api/resource?api-version=v1`)
- **Header**: Version is specified in a custom header (e.g., `Api-Version: v1`)

URL path versioning embeds the version identifier directly in the URL path segment.
</details>

---

## Question 8: Revisions vs. Versions

You need to add a new operation to an existing API without disrupting current consumers. The change is backward-compatible. What should you use?

A. Create a new API version
B. Create a new API revision
C. Delete the API and reimport it
D. Create a new product

<details>
<summary>Show Answer</summary>

**Answer: B. Create a new API revision**

Revisions are designed for making non-breaking (backward-compatible) changes to an API safely. You create a new revision, make your changes, test them, and then make the revision current. Existing consumers are not affected during the process. Versions are for breaking changes or maintaining multiple variants of an API simultaneously. Deleting and reimporting would cause downtime and is unnecessary.
</details>

---

## Question 9: Mock Responses

During API development, the backend service is not yet ready. You need the API gateway to return sample responses to frontend developers. Which policy should you use?

A. `return-response`
B. `mock-response`
C. `set-body`
D. `send-request`

<details>
<summary>Show Answer</summary>

**Answer: B. `mock-response`**

The `mock-response` policy returns a mocked response based on the response examples or schemas defined in the API operation, without forwarding the request to the backend. This is specifically designed for API prototyping when backend services are not ready. While `return-response` can also return a static response, `mock-response` is the purpose-built policy for this scenario and automatically uses the API's defined response schemas.
</details>

---

## Question 10: Named Values

You need to store a backend API key that is used across multiple policies in your APIM instance. The key should be encrypted at rest and ideally managed through Azure Key Vault. What APIM feature should you use?

A. Subscription keys
B. Named values
C. Certificates
D. Tags

<details>
<summary>Show Answer</summary>

**Answer: B. Named values**

Named values (formerly called properties) are key-value pairs that can be used across all policies in an APIM instance. They support three types: plain text, secret (encrypted at rest), and Key Vault references. When configured as a Key Vault reference, the value is automatically retrieved from Azure Key Vault and stays in sync. They are referenced in policies using the `{{named-value-name}}` double-curly-brace syntax.
</details>

---

## Question 11: Client Certificate Authentication

You are using the Consumption tier of Azure API Management and need to enable client certificate authentication for incoming requests. What additional step is required compared to other tiers?

A. You must upgrade to the Premium tier.
B. You must explicitly enable the client certificate negotiation option.
C. You must install the certificate on the backend server.
D. Client certificate authentication is not supported in any tier.

<details>
<summary>Show Answer</summary>

**Answer: B. You must explicitly enable the client certificate negotiation option.**

In the Consumption tier, client certificates are not negotiated by default. You must explicitly enable the "Negotiate client certificate" option on the Custom domains page. In other tiers (Developer, Basic, Standard, Premium), client certificate negotiation is enabled by default. This is a common exam gotcha.
</details>

---

## Question 12: Rate Limiting

You need to limit API calls to 100 per minute per IP address (not per subscription). Which policy should you use?

A. `<rate-limit calls="100" renewal-period="60" />`
B. `<rate-limit-by-key calls="100" renewal-period="60" counter-key="@(context.Request.IpAddress)" />`
C. `<quota calls="100" renewal-period="60" />`
D. `<ip-filter action="allow" />`

<details>
<summary>Show Answer</summary>

**Answer: B**

`rate-limit-by-key` allows you to specify a custom counter key, such as the caller's IP address. The standard `rate-limit` policy (option A) limits by subscription, not by IP. `quota` (option C) is for total usage over longer periods. `ip-filter` (option D) allows or denies specific IPs but does not rate-limit them.
</details>

---

## Question 13: Policy Scope Inheritance

You have policies defined at the Global, API, and Operation levels. At the Operation level, you want the Global policies to execute first, followed by the Operation-level policies, but you want to skip the API-level policies entirely. How should you configure the Operation-level policy?

A. Include `<base />` at the top of each section.
B. Remove `<base />` from each section entirely.
C. You cannot skip intermediate policy scopes; all levels are always inherited.
D. Remove `<base />` and manually copy the Global-level policies into the Operation-level policy.

<details>
<summary>Show Answer</summary>

**Answer: D**

The `<base />` element inherits policies from all parent scopes in order. You cannot selectively inherit from only the Global level while skipping the API level. If you remove `<base />`, no parent policies are inherited. To achieve the desired behavior, you must remove `<base />` and manually include the Global-level policies you need directly in the Operation-level policy definition. This is an important limitation to understand for the exam.
</details>

---

## Question 14: Self-Hosted Gateway

Your organization has on-premises services that need to be managed through Azure API Management. The gateway must run in your local data center. Which APIM feature and tiers support this?

A. Self-hosted gateway, available in all tiers
B. Self-hosted gateway, available in Developer and Premium tiers only
C. VNet integration in internal mode, available in Premium tier only
D. API gateway proxy, available in Standard and Premium tiers

<details>
<summary>Show Answer</summary>

**Answer: B. Self-hosted gateway, available in Developer and Premium tiers only**

The self-hosted gateway is a containerized version of the APIM gateway that can be deployed on-premises, in other clouds, or anywhere Docker/Kubernetes runs. It is available only in the **Developer** (for testing) and **Premium** (for production) tiers. The self-hosted gateway maintains a connection to the Azure control plane for configuration sync but processes API traffic locally.
</details>

---

## Question 15: CORS Policy

A single-page application (SPA) hosted at `https://app.contoso.com` needs to call your API through APIM. Browsers are blocking the requests due to CORS. Where should you add the CORS policy, and what is the minimum configuration?

A. Add `cors` in the outbound section with the allowed origin.
B. Add `cors` in the inbound section with the allowed origin, methods, and headers.
C. Add `set-header` in the outbound section to set `Access-Control-Allow-Origin`.
D. Configure CORS on the backend service only; APIM does not handle CORS.

<details>
<summary>Show Answer</summary>

**Answer: B. Add `cors` in the inbound section with the allowed origin, methods, and headers.**

The `cors` policy must be placed in the **inbound** section because it needs to handle preflight OPTIONS requests before they reach the backend. The policy requires specifying allowed origins, methods, and headers at minimum. While you could manually set CORS headers using `set-header` in the outbound section (option C), the `cors` policy is the recommended approach as it also handles preflight requests automatically. APIM can handle CORS independently of the backend service.

```xml
<cors>
    <allowed-origins>
        <origin>https://app.contoso.com</origin>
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
</details>
