# Practice Questions - Azure App Configuration

## Question 1

You are implementing dynamic configuration refresh in an ASP.NET Core application using Azure App Configuration. You want to update multiple configuration values atomically. Which approach should you use?

A. Update each key individually; the application will detect changes on the next request
B. Use a sentinel key -- update all values first, then update the sentinel key to trigger a refresh of all values
C. Restart the application after making configuration changes
D. Use Azure Event Grid to push configuration changes to the application

<details>
<summary>Answer</summary>

**B. Use a sentinel key -- update all values first, then update the sentinel key to trigger a refresh of all values**

The sentinel key pattern ensures atomic configuration updates. The application only polls the sentinel key. When it detects a change with `refreshAll: true`, it reloads all configuration values at once.
</details>

---

## Question 2

You are configuring Azure App Configuration to load environment-specific settings. You have:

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

Later `.Select()` calls override earlier ones for matching keys. The first `.Select()` loads `App:Color = white` (null label). The second `.Select()` loads `App:Color = blue` (Production label), which overrides the previous value.
</details>

---

## Question 3

You are configuring Key Vault references in Azure App Configuration. What does the application need access to?

A. Only Azure App Configuration
B. Only Azure Key Vault
C. Both Azure App Configuration and Azure Key Vault
D. Azure App Configuration, Key Vault, and Azure Active Directory

<details>
<summary>Answer</summary>

**C. Both Azure App Configuration and Azure Key Vault**

The application must have read access to App Configuration (to read the reference) AND read access to Key Vault (to resolve the secret value).
</details>

---

## Question 4

You are implementing feature flags using Azure App Configuration. You want a feature enabled only for users in the "BetaTesters" group with a 50% rollout. Which feature filter should you use?

A. TimeWindowFilter
B. TargetingFilter
C. PercentageFilter
D. AlwaysOnFilter

<details>
<summary>Answer</summary>

**B. TargetingFilter**

The Targeting filter allows enabling features for specific users, groups (with rollout percentages), and a default rollout percentage.
</details>

---

## Question 5

You are implementing feature flags in an ASP.NET Core application using Azure App Configuration. You want the "NewDashboard" feature to be enabled for all users in the "InternalTesters" group, 20% of users in the "ExternalBeta" group, and 5% of all other users. Which feature filter and configuration should you use?

A. Percentage filter with Value = 5
B. TimeWindow filter with Start set to the current date
C. Targeting filter with Users, Groups with RolloutPercentage, and DefaultRolloutPercentage
D. Two separate feature flags with different percentage filters

<details>
<summary>Answer</summary>

**C. Targeting filter with Users, Groups with RolloutPercentage, and DefaultRolloutPercentage**

The Targeting filter supports the exact scenario described: specific groups with different rollout percentages and a default percentage for everyone else. Configure it with `Groups: [{"Name": "InternalTesters", "RolloutPercentage": 100}, {"Name": "ExternalBeta", "RolloutPercentage": 20}]` and `DefaultRolloutPercentage: 5`. The percentage filter (A) cannot differentiate between groups. TimeWindow (B) is time-based, not user-based.

</details>

---

## Question 6

Your application loads Azure App Configuration values using the following code:

```csharp
options.Select(KeyFilter.Any, LabelFilter.Null)
       .Select(KeyFilter.Any, "Staging");
```

The configuration store has these values:

| Key | Label | Value |
|-----|-------|-------|
| App:Theme | (null) | light |
| App:Theme | Staging | dark |
| App:MaxItems | (null) | 50 |

What are the values of `App:Theme` and `App:MaxItems` in the application?

A. App:Theme = "light", App:MaxItems = "50"
B. App:Theme = "dark", App:MaxItems = "50"
C. App:Theme = "dark", App:MaxItems = null
D. App:Theme = "light", App:MaxItems = null

<details>
<summary>Answer</summary>

**B. App:Theme = "dark", App:MaxItems = "50"**

The second `.Select()` call overrides values from the first for matching keys. `App:Theme` exists with both the null label ("light") and the "Staging" label ("dark"). The Staging value overrides the null value, so `App:Theme` = "dark". `App:MaxItems` only exists with the null label, so it retains the value "50" from the first `.Select()`.

</details>

---

## Question 7

You need to ensure that your application's configuration can be rolled back to a known-good state if a deployment causes issues. Which Azure App Configuration feature should you use?

A. Labels with version numbers
B. Configuration snapshots
C. Soft delete with recovery
D. Key Vault references with secret versioning

<details>
<summary>Answer</summary>

**B. Configuration snapshots**

Configuration snapshots capture an immutable, point-in-time view of your configuration. If a deployment introduces bad configuration, you can load the previous snapshot to restore known-good values. Labels (A) could achieve a similar effect but require manual management. Soft delete (C) applies to deleted key-values, not to value changes. Key Vault references (D) only apply to secrets, not general configuration.

</details>

---

## Question 8

You create a custom feature filter named "BrowserFilter" that checks the user agent string. The filter is registered in your application, but the feature flag in App Configuration references the filter name "Browser". The feature always evaluates to false. What is the likely cause?

A. Custom filters are not supported with Azure App Configuration
B. The filter class is missing the `[FilterAlias("Browser")]` attribute, so the filter name does not match
C. Custom filters require the Premium tier of App Configuration
D. The feature flag must be set to `enabled: false` for custom filters to work

<details>
<summary>Answer</summary>

**B. The filter class is missing the `[FilterAlias("Browser")]` attribute, so the filter name does not match**

The feature management library matches filter names from App Configuration to filter classes using the `[FilterAlias]` attribute. If the attribute is missing or does not match the name in App Configuration, the filter is not found and the feature evaluates to its default state (false when no matching filter). Custom filters work on all App Configuration tiers (A, C are wrong). Features must be `enabled: true` for filters to be evaluated (D is wrong).

</details>

---

## Question 9

Your ASP.NET Core application uses Azure App Configuration with dynamic refresh. After updating configuration values and the sentinel key in the App Configuration store, the application does not pick up the new values. You have confirmed the cache expiration interval is set to 30 seconds. What is the most likely cause?

A. The `UseFeatureFlags()` method was not called in the configuration setup
B. The `app.UseAzureAppConfiguration()` middleware was not added to the request pipeline
C. The application is using `IOptions<T>` instead of `IOptionsSnapshot<T>` to access the settings
D. The sentinel key was updated before the other configuration values

<details>
<summary>Answer</summary>

**B. The `app.UseAzureAppConfiguration()` middleware was not added to the request pipeline**

The `UseAzureAppConfiguration()` middleware is required for dynamic refresh to work. It intercepts incoming requests and checks whether the cache has expired. Without it, the configuration provider never re-reads values from App Configuration. Using `IOptions<T>` instead of `IOptionsSnapshot<T>` (C) would also prevent seeing updates, but the middleware is the more fundamental issue. `UseFeatureFlags()` (A) is only for feature flags. Updating the sentinel before other values (D) could cause a partial update but would not prevent refresh entirely.

</details>

---

## Question 10

You store a database connection string as a Key Vault reference in Azure App Configuration. Your application uses `AddAzureAppConfiguration` with `ConfigureKeyVault` to resolve it. After deploying, the application fails to start with an "Access denied" error. The application's managed identity has the **App Configuration Data Reader** role on the App Configuration store. What additional permission is needed?

A. App Configuration Data Owner role on the App Configuration store
B. Key Vault Secrets User role on the Key Vault containing the secret
C. Key Vault Administrator role on the Key Vault containing the secret
D. Contributor role on the resource group

<details>
<summary>Answer</summary>

**B. Key Vault Secrets User role on the Key Vault containing the secret**

When App Configuration contains Key Vault references, the application must have access to BOTH App Configuration (to read the reference) AND Key Vault (to resolve the secret value). The **Key Vault Secrets User** role grants read-only access to secret values, which is sufficient. Key Vault Administrator (C) grants excessive permissions. App Configuration Data Owner (A) is unnecessary since the app only reads. Contributor (D) is a management plane role and does not grant data access.

</details>
