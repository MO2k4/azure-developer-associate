# Practice Questions - Implement Secure Azure Solutions

## Question 1

You are developing an ASP.NET Core application hosted in Azure App Service. The application needs to read secrets from Azure Key Vault. You want to follow security best practices and minimize credential management overhead.

Which approach should you use?

A. Store the Key Vault access key in the App Service application settings
B. Create a service principal and store the client secret in the app's appsettings.json
C. Enable a system-assigned managed identity on the App Service and grant it access to Key Vault
D. Use a shared access signature (SAS) token to access Key Vault

<details>
<summary>Answer</summary>

**C. Enable a system-assigned managed identity on the App Service and grant it access to Key Vault**

Managed identities eliminate the need to manage credentials. Azure automatically handles identity creation and credential rotation. Key Vault does not support SAS tokens (D is invalid). Storing secrets in application settings (A) or config files (B) is insecure and against best practices.

</details>

---

## Question 2

You need to grant an application access to read a specific secret in Azure Key Vault, but not other secrets in the same vault. Which authorization model should you use?

A. Vault access policy
B. Azure RBAC with scope at the secret level
C. Shared access signature
D. Key Vault firewall rules

<details>
<summary>Answer</summary>

**B. Azure RBAC with scope at the secret level**

Vault access policies (A) apply to the entire vault and cannot restrict access to individual secrets. Azure RBAC allows scoping permissions to individual keys, secrets, or certificates. Key Vault does not support SAS (C). Firewall rules (D) control network access, not authorization.

</details>

---

## Question 3

You have an Azure Key Vault with soft delete enabled and purge protection enabled. A developer accidentally deletes a secret. The retention period is set to 90 days. What is true?

A. The secret is immediately permanently deleted
B. The secret can be recovered, but an administrator can purge it before 90 days
C. The secret can be recovered, and it cannot be permanently purged until the 90-day retention period expires
D. The secret is moved to a separate recovery vault

<details>
<summary>Answer</summary>

**C. The secret can be recovered, and it cannot be permanently purged until the 90-day retention period expires**

With both soft delete and purge protection enabled, deleted objects are retained for the full retention period and cannot be permanently purged by anyone, including administrators, until the period expires. There is no separate recovery vault (D).

</details>

---

## Question 4

You are configuring an App Service to use Key Vault references for application settings. Which of the following is the correct reference format?

A. `@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/mysecret/)`
B. `$KeyVault(https://myvault.vault.azure.net/secrets/mysecret/)`
C. `keyvault://myvault.vault.azure.net/secrets/mysecret`
D. `@Azure.KeyVault(VaultUrl=https://myvault.vault.azure.net;Secret=mysecret)`

<details>
<summary>Answer</summary>

**A. `@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/mysecret/)`**

The correct format uses `@Microsoft.KeyVault()` with either `SecretUri` or the combination of `VaultName`, `SecretName`, and optionally `SecretVersion`. The other formats are invalid.

</details>

---

## Question 5

What permission does the App Service managed identity need on Key Vault to resolve Key Vault references in application settings?

A. List and Get permissions on secrets
B. Only Get permission on secrets
C. Key Vault Administrator role
D. Key Vault Reader role

<details>
<summary>Answer</summary>

**B. Only Get permission on secrets**

Key Vault references require only the **Get** permission on secrets. The List permission is not needed because the app is referencing a specific secret by URI. Key Vault Reader (D) provides read access to metadata only, not secret values. Key Vault Administrator (C) provides excessive permissions.

</details>

---

## Question 6

You have multiple Azure App Services that all need the same identity to access Azure Key Vault and Azure Storage. The applications are frequently redeployed. What type of managed identity should you use?

A. System-assigned managed identity on each App Service
B. A single user-assigned managed identity shared across all App Services
C. Service principal with client certificate
D. System-assigned managed identity on a dedicated VM

<details>
<summary>Answer</summary>

**B. A single user-assigned managed identity shared across all App Services**

User-assigned managed identities can be shared across multiple resources and have an independent lifecycle. When App Services are redeployed, the user-assigned identity and its permissions persist. System-assigned identities (A) are deleted and recreated with the resource, requiring permission reassignment. A VM identity (D) cannot be used by App Services.

</details>

---

## Question 7

In which order does `DefaultAzureCredential` attempt to authenticate?

A. Managed Identity -> Azure CLI -> Environment Variables -> Interactive Browser
B. Environment Variables -> Managed Identity -> Azure CLI -> Interactive Browser
C. Azure CLI -> Managed Identity -> Environment Variables -> Interactive Browser
D. Environment Variables -> Azure CLI -> Managed Identity -> Interactive Browser

<details>
<summary>Answer</summary>

**B. Environment Variables -> Managed Identity -> Azure CLI -> Interactive Browser**

The full order is: (1) Environment Variables, (2) Workload Identity, (3) Managed Identity, (4) Azure CLI, (5) Azure PowerShell, (6) Azure Developer CLI, (7) Interactive Browser (if enabled). This means environment variables take highest precedence, followed by managed identity in Azure environments.

</details>

---

## Question 8

You need to store encryption keys in Azure Key Vault with FIPS 140-2 Level 2 compliance. Which Key Vault tier should you use?

A. Standard tier
B. Premium tier
C. Basic tier
D. Enterprise tier

<details>
<summary>Answer</summary>

**B. Premium tier**

The Premium tier supports HSM-protected keys that meet FIPS 140-2 Level 2 compliance requirements. The Standard tier only provides software-protected keys (FIPS 140-2 Level 1). There is no Basic or Enterprise tier for Key Vault.

</details>

---

## Question 9

You are implementing dynamic configuration refresh in an ASP.NET Core application using Azure App Configuration. You want to update multiple configuration values atomically. Which approach should you use?

A. Update each key individually; the application will detect changes on the next request
B. Use a sentinel key -- update all values first, then update the sentinel key to trigger a refresh of all values
C. Restart the application after making configuration changes
D. Use Azure Event Grid to push configuration changes to the application

<details>
<summary>Answer</summary>

**B. Use a sentinel key -- update all values first, then update the sentinel key to trigger a refresh of all values**

The sentinel key pattern ensures atomic configuration updates. The application only polls the sentinel key (not every individual key). When it detects a change in the sentinel key with `refreshAll: true`, it reloads all configuration values at once. This prevents the application from seeing a partial update.

</details>

---

## Question 10

You are configuring Azure App Configuration to load environment-specific settings. You have the following configuration:

| Key | Label | Value |
|-----|-------|-------|
| App:Color | (null) | white |
| App:Color | Production | blue |
| App:Size | (null) | 14 |

Your code uses:
```csharp
options.Select(KeyFilter.Any, LabelFilter.Null)
       .Select(KeyFilter.Any, "Production");
```

What value will `Configuration["App:Color"]` return?

A. white
B. blue
C. null
D. An error occurs

<details>
<summary>Answer</summary>

**B. blue**

Later `.Select()` calls override earlier ones for matching keys. The first `.Select()` loads `App:Color = white` (null label). The second `.Select()` loads `App:Color = blue` (Production label), which overrides the previous value. `App:Size` remains 14 because there is no Production-labeled version.

</details>

---

## Question 11

You are configuring Key Vault references in Azure App Configuration. What does the application need access to?

A. Only Azure App Configuration
B. Only Azure Key Vault
C. Both Azure App Configuration and Azure Key Vault
D. Azure App Configuration, Key Vault, and Azure Active Directory

<details>
<summary>Answer</summary>

**C. Both Azure App Configuration and Azure Key Vault**

When App Configuration contains Key Vault references, the application must have read access to App Configuration (to read the reference) AND read access to Key Vault (to resolve the secret value). The App Configuration SDK automatically detects the Key Vault reference content type and uses the configured credential to fetch the secret from Key Vault.

</details>

---

## Question 12

A system-assigned managed identity is deleted. When does this happen?

A. When the administrator manually deletes the identity from Microsoft Entra ID
B. When the Azure resource it is associated with is deleted
C. After 90 days of inactivity
D. When the resource group is moved to a different subscription

<details>
<summary>Answer</summary>

**B. When the Azure resource it is associated with is deleted**

A system-assigned managed identity is tied to the lifecycle of the Azure resource. When the resource (e.g., App Service, VM) is deleted, the identity is automatically deleted from Microsoft Entra ID. This is the key difference from user-assigned identities, which have an independent lifecycle.

</details>

---

## Question 13

You need to create a Key Vault secret with an expiration date using the .NET SDK. Which approach is correct?

A. `await client.SetSecretAsync("name", "value", DateTime.UtcNow.AddDays(90));`
B. Create a `KeyVaultSecret` object, set `Properties.ExpiresOn`, then call `SetSecretAsync`
C. Set the expiration in the Key Vault access policy
D. Expiration dates can only be set using the Azure Portal

<details>
<summary>Answer</summary>

**B. Create a `KeyVaultSecret` object, set `Properties.ExpiresOn`, then call `SetSecretAsync`**

```csharp
var secret = new KeyVaultSecret("name", "value");
secret.Properties.ExpiresOn = DateTimeOffset.UtcNow.AddDays(90);
await client.SetSecretAsync(secret);
```

The `SetSecretAsync(string, string)` overload does not accept an expiration parameter. You must create a `KeyVaultSecret` object and configure its properties. Access policies control authorization, not secret metadata (C).

</details>

---

## Question 14

Which of the following Azure services can have a managed identity assigned to it? (Select all that apply)

A. Azure App Service
B. Azure Virtual Machines
C. Azure Key Vault
D. Azure Functions
E. Azure Storage Account

<details>
<summary>Answer</summary>

**A, B, and D -- Azure App Service, Azure Virtual Machines, and Azure Functions**

Managed identities can be assigned to compute/application services that need to authenticate to other services. Azure Key Vault (C) and Azure Storage (E) are target services that accept authentication tokens but do not themselves need managed identities to call other services. Key Vault and Storage are resources you grant access TO, not resources that need their own identity.

</details>

---

## Question 15

You are implementing feature flags in an ASP.NET Core application using Azure App Configuration. You want a feature to be enabled only for users in the "BetaTesters" group with a 50% rollout. Which feature filter should you use?

A. TimeWindowFilter
B. TargetingFilter
C. PercentageFilter
D. AlwaysOnFilter

<details>
<summary>Answer</summary>

**B. TargetingFilter**

The Targeting filter allows you to enable features for specific users, groups (with rollout percentages), and a default rollout percentage. You can configure it to target the "BetaTesters" group with a 50% rollout. TimeWindowFilter (A) is for time-based activation. PercentageFilter (C) applies to all users equally without group targeting. AlwaysOnFilter (D) enables the feature for everyone.

</details>
