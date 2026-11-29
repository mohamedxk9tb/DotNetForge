# Task 4 - Async and Await

Matches note 04: Async and Await.

## Goal

Build a small order processor that loads an order and charges it at the same time, instead of one after another. Measure the time and see the difference.

## What to build

A console app with two fake slow calls and a timer.

- `LoadOrderAsync` waits 500 ms and returns an order name.
- `ChargeAsync` waits 500 ms and returns true.
- `ProcessOrderAsync` runs both at the same time with `Task.WhenAll`.
- The app prints how long the parallel version takes.
- The app also runs a slow version that awaits one call, then the other, and prints how long that takes.
- Both versions use a `CancellationToken` with a 5 second timeout.

## Steps

1. Create a new console project with `dotnet new console -n AsyncOrders`.
2. Write `LoadOrderAsync` and `ChargeAsync` with `Task.Delay` and a `CancellationToken`.
3. Write `ProcessOrderAsync` using `Task.WhenAll`. Do not await either call before starting the other.
4. In `Program.cs`, use `Stopwatch` to time the parallel version and the slow version.
5. Run the app. The parallel version should take about 500 ms. The slow version should take about 1000 ms.
6. Try cancelling with a 100 ms timeout and see the `OperationCanceledException` handled cleanly.

## Acceptance criteria

- [ ] The parallel version takes about half the time of the slow version.
- [ ] Both calls start before either one is awaited.
- [ ] A `CancellationToken` is passed to both calls.
- [ ] Cancellation is caught as `OperationCanceledException`, not as a crash.
- [ ] No `async void`, no `.Result`, no `.Wait()` anywhere.

## Senior review checklist

- [ ] Is every I/O method async, all the way up to the caller?
- [ ] Is there a `.Result` or `.Wait()`? If yes, replace it with `await`.
- [ ] Is the token passed through, not dropped halfway?
- [ ] Is `Task.WhenAll` used only for calls that do not depend on each other?
- [ ] What happens if one call fails? Is the other call handled, not left running silently?
