// Example 01 — Clean Architecture
// Layers: Domain (rules only), Application (use cases),
// Infrastructure (database), Api (web). Dependencies point inward.
// This file is a self-contained snippet. In a real solution, each
// namespace below would live in its own project.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Shop.Domain
{
    // Domain model: only business rules, no database or web code.
    public sealed class Order
    {
        public Guid Id { get; private set; } = Guid.NewGuid();
        public List<OrderLine> Lines { get; private set; } = new();
        public decimal Total => Lines.Sum(l => l.Price * l.Quantity);

        public void AddLine(string productName, decimal price, int quantity)
        {
            if (string.IsNullOrWhiteSpace(productName))
                throw new ArgumentException("Product name is required.", nameof(productName));
            if (price <= 0 || quantity <= 0)
                throw new ArgumentException("Price and quantity must be positive.");
            Lines.Add(new OrderLine(productName, price, quantity));
        }
    }

    public sealed record OrderLine(string ProductName, decimal Price, int Quantity);
}

namespace Shop.Application
{
    using Shop.Domain;

    // Port: the Application says what it needs, not how it is stored.
    public interface IOrderRepository
    {
        Task SaveAsync(Order order, CancellationToken ct = default);
        Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    }

    // Use case: build the order, then save it once.
    public sealed class CreateOrderHandler(IOrderRepository repository)
    {
        public async Task<Guid> HandleAsync(List<OrderLine> lines, CancellationToken ct = default)
        {
            var order = new Order();
            foreach (var line in lines)
                order.AddLine(line.ProductName, line.Price, line.Quantity);
            await repository.SaveAsync(order, ct);
            return order.Id;
        }
    }
}

namespace Shop.Infrastructure
{
    using Shop.Application;
    using Shop.Domain;

    // Adapter: the only place that knows how orders are stored.
    // Here it is in memory. Swap this class for a SQL version later.
    public sealed class InMemoryOrderRepository : IOrderRepository
    {
        private readonly List<Order> _orders = new();

        public Task SaveAsync(Order order, CancellationToken ct = default)
        {
            _orders.Add(order);
            return Task.CompletedTask;
        }

        public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return Task.FromResult(_orders.FirstOrDefault(o => o.Id == id));
        }
    }
}
