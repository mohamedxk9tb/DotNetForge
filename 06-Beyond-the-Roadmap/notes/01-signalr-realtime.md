# 01 — SignalR: Real-Time Messages

SignalR lets the server push messages to the browser the moment something happens, with no refresh.

## The real problem

A user places an order. The admin page should show it now, not after a refresh. A chat message should appear now. Polling the server every 2 seconds works, but it wastes requests and it is always late. With 1,000 users polling, the server does 500 useless requests per second. Real-time means the server talks first, when there is real news.

## Options

**Option A: Polling.** The client asks every few seconds. Simple, works everywhere, but slow and wasteful.

**Option B: Raw WebSockets.** Fast and full control, but you write the connection handling, the reconnect logic, and the fallback yourself. That is a lot of code for a small feature.

**Option C: SignalR.** ASP.NET Core's library on top of WebSockets. It handles connections, groups, reconnects, and fallback to long polling when WebSockets are blocked. You write a hub and call clients by name.

## Trade-offs

Use SignalR when the user must see a change now: chat, live order status, notifications, a live dashboard. Do not use it when a normal request is enough. A product list does not need real-time. A "submit and see the result" form does not need it either.

SignalR adds state: the server must remember who is connected. That makes scaling harder. One server is easy. Ten servers need a backplane, like Redis, so a message sent on server 1 reaches a client connected to server 7. That is real cost and real work.

## The senior decision and why

A senior picks SignalR for real-time features and polling for the rest. The rule is simple: push only what must be live. Everything else stays a normal request. A senior also plans for scale from day one: keep hub methods tiny, send small messages, and never store big data in the hub. The hub is a postman, not a database.

## Code

```csharp
using Microsoft.AspNetCore.SignalR;

public sealed class OrdersHub : Hub
{
    public async Task JoinOrderGroup(string orderId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");
    }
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

## Line-by-line walkthrough

- `OrdersHub : Hub` is the SignalR hub. Clients connect to it.
- `JoinOrderGroup` puts one connection into a group named after the order, so only that buyer gets the update.
- `AddSignalR()` registers SignalR. `MapHub<OrdersHub>("/hubs/orders")` sets the URL.
- `IHubContext<OrdersHub>` lets normal code, like a service, send messages without being inside the hub.
- `SendAsync("OrderShipped", orderId)` calls a client-side method named `OrderShipped`.

## What can go wrong in production

- **No backplane on many servers.** A client on server 2 never gets a message sent from server 1. Users see random missing updates.
- **Sending to everyone.** `Clients.All` on every small event floods 10,000 clients. Use groups.
- **Big messages.** Sending a full order with 50 lines on every status change is slow. Send the Id and the new status only.
- **Lost connection, lost message.** SignalR does not store messages. If the client is offline for 5 seconds, the update is gone. The client must reload the current state after reconnecting.
- **No auth on the hub.** Anyone can join any group and read other people's order updates. Check the user in `OnConnectedAsync` or in the group method.

## How to debug it

First, check the browser console: is the connection state `Connected` or `Disconnected`? If it never connects, check the hub URL and CORS. If it connects but no message arrives, check the group name on both sides: `order-42` and `order-42 ` are not the same. Add logging in the hub method and in the send call. If it works with one server but not with two, the backplane is missing or wrong.

## How a senior would review this in a PR

- Is the hub method tiny? Business rules belong in a service, not in the hub.
- Are messages sent to a group, not to everyone? `Clients.All` needs a strong reason.
- Is the message small? An Id and a status, not a full object graph.
- Is the hub protected? Can a user join another user's group?
- What happens on reconnect? Does the client reload the current state?
- Does the PR add SignalR where a normal request would do? Ask why it must be live.

## Common mistakes

1. **Putting business logic in the hub.** The hub only moves messages. Rules live in services.
2. **Using `Clients.All` by default.** It is the easiest call and the most expensive one.
3. **Trusting the client.** A client can call any hub method with any Id. Check ownership on the server.
4. **Forgetting the backplane.** It works on your machine with one server and breaks in production with three.
5. **No reconnect handling.** The client shows old data forever after a short network drop.

---

← Previous: [Production Checklist](../../05-Architecture-Production/notes/06-production-checklist.md) | [Next: gRPC Basics →](02-grpc-basics.md) | [↑ Appendix contents](../README.md)
