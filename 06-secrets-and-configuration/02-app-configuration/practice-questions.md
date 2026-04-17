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
