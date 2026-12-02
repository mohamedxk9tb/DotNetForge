# Task 5 — Testcontainers: Test the Real Database

Related note: [notes/05-integration-testing-testcontainers.md](../notes/05-integration-testing-testcontainers.md)

## Goal

Add integration tests to the shop API that run against a real SQL Server in a Docker container. By the end, a wrong column name or a bad mapping fails a test instead of failing in production, and each test creates its own data.

## Steps

1. Read `notes/05-integration-testing-testcontainers.md`.
2. Check that Docker is installed and running on your machine. Run `docker ps` to confirm.
3. Create a test project and add the `Testcontainers.MsSql` package. Pin the SQL Server image version — a real pinned tag, for example `mcr.microsoft.com/mssql/server:2022-CU12-ubuntu-20.04`. (`2022-latest` is not pinned: it moves every month.)
4. Add a fixture that starts one SQL Server container per test class, runs migrations against it, and deletes the container when the class is done.
5. Write a test that saves an order through the real repository and reads it back. Check the total and the line count.
6. Write a test that saves an order with a bad value that the database must reject, and check that it fails with a database error, not a silent pass. Use the real database rule from note 05: the check constraint `CK_Product_Price_Positive` (`[Price] >= 0`) on `Product`, added with a migration (`dotnet ef migrations add AddPriceCheck`). Save a product with a negative price and check that `SaveChangesAsync` throws a `DbUpdateException`.
7. Write a second test class that uses the same fixture pattern. Check that the two classes do not share data: each one creates its own orders.
8. Run the full test suite twice in a row. Both runs must pass, with no order dependence.
9. Run the tests in CI if your repo has a pipeline, or write down what the CI runner needs (Docker installed) so the tests can run there.

## Acceptance criteria

- [ ] Tests run against a real SQL Server container, not the in-memory provider.
- [ ] The image version is pinned, not `latest`.
- [ ] One container is shared per test class, not one per test.
- [ ] The save-and-read test passes and checks the total.
- [ ] A database-level rejection is tested and fails loudly.
- [ ] Each test creates its own data and does not read another test's data.
- [ ] The suite passes twice in a row, in any order.
- [ ] `dotnet test` succeeds.

## My review checklist

- [ ] Is this test worth a container? Could it be a fast unit test instead?
- [ ] Does each test create its own data?
- [ ] Is the image version pinned?
- [ ] Is the container shared per class? One per test is slow for no reason.
- [ ] Does the suite clean up its containers?
- [ ] Do these tests run in CI, or only on one laptop?
