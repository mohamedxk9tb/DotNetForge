# 01 — SignalR: Real-Time Messages

## TL;DR

SignalR lets my server push a message to the browser the moment something happens, with no refresh.
I push only what must be live; the rest stays a normal request.

## The problem I hit

A user places an order. The admin page should show it now, not after a refresh. Polling every 2 seconds works, but wastes requests and is always late. With 1,000 users polling, my server does 500 useless requests per second.

> ⚠️ **Watch out:** SignalR does not store messages: a client offline for 5 seconds loses the update. My client must reload current state after reconnecting.

## How it works

SignalR is ASP.NET Core's WebSockets library: it handles connections, groups, reconnects, and long-polling fallback when WebSockets are blocked. I write a hub and call clients by name.

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

// Only a logged-in user may join a group, and only for their own order.
[Authorize]
public sealed class OrdersHub(IOrderStore store) : Hub
{
    public async Task JoinOrderGroup(string orderId)
    {
        // I check ownership on the server. A client can call any hub method
        // with any Id, so I never trust the orderId it sends me.
        // Context.UserIdentifier is the "sub" claim: my token carries the
        // user id as "sub", and my provider in Program.cs reads "sub".
        var userId = Context.UserIdentifier
            ?? throw new HubException("Unknown user.");
        if (!await OrderBelongsToUserAsync(orderId, userId))
            throw new HubException("You do not own this order.");

        await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");
    }

    // The real check, copied from the demo project (OrdersHub.cs):
    // I look the order up in the store, then I check the owner.
    // An admin may join any order's group.
    private Task<bool> OrderBelongsToUserAsync(string orderId, string userId)
    {
        var order = store.Get(orderId);
        if (order is null)
            throw new HubException("Order was not found.");
        if (order.OwnerUserId != userId && !Context.User.IsInRole("Admin"))
            throw new HubException("You do not own this order.");
        return Task.FromResult(true);
    }
}

// In Program.cs:
builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, SubUserIdProvider>();
app.MapHub<OrdersHub>("/hubs/orders");

// SignalR's own provider reads only the NameIdentifier claim, which my
// tokens never carry. Mine reads "sub" instead, so Context.UserIdentifier
// is the user id from the token.
public sealed class SubUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
        => connection.User?.FindFirstValue("sub");
}

// Send from anywhere (for example, an order service):
public sealed class OrderNotifier(IHubContext<OrdersHub> hub)
{
    public Task OrderShippedAsync(string orderId, string status)
        => hub.Clients.Group($"order-{orderId}")
            .SendAsync("OrderStatusChanged", new { orderId, status });
}
```

```mermaid
sequenceDiagram
    participant C as Client
    participant H as OrdersHub
    participant N as OrderNotifier
    C->>H: JoinOrderGroup(order-42)
    H->>H: Check ownership (sub claim)
    H-->>C: Joined group order-42
    N->>H: OrderShipped(order-42)
    H->>C: OrderStatusChanged (group only)
    Note over C: Reconnect: reload state, missed messages are lost
```

Read the diagram: the client joins the group only after the hub checks ownership, and the notifier sends `OrderStatusChanged` to that group alone. Remember to reload state after a reconnect — missed messages are lost.

The client reconnects and reloads the order state. The `signalR` object below comes from the SignalR JavaScript library — I load it from a CDN, or install it with `npm i @microsoft/signalr` and bundle it:

```html
<script src="https://cdnjs.cloudflare.com/ajax/libs/microsoft-signalr/8.0.7/signalr.min.js"></script>
```

```javascript
// token is the JWT from POST /auth/login — the demo page keeps it after login.
// Without it the hub answers 401, because it has [Authorize]. A browser
// cannot set an Authorization header on a WebSocket, so the token travels
// in the query string instead (the server reads it in OnMessageReceived).
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/orders", { accessTokenFactory: () => token })
    .withAutomaticReconnect() // retry on drop, with backoff, instead of staying dead
    .build();

// loadOrderStatus fetches the current order from my API — it is a plain
// GET, not SignalR. SignalR never replays missed messages, so I fetch
// the fresh state after every reconnect.
async function loadOrderStatus(orderId) {
    const response = await fetch(`/orders/${orderId}`);
    const order = await response.json();
    document.getElementById("order-status").textContent = order.status;
}

connection.on("OrderStatusChanged", (update) => {
    document.getElementById("order-status").textContent = update.status;
});

connection.onreconnected(async () => {
    // SignalR never replays missed messages, so I fetch the fresh order state.
    await loadOrderStatus(orderId);
});

await connection.start();
await connection.invoke("JoinOrderGroup", orderId);
```

The walkthrough:

- `OrdersHub : Hub` is the SignalR hub. Clients connect to it.
- `[Authorize]` on the hub means no anonymous client can call a hub method.
- `JoinOrderGroup` checks ownership, then puts one connection into a group named after the order, so only that buyer gets it. The check reads the order from `IOrderStore` (order-1 is alice's, order-2 is bob's), and an admin may join any order's group.
- `Context.UserIdentifier` is `sub`: my provider reads it, so it matches the order owner id.
- The connection sends the token with `accessTokenFactory`: the hub has `[Authorize]`, and a snippet without it gets 401.
- `AddSignalR()` registers SignalR. `MapHub<OrdersHub>("/hubs/orders")` sets the URL.
- `.withAutomaticReconnect()` retries the connection. `onreconnected` reloads the state — missed messages are lost.

A backplane is the shared channel between my servers: server 1 writes a message to Redis, and every other server reads it and forwards it to its own clients. Without one, a client on server 2 never gets server 1's message. One package and one line adds it:

```csharp
// dotnet add package Microsoft.AspNetCore.SignalR.StackExchangeRedis
builder.Services.AddSignalR()
    .AddStackExchangeRedisBackplane(options =>
    {
        options.Configuration.EndPoints.Add("localhost", 6379);
    });
```

> 💡 **Why this matters:** the hub is a postman, not a database: I keep hub methods tiny, send small messages, and never store big data there.

## What can go wrong

- **No backplane on many servers.** A client on server 2 never gets server 1's messages. Users see missing updates. Ten servers need a backplane, like Redis.
- **Sending to everyone.** `Clients.All` on every small event floods 10,000 clients. I use groups.
- **No auth on the hub.** Anyone can join any group and read other people's orders. I check the user in the group method and add `[Authorize]`.
- **One ship must win.** This in-memory store is single-process, so the check and the change must be atomic: `TrySetStatus` ships only a Created order.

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
3. I open two browser tabs as two different users: user B calls `JoinOrderGroup` for user A's order and gets a `HubException` — the cross-user test. The same user in two tabs is not enough: it cannot catch a check that always passes.
4. I open two browser tabs on two different orders: shipping order A must not update the tab watching order B.
5. I stop the server for 5 seconds, start it again, and check the page reloads the order status after reconnecting.

> 📌 **Remember:** I never trust the client. A client can call any hub method with any Id. Ownership is checked on the server every time.

## Exit checklist

- [ ] The hub has `[Authorize]` and the group method checks ownership.
- [ ] Messages go to a group, not to everyone.
- [ ] The message carries only the order Id and the new status.
- [ ] The client uses `.withAutomaticReconnect()` and reloads state in `onreconnected`.
- [ ] I have a plan for more than one server (backplane) or I know I do not need one.

---

← Previous: [Production Checklist](../../05-Architecture-Production/notes/06-production-checklist.md) | [Next: gRPC Basics →](02-grpc-basics.md) | [↑ Appendix contents](../README.md)

Official docs: [SignalR overview — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/signalr/introduction)

Task: [task1.md](../tasks/task1.md)
