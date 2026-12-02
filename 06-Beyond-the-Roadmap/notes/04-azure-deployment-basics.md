# 04 — Azure Deployment Basics

**TL;DR:** Azure runs my API 24/7 without my own server.
I deploy from a pipeline, never from a laptop: the same artifact runs in staging and in production, and I swap slots to roll back.

## The problem I hit

My API worked on my laptop. Nobody else could use it. My laptop sleeps, the Wi-Fi drops, and the database lives in a local file. A real product needs a server that is always on, a database that survives a restart, and a safe way to change the code without breaking the live site.

> ⚠️ **Watch out:** the Free (F1) tier has no Deployment Slots. Slots start at Standard. If I plan a staging slot, I need Standard (S1) or higher — a Free tier plus a slot is impossible.

## How it works

I pick App Service or Container Apps, never a raw VM for a normal API. Secrets live in Azure Key Vault or App Settings, never in the code and never in git.

```csharp
// Program.cs: settings come from the environment. One connection string name: "ShopDb".
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ShopDb")
    ?? throw new InvalidOperationException("Connection string 'ShopDb' is missing.");

builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");

// Fail fast in Production only. In dev I use a real local database.
if (app.Environment.IsProduction())
{
    var db = app.Services.GetRequiredService<ShopDbContext>();
    if (!await db.Database.CanConnectAsync())
        throw new InvalidOperationException("Cannot reach the production database.");
}

app.Run();
```

My deploy is a pipeline, not commands from my laptop. The pipeline does the same steps every time:

```yaml
# azure-pipelines.yml (short version — the real file lives in the pipeline, not on my laptop)
steps:
  - task: DotNetCoreCLI@2
    inputs:
      command: publish
      arguments: '-c Release -o $(Build.ArtifactStagingDirectory)'
  - task: AzureWebApp@1
    inputs:
      azureSubscription: 'my-subscription'
      appName: 'shop-api'
      package: '$(Build.ArtifactStagingDirectory)/**/*.zip'
      deployToSlotOrASE: true
      slotName: 'staging'
  # Then I test https://shop-api-staging.azurewebsites.net/health
  # Then the pipeline swaps staging into production, with zero downtime.
```

By hand, the same deploy needs all four values — a command with only `--slot staging` will not run:

```bash
az webapp deploy \
  --name shop-api \
  --resource-group shop-rg \
  --slot staging \
  --src-path ./publish.zip

az webapp deployment slot swap \
  --name shop-api \
  --resource-group shop-rg \
  --slot staging \
  --target-slot production
```

The walkthrough, in short:

- `GetConnectionString("ShopDb")` reads the value from App Settings in Azure. Locally it comes from `appsettings.json` or user secrets.
- `AddHealthChecks()` must exist before `MapHealthChecks("/health")`. Without it, `/health` has no checks to run.
- The fail-fast database check runs in Production only. In dev I use a real local database, not a fake default.
- The pipeline publishes once, deploys to staging, tests it, then swaps. A bad deploy is undone by swapping back.

> 💡 **Why this matters:** a deploy from a laptop is not repeatable. Only I can do it, only from my machine, and no one can see what I ran. A pipeline is the same steps, every time, for anyone.

## What can go wrong

- **Secrets in git.** A connection string or API key in the repo is public forever. I rotate it and move it to Key Vault.

## When to use it

| Situation | My call |
|---|---|
| Simplest path: push code, get a URL | App Service. |
| My app already lives in Docker, or I want scale-to-zero | Container Apps. |
| A normal API | Never a raw VM. I would spend weekends patching it. |
| Learning only | The free tier is fine — but a real database and real traffic are not free. |

## Try it

1. I create a resource group and set a budget alert on it.
2. I create an App Service (Standard, S1 or higher) and an Azure SQL Database in the same group.
3. I put the connection string in App Settings, never in `appsettings.json`.
4. I deploy to staging from the pipeline, test `/health`, swap to production, then swap back to prove the rollback works.

> 📌 **Remember:** the same artifact runs in staging and in production. If staging and production run different builds, my staging test proves nothing.

## Exit checklist

- [ ] The production URL answers and `/health` returns 200.
- [ ] The connection string is in App Settings, not in the repo.
- [ ] The deploy went to staging first, and the swap moved it to production.
- [ ] Migrations ran against the Azure database, and a budget alert is set.

---

← Previous: [Messaging: RabbitMQ and Kafka](03-messaging-rabbitmq-kafka.md) | [Next: Integration Testing with Testcontainers →](05-integration-testing-testcontainers.md) | [↑ Appendix contents](../README.md)

Official docs: [Deploy to Azure App Service — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/azure-apps/)
