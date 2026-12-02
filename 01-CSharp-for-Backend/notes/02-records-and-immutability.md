# 02 — Records and Immutability

## TL;DR

I model data that moves through my system as a `record` with init-only properties, and I change it with `with`. A status change creates a new version. The old version never changes.

## The problem I hit

I created an order with a total of 100. Later, another part of the code changed that total to 0 by accident. The customer was charged nothing, the report was wrong, and I had no idea which method changed the value. The object was shared, and any code with a reference to it could change it at any time. With many requests running at once, two requests can share and change the same object, and the result depends on timing. That is a race. It works in testing and fails in production.

> 💡 **Why this matters:** shared mutable state is a whole class of bugs, and I remove it by making data that cannot change after creation.

## How it works

```csharp
var order = new Order(1, "Sara", 100m, OrderStatus.Created);
var paidOrder = order with { Status = OrderStatus.Paid };

Console.WriteLine(order.Status);      // Created
Console.WriteLine(paidOrder.Status);  // Paid

var sameOrder = new Order(1, "Sara", 100m, OrderStatus.Created);
Console.WriteLine(order == sameOrder); // True

var summary = new OrderSummary(1, 100m, true);
Console.WriteLine(summary.Label);

// Status is an enum, not a string: a typo cannot become a new status,
// and a switch on it can be checked by the compiler (see note 06).
public enum OrderStatus
{
    Created,
    Paid,
    Shipped,
    Cancelled
}

// Positional properties are init-only: I set them at creation, then they
// are read-only. That is what "immutable" means for a record — it is not
// magic, and it is not the whole story (see Watch out below).
public sealed record Order(
    int Id,
    string CustomerName,
    decimal Total,
    OrderStatus Status);

public sealed record OrderSummary(int Id, decimal Total, bool IsPaid)
{
    public string Label => IsPaid ? $"Order {Id} is paid" : $"Order {Id} is waiting";
}
```

`with` copies the record and changes only `Status`. The original still says `Created`, so I can keep a history of every version. Records compare by value: two records with the same values are equal, while two normal classes with the same values are not equal unless I write equality code by hand.

> ⚠️ **Watch out:** a record is only shallowly immutable. If a property holds a `List<string>`, code can still change that list. I use `IReadOnlyList<string>` or copy the list at creation.

## What can go wrong

I keep `sealed` on my records because I prefer it: sealing keeps the design simple and keeps value equality predictable. An unsealed record still works, and its equality still works — sealing is my preference, not a condition for equality. A record is also the wrong tool for something that truly changes all the time, like a live connection or a cache entry. That is a job for a class. And if I copy a big record in a hot loop with `with`, I pay for a copy each time — usually fine, but I keep it in mind.

> 📌 **Remember:** when a value looks wrong, I do not search for who changed it. With a record, nobody changed it. I search for where the wrong version was created.

## When to use it

| Case | What I use |
| --- | --- |
| Data that moves through the system (orders, requests, results) | `record` with init-only properties |
| Data that must change in place (connection, cache entry) | `class` with clear ownership |
| A change I must trace later | `with`, and I keep the old version in a history list |
| A collection inside a record | `IReadOnlyList<T>`, or a copy at creation |

## Try it

1. Copy the code above into a new console project and run it.
2. Add a `List<Order>` history, add both versions (`order` and `paidOrder`), and print each status.
3. Put a `List<string>` property on a record, change the list after creation, and watch the "immutable" record change.

## Exit checklist

- [ ] Every status change uses `with`. No property is set after creation.
- [ ] The record is `sealed` unless I have a real reason to inherit from it.
- [ ] No mutable collection hides inside a record.
- [ ] `Status` is an enum, not a string, in the record and in every place that reads it.

---

← Previous: [Types and Nullable](01-types-and-nullable.md) | [Next: LINQ and Collections →](03-linq-collections.md) | [↑ Level contents](../README.md)

Task: [task2.md](../tasks/task2.md) | Example: [02-records-and-immutability.cs](../examples/02-records-and-immutability.cs)
