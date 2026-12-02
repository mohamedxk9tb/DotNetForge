// Example 05 - Exceptions
// Run with: dotnet run
// Catch what you can handle. Log what you cannot. Never swallow an exception.

// The top-level caller wraps the run: if an unknown error escapes RunOne
// through the rethrow below, I print a clear message instead of letting
// the program die with an unhandled exception and no context.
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
        // A known business failure. Log it and tell the user clearly.
        Console.WriteLine($"Payment failed: {ex.Message}");
    }
    catch (Exception ex)
    {
        // Unknown error. Log it with detail, then fail safely.
        Console.WriteLine($"Unexpected error: {ex.GetType().Name}: {ex.Message}");
        throw;
    }
}

static decimal ParsePrice(string text)
{
    // TryParse avoids an exception for bad input. No try block needed.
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
