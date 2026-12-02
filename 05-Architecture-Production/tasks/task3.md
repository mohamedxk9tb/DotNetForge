# Task 3 — Testing with xUnit: Prove the Price Rules

Related note: [notes/03-testing-xunit.md](../notes/03-testing-xunit.md)

## Goal

Build a small test suite for a price calculator using xUnit. Cover the happy path, the edge cases, and the bad input. Learn the difference between `[Fact]` and `[Theory]`, and prove that a bug fix stays fixed.

## Steps

1. Read `notes/03-testing-xunit.md` and `examples/03-testing-xunit.cs`.
2. Create a class library with a `PriceCalculator` class: `TotalWithDiscount(price, quantity, discountPercent)`. Rules: price and quantity must be positive, discount must be between 0 and 50.
3. Create an xUnit test project with a reference to the library. Add the `xunit` and `xunit.runner.visualstudio` packages.
4. Write a `[Fact]` test for no discount: 100 times 2 is 200.
5. Write a `[Fact]` test for a 10 percent discount: 100 times 2 is 180.
6. Write a `[Theory]` with at least 5 `[InlineData]` rows for bad input: negative price, zero quantity, discount over 50, negative discount, and zero price. Each row must throw `ArgumentException`.
7. Write a `[Theory]` with at least 3 rows for valid discounts: 0, 25, and 50 percent. Check the exact total each time.
8. Run `dotnet test`. All tests must pass.
9. Now break the code on purpose: change the discount formula to divide by 1000 instead of 100. Run the tests. They must fail. Fix the code, and confirm the tests pass again.
10. Add a test for a real bug: a discount of 25 percent on a price of 79 with quantity 4. Compute the expected value by hand first, then write the test.

## Acceptance criteria

- [ ] At least 3 `[Fact]` tests and 2 `[Theory]` tests exist.
- [ ] Bad input is tested, not only the happy path.
- [ ] Every test has an `Assert`. No test only calls a method.
- [ ] `dotnet test` passes with all tests green.
- [ ] Breaking the formula makes at least one test fail (you tried it in step 9).
- [ ] Test names follow the pattern Method_Scenario_ExpectedResult.

## My review checklist

- [ ] Do the tests check behavior, not implementation? A test should not check how many times a method was called.
- [ ] Are edge cases covered: zero, negative, max discount, max quantity?
- [ ] Is each test independent? It must pass alone and in any order.
- [ ] Is each test fast? No sleeps, no real API calls, no real database.
- [ ] Are the `[Theory]` rows real cases, or copy-paste with the same value?
- [ ] Would the test catch the bug if it came back? If not, the test is weak.
