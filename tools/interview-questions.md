# Interview Questions — 30 Questions With Short Model Answers

Use these to test yourself after each level. Say the answer out loud before you read it. If you cannot explain it simply, you do not know it yet.

---

## Level 1 — Modern C# for Backend (Questions 1–6)

**1. What is the difference between a `record` and a `class`?**

A record compares by value: two records with the same data are equal. A class compares by reference: only the same object is equal. Use records for data that moves around, like DTOs. Use classes for things with behavior and changing state.

**2. When should you use `decimal` instead of `double`?**

Use `decimal` for money. It is exact. `double` is fast but not exact: `0.1 + 0.2` is not exactly `0.3` in `double`. Small errors in money become real losses.

**3. What does `async` / `await` do, and why do we need it?**

`await` pauses the method while it waits for slow work (database, HTTP), and frees the thread to serve other requests. Without it, one slow database call blocks one thread, and the server runs out of threads under load.

**4. Why is `.Result` dangerous on an async method?**

`.Result` blocks the thread until the task finishes. In ASP.NET Core there is no `SynchronizationContext`, so the classic deadlock does not happen — but it blocks a thread and can starve the thread pool under load. Always `await` instead.

**5. What is LINQ, and give one example.**

LINQ lets you filter, sort, and change lists with readable code. Example: `products.Where(p => p.Price < 100).OrderBy(p => p.Name).ToList()` — cheap products, sorted by name.

**6. What does `string?` mean?**

It means the string can be null. With nullable reference types on, the compiler warns you if you use it without checking. Check first, or use `??` to give a default value.

---

## Level 2 — ASP.NET Core (Questions 7–12)

**7. What is the difference between a Minimal API and a controller?**

A Minimal API defines the route and the logic in one line, with little code. A controller groups endpoints into a class, one method per action. Minimal APIs fit small services. Controllers fit big APIs with many endpoints and shared filters.

**8. What is dependency injection, and why do we use it?**

Instead of making its own tools (`new DbContext()`), a class asks for them in its constructor. The framework gives them. This makes code testable: in a test, you can give a `DbContext` with in-memory or SQLite options instead of the SQL Server one. (`DbContext` is a concrete class, not an interface — you do not fake it with an interface, you build it with different options.)

**9. What is middleware, and what order does it run in?**

Middleware is code that runs for every request, in a pipeline: exception handling, then routing, then authentication, then authorization, then your endpoint. Order matters — auth must run before the endpoint, or anyone can call it.

**10. What status code do you return when you create a thing?**

201 Created, with the new thing in the body and its URL in the `Location` header. 200 means "here is what you asked for", 201 means "I made something new".

**11. What is the difference between 401 and 403?**

401 means "I do not know who you are — log in." 403 means "I know who you are, and you are not allowed." A missing token is 401. A normal user calling an admin endpoint is 403.

**12. Where should validation happen?**

On the server, always. The client can check too, for a fast answer, but the server must check again, because anyone can send a request without using your client.

---

## Level 3 — EF Core and Data (Questions 13–18)

**13. What is the N+1 problem?**

One query gets a list (say, 100 orders), then one more query runs for each item (100 more queries to get each order's items). That is 101 queries. Fix it with `.Include()` to load related data in one query, or `.Select()` to take only the columns you need.

**14. What is a migration?**

A migration is a code file that describes a change to the database shape: add a table, add a column. You make it with `dotnet ef migrations add`, and apply it with `dotnet ef database update`. The database and the code stay in sync.

**15. What is the difference between `Find()` and `FirstOrDefault()`?**

`Find(id)` looks by primary key and checks the change tracker cache first, so it can be faster. `FirstOrDefault()` runs a query with any condition you give it. Use `Find` for a simple lookup by ID.

**16. Why do we use `AsNoTracking()` on read-only queries?**

EF Core normally tracks every row it loads, so it can save changes later. For read-only lists, tracking wastes memory and time. `AsNoTracking()` skips it and makes the query faster.

**17. How do you page a big list?**

`.OrderBy(...).Skip((page - 1) * size).Take(size)`. Page 1 skips 0 rows, page 2 skips `size` rows. Always sort first, or pages come back in random order. Always set a max page size, so no one asks for 100,000 rows at once.

**18. Why do money moves need a transaction?**

Because "take the money" and "reduce the stock" must happen together or not at all. If the first succeeds and the second fails, the data is wrong. A transaction wraps both: all succeed, or all roll back.

---

## Level 4 — Real Backend Skills (Questions 19–24)

**19. What is a JWT, in one sentence?**

A signed token with three parts (header, payload, signature) that proves who the caller is, without asking the database on every request.

**20. Why should an access token live only 15 minutes?**

Because a stolen token is dangerous until it dies. A short life limits the damage. For long sessions, use a refresh token to get a new access token.

**21. Where should you store a JWT in a browser app, and where should you never store it?**

Best: an `httpOnly` cookie, which JavaScript cannot read. OK: in memory. Never in `localStorage` — any script on the page can steal it. Never in the URL — URLs end up in logs.

**22. When should you cache, and when should you not?**

Cache data that rarely changes and is read often, like categories. Do not cache data that changes every second (stock, balance) or data that belongs to one user under a shared key. And never cache if you cannot say when the copy dies.

**23. What is rate limiting, and why does an API need it?**

Rate limiting counts requests per user or IP and blocks the ones over the limit (429). It stops abuse, accidents (a loop that calls you 10,000 times), and one bad client from slowing everyone down.

**24. What do you check before you accept a file upload?**

File type (real type, not just the extension), file size, and the file name (no `../` path tricks). Store files outside the web root, with a random name, never the name the user gave you.

---

## Level 5 — Architecture and Production (Questions 25–30)

**25. What is Clean Architecture, in one sentence?**

The business rules live in the center and depend on nothing. The database, the API, and the framework live outside and depend on the center — never the other way around.

**26. What is CQRS?**

Command Query Responsibility Segregation: reads and writes use different paths. Writes go through commands that change data. Reads go through queries built for speed, often from a simple read model. It fits systems where reads and writes have very different needs.

**27. Why do we write tests? Name the three levels of the testing pyramid.**

Tests catch bugs before users do, and they let you change code without fear. The pyramid: many fast unit tests at the bottom, fewer integration tests in the middle (API + real database), and a few slow end-to-end tests at the top.

**28. What is the difference between logging and metrics?**

Logs answer "what happened, and to whom" (one order failed, here is why). Metrics answer "how much, how often" (200 requests per second, 5% errors). You need both: logs to find the bug, metrics to see the fire.

**29. What does Docker give you that `dotnet run` does not?**

The same environment everywhere: same database, same Redis, same versions. "It works on my machine" stops being an excuse — in the Level 5 capstone (ecommerce-api), dev, test, and production run the same image.

**30. A user reports "the site is slow". What do you check first?**

First, I make the slowness visible: I log slow queries and turn on request timing and metrics — without logging or metrics I am only guessing. Then I ask: slow for everyone or one user? Slow on one page or all pages? Then I check, in order: the slow query log, the N+1 queries, the cache hit rate, and the server CPU and memory. Measure before you guess. Fix the slowest real thing, not the thing you suspect.
