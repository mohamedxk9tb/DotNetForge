# Medium Problems — Level 5

Solve each one with code. Short story first, then the goal. Hints only, no full solution.

## 1. The Dashboard That Broke Orders

**Story:** The admin dashboard needs a fast list of orders with customer names and totals. The team changed the shared Order model to make the dashboard query faster. Order creation broke the same day, because the same model served both sides.

**Goal:** Build a CQRS Lite split for orders: a `CreateOrderCommand` with its handler and rules, and a `ListOrdersQuery` that returns a paged list of `OrderSummaryDto` objects. The dashboard change must not be able to break order creation.

**Hints:** The read DTO should have only the fields the dashboard shows. Add paging with a max of 50, with an `OrderBy` first — paging without an order is not stable. Write a test that creates an order through the Command, then reads it through the Query. What should the Command return: the full order, or just the Id?

## 2. The Database Swap

**Story:** Your team wants to move from SQL Server to PostgreSQL. The Domain and the controllers both use SQL Server types directly. The team estimates the move will take three weeks and will break half the tests.

**Goal:** Refactor a small shop module so the Domain has no database code at all, and the database code lives behind one `IOrderRepository` interface. Prove the swap is possible by writing a second, in-memory implementation of the same interface and running the same tests against both.

**Hints:** Search the Domain for `Sql`, `DbContext`, and `Entity`. Move every match to Infrastructure. The tests should not know which repository they use. Think about mapping: does the Domain Order need to be the same class as the database entity? No — I keep a separate `OrderEntity` in Infrastructure and convert in the repository (see note 01). The minimum that counts as done: the Domain has no EF Core types, and the same tests pass against both the in-memory repository and the real one.

## 3. The Launch Day Meltdown

**Story:** On launch day, 1000 users open the shop at once. The product list times out. The logs show nothing useful. The team adds more servers, but the list is still slow. Two days later, someone finds a missing index on the product category column.

**Goal:** Build a small API with a timing middleware (one log line per request with time and status), a paged product list, and a slow query you can measure. Find the slow part with measurement, fix it, and show the before and after times.

**Hints:** Seed the data with at least 10,000 products. Measure first, change one thing, measure again. Print the SQL with `ToQueryString()` (Level 3, note 06) and read it, not just the C# code. What would you log so that the next slow endpoint is easy to find? The minimum that counts as done: the list is paged with an `OrderBy`, the slow query is named with before and after times, and the fix is one change (for example, the missing index).

## 4. The Container That Lost the Data

**Story:** A shop API runs in Docker. Users upload product images, and the API saves them inside the container. Every deploy deletes all the images. The team also discovers the production password in the Docker image history.

**Goal:** Fix the deployment: move uploads out of the container (use a mounted volume or object storage), move the secret to an environment variable, and write a multi-stage Dockerfile with a version tag and a non-root user. Document the rollback command.

**Hints:** Containers are disposable: anything written inside one is temporary. Check the image with `docker history` to see what leaked. What should `.dockerignore` exclude? How would you roll back to the previous tag in one command? The minimum that counts as done: uploads live outside the container — one `-v` example is enough, for example `docker run -v shop-uploads:/app/uploads ...`; the secret is an environment variable; and the Dockerfile is multi-stage, with a version tag and a non-root user.

## 5. The Silent Failure

**Story:** Orders fail in production for a week before anyone notices. The app logs errors, but no one reads the logs. There is no health check, no alert, and no backup. When the team finally looks, the last backup is three months old and does not restore.

**Goal:** Build a production readiness pack for a small API: a startup config check, a `/health` endpoint, a short launch checklist (config, data, reliability, security, release), a rollback plan with a real version tag, and a backup-and-restore test you actually run.

**Hints:** Start from note 06. Make each checklist item a yes-or-no check. Test the backup by restoring it on a test machine, not by trusting that the file exists. Who is on call, and what is the first command they run when `/health` fails? The minimum that counts as done: the backup is a copy of the SQLite file, and the restore test copies it back and starts the API against it.
