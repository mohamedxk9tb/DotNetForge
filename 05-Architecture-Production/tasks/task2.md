# Task 2 — CQRS: Split Reads from Writes

Related note: `notes/02-cqrs.md`

## Goal

Take one endpoint that both creates and lists orders, and split it into a Command side and a Query side, using hand-rolled handlers with no MediatR package. The read model should be shaped for the screen, and the write side should keep the rules.

## Steps

1. Read `notes/02-cqrs.md` and `examples/02-cqrs.cs`.
2. Create two small interfaces: `ICommandHandler<TCommand, TResult>` and `IQueryHandler<TQuery, TResult>`, each with one `HandleAsync` method.
3. Create a `CreateOrderCommand` record with the customer name and the order items, and a `CreateOrderHandler` that checks the rules: customer name is required, at least one item is required, price and quantity are positive.
4. Create a `GetOrderByIdQuery` record and a `GetOrderByIdHandler` that returns an `OrderDetailsDto` with Id, CustomerName, Total, ItemCount, and Status. The Query handler must not change any data.
5. Create a second Query for the dashboard: `ListOrdersQuery` that returns a short list of `OrderSummaryDto` objects (Id, CustomerName, Total, Status), with paging: page number and page size, max 50 per page.
6. Wire the handlers in a small console app or a minimal API: `POST /orders` uses the Command handler, `GET /orders/{id}` and `GET /orders` use the Query handlers.
7. Write tests: a valid Command returns a new Id; a Command with no items throws; a Query for a missing Id returns null; the list Query returns at most the page size.
8. Try to break the split on purpose: add a "mark as viewed" update inside a Query handler, run the tests, and see why it is wrong. Then remove it.

## Acceptance criteria

- [ ] No MediatR or other CQRS package is used. Handlers are plain classes.
- [ ] No Query handler changes data. Search for `Add`, `Save`, or `Update` inside Query handlers: there should be none.
- [ ] No Command handler returns a big read model. It returns the Id, or a small result.
- [ ] The list endpoint has paging with a max page size of 50.
- [ ] All four tests pass.
- [ ] The read DTOs contain only the fields the screen needs.

## Senior review checklist

- [ ] Does any Query write data? Reject it.
- [ ] Does the Command return more than the client needs? Ask for a smaller result.
- [ ] Are the names clear? `CreateOrderCommand` and `GetOrderByIdQuery` say what they do.
- [ ] Is the read model a copy of the database table, or shaped for the screen?
- [ ] Did you add a separate read database? If yes, show the load numbers that forced it. If not, good.
- [ ] Can a dashboard change break order creation? If the handlers are separate, it cannot.
