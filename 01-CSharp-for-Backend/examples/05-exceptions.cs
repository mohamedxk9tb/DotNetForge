// Example 05 - Exceptions
// Replace the contents of the Program.cs of a project created with "dotnet new console", then run it with: dotnet run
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
    Console.WriteLine(ex.StackTrace);
}

static void RunOne(string text)
{
    try
    {
        decimal price = ParsePrice(text);
        var result = Charge(price);
        if (!result.IsSuccess)
        {
            Console.WriteLine($"Payment failed: {result.Error}");
            return;
        }
        Console.WriteLine($"Charged {result.Value}");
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

static Result<decimal> Charge(decimal amount)
{
    if (amount > 1000m)
    {
        // Over the limit is an expected business failure, so I return
        // a result instead of throwing: the caller branches on it.
        return Result<decimal>.Fail("Amount is over the payment limit.");
    }
    return Result<decimal>.Ok(amount);
}

// A result type for expected failures: success carries a value,
// failure carries a message, and the caller must check which one it got.
public sealed record Result<T>(bool IsSuccess, T? Value, string? Error)
{
    public static Result<T> Ok(T value) => new(true, value, null);
    public static Result<T> Fail(string error) => new(false, default, error);
}
