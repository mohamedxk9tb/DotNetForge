// Ecommerce API — capstone for Level 5.
// Minimal API with clean layers in one project:
//   Models:    Product.cs, Order.cs
//   Services:  EcommerceService.cs (validation, rules, in-memory store)
//   Api:       this file (HTTP only, no business rules)
// Run: dotnet run
// Then: curl http://localhost:5000/health

using System;
using System.Diagnostics;
using EcommerceApi;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// Fail fast in production when required config is missing.
if (builder.Environment.IsProduction())
{
    var connection = builder.Configuration.GetConnectionString("Default");
    if (string.IsNullOrWhiteSpace(connection))
    {
        throw new InvalidOperationException("Missing connection string 'Default' in production.");
    }
}

builder.Services.AddSingleton<EcommerceService>();

var app = builder.Build();

// One timing log line per request, even when it fails.
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    try
    {
        await next(context);
    }
    finally
    {
        stopwatch.Stop();
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogInformation(
            "Request {Method} {Path} finished in {ElapsedMs}ms with status {StatusCode}",
            context.Request.Method, context.Request.Path,
            stopwatch.ElapsedMilliseconds, context.Response.StatusCode);
    }
});

// Safe error page in production: never leak a stack trace to the client.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(exception, "Unhandled error on {Path}", context.Request.Path);
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { error = "Something went wrong. Please try again." });
        });
    });
    app.UseHsts();
}

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    environment = app.Environment.EnvironmentName,
    time = DateTimeOffset.UtcNow
}));

app.MapGet("/products", (EcommerceService service, int page = 1, int pageSize = 20) =>
    Results.Ok(service.GetProducts(page, pageSize)));

app.MapGet("/products/{id:guid}", (EcommerceService service, Guid id) =>
    service.GetProduct(id) is { } product ? Results.Ok(product) : Results.NotFound());

app.MapPost("/products", (EcommerceService service, CreateProductRequest request) =>
{
    try
    {
        var product = service.CreateProduct(request);
        return Results.Created($"/products/{product.Id}", product);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/orders", (EcommerceService service, CreateOrderRequest request) =>
{
    try
    {
        var order = service.CreateOrder(request);
        return Results.Created($"/orders/{order.Id}", order);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapGet("/orders", (EcommerceService service, int page = 1, int pageSize = 20) =>
    Results.Ok(service.ListOrders(page, pageSize)));

app.MapGet("/orders/{id:guid}", (EcommerceService service, Guid id) =>
    service.GetOrder(id) is { } order ? Results.Ok(order) : Results.NotFound());

app.Run();

// This class makes Program testable from a test project.
public partial class Program
{
}
