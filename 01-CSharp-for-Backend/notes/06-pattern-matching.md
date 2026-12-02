# 06 — Pattern Matching

## The real problem

Your code checks the status of an order. It is a long chain of `if` and `else if`: if the status is "Paid", do this; if it is "Shipped", do that; if it is "Cancelled", do something else. Then a new status is added: "Refunded". Nobody updates the chain. The new status falls through to the default case and gets treated as "Created". A refunded order ships again. A missed case is not a compile error. It is a production bug that waits for the new state to appear.

## Options

Option 1: Keep the if-else chain. It is familiar and works for two or three cases. It gets worse with every new case.

Option 2: Use a `switch` statement with a case for each status. It is cleaner than if-else, but it still needs a default case and it is easy to forget a new value.

Option 3: Use pattern matching with a switch expression on an enum. You match on the type, the value, and the properties of an object in one place. If the status is an enum and the switch expression has no catch-all `_` arm, the compiler warns you (CS8509) when a case is missing. That exhaustiveness check only works on an enum in a switch expression — not on a string, and not in a switch statement.

## Trade-offs

Option 1 costs nothing to learn. You lose safety. The compiler cannot tell you that you forgot a case, and the chain hides the rules inside nested conditions.

Option 2 is more readable than Option 1. You gain a clear list of cases. You still lose safety, because a missing case falls to default without a warning.

Option 3 costs a little learning: switch expressions, property patterns, and relational patterns. You gain safety and clarity. The code reads as a table of rules. The safety depends on the enum: the compiler can only check the cases it can list, so a string status gives you no warning at all.

## My decision and why

Use Option 3 for decisions that depend on state, type, or shape. Use a switch expression that returns a value, and model the status as an enum, not a string. Keep each case short. Put the rules in one place so a reader can see all of them at once. When the business adds a new status to the enum, the compiler should point at the switch and say "you missed this" — but only if the switch has no `_` arm hiding the new value.

## Code

```csharp
public enum OrderStatus
{
    Created,
    Paid,
    Shipped,
    Cancelled
}

public sealed record Order(int Id, decimal Total, OrderStatus Status, bool IsPaid);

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

static string CheckValue(object value) => value switch
{
    // Type pattern: match on the type, then use the value.
    int n when n < 0 => "Negative number",
    int n => $"Number {n}",
    string s when s.Length == 0 => "Empty text",
    string s => $"Text: {s}",
    null => "No value",
    _ => "Unknown type"
};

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
```

## Line-by-line walkthrough

`static string Describe(Order order) => order switch { ... };` is a switch expression. It takes an order and returns a string. There is no `break` and no fall-through. Each arm returns a value.

`{ Status: OrderStatus.Cancelled } => ...` is a property pattern. It matches any order whose `Status` is `Cancelled`, no matter what the other properties are.

`{ Status: OrderStatus.Paid, Total: > 500 }` combines two checks. `> 500` is a relational pattern. Order matters: this arm must come before the plain `Paid` arm, or it will never run.

There is no `_` arm in `Describe`. Every `OrderStatus` value has an arm — `Created` has two, one for the free-and-unpaid case and one for the rest — so the switch is exhaustive. If I add a value like `Refunded` to the enum, the compiler warns me (CS8509) until I add an arm for it. That warning only works because `Status` is an enum and this is a switch expression: a string status has no list of values to check, and a switch statement does not get the exhaustiveness check.

In `CheckValue`, the `_` arm stays, because the input is `object` — any type can arrive, so no list of cases can ever be complete. `null =>` must come before `_`, because `_` would match null too.

## What can go wrong in production

The most common bug is arm order. A general arm placed before a specific arm hides the specific one. The code compiles and runs, but the specific case never happens. Another risk is adding a `_` arm to the enum switch to silence the compiler: the new status then gets the wrong behavior instead of a warning, and the exhaustiveness check is gone. A third risk is matching on a string from outside, like a database. A typo will not match, and no compiler check can catch it, because a string has no fixed list of values.

## How to debug it

When the wrong arm runs, print the full object before the switch. Check each property against the arm you expected. The bug is usually one property with a value you did not expect, or an arm order problem. Move the specific arm above the general arm and test again. If a new status is not handled, the compiler warning (CS8509) points at the switch — add an arm for the new enum value, and add a test for each status value, including the new one. Keep the status an enum: if I switch it back to a string, the compiler check disappears, and a typo becomes a silent wrong arm. If the pattern is hard to read, split the switch or use a simpler shape, but do not add a `_` arm just to make the warning go away.

## How I review this in a PR

I read the arms from top to bottom and check the order: specific before general. I check that the enum switch has no `_` arm hiding a new case silently, and that every enum value has an arm. I check that each arm is short and returns a value, not a block of logic.

## Common mistakes

1. Putting a general arm before a specific arm, so the specific arm never runs.
2. Adding a `_` arm to an enum switch to silence the missing-case warning, instead of handling the new case.
3. Matching on a raw string in many places instead of using an enum, so no compiler check can catch a missing or mistyped case.
4. Writing a pattern so complex that nobody can read it in one pass.
5. Forgetting that `_` matches null too, and placing it before a `null` arm.
6. Using a switch statement with side effects when a switch expression that returns a value would be clearer.
7. Adding a new status to the system and forgetting to update every switch that reads it.

---

← Previous: [Exceptions](05-exceptions.md) | [Next: Minimal API vs Controller →](../../02-ASPNET-Core/notes/01-minimal-api-vs-controller.md) | [↑ Level contents](../README.md)
