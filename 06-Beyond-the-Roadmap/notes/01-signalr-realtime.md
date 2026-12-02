# 01 — SignalR: Real-Time Messages

**TL;DR:** SignalR lets my server push a message to the browser the moment something happens, with no refresh.
I push only what must be live. Everything else stays a normal request.

## The problem I hit

A user places an order. The admin page should show it now, not after a refresh. Polling the server every 2 seconds works, but it wastes requests and it is always late. With 1,000 users polling, my server does 500 useless requests per second.

> ⚠️ **Watch out:** SignalR does not store messages. If the client is offline for 5 seconds, the update is gone. My client must reload the current state after reconnecting.

## How it works

SignalR is ASP.NET Core's library on top of WebSockets. It handles connections, groups, reconnects, and fallback to long polling when WebSockets are blocked. I write a hub and call clients by name.

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

// Only a logged-in user may join a group, and only for their own order.
[Authorize]
public sealed class OrdersHub : Hub
{
    public async Task JoinOrderGroup(string orderId)
    {
        // I check ownership on the server. A client can call any hub method
        // with any Id, so I never trust the orderId it sends me.
        var userId = Context.UserIdentifier
            ?? throw new HubException("Unknown user.");
        if (!await OrderBelongsToUserAsync(orderId, userId))
            throw new HubException("You do not own this order.");

        await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");
    }

    // Demo-only lookup. In the real app I read this from my order store.
    private static Task<bool> OrderBelongsToUserAsync(string orderId, string userId)
        => Task.FromResult(true);
}

// In Program.cs:
builder.Services.AddSignalR();
app.MapHub<OrdersHub>("/hubs/orders");

// Send from anywhere (for example, an order service):
public sealed class OrderNotifier(IHubContext<OrdersHub> hub)
{
    public Task OrderShippedAsync(string orderId)
        => hub.Clients.Group($"order-{orderId}")
            .SendAsync("OrderShipped", orderId);
}
```

The client reconnects by itself and reloads the order state after it reconnects:

```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/orders")
    .withAutomaticReconnect() // retry on drop, with backoff, instead of staying dead
    .build();

connection.onreconnected(async () => {
    // SignalR never replays missed messages, so I fetch the fresh order state.
    await loadOrderStatus(orderId);
});

await connection.start();
await connection.invoke("JoinOrderGroup", orderId);
```

The walkthrough, in short:

- `OrdersHub : Hub` is the SignalR hub. Clients connect to it.
- `[Authorize]` on the hub means no anonymous client can call any hub method.
- `JoinOrderGroup` checks ownership first, then puts one connection into a group named after the order, so only that buyer gets the update.
- `AddSignalR()` registers SignalR. `MapHub<OrdersHub>("/hubs/orders")` sets the URL.
- `.withAutomaticReconnect()` retries the connection. `onreconnected` reloads the current state, because missed messages are lost.

> 💡 **Why this matters:** the hub is a postman, not a database. I keep hub methods tiny, I send small messages, and I never store big data in the hub.

## What can go wrong

- **No backplane on many servers.** A client on server 2 never gets a message sent from server 1. Users see random missing updates. Ten servers need a backplane, like Redis.
- **Sending to everyone.** `Clients.All` on every small event floods 10,000 clients. I use groups.
- **No auth on the hub.** Anyone can join any group and read other people's order updates. I check the user in the group method, and I add `[Authorize]`.

## When to use it

| Situation | My call |
|---|---|
| The user must see a change now: chat, live order status, notifications | SignalR. |
| A product list, or a "submit and see the result" form | A normal request. No SignalR. |
| One server, small feature | SignalR, no backplane yet. |
| Ten servers, live updates for all users | SignalR with a Redis backplane. |

## Try it

1. I add an `OrdersHub` with `[Authorize]` and an ownership check in `JoinOrderGroup`.
2. I register SignalR and map the hub at `/hubs/orders`.
3. I open two browser tabs on two different orders: shipping order A must not update the tab watching order B.
4. I stop the server for 5 seconds, start it again, and check that the page reloads the current order status after reconnecting.

> 📌 **Remember:** I never trust the client. A client can call any hub method with any Id. Ownership is checked on the server, every time.

## Exit checklist

- [ ] The hub has `[Authorize]` and the group method checks ownership.
- [ ] Messages go to a group, not to everyone.
- [ ] The message carries only the order Id and the new status.
- [ ] The client uses `.withAutomaticReconnect()` and reloads state in `onreconnected`.
- [ ] I have a plan for more than one server (backplane) or I know I do not need one yet.

---

← Previous: [Production Checklist](../../05-Architecture-Production/notes/06-production-checklist.md) | [Next: gRPC Basics →](02-grpc-basics.md) | [↑ Appendix contents](../README.md)

Official docs: [SignalR overview — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/signalr/introduction)
