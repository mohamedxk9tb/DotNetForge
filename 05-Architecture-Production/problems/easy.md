# Easy Problems — Level 5

Solve each one with code. Short story first, then the goal. Hints only, no full solution.

## 1. The Leaky Order

**Story:** Your friend's shop API has one controller that checks the price, saves to the database, and sends the confirmation email, all in one method. When the email service is down, the order is not saved either.

**Goal:** Split the controller so the order rule lives in one place, the database code lives in one place, and the email code lives in one place. The order must be saved even if the email fails (log the email error instead of failing the order).

**Hints:** Make an `Order` class with an `AddLine` method. Make an `IOrderRepository` interface. Make the controller call a handler, not the database. Think: what should happen first, saving or emailing?

## 2. The Slow Product List

**Story:** The admin page lists 50 products. It takes 4 seconds to load. You look at the logs: the code loads the products, then for each product it makes one more query to load its category name.

**Goal:** Change the code so the page makes 2 queries in total, not 51. Keep the same output.

**Hints:** This is the N+1 problem. Load all categories in one query first, then match them in memory with a dictionary. Count the queries before and after.

## 3. The Missing Test

**Story:** A discount bug came back for the third time. Each time someone fixed it by hand and shipped it. Each time it returned a month later.

**Goal:** Write xUnit tests for a `TotalWithDiscount` method that prove the discount works and that bad input is rejected. Add one test that reproduces the exact bug: a 50 percent discount on a price of 99 with quantity 3.

**Hints:** Use `[Fact]` for single cases and `[Theory]` with `[InlineData]` for the bad inputs. Compute the expected value by hand before you write the test. A test that only checks the happy path is half a test.

## 4. The Broken Deploy

**Story:** You deployed the API to a test server. It crashed on startup with a confusing error. After an hour, you found the problem: the connection string was missing, and the app only failed when the first user made a request.

**Goal:** Add a startup check that throws a clear error at startup when the connection string is missing in production, and add a `/health` endpoint that returns `{ "status": "healthy" }`.

**Hints:** Check the config in `Program.cs` before `app.Run()`. Only enforce the check in production, so local dev stays easy. Test it by running the app with no connection string set.

## 5. The Read That Writes

**Story:** A developer added a "views" counter to the product details page. Every time someone views a product, the read endpoint updates the counter in the database. Now the page is slow, and the cache never works.

**Goal:** Split the code into a Query that only reads the product, and a separate Command that updates the views counter. The Query must not change any data.

**Hints:** Make a `GetProductByIdQuery` and an `IncrementProductViewsCommand` with separate handlers. Ask: does the counter need to update on every view, or can it update in the background? What happens if the counter update fails?
