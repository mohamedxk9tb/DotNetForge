# Todo API — Level 2 Project

A complete Minimal API Todo app. In-memory store, validation, proper status codes, one error shape, and logging. No database. No login. Just clean backend basics, done right.

## How to Run

```bash
cd 02-ASPNET-Core/projects/todo-api
dotnet run
```

The API listens on `http://localhost:5000` by default (check the terminal output for the exact port). If the port is different, use that port in the examples below.

## Endpoints

| Method | Route | Success | Failure |
| --- | --- | --- | --- |
| GET | `/api/v1/todos?page=1&pageSize=10` | 200 + one page + total count | — |
| GET | `/api/v1/todos/{id}` | 200 + one todo | 404 `{ "Error": "Todo {id} was not found." }` |
| POST | `/api/v1/todos` | 201 + created todo | 400 validation error |
| PUT | `/api/v1/todos/{id}` | 200 + updated todo | 400 validation error, 404 not found |
| DELETE | `/api/v1/todos/{id}` | 204 (empty body) | 404 `{ "Error": "Todo {id} was not found." }` |

`GET /api/v1/todos` paginates: `page` defaults to 1, `pageSize` defaults to 10 and is clamped to 1–50, so `pageSize=-5` or `pageSize=1000` never breaks the query. The response is `{ "Items": [...], "Total": 3, "Page": 1, "PageSize": 10 }`.

## Try It with curl

Create a todo:

```bash
curl -X POST http://localhost:5000/api/v1/todos \
  -H "Content-Type: application/json" \
  -d '{"title": "Learn Minimal APIs"}'
```

List all todos:

```bash
curl http://localhost:5000/api/v1/todos
```

Get one todo (use the id from the create response):

```bash
curl http://localhost:5000/api/v1/todos/<id>
```

Update a todo:

```bash
curl -X PUT http://localhost:5000/api/v1/todos/<id> \
  -H "Content-Type: application/json" \
  -d '{"title": "Learn Minimal APIs", "isDone": true}'
```

Delete a todo:

```bash
curl -X DELETE http://localhost:5000/api/v1/todos/<id>
```

Try bad input and watch the error shape:

```bash
curl -X POST http://localhost:5000/api/v1/todos \
  -H "Content-Type: application/json" \
  -d '{"title": ""}'
```

I get 400 with:

```json
{ "Error": "Validation failed.", "Errors": [ { "Field": "Title", "Message": "Title is required." } ] }
```

## Files

| File | What it is |
| --- | --- |
| `Program.cs` | The app: middleware, route group, all 5 endpoints, validation helper |
| `Todo.cs` | The `Todo` record and the two request records with validation rules |
| `TodoStore.cs` | The in-memory store, thread-safe with `ConcurrentDictionary` |
| `appsettings.json` | Logging levels and the page-size defaults (10) and cap (50) |

## 3 Decisions I Made

1. **One error shape everywhere.** Every failure returns `{ "Error": "..." }`, and validation adds an `Errors` list. A client writes one error handler, not five. A stack trace never reaches a client — the error middleware logs the full exception on the server and sends only a short message.

2. **The store is a singleton, on purpose.** The `TodoStore` holds the app's data, not one user's data, so sharing one instance across all requests is correct — like a tiny database. It uses `ConcurrentDictionary`, so two requests at the same time cannot corrupt it. A per-user cart would need a store keyed by user id instead; a scoped service would not do it, because the next request gets a new instance and the cart would be empty.

3. **`Program.cs` stays thin.** Endpoints only do HTTP work: validate, call the store, map the result to a status code. All storage logic lives in `TodoStore`. When a database replaces the in-memory store, only `TodoStore` changes — the endpoints stay the same.
