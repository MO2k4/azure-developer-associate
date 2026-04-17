# Cheat Sheet: Azure App Service Containers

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

### Create Container App

```bash
# Create Linux plan for containers
az appservice plan create -n <plan> -g <rg> --sku S1 --is-linux

# Create web app from Docker Hub image
az webapp create -n <app> -g <rg> --plan <plan> \
  --deployment-container-image-name nginx:latest

# Create web app from ACR image
az webapp create -n <app> -g <rg> --plan <plan> \
  --deployment-container-image-name <acr>.azurecr.io/<image>:<tag>
```

### Container Configuration

```bash
# Set container image and registry
az webapp config container set -n <app> -g <rg> \
  --docker-custom-image-name <acr>.azurecr.io/<image>:<tag> \
  --docker-registry-server-url https://<acr>.azurecr.io \
  --docker-registry-server-user <username> \
  --docker-registry-server-password <password>

# Set container image with managed identity (no credentials needed)
az webapp config container set -n <app> -g <rg> \
  --docker-custom-image-name <acr>.azurecr.io/<image>:<tag> \
  --docker-registry-server-url https://<acr>.azurecr.io

# Show current container config
az webapp config container show -n <app> -g <rg>

# Delete container config (revert to non-container)
az webapp config container delete -n <app> -g <rg>
```

### Container-Specific App Settings

```bash
# Set the port the container listens on
az webapp config appsettings set -n <app> -g <rg> --settings WEBSITES_PORT=3000

# Enable persistent storage for /home
az webapp config appsettings set -n <app> -g <rg> --settings WEBSITES_ENABLE_APP_SERVICE_STORAGE=true

# Set container startup time limit (seconds)
az webapp config appsettings set -n <app> -g <rg> --settings WEBSITES_CONTAINER_START_TIME_LIMIT=600

# Pull images over VNet
az webapp config appsettings set -n <app> -g <rg> --settings WEBSITE_PULL_IMAGE_OVER_VNET=true
```

### Multi-Container (Docker Compose)

```bash
# Create multi-container app from Docker Compose file
az webapp create -n <app> -g <rg> --plan <plan> \
  --multicontainer-config-type compose \
  --multicontainer-config-file docker-compose.yml

# Update the Compose configuration
az webapp config container set -n <app> -g <rg> \
  --multicontainer-config-type compose \
  --multicontainer-config-file docker-compose.yml
```

### ACR Integration

```bash
# Assign managed identity and grant ACR pull
az webapp identity assign -n <app> -g <rg>
az role assignment create --assignee <principal-id> --role AcrPull --scope <acr-resource-id>

# Enable continuous deployment (ACR webhook)
az webapp deployment container config -n <app> -g <rg> --enable-cd true

# Show the webhook URL for ACR registration
az webapp deployment container show-cd-url -n <app> -g <rg>
```

### Container Logging

```bash
# Enable container logging
az webapp log config -n <app> -g <rg> --docker-container-logging filesystem

# Stream container logs
az webapp log tail -n <app> -g <rg>

# Download container logs
az webapp log download -n <app> -g <rg> --log-file logs.zip
```

---

## Container-Specific App Settings Reference

| Setting | Purpose | Default |
|---------|---------|---------|
| `WEBSITES_PORT` | Port the container listens on | 80 / 8080 (auto-detected) |
| `DOCKER_REGISTRY_SERVER_URL` | Registry URL | - |
| `DOCKER_REGISTRY_SERVER_USERNAME` | Registry username | - |
| `DOCKER_REGISTRY_SERVER_PASSWORD` | Registry password | - |
| `WEBSITES_ENABLE_APP_SERVICE_STORAGE` | Persist `/home` across restarts | `false` |
| `WEBSITES_CONTAINER_START_TIME_LIMIT` | Max seconds for container startup | ~230 |
| `DOCKER_CUSTOM_IMAGE_NAME` | Container image name | - |
| `WEBSITE_PULL_IMAGE_OVER_VNET` | Pull images via VNet integration | `false` |

---

## Exam Gotchas (Container Focus)

1. **`WEBSITES_PORT` is required when the container does not listen on 80 or 8080.** App Service cannot auto-detect non-standard ports.

2. **Multi-container (Docker Compose) is Linux-only.** Windows containers support single-container mode only.

3. **Managed identity is the recommended auth method for ACR.** Avoid storing registry credentials in app settings when possible.

4. **`DOCKER_REGISTRY_SERVER_*` settings are not needed with managed identity.** Only `DOCKER_CUSTOM_IMAGE_NAME` and the registry URL are required.

5. **Container startup timeout is configurable** via `WEBSITES_CONTAINER_START_TIME_LIMIT`. If the container does not respond within this period, App Service restarts it.

6. **ACR webhook enables continuous deployment.** When a new image is pushed to ACR, the webhook triggers App Service to pull the latest image.

7. **Container logs are accessed via the Docker log stream**, not the standard application logging. Enable with `--docker-container-logging filesystem`.

8. **Windows and Linux apps cannot share an App Service plan.** Container apps on Linux require a Linux plan.

9. **All apps in a plan share the same resources.** Scaling the plan affects all container apps. Isolate resource-intensive containers in their own plan.

10. **Docker Compose in App Service has limited feature support.** `build`, `depends_on`, `networks`, and `secrets` directives are not supported.
