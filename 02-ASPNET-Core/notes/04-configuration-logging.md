# 04 — Configuration and Logging

## TL;DR

I keep safe defaults in `appsettings.json`, secrets in environment variables, and I read settings through the options pattern with validation at startup. I log with levels and placeholders, and I never log a secret.

## The problem I hit

My app ran on my laptop, on a test server, and in production. Each place needed a different database, a different API key, and a different log level. I hardcoded the production key in the code, then committed it to Git. Now the secret was public. At 2am, production broke and the logs said nothing useful. I could not tell what happened, because the log level was wrong and the important event was never written.

> 💡 **Why this matters:** config tells the app where it runs. Logs tell me what it did. If either one is wrong, I am guessing at 2am.

## How it works

```csharp
var builder = WebApplication.CreateBuilder(args);

// Bind the "Shop" config section to ShopOptions, and validate it at startup.
// A missing Name fails fast: it has no code default, so [Required] stops
// the app at startup. A bad value like 0 fails the [Range] rule the same way.
builder.Services.AddOptions<ShopOptions>()
    .Bind(builder.Configuration.GetSection("Shop"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

// Log the effective values once, at startup, so a silent default is visible.
app.Logger.LogInformation("Shop {ShopName}, max items per order: {MaxItemsPerOrder}",
    builder.Configuration["Shop:Name"], builder.Configuration["Shop:MaxItemsPerOrder"]);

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
// Name has no default on purpose: [Required] can only fire when there
// is nothing to fall back to.
public sealed class ShopOptions
{
    [Required]
    public required string Name { get; set; }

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

ASP.NET Core reads `appsettings.json`, then `appsettings.{Environment}.json`, then environment variables. Later sources win. To set one myself: on Linux or macOS I run `export Shop__Name="My Shop"` in the terminal; on Windows PowerShell I run `$env:Shop__Name="My Shop"`, and in cmd I run `set Shop__Name=My Shop`. The double underscore `__` stands for the `:` in a section name. I set it before I start the app — a change after startup is not picked up. `AddOptions<ShopOptions>().Bind(...)` binds the `"Shop"` section to that class, `ValidateDataAnnotations()` checks the `[Required]` and `[Range]` rules, and `ValidateOnStart()` runs that check at startup instead of waiting for the first request that reads the settings.

> ⚠️ **Watch out:** validation catches a bad value and a missing required value. But a property with a default, like `MaxItemsPerOrder`, still falls back to 10 when the section is mistyped, so I keep the section name in exactly one place and I log the effective non-secret values at startup.

## What can go wrong

A secret ends up in `appsettings.json` and gets committed to Git. The production server misses an environment variable, so a setting silently falls back to the default and the app behaves differently. Logs are too loud: `Debug` in production fills the disk in hours. Logs are too quiet: errors are swallowed and nobody knows the app is failing. Someone logs a token or a password, and the logs become a security leak.

> 📌 **Remember:** I log errors with the exception attached, and I never log a password, a token, or a full card number. In production I log at `Warning` or `Information`, never `Debug`.

## When to use it

| Case | What I use |
| --- | --- |
| A safe default the code can read | `appsettings.json` |
| A value that changes per environment | `appsettings.{Environment}.json` |
| A secret (key, connection string) | An environment variable or a secret store — never Git |
| A setting the code reads | The options pattern, with `ValidateDataAnnotations()` and `ValidateOnStart()` |
| A normal event / a strange event / a failure | `LogInformation` / `LogWarning` / `LogError` with the exception |

## Try it

1. Replace the contents of the template's `Program.cs` in a project from `dotnet new web` with the code above, add the JSON section, and run it.
2. Call `/shop`, then change `MaxItemsPerOrder` to `0` and restart — read the startup failure.
3. Change the name in the JSON file and prove the endpoint returns the new name with no C# change.

## Exit checklist

- [ ] No secret is in any `.json` file or in code.
- [ ] New settings use the options pattern, not magic strings like `config["Shop:Name"]`.
- [ ] Startup validation is on, and I log the effective non-secret values at startup.
- [ ] Every failure is logged with its exception, and no log line holds a secret.

---

← Previous: [Dependency Injection](03-dependency-injection.md) | [Next: Validation and Error Handling →](05-validation-error-handling.md) | [↑ Level contents](../README.md)

Task: [task4.md](../tasks/task4.md) | Example: [04-configuration-logging.cs](../examples/04-configuration-logging.cs)
