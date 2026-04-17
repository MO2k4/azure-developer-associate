# Practice Questions: Azure App Service Web Apps

## Question 1: App Service Plan Tiers

You are designing an application that requires deployment slots and autoscaling. What is the minimum App Service plan tier you should select?

A. Free
B. Basic
C. Standard
D. Premium

<details>
<summary>Show Answer</summary>

**Answer: C. Standard**

**Explanation:** Deployment slots require the Standard tier or higher (Standard, Premium, Isolated). Autoscaling (scale-out based on rules/metrics) also requires the Standard tier or higher. The Basic tier supports SSL and custom domains but does NOT support deployment slots or autoscale. Free and Shared tiers are shared compute and support neither feature.

- Free: No slots, no autoscale
- Shared: No slots, no autoscale
- Basic: No slots, no autoscale
- **Standard: 5 slots, autoscale supported**
- Premium: 20 slots, autoscale supported
- Isolated: 20 slots, autoscale supported

</details>

---

## Question 2: App Settings Override Behavior

You have a .NET application with the following in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=devserver;Database=devdb;"
  }
}
```

In the Azure portal, you set a connection string named `DefaultConnection` with value `Server=prodserver;Database=proddb;`. When the app runs in Azure, which connection string value will the application use?

A. `Server=devserver;Database=devdb;`
B. `Server=prodserver;Database=proddb;`
C. Both values will be available, and you must specify which one to use
D. The app will throw a configuration error due to duplicate keys

<details>
<summary>Show Answer</summary>

**Answer: B. `Server=prodserver;Database=proddb;`**

**Explanation:** Azure App Service app settings and connection strings configured in the portal override the values defined in `appsettings.json`. This is by design -- Azure injects these values as environment variables, and the ASP.NET Core configuration system gives environment variables higher priority than JSON configuration files. This allows you to use different values in development (from appsettings.json) and production (from Azure portal) without code changes.

</details>

---

## Question 3: Deployment Slot Swap Behavior

You have a web app with a production slot and a staging slot. The following settings are configured on the staging slot:

- App setting `ApiUrl` = "https://api-staging.example.com" (NOT marked as slot-specific)
- App setting `SlotLabel` = "staging" (marked as slot-specific / deployment slot setting)

After swapping staging to production, what values will the production slot have?

A. `ApiUrl` = "https://api-staging.example.com", `SlotLabel` = "staging"
B. `ApiUrl` = "https://api-staging.example.com", `SlotLabel` = original production value
C. `ApiUrl` = original production value, `SlotLabel` = "staging"
D. `ApiUrl` = original production value, `SlotLabel` = original production value

<details>
<summary>Show Answer</summary>

**Answer: B. `ApiUrl` = "https://api-staging.example.com", `SlotLabel` = original production value**

**Explanation:** During a slot swap:
- **Non-slot-specific settings** (like `ApiUrl`) travel WITH the app code. They swap from staging to production.
- **Slot-specific settings** (marked as "deployment slot setting", like `SlotLabel`) STAY with the slot. They do not swap.

So after the swap, production gets the staging app code AND the staging `ApiUrl` value (because it is not slot-specific), but keeps its own `SlotLabel` value (because it is slot-specific and stays with the production slot).

</details>

---

## Question 4: Autoscale Behavior

You configure autoscale for an App Service plan with the following rules:
- Scale OUT by 1 instance when CPU > 70% (average over 10 minutes)
- Scale IN by 1 instance when CPU < 30% (average over 10 minutes)
- Cool-down period: 5 minutes
- Minimum instances: 1, Maximum instances: 5

The current instance count is 3. CPU has been at 15% for 15 minutes. How many instances will the autoscale engine scale in to?

A. 1 (minimum)
B. 2 (one instance removed)
C. 0
D. 3 (no change)

<details>
<summary>Show Answer</summary>

**Answer: B. 2 (one instance removed)**

**Explanation:** The scale-in rule specifies "scale in by 1 instance" when CPU is below 30%. Even though CPU is well below 30%, the rule only removes 1 instance per evaluation. After removing one instance (going from 3 to 2), the cool-down period of 5 minutes kicks in, preventing further scaling. After the cool-down, if CPU is still below 30%, another instance will be removed, eventually reaching the minimum of 1. The autoscale engine also performs flapping prevention: it calculates whether the metric at the reduced count would still trigger scale-out, and if so, it skips the scale-in action.

</details>

---

## Question 5: Easy Auth Authentication Flow

You are building a mobile app that authenticates users with Azure AD. The mobile app uses the Microsoft Authentication Library (MSAL) to obtain tokens. Which authentication flow should you use with App Service Easy Auth?

A. Server-directed flow
B. Client-directed flow
C. Implicit grant flow
D. Device code flow

<details>
<summary>Show Answer</summary>

**Answer: B. Client-directed flow**

**Explanation:**
- **Server-directed flow** is used for browser-based applications. The browser is redirected to the identity provider's login page, and then back to the `/.auth/login/<provider>/callback` URL. This relies on browser redirects.
- **Client-directed flow** is used for REST APIs, mobile apps, and SPAs. The client obtains a token directly from the identity provider (using MSAL in this case), then posts that token to `/.auth/login/<provider>` to validate it. App Service returns its own authentication token, which the client includes in the `X-ZUMO-AUTH` header for subsequent requests.

Since the mobile app already uses MSAL to obtain tokens directly, the client-directed flow is the correct choice.

</details>

---

## Question 6: Run from Package

You deploy your web app using the `WEBSITE_RUN_FROM_PACKAGE=1` app setting and ZIP deploy. A developer reports that the application cannot write to the local file system. What is the cause?

A. The app needs write permissions enabled in the Azure portal
B. Run from package makes the wwwroot directory read-only
C. ZIP deploy always creates a read-only file system
D. The App Service plan does not support file system writes

<details>
<summary>Show Answer</summary>

**Answer: B. Run from package makes the wwwroot directory read-only**

**Explanation:** When `WEBSITE_RUN_FROM_PACKAGE=1` is set, the application runs directly from the ZIP package. The `wwwroot` directory becomes read-only because the app files are served directly from the mounted ZIP file. This is by design and provides benefits like faster cold starts, atomic deployment, and reduced deployment lock contention.

If the application needs to write files, it should use:
- A temporary directory (`%TEMP%` on Windows, `/tmp` on Linux)
- Azure Blob Storage or another external storage service
- The `D:\home` directory (which remains writable)

Alternatively, remove the `WEBSITE_RUN_FROM_PACKAGE` setting to use the traditional deployment model.

</details>

---

## Question 7: Diagnostic Logging

You enable application logging on the file system for a Windows App Service web app. After 24 hours, you notice the logs are no longer being written. What is the most likely cause?

A. The log file has reached its maximum size
B. File system application logging automatically disables after 12 hours
C. The App Service was restarted, which clears the logging configuration
D. You need to restart the application for logging to continue

<details>
<summary>Show Answer</summary>

**Answer: B. File system application logging automatically disables after 12 hours**

**Explanation:** On Windows App Service, file system application logging is intended for temporary debugging. It automatically turns off after 12 hours to prevent excessive disk usage. This is a built-in safeguard. If you need persistent logging, use Blob Storage logging instead, or re-enable file system logging periodically. Note that this auto-disable behavior applies only to file system logging on Windows; Blob Storage logging persists until manually disabled.

</details>

---

## Question 8: Slot Swap Mechanism

During a deployment slot swap from staging to production, what happens first?

A. The staging slot's code is copied to the production slot
B. The production slot's settings are applied to the staging slot, and the staging slot is restarted
C. Traffic is immediately routed to the staging slot
D. The DNS records are updated to point to the staging slot's IP address

<details>
<summary>Show Answer</summary>

**Answer: B. The production slot's settings are applied to the staging slot, and the staging slot is restarted**

**Explanation:** The slot swap process follows these steps:
1. **Production settings are applied to the staging slot** -- connection strings, app settings (non-slot-specific), and other configuration from the target slot (production) are applied to the source slot (staging). This triggers a restart of the staging slot.
2. Wait for all instances in the staging slot to complete their restart successfully.
3. If local cache is enabled, trigger local cache initialization.
4. If `applicationInitialization` is configured, perform the warm-up requests.
5. If all instances are warmed up successfully, swap the routing rules.

A swap is NOT a file copy -- it is a routing rule change. The code stays on the VMs; only the routing changes. This is why step 1 is critical: the staging slot needs to prove it works with production settings before the swap completes.

</details>

---

## Question 9: VNet Integration

You need your App Service web app to access a SQL Server running on an Azure VM in a VNet. Which feature should you use?

A. Hybrid Connections
B. Regional VNet Integration
C. Access Restrictions
D. Private Endpoints

<details>
<summary>Show Answer</summary>

**Answer: B. Regional VNet Integration**

**Explanation:**
- **Regional VNet Integration** allows the web app to access resources in or through an Azure VNet. This is the correct choice for accessing resources within an Azure VNet (like a SQL Server on a VM). Available on Standard tier and above.
- **Hybrid Connections** are used to access on-premises resources via a relay agent. While they could work, they are designed for on-premises connectivity, not Azure VNet resources.
- **Access Restrictions** control inbound access to the web app, not outbound access from it.
- **Private Endpoints** provide inbound private connectivity to the web app from a VNet, not outbound connectivity from the app.

Key distinction: VNet Integration = outbound access from the app TO VNet resources. Private Endpoints = inbound access FROM the VNet TO the app.

</details>

---

## Question 10: Connection String Types

You configure a connection string in the Azure portal for your App Service. The connection string is of type "SQLAzure" and named "MyDb". As what environment variable name is this connection string available in the application?

A. `MyDb`
B. `ConnectionStrings:MyDb`
C. `SQLAZURECONNSTR_MyDb`
D. `AZURE_SQL_MyDb`

<details>
<summary>Show Answer</summary>

**Answer: C. `SQLAZURECONNSTR_MyDb`**

**Explanation:** Azure App Service connection strings are exposed as environment variables with a prefix that indicates the connection type:
- SQL Server: `SQLCONNSTR_<name>`
- SQL Azure: `SQLAZURECONNSTR_<name>`
- MySQL: `MYSQLCONNSTR_<name>`
- PostgreSQL: `POSTGRESQLCONNSTR_<name>`
- Custom: `CUSTOMCONNSTR_<name>`

For .NET applications using `IConfiguration`, you can also access the connection string via `Configuration.GetConnectionString("MyDb")` because ASP.NET Core's configuration system maps these prefixed environment variables to the `ConnectionStrings:<name>` configuration key.

</details>

---

## Question 11: Autoscale Rules - Scale Out vs Scale In Logic

You configure an autoscale setting with two scale-out rules and two scale-in rules:
- Scale OUT when CPU > 80% OR Memory > 75%
- Scale IN when CPU < 40% AND Memory < 50%

Current metrics: CPU is at 85%, Memory is at 45%. What happens?

A. The app scales out because CPU > 80%
B. The app does nothing because Memory < 75% counteracts CPU > 80%
C. The app scales in because Memory < 50%
D. An error occurs because conflicting conditions are detected

<details>
<summary>Show Answer</summary>

**Answer: A. The app scales out because CPU > 80%**

**Explanation:** This is a critical exam concept:
- **Scale OUT** occurs when **ANY** rule's condition is met (OR logic)
- **Scale IN** occurs only when **ALL** rules' conditions are met (AND logic)

In this scenario:
- CPU is 85% which is > 80%, so the CPU scale-out rule triggers
- Even though Memory is only 45% (below the 75% threshold), the scale-out still happens because only ONE rule needs to be met
- The scale-in conditions are not evaluated when a scale-out is triggered

This asymmetric behavior (ANY for out, ALL for in) is by design to favor availability -- it is easier to scale out (protect against load) than to scale in (reduce cost).

</details>

---

## Question 12: Traffic Routing

You want to test a new version of your application with 10% of production traffic before doing a full swap. You configure traffic routing to send 10% to the staging slot. How does App Service determine which users go to which slot?

A. Every 10th request is sent to the staging slot
B. Users are randomly assigned to a slot and pinned via the `x-ms-routing-name` cookie
C. Traffic is distributed based on geographic location
D. A round-robin algorithm distributes traffic across slots

<details>
<summary>Show Answer</summary>

**Answer: B. Users are randomly assigned to a slot and pinned via the `x-ms-routing-name` cookie**

**Explanation:** When traffic routing is configured, App Service randomly assigns each new user session to a slot based on the configured percentages. Once assigned, the user is pinned to that slot for the entire session using the `x-ms-routing-name` cookie. The cookie value indicates which slot the user is routed to (e.g., `x-ms-routing-name=staging` or `x-ms-routing-name=self` for production).

Users can also manually opt into a specific slot by navigating to: `https://<app-name>.azurewebsites.net/?x-ms-routing-name=staging`

This approach ensures a consistent user experience (the same user does not bounce between versions) while allowing controlled exposure of new features.

</details>

---

## Question 13: Auto Swap

You want to configure auto-swap so that code pushed to the staging slot is automatically swapped to production after deployment. On which platform is auto-swap supported?

A. Both Windows and Linux
B. Windows only
C. Linux only
D. Neither; auto-swap must be triggered manually or via CI/CD

<details>
<summary>Show Answer</summary>

**Answer: B. Windows only**

**Explanation:** Auto-swap is currently supported on Windows App Service only. It is NOT available on Linux or container-based App Service. If you need automated swap behavior on Linux, you must implement it through your CI/CD pipeline (GitHub Actions, Azure DevOps, etc.) by adding a swap step after the deployment step.

Auto-swap is also not available in Free, Shared, or Basic tiers since those tiers do not support deployment slots at all. It requires Standard tier or higher.

To enable auto-swap on a Windows slot: Configuration > General settings > Auto swap enabled > Set target slot.

</details>

---

## Question 14: App Service Plan Sharing

You have two web apps (App1 and App2) running on the same Standard S1 App Service plan with 2 instances. You scale the plan to 4 instances. What happens to App1 and App2?

A. Only the app that triggered the scale receives additional instances
B. Both apps now run on all 4 instances
C. Each app gets 2 of the 4 instances
D. You must configure each app independently to use the additional instances

<details>
<summary>Show Answer</summary>

**Answer: B. Both apps now run on all 4 instances**

**Explanation:** All apps in the same App Service plan share the same compute resources. When you scale an App Service plan (either up or out), the change affects ALL apps in that plan. In this case, scaling from 2 to 4 instances means both App1 and App2 will run on all 4 instances.

This is an important design consideration:
- If one app is resource-intensive, it can affect other apps in the same plan
- If apps have different scaling requirements, they should be in separate plans
- Scaling the plan is the only way to scale; you cannot scale individual apps independently within a plan

</details>

---

## Question 15: Hybrid Connections

Your web app needs to access an on-premises SQL Server. You decide to use Hybrid Connections. Which of the following statements is TRUE?

A. You must open inbound firewall ports on your on-premises network
B. The Hybrid Connection Manager agent must be installed on a machine that can reach the SQL Server
C. Hybrid Connections require a VPN gateway
D. Hybrid Connections are available on all App Service plan tiers including Isolated

<details>
<summary>Show Answer</summary>

**Answer: B. The Hybrid Connection Manager agent must be installed on a machine that can reach the SQL Server**

**Explanation:**
- **A is incorrect**: Hybrid Connections use outbound HTTPS (port 443) connections to Azure Relay. No inbound firewall ports need to be opened.
- **B is correct**: The Hybrid Connection Manager (HCM) is a relay agent that must be installed on a Windows machine in your on-premises network that can reach the target resource (SQL Server in this case). It establishes outbound connections to Azure Relay.
- **C is incorrect**: Hybrid Connections do NOT require a VPN gateway. They use Azure Relay, which operates over standard HTTPS. This is one of their key advantages over VPN-based solutions.
- **D is incorrect**: Hybrid Connections are NOT available in the Isolated tier (App Service Environment). ASE has its own dedicated networking within a VNet and uses VNet integration instead.

</details>
