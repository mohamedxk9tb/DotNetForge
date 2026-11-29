# 04 — Azure Deployment Basics

Azure is Microsoft's cloud. You put your API on it so it runs 24/7 without your own server.

## The real problem

Your API works on your laptop. Nobody else can use it. Your laptop sleeps, the Wi-Fi drops, and the database lives in a local file. A real product needs a server that is always on, a database that survives a restart, and a safe way to change the code without breaking the live site. That is what deployment is: the same code, running somewhere reliable, with a real database and real secrets.

## Options

**Option A: App Service.** Azure runs your API for you. You push code, it runs. Easy to start, automatic scaling and HTTPS built in. You pay even when traffic is zero.

**Option B: Container Apps.** You ship a Docker image, Azure runs it. Good when you already use Docker, and it can scale to zero when nobody calls it. A little more setup than App Service.

**Option C: A virtual machine.** Full control, but you install and patch everything yourself: the OS, the runtime, the web server, the firewall. Only worth it when you need something the managed options cannot do.

## Trade-offs

Use App Service when you want the simplest path: push code, get a URL. Use Container Apps when your app already lives in Docker, or when you want scale-to-zero to save money. Do not buy a virtual machine for a normal API. You will spend your weekends patching it.

The cloud costs money every month, and the bill grows with traffic, storage, and database size. The free tier is fine for learning, but a real database and real traffic are not free. Also, your code must be ready: it must read settings from the environment, not from a file on your laptop.

## The senior decision and why

A senior picks App Service or Container Apps, never a raw VM for a normal API, and deploys from a pipeline, not from a laptop. The rule is simple: the same artifact runs in staging and in production. Secrets live in Azure Key Vault or App Settings, never in the code and never in git. A senior also uses deployment slots: deploy to staging, test it, then swap it into production with zero downtime. A bad deploy is undone by swapping back, not by a panic fix at 2 AM.

## Code

```csharp
// Program.cs: read settings from the environment, with a safe local default
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ShopDb")
    ?? throw new InvalidOperationException("Connection string 'ShopDb' is missing.");

builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlServer(connectionString));

var app = builder.Build();

// Health check: Azure and your pipeline can test if the app is alive
app.MapHealthChecks("/health");
app.Run();
```

```yaml
# azure.yaml (concept): deploy the same code to staging, then swap
# 1. dotnet publish -c Release
# 2. az webapp deploy --slot staging
# 3. Test https://shop-staging.azurewebsites.net/health
# 4. az webapp deployment slot swap --slot staging --target-slot production
```

## Line-by-line walkthrough

- `GetConnectionString("ShopDb")` reads the value from App Settings in Azure. Locally it comes from `appsettings.json` or user secrets.
- The `?? throw` fails fast at startup if the setting is missing. A missing connection string must not be found by the first user.
- `UseSqlServer` points EF Core at Azure SQL. The database is a separate Azure service, not a file next to the app.
- `/health` is a small endpoint that returns 200 when the app is alive. Azure uses it to know if the app is healthy.
- The deploy steps publish once, deploy to the staging slot, test it, then swap. Production never sees an untested build.

## What can go wrong in production

- **Secrets in git.** A connection string or API key in the repo is public forever. Rotate it and move it to Key Vault.
- **Works locally, fails in Azure.** The code reads a local file path, or a setting exists only on your machine. Every setting must exist in App Settings too.
- **No health check.** Azure cannot tell a dead app from a slow one, so it keeps sending traffic to a broken instance.
- **Database not migrated.** The code is new, the database schema is old, and every request fails. Run migrations as part of the deploy, not by hand later.
- **Surprise bill.** A free tier database with auto-scale, or logs kept forever, can cost real money. Set a budget alert on day one.

## How to debug it

First, open the health endpoint. If it returns 200, the app is alive and the problem is elsewhere. If it fails, open Log Stream in the Azure portal and read the startup error — the first error is usually the real one. Check App Settings: is the connection string there, and is it the right one? If the app works locally but not in Azure, compare the settings line by line. If the deploy succeeded but the site is old, check that you deployed to the right slot and that the swap happened.

## How a senior would review this in a PR

- Are secrets out of the code? Search for connection strings and keys in the diff.
- Does the app fail fast on a missing setting? A silent default that points to a dev database is dangerous.
- Is there a health endpoint? Every deployed service needs one.
- Are migrations part of the deploy? A deploy that needs a manual step will be forgotten.
- Is the deploy to staging first? A direct deploy to production has no way back.
- Is there a budget alert? Cloud bills without alerts are how teams learn the hard way.

## Common mistakes

1. **Committing secrets.** Put them in App Settings or Key Vault, never in git.
2. **Deploying from a laptop.** Use a pipeline so the deploy is repeatable by anyone.
3. **Skipping the staging slot.** Testing in production is not a strategy.
4. **Forgetting migrations.** New code plus old schema equals a broken site.
5. **No budget alert.** The first bill should never be a surprise.

---

← Previous: [Messaging: RabbitMQ and Kafka](03-messaging-rabbitmq-kafka.md) | [Next: Integration Testing with Testcontainers →](05-integration-testing-testcontainers.md) | [↑ Appendix contents](../README.md)
