# Cheat Sheet: Azure App Service Web Apps

## App Service Plan Tier Comparison

| Feature | Free | Shared | Basic | Standard | Premium | Isolated |
|---------|------|--------|-------|----------|---------|----------|
| **Custom domains** | No | Yes | Yes | Yes | Yes | Yes |
| **SSL** | No | No | Yes | Yes | Yes | Yes |
| **Deployment slots** | 0 | 0 | 0 | 5 | 20 | 20 |
| **Autoscale (out)** | No | No | No | Yes | Yes | Yes |
| **Always On** | No | No | Yes | Yes | Yes | Yes |
| **VNet Integration** | No | No | No | Yes | Yes | ASE |
| **Max instances** | - | - | 3 | 10 | 30 | 100 |
| **Disk space** | 1 GB | 1 GB | 10 GB | 50 GB | 250 GB | 1 TB |
| **Compute** | Shared | Shared | Dedicated | Dedicated | Dedicated | Isolated |

**Remember:** Slots and autoscale start at **Standard**. SSL and custom domains (binding) start at **Basic**.

---

## Key CLI Commands

### Create and Manage

```bash
# Create plan and app
az appservice plan create -n <plan> -g <rg> --sku S1 --is-linux
az webapp create -n <app> -g <rg> --plan <plan> --runtime "DOTNET:8.0"

# List runtimes
az webapp list-runtimes --os-type linux

# Scale up (change tier)
az appservice plan update -n <plan> -g <rg> --sku P1V2

# Scale out (manual instance count)
az appservice plan update -n <plan> -g <rg> --number-of-workers 3
```

### Configuration

```bash
# App settings
az webapp config appsettings set -n <app> -g <rg> --settings KEY=VALUE
az webapp config appsettings set -n <app> -g <rg> --slot-settings KEY=VALUE  # sticky

# Connection strings
az webapp config connection-string set -n <app> -g <rg> --connection-string-type SQLAzure --settings NAME="value"

# General config
az webapp config set -n <app> -g <rg> --always-on true --min-tls-version 1.2
az webapp update -n <app> -g <rg> --https-only true
```

### Deployment

```bash
# ZIP deploy
az webapp deploy -n <app> -g <rg> --src-path app.zip --type zip

# Local Git
az webapp deployment source config-local-git -n <app> -g <rg>

# Run from package
az webapp config appsettings set -n <app> -g <rg> --settings WEBSITE_RUN_FROM_PACKAGE="1"
```

### Slots

```bash
# Create slot
az webapp deployment slot create -n <app> -g <rg> --slot staging

# Swap
az webapp deployment slot swap -n <app> -g <rg> --slot staging --target-slot production

# Swap with preview
az webapp deployment slot swap -n <app> -g <rg> --slot staging --action preview
az webapp deployment slot swap -n <app> -g <rg> --slot staging --action swap    # complete
az webapp deployment slot swap -n <app> -g <rg> --slot staging --action reset   # cancel

# Traffic routing
az webapp traffic-routing set -n <app> -g <rg> --distribution staging=20
az webapp traffic-routing clear -n <app> -g <rg>
```

### Autoscale

```bash
# Create autoscale setting
az monitor autoscale create --name <name> -g <rg> --resource <plan> \
  --resource-type Microsoft.Web/serverFarms --min-count 1 --max-count 10 --count 2

# Add rules
az monitor autoscale rule create -g <rg> --autoscale-name <name> \
  --condition "CpuPercentage > 70 avg 10m" --scale out 1
az monitor autoscale rule create -g <rg> --autoscale-name <name> \
  --condition "CpuPercentage < 30 avg 10m" --scale in 1
```

### Logging

```bash
# Enable logging
az webapp log config -n <app> -g <rg> --application-logging filesystem --level information

# Stream logs
az webapp log tail -n <app> -g <rg>

# Download logs
az webapp log download -n <app> -g <rg> --log-file logs.zip
```

---

## Slot Swap: What Swaps vs What Stays

### Settings That SWAP (travel with the app)

- App settings (non-slot-specific)
- Connection strings (non-slot-specific)
- Handler mappings
- Public certificates
- WebJobs content
- Hybrid connections
- Service endpoints
- Azure CDN
- Virtual network integration
- Managed identities

### Settings That STAY (sticky to the slot)

- Publishing endpoints
- Custom domain names
- Non-public certificates and TLS/SSL bindings
- Scale settings (instance count)
- IP restrictions
- Always On setting
- Diagnostic settings
- CORS
- WebJobs schedulers
- Path mappings
- Settings marked as "deployment slot setting"

**Mnemonic:** Settings about "what the app IS" swap. Settings about "where the slot lives" stay.

---

## Autoscale Rules Quick Reference

### Rule Logic

- **Scale OUT:** Triggers when **ANY** rule condition is met (OR logic)
- **Scale IN:** Triggers only when **ALL** rule conditions are met (AND logic)

### Flapping Prevention

- Autoscale calculates: "If I scale in, would the metric immediately trigger scale out?"
- If yes, the scale-in is **skipped**
- Best practice: Use different thresholds (e.g., out at 70%, in at 30%)

### Cool-Down Period

- Default: 5 minutes
- No scaling occurs during cool-down
- Applies after each scale action independently

### Common Metric Patterns

| Metric | Good For | Typical Out/In |
|--------|----------|----------------|
| CpuPercentage | CPU-bound workloads | Out > 70%, In < 30% |
| MemoryPercentage | Memory-intensive apps | Out > 80%, In < 50% |
| HttpQueueLength | Web traffic spikes | Out > 100, In < 10 |
| DiskQueueLength | I/O-bound workloads | Out > 50, In < 10 |

### Profile Priority

1. **Fixed-date profiles** (highest priority - date range match)
2. **Recurring profiles** (day/time match)
3. **Default profile** (always applies as fallback)

---

## Authentication (Easy Auth) Quick Reference

### Authentication Flow Comparison

| | Server-Directed | Client-Directed |
|---|---|---|
| **Use for** | Browser apps | Mobile/SPA/API |
| **How it starts** | Redirect to `/.auth/login/<provider>` | Client gets token from provider SDK |
| **Token exchange** | Provider callback to App Service | Client POSTs token to `/.auth/login/<provider>` |
| **Session** | Cookie (`AppServiceAuthSession`) | Token in `X-ZUMO-AUTH` header |

### Useful Endpoints

| Endpoint | Purpose |
|----------|---------|
| `/.auth/login/<provider>` | Initiate login |
| `/.auth/login/<provider>/callback` | Provider callback (server flow) |
| `/.auth/logout` | Log out |
| `/.auth/me` | Get current user claims (JSON) |
| `/.auth/refresh` | Refresh authentication token |

### Key Headers (Server-Side Access)

| Header | Content |
|--------|---------|
| `X-MS-CLIENT-PRINCIPAL-NAME` | User display name |
| `X-MS-CLIENT-PRINCIPAL-ID` | User unique ID |
| `X-MS-CLIENT-PRINCIPAL-IDP` | Identity provider name |
| `X-MS-CLIENT-PRINCIPAL` | Base64 JSON with all claims |
| `X-MS-TOKEN-AAD-ACCESS-TOKEN` | AAD access token |
| `X-MS-TOKEN-AAD-ID-TOKEN` | AAD ID token |
| `X-ARR-ClientCert` | Client certificate (mutual TLS) |

---

## Connection String Environment Variable Prefixes

| Type | Prefix |
|------|--------|
| SQL Server | `SQLCONNSTR_` |
| SQL Azure | `SQLAZURECONNSTR_` |
| MySQL | `MYSQLCONNSTR_` |
| PostgreSQL | `POSTGRESQLCONNSTR_` |
| Custom | `CUSTOMCONNSTR_` |

---

## Exam Gotchas

1. **Slots require Standard tier or higher.** Basic tier supports SSL but NOT slots or autoscale.

2. **Auto swap is Windows-only.** On Linux, automate swaps via CI/CD pipelines.

3. **File system logging auto-disables after 12 hours** on Windows. Use Blob Storage for persistent logging.

4. **`WEBSITE_RUN_FROM_PACKAGE=1` makes wwwroot read-only.** Apps needing file writes must use `/tmp` or external storage.

5. **Autoscale rules: ANY triggers scale-out, ALL must agree for scale-in.** This favors availability over cost savings.

6. **Settings override appsettings.json.** Azure portal app settings take precedence over configuration files.

7. **Swap is a routing change, not a file copy.** The code stays on the VMs; only the routing rules change.

8. **During swap, target slot settings are applied to the source slot FIRST.** The staging slot restarts with production config before the actual swap occurs.

9. **Windows and Linux apps cannot share an App Service plan.** They require separate plans.

10. **Hybrid Connections are NOT available in Isolated tier.** ASE uses its own VNet-based networking.

11. **VNet Integration is outbound only.** Use Private Endpoints for inbound private access.

12. **Easy Auth runs before your code.** It handles authentication at the platform level without requiring SDK changes.

13. **Managed certificates are free but do not support wildcard domains** or export. Use App Service Certificates or uploaded certificates for wildcards.

14. **ARR affinity should be OFF for stateless apps.** It improves performance by allowing requests to go to any instance.

15. **All apps in a plan share the same resources.** Scaling the plan affects all apps. Isolate resource-hungry apps in their own plan.

16. **Outbound IPs change when you change pricing tiers.** The `possibleOutboundIpAddresses` property lists all possible IPs across tiers.

17. **Client certificates are passed via the `X-ARR-ClientCert` header**, not via standard TLS negotiation at the app level. The platform handles TLS termination.

18. **Web server logging is Windows-only.** Linux apps only support application logging.

19. **Traffic routing uses cookie-based pinning** (`x-ms-routing-name`), not round-robin or geographic distribution.

20. **Cool-down period prevents rapid oscillation.** Default is 5 minutes. During cool-down, no scaling occurs regardless of metric values.
