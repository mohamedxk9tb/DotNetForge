// OrdersHub — the SignalR hub for live order status.
// The hub is a postman, not a database: it only moves messages.
// Two rules, both enforced here:
//   1. [Authorize] — no anonymous client can call any hub method.
//   2. Ownership — a client can only join the group of an order it owns.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SignalRDemo;

[Authorize]
public sealed class OrdersHub(IOrderStore store) : Hub
{
    public async Task JoinOrderGroup(string orderId)
    {
        // Context.UserIdentifier is the "sub" claim: my SubUserIdProvider
        // reads "sub" straight from the token, so this matches the order's
        // OwnerUserId. The default provider reads only NameIdentifier,
        // which this token never carries, so without the provider
        // UserIdentifier is always null. IsInRole below works the same
        // way, from the "role" claim, because validation sets
        // RoleClaimType = "role".
        var userId = Context.UserIdentifier
            ?? throw new HubException("Unknown user.");

        // I check ownership on the server. A client can call any hub method
        // with any Id, so I never trust the orderId it sends me.
        var order = store.Get(orderId);
        if (order is null)
            throw new HubException("Order was not found.");
        if (order.OwnerUserId != userId && Context.User?.IsInRole("Admin") is not true)
            throw new HubException("You do not own this order.");

        await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");
    }
}

// Sends order updates from normal code (an endpoint, a service) to one order group.
public sealed class OrderNotifier(IHubContext<OrdersHub> hub)
{
    public Task OrderShippedAsync(string orderId, string status)
        => hub.Clients.Group($"order-{orderId}")
            .SendAsync("OrderStatusChanged", new { orderId, status });
}
