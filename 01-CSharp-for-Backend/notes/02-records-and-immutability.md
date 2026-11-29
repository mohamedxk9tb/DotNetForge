# 02 — Records and Immutability

## The real problem

An order is created with a total of 100. Later, a different part of the code changes that total to 0 by accident. The customer is charged nothing, the report is wrong, and nobody knows which method changed the value. The object was shared, and any code with a reference to it could change it at any time. This is a shared mutable state bug. In a backend service, many requests run at the same time. If two requests share and change the same object, the result depends on timing. That is a race. It may work in testing and fail in production.

## Options

Option 1: Use a normal class with public setters. Any code can change any property at any time. It is flexible, but it is also easy to break.

Option 2: Use a record with init-only properties. You set values when you create the object. After that, the object cannot change. To get a new value, you create a new object with `with`.

Option 3: Use a class with private setters and methods that return a new copy. This gives you control, but you must write all the copy code by hand.

## Trade-offs

Option 1 is fast to write. You gain freedom. You lose safety and clear ownership. Nobody knows who is allowed to change what, and when.

Option 2 costs a small change in thinking. You cannot just set a property. You gain safety. Data cannot change under you. Two requests can share the same record without a race. You also gain value equality for free: two records with the same values are equal.

Option 3 gives you the same safety as Option 2, but you write more code. More code means more places to make a mistake, and you must keep equality and copying correct by hand.

## The senior decision and why

Use Option 2 for data that moves through your system: orders, requests, results, and messages. Use a `record` with init-only properties. When a value must change, create a new record with `with`. You can see where a new version is created. You never wonder who changed the old one, because nobody can. Immutability removes a whole class of bugs from a service that handles many requests at once.

## Code

```csharp
// A record is immutable by default. Values are set once, at creation.
public sealed record Order(
    int Id,
    string CustomerName,
    decimal Total,
    string Status);

// A record with a computed value. It reads from the other properties.
public sealed record OrderSummary(int Id, decimal Total, bool IsPaid)
{
    public string Label => IsPaid ? $"Order {Id} is paid" : $"Order {Id} is waiting";
}

var order = new Order(1, "Sara", 100m, "Created");

// with creates a new record. The old one does not change.
var paidOrder = order with { Status = "Paid" };

Console.WriteLine(order.Status);      // Created
Console.WriteLine(paidOrder.Status);  // Paid

// Records compare by value, not by reference.
var sameOrder = new Order(1, "Sara", 100m, "Created");
Console.WriteLine(order == sameOrder); // True

var summary = new OrderSummary(1, 100m, true);
Console.WriteLine(summary.Label);
```

## Line-by-line walkthrough

`public sealed record Order(...)` defines a record. `sealed` means no other type can inherit from it. That keeps the design simple and safe.

The four properties in the parentheses are init-only. You set them in the constructor call, `new Order(1, "Sara", 100m, "Created")`, and then they are read-only.

`var paidOrder = order with { Status = "Paid" };` is the key line. It copies `order` and changes only `Status`. The original `order` still says `Created`. This is how you model a change without mutation.

`order == sameOrder` is `True` because records compare values. Two different objects with the same data are equal. With a normal class, this would be `False` unless you wrote equality code yourself.

`public string Label => IsPaid ? ...` is a computed property. It does not store a value. It builds a string from the current state each time you read it.

## What can go wrong in production

A record is only shallowly immutable. If a property holds a list, code can still change that list. A `List<string>` inside a record is not protected. Use `IReadOnlyList<string>` or copy the list when you create the record. Another risk is a large record that is copied often with `with`. That is usually fine, but in a hot loop with big objects it can cost memory. A third risk is using a record for something that truly changes all the time, like a live connection or a cache entry. That is a job for a class, not a record.

## How to debug it

If a value looks wrong, do not search for who changed it. With a record, nobody changed it. Search for where the wrong version was created. Log the record at creation and at each `with` step. Print the full record, not just one field. Since records print their values nicely with `ToString()`, a single log line often shows the whole story. If a list inside a record changed, check who holds a reference to that list. The fix is usually to copy the list at creation or expose it as read-only.

## How a senior would review this in a PR

A senior checks that the type fits the job. Is this data, or is it behavior with changing state? Data belongs in a record. A senior also checks for mutable collections inside a record. A `List<T>` property is a warning sign. They check that `with` is used instead of a cast or a hack to change a value. They also check that the record is `sealed` unless there is a real reason to inherit from it. Finally, they check that equality is used on purpose, not by accident.

## Common mistakes

1. Putting a mutable `List<T>` inside a record and thinking the record is fully safe.
2. Using a record for an object that must change in place, then fighting the compiler.
3. Forgetting `sealed` and letting other code inherit and break equality.
4. Creating a new record in a tight loop when a simple local variable would do.
5. Using `with` on a record that has a computed value that depends on a field you did not update.
6. Treating two records as equal when only some fields matter, and not defining that rule.
7. Mixing records and mutable classes for the same data in different layers, so the rules change halfway through the code.

---

← Previous: [Types and Nullable](01-types-and-nullable.md) | [Next: LINQ and Collections →](03-linq-collections.md) | [↑ Level contents](../README.md)
