# Task 5 - Exceptions

Matches note 05: Exceptions.

## Goal

Build a small payment checker that fails loudly and clearly. Bad input gets a clear error. A payment failure gets a clear message. Nothing is hidden.

## What to build

A console app that reads a price as text, parses it, and charges it.

- `ParsePrice` uses `decimal.TryParse`. Bad input throws `ArgumentException` with a clear message.
- `Charge` throws a custom `PaymentFailedException` when the amount is over 1000.
- The app tries three inputs: `"120"`, `"abc"`, and `"1500"`.
- Each case is caught separately and prints a different message.
- A final catch for unknown errors logs the type and message, then rethrows with `throw;`.

## Steps

1. Create a new console project with `dotnet new console -n PaymentChecker`.
2. Create `PaymentFailedException` as a `sealed` class that inherits from `Exception`.
3. Write `ParsePrice` with `TryParse` and a guard for a negative price.
4. Write `Charge` with the 1000 limit.
5. Write a method that runs one input through `ParsePrice` and `Charge` inside a try block.
6. Add catch blocks in order: `ArgumentException`, then `PaymentFailedException`, then `Exception`.
7. Run the app with all three inputs and check the output.

## Acceptance criteria

- [ ] `"120"` charges fine.
- [ ] `"abc"` prints a bad input message, not a crash.
- [ ] `"1500"` prints a payment failed message.
- [ ] Catch blocks are ordered from specific to general.
- [ ] The general catch uses `throw;`, not `throw ex;`.
- [ ] There is no empty catch block.

## Senior review checklist

- [ ] Is there an empty catch block? If yes, delete it or add logging.
- [ ] Does any catch return success after an error? If yes, fix it.
- [ ] Is bad input handled with `TryParse` or a guard, not a try block?
- [ ] Does the custom exception have a clear name and a useful message?
- [ ] Does the log include the input value and the exception type?
