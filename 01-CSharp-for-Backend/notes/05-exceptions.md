# 05 — Exceptions

## The real problem

A user tries to pay. The payment service is down. Your code catches the error, writes nothing to the log, and returns a success message. The user thinks they paid. The order ships. The money never arrives. The bug was not the payment failure. Payment services fail. The bug was the silent catch. It hid the failure and let bad data flow forward. In a backend, the worst error is not a crash. A crash is loud and you fix it fast. The worst error is a quiet one that corrupts data for hours.

## Options

Option 1: Catch every exception in one place with `catch (Exception)` and return a generic error. It is simple, but it hides the real cause.

Option 2: Catch only the exceptions you can handle, in order from most specific to most general. Let the rest go up to a central handler that logs them and returns a safe error.

Option 3: Do not use exceptions for normal flow. Use a result type that says success or failure. Exceptions stay for real errors only, like a dead database or a bad config.

## Trade-offs

Option 1 feels safe because nothing crashes. You lose information. A timeout, a bad input, and a bug in your code all look the same. You cannot fix what you cannot see.

Option 2 costs more thought. You must know which exceptions each call can throw. You gain clear logs and a correct response for each case: retry a timeout, reject bad input, and fail fast on a bug.

Option 3 is clean for expected failures like "user not found" or "out of stock". You gain code that shows failure in the type system. You lose simplicity, because every caller must check the result. For a small codebase, that can feel heavy.

## The senior decision and why

Use Option 2 as the default, and use Option 3 for expected business failures that happen often. Catch what you can handle. Log what you cannot. Never swallow an exception. A senior writes a catch block that does one of three things: retries with a limit, returns a clear error to the caller, or logs and rethrows. If a catch block does none of these, it should not exist.

## Code

```csharp
public sealed class PaymentFailedException : Exception
{
    public PaymentFailedException(string message) : base(message)
    {
    }
}

static decimal ParsePrice(string text)
{
    // TryParse avoids an exception for bad input. No try block needed.
    if (!decimal.TryParse(text, out decimal price) || price < 0)
    {
        throw new ArgumentException("Price must be a positive number.", nameof(text));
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

try
{
    decimal price = ParsePrice("120");
    Charge(price);
}
catch (ArgumentException ex)
{
    // Bad input from the caller. This is a 400 error, not a server bug.
    Console.WriteLine($"Bad input: {ex.Message}");
}
catch (PaymentFailedException ex)
{
    // A known business failure. Log it and tell the user clearly.
    Console.WriteLine($"Payment failed: {ex.Message}");
}
catch (Exception ex)
{
    // Unknown error. Log it with detail, then fail safely.
    Console.WriteLine($"Unexpected error: {ex.GetType().Name}: {ex.Message}");
    throw;
}
```

## Line-by-line walkthrough

`public sealed class PaymentFailedException : Exception` creates a custom exception. It has one clear meaning: the payment failed for a business reason. The caller can catch it by name.

`ParsePrice` uses `decimal.TryParse` instead of `decimal.Parse`. `TryParse` returns false for bad input instead of throwing. That is better for input you do not trust.

`throw new ArgumentException(...)` is for bad input. `nameof(text)` names the bad argument so the log is useful.

`Charge` throws `PaymentFailedException` when the amount is over the limit. This is a business rule, not a bug.

The `catch` blocks are in order from specific to general. `ArgumentException` comes first. `PaymentFailedException` comes next. The general `Exception` comes last. If the order were reversed, the general catch would swallow the specific ones.

`throw;` at the end rethrows the same exception without losing the stack trace. `throw ex;` would reset the trace and hide where the error started. Never use `throw ex;`.

## What can go wrong in production

A silent catch is the most dangerous bug. It turns a failure into wrong data. A catch that logs but continues as if nothing happened is almost as bad. Another risk is catching `Exception` too early, in a low-level method. The low-level code does not know what the user should see. It should let the error rise to a place that does know. A third risk is throwing a general `Exception` instead of a specific type. The caller cannot tell a timeout from a bug. A fourth risk is a retry without a limit. A failing service gets hit again and again until it falls over completely.

## How to debug it

Read the full stack trace, not just the message. The stack trace shows the exact line and the path the code took. Check the exception type first. It tells you the category of the problem. Check the inner exception if there is one. The real cause is often one level down. Add the input values to the log. An error without its input is hard to reproduce. Reproduce the bug with the smallest input that fails. Then fix the cause, not the catch. If you find an empty catch block, treat it as a bug even if nothing is broken right now.

## How a senior would review this in a PR

A senior searches for empty catch blocks and for `catch (Exception)` that returns success. Both are rejected. They check that catch blocks go from specific to general. They check that `throw;` is used, not `throw ex;`. They check that a custom exception has a clear name and a useful message. They check that bad input is handled with `TryParse` or a guard instead of a try block. They also check that retries have a limit and a delay, and that the log includes the input and the exception type.

## Common mistakes

1. Catching an exception and doing nothing with it.
2. Catching `Exception` and returning success.
3. Using `throw ex;` instead of `throw;`, which loses the stack trace.
4. Using exceptions for normal flow, like using a throw to mean "not found".
5. Catching the general `Exception` before the specific one, so the specific catch never runs.
6. Throwing a general `Exception` instead of a specific type.
7. Retrying forever without a limit or a delay, which makes a small outage worse.

---

← Previous: [Async and Await](04-async-await.md) | [Next: Pattern Matching →](06-pattern-matching.md) | [↑ Level contents](../README.md)
