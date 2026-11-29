# Task 1 - Types and Nullable

Matches note 01: Types and Nullable.

## Goal

Build a small price calculator that never crashes on a null discount code or a missing customer email. The compiler must help you, not just your memory.

## What to build

A console app with a `Customer` record and a `Pricing` class.

- `Customer` has a `Name` (required) and an `Email` (optional).
- `Pricing.GetTotal` takes a price and an optional discount code.
- Discount codes: `SAVE10` gives 10% off, `SAVE20` gives 20% off, anything else gives no discount.
- The app prints the total for three cases: no code, `SAVE10`, and an unknown code.
- The app prints the customer email, or "No email on file" when it is null.

## Steps

1. Create a new console project with `dotnet new console -n PriceCalculator`.
2. Turn on nullable reference types. Check that `<Nullable>enable</Nullable>` is in the project file.
3. Create the `Customer` record. Mark `Email` as `string?`.
4. Write `Pricing.GetTotal`. Use `?.` and `??`. Add a guard that throws `ArgumentOutOfRangeException` for a negative price.
5. In `Program.cs`, create a customer with no email and call `GetTotal` with null, with `SAVE10`, and with `BADCODE`.
6. Run the app. Then try to pass null for `Name` and read the compiler warning. Do not ship that code.

## Acceptance criteria

- [ ] The app runs with no crash for null code and null email.
- [ ] `Email` is `string?` and `Name` is `string`.
- [ ] A negative price throws a clear exception.
- [ ] The compiler shows a warning when you pass null for `Name`.
- [ ] No `!` operator is used anywhere.
- [ ] The output shows the correct total for all three codes.

## Senior review checklist

- [ ] Are nullable annotations honest? Does every `?` mean the value can really be null?
- [ ] Is there a `!` without a comment that explains why it is safe? If yes, remove it.
- [ ] Does the code fail fast on bad input, or does it pass null deep into the system?
- [ ] Does the default for a null code make sense to a reader?
- [ ] Would a new developer know from the types alone which fields are optional?
