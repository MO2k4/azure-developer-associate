# Implement Azure Functions

## Domain 1: Develop Azure Compute Solutions (25-30%)

### Exam Weight and Relevance

Azure Functions is a core topic within the AZ-204 exam. Questions frequently cover hosting plans, triggers and bindings, Durable Functions patterns, and the differences between in-process and isolated worker models. Expect 4-6 questions directly related to Azure Functions concepts.

---

## Learning Objectives

After studying this module you should be able to:

1. Explain Azure Functions hosting options and their trade-offs (Consumption, Premium, Dedicated, Flex Consumption)
2. Create functions that use triggers, input bindings, and output bindings
3. Implement Durable Functions and select the correct orchestration pattern for a scenario
4. Configure function authorization levels and security settings
5. Distinguish between the in-process model and the isolated worker model
6. Apply best practices for stateless, idempotent function design

---

## Study Materials in This Section

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes covering all exam-relevant topics |
| [code-examples/triggers.cs](code-examples/triggers.cs) | C# examples for HTTP, Timer, Blob, Queue, and Cosmos DB triggers |
| [code-examples/bindings.cs](code-examples/bindings.cs) | C# examples for input and output bindings |
| [code-examples/durable-functions.cs](code-examples/durable-functions.cs) | C# examples for Durable Functions orchestration patterns |
| [practice-questions.md](practice-questions.md) | 15 practice questions with detailed answers |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises with CLI commands |
| [cheat-sheet.md](cheat-sheet.md) | Quick-reference tables and exam gotchas |

---

## Microsoft Learn Modules

### Explore Azure Functions
- **URL:** https://learn.microsoft.com/en-us/training/modules/explore-azure-functions/
- **Topics covered:** Azure Functions overview, hosting plans, scaling behavior, development workflow
- **Estimated time:** 30 minutes

### Develop Azure Functions
- **URL:** https://learn.microsoft.com/en-us/training/modules/develop-azure-functions/
- **Topics covered:** Triggers and bindings, function.json configuration, Durable Functions, best practices
- **Estimated time:** 45 minutes

### Additional Recommended Reading
- [Azure Functions documentation](https://learn.microsoft.com/en-us/azure/azure-functions/)
- [Azure Functions triggers and bindings concepts](https://learn.microsoft.com/en-us/azure/azure-functions/functions-triggers-bindings)
- [Durable Functions overview](https://learn.microsoft.com/en-us/azure/azure-functions/durable/durable-functions-overview)
- [Azure Functions best practices](https://learn.microsoft.com/en-us/azure/azure-functions/functions-best-practices)
- [Guide for running C# Azure Functions in the isolated worker model](https://learn.microsoft.com/en-us/azure/azure-functions/dotnet-isolated-process-guide)

---

## Key Exam Tips

- Know the differences between hosting plans -- especially timeout limits and scaling behavior
- Understand which triggers and bindings are available and how they are configured via attributes (C#) or function.json
- Be comfortable with all five Durable Functions patterns and when to use each
- The isolated worker model is the recommended approach for new .NET functions; in-process is on a deprecation path
- Authorization levels (anonymous, function, admin) control access to HTTP-triggered functions
