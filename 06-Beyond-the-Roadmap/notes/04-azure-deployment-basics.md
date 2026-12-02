# 04 — Azure Deployment Basics

## TL;DR

Azure runs my API 24/7 without my own server.
I deploy from a pipeline, never from a laptop: the same artifact runs in staging and production, and I swap slots to roll back.

## The problem I hit

My API worked on my laptop. Nobody else could use it: my laptop sleeps, Wi-Fi drops, the database lives in a local file. A real product needs an always-on server and a safe way to change code without breaking the live site.

> ⚠️ **Watch out — cost, before any step:** the Free (F1) tier has no Deployment Slots. Slots start at Standard (S1), about $70 a month, and the meter runs 24/7, deploy or not. For this task I pay for a few days only: I create the group, do the task, and delete it when I finish, so the meter stops. The free path is real: Free (F1), no slot, straight to production. Staging is optional — I add it only when I pay for it.

## How it works

I pick App Service or Container Apps, never a raw VM. Secrets live in Key Vault or App Settings, never in code or git.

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
// DbContext is scoped, so I never resolve it from the root provider —
// that throws. I open a scope first, exactly like the store-api and
// the ecommerce-api do.
if (app.Environment.IsProduction())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    await db.Database.MigrateAsync(); // runs pending migrations against the Azure database
    if (!await db.Database.CanConnectAsync())
        throw new InvalidOperationException("Cannot reach the production database.");
}

app.Run();
```

`MigrateAsync()` in the scope migrates: on startup in Production, the app applies pending migrations to the Azure database before answering. In a pipeline, the same step runs as a deploy step — I pick one, never both. I never run migrations by hand against production from my laptop: a forgotten step leaves production on old tables.

My deploy is a pipeline, not laptop commands: the same steps every time.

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

By hand, the same deploy is the `az` walkthrough below — install the CLI, log in, create the group, then the app, deploy, swap. No step works without the ones before it:

```bash
# 1. Install the Azure CLI (once, on my machine):
#    Windows: winget install Microsoft.AzureCLI
#    macOS:   brew install azure-cli
#    Linux:   curl -sL https://aka.ms/InstallAzureCLIDeb | sudo bash

# 2. Log in — this opens the browser once and stays logged in after.
az login

# 3. Create the resource group. Everything in this task lives in it,
#    so deleting it at the end stops every meter at once.
az group create --name shop-rg --location westeurope

# 4. Create the App Service plan (S1, about 70 dollars a month — see the cost box above)
#    and the web app on it.
az appservice plan create --name shop-plan --resource-group shop-rg --sku S1 --is-linux
az webapp create --name shop-api --resource-group shop-rg --plan shop-plan --runtime "DOTNETCORE:10.0"

# 5. Create the staging slot (only possible on S1 or higher).
az webapp deployment slot create --name shop-api --resource-group shop-rg --slot staging

# 6. Put the connection string in App Settings, never in appsettings.json.
az webapp config appsettings set --name shop-api --resource-group shop-rg \
  --settings ConnectionStrings__ShopDb="Server=tcp:<server>.database.windows.net,1433;Database=ShopDb;User ID=<user>;Password=<password>;Encrypt=True;"

# 7. Publish locally, then deploy the zip to the staging slot.
dotnet publish -c Release -o ./publish
Compress-Archive -Path ./publish/* -DestinationPath ./publish.zip   # PowerShell
# zip -r publish.zip ./publish                                       # bash
az webapp deploy \
  --name shop-api \
  --resource-group shop-rg \
  --slot staging \
  --src-path ./publish.zip

# 8. Test staging, then swap it into production.
curl https://shop-api-staging.azurewebsites.net/health
az webapp deployment slot swap \
  --name shop-api \
  --resource-group shop-rg \
  --slot staging \
  --target-slot production

# 9. When the task is done, delete the whole group — this stops the bill.
az group delete --name shop-rg --yes --no-wait
```

The free path, to learn the deploy and pay nothing: I create a Free plan, skip the slot entirely, and deploy straight to production (no `--slot`). Everything else — App Settings, `/health`, migrations — stays.

- `GetConnectionString("ShopDb")` reads App Settings in Azure; locally, `appsettings.json` or user secrets.
- `AddHealthChecks()` must exist before `MapHealthChecks("/health")`, or `/health` has no checks.
- The fail-fast check runs in Production only.
- The pipeline publishes once, deploys to staging, tests it, then swaps — a bad deploy swaps back.

> 💡 **Why this matters:** a deploy from a laptop is not repeatable — only I can do it, only from my machine, and no one sees what I ran. A pipeline is the same steps, every time, for anyone.

## What can go wrong

- **Secrets in git.** A connection string in the repo is public forever. I rotate it into Key Vault.
- **Migrations never ran.** The app starts, the tables do not exist, and the first order fails. I check the migration step ran before testing the order.

## When to use it

| Situation | My call |
|---|---|
| Simplest path: push code, get a URL | App Service. |
| My app lives in Docker, or I want scale-to-zero | Container Apps — it scales to zero: with no traffic the platform stops my app, I pay nothing, and restarts it on the next request. |
| A normal API | Never a raw VM: I would install and patch the OS and runtime myself. |
| Learning only | The free tier is fine, but a real database is not free. |

## Try it

1. I create a resource group and set a budget alert.
2. I create an App Service and an Azure SQL Database in one group — Standard (S1) with a slot, or Free (F1) without one.
3. I put the connection string in App Settings, never `appsettings.json`.
4. I deploy to staging, test `/health`, swap to production, then swap back to prove it. On the free path I deploy straight to production and skip the swap.
5. I delete the group when I finish, so the meter stops.

> 📌 **Remember:** the same artifact runs in staging and production — different builds make my staging test prove nothing.

## Exit checklist

- [ ] The production URL answers and `/health` is 200.
- [ ] The connection string is in App Settings, not the repo.
- [ ] The deploy went to staging first, and the swap moved it to production — or I took the free path, no slot.
- [ ] Migrations ran against the Azure database, with a budget alert set.
- [ ] The resource group is deleted when the task is done.

---

← Previous: [Messaging: Kafka](08-messaging-kafka.md) | [Next: Integration Testing with Testcontainers →](05-integration-testing-testcontainers.md) | [↑ Appendix contents](../README.md)

Official docs: [Deploy to Azure App Service — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/azure-apps/)

Task: [task4.md](../tasks/task4.md)
