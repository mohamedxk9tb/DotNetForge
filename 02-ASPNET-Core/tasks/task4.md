# Task 4 — Config in Three Environments

**Note:** 04 — Configuration and Logging

## Goal

Make one app read different settings in development and production, without changing code and without committing any secret.

## Steps

1. Create a new folder `task4` and run `dotnet new web -n Task4Api` inside it.
2. Create a `ShopOptions` class with `Name` (string, `[Required]`), `MaxItemsPerOrder` (int, `[Range(1, 100)]`), and `ApiKey` (string, default `""`). Bind it to a `"Shop"` section with `builder.Services.AddOptions<ShopOptions>().Bind(builder.Configuration.GetSection("Shop")).ValidateDataAnnotations().ValidateOnStart()` — the same validated pattern from note 04, so a bad value fails at startup instead of silently. The API key lives in the options class like any other setting — I do not read it with a magic string.
3. In `appsettings.json`, set `Shop.Name` to `"Dev Shop"` and `MaxItemsPerOrder` to `5`.
4. Create `appsettings.Production.json` with `Shop.Name` set to `"Real Shop"` and `MaxItemsPerOrder` set to `20`.
5. Add `GET /shop` that returns the settings and logs them with `LogInformation` using placeholders, not string concatenation.
6. Run the app normally (development). Call `GET /shop`. Write down the values.
7. Run it again with `ASPNETCORE_ENVIRONMENT=Production dotnet run`. Call `GET /shop`. Write down the values. They must be different.
8. Add a fake secret: set an environment variable `Shop__ApiKey` and read it through the options object (`options.Value.ApiKey`). Log only whether the key is set, never its value. Reading it with `IConfiguration["Shop:ApiKey"]` would work, but it is a magic string that skips the options pattern — the checklist in this task asks for the options pattern, so I use the options pattern for the key too.

## Acceptance Criteria

- [ ] `GET /shop` returns different values in development and production.
- [ ] No secret is written in any `.json` file or in code.
- [ ] The log line uses placeholders, not `"Shop " + name`.
- [ ] The API key value never appears in a log or a response.
- [ ] You can explain why `appsettings.Production.json` wins over `appsettings.json`.

## My Review Checklist

- [ ] Is any secret in Git? Search the files for the key value.
- [ ] Are settings read through the options pattern, including the API key — not magic strings like `IConfiguration["Shop:ApiKey"]` anywhere?
- [ ] Does the log line include enough data to debug, and no secret?
- [ ] If the production server forgets an environment variable, what value does the app use? Is that safe?
