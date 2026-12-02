# 01 — Types and Nullable

## TL;DR

I mark every value that can be missing as `string?` and let the compiler warn me before a user hits a crash. A `string` without `?` is a promise I make, and I keep that promise honest.

## The problem I hit

I shipped an API that crashed at 2am. A customer placed an order with no discount code, and my code read `discountCode.Length` without a check. One missing value took down the request. Missing data is normal: a database field is empty, a client sends a partial request, an old record predates a new rule. I cannot stop data from going missing. I can stop missing data from crashing my code.

> 💡 **Why this matters:** a null crash is the most common production bug I meet as a new backend developer, and it is also the easiest one to catch at build time.

## How it works

```csharp
var customer = new Customer("Sara", null);
Console.WriteLine(customer.Name);
Console.WriteLine(customer.Email ?? "No email on file");
Console.WriteLine(Pricing.GetTotal(100m, null));
Console.WriteLine(Pricing.GetTotal(100m, "SAVE10"));

// A discount code maps to a discount with plain if/else.
// (I use if/else here on purpose: switch expressions get their own note, 06.)
public static class Pricing
{
    public static decimal GetTotal(decimal price, string? discountCode)
    {
        if (price < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Price cannot be negative.");
        }

        int codeLength = discountCode?.Length ?? 0;
        string code = discountCode ?? "NONE";

        decimal discount;
        if (code == "SAVE10")
        {
            discount = 0.10m;
        }
        else if (code == "SAVE20")
        {
            discount = 0.20m;
        }
        else
        {
            discount = 0m;
        }

        Console.WriteLine($"Code: {code}, length: {codeLength}");
        return price * (1 - discount);
    }
}

public sealed record Customer(string Name, string? Email);
```

The `Customer` above is a record — a small data type I explain fully in note 02. `string?` means the value can be null. `string` without `?` means it must have a value — but that is only a promise the compiler checks. A database row or a JSON body can still hand me a null at runtime, so I never trust the promise blindly at a boundary. `?.` returns null instead of crashing, and `??` turns that null into a safe default. The guard at the top fails fast on a negative price with a clear message instead of computing a wrong total.

> ⚠️ **Watch out:** the `!` operator tells the compiler "trust me, this is not null". If I am wrong, I get the same 2am crash, and now the compiler cannot warn me.

## What can go wrong

A nullable warning is a real bug report. In this repo the shared build settings (`Directory.Build.props`) turn `TreatWarningsAsErrors` on, so a warning fails my build. I treat every warning as a bug, and the build enforces it: when my code warns, I fix the code — I never silence the warning to make the build pass. Warnings pile up fast when they are only advice, and nobody reads a list of 50 warnings, so the repo is set up so any warning fails the build: I fix the first warning instead of collecting fifty. A second trap is using `""` or `0` to mean "missing": an empty discount code and a missing discount code are not the same thing, and a report or a price rule will treat them the same and give a wrong result.

> 📌 **Remember:** `string` means "I promise this is present". The compiler checks my promise. The runtime can still break it.

## When to use it

| Case | What I use |
| --- | --- |
| Value can be missing | `string?`, `int?`, and a null check before use |
| Value must always exist | `string` without `?`, plus a guard at the boundary |
| No value vs. a real empty value | `null` for missing, `""` only for a real empty value |
| A value that must never be null | A guard that throws, never `!` to silence the warning |

## Try it

1. Copy the code above into a new console project and run it.
2. Pass `null` for `Name` and read the compiler warning. Do not ship that code.
3. Replace `?? "NONE"` with `?? ""` and ask: does the output still tell me the code was missing?

## Exit checklist

- [ ] Every `?` means the value can really be null, and every `string` without `?` really cannot.
- [ ] No `!` operator anywhere without a comment that proves it is safe.
- [ ] Bad input fails fast with a clear exception, before it flows deeper.
- [ ] I ran the code with a null code and a null email and got no crash.

---

← Previous: [The C# I Need Before Level 2](00-csharp-you-need.md) | [Next: Records and Immutability →](02-records-and-immutability.md) | [↑ Level contents](../README.md)

Task: [task1.md](../tasks/task1.md) | Example: [01-types-and-nullable.cs](../examples/01-types-and-nullable.cs)
