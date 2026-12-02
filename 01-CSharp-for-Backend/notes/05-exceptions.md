# 05 — Exceptions

## TL;DR

I catch only what I can handle, in order from specific to general. I log what I cannot handle and I never swallow an exception. For expected business failures that happen often, I return a result type instead of throwing.

## The problem I hit

A user tried to pay. The payment service was down. My code caught the error, wrote nothing to the log, and returned a success message. The user thought they paid. The order shipped. The money never arrived. The bug was not the payment failure — payment services fail. The bug was the silent catch. It hid the failure and let bad data flow forward. In a backend, the worst error is not a crash. A crash is loud and I fix it fast. The worst error is a quiet one that corrupts data for hours.

> 💡 **Why this matters:** a catch block must do one of three things: retry with a limit, return a clear error, or log and rethrow. If it does none of these, it should not exist.

## How it works

```csharp
try
{
    RunOne("120");
    RunOne("abc");
    RunOne("1500");
    RunOne("0");
}
catch (Exception ex)
{
    Console.WriteLine($"Example stopped: {ex.GetType().Name}: {ex.Message}");
}

static void RunOne(string text)
{
    try
    {
        decimal price = ParsePrice(text);
        Charge(price);
    }
    catch (ArgumentOutOfRangeException ex)
    {
        // A number that is out of range: zero or negative. Bad input, not a bug.
        Console.WriteLine($"Bad input: {ex.Message}");
    }
    catch (ArgumentException ex)
    {
        // Text that is not a number at all.
        Console.WriteLine($"Bad input: {ex.Message}");
    }
    catch (PaymentFailedException ex)
    {
        Console.WriteLine($"Payment failed: {ex.Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Unexpected error: {ex.GetType().Name}: {ex.Message}");
        throw;
    }
}

static decimal ParsePrice(string text)
{
    if (!decimal.TryParse(text, out decimal price))
    {
        throw new ArgumentException("Price must be a number.", nameof(text));
    }
    if (price <= 0)
    {
        throw new ArgumentOutOfRangeException(nameof(text), "Price must be more than zero.");
    }
    return price;
}

static void Charge(decimal amount)
{
    if (amount > 1000m)
    {
        throw new PaymentFailedException("Amount is over the payment limit.");
    }
    Console.WriteLine($"Charged {amount}");
}

public sealed class PaymentFailedException : Exception
{
    public PaymentFailedException(string message) : base(message)
    {
    }
}
```

The catch blocks run from specific to general: `ArgumentOutOfRangeException` before `ArgumentException`, because the first is a kind of the second. `throw;` rethrows the same exception without losing the stack trace. `throw ex;` would reset the trace and hide where the error started.

For expected failures, I use a result type instead of an exception:

```csharp
public sealed record Result<T>(bool IsSuccess, T? Value, string? Error)
{
    public static Result<T> Ok(T value) => new(true, value, null);
    public static Result<T> Fail(string error) => new(false, default, error);
}
```

> ⚠️ **Watch out:** a retry without a limit makes a small outage worse. A failing service gets hit again and again until it falls over completely.

## What can go wrong

I catch `Exception` too early, in a low-level method that does not know what the user should see. The low-level code should let the error rise to a place that does know. I throw a general `Exception` instead of a specific type, and the caller cannot tell a timeout from a bug.

> 📌 **Remember:** the exception type is the category. I read the type first, then the message, then the inner exception — the real cause is often one level down.

## When to use it

| Case | What I use |
| --- | --- |
| Bad input I can check first | `TryParse` or a guard, no try block |
| A value out of range (zero or negative price) | `ArgumentOutOfRangeException` |
| Text that is not a number at all | `ArgumentException` |
| An expected business failure (over the limit, out of stock) | A custom exception, or a `Result<T>` |
| An error I cannot handle here | Log it and let it rise to a central handler |

## Try it

1. Copy the code above into a new console project and run it. Read each line of output and match it to its catch block.
2. Swap the two `ArgumentException` catch blocks and run it again with `"0"`.
3. Replace `throw;` with `throw ex;` in a test, print the stack trace, and see what disappears.

## Exit checklist

- [ ] No empty catch block, and no catch that returns success after an error.
- [ ] Catch blocks run from specific to general.
- [ ] A rethrow uses `throw;`, never `throw ex;`.
- [ ] Every retry has a limit and a delay, and every log line has the input and the exception type.

---

← Previous: [Async and Await](04-async-await.md) | [Next: Pattern Matching →](06-pattern-matching.md) | [↑ Level contents](../README.md)
