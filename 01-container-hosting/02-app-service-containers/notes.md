# Azure App Service Web Apps - Comprehensive Study Notes

## 1. App Service Plans

An App Service plan defines the compute resources that a web app runs on. One or more apps can be configured to run on the same App Service plan (same compute resources).

### Pricing Tiers

| Tier | Category | Key Features | Custom Domain | SSL | Slots | Auto Scale | VNet Integration |
|------|----------|-------------|---------------|-----|-------|------------|-----------------|
| **Free (F1)** | Shared compute | 1 GB disk, 60 min/day CPU | No | No | 0 | No | No |
| **Shared (D1)** | Shared compute | 1 GB disk, 240 min/day CPU | Yes | No | 0 | No | No |
| **Basic (B1/B2/B3)** | Dedicated compute | Up to 3 instances, 10 GB disk | Yes | Yes | 0 | No | No |
| **Standard (S1/S2/S3)** | Dedicated compute | Up to 10 instances, 50 GB disk | Yes | Yes | 5 | Yes | Yes |
| **Premium v2/v3 (P1v2/P1v3...)** | Dedicated compute | Up to 30 instances, 250 GB disk | Yes | Yes | 20 | Yes | Yes |
| **Isolated (I1/I2/I3)** | Dedicated (ASE) | Up to 100 instances, 1 TB disk | Yes | Yes | 20 | Yes | Yes (ASE) |

### Key Concepts

- **Shared compute tiers (Free/Shared)**: Apps run on the same Azure VMs as other customers' apps. CPU quotas are allocated per app. Apps cannot scale out.
- **Dedicated compute tiers (Basic and above)**: Apps run on dedicated Azure VMs. Only apps in the same plan share the same compute resources. The higher the tier, the more VM instances are available for scale-out.
- **Isolated tier**: Runs dedicated VMs on dedicated Azure Virtual Networks (App Service Environment - ASE). Provides maximum scale-out and network isolation.

### Important Exam Points

- Apps in the same App Service plan share the same compute resources (CPU, memory, disk)
- Scaling the plan affects ALL apps in that plan
- Moving an app to a different plan is only possible if the target plan is in the same resource group AND geographic region (and same OS type)
- The plan defines the region, number of VM instances, size of instances, and pricing tier
- Free and Shared tiers do NOT support deployment slots or autoscaling
- Deployment slots require Standard tier or higher
- Autoscale (scale out) requires Standard tier or higher

---

## 2. Creating Web Apps

### Supported Runtimes

- .NET / .NET Core
- Java (with Tomcat or Java SE)
- Node.js
- Python
- PHP
- Ruby (Linux only)
- Custom containers (Docker)

### OS Options

| Feature | Windows | Linux |
|---------|---------|-------|
| Languages | .NET, Java, Node.js, PHP, Python | .NET Core, Java, Node.js, Python, PHP, Ruby |
| Container support | Windows containers | Docker containers |
| SSH | Not available | Available |
| App Settings | Environment variables | Environment variables |
| Side-by-side versioning | Yes (via slots) | Yes (via slots) |

### Important Exam Points

- Windows and Linux apps cannot be mixed in the same App Service plan
- Free and Shared tiers can only host Windows apps
- Linux apps show "always on" as enabled by default; this setting is not configurable on Linux
- When creating a web app, you must specify a globally unique name (becomes `<app-name>.azurewebsites.net`)

---

## 3. Configuration

### App Settings

- App settings are exposed as **environment variables** at runtime
- On Windows, they appear in the `APPSETTINGS_` prefix environment variables
- On Linux, they are set as standard environment variables
- **App settings in Azure portal override values in `appsettings.json`** (Web.config for .NET Framework)
- Settings can be marked as **"deployment slot setting"** (sticky to the slot)
- Values are encrypted at rest and transmitted over an encrypted channel
- For .NET apps, these are equivalent to calling `ConfigurationManager.AppSettings` or `Environment.GetEnvironmentVariable`

### Connection Strings

- Similar to app settings but specifically for database connections
- In .NET apps, these values are injected into the `connectionStrings` section at runtime
- Connection string types: SQLServer, MySQL, SQLAzure, Custom, PostgreSQL
- Environment variable prefixes by type:
  - SQL Server: `SQLCONNSTR_`
  - MySQL: `MYSQLCONNSTR_`
  - SQL Azure: `SQLAZURECONNSTR_`
  - Custom: `CUSTOMCONNSTR_`
  - PostgreSQL: `POSTGRESQLCONNSTR_`
- **Prefer App Settings for non-.NET apps** (connection strings are primarily useful for .NET apps due to the `connectionStrings` injection)

### General Settings

- **Stack settings**: Language and SDK version (.NET, Java, PHP, Node.js, Python)
- **Platform settings**: 32-bit vs 64-bit, WebSocket protocol, Always On, managed pipeline version, HTTP version, ARR affinity
- **Always On**: Keeps the app loaded even when there is no traffic. Required for continuous WebJobs. Disabled by default. Available on Basic tier and above.
- **ARR affinity**: In a multi-instance deployment, ensures that a client is routed to the same instance for the life of the session. Set to Off for stateless applications to improve performance.
- **Debugging**: Enable remote debugging for Visual Studio (auto-turns off after 48 hours)

### Path Mappings

- **Handler mappings** (Windows only): Add custom script processors to handle requests for specific file extensions
- **Virtual applications and directories** (Windows only): Configure virtual directories by specifying physical paths relative to the site root
- **Azure Storage mounts** (Linux and containerized apps): Mount Azure Files or Azure Blob Storage as a directory in the app

### Important Exam Points

- App settings and connection strings are always encrypted at rest
- Slot-specific settings "stick" to the slot and do not swap
- `WEBSITE_RUN_FROM_PACKAGE=1` runs the app directly from a ZIP package (read-only file system)
- Path mappings differ between Windows and Linux

---

## 4. TLS/SSL and Custom Domains

### Enforcing HTTPS

- HTTPS can be enforced at the app level (all HTTP requests are redirected to HTTPS)
- Configured via **TLS/SSL settings > HTTPS Only = On**

### Custom Domains

Steps to add a custom domain:
1. Buy a domain or use one you already own
2. Create DNS records (CNAME for subdomains, A record for root domains)
3. Add the custom domain in App Service
4. Bind an SSL/TLS certificate

### Certificates

- **App Service Managed Certificate**: Free, auto-renewed, but limited (no wildcard support for root domain, no export, only works with standard CNAME)
- **App Service Certificate**: Purchase from Azure, stored in Key Vault, auto-renewed
- **Upload a private certificate**: Must be PFX format, with private key, at least 2048-bit encryption
- **Upload a public certificate**: For connecting to external services that require certificate authentication

### TLS Mutual Authentication (Client Certificates)

- Require client certificates for incoming requests
- Enable via **Configuration > General settings > Client certificate mode**
- Client certificate modes:
  - **Required**: All requests must have a client certificate
  - **Optional**: Requests are checked but not required
  - **Optional Interactive**: Same as Optional but allows interactive negotiation
- Access the client certificate in code via the `X-ARR-ClientCert` request header
- The header contains the Base64-encoded certificate

### Important Exam Points

- Minimum tier for SSL: Basic (for custom SSL bindings)
- Free managed certificates do not support wildcard domains or private DNS
- Client certificate exclusion paths can be defined for specific routes
- The client certificate is forwarded via the `X-ARR-ClientCert` header

---

## 5. Diagnostics and Logging

### Logging Types

| Log Type | Windows | Linux | Storage Locations |
|----------|---------|-------|-------------------|
| **Application logging** | Yes | Yes | File system, Blob storage |
| **Web server logging** | Yes | No | File system, Blob storage |
| **Detailed error messages** | Yes | No | File system |
| **Failed request tracing** | Yes | No | File system |
| **Deployment logging** | Yes | Yes | File system |

### Application Logging

- Logs messages generated by application code
- Logging levels: Error, Warning, Information, Verbose
- **File system logging** (both Windows and Linux): Automatically turns off after 12 hours; intended for temporary debugging
- **Blob storage logging** (Windows only in portal, but also available on Linux via configuration): Persists indefinitely until you delete it

### Web Server Logging

- Logs all HTTP requests in the W3C extended log format
- Only available on Windows
- Can be stored on the file system or Azure Blob Storage
- Configure a retention period (in days) and a maximum size

### Detailed Error Messages

- Copies of the HTML error pages sent to the client for status codes >= 400
- Stored on the file system only

### Failed Request Tracing

- Detailed tracing information on failed requests (status codes >= 400)
- Includes a trace of the IIS components used to process requests and time taken

### Log Streaming

- Real-time streaming of log files via CLI or Azure portal
- Stream application logs: `az webapp log tail --name <app> --resource-group <rg>`
- Streams from file system only

### Accessing Logs

- File system logs are available at: `https://<app-name>.scm.azurewebsites.net/api/logs/docker`
- Blob storage logs are stored in containers with year/month/day/hour naming convention
- Use Kudu console at `https://<app-name>.scm.azurewebsites.net` to browse log files

### Important Exam Points

- File system application logging on Windows auto-disables after 12 hours
- Linux apps only support application logging
- Web server logging is Windows-only
- Log streaming reads from file system, not Blob storage

---

## 6. Deployment

### Deployment Methods

| Method | Description | Use Case |
|--------|-------------|----------|
| **ZIP deploy** | Deploy from a ZIP file via REST API or CLI | Automated deployments, CI/CD |
| **WAR deploy** | Deploy Java WAR files | Java applications |
| **Git deploy (Local Git)** | Push to a Git remote on App Service | Small teams, development |
| **GitHub Actions** | CI/CD pipeline from GitHub | GitHub-based projects |
| **Azure DevOps** | CI/CD pipeline from Azure DevOps | Enterprise projects |
| **FTP/FTPS** | Upload files via FTP | Legacy deployments |
| **Run from package** | Run directly from a ZIP package URL | Immutable deployments |
| **ARM template** | Infrastructure as Code | Repeatable deployments |

### ZIP Deploy

```bash
az webapp deploy --resource-group <rg> --name <app> --src-path <file.zip>
```
- Supports `WEBSITE_RUN_FROM_PACKAGE=1` for running directly from the package
- Uses the Kudu deployment engine by default

### Run from Package

- Set `WEBSITE_RUN_FROM_PACKAGE=1` to run from a locally deployed ZIP
- Set `WEBSITE_RUN_FROM_PACKAGE=<URL>` to run from a remote package URL
- Makes the `wwwroot` directory **read-only**
- Faster cold starts, atomic deployment, reduces deployment lock contention

### Local Git Deployment

1. Enable local Git in Deployment Center
2. Get the Git remote URL
3. Push to the remote: `git push azure main`
- Uses Kudu build automation (runs `npm install`, `dotnet build`, etc.)

### GitHub Actions / Azure DevOps

- Configure via Deployment Center in the Azure portal
- Uses publish profiles or service principals for authentication
- Workflow files are auto-generated

### Important Exam Points

- `WEBSITE_RUN_FROM_PACKAGE=1` makes the file system read-only
- ZIP deploy is the recommended method for automated deployments
- Local Git deploy triggers Kudu build automation
- Deployment credentials can be user-level or app-level (site-level)
- User-level credentials: one set for all apps in the Azure account
- App-level credentials: automatically generated, unique per app

---

## 7. Autoscaling

### Scale Up vs Scale Out

| Aspect | Scale Up (Vertical) | Scale Out (Horizontal) |
|--------|-------------------|----------------------|
| What changes | VM size/tier | Number of VM instances |
| Minimum tier | Any (just change tier) | Standard (for autoscale) |
| Effect | More CPU, memory, disk, features | More identical instances |
| Downtime | Brief (plan change) | No downtime |

### Autoscale Rules

Autoscale is available in Standard, Premium, and Isolated tiers.

#### Components of an Autoscale Setting

1. **Autoscale setting**: The top-level resource attached to the App Service plan
2. **Profiles**: Each setting has one or more profiles
   - **Default profile**: Always applies (fallback)
   - **Recurring profile**: Applies on specific days/times
   - **Fixed date profile**: Applies during a specific date range
3. **Rules**: Each profile has one or more scale rules
   - **Metric-based rules**: Scale based on a metric (CPU, memory, HTTP queue, etc.)
   - **Schedule-based rules**: Defined through the profile's schedule

#### Metric Sources for Rules

- **App Service plan metrics**: CPU Percentage, Memory Percentage, Data In, Data Out
- **App Service metrics**: HTTP queue length, Requests, Response Time
- **Other Azure resources**: Service Bus queue length, Storage queue length, etc.

#### Rule Anatomy

- **Metric source**: Where the metric comes from
- **Time aggregation**: How to aggregate metric data (Average, Minimum, Maximum, Total, Count)
- **Metric name**: The specific metric to watch
- **Time grain (Duration)**: The period over which data is collected (minimum 1 minute)
- **Time grain statistic**: How to aggregate the time grain data
- **Operator**: Greater than, Less than, Equal to, etc.
- **Threshold**: The value that triggers the action
- **Direction**: Increase or Decrease instance count
- **Type**: Change count by a fixed number, change to a specific count, or change by percentage
- **Value**: Number of instances to add/remove
- **Cool down (minutes)**: How long to wait after a scale action before evaluating rules again

### Flapping Prevention

- **Flapping** occurs when scale-out and scale-in keep triggering alternately
- The autoscale engine automatically adjusts thresholds to prevent flapping
- It calculates what the metric would have been at the scale-in target count
- If the calculated metric would still trigger scale-out, scale-in is skipped
- Best practice: Set different thresholds for scale-out and scale-in (e.g., scale out at 80% CPU, scale in at 60% CPU)

### Cool-Down Period

- After a scale action, no further scaling occurs during the cool-down period
- Default cool-down: 5 minutes
- Purpose: Allow metrics to stabilize after adding/removing instances
- Applies separately to scale-out and scale-in actions

### Important Exam Points

- Autoscale only scales out/in (horizontal), not up/down (vertical)
- Minimum tier for autoscale: Standard
- A profile with no rules uses the default instance count from that profile
- When multiple profiles match, the first matching profile is used (except fixed-date profiles take priority)
- Scale-out happens when ANY rule in a profile is met
- Scale-in happens only when ALL rules in a profile allow it
- Always define both scale-out and scale-in rules
- Maximum instance count is enforced regardless of rules
- Cool-down period prevents rapid successive scaling

---

## 8. Deployment Slots

### Overview

- Deployment slots are live apps with their own hostnames
- Available in Standard, Premium, and Isolated tiers
- Each slot gets a URL: `<app-name>-<slot-name>.azurewebsites.net`
- The production slot is the default slot (your main app URL)
- Standard tier: 5 slots, Premium: 20 slots, Isolated: 20 slots

### Slot Swap Mechanism

When you swap slots (e.g., staging to production):

1. **Apply production settings to staging**: Slot-specific settings from the target slot (production) are applied to the source slot (staging). This triggers a restart of the source slot.
2. **Wait for restart to complete**: All instances of the source slot complete their restart. If any instance fails to restart, the swap is aborted and all changes are reverted.
3. **Trigger local cache initialization**: If local cache is enabled, trigger it on each instance.
4. **Custom warm-up**: If `applicationInitialization` is configured, send a request to the root or configured paths on each instance.
5. **Swap the routing rules**: Once all instances in the source slot are warmed up, swap the two slots by switching the routing rules. The target slot now has the app that was previously warmed up in the source slot.

### Swap with Preview (Multi-Phase Swap)

1. First phase: Production settings are applied to the staging slot, staging restarts
2. You verify the staging slot with production settings
3. Second phase: Complete the swap (or cancel it)
- Useful for validating the app with production settings before going live

### Auto Swap

- Automatically swap a slot to production when code is pushed to it
- Enable on the source slot: **Configuration > General settings > Auto swap > On**
- Set the target slot (usually production)
- Supported on Windows only (not supported on Linux)
- Not available in Free, Shared, or Basic tiers

### Settings That Swap vs Stay

| Settings that SWAP (move with the app) | Settings that STAY (slot-specific) |
|----------------------------------------|-----------------------------------|
| App settings (unless marked slot-specific) | Publishing endpoints |
| Connection strings (unless marked slot-specific) | Custom domain names |
| Handler mappings | Non-public certificates and TLS/SSL settings |
| Public certificates | Scale settings (instance count) |
| WebJobs content | IP restrictions |
| Hybrid connections | Always On |
| Service endpoints | Diagnostic settings |
| Azure CDN | CORS |
| Virtual network integration | WebJobs schedulers |
| Managed identities | General settings marked as slot-specific |
| | Path mappings |

### Traffic Routing

- Route a percentage of production traffic to another slot for testing (canary deployment)
- Configure via **Deployment slots > Traffic %**
- Users are pinned to a specific slot for the duration of their session via the `x-ms-routing-name` cookie
- Manual routing: Users can opt into a specific slot by navigating to `<app-url>/?x-ms-routing-name=<slot-name>`
- Useful for A/B testing and gradual rollouts

### Important Exam Points

- Swap is a **routing change**, not a file copy (the VIP swap is instant)
- The source slot is warmed up with target slot settings BEFORE the swap
- If warm-up fails, the swap is aborted (no impact to production)
- `applicationInitialization` in web.config can define custom warm-up URLs
- Slot-specific settings are "sticky" -- they do not swap
- Mark a setting as "deployment slot setting" in the portal to make it sticky
- Auto swap is NOT available on Linux
- Traffic routing uses cookie-based affinity (`x-ms-routing-name`)

---

## 9. Authentication and Authorization (Easy Auth)

### Overview

- Built-in authentication/authorization module that runs in the same sandbox as the application code
- Runs as a separate module -- no SDK or code changes required
- On Windows: runs as a native IIS module
- On Linux/containers: runs in a separate container

### Identity Providers

| Provider | Sign-in Endpoint | How-to |
|----------|-----------------|--------|
| Microsoft Identity Platform | `/.auth/login/aad` | Azure AD |
| Facebook | `/.auth/login/facebook` | Facebook |
| Google | `/.auth/login/google` | Google |
| Twitter | `/.auth/login/twitter` | Twitter |
| Any OpenID Connect provider | `/.auth/login/<providerName>` | OpenID Connect |
| GitHub | `/.auth/login/github` | GitHub |
| Apple | `/.auth/login/apple` | Sign in with Apple |

### Authentication Flow

| Step | Server-Directed (without SDK) | Client-Directed (with SDK) |
|------|------------------------------|---------------------------|
| 1. Sign in | Redirects client to `/.auth/login/<provider>` | Client signs in directly with provider SDK |
| 2. Post-authentication | Provider redirects to `/.auth/login/<provider>/callback` | Client posts provider token to `/.auth/login/<provider>` for validation |
| 3. Establish session | App Service adds authenticated cookie | App Service returns its own authentication token |
| 4. Serve content | Client includes authentication cookie in subsequent requests | Client presents authentication token in `X-ZUMO-AUTH` header |

### Behavior for Unauthenticated Requests

- **Allow unauthenticated requests (default for APIs)**: Defers authorization to application code. Passes authentication info in HTTP headers for authenticated requests.
- **Require authentication**: Rejects any unauthenticated traffic. Redirects to the configured identity provider (for browsers) or returns `401 Unauthorized` / `403 Forbidden`.

### Token Store

- Built-in token store associated with the app
- Available automatically when authentication is enabled
- Stores tokens (access, identity, refresh) for the logged-in user
- Tokens available via server-side headers:
  - `X-MS-TOKEN-AAD-ACCESS-TOKEN`
  - `X-MS-TOKEN-AAD-ID-TOKEN`
  - `X-MS-TOKEN-AAD-REFRESH-TOKEN`
  - `X-MS-CLIENT-PRINCIPAL-NAME`
  - `X-MS-CLIENT-PRINCIPAL-ID`

### Important Exam Points

- Easy Auth runs as middleware -- no code changes required
- Server-directed flow: browser-based apps (uses redirects)
- Client-directed flow: REST APIs and mobile apps (uses token posting)
- The `/.auth/me` endpoint returns the authenticated user's claims as JSON
- The `/.auth/logout` endpoint logs the user out
- The `/.auth/refresh` endpoint refreshes the authentication token
- Token store is enabled by default
- Easy Auth runs before your application code

---

## 10. Networking Features

### Inbound Features

| Feature | Description |
|---------|-------------|
| **App-assigned address** | IP-based SSL, dedicated inbound address |
| **Access restrictions** | Restrict access by IP address, subnet, service endpoint, or service tag |
| **Service endpoints** | Secure inbound access from specific VNet subnets |
| **Private endpoints** | Expose app on a private IP within a VNet (Premium tier) |

### Outbound Features

| Feature | Description |
|---------|-------------|
| **Hybrid Connections** | Access on-premises resources via a relay agent (no VPN needed) |
| **Gateway-required VNet Integration** | Access resources in classic VNets via a VPN gateway |
| **Regional VNet Integration** | Access resources in the same-region VNet (Standard tier and above) |

### VNet Integration

- Allows the app to access resources in or through a VNet
- Does NOT grant inbound private access to the app (use Private Endpoints for that)
- Regional VNet Integration:
  - Requires Standard, Premium, PremiumV2, PremiumV3, or Elastic Premium tier
  - Supports access to resources in the same region VNet
  - Supports Network Security Groups (NSGs) and Route Tables (UDRs)
  - Can route all outbound traffic through the VNet (`WEBSITE_VNET_ROUTE_ALL=1` or the vnetRouteAllEnabled setting)

### Hybrid Connections

- Based on Azure Relay
- Requires a Hybrid Connection Manager (agent) installed on-premises
- Uses outbound port 443 (HTTPS) -- no inbound firewall ports needed
- TCP-based, uses a specific host:port combination
- Not available in Isolated tier (ASE has its own networking)

### Access Restrictions

- Allow/deny rules evaluated in priority order
- Can restrict by: IP address ranges, VNet subnets, service tags, HTTP headers
- When no rules match, the default rule applies (Allow All or Deny All)
- Rules apply to the main site and/or the SCM (Kudu) site independently

### Important Exam Points

- Multi-tenant App Service (non-ASE) shares outbound IPs with other apps on the same deployment unit
- The **Possible Outbound IP Addresses** property lists all possible outbound IPs for the app
- Outbound IPs only change when you change pricing tiers
- VNet Integration is outbound-only; Private Endpoints are for inbound
- Hybrid Connections do NOT require a VPN or opening inbound firewall ports
- Isolated tier uses App Service Environment (ASE) with its own dedicated VNet
