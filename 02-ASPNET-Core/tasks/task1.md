# Task 1 — Build the Same API Twice

**Note:** 01 — Minimal API vs Controller

## Goal

Build one tiny API two ways: first as a Minimal API, then as a controller. Compare them with your own hands, not with theory. Decide which style you prefer for a small service, and write down why.

## Steps

1. Create a new folder `task1` and run `dotnet new web -n Task1Api` inside it.
2. In `Program.cs`, add a Minimal API with two endpoints:
   - `GET /books` returns a list of 3 books (id, title, author).
   - `POST /books` accepts `{ "title": "...", "author": "..." }`, checks the title is not empty, and returns 201 with the created book.
3. Run the app. Test both endpoints with `curl`. Write down the status codes you get.
4. Now add a controller: create `BooksController.cs` with the same two endpoints, using `[ApiController]`, `[Route("api/books")]`, `[HttpGet]`, and `[HttpPost]`. Before that works, I must wire controllers up in `Program.cs` — the `dotnet new web` template does not include this, so without it every request to `/api/books` returns 404:
   ```csharp
   builder.Services.AddControllers(); // right after CreateBuilder(args)

   app.MapControllers();              // right after Build()
   ```
5. Run the app again. Test the controller endpoints with `curl`. If `/api/books` still returns 404, I check first that I added both lines above. Compare the code: count the lines of each version.
6. Delete one version. Keep the style you would choose for a small service, and write 5 lines in a `decision.md` file explaining your choice.

## Acceptance Criteria

- [ ] Both versions run and answer `curl` calls.
- [ ] `POST /books` with an empty title returns 400.
- [ ] `POST /books` with a valid title returns 201 with the created book.
- [ ] `GET /books` returns the 3 books.
- [ ] `decision.md` exists and gives a real reason, not "I liked it more."

## My Review Checklist

- [ ] Is `Program.cs` thin, or did the Minimal API version grow too big?
- [ ] Are the status codes right (201 for create, 400 for bad input)?
- [ ] Is the response shape the same in both versions?
- [ ] Is there duplicated code between the two versions? Where would you put the shared logic?
- [ ] Would a new teammate find the endpoints fast in the version you kept?
