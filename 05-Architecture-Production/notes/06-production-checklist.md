# 06 — Production Checklist

Production Checklist: what to check before real users touch your API.

## The real problem

You finish the API. It works on your laptop. You deploy on Friday evening. On Saturday, users cannot log in, orders fail, and the logs are empty. Errors leak the connection string, because the developer exception page is still on. The admin password is `admin123`, in the code. You try to roll back, but there is no version tag. You try to restore the database, but there is no backup; the last one was never tested. A checklist is boring, but it is the difference between a bad weekend and a quiet launch. A senior runs it before every release.

## Options

**Option A: Deploy and hope.** No checklist, no backup test, no monitoring. Fast to ship. The first real failure is a crisis, with users watching.

**Option B: A short pre-launch checklist, run by hand.** Config, secrets, backups, health check, logs, error pages, and rollback plan. One person runs it before each release. Cheap, and it catches most disasters.

**Option C: Automated checks in the pipeline.** CI runs the tests, checks for secrets, scans the Docker image, and blocks the deploy if a check fails. Best for a growing team, but it takes time to build. Start with Option B, then automate item by item.

## Trade-offs

A checklist costs time before every release. A long one slows the team down; a short one that misses the important items gives false confidence. A checklist with 100 items will be skipped. One with 15 real items will be used. YAGNI applies: a small internal tool does not need the same checklist as a public shop that takes payments. Match it to the risk. Even then, keep secrets out of the code. That rule is never optional.

## The senior decision and why

A senior starts with Option B, then automates items into Option C. The most expensive failures are boring and preventable: a missing backup, a secret in the code, no health check, no rollback plan. No release without a green checklist. If an item fails, the release stops.

## Code

A small startup check that fails fast when production config is wrong. Put this in `Program.cs` before `app.Run()`.

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

public static class ProductionStartupCheck
{
    public static void Check(WebApplicationBuilder builder)
    {
        var env = builder.Environment;
        var config = builder.Configuration;
        if (!env.IsProduction())
            return;
        var connection = config.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Missing connection string 'Default' in production.");
        if (connection.Contains("localhost", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Production must not use a localhost database.");
        var jwtKey = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
            throw new InvalidOperationException("Missing or too short Jwt:Key in production.");
    }
}
```

In `Program.cs`: call `ProductionStartupCheck.Check(builder);`, then use `UseExceptionHandler("/error")` and `UseHsts()` outside Development, and add a `/health` endpoint.

Checklist:

```text
CONFIG: no secrets in code or image; connection string from env vars; HTTPS only, HSTS on; dev exception page OFF.
DATA: backup exists and a restore was tested this month; migrations run on deploy; connection string points to production.
RELIABILITY: /health exists and the platform checks it; logs go to one place; errors return a safe message, never a stack trace.
SECURITY: default passwords changed; dependencies updated; CORS allows only the real front-end; rate limiting is on for login.
RELEASE: tests pass on CI; version tag set, e.g. 1.4.0; someone is on call and knows the rollback.
```

## Line-by-line walkthrough

- `ProductionStartupCheck.Check` runs at startup. Crashing at startup with a clear message beats failing at the first user request.
- `env.IsProduction()` means the checks only run in production. Local dev stays simple.
- The connection string check stops a deploy with no database config.
- The `localhost` check catches a dev connection string shipped to production.
- The JWT key check stops a weak or missing signing key.
- `UseExceptionHandler("/error")` returns a safe error page, and `UseHsts()` forces HTTPS.
- The checklist is grouped: Config, Data, Reliability, Security, Release.
- Each item is a yes-or-no check.

## What can go wrong in production

- **Secrets leak.** A key committed to Git is in the history forever. Rotate it at once.
- **No backup, or a backup that does not restore.** A backup that was never tested is not a backup. Test a restore every month.
- **Error pages leak details.** In production, return a generic message and log the details server-side.
- **No rollback plan.** Decide the rollback before the deploy: which tag, which command, who runs it.
- **Migrations run by hand.** Run migrations from the deploy pipeline, in order, every time.
- **Nobody watches the logs.** Users report the bug first. Set up an alert.

## How to debug it

When a deploy fails, check the startup logs first. When the app works locally but not in production, list the differences: environment variables, connection string, HTTPS, file paths, ports. The bug is almost always in a difference, not in the code. When an error page shows a stack trace, check `ASPNETCORE_ENVIRONMENT`: if it says `Development` on the server, the config is wrong. Keep a runbook with the rollback command and restore steps.

## How a senior would review this in a PR

- Does the PR add a secret to the code or `appsettings.json`? Reject it. Secrets go to environment variables or a secret manager.
- Does the PR change the database? Is there a migration that runs on deploy? A manual step is a smell.
- Does the PR add an endpoint without a health or log check? Ask how we will know it is broken.
- Does the PR change an error message to include internal details? Ask for a safe message and a server-side log.
- Is the version bumped? Without a tag, you cannot roll back cleanly.
- Is the checklist updated for new dependencies, like a payment provider?
- Would you deploy this on a Friday evening? If no, ask what is missing.

## Common mistakes

1. **Shipping dev config to production.** Use environment-specific config and a startup check.
2. **No tested backup.** Restore one. Time it. Write down the steps.
3. **Deploying on Friday with no one on call.** Deploy when the team is available, or do not deploy.
4. **Using `latest` as the version.** You cannot roll back to a version you cannot name. Tag every release.
5. **Treating the checklist as paperwork.** The person who runs it must actually check each item, and stop the release when one fails.

---

← Previous: [Performance and Observability](05-performance-observability.md) | [Next: Appendix — Beyond the Roadmap →](../../06-Beyond-the-Roadmap/notes/01-signalr-realtime.md) | [↑ Level contents](../README.md)
