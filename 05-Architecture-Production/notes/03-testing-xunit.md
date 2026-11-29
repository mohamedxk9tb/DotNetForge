# 03 — Testing with xUnit

Testing with xUnit: prove the rule works before you ship it.

## The real problem

You fix a price bug by hand, test it once, and ship it. Two weeks later, another developer changes the discount code. The bug comes back, and no one notices for a week. Customers are overcharged. Without tests, every change is a gamble. You cannot prove the old rules still work, or that the new rule works for edge cases. Tests are the proof that your code does what you think it does. xUnit is the standard test framework for .NET: a test is a method with a `[Fact]` or `[Theory]` attribute.

## Options

**Option A: No tests, manual testing only.** Fast at first. You click through the app. But manual testing does not scale. You cannot re-run 100 clicks after every change. Bugs return silently.

**Option B: Only integration tests, with a real database.** They prove the whole flow works, but they are slow, need a database, and fail for many reasons. When one fails, you do not know which part broke.

**Option C: The test pyramid — many unit tests, some integration tests, few end-to-end tests.** Unit tests check one rule fast, with no database. Integration tests check the real database for the main flows. End-to-end tests check the full journey, only for critical paths. This is the senior choice.

## Trade-offs

Tests cost time. YAGNI applies: test the rules, the edge cases, and the code that breaks often, not trivial getters. Unit tests are fast but miss a wrong SQL query; integration tests catch that, but are slow and flaky. If a test fails randomly, developers stop trusting all tests. When NOT to test heavily: a throwaway prototype. A bug found by a test costs minutes. A bug found by a customer costs trust.

## The senior decision and why

A senior picks Option C. Each layer catches a different bug: unit tests catch rule bugs, integration tests catch wiring bugs, end-to-end tests catch user-facing bugs. Test behavior, not implementation: test "a negative price is rejected", not "the method calls Save once". If you test implementation, every refactor breaks the tests. A test must be fast, independent, and clear: the name says what it proves.

## Code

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

Run with: `dotnet test`. The test project needs the `xunit` and `xunit.runner.visualstudio` packages, and a reference to the project under test.

## Line-by-line walkthrough

- `PriceCalculator` is static and pure: no database, no clock, no random. Pure code is the easiest to test.
- `[Fact]` marks one test case, named Method_Scenario_ExpectedResult. A failing name tells you what broke.
- `[Theory]` with `[InlineData]` runs the same test with different inputs, covering edge cases without copy-paste. `Assert.Throws` proves bad input is rejected. A test that only checks happy paths is half a test.

## What can go wrong in production

- **Flaky tests:** a test depends on the date, a random number, or shared data. It passes on Monday and fails on Tuesday, so developers ignore it, then ignore a real failure too.
- **Slow tests:** the suite takes 20 minutes, so no one runs it before a commit. Bugs ship.
- **Tests that test nothing:** no `Assert`, so it always passes. False confidence.
- **Brittle tests:** a test checks the exact SQL string. A harmless refactor breaks 30 tests, and the team deletes them.
- **No test for the bug fix:** the bug returns in a month. Every bug fix gets a failing test first, then the fix.

## How to debug it

Run one test: `dotnet test --filter "TotalWithDiscount"`. When a test fails, read the name first, then the assertion: expected vs actual. If it fails only on the build server, check time zone, culture, or a missing variable; money and dates are the usual suspects. If it passes alone but fails with others, the tests share state: give each test its own data. Use `ITestOutputHelper` for debug output, because `Console.WriteLine` is swallowed by the runner.

## How a senior would review this in a PR

- Does every new rule have a test? A new rule without a test is not done.
- Are names clear? `Test1` is not a name. `TotalWithDiscount_ReducesPrice` is.
- Does the test check behavior or implementation? A test that mocks 5 objects checks the wiring, not the rule.
- Are edge cases covered? Zero, negative, empty, null, max value.
- Is the test independent and fast? It must pass alone, in any order, and not sleep or call a real API.
- Does the bug fix include a failing test that reproduces the bug first?

## Common mistakes

1. **Testing private methods.** Test through the public method. A complex private method probably deserves its own class.
2. **Too many mocks.** If you mock the database, email, clock, and logger for one rule, the rule is in the wrong place.
3. **Copy-paste tests.** Ten tests that differ by one number should be one `[Theory]` with ten `[InlineData]` rows.
4. **Testing with the production database.** Use a separate test database or an in-memory store.
5. **Ignoring a failing test.** Skipping it hides the bug. Fix it, or delete it with a reason.

---

← Previous: [CQRS](02-cqrs.md) | [Next: Docker and Deployment →](04-docker-deployment.md) | [↑ Level contents](../README.md)
