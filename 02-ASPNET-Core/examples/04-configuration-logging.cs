// Example 04: Configuration and Logging
// This is a SNIPPET, not a full app. It shows the options pattern.
// Run it with: dotnet run (in a project created with "dotnet new web").
// Then call: curl http://localhost:5000/shop
// Add this section to appsettings.json to change the values:
//   "Shop": { "Name": "My Shop", "MaxItemsPerOrder": 10 }

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Bind the "Shop" section of appsettings.json to the ShopOptions class,
// and validate it at startup. A bad value in config stops the app at
// startup instead of causing a strange bug at 2am.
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

    // Structured logging: placeholders, not string concatenation.
    // Never log secrets this way.
    logger.LogInformation(
        "Shop {ShopName} requested. Max items per order: {MaxItems}",
        shop.Name, shop.MaxItemsPerOrder);

    return Results.Ok(new { shop.Name, shop.MaxItemsPerOrder });
});

app.MapGet("/shop/limits", (IOptions<ShopOptions> options) =>
{
    // A second endpoint reading the same typed settings.
    var shop = options.Value;
    return Results.Ok(new { MaxItems = shop.MaxItemsPerOrder });
});

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
// Typed settings. Name has no default on purpose: [Required] can only
// fire when there is nothing to fall back to.
// The rules are checked at startup by ValidateDataAnnotations().
public sealed class ShopOptions
{
    [Required]
    public required string Name { get; set; }

    [Range(1, 100)]
    public int MaxItemsPerOrder { get; set; } = 10;
}
