# Task 1 — SignalR: Live Order Status

Related note: [notes/01-signalr-realtime.md](../notes/01-signalr-realtime.md)

## Goal

Add live order status to a small shop API with SignalR. When an order ships, the buyer's page updates at once, with no refresh. By the end, only the buyer of that order gets the update, and a reconnected client reloads the current status.

## Steps

1. Read `notes/01-signalr-realtime.md`.
2. Create a new minimal API project, or add SignalR to an existing shop API.
3. Add an `OrdersHub` with a `JoinOrderGroup` method that puts a connection into a group named after the order Id.
4. Register SignalR in `Program.cs` with `AddSignalR()` and map the hub at `/hubs/orders`.
5. Add an `OrderNotifier` service that uses `IHubContext<OrdersHub>` to send an `OrderStatusChanged` message (with the order Id and the new status) to one order group.
6. Add an endpoint that marks an order as shipped and calls the notifier. The endpoint must check that the caller owns the order, or is an admin.
7. Add a tiny HTML test page that connects to the hub, joins an order group, and shows the message when it arrives.
8. Test it with two browser tabs on two different orders: shipping order A must not update the tab watching order B.
9. Test a reconnect: stop the server for 5 seconds, start it again, and check that the page reloads the current order status after reconnecting.

## Acceptance criteria

- [ ] The hub is mapped and a client can connect to `/hubs/orders`.
- [ ] Shipping an order sends `OrderStatusChanged` to that order's group only.
- [ ] A tab watching order B sees nothing when order A ships.
- [ ] The hub method checks that the caller may watch that order.
- [ ] The message carries only the order Id and the new status, not the full order.
- [ ] After a reconnect, the page shows the current status, not stale data.
- [ ] `dotnet build` succeeds.

## My review checklist

- [ ] Is the hub thin? Business rules belong in a service, not in the hub.
- [ ] Are messages sent to a group, not to everyone?
- [ ] Can a user join another user's group? If yes, the auth check is missing.
- [ ] What happens when the client is offline during the update? Does it reload the state?
- [ ] Is there a plan for more than one server? What breaks without a backplane?
- [ ] Did you add SignalR where a normal request would do? Why must this be live?
