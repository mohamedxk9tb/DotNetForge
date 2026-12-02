# Easy Problems — Level 2

Solve these after reading notes 01–06. Each one is small. If you get stuck for more than 20 minutes, read the hint, then try again.

---

## Problem 1 — Hello, Named

**Story:** Your friend wants a tiny API that greets people by name. No database, no login, just a greeting.

**Goal:** Build a Minimal API with `GET /hello/{name}` that returns `{ "message": "Hello, {name}!" }` with status 200.

**Hints:**
- Use `app.MapGet` with a route parameter `{name}`.
- Return the answer with `Results.Ok`.
- Test with `curl http://localhost:5000/hello/Ali`.

---

## Problem 2 — The Empty Title

**Story:** Your todo app saves todos with empty titles. Users complain that their list is full of blank rows.

**Goal:** Add `POST /todos` that returns 400 with `{ "Error": "Title is required." }` when the title is empty or only spaces, and 201 with the created todo when the title is fine.

**Hints:**
- Check the title with `string.IsNullOrWhiteSpace`.
- Return `Results.BadRequest` for the bad case and `Results.Created` for the good case.
- The 201 response should include the new todo and its URL.

---

## Problem 3 — Find It or Say So

**Story:** Your API has a list of 3 books in memory. A client asks for a book that does not exist, and your API crashes instead of answering.

**Goal:** Add `GET /books/{id}` that returns the book with 200 when it exists, and 404 with `{ "Error": "Book {id} was not found." }` when it does not.

**Hints:**
- Keep the books in a `List<Book>` in memory.
- Use `FirstOrDefault` to find the book by id.
- Check for `null` before you return. A missing book is a 404, not a crash.

---

## Problem 4 — One Log Line Per Request

**Story:** Your API is slow sometimes, but you have no idea which endpoint is slow. You need one log line per request with the time it took.

**Goal:** Add middleware that logs the method, the path, the status code, and the time in milliseconds for every request.

**Hints:**
- Start a `Stopwatch` before `await next(context)`.
- Log after `next` returns, so you measure the full request.
- Use `ILogger` with placeholders: `"{Method} {Path} -> {StatusCode} in {ElapsedMs} ms"`.

---

## Problem 5 — The Config Switch

**Story:** Your app says "Welcome to Dev Shop" everywhere, even in production. The shop name should come from config, not from code.

**Goal:** Create a `ShopOptions` class with a `Name` property, bind it to a `"Shop"` section in `appsettings.json`, and make `GET /shop` return the name from config. Change the name in the JSON file and prove the endpoint returns the new name without changing any C# code.

**Hints:**
- Bind with validation, like note 04: `builder.Services.AddOptions<ShopOptions>().Bind(builder.Configuration.GetSection("Shop")).ValidateDataAnnotations().ValidateOnStart()` — and put `[Required]` on `Name`, so a missing name fails at startup instead of silently.
- Inject `IOptions<ShopOptions>` into the endpoint and read `.Value`.
- Restart the app after you change the JSON file.
