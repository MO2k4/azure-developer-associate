# Azure API Management - Cheat Sheet

## APIM Tier Comparison

| Feature | Consumption | Developer | Basic | Standard | Premium |
|---------|:-----------:|:---------:|:-----:|:--------:|:-------:|
| SLA | 99.95% | None | 99.95% | 99.95% | 99.99% |
| Multi-region | - | - | - | - | Yes |
| VNet (External) | - | Yes | - | - | Yes |
| VNet (Internal) | - | - | - | - | Yes |
| Self-hosted GW | - | Yes | - | - | Yes |
| Developer Portal | - | Yes | Yes | Yes | Yes |
| Built-in Cache | - | Yes | Yes | Yes | Yes |
| Avail. Zones | - | - | - | - | Yes |
| Max Scale Units | Auto | 1 | 2 | 4 | 12/region |
| Custom Domains | 1 | Unlimited | - | - | Unlimited |
| Azure AD Auth (portal) | - | Yes | - | - | Yes |

**Quick decision guide:**
- Need multi-region or internal VNet? --> **Premium**
- Non-production/testing? --> **Developer**
- Serverless, pay-per-call? --> **Consumption**
- Production without VNet needs? --> **Basic** or **Standard**

---

## Policy Section Execution Order

```
Client Request
      |
      v
  [INBOUND]     <-- validate-jwt, rate-limit, cors, cache-lookup, ip-filter, set-header
      |
      v
  [BACKEND]     <-- forward-request, set-backend-service
      |
      v
 Backend Service
      |
      v
  [OUTBOUND]    <-- cache-store, set-header (remove), xml-to-json, find-and-replace
      |
      v
Client Response

If error at ANY stage --> [ON-ERROR] section executes
```

**Remember:** Inbound --> Backend --> Outbound (on-error catches exceptions from any stage)

---

## Common Policy XML Snippets

### Rate Limiting (Inbound)

```xml
<!-- Per subscription -->
<rate-limit calls="20" renewal-period="60" />

<!-- Per custom key (e.g., IP) -->
<rate-limit-by-key calls="10" renewal-period="60"
    counter-key="@(context.Request.IpAddress)" />
```

### Quota (Inbound)

```xml
<quota calls="1000" renewal-period="604800" />
```

### JWT Validation (Inbound)

```xml
<validate-jwt header-name="Authorization" require-scheme="Bearer"
    failed-validation-httpcode="401">
    <openid-config url="https://login.microsoftonline.com/{tenant}/v2.0/.well-known/openid-configuration" />
    <audiences>
        <audience>api://your-client-id</audience>
    </audiences>
</validate-jwt>
```

### CORS (Inbound)

```xml
<cors>
    <allowed-origins><origin>https://app.example.com</origin></allowed-origins>
    <allowed-methods><method>GET</method><method>POST</method></allowed-methods>
    <allowed-headers><header>Authorization</header><header>Content-Type</header></allowed-headers>
</cors>
```

### Caching (Inbound + Outbound)

```xml
<!-- Inbound -->
<cache-lookup vary-by-developer="false" vary-by-developer-groups="false" />

<!-- Outbound -->
<cache-store duration="120" />
```

### Set/Remove Header

```xml
<!-- Add or override -->
<set-header name="X-Custom" exists-action="override">
    <value>value</value>
</set-header>

<!-- Delete -->
<set-header name="X-Powered-By" exists-action="delete" />
```

### Mock Response (Inbound)

```xml
<mock-response status-code="200" content-type="application/json" />
```

### IP Filter (Inbound)

```xml
<ip-filter action="allow">
    <address>203.0.113.10</address>
    <address-range from="10.0.0.0" to="10.0.0.255" />
</ip-filter>
```

### Set Backend Service (Inbound)

```xml
<set-backend-service base-url="https://other-backend.example.com" />
```

### Managed Identity Auth (Inbound)

```xml
<authentication-managed-identity resource="https://vault.azure.net" />
```

### Rewrite URI (Inbound)

```xml
<rewrite-uri template="/v2/resource" />
```

### Send External Request (Inbound/Outbound)

```xml
<send-request mode="new" response-variable-name="result" timeout="10">
    <set-url>https://external.api.com/data</set-url>
    <set-method>GET</set-method>
</send-request>
```

---

## Authentication Methods Comparison

| Method | Where Configured | How Passed | Policy |
|--------|-----------------|------------|--------|
| **Subscription Key** | Product or API | Header: `Ocp-Apim-Subscription-Key` or Query: `subscription-key` | Built-in (no policy needed) |
| **OAuth 2.0 / JWT** | Azure AD + APIM policy | Header: `Authorization: Bearer <token>` | `validate-jwt` |
| **Client Certificate** | APIM Certificates | TLS client cert in request | `choose` + `context.Request.Certificate` |
| **Managed Identity** | APIM Identity settings | Automatic (to backend) | `authentication-managed-identity` |
| **Basic Auth** | Backend config | Header: `Authorization: Basic <base64>` | `authentication-basic` |

**Key point:** APIM does NOT automatically validate OAuth tokens. You MUST add a `validate-jwt` policy.

---

## Subscription Scopes

| Scope | Access | Example |
|-------|--------|---------|
| **All APIs** | Every API in the instance | Admin/test scenarios |
| **Single API** | One specific API | Targeted access |
| **Product** | All APIs in the product | Most common for production |

Each subscription has **two keys** (primary + secondary) for zero-downtime rotation.

---

## Versioning vs. Revisions

| | Versions | Revisions |
|--|----------|-----------|
| **Purpose** | Breaking changes | Non-breaking changes |
| **Visible to devs** | Yes | No (until made current) |
| **URL** | Different (v1, v2) | Same (`;rev=N` for testing) |
| **Schemes** | Path, Query, Header | N/A |
| **When to use** | New contract/schema | Bug fix, add operation |

---

## Named Values Syntax

Reference in policies: `{{named-value-name}}`

Types: Plain text, Secret (encrypted), Key Vault reference

---

## Key Context Object Properties

| Expression | Returns |
|-----------|---------|
| `context.Request.Method` | HTTP method (GET, POST...) |
| `context.Request.Url.Path` | Request URL path |
| `context.Request.IpAddress` | Caller's IP address |
| `context.Request.Headers["name"]` | Header value |
| `context.Request.Body.As<T>()` | Typed body (JObject, string...) |
| `context.Request.Certificate` | Client certificate (if any) |
| `context.Response.StatusCode` | Backend response status |
| `context.Response.Body.As<T>()` | Response body |
| `context.User.Id` | Authenticated user ID |
| `context.Subscription.Id` | Subscription ID |
| `context.Product.Name` | Product name |
| `context.Api.Name` | API name |
| `context.Operation.Name` | Operation name |
| `context.Deployment.Region` | Gateway region |
| `context.LastError.Message` | Error message (on-error) |
| `context.RequestId` | Unique request ID (GUID) |

---

## Exam Gotchas

1. **`<base />` placement matters.** It controls where parent-scope policies execute. Top = parent first. Bottom = parent last. Removed = no inheritance.

2. **Consumption tier has no developer portal** and no built-in cache. Client certificates must be explicitly enabled.

3. **`validate-jwt` is NOT automatic.** Configuring OAuth 2.0 in APIM settings only adds documentation to the developer portal. You must still add the `validate-jwt` policy to enforce token validation.

4. **`rate-limit` vs `rate-limit-by-key`:** `rate-limit` counts per subscription. `rate-limit-by-key` counts by any expression (IP, user, header value).

5. **`rate-limit` vs `quota`:** Rate limit = short bursts (calls per seconds/minutes). Quota = total usage over longer periods (calls/bandwidth per days/weeks).

6. **CORS policy goes in inbound**, not outbound. It must handle preflight OPTIONS requests before they reach the backend.

7. **`cache-lookup` in inbound, `cache-store` in outbound.** They are always used as a pair.

8. **Self-hosted gateway** is only available in Developer and Premium tiers.

9. **Internal VNet mode** is only available in Premium tier. Developer tier supports external mode only.

10. **Subscription keys have TWO keys** (primary and secondary) specifically for key rotation without downtime.

11. **Policy scopes inherit in order:** Global --> Product --> API --> Operation. You cannot selectively skip an intermediate scope.

12. **`mock-response`** uses the example/schema defined in the API operation response. It does not forward to the backend.

13. **Revisions are invisible to consumers** until made current. Versions are always visible. Use revisions for backward-compatible changes.

14. **Named values** with Key Vault references automatically rotate when the secret updates in Key Vault.

15. **`send-request`** blocks policy execution until it completes (synchronous). **`send-one-way-request`** is fire-and-forget (asynchronous).
