# Tests

I run the tests with:

```bash
dotnet test
```

from the repo root, or from this folder. No test run has happened yet
in this environment (no .NET SDK here), so I do not claim a green run.

## What is covered

- `StoreApiTests` — integration tests on the Level 3 store-api, run
  in memory with `WebApplicationFactory` against a throwaway SQLite
  file: a product with a negative price gets `400`, a missing product
  gets `404`, creating a product returns the real category name, the
  list returns a page with a total count, and a purchase reduces the
  stock and keeps the price snapshot on the order.
- `PricingTests` — unit tests for the pure price math in
  `03-EF-Core-Data/projects/store-api/Pricing.cs` (line total and
  the 10% discount at 200 or more).
