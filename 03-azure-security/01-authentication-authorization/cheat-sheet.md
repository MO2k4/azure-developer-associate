# Cheat Sheet: User Authentication and Authorization

---

## OAuth 2.0 Flow Comparison

| Flow | User Interaction | Client Type | Use Case | Token Types |
|------|-----------------|-------------|----------|-------------|
| **Authorization Code** | Yes (browser) | Confidential | Web apps with server | Access + Refresh + ID |
| **Auth Code + PKCE** | Yes (browser) | Public | SPA, mobile, desktop | Access + Refresh + ID |
| **Client Credentials** | No | Confidential | Daemons, services | Access only |
| **On-Behalf-Of** | No (uses existing token) | Confidential | Middle-tier APIs | Access + Refresh |
| **Device Code** | Yes (separate device) | Public | CLI, IoT, smart TV | Access + Refresh + ID |
| **Implicit (DEPRECATED)** | Yes (browser) | Public | (Do not use) | Access + ID (no refresh) |

**Quick decision**: Does a user sign in?
- **No user** -> Client Credentials
- **User on device with browser** -> Auth Code (+ PKCE for public clients)
- **User on input-constrained device** -> Device Code
- **API calling another API on behalf of user** -> On-Behalf-Of

---

## MSAL Class Hierarchy

```
IClientApplicationBase
  |
  |-- IPublicClientApplication (PublicClientApplicationBuilder)
  |     - AcquireTokenInteractive()
  |     - AcquireTokenSilent()
  |     - AcquireTokenByDeviceCode()
  |     - AcquireTokenByIntegratedWindowsAuth()
  |
  |-- IConfidentialClientApplication (ConfidentialClientApplicationBuilder)
        - AcquireTokenForClient()          -- Client credentials
        - AcquireTokenOnBehalfOf()         -- OBO flow
        - AcquireTokenByAuthorizationCode() -- Auth code redemption
        - AcquireTokenSilent()             -- Cache lookup
```

**Builder patterns**:
- `PublicClientApplicationBuilder.Create(clientId).WithAuthority(...).WithRedirectUri(...).Build()`
- `ConfidentialClientApplicationBuilder.Create(clientId).WithClientSecret(...).WithAuthority(...).Build()`

---

## Common Microsoft Graph Endpoints

| Operation | Method | Endpoint |
|-----------|--------|----------|
| My profile | GET | `/me` |
| Specific user | GET | `/users/{id or UPN}` |
| List users | GET | `/users` |
| My messages | GET | `/me/messages` |
| Send mail | POST | `/me/sendMail` |
| My calendar events | GET | `/me/events` |
| List groups | GET | `/groups` |
| Group members | GET | `/groups/{id}/members` |
| My files | GET | `/me/drive/root/children` |
| My manager | GET | `/me/manager` |
| My photo | GET | `/me/photo/$value` |
| Batch request | POST | `/$batch` (max 20 requests) |

**Base URL**: `https://graph.microsoft.com/v1.0`

**OData query parameters**: `$select`, `$filter`, `$orderby`, `$top`, `$skip`, `$expand`, `$count`, `$search`

---

## SAS Types Comparison

| Feature | User Delegation SAS | Service SAS | Account SAS |
|---------|-------------------|-------------|-------------|
| **Signed with** | Entra ID credentials | Account key | Account key |
| **Scope** | Blob only | Single service | One or more services |
| **Security** | Highest | Medium | Medium |
| **Revocation** | Revoke delegation key | Stored access policy or rotate key | Rotate key |
| **Stored access policy** | Not supported | Supported | Not supported |
| **Recommended** | Yes (for Blob) | When user delegation not possible | Rarely |

**SAS resource values**: `b` = blob, `c` = container

**SAS permission characters**: `r` = read, `w` = write, `d` = delete, `l` = list, `a` = add, `c` = create, `u` = update, `p` = process

---

## Permission Types

| Aspect | Delegated | Application |
|--------|-----------|-------------|
| **User required** | Yes | No |
| **Consent** | User or admin | Admin only |
| **Effective permissions** | Intersection of app + user | Exactly as granted |
| **Used with flows** | Auth code, OBO, device code | Client credentials |
| **Typical scope** | `User.Read` | `User.Read.All` |
| **Use case** | User-facing apps | Daemons, background services |

**The `.default` scope**: `https://graph.microsoft.com/.default`
- For client credentials: requests all configured application permissions
- For delegated: requests all statically configured delegated permissions

---

## Application Object vs Service Principal

| | Application Object | Service Principal |
|---|-------------------|-------------------|
| **Where** | Home tenant only | Every tenant that uses the app |
| **Count** | Always 1 | 1 per tenant |
| **Purpose** | Global identity template | Local tenant representation |
| **Contains** | Redirect URIs, credentials, permission requests | Tenant-specific assignments, policies |

---

## Key MSAL Code Patterns

**Silent-first pattern** (memorize this):
```csharp
try {
    result = await app.AcquireTokenSilent(scopes, account).ExecuteAsync();
} catch (MsalUiRequiredException) {
    result = await app.AcquireTokenInteractive(scopes).ExecuteAsync();
}
```

**Client credentials** (daemon):
```csharp
var app = ConfidentialClientApplicationBuilder.Create(clientId)
    .WithClientSecret(secret).WithAuthority(authority).Build();
result = await app.AcquireTokenForClient(new[] { "https://graph.microsoft.com/.default" })
    .ExecuteAsync();
```

**Graph SDK setup**:
```csharp
var credential = new ClientSecretCredential(tenantId, clientId, secret);
var graphClient = new GraphServiceClient(credential);
```

---

## Authority URLs

| Scenario | Authority |
|----------|-----------|
| Single tenant | `https://login.microsoftonline.com/{tenant-id}` |
| Multi-tenant (work/school) | `https://login.microsoftonline.com/organizations` |
| Multi-tenant + personal | `https://login.microsoftonline.com/common` |
| Personal accounts only | `https://login.microsoftonline.com/consumers` |

---

## Exam Gotchas

1. **Implicit flow is deprecated** -- The answer for SPA auth is always "Authorization Code with PKCE"

2. **User delegation SAS is the most secure** -- Always choose it for Blob Storage unless the question specifies a non-blob resource

3. **User delegation SAS does NOT support stored access policies** -- Only service SAS supports stored access policies

4. **Application permissions always require admin consent** -- There is no user consent for application permissions

5. **Delegated effective permissions = intersection** -- If the app has `Mail.ReadWrite` but the user only has read access, effective permission is read only

6. **`AcquireTokenForClient` uses `.default` scope** -- You cannot request individual scopes with client credentials; you must use `https://graph.microsoft.com/.default`

7. **Certificate > Secret for production** -- Client certificates are more secure than client secrets for confidential clients

8. **Maximum 5 stored access policies per container** -- This limit applies to containers, queues, tables, and file shares

9. **`ConsistencyLevel: eventual` header** -- Required for advanced Graph queries using `$count`, `$search`, or advanced `$filter`

10. **One application object, many service principals** -- A multi-tenant app has exactly ONE application object (home tenant) and ONE service principal per tenant that uses it

11. **On-behalf-of flow preserves user identity** -- Client credentials flow does NOT preserve user identity; it acts as the app itself

12. **MSAL replaces ADAL** -- ADAL is deprecated; always use MSAL for new development

13. **Account SAS vs Service SAS** -- Account SAS can span multiple services; service SAS is limited to one service

14. **Token cache is in-memory by default** -- For web apps, you must configure distributed caching (Redis, SQL) for production

15. **`MsalUiRequiredException`** -- This is the signal to fall back to interactive auth; do NOT catch generic exceptions
