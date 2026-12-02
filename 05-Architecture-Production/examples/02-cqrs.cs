// Example 02 — CQRS, hand-rolled
// No MediatR package. Commands change data. Queries only read data.
// Run with no extra packages: plain interfaces and small handlers.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record CreateOrderCommand(string CustomerName, List<OrderItem> Items);
public sealed record OrderItem(Guid ProductId, int Quantity);
public sealed record GetOrderByIdQuery(Guid OrderId);
public sealed record OrderDetailsDto(Guid Id, string CustomerName, decimal Total, int ItemCount, string Status);

public interface ICommandHandler<TCommand, TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct = default);
}

public interface IQueryHandler<TQuery, TResult>
{
    Task<TResult?> HandleAsync(TQuery query, CancellationToken ct = default);
}

// Write side: rules live here. Prices come from the server's price list,
// never from the client: a price in the command is input I do not trust.
public sealed class CreateOrderHandler(IReadOnlyDictionary<Guid, decimal> prices, List<OrderDetailsDto> store)
    : ICommandHandler<CreateOrderCommand, Guid>
{
    public Task<Guid> HandleAsync(CreateOrderCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.CustomerName))
            throw new ArgumentException("Customer name is required.");
        if (command.Items.Count == 0)
            throw new ArgumentException("An order needs at least one item.");

        var total = 0m;
        foreach (var item in command.Items)
        {
            if (item.Quantity <= 0)
                throw new ArgumentException("Quantity must be positive.");
            if (!prices.TryGetValue(item.ProductId, out var price) || price <= 0)
                throw new ArgumentException("Unknown product or bad price.");
            total += price * item.Quantity;
        }

        var id = Guid.NewGuid();
        store.Add(new OrderDetailsDto(id, command.CustomerName, total, command.Items.Count, "Created"));
        return Task.FromResult(id);
    }
}

// Read side: simple, fast, no rules, no side effects.
public sealed class GetOrderByIdHandler(List<OrderDetailsDto> store)
    : IQueryHandler<GetOrderByIdQuery, OrderDetailsDto>
{
    public Task<OrderDetailsDto?> HandleAsync(GetOrderByIdQuery query, CancellationToken ct = default)
    {
        return Task.FromResult(store.FirstOrDefault(o => o.Id == query.OrderId));
    }
}

public static class CqrsDemo
{
    public static async Task RunAsync()
    {
        var store = new List<OrderDetailsDto>();
        var keyboardId = Guid.NewGuid();
        var prices = new Dictionary<Guid, decimal> { [keyboardId] = 50 };
        var create = new CreateOrderHandler(prices, store);
        var get = new GetOrderByIdHandler(store);

        var id = await create.HandleAsync(new CreateOrderCommand(
            "Sara",
            new List<OrderItem> { new(keyboardId, 2) }));

        var order = await get.HandleAsync(new GetOrderByIdQuery(id));
        Console.WriteLine(order is null ? "Not found." : $"Order {order.Id} total {order.Total}");
    }
}
