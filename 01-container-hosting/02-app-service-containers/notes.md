# Azure App Service Containers - Study Notes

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

## 2. Custom Container Deployment

### Single Container

- Deploy a custom Docker image from Azure Container Registry (ACR), Docker Hub, or a private registry
- Linux App Service supports Docker containers natively
- Windows App Service supports Windows containers (limited availability)
- Container image is specified at creation time and can be updated later

### Multi-Container (Docker Compose)

- Deploy multiple containers from a Docker Compose file
- Supported on Linux App Service plans only
- Limited Docker Compose features supported:
  - `image`, `ports`, `environment`, `volumes` (Azure Files only), `command`, `entrypoint`
  - NOT supported: `build`, `depends_on`, `networks`, `secrets`
- Maximum of 4 containers per app (sidecar architecture)
- Persistent storage requires Azure Files mounts

### Azure Container Registry (ACR) Integration

- **Managed identity pull**: Use system-assigned or user-assigned managed identity to pull images from ACR without storing credentials
- **Admin credentials**: Store ACR admin username/password in app settings (less secure, not recommended for production)
- **ACR webhooks**: Automatically trigger redeployment when a new image is pushed
- **Service principal**: Use an Azure AD service principal for ACR authentication

### CI/CD for Containers

- **ACR webhook**: ACR fires a webhook to App Service when a new image is pushed, triggering a pull of the latest image
- **GitHub Actions**: Build and push container images to ACR, then update the App Service container setting
- **Azure DevOps**: Pipeline tasks to build, push, and deploy container images
- Enable continuous deployment via **Deployment Center > Container settings > Continuous Deployment = On**

### Important Exam Points

- Windows and Linux apps cannot be mixed in the same App Service plan
- Multi-container (Docker Compose) is Linux-only
- Managed identity is the recommended authentication method for ACR pulls
- When creating a container web app, you must specify a globally unique name (becomes `<app-name>.azurewebsites.net`)
- Container images are pulled on app start; a new deployment triggers a restart

---

## 3. Container-Specific Configuration

### Container App Settings

Key environment variables for container deployments:

| Setting | Purpose |
|---------|---------|
| `WEBSITES_PORT` | Tells App Service which port the container listens on (overrides auto-detection) |
| `DOCKER_REGISTRY_SERVER_URL` | Registry URL (e.g., `https://myacr.azurecr.io`) |
| `DOCKER_REGISTRY_SERVER_USERNAME` | Registry username (not needed with managed identity) |
| `DOCKER_REGISTRY_SERVER_PASSWORD` | Registry password (not needed with managed identity) |
| `WEBSITES_ENABLE_APP_SERVICE_STORAGE` | Set to `true` to persist `/home` directory across restarts |
| `DOCKER_CUSTOM_IMAGE_NAME` | The container image to deploy |
| `WEBSITE_PULL_IMAGE_OVER_VNET` | Pull container images over VNet integration |

### General App Settings

- App settings are exposed as **environment variables** inside the container at runtime
- Settings can be marked as **"deployment slot setting"** (sticky to the slot)
- Values are encrypted at rest and transmitted over an encrypted channel
- Connection strings are also available as environment variables with type-based prefixes (`SQLAZURECONNSTR_`, `CUSTOMCONNSTR_`, etc.)

### Storage Mounts

- **Azure Storage mounts** (Linux and containerized apps): Mount Azure Files or Azure Blob Storage as a directory in the container
- Use for persistent storage shared across container instances
- Configure via app settings or the Azure portal

### Important Exam Points

- `WEBSITES_PORT` is required when the container does not listen on port 80 or 8080
- `DOCKER_REGISTRY_SERVER_*` settings are not needed when using managed identity for ACR
- App settings and connection strings are always encrypted at rest
- Slot-specific settings "stick" to the slot and do not swap
- `WEBSITES_ENABLE_APP_SERVICE_STORAGE=false` disables persistent storage for better container start performance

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

---

## 5. Container Deployment

### Deployment Methods for Containers

| Method | Description | Use Case |
|--------|-------------|----------|
| **ACR + webhook** | Push to ACR, webhook triggers App Service to pull | Automated CI/CD |
| **Docker Hub** | Pull images from Docker Hub (public or private) | Public images, development |
| **Private registry** | Pull from any Docker registry | Enterprise registries |
| **GitHub Actions** | Build image, push to ACR, update App Service | GitHub-based CI/CD |
| **Azure DevOps** | Pipeline to build, push, and deploy containers | Enterprise CI/CD |
| **Docker Compose** | Multi-container deployment from compose file | Multi-container apps |

### Container Deployment with ACR

```bash
# Create a container-based web app from ACR
az webapp create -n <app> -g <rg> --plan <plan> \
  --deployment-container-image-name <acr>.azurecr.io/<image>:<tag>

# Update the container image
az webapp config container set -n <app> -g <rg> \
  --docker-custom-image-name <acr>.azurecr.io/<image>:<tag> \
  --docker-registry-server-url https://<acr>.azurecr.io
```

### Docker Compose Deployment

```bash
# Deploy multi-container app with Docker Compose
az webapp create -n <app> -g <rg> --plan <plan> \
  --multicontainer-config-type compose \
  --multicontainer-config-file docker-compose.yml
```

### Continuous Deployment

- Enable via **Deployment Center > Container settings > Continuous Deployment = On**
- App Service generates a webhook URL to register with ACR
- When a new image is pushed, ACR calls the webhook and App Service pulls the updated image
- The app restarts automatically with the new image

### Important Exam Points

- Container images are pulled at startup; updating the image setting triggers a restart
- ACR webhooks enable automatic redeployment on image push
- Managed identity is the recommended way to authenticate with ACR (no credentials to manage)
- Docker Compose multi-container is limited to Linux App Service plans
- Maximum startup time for a container is configurable (default ~230 seconds)

---

## 6. Container Logging and Diagnostics

### Container Logs

- Container stdout and stderr output is captured by App Service
- Enable via **App Service Logs > Application logging > File System**
- Access container logs at: `https://<app-name>.scm.azurewebsites.net/api/logs/docker`
- Each container restart creates a new log file

### Viewing Container Logs

```bash
# Stream container logs in real-time
az webapp log tail -n <app> -g <rg>

# Download container logs
az webapp log download -n <app> -g <rg> --log-file logs.zip

# View container logs via Kudu
# Navigate to: https://<app-name>.scm.azurewebsites.net/api/logs/docker
```

### Startup Diagnostics

- Container startup failures are logged in the Docker log stream
- Common startup issues:
  - Container does not respond on the expected port (check `WEBSITES_PORT`)
  - Container exceeds the startup time limit
  - Image cannot be pulled (authentication or network issues)
- Default startup timeout is approximately 230 seconds; configurable via `WEBSITES_CONTAINER_START_TIME_LIMIT`

### Important Exam Points

- Container logs are separate from application logs; both should be enabled for full visibility
- File system logging on Linux does not auto-disable (unlike Windows code apps)
- Use `az webapp log tail` for real-time container log streaming
- The Docker log includes both application output and platform-level container events

---

## 7. Authentication and Authorization (Easy Auth)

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

## 8. Networking Features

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
