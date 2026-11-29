# 01 — Types and Nullable

## The real problem

It is 2am. Your API is down. A customer places an order and the server crashes with a `NullReferenceException`. The order had no discount code. The code did `discountCode.Length` without a check. One missing value took down the request. This is the most common production bug for new backend developers. It happens when data is missing, when a database field is empty, or when a client sends a partial request. You cannot stop missing data. You can stop it from crashing your code.

## Options

Option 1: Turn off nullable reference types and check for null by hand everywhere. You write `if (x == null)` before every use. It works, but it depends on memory and discipline.

Option 2: Turn on nullable reference types and let the compiler help you. You mark a value as `string?` when it can be null and `string` when it cannot. The compiler warns you when you forget a check.

Option 3: Use empty values instead of null. Use `""` for a missing name and `0` for a missing price. This removes null, but it hides the difference between "no value" and "a real empty value".

## Trade-offs

Option 1 is simple to start. You gain no new syntax. You lose safety. One missed check is one crash. In a large codebase, you will miss a check.

Option 2 costs a little learning at first. You must think about which fields can be null. You gain early warnings at build time instead of crashes at runtime. That is a good trade for a backend service that must stay up.

Option 3 is easy to read, but it lies. An empty discount code and a missing discount code are not the same thing. Later, a report or a price rule will treat them the same and give a wrong result.

## The senior decision and why

Use Option 2. Turn on nullable reference types in every project. Mark what can be null with `?`. Mark what must exist without `?`. Let the compiler catch the mistake before the user does. A senior does not trust memory. A senior trusts the compiler, tests, and clear types. Nullable types are not extra work. They are a record of your intent. When another developer reads `string? discountCode`, they know at once that this value can be missing.

## Code

```csharp
// Nullable is on. string means "always present". string? means "can be null".
public sealed record Customer(string Name, string? Email);

public static class Pricing
{
    public static decimal GetTotal(decimal price, string? discountCode)
    {
        // Guard the input that must exist. Fail fast with a clear message.
        if (price < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Price cannot be negative.");
        }

        // ?. is safe. If discountCode is null, length is null, not a crash.
        int codeLength = discountCode?.Length ?? 0;

        // ?? gives a safe default when the value is null.
        string code = discountCode ?? "NONE";

        decimal discount = code switch
        {
            "SAVE10" => 0.10m,
            "SAVE20" => 0.20m,
            _ => 0m
        };

        Console.WriteLine($"Code: {code}, length: {codeLength}");
        return price * (1 - discount);
    }
}

var customer = new Customer("Sara", null);
Console.WriteLine(customer.Name);
Console.WriteLine(customer.Email ?? "No email on file");
Console.WriteLine(Pricing.GetTotal(100m, null));
Console.WriteLine(Pricing.GetTotal(100m, "SAVE10"));
```

## Line-by-line walkthrough

`public sealed record Customer(string Name, string? Email);` defines a simple data type. `Name` must always have a value. `Email` can be null. The compiler will warn you if you pass null for `Name`.

`if (price < 0)` is a guard. It stops bad data early, before it causes a wrong total.

`discountCode?.Length ?? 0` has two parts. `?.` returns null instead of crashing when `discountCode` is null. `?? 0` turns that null into `0`.

`string code = discountCode ?? "NONE";` replaces null with a clear default. The rest of the code can now work with a normal string.

The `switch` expression maps a code to a discount. `_` is the default case. It returns `0m` for an unknown code instead of crashing.

The last lines show the safe path. `customer.Email ?? "No email on file"` prints a friendly message instead of throwing.

## What can go wrong in production

A database column can be null even when your code says it cannot. A client can send a missing field. An old record from before a rule change can break a new rule. The `!` operator, called the null-forgiving operator, is the biggest risk. It tells the compiler "trust me, this is not null". If you are wrong, you get the same 2am crash, but now the compiler cannot warn you. Another risk is a warning you ignore. A nullable warning is a real bug report. If your build allows warnings, they pile up and nobody reads them.

## How to debug it

Start from the stack trace. Find the line that threw. Ask one question: where did this null come from? Check the source: the request body, the database row, or the method that returned it. Add a temporary log before the crash line that prints whether the value is null and where it came from. Do not just add a `?.` and move on. That hides the bug. Fix the source if the value should never be null. Add a guard or a default only if null is a valid case. After the fix, write a test with a null input so the bug cannot return quietly.

## How a senior would review this in a PR

A senior looks for three things. First, are nullable annotations honest? A `string` that can really be null is a lie. Second, is there a `!` without a comment that explains why it is safe? That is a red flag. Third, does the code fail fast on bad input, or does it pass null deep into the system where the crash is hard to trace? A senior also checks that defaults make sense. `"NONE"` is clear. An empty string would not be.

## Common mistakes

1. Using `!` to silence a warning instead of fixing the real cause.
2. Marking everything as nullable, which removes all protection.
3. Using `""` or `0` to mean "missing" instead of null.
4. Checking for null after you already used the value.
5. Ignoring nullable warnings in the build.
6. Returning null from a method that promises a non-null type.
7. Forgetting that a database value or a JSON field can be null even when your model says it cannot.

---

← [Start: DotNetForge README](../../../README.md) | [Next: Records and Immutability →](02-records-and-immutability.md) | [↑ Level contents](../README.md)
