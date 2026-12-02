// Example 03 — Testing with xUnit
// The code under test is pure: no database, no clock, no random.
// The tests use [Fact] for one case and [Theory] for many cases.
// To run: create an xUnit test project, add the xunit and
// xunit.runner.visualstudio packages, and run "dotnet test".

using System;
using Xunit;

// Code under test.
public static class PriceCalculator
{
    public static decimal TotalWithDiscount(decimal price, int quantity, decimal discountPercent)
    {
        if (price <= 0) throw new ArgumentException("Price must be positive.");
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.");
        if (discountPercent < 0 || discountPercent > 50)
            throw new ArgumentException("Discount must be between 0 and 50.");

        var total = price * quantity;
        return total - (total * discountPercent / 100);
    }
}

// Tests.
public class PriceCalculatorTests
{
    [Fact]
    public void TotalWithNoDiscount_ReturnsFullPrice()
    {
        var result = PriceCalculator.TotalWithDiscount(100, 2, 0);
        Assert.Equal(200, result);
    }

    [Fact]
    public void TotalWithDiscount_ReducesPrice()
    {
        var result = PriceCalculator.TotalWithDiscount(100, 2, 10);
        Assert.Equal(180, result);
    }

    [Fact]
    public void TotalWithMaxDiscount_ReturnsHalfPrice()
    {
        // 99 x 3 = 297, minus 50% = 148.50. I computed this by hand first.
        var result = PriceCalculator.TotalWithDiscount(99, 3, 50);
        Assert.Equal(148.50m, result);
    }

    [Theory]
    [InlineData(-5, 1, 0)]
    [InlineData(100, 0, 0)]
    [InlineData(100, 1, 60)]
    public void InvalidInput_ThrowsArgumentException(decimal price, int quantity, decimal discount)
    {
        Assert.Throws<ArgumentException>(() =>
            PriceCalculator.TotalWithDiscount(price, quantity, discount));
    }

    [Theory]
    [InlineData(100, 1, 0, 100)]
    [InlineData(100, 1, 25, 75)]
    [InlineData(100, 1, 50, 50)]
    public void ValidDiscount_ReturnsExpectedTotal(
        decimal price, int quantity, decimal discount, decimal expected)
    {
        var result = PriceCalculator.TotalWithDiscount(price, quantity, discount);
        Assert.Equal(expected, result);
    }
}
