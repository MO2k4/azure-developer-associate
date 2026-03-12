# Implement Azure App Service Web Apps

## Domain 1: Develop Azure Compute Solutions (25-30%)

### Overview

Azure App Service is a fully managed platform for building, deploying, and scaling web applications. It supports multiple programming languages, frameworks, and operating systems. This topic is heavily tested on the AZ-204 exam and covers creation, configuration, scaling, deployment, and management of App Service web apps.

### Learning Objectives

After studying this section, you should be able to:

- Describe Azure App Service plans and their pricing tiers
- Create and configure App Service web apps
- Configure application settings, connection strings, and general settings
- Implement deployment slots and perform slot swaps
- Configure autoscaling rules based on metrics and schedules
- Set up continuous deployment using various methods (Git, GitHub Actions, Azure DevOps)
- Implement built-in authentication and authorization (Easy Auth)
- Configure custom domains, TLS/SSL certificates, and enforce HTTPS
- Enable and configure diagnostic logging
- Understand App Service networking features (VNet integration, hybrid connections)

### Exam Relevance

This topic typically accounts for a significant portion of Domain 1 questions. Key areas frequently tested include:

- **Deployment slots**: Swap behavior, slot-specific vs swapped settings, traffic routing
- **Autoscaling**: Scale-up vs scale-out, rule configuration, cool-down periods, flapping
- **App settings and connection strings**: How they override values, environment variable access
- **Deployment methods**: ZIP deploy, run from package, CI/CD pipelines
- **Authentication**: Easy Auth flow (server-directed vs client-directed)

### Microsoft Learn Modules

1. **Explore Azure App Service**
   https://learn.microsoft.com/en-us/training/modules/introduction-to-azure-app-service/

2. **Configure web app settings**
   https://learn.microsoft.com/en-us/training/modules/configure-web-app-settings/

3. **Scale apps in Azure App Service**
   https://learn.microsoft.com/en-us/training/modules/scale-apps-app-service/

4. **Explore Azure App Service deployment slots**
   https://learn.microsoft.com/en-us/training/modules/understand-app-service-deployment-slots/

### Additional Microsoft Documentation

- [App Service overview](https://learn.microsoft.com/en-us/azure/app-service/overview)
- [App Service pricing](https://azure.microsoft.com/en-us/pricing/details/app-service/)
- [Deployment best practices](https://learn.microsoft.com/en-us/azure/app-service/deploy-best-practices)
- [Authentication and authorization](https://learn.microsoft.com/en-us/azure/app-service/overview-authentication-authorization)

### Study Materials in This Section

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes covering all App Service topics |
| [code-examples/app-service-config.cs](code-examples/app-service-config.cs) | C# examples for configuration and logging |
| [code-examples/deployment.sh](code-examples/deployment.sh) | CLI examples for deployment, slots, and autoscaling |
| [code-examples/easy-auth.cs](code-examples/easy-auth.cs) | C# examples for built-in authentication |
| [practice-questions.md](practice-questions.md) | 15 practice questions with detailed explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference for exam day |
