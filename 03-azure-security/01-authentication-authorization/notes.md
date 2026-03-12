# Study Notes: Implement User Authentication and Authorization

---

## 1. Microsoft Identity Platform

The Microsoft identity platform is the evolution of Azure Active Directory (now Microsoft Entra ID) for developers. It provides authentication-as-a-service using industry-standard protocols (OAuth 2.0 and OpenID Connect).

### Core Components

| Component | Purpose |
|-----------|---------|
| Microsoft Entra ID | Cloud identity provider (IdP) |
| OAuth 2.0 / OIDC endpoints | Standards-based auth endpoints |
| MSAL | Client libraries for token acquisition |
| App registrations | Define your app's identity |
| Microsoft Graph | Unified API for Microsoft 365 data |

### App Registrations

An app registration is your application's identity configuration in Microsoft Entra ID. When you register an app, you get:

- **Application (client) ID** -- Globally unique identifier for your app
- **Directory (tenant) ID** -- Identifies the Entra ID tenant
- **Client secret or certificate** -- Credential for confidential clients
- **Redirect URIs** -- Where tokens are sent after authentication

Key configuration settings:
- **Supported account types**: Single-tenant, multi-tenant, or personal Microsoft accounts
- **Platform configuration**: Web, SPA, mobile/desktop, or daemon
- **API permissions**: What resources the app can access
- **Expose an API**: Define scopes if your app is an API
- **Certificates & secrets**: Credentials for server-side apps

### Application Objects vs Service Principal Objects

This distinction is critical for the exam.

**Application Object**:
- The global definition of your app
- Lives in the "home" tenant where the app was registered
- One-to-one relationship with the app registration
- Template from which service principals are derived
- Defines: display name, redirect URIs, credentials, permissions requested

**Service Principal Object**:
- The local representation of an app in a specific tenant
- Created in every tenant where the app is used
- One-to-many relationship with the application object (one per tenant)
- Defines: what the app can actually do in that tenant, who can use it, what resources it can access

Three types of service principals:
1. **Application** -- Created when an app registration is made; local instance of a global app object
2. **Managed Identity** -- Represents a managed identity; provides identity for Azure resources to use without managing credentials
3. **Legacy** -- Created before app registrations existed

> **Exam tip**: An app registered in Tenant A that is used by Tenant B will have ONE application object (in Tenant A) and TWO service principals (one in each tenant).

### Single-Tenant vs Multi-Tenant Apps

| Aspect | Single-Tenant | Multi-Tenant |
|--------|--------------|--------------|
| Audience | One organization | Multiple organizations |
| Supported account types | "Accounts in this organizational directory only" | "Accounts in any organizational directory" |
| Service principals | One (in home tenant) | One per tenant that consents |
| Authority URL | `https://login.microsoftonline.com/{tenant-id}` | `https://login.microsoftonline.com/common` or `/organizations` |
| Consent | Home tenant admin only | Each tenant's admin must consent |
| Use case | Line-of-business apps | SaaS applications |

---

## 2. OAuth 2.0 and OpenID Connect Flows

### Authorization Code Flow (most common for web apps)

Best for: **Web apps with a server-side component**

```
User -> Browser -> /authorize endpoint -> Login -> Authorization code
Authorization code -> App server -> /token endpoint -> Access token + Refresh token
```

Steps:
1. App redirects user to `/authorize` endpoint
2. User authenticates and consents
3. Entra ID returns an authorization code to the redirect URI
4. App server exchanges the code for tokens at the `/token` endpoint
5. App uses the access token to call APIs

With PKCE (Proof Key for Code Exchange): Recommended for all public clients and now also for confidential clients. Adds a `code_verifier` and `code_challenge` to prevent authorization code interception.

### Client Credentials Flow

Best for: **Daemon/service applications with no user interaction**

```
App server -> /token endpoint (with client_id + client_secret or certificate) -> Access token
```

Key points:
- No user interaction -- the app authenticates as itself
- Uses application permissions (not delegated)
- Requires admin consent
- Access tokens represent the app, not a user
- Supports client_secret or client certificate (certificate is more secure)

### On-Behalf-Of (OBO) Flow

Best for: **Middle-tier APIs that need to call downstream APIs on behalf of the user**

```
User -> Frontend -> Access Token A -> Middle-tier API
Middle-tier API -> /token endpoint (with Token A + client credentials) -> Access Token B
Middle-tier API -> Downstream API (with Token B)
```

Key points:
- Middle-tier API exchanges the user's token for a new token targeting the downstream API
- Preserves the user's identity through the chain
- Uses the `urn:ietf:params:oauth:grant-type:jwt-bearer` grant type
- The middle-tier must be a confidential client

### Implicit Flow (DEPRECATED)

Previously used for SPAs. **Do not use for new applications.**

- Tokens returned directly in the URL fragment
- No refresh tokens
- Vulnerable to token leakage
- Replaced by: **Authorization Code Flow with PKCE**

> **Exam tip**: If a question asks about SPA authentication, the answer is Authorization Code Flow with PKCE, NOT implicit flow.

### Device Code Flow

Best for: **Input-constrained devices (IoT, CLI tools, smart TVs)**

```
App -> /devicecode endpoint -> Device code + User code + Verification URI
User -> Browser on another device -> verification URI -> Enter user code -> Login
App -> Polls /token endpoint -> Access token (after user completes auth)
```

Key points:
- App displays a code and URL for the user
- User opens a browser on another device to authenticate
- App polls the token endpoint until authentication completes
- Commonly used for Azure CLI authentication

### Flow Selection Summary

| Scenario | Flow |
|----------|------|
| Web app with server | Authorization Code |
| SPA (single-page app) | Authorization Code with PKCE |
| Daemon / background service | Client Credentials |
| API calling another API | On-Behalf-Of |
| CLI tool / IoT device | Device Code |
| Mobile app | Authorization Code with PKCE |

---

## 3. Microsoft Entra ID

### Users and Groups

- **Users**: Individual identities (cloud-only or synced from on-premises AD)
- **Groups**: Security groups or Microsoft 365 groups for organizing users
- **External identities**: Guest users from other tenants or identity providers (B2B)

### Roles

- **Built-in roles**: Global Administrator, Application Administrator, Cloud Application Administrator, etc.
- **Custom roles**: Define granular permissions for specific admin tasks
- **Application roles**: Defined in app registration manifest; assigned to users/groups for app-level RBAC

### Conditional Access Policies

Conditional access policies are if-then rules that enforce access controls:

- **Signals**: User/group, location, device, application, real-time risk
- **Decisions**: Block access, grant access (with requirements like MFA, compliant device, terms of use)
- **Enforcement**: Applied at authentication time by Entra ID

Developer considerations:
- Apps may receive a `claims challenge` when a conditional access policy requires additional auth
- Handle `MsalUiRequiredException` in MSAL to prompt re-authentication
- Use `Continuous Access Evaluation (CAE)` for near-real-time policy enforcement
- Test with conditional access "what if" tool

---

## 4. MSAL (Microsoft Authentication Library)

MSAL is the recommended library for acquiring tokens from the Microsoft identity platform. It replaces ADAL (Azure AD Authentication Library), which is deprecated.

### Client Application Types

| Type | Class | Use Case | Has Secrets |
|------|-------|----------|-------------|
| Public | `PublicClientApplication` | Desktop, mobile, SPA | No (cannot securely store secrets) |
| Confidential | `ConfidentialClientApplication` | Web apps, web APIs, daemons | Yes (client secret or certificate) |

### PublicClientApplication

```csharp
var app = PublicClientApplicationBuilder
    .Create(clientId)
    .WithAuthority(AadAuthorityAudience.AzureAdMyOrg)
    .WithTenantId(tenantId)
    .WithRedirectUri("http://localhost")
    .Build();
```

Token acquisition methods:
- `AcquireTokenInteractive(scopes)` -- Opens a browser for user login
- `AcquireTokenSilent(scopes, account)` -- Gets token from cache or refreshes
- `AcquireTokenByDeviceCode(scopes, callback)` -- Device code flow
- `AcquireTokenByIntegratedWindowsAuth(scopes)` -- Windows domain-joined machines

### ConfidentialClientApplication

```csharp
var app = ConfidentialClientApplicationBuilder
    .Create(clientId)
    .WithClientSecret(clientSecret)   // OR .WithCertificate(cert)
    .WithAuthority(new Uri($"https://login.microsoftonline.com/{tenantId}"))
    .Build();
```

Token acquisition methods:
- `AcquireTokenForClient(scopes)` -- Client credentials flow
- `AcquireTokenOnBehalfOf(scopes, userAssertion)` -- OBO flow
- `AcquireTokenByAuthorizationCode(scopes, authCode)` -- Auth code redemption
- `AcquireTokenSilent(scopes, account)` -- Gets token from cache

### Token Acquisition Pattern (Critical for Exam)

Always try silent acquisition first, then fall back to interactive:

```csharp
AuthenticationResult result;
try
{
    var accounts = await app.GetAccountsAsync();
    result = await app.AcquireTokenSilent(scopes, accounts.FirstOrDefault())
        .ExecuteAsync();
}
catch (MsalUiRequiredException)
{
    result = await app.AcquireTokenInteractive(scopes)
        .ExecuteAsync();
}
```

> **Exam tip**: The pattern of "try silent, catch MsalUiRequiredException, then interactive" appears frequently in exam questions.

### Token Cache

- **Default behavior**: In-memory cache (tokens lost when app restarts)
- **Desktop/mobile apps**: Serialize to file or OS-provided secure storage
- **Web apps**: Use distributed cache (Redis, SQL, in-memory distributed)
- **Confidential clients in web apps**: Must implement `IDistributedCache` for scalability

MSAL provides token cache serialization helpers:
- `Microsoft.Identity.Web.TokenCacheProviders.InMemory`
- `Microsoft.Identity.Web.TokenCacheProviders.Distributed`

### AuthenticationResult Properties

| Property | Description |
|----------|-------------|
| `AccessToken` | The token to attach to API requests |
| `IdToken` | Contains user claims (name, email, etc.) |
| `ExpiresOn` | When the access token expires |
| `Scopes` | The scopes granted |
| `Account` | Information about the authenticated user |
| `TenantId` | The tenant the user authenticated against |

---

## 5. Permissions and Consent

### Delegated vs Application Permissions

| Aspect | Delegated Permissions | Application Permissions |
|--------|----------------------|------------------------|
| Used by | Apps with signed-in users | Apps without signed-in users (daemons) |
| OAuth flow | Auth code, OBO, implicit | Client credentials |
| Effective permissions | Intersection of app permissions AND user permissions | Exactly the permissions granted |
| Consent | User or admin | Admin only |
| Scope format | `User.Read`, `Mail.Send` | `User.Read.All`, `Mail.Send` |

### Scope String Format

For Microsoft Graph:
- Short form: `User.Read`, `Mail.ReadWrite`
- Full form: `https://graph.microsoft.com/User.Read`
- `.default` scope: `https://graph.microsoft.com/.default` (requests all statically configured permissions)

For custom APIs:
- `api://{client-id}/{scope-name}`

### Consent Types

**User consent**: Users can consent to permissions that don't require admin consent. Configured in Entra ID under "User settings."

**Admin consent**: Required for high-privilege permissions (e.g., `User.Read.All`, `Directory.ReadWrite.All`). Admin consents on behalf of the entire organization.

**Incremental consent**: Apps can request permissions as needed rather than all upfront. Only available for delegated permissions.

> **Exam tip**: Application permissions always require admin consent. User delegation SAS also requires appropriate RBAC role assignment.

---

## 6. Shared Access Signatures (SAS)

A SAS is a signed URI that grants restricted access to Azure Storage resources. It appends a query string token to the resource URI containing authorization parameters.

### SAS Types

| Type | Signed With | Resources | Security Level |
|------|------------|-----------|---------------|
| **User Delegation SAS** | Entra ID user credentials (user delegation key) | Blob Storage only | Highest (recommended) |
| **Service SAS** | Storage account key | Single storage service (blob, queue, table, file) | Medium |
| **Account SAS** | Storage account key | One or more storage services | Medium |

> **Exam tip**: User delegation SAS is the most secure and is the recommended type. It is the answer when asked "which SAS type should you use?" unless there's a specific reason not to (e.g., non-blob resource).

### SAS Components

A SAS token contains these parameters (in the query string):

| Parameter | Description | Example |
|-----------|-------------|---------|
| `sv` | Storage service version | `2022-11-02` |
| `ss` | Signed services | `bfqt` (blob, file, queue, table) |
| `srt` | Signed resource types | `sco` (service, container, object) |
| `sp` | Signed permissions | `rwdlacup` |
| `se` | Signed expiry time | `2024-12-31T23:59:59Z` |
| `st` | Signed start time | `2024-01-01T00:00:00Z` |
| `sip` | Signed IP range | `168.1.5.60-168.1.5.70` |
| `spr` | Signed protocol | `https` |
| `sig` | Signature | HMAC-SHA256 hash |

### Stored Access Policies

A stored access policy provides an additional level of control over service-level SAS tokens:

- Defined on a container, queue, table, or file share
- Can modify start time, expiry time, and permissions of associated SAS tokens
- Can revoke a SAS by deleting or modifying the policy
- Maximum of 5 stored access policies per container

> **Exam tip**: Stored access policies are the primary way to revoke a service SAS. User delegation SAS can be revoked by revoking the user delegation key.

### SAS Best Practices

1. **Always use HTTPS** (`spr=https`)
2. **Use user delegation SAS** when possible (Blob Storage)
3. **Set the shortest practical expiry time**
4. **Apply minimum-required permissions** (principle of least privilege)
5. **Use stored access policies** for service SAS to enable revocation
6. **Use a near-term expiry** and let clients request a new SAS when needed
7. **Validate all SAS parameters** on the server side
8. **Have a revocation plan**: stored access policies, regenerating keys, or revoking user delegation keys
9. **Restrict IP ranges** when possible (`sip`)
10. **Design applications to handle SAS expiration gracefully**

### How to Revoke SAS

| SAS Type | Revocation Method |
|----------|------------------|
| Service SAS (with stored access policy) | Delete or modify the stored access policy |
| Service SAS (ad-hoc, no policy) | Regenerate the storage account key |
| Account SAS | Regenerate the storage account key |
| User Delegation SAS | Revoke the user delegation key or wait for expiry |

---

## 7. Microsoft Graph

Microsoft Graph is the unified API endpoint for accessing Microsoft 365 data and intelligence.

### Endpoint

```
https://graph.microsoft.com/{version}/{resource}?{query-parameters}
```

Versions:
- `v1.0` -- Generally available, stable
- `beta` -- Preview features, may change

### Common Resources and Endpoints

| Resource | Endpoint | Description |
|----------|----------|-------------|
| Current user | `GET /me` | Signed-in user's profile |
| User by ID | `GET /users/{id}` | Specific user |
| All users | `GET /users` | List of users |
| Groups | `GET /groups` | List of groups |
| User's mail | `GET /me/messages` | User's email messages |
| Send mail | `POST /me/sendMail` | Send email on behalf of user |
| Calendar events | `GET /me/events` | User's calendar events |
| OneDrive files | `GET /me/drive/root/children` | Root folder contents |
| User's photo | `GET /me/photo/$value` | Profile photo binary |
| Manager | `GET /me/manager` | User's manager |
| Direct reports | `GET /me/directReports` | User's direct reports |

### OData Query Parameters

| Parameter | Purpose | Example |
|-----------|---------|---------|
| `$select` | Choose specific properties | `?$select=displayName,mail` |
| `$filter` | Filter results | `?$filter=startswith(displayName,'J')` |
| `$orderby` | Sort results | `?$orderby=displayName desc` |
| `$top` | Limit number of results | `?$top=10` |
| `$skip` | Skip results (pagination) | `?$skip=10` |
| `$expand` | Include related entities | `?$expand=members` |
| `$count` | Include count of results | `?$count=true` |
| `$search` | Search across properties | `?$search="displayName:John"` |

Multiple parameters: `?$select=displayName,mail&$filter=department eq 'IT'&$top=5`

### Batch Requests

Combine multiple Graph requests in a single HTTP call:

```json
POST https://graph.microsoft.com/v1.0/$batch
Content-Type: application/json

{
  "requests": [
    { "id": "1", "method": "GET", "url": "/me" },
    { "id": "2", "method": "GET", "url": "/me/messages?$top=5" },
    { "id": "3", "method": "GET", "url": "/me/events?$top=5" }
  ]
}
```

Key points:
- Maximum 20 requests per batch
- Requests can declare dependencies using `dependsOn`
- Each request in the batch gets its own status code
- Individual requests can fail independently

### .NET SDK (Microsoft.Graph)

The Microsoft Graph .NET SDK provides a strongly typed model:

```csharp
// NuGet packages:
// Microsoft.Graph
// Azure.Identity

var credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
var graphClient = new GraphServiceClient(credential);

// Get user
var user = await graphClient.Me.GetAsync();

// List users with query parameters
var users = await graphClient.Users.GetAsync(config =>
{
    config.QueryParameters.Select = new[] { "displayName", "mail" };
    config.QueryParameters.Top = 10;
    config.QueryParameters.Filter = "department eq 'Engineering'";
});
```

### Permissions Required for Common Operations

| Operation | Delegated Permission | Application Permission |
|-----------|---------------------|----------------------|
| Read user profile | `User.Read` | `User.Read.All` |
| List users | `User.ReadBasic.All` | `User.Read.All` |
| Send mail | `Mail.Send` | `Mail.Send` |
| Read mail | `Mail.Read` | `Mail.Read` |
| Read calendar | `Calendars.Read` | `Calendars.Read` |
| Read groups | `Group.Read.All` | `Group.Read.All` |
| Read files | `Files.Read` | `Files.Read.All` |

---

## 8. Conditional Access and MFA for Developers

### What Developers Need to Know

Conditional access is configured by admins, but developers must handle its effects:

1. **Claims challenges**: When conditional access requires additional auth, the API returns a 401 with a `WWW-Authenticate` header containing a `claims` directive.

2. **Handling in MSAL**:
```csharp
catch (MsalServiceException ex) when (ex.Claims != null)
{
    // Conditional access triggered -- re-authenticate with claims
    var result = await app.AcquireTokenInteractive(scopes)
        .WithClaims(ex.Claims)
        .ExecuteAsync();
}
```

3. **Continuous Access Evaluation (CAE)**:
   - Enables near-real-time enforcement of policy changes
   - Access tokens may be long-lived (up to 28 hours) but revocable
   - Client must handle `insufficient_claims` error by requesting new token with the specified claims

4. **Best practices**:
   - Never cache tokens outside of MSAL's built-in cache
   - Always handle `MsalUiRequiredException`
   - Test your app with conditional access policies enabled
   - Use the `WithClaims()` method when re-authenticating after a claims challenge

---

## Key Exam Concepts Summary

1. **Application object vs service principal**: One app object, one service principal per tenant
2. **Token acquisition pattern**: Silent first, then interactive on `MsalUiRequiredException`
3. **PublicClientApplication**: No secrets, for desktop/mobile/SPA
4. **ConfidentialClientApplication**: Has secrets/certificates, for web apps/APIs/daemons
5. **Client credentials flow**: App-only, no user, application permissions, admin consent required
6. **User delegation SAS**: Most secure SAS type, uses Entra ID credentials, Blob Storage only
7. **Stored access policies**: Enable revocation of service SAS
8. **Microsoft Graph**: `https://graph.microsoft.com/v1.0/` is the stable endpoint
9. **Delegated permissions**: Effective permissions = intersection of app permissions and user permissions
10. **Application permissions**: Always require admin consent, represent the app acting as itself
