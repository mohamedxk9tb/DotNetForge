// Example 06 — Production Checklist
// A startup check that fails fast when production config is wrong.
// Call it in Program.cs before app.Run():
//   ProductionStartupCheck.Check(builder);
// Crashing at startup with a clear message beats failing at the
// first user request with a confusing error.

using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

public static class ProductionStartupCheck
{
    public static void Check(WebApplicationBuilder builder)
    {
        var env = builder.Environment;
        var config = builder.Configuration;

        // Local dev stays fast and simple. Only production is strict.
        if (!env.IsProduction())
        {
            return;
        }

        // One connection string name in the whole track: "ShopDb".
        var connection = config.GetConnectionString("ShopDb");
        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException(
                "Missing connection string 'ShopDb' in production.");
        }

        if (connection.Contains("localhost", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Production must not use a localhost database.");
        }

        var jwtKey = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Missing or too short Jwt:Key in production.");
        }
    }
}
