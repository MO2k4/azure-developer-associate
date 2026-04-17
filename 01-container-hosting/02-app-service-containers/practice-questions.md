# Practice Questions: Azure App Service Containers

## Question 1: App Service Plan Tiers for Containers

You are deploying a custom Docker container to Azure App Service. The container requires autoscaling based on CPU usage. What is the minimum App Service plan tier you should select?

A. Free
B. Basic
C. Standard
D. Premium

<details>
<summary>Show Answer</summary>

**Answer: C. Standard**

**Explanation:** Autoscaling (scale-out based on rules/metrics) requires the Standard tier or higher. The Basic tier supports dedicated compute and custom containers but does NOT support autoscale. Free and Shared tiers do not support Linux or containers at all.

- Free/Shared: No container support, no autoscale
- Basic: Containers supported, no autoscale
- **Standard: Containers supported, autoscale supported**
- Premium: Containers supported, autoscale supported
- Isolated: Containers supported (ASE), autoscale supported

</details>

---

## Question 2: Container Port Configuration

You deploy a custom container to Azure App Service that listens on port 3000. After deployment, the app returns a 502 error. What is the most likely cause?

A. The App Service plan does not support custom ports
B. Port 3000 is blocked by the App Service firewall
C. The `WEBSITES_PORT` app setting is not configured
D. The container needs to be restarted manually

<details>
<summary>Show Answer</summary>

**Answer: C. The `WEBSITES_PORT` app setting is not configured**

**Explanation:** By default, App Service expects the container to listen on port 80 or 8080. If the container listens on a different port, you must set the `WEBSITES_PORT` app setting to the correct value (in this case, `3000`). Without this setting, App Service forwards traffic to the wrong port, causing a 502 error because the container does not respond.

Set it with:
```bash
az webapp config appsettings set -n <app> -g <rg> --settings WEBSITES_PORT=3000
```

</details>

---

## Question 3: ACR Authentication with Managed Identity

You want your App Service container app to pull images from Azure Container Registry without storing any credentials. What should you configure?

A. Set `DOCKER_REGISTRY_SERVER_USERNAME` and `DOCKER_REGISTRY_SERVER_PASSWORD` app settings
B. Enable the ACR admin account and use those credentials
C. Assign a managed identity to the App Service and grant it the AcrPull role on the ACR
D. Configure a service connection in the Deployment Center

<details>
<summary>Show Answer</summary>

**Answer: C. Assign a managed identity to the App Service and grant it the AcrPull role on the ACR**

**Explanation:** Managed identity is the recommended authentication method for pulling container images from ACR. It eliminates the need to store or rotate credentials. You assign a system-assigned or user-assigned managed identity to the App Service, then grant that identity the `AcrPull` role on the ACR resource.

- **A is incorrect**: This stores credentials in app settings, which requires credential rotation and is less secure.
- **B is incorrect**: The ACR admin account is intended for testing only and is not recommended for production.
- **D is incorrect**: A service connection is an Azure DevOps concept, not an App Service configuration for runtime image pulls.

</details>

---

## Question 4: Multi-Container Docker Compose Limitations

You are deploying a multi-container application to Azure App Service using Docker Compose. Which Docker Compose feature is NOT supported?

A. `image` directive to specify container images
B. `environment` directive to set environment variables
C. `build` directive to build images from Dockerfiles
D. `ports` directive to expose container ports

<details>
<summary>Show Answer</summary>

**Answer: C. `build` directive to build images from Dockerfiles**

**Explanation:** Azure App Service multi-container support has limited Docker Compose compatibility. The following directives are supported: `image`, `ports`, `environment`, `volumes` (Azure Files only), `command`, and `entrypoint`.

The following are NOT supported:
- `build` -- App Service does not build images; they must be pre-built and available in a registry
- `depends_on` -- container startup order is not guaranteed
- `networks` -- all containers share the same network namespace
- `secrets` -- use app settings for sensitive configuration instead

</details>

---

## Question 5: Continuous Deployment with ACR

You have enabled continuous deployment for your App Service container app. A developer pushes a new image to ACR with the same tag. What happens?

A. Nothing; App Service only detects new tags
B. ACR sends a webhook to App Service, which pulls the updated image and restarts the app
C. App Service polls ACR every 5 minutes and detects the change
D. The developer must manually restart the app to pick up the new image

<details>
<summary>Show Answer</summary>

**Answer: B. ACR sends a webhook to App Service, which pulls the updated image and restarts the app**

**Explanation:** When continuous deployment is enabled, App Service provides a webhook URL that is registered with ACR. When a new image is pushed (even with the same tag, such as `latest`), ACR fires the webhook. App Service receives the notification, pulls the updated image, and restarts the app with the new container.

To enable continuous deployment:
```bash
az webapp deployment container config -n <app> -g <rg> --enable-cd true
```

To get the webhook URL for ACR registration:
```bash
az webapp deployment container show-cd-url -n <app> -g <rg>
```

</details>

---

## Question 6: Container Startup Timeout

Your custom container takes 5 minutes to initialize before it can serve requests. After deploying to App Service, the container keeps restarting. What should you do?

A. Increase the `WEBSITES_CONTAINER_START_TIME_LIMIT` app setting
B. Add a health check endpoint to the container
C. Change the App Service plan to a higher tier
D. Enable Always On for the App Service

<details>
<summary>Show Answer</summary>

**Answer: A. Increase the `WEBSITES_CONTAINER_START_TIME_LIMIT` app setting**

**Explanation:** By default, App Service waits approximately 230 seconds (~4 minutes) for the container to start and respond on the configured port. If the container takes longer than this, App Service assumes it has failed and restarts it. Since the container needs 5 minutes (300 seconds), you need to increase the startup time limit:

```bash
az webapp config appsettings set -n <app> -g <rg> \
  --settings WEBSITES_CONTAINER_START_TIME_LIMIT=600
```

The maximum allowed value is 1800 seconds (30 minutes).

- **B** is helpful for runtime health checks but does not address the startup timeout
- **C** does not affect the startup timeout
- **D** keeps the app running after startup but does not change the startup timeout

</details>

---

## Question 7: Easy Auth with Containers

You deploy a containerized API to App Service and enable Easy Auth with Azure AD. Where does the authentication module run?

A. Inside the application container
B. As a sidecar container managed by App Service
C. On a separate App Service instance
D. In Azure Front Door

<details>
<summary>Show Answer</summary>

**Answer: B. As a sidecar container managed by App Service**

**Explanation:** On Linux and container-based App Service, Easy Auth runs in a separate container alongside the application container. This means:
- No SDK or code changes are required in the application
- Authentication is handled at the platform level before requests reach the application
- The auth module intercepts requests and validates tokens or redirects to the identity provider

On Windows App Service (non-container), Easy Auth runs as a native IIS module instead.

The key exam point is that Easy Auth runs before your application code and does not require modifications to the container image.

</details>

---

## Question 8: VNet Integration for Container Image Pull

Your App Service container app needs to pull images from an ACR that has public access disabled and is accessible only through a private endpoint in a VNet. What do you need to configure?

A. Enable regional VNet integration and set `WEBSITE_PULL_IMAGE_OVER_VNET=true`
B. Configure Hybrid Connections to reach the ACR
C. Enable the ACR admin account for authentication
D. Add the App Service outbound IPs to the ACR firewall

<details>
<summary>Show Answer</summary>

**Answer: A. Enable regional VNet integration and set `WEBSITE_PULL_IMAGE_OVER_VNET=true`**

**Explanation:** When ACR has public access disabled and uses a private endpoint, the App Service must route its image pull requests through the VNet to reach the private endpoint. This requires:
1. Regional VNet integration (Standard tier or above) connected to the VNet where the ACR private endpoint exists
2. The `WEBSITE_PULL_IMAGE_OVER_VNET=true` app setting to instruct App Service to pull container images through the VNet

- **B is incorrect**: Hybrid Connections are for on-premises resources via Azure Relay, not for Azure PaaS services with private endpoints
- **C is incorrect**: The admin account does not solve network connectivity; the issue is that the ACR is not publicly accessible
- **D is incorrect**: ACR has public access disabled, so adding IPs to the firewall will not work

</details>

---

## Question 9: Container Storage Persistence

You deploy a container that writes data to the `/home` directory. After a container restart, the data is gone. What should you configure?

A. Mount an Azure Files share to `/home`
B. Set `WEBSITES_ENABLE_APP_SERVICE_STORAGE=true`
C. Use a Premium tier App Service plan
D. Enable Always On to prevent restarts

<details>
<summary>Show Answer</summary>

**Answer: B. Set `WEBSITES_ENABLE_APP_SERVICE_STORAGE=true`**

**Explanation:** By default, the `/home` directory in a custom container is not persisted across restarts (`WEBSITES_ENABLE_APP_SERVICE_STORAGE` defaults to `false` for custom containers). Setting this to `true` enables persistent storage for the `/home` directory, which survives container restarts.

- **A** is also a valid approach for persistent storage (mounting Azure Files), but the simplest solution for `/home` persistence is the built-in app setting
- **C** does not affect storage behavior
- **D** prevents idle shutdown but does not prevent all restarts (e.g., platform updates, scaling events)

Note: For multi-container apps, `WEBSITES_ENABLE_APP_SERVICE_STORAGE=true` shares the `/home` directory across all containers.

</details>

---

## Question 10: Container Logging

You need to troubleshoot a container that fails to start on App Service. Which command streams the container's stdout and stderr output in real time?

A. `az webapp log tail -n <app> -g <rg>`
B. `az webapp log config -n <app> -g <rg> --level verbose`
C. `az monitor log-analytics query --workspace <id>`
D. `az webapp show -n <app> -g <rg> --query state`

<details>
<summary>Show Answer</summary>

**Answer: A. `az webapp log tail -n <app> -g <rg>`**

**Explanation:** The `az webapp log tail` command streams the container's Docker log output in real time, including both stdout and stderr. This is the primary tool for troubleshooting container startup issues, as it shows:
- Container image pull progress and errors
- Container startup messages
- Application output written to stdout/stderr
- Platform-level container events (restarts, health check failures)

Before using `log tail`, ensure Docker container logging is enabled:
```bash
az webapp log config -n <app> -g <rg> --docker-container-logging filesystem
```

You can also view historical container logs at:
`https://<app-name>.scm.azurewebsites.net/api/logs/docker`

</details>
