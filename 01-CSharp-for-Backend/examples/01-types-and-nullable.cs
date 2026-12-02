// Example 01 - Types and Nullable
// Replace the contents of the Program.cs of a project created with "dotnet new console", then run it with: dotnet run
// string? means "can be null". string means "I promise this is present" -
// the compiler checks the promise, but a database row or JSON body can
// still hand me a null at runtime, so I check at the boundary.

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

        // Plain if/else here on purpose: switch expressions get their own
        // note (06). This note only needs types and nullable.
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
