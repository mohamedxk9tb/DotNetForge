# 06 — Pattern Matching

## The real problem

Your code checks the status of an order. It is a long chain of `if` and `else if`: if the status is "Paid", do this; if it is "Shipped", do that; if it is "Cancelled", do something else. Then a new status is added: "Refunded". Nobody updates the chain. The new status falls through to the default case and gets treated as "Created". A refunded order ships again. A missed case is not a compile error. It is a production bug that waits for the new state to appear.

## Options

Option 1: Keep the if-else chain. It is familiar and works for two or three cases. It gets worse with every new case.

Option 2: Use a `switch` statement with a case for each status. It is cleaner than if-else, but it still needs a default case and it is easy to forget a new value.

Option 3: Use pattern matching with a switch expression. You match on the type, the value, and the properties of an object in one place. The compiler warns you when a case is missing.

## Trade-offs

Option 1 costs nothing to learn. You lose safety. The compiler cannot tell you that you forgot a case, and the chain hides the rules inside nested conditions.

Option 2 is more readable than Option 1. You gain a clear list of cases. You still lose safety, because a missing case falls to default without a warning.

Option 3 costs a little learning: switch expressions, property patterns, and relational patterns. You gain safety and clarity. The code reads as a table of rules.

## The senior decision and why

Use Option 3 for decisions that depend on state, type, or shape. Use a switch expression that returns a value. Keep each case short. Put the rules in one place so a reader can see all of them at once. When the business adds a new status, the compiler should point at the switch and say "you missed this".

## Code

```csharp
public sealed record Order(int Id, decimal Total, string Status, bool IsPaid);

static string Describe(Order order) => order switch
{
    // Property pattern: match on the properties of the object.
    { Status: "Cancelled" } => $"Order {order.Id} was cancelled.",
    { Status: "Paid", Total: > 500 } => $"Order {order.Id} is a large paid order.",
    { Status: "Paid" } => $"Order {order.Id} is paid.",
    { Status: "Shipped" } => $"Order {order.Id} is on its way.",
    { IsPaid: false, Total: 0 } => $"Order {order.Id} is free and unpaid.",
    // The _ pattern matches everything else. Keep it last.
    _ => $"Order {order.Id} is in state {order.Status}."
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
    new Order(1, 800m, "Paid", true),
    new Order(2, 50m, "Cancelled", false),
    new Order(3, 0m, "Created", false),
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

`{ Status: "Cancelled" } => ...` is a property pattern. It matches any order whose `Status` is `Cancelled`, no matter what the other properties are.

`{ Status: "Paid", Total: > 500 }` combines two checks. `> 500` is a relational pattern. Order matters: this arm must come before the plain `Paid` arm, or it will never run.

`_ => ...` is the discard pattern. It matches everything that no earlier arm matched. Keep it last.

In `CheckValue`, `int n when n < 0` is a type pattern with a guard. It matches an `int`, gives it the name `n`, and then checks that `n` is negative. `null =>` must come before `_`, because `_` would match null too.

## What can go wrong in production

The most common bug is arm order. A general arm placed before a specific arm hides the specific one. The code compiles and runs, but the specific case never happens. Another risk is a switch that is not exhaustive. If you add a new status and the default arm hides it, the new status gets the wrong behavior. A third risk is matching on a string from outside, like a database. A typo will not match, and the default arm will hide the typo.

## How to debug it

When the wrong arm runs, print the full object before the switch. Check each property against the arm you expected. The bug is usually one property with a value you did not expect, or an arm order problem. Move the specific arm above the general arm and test again. If a new status is not handled, search for every switch on that status. Add a test for each status value, including the new one. If the pattern is hard to read, use an enum instead of a string for the status. An enum lets the compiler warn you about a missing case.

## How a senior would review this in a PR

A senior reads the arms from top to bottom and checks the order: specific before general. They check that the default arm is safe and does not hide a new case silently. They suggest an enum or a constant if the same string appears twice. They check that each arm is short and returns a value, not a block of logic.

## Common mistakes

1. Putting a general arm before a specific arm, so the specific arm never runs.
2. Relying on the default arm to hide a missing case instead of handling it.
3. Matching on a raw string in many places instead of using an enum or a constant.
4. Writing a pattern so complex that nobody can read it in one pass.
5. Forgetting that `_` matches null too, and placing it before a `null` arm.
6. Using a switch statement with side effects when a switch expression that returns a value would be clearer.
7. Adding a new status to the system and forgetting to update every switch that reads it.

---

← Previous: [Exceptions](05-exceptions.md) | [Next: Minimal API vs Controller →](../../02-ASPNET-Core/notes/01-minimal-api-vs-controller.md) | [↑ Level contents](../README.md)
