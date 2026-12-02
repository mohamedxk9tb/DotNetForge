# 06 — Pattern Matching

## TL;DR

I replace long if-else chains with a switch expression on an enum. With no `_` arm, the compiler errors (CS8509) when I add a status and forget an arm — the build fails until I add it. Specific arms come before general ones.

## The problem I hit

I checked the status of an order with a long chain of `if` and `else if`: if the status is `Paid`, do this; if it is `Shipped`, do that; if it is `Cancelled`, do something else. Then the business added `Refunded`. Nobody updated the chain. The new status fell through to the default case and got treated as `Created`. A refunded order shipped again.

> 💡 **Why this matters:** when the rules live in one table, I read all of them at once — and the compiler tells me when the table is missing a row.

## How it works

```csharp
var orders = new[]
{
    new Order(1, 800m, OrderStatus.Paid, true),
    new Order(2, 50m, OrderStatus.Cancelled, false),
    new Order(3, 0m, OrderStatus.Created, false),
};

foreach (var order in orders)
{
    Console.WriteLine(Describe(order));
}

Console.WriteLine(CheckValue(10));
Console.WriteLine(CheckValue("Hi"));
Console.WriteLine(CheckValue(null));
Console.WriteLine(CheckValue(2.5));

static string Describe(Order order) => order switch
{
    // Property pattern: match on the properties of the object.
    { Status: OrderStatus.Cancelled } => $"Order {order.Id} was cancelled.",
    { Status: OrderStatus.Paid, Total: > 500 } => $"Order {order.Id} is a large paid order.",
    { Status: OrderStatus.Paid } => $"Order {order.Id} is paid.",
    { Status: OrderStatus.Shipped } => $"Order {order.Id} is on its way.",
    { Status: OrderStatus.Created, IsPaid: false, Total: 0 } => $"Order {order.Id} is free and unpaid.",
    { Status: OrderStatus.Created } => $"Order {order.Id} is created and waiting for payment."
    // No _ arm here. Every OrderStatus value has an arm, so the switch is
    // exhaustive and the compiler warns me if I add a status and forget an arm.
};

static string CheckValue(object? value) => value switch
{
    // Type pattern: match on the type, then use the value.
    int n when n < 0 => "Negative number",
    int n => $"Number {n}",
    string s when s.Length == 0 => "Empty text",
    string s => $"Text: {s}",
    null => "No value",
    _ => "Unknown type"
};

public enum OrderStatus
{
    Created,
    Paid,
    Shipped,
    Cancelled
}

public sealed record Order(int Id, decimal Total, OrderStatus Status, bool IsPaid);
```

`{ Status: OrderStatus.Paid, Total: > 500 }` combines two checks, and `> 500` is a relational pattern. Order matters: this arm must come before the plain `Paid` arm, or it will never run. The compiler can prove a switch expression covers every value only when the type has a fixed list of values, like an enum. For a string or an `object` it cannot prove that, so a `_` arm is required — and a switch statement never gets this check at all, only a switch expression does. In `CheckValue` the `_` arm stays, because the input is `object` and any type can arrive.

> ⚠️ **Watch out:** if I add a `_` arm to the enum switch to silence the compiler, the new status gets the wrong behavior instead of an error, and the exhaustiveness check is gone.

## What can go wrong

A general arm placed before a specific arm hides the specific one. The code compiles and runs, but the specific case never happens. I match on a string from outside, like a database value: a typo will not match, and no compiler check can catch it, because a string has no fixed list of values.

> 📌 **Remember:** specific before general, and no `_` arm on an enum switch. The compiler is my checklist for new states.

## When to use it

| Case | What I use |
| --- | --- |
| A decision that depends on state, type, or shape | A switch expression that returns a value |
| A status with a fixed list of values | An enum, never a string |
| An input that can be any type (`object`) | Type patterns, with a `_` arm at the end |
| A rule with two or three cases | A switch expression — an if-else chain is fine too |
| A pattern nobody can read in one pass | I split the switch |

## Try it

1. Copy the code above into a new console project and run it.
2. Add `Refunded` to the enum and read the CS8509 error at the switch — the build fails until I add an arm for it.
3. Move the plain `Paid` arm above the large-paid arm and watch the large order get the wrong message.

## Exit checklist

- [ ] Arms run from specific to general.
- [ ] The enum switch has no `_` arm hiding a new case.
- [ ] Every enum value has an arm, and a test covers each one.
- [ ] Each arm is short and returns a value, not a block of logic.

---

← Previous: [Exceptions](05-exceptions.md) | [Next: Minimal API vs Controller →](../../02-ASPNET-Core/notes/01-minimal-api-vs-controller.md) | [↑ Level contents](../README.md)

Task: [task6.md](../tasks/task6.md) | Example: [06-pattern-matching.cs](../examples/06-pattern-matching.cs)
