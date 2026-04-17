# Practice Questions: User Authentication and Authorization

---

## Question 1: OAuth Flow Selection

You are developing a daemon service that runs as a background process on a server. The service needs to read user mailboxes in your organization without any user interaction. Which OAuth 2.0 flow should you use?

A. Authorization code flow
B. Implicit flow
C. Client credentials flow
D. Device code flow

<details>
<summary>Answer</summary>

**C. Client credentials flow**

The client credentials flow is designed for daemon/service applications that run without user interaction. The application authenticates as itself (not on behalf of a user) using its own credentials (client secret or certificate). This flow uses application permissions, which require admin consent.

- A is wrong: Authorization code flow requires user interaction (sign-in).
- B is wrong: Implicit flow is deprecated and also requires user interaction.
- D is wrong: Device code flow requires a user to authenticate on a separate device.
</details>

---

## Question 2: MSAL Application Type

You are building a WPF desktop application that allows users to sign in and access their OneDrive files. Which MSAL client type should you use?

A. ConfidentialClientApplication with client secret
B. ConfidentialClientApplication with certificate
C. PublicClientApplication
D. ManagedIdentityApplication

<details>
<summary>Answer</summary>

**C. PublicClientApplication**

Desktop applications are public clients because they cannot securely store secrets. Users can decompile or inspect the application, so any embedded secret would be exposed. PublicClientApplication is the correct choice for desktop, mobile, and single-page applications.

- A and B are wrong: ConfidentialClientApplication is for server-side apps (web apps, web APIs, daemons) that can securely store credentials.
- D is wrong: ManagedIdentityApplication is for Azure-hosted resources using managed identities.
</details>

---

## Question 3: Token Acquisition Pattern

You are implementing MSAL authentication in a .NET application. Which code pattern correctly implements token acquisition best practices?

A. Always call `AcquireTokenInteractive` to ensure a fresh token
B. Call `AcquireTokenSilent` first, then fall back to `AcquireTokenInteractive` when `MsalUiRequiredException` is thrown
C. Check the token expiry manually and call `AcquireTokenInteractive` if expired
D. Call `AcquireTokenForClient` for all application types

<details>
<summary>Answer</summary>

**B. Call `AcquireTokenSilent` first, then fall back to `AcquireTokenInteractive` when `MsalUiRequiredException` is thrown**

This is the recommended MSAL pattern. `AcquireTokenSilent` checks the token cache and attempts to refresh tokens automatically. If it fails (cache empty, refresh token expired, or conditional access requires re-authentication), it throws `MsalUiRequiredException`, at which point you fall back to interactive authentication.

- A is wrong: Always prompting the user for login is a poor user experience and ignores the token cache.
- C is wrong: MSAL handles token expiry and refresh internally; manual expiry checks bypass MSAL's refresh logic.
- D is wrong: `AcquireTokenForClient` is only for the client credentials flow (daemons), not for user-facing apps.
</details>

---

## Question 4: SAS Type Selection

Your application needs to grant temporary read access to blobs in Azure Blob Storage. You want to use the most secure method possible. Which SAS type should you use?

A. Account SAS
B. Service SAS with a stored access policy
C. User delegation SAS
D. Service SAS without a stored access policy

<details>
<summary>Answer</summary>

**C. User delegation SAS**

User delegation SAS is the most secure SAS type because it is signed with Microsoft Entra ID credentials rather than the storage account key. If the storage account key is compromised, all SAS tokens created with that key are also compromised. User delegation SAS avoids this risk.

- A is wrong: Account SAS is signed with the storage account key and grants broad access.
- B is wrong: While stored access policies add revocation capability, the SAS is still signed with the storage account key.
- D is wrong: Ad-hoc service SAS is the least manageable option and uses the storage account key.

Note: User delegation SAS only works with Blob Storage. For other services (Queue, Table, File), you must use service or account SAS.
</details>

---

## Question 5: Application Object vs Service Principal

A developer registers a multi-tenant application in Tenant A. Users in Tenant B and Tenant C both consent to the application. How many application objects and service principal objects exist?

A. 3 application objects and 3 service principals
B. 1 application object and 3 service principals
C. 1 application object and 1 service principal
D. 3 application objects and 1 service principal

<details>
<summary>Answer</summary>

**B. 1 application object and 3 service principals**

There is always exactly one application object, which lives in the home tenant (Tenant A) where the app was registered. A service principal is created in every tenant that uses the application. So Tenant A, B, and C each have their own service principal -- totaling 3 service principals.

- A is wrong: There is only one application object regardless of how many tenants use the app.
- C is wrong: Each tenant gets its own service principal.
- D is wrong: Application objects exist only in the home tenant.
</details>

---

## Question 6: Permissions and Consent

Your web API needs to read all users' profiles in the organization without requiring each user to sign in. Which type of permission and consent model should you use?

A. Delegated permissions with user consent
B. Delegated permissions with admin consent
C. Application permissions with admin consent
D. Application permissions with user consent

<details>
<summary>Answer</summary>

**C. Application permissions with admin consent**

When an application needs to access data without a signed-in user (e.g., reading all users' profiles), it needs application permissions. Application permissions always require admin consent because they grant the application broad access to organizational data.

- A is wrong: Delegated permissions require a signed-in user and are scoped to that user's access.
- B is wrong: Even with admin consent, delegated permissions still require a user context.
- D is wrong: Application permissions cannot be granted through user consent; they always require admin consent.
</details>

---

## Question 7: Microsoft Graph Query Parameters

You need to retrieve the display name and email of the first 5 users in the Engineering department, sorted by display name. Which Microsoft Graph request is correct?

A. `GET /users?$select=displayName,mail&$filter=department eq 'Engineering'&$top=5&$orderby=displayName`
B. `GET /users?$fields=displayName,mail&$where=department eq 'Engineering'&$limit=5&$sort=displayName`
C. `GET /users?$select=displayName,mail&$filter=department = 'Engineering'&$top=5&$orderby=displayName`
D. `GET /users?$select=displayName,mail&$filter=department eq 'Engineering'&$first=5&$orderby=displayName`

<details>
<summary>Answer</summary>

**A. `GET /users?$select=displayName,mail&$filter=department eq 'Engineering'&$top=5&$orderby=displayName`**

Microsoft Graph uses OData query parameters: `$select` for choosing properties, `$filter` with the `eq` operator for equality, `$top` for limiting results, and `$orderby` for sorting.

- B is wrong: `$fields`, `$where`, `$limit`, and `$sort` are not valid OData parameters.
- C is wrong: The filter operator must be `eq`, not `=`.
- D is wrong: The parameter is `$top`, not `$first`.
</details>

---

## Question 8: Stored Access Policies

You created a service SAS for a blob container that is associated with a stored access policy. A security incident requires you to immediately revoke access. What should you do?

A. Regenerate the storage account keys
B. Delete or modify the stored access policy
C. Delete the blob container
D. Disable public access on the storage account

<details>
<summary>Answer</summary>

**B. Delete or modify the stored access policy**

When a service SAS is associated with a stored access policy, deleting or modifying that policy immediately invalidates all SAS tokens that reference it. This is the intended and most targeted way to revoke SAS tokens.

- A is wrong: While regenerating keys would work, it would also invalidate ALL SAS tokens and other key-based access, not just the compromised ones. It's a much broader action.
- C is wrong: Deleting the container is an extreme action that destroys data.
- D is wrong: Public access settings are unrelated to SAS token authorization.
</details>

---

## Question 9: Microsoft Graph Batch Requests

What is the maximum number of individual requests you can include in a single Microsoft Graph batch request?

A. 5
B. 10
C. 20
D. 50

<details>
<summary>Answer</summary>

**C. 20**

Microsoft Graph batch requests support a maximum of 20 individual requests per batch. Each request in the batch can use different HTTP methods and target different endpoints. Requests can also declare dependencies on other requests in the batch using the `dependsOn` property.
</details>

---

## Question 10: SPA Authentication

You are building a single-page application (SPA) that needs to authenticate users and call a protected web API. Which authentication flow should you implement?

A. Implicit flow
B. Authorization code flow with PKCE
C. Client credentials flow
D. Resource owner password credentials flow

<details>
<summary>Answer</summary>

**B. Authorization code flow with PKCE**

For SPAs, the authorization code flow with PKCE (Proof Key for Code Exchange) is the recommended approach. The implicit flow was previously used for SPAs but is now deprecated due to security concerns (tokens exposed in URL fragments, no refresh tokens).

- A is wrong: Implicit flow is deprecated. Microsoft recommends migrating to auth code flow with PKCE.
- C is wrong: Client credentials flow is for daemon apps with no user interaction.
- D is wrong: ROPC is not recommended and doesn't work with many scenarios (MFA, federated auth).
</details>

---

## Question 11: Effective Permissions

An application is configured with the delegated permission `Mail.ReadWrite`. A user who has read-only access to mailboxes signs in. What are the effective permissions?

A. Mail.ReadWrite (the app permission takes precedence)
B. Mail.Read (the intersection of app and user permissions)
C. No access (the permissions conflict)
D. Full mailbox access (delegated permissions grant elevated access)

<details>
<summary>Answer</summary>

**B. Mail.Read (the intersection of app and user permissions)**

For delegated permissions, the effective permissions are the intersection of the permissions granted to the app AND the permissions the signed-in user has. The app requested `Mail.ReadWrite`, but the user only has read access to mailboxes, so the effective permission is read-only.

This is a key distinction from application permissions, where the app gets exactly the permissions granted (there is no user to intersect with).
</details>

---

## Question 12: MSAL ConfidentialClient Credentials

You are deploying a web API to production. The API uses MSAL's ConfidentialClientApplication to acquire tokens. Which credential type is recommended for production?

A. Client secret
B. Client certificate
C. Username and password
D. Device code

<details>
<summary>Answer</summary>

**B. Client certificate**

Client certificates are more secure than client secrets for production environments. Certificates provide stronger authentication because the private key never leaves the server, while client secrets are essentially passwords that can be copied or leaked. Microsoft recommends certificates for production confidential client applications.

- A is wrong: While client secrets work, they are less secure than certificates and are better suited for development/testing.
- C is wrong: Username/password (ROPC) is not appropriate for web APIs and is generally discouraged.
- D is wrong: Device code flow is for input-constrained devices, not web APIs.
</details>

---

## Question 13: User Delegation SAS Prerequisites

You want to create a user delegation SAS for Azure Blob Storage. Which of the following is required?

A. The storage account key
B. A stored access policy on the container
C. The user must be assigned an appropriate RBAC role such as Storage Blob Data Contributor
D. The blob must have public access enabled

<details>
<summary>Answer</summary>

**C. The user must be assigned an appropriate RBAC role such as Storage Blob Data Contributor**

User delegation SAS is created using Microsoft Entra ID credentials. The identity requesting the user delegation key must have an appropriate RBAC role (e.g., Storage Blob Data Contributor, Storage Blob Data Reader, or Storage Blob Delegator). The storage account key is not used.

- A is wrong: User delegation SAS specifically avoids using the storage account key.
- B is wrong: Stored access policies are used with service SAS, not user delegation SAS. User delegation SAS does not support stored access policies.
- D is wrong: Public access is a separate feature and is not required for SAS.
</details>

---

## Question 14: Microsoft Graph SDK

You are using the Microsoft Graph .NET SDK to list users. You need to include a `ConsistencyLevel: eventual` header. Why is this header required?

A. It enables write operations on the Graph API
B. It is required for advanced query capabilities like `$count`, `$search`, and certain `$filter` operations
C. It enables batching of multiple requests
D. It is required for all Microsoft Graph API calls

<details>
<summary>Answer</summary>

**B. It is required for advanced query capabilities like `$count`, `$search`, and certain `$filter` operations**

The `ConsistencyLevel: eventual` header enables advanced query capabilities in Microsoft Graph. Without it, certain filter operations (like `startsWith` on some properties), `$count`, and `$search` will fail. This header indicates that the client accepts eventually consistent results, which enables the use of an index that supports these advanced queries.

- A is wrong: Write operations do not require this header.
- C is wrong: Batching uses the `$batch` endpoint, not this header.
- D is wrong: Most basic Graph API calls work without this header.
</details>

---

## Question 15: On-Behalf-Of Flow

A user authenticates to a front-end web application and receives an access token. The web application calls a middle-tier API, which needs to call Microsoft Graph on behalf of the user. Which flow should the middle-tier API use?

A. Authorization code flow
B. Client credentials flow
C. On-behalf-of flow
D. Implicit flow

<details>
<summary>Answer</summary>

**C. On-behalf-of flow**

The on-behalf-of (OBO) flow is designed for this exact scenario: a middle-tier service needs to call a downstream API while preserving the user's identity. The middle-tier API exchanges the user's access token for a new token that targets the downstream API (Microsoft Graph in this case).

- A is wrong: Authorization code flow requires user interaction with a browser, which isn't appropriate for a middle-tier API.
- B is wrong: Client credentials flow would call Graph as the application, not on behalf of the user. The user's identity and permissions would be lost.
- D is wrong: Implicit flow is deprecated and requires browser interaction.

Key detail: The middle-tier API must be a confidential client (it has a client secret or certificate) to perform the OBO flow.
</details>
