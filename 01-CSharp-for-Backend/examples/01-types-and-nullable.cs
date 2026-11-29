// Example 01 - Types and Nullable
// Run with: dotnet run
// Nullable is on. string means "always present". string? means "can be null".

var customer = new Customer("Sara", null);
Console.WriteLine(customer.Name);
Console.WriteLine(customer.Email ?? "No email on file");

Console.WriteLine(Pricing.GetTotal(100m, null));
Console.WriteLine(Pricing.GetTotal(100m, "SAVE10"));
Console.WriteLine(Pricing.GetTotal(100m, "SAVE20"));
Console.WriteLine(Pricing.GetTotal(100m, "BADCODE"));

// A record with a required name and an optional email.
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
