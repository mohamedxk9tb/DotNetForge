// Example 05 - Exceptions
// Run with: dotnet run
// Catch what you can handle. Log what you cannot. Never swallow an exception.

RunOne("120");
RunOne("abc");
RunOne("1500");

static void RunOne(string text)
{
    try
    {
        decimal price = ParsePrice(text);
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

public sealed class PaymentFailedException : Exception
{
    public PaymentFailedException(string message) : base(message)
    {
    }
}
