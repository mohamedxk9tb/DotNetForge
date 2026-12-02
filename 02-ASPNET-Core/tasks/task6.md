# Task 6 — Design a Clean REST API

**Note:** 06 — API Design

## Goal

Design and build a small REST API for a library: books and authors. Practice nouns in URLs, the right status codes, pagination, and versioning — and fix a bad API on purpose.

## Steps

1. On paper (or in a `design.md` file), write the routes for books and authors first, before any code:
   - List books, get one book, create a book, update a book, delete a book.
   - Same for authors. Use `/api/v1/` as the prefix.
2. Now write the bad version first: create endpoints named `/getBooks`, `/createBook`, `/deleteBookById`. Run them. Write down what feels wrong.
3. Rewrite them the REST way with a `MapGroup("/api/v1/books")` and the same for authors. Delete the bad routes.
4. Add pagination to `GET /api/v1/books`: accept `?page=1&pageSize=10`, default page 1 and page size 10. Clamp the values: `page = Math.Max(page, 1)` and `pageSize = Math.Clamp(pageSize, 1, 50)`. A negative `pageSize` must never reach `Take(-1)` — that throws and returns a 500. Return the page of books plus the total count.
5. Add the right status codes: 200 for read, 201 for create, 204 for delete, 400 for bad input, 404 for a missing book.
6. Add a second version: `GET /api/v2/books` that returns the same books plus a new field `publishedYear`. Keep v1 working exactly as before.
7. Test every endpoint with `curl`. Write the full route table in the README of your task folder.

## Acceptance Criteria

- [ ] The route table is written before the code, in `design.md`.
- [ ] No URL contains a verb like `get`, `create`, or `delete`.
- [ ] Pagination works: `?page=2&pageSize=2` returns the second page.
- [ ] `pageSize=100` is capped at 50, and `pageSize=-5` is clamped to 1 instead of returning a 500.
- [ ] v1 still works after v2 is added, with the old shape unchanged.
- [ ] Delete returns 204 with an empty body.

## My Review Checklist

- [ ] Are the routes nouns, with verbs in the HTTP method?
- [ ] Does every list endpoint paginate?
- [ ] Is the version in the URL, not hidden in a header?
- [ ] Is the error shape the same as in task 5?
- [ ] Could a new client use this API from the route table alone, without asking you?
