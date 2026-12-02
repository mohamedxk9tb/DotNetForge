# Configuration and Logging

## The real problem

Your app runs on your laptop, on a test server, and in production. Each place needs a different database, a different API key, and a different log level. You hardcode the production key in the code. A teammate commits it to Git. Now the secret is public. At 2 a.m., production breaks and the logs say nothing useful. You cannot tell what happened, because the log level was wrong and the important event was never written.

The real problem is: how does the app know where it runs, and how do you see what it did without guessing?

## Options

**Option A: Hardcode values in code.** Fast to write. Dangerous. Secrets leak. Every environment needs a code change.

**Option B: Use `appsettings.json` plus environment variables.** ASP.NET Core reads `appsettings.json`, then `appsettings.{Environment}.json`, then environment variables. Later sources win. Secrets stay out of the code.

**Option C: Use the options pattern.** You bind a config section to a small class and inject it with `IOptions<T>`. The code reads typed settings, not raw strings. But a typo in the section name is still silent: `GetSection("Shop")` with a wrong name binds nothing, and every property quietly keeps its default — no error at compile time or at startup. The real startup protection is validation: `ValidateDataAnnotations()` plus `ValidateOnStart()` fail fast at startup when a bound value breaks a rule, for example `MaxItemsPerOrder` set to 0.

## Trade-offs

Raw `IConfiguration` is flexible. You can read any key anywhere. It is also easy to mistype a key and get `null` with no warning. The options pattern is safer and typed, but it needs a small class per section. Environment variables are great for secrets, but they are easy to forget on a new server. `appsettings.json` is easy to read, but it must never hold real secrets.

## My decision and why

Use `appsettings.json` for safe defaults, environment variables for secrets, and the options pattern for any setting the code reads. Log with levels: `Information` for normal events, `Warning` for strange but handled events, `Error` for failures, with the exception attached. Never log a password, a token, or a full credit card number. In production, log at `Warning` or `Information`, never `Debug`, or the logs will drown you.

## Code

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);

// Bind the "Shop" config section to ShopOptions, and validate it at startup.
// A mistyped section name still binds to the defaults silently, so the rules
// below are what fail fast: a bad value in config stops the app at startup
// instead of causing a strange bug at 2 a.m.
builder.Services.AddOptions<ShopOptions>()
    .Bind(builder.Configuration.GetSection("Shop"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

app.MapGet("/shop", (IOptions<ShopOptions> options, ILogger<Program> logger) =>
{
    var shop = options.Value;
    logger.LogInformation("Shop {ShopName} requested. Max items: {MaxItems}",
        shop.Name, shop.MaxItemsPerOrder);

    return Results.Ok(new { shop.Name, shop.MaxItemsPerOrder });
});

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
// Typed settings. Bound from the "Shop" section of appsettings.json.
// The rules are checked at startup by ValidateDataAnnotations().
public sealed class ShopOptions
{
    [Required]
    public string Name { get; set; } = "My Shop";

    [Range(1, 100)]
    public int MaxItemsPerOrder { get; set; } = 10;
}
```

With this `appsettings.json` section:

```json
{
  "Shop": {
    "Name": "My Shop",
    "MaxItemsPerOrder": 10
  }
}
```

## Line-by-line walkthrough

`ShopOptions` is a plain class with two properties and safe defaults. `AddOptions<ShopOptions>().Bind(...)` binds the `"Shop"` section to that class, `ValidateDataAnnotations()` checks the `[Required]` and `[Range]` rules on it, and `ValidateOnStart()` runs that check at startup instead of waiting for the first request that reads the settings. Without `ValidateOnStart`, a bad value would only fail when the endpoint first runs. Note the limit of this protection: validation catches a bad value, not a missing section — if the section name is mistyped and every property has a default, the app still starts on defaults. That is why I keep the section name in exactly one place and check the effective values in a startup log.

## What can go wrong in production

First, a secret ends up in `appsettings.json` and gets committed to Git. Second, the production server misses an environment variable, so a setting silently falls back to the default and the app behaves differently. Validation does not catch that case when every property has a default — a mistyped section name binds to defaults too — so I log the effective non-secret values at startup and compare them with what I expect. Third, logs are too loud: `Debug` in production fills the disk in hours. Fourth, logs are too quiet: errors are swallowed and nobody knows the app is failing. Fifth, someone logs a token or a password, and the logs become a security leak.

## How to debug it

Check the effective config first. Log the environment name at startup: `app.Environment.EnvironmentName`. If a setting looks wrong, check the order: `appsettings.json`, then the environment file, then environment variables. Print the value (never a secret) in a startup log. For logs, search by request ID or by time. If an error has no log, the log level is too high or the exception was caught and ignored.

## How I review this in a PR

I search the PR for hardcoded secrets and connection strings. I check that new settings use the options pattern, not magic strings, with `ValidateDataAnnotations()` and `ValidateOnStart()` turned on. I check that errors are logged with the exception, not just a message. I check that no log line includes a password, token, or personal data. I ask: if this fails in production, will the log tell us why?

## Common mistakes

- Committing secrets in `appsettings.json`.
- Reading config with magic strings like `config["Shop:Name"]` everywhere.
- Logging with string concatenation instead of structured placeholders.
- Logging secrets or personal data.
- Catching an exception and logging nothing.
- Running production with `Debug` log level.

**Key takeaway:** Config tells the app where it runs. Logs tell you what it did. Keep secrets out of code, type your settings with the options pattern, and log every failure with its exception.

---

← Previous: [Dependency Injection](03-dependency-injection.md) | [Next: Validation and Error Handling →](05-validation-error-handling.md) | [↑ Level contents](../README.md)
