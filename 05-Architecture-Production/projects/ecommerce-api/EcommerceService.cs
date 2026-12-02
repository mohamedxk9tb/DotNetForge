// EcommerceService — the Application layer in one small class.
// It owns the in-memory store, the validation, and the order rules.
// The API layer (Program.cs) only maps HTTP to this service.
// To swap to EF Core + SQL Server: replace this store with a
// repository that implements the same methods, and keep the API the same.

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace EcommerceApi;

public sealed record CreateProductRequest(string Name, string Category, decimal Price, int Stock);
public sealed record CreateOrderRequest(string CustomerName, List<CreateOrderItemRequest> Items);
public sealed record CreateOrderItemRequest(Guid ProductId, int Quantity);

public sealed class EcommerceService
{
    private readonly List<Product> _products = new();
    private readonly List<Order> _orders = new();
    private readonly ILogger<EcommerceService> _logger;
    private readonly object _lock = new();

    public EcommerceService(ILogger<EcommerceService> logger)
    {
        _logger = logger;

        // Seed data, so the API is useful on the first run.
        _products.Add(new Product { Name = "Keyboard", Category = "Accessories", Price = 50, Stock = 20 });
        _products.Add(new Product { Name = "Mouse", Category = "Accessories", Price = 25, Stock = 35 });
        _products.Add(new Product { Name = "Monitor", Category = "Displays", Price = 200, Stock = 8 });
    }

    public List<Product> GetProducts(int page, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, 50);
        var number = Math.Max(page, 1);
        lock (_lock)
        {
            return _products.Skip((number - 1) * size).Take(size).ToList();
        }
    }

    public Product? GetProduct(Guid id)
    {
        lock (_lock)
        {
            return _products.FirstOrDefault(p => p.Id == id);
        }
    }

    public Product CreateProduct(CreateProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Product name is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.Category))
            throw new ArgumentException("Category is required.", nameof(request));
        if (request.Price <= 0)
            throw new ArgumentException("Price must be positive.", nameof(request));
        if (request.Stock < 0)
            throw new ArgumentException("Stock cannot be negative.", nameof(request));

        var product = new Product
        {
            Name = request.Name,
            Category = request.Category,
            Price = request.Price,
            Stock = request.Stock
        };

        lock (_lock)
        {
            _products.Add(product);
        }

        _logger.LogInformation("Product created: {ProductId} {Name}", product.Id, product.Name);
        return product;
    }

    public Order CreateOrder(CreateOrderRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.CustomerName))
            throw new ArgumentException("Customer name is required.", nameof(request));
        if (request.Items is null || request.Items.Count == 0)
            throw new ArgumentException("Order must contain at least one item.", nameof(request));

        List<OrderLine> lines;
        lock (_lock)
        {
            // Phase 1: validate everything first. No stock changes here,
            // so a failing item can never leave a partial deduction behind.
            // I check each item (product exists, quantity is positive),
            // then I check the combined quantity per product, so the same
            // product listed twice in one order is judged on its total.
            var wanted = new Dictionary<Guid, int>();
            var products = new Dictionary<Guid, Product>();
            foreach (var item in request.Items)
            {
                var product = _products.FirstOrDefault(p => p.Id == item.ProductId)
                    ?? throw new KeyNotFoundException($"Product {item.ProductId} was not found.");
                if (item.Quantity <= 0)
                    throw new ArgumentException("Quantity must be positive.", nameof(request));
                wanted[item.ProductId] = wanted.TryGetValue(item.ProductId, out var total)
                    ? total + item.Quantity
                    : item.Quantity;
                products[item.ProductId] = product;
            }

            foreach (var (productId, quantity) in wanted)
            {
                var product = products[productId];
                if (product.Stock < quantity)
                    throw new InvalidOperationException($"Not enough stock for {product.Name}.");
            }

            // Phase 2: every check passed, so I deduct the stock once
            // and then build the order lines from the request, in order.
            foreach (var (productId, quantity) in wanted)
            {
                products[productId].Stock -= quantity;
            }

            lines = request.Items
                .Select(item =>
                {
                    var product = products[item.ProductId];
                    return new OrderLine(product.Id, product.Name, product.Price, item.Quantity);
                })
                .ToList();
        }

        var order = Order.Create(request.CustomerName, lines);
        lock (_lock)
        {
            _orders.Add(order);
        }

        _logger.LogInformation(
            "Order created: {OrderId} for {Customer} total {Total}",
            order.Id, order.CustomerName, order.Total);
        return order;
    }

    public Order? GetOrder(Guid id)
    {
        lock (_lock)
        {
            return _orders.FirstOrDefault(o => o.Id == id);
        }
    }

    public List<Order> ListOrders(int page, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, 50);
        var number = Math.Max(page, 1);
        lock (_lock)
        {
            return _orders.Skip((number - 1) * size).Take(size).ToList();
        }
    }
}
