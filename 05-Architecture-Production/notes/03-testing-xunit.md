# 03 — Testing with xUnit

## TL;DR

I prove a rule works with a test before I ship it.
A test is a method with a `[Fact]` or `[Theory]` attribute, and a bug fix is not done until a failing test proves it first.

## The problem I hit

I fixed a price bug by hand, tested it once, and shipped it. Two weeks later, another developer changed the discount code. The bug came back, and no one noticed for a week. Customers were overcharged.

Without tests, every change is a gamble. Tests are the proof that my code does what I think it does.

> ⚠️ **Watch out:** a test with no `Assert` always passes. That is false confidence, worse than no test at all.

## How it works

I follow the test pyramid: many fast unit tests, some integration tests, few end-to-end tests. I test behavior, not implementation: I test "a negative price is rejected", not "the method calls Save once".

![Testing pyramid](../../assets/testing-pyramid.svg)

Read the diagram: the wide base is fast unit tests, the middle is fewer integration tests, and the top is one or two end-to-end tests for a critical journey like checkout.

```csharp
using Xunit;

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
}
```

The walkthrough, in short:

- `PriceCalculator` is static and pure: no database, no clock, no random. Pure code is the easiest to test.
- `[Fact]` marks one test case, named Method_Scenario_ExpectedResult. A failing name tells me what broke.
- `[Theory]` with `[InlineData]` runs the same test with different inputs, covering edge cases without copy-paste.
- `Assert.Throws` proves bad input is rejected. A test that only checks happy paths is half a test.

Run it with `dotnet test`. The test project needs the `xunit` and `xunit.runner.visualstudio` packages, and a reference to the project under test. I create it with four commands:

```bash
dotnet new xunit -n Shop.Tests
dotnet add Shop.Tests/Shop.Tests.csproj package xunit xunit.runner.visualstudio
dotnet add Shop.Tests/Shop.Tests.csproj reference Shop.Application/Shop.Application.csproj
dotnet test
```

For a test against a real database — an integration test, not a unit test — I use the Testcontainers fixture in Level 6, note 05: a real SQL Server in a container, migrations run against it, then the test saves an order and reads it back.

The red-first cycle, in four numbered steps:

1. I write a test that must fail — a discount the code does not have yet.
2. I run it.
3. I watch it fail. A test that passes before the fix proves nothing.
4. I write the fix, and the test goes green.

> 💡 **Why this matters:** a bug found by a test costs minutes. A bug found by a customer costs trust. Every bug fix gets a failing test first, then the fix.

## What can go wrong

- **Flaky tests:** a test depends on the date, a random number, or shared data. It passes on Monday and fails on Tuesday, so developers ignore it, then ignore a real failure too.
- **Slow tests:** the suite takes 20 minutes, so no one runs it before a commit. Bugs ship.
- **Brittle tests:** a test checks the exact SQL string. A harmless refactor breaks 30 tests, and the team deletes them.
- **No test for the bug fix:** the bug returns in a month. Every bug fix gets a failing test first.

## When to use it

| Situation | My call |
|---|---|
| A rule, an edge case, code that breaks often | I test it. |
| A throwaway prototype | I skip heavy testing. |
| Pure logic (price, discount, validation) | Unit test: fast, no database. |
| Real database behavior (column, migration, query) | Integration test, few of them. |
| A critical user journey (checkout) | One end-to-end test, not fifty. |

## Try it

1. I write a `[Fact]` for the happy path and one for a discount.
2. I write a `[Theory]` with bad inputs: negative price, zero quantity, discount over 50.
3. I break the formula on purpose (divide by 1000 instead of 100). My tests must fail.
4. I fix the code, and I confirm the tests pass again.

> 📌 **Remember:** a test must be fast, independent, and clear. It must pass alone, in any order, and its name must say what it proves.

## Exit checklist

- [ ] Every new rule has a test.
- [ ] Edge cases are covered: zero, negative, empty, max value.
- [ ] Each test has an `Assert` and a clear name.
- [ ] `dotnet test` passes, and breaking the code makes a test fail.

---

← Previous: [CQRS](02-cqrs.md) | [Next: Docker and Deployment →](04-docker-deployment.md) | [↑ Level contents](../README.md)

Official docs: [Unit testing in .NET — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test)

Task: [task3.md](../tasks/task3.md) | Example: [03-testing-xunit.cs](../examples/03-testing-xunit.cs)
