# 06 — Production Checklist

## TL;DR

I run a short checklist before every release.
The most expensive failures are boring and preventable: a missing backup, a secret in the code, no health check, no rollback plan.

## The problem I hit

I finished the API. It worked on my laptop. I deployed on Friday evening. On Saturday, users could not log in, orders failed, and the logs were empty. Errors leaked the connection string, because the developer exception page was still on.

I tried to roll back, but there was no version tag. I tried to restore the database, but there was no backup; the last one was never tested. A checklist is boring, but it is the difference between a bad weekend and a quiet launch. I run it before every release.

> ⚠️ **Watch out:** a backup that was never tested is not a backup. I restore one, I time it, and I write down the steps.

## How it works

I start with a short pre-launch checklist, run by hand. Then I automate it item by item. A startup check fails fast when production config is wrong. Put this in `Program.cs` before `app.Run()`.

```csharp
public static class ProductionStartupCheck
{
    public static void Check(WebApplicationBuilder builder)
    {
        var env = builder.Environment;
        var config = builder.Configuration;
        if (!env.IsProduction())
            return;
        // One connection string name in this level's capstone: "ShopDb".
        var connection = config.GetConnectionString("ShopDb");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Missing connection string 'ShopDb' in production.");
        if (connection.Contains("localhost", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Production must not use a localhost database.");
        var jwtKey = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
            throw new InvalidOperationException("Missing or too short Jwt:Key in production.");
    }
}
```

In `Program.cs`, I call `ProductionStartupCheck.Check(builder);`, then I add a real error endpoint and HSTS outside Development:

```csharp
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.Map("/error", () => Results.Problem("Something went wrong. Please try again."));
```

The walkthrough, in short:

- `Check` runs at startup. Crashing at startup with a clear message beats failing at the first user request.
- `UseExceptionHandler("/error")` needs the `/error` endpoint to exist. I map it, and it returns a safe message with no stack trace.
- I turn on HTTPS redirection and HSTS outside Development: plain HTTP redirects to HTTPS, and HSTS tells the browser to use HTTPS only for my site from now on. Either order works — what matters is that both are on.
- CORS tells the browser which other sites may call my API. I allow only my real front-end, so a random site cannot call it from a visitor's browser.

My checklist, in five groups:

```text
CONFIG: no secrets in code or image; connection string from env vars; HTTPS only, HSTS on; dev exception page OFF.
DATA: backup exists and a restore was tested this month; migrations run on deploy (`dotnet ef database update` in the pipeline) — in Development only, the app applies them at startup with `MigrateAsync()`; I pick one path per environment, never both; connection string points to production.
RELIABILITY: /health exists and the platform checks it; logs go to one place; errors return a safe message, never a stack trace.
SECURITY: default passwords changed; dependencies updated; CORS allows only the real front-end; rate limiting is on for login.
RELEASE: `dotnet test` passes locally; version tag set, e.g. 1.4.0; I am on call for this exercise and I know the rollback command.
```

> 💡 **Why this matters:** if one checklist item fails, the release stops. A checklist with 100 items will be skipped. One with 15 real items will be used.

## What can go wrong

- **No backup, or a backup that does not restore.** I test a restore every month.
- **Error pages leak details.** In production, I return a generic message and log the details server-side.

## When to use it

| Situation | My call |
|---|---|
| Small internal tool, no real users | Short checklist: config, secrets, health, rollback. |
| Public shop that takes payments | Full checklist, plus a tested backup and an on-call person. |
| A growing team | I automate the checks in the pipeline, so a failing check blocks the deploy. |
| Friday evening, I am alone | I do not deploy. I deploy on a working day, when I am fresh and I have time to fix a problem. |

## Try it

1. I copy the checklist into `launch-checklist.md` and mark each item pass or fail, honestly.
2. I mark each item pass or fail honestly, and I fix the failing ones — even one failing item stops the release.
3. I write a rollback plan: which tag, the exact command, who runs it, and which endpoint proves the rollback worked.
4. I do a fake deploy and a fake rollback, and `/health` must answer both times.

> 📌 **Remember:** no release without a green checklist. The person who runs it must actually check each item, and stop the release when one fails.

## Exit checklist

- [ ] The startup check fails fast on a missing setting in production.
- [ ] The developer exception page is off outside Development, and `/error` exists.
- [ ] No secret is in the code or in `appsettings.json`.
- [ ] A tested backup exists, and a rollback plan names a real tag and a real command.

---

← Previous: [Performance and Observability](05-performance-observability.md) | [Next: Appendix — Beyond the Roadmap →](../../06-Beyond-the-Roadmap/notes/01-signalr-realtime.md) | [↑ Level contents](../README.md)

Official docs: [ASP.NET Core error handling — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling)

Task: [task6.md](../tasks/task6.md) | Example: [06-production-checklist.cs](../examples/06-production-checklist.cs)
