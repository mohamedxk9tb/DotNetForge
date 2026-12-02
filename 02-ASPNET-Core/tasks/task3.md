# Task 3 — Fix the Lifetimes

**Note:** 03 — Dependency Injection

## Goal

Take a small API with three lifetime bugs, find them, and fix them. You will learn the difference between scoped, singleton, and transient by seeing the bugs in action.

## Steps

1. Create a new folder `task3` and run `dotnet new web -n Task3Api` inside it. I tell users apart with a `?user=` query string: `POST /cart?user=A` adds to A's list, and `GET /cart?user=B` reads B's list. Every step below that says "as user A" or "as user B" means I add that `?user=A` or `?user=B` to the URL.
2. Create a service `VisitCounter` with a `Count` property and an `Increment()` method. Register it as a **singleton** on purpose.
3. Add `GET /visits`: it increments the counter and returns the count. Call it 5 times. Write down the numbers you see.
4. Now create a service `UserCart` with a `List<string>` of items. Register it as a **singleton** on purpose (this is the bug).
5. Add `POST /cart` (adds an item) and `GET /cart` (lists items). Call them as if you are two users: add "book" as user A, then call `GET /cart` as user B. Write down what user B sees.
6. Fix the counter first: register `VisitCounter` as scoped if it should reset per request, or keep it singleton only if a shared counter is what you want — and write down which one you chose and why. Then fix the cart the right way: registering `UserCart` as scoped is NOT the fix. A scoped cart is empty on the next request, because the next request gets a new instance — so user A would see an empty cart too. The real fix is a store keyed by user: a singleton `UserCartStore` that holds a `ConcurrentDictionary<string, List<string>>` keyed by user id, with `POST /cart?user=A` adding to A's list and `GET /cart?user=B` reading B's list.
7. Add a third service `IdGenerator` that returns a new `Guid` each time it is created. Register it as transient, inject it twice into one endpoint, and check that the two IDs are different.

## Acceptance Criteria

- [ ] You wrote down the counter values from step 3.
- [ ] You wrote down what user B saw in step 5, before the fix.
- [ ] After the fix, user B sees an empty cart AND user A still sees "book" — a fix that empties A's cart too is not a fix.
- [ ] The transient test shows two different IDs in one request.
- [ ] You can explain, in one sentence each, when to use scoped, singleton, and transient.

## My Review Checklist

- [ ] Is any scoped service injected into a singleton? (The app should refuse this.)
- [ ] Does any service hold user data while registered as singleton? (A store keyed by user id is the exception: the key is what keeps users apart, not the lifetime.)
- [ ] Are services injected as interfaces, not concrete classes?
- [ ] Could you test the endpoint with a fake `UserCart`? What would you change to make that easy?
