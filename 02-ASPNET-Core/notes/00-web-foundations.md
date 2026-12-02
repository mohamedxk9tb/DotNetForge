# 00 — Web Foundations: HTTP, Status Codes, JSON, and curl

## TL;DR

An API call is one HTTP request and one HTTP response. The request has a method, a URL, headers, and an optional body. The response has a status code and a body, usually JSON. I call APIs with `curl` from the terminal, or with the ready-made `.http` files in this repo.

## The request and the response

When my browser or my app talks to an API, it sends an HTTP request. The request has four parts. The method says what I want to do. The URL says which thing I want. The headers carry small facts, like the format I accept. The body carries data, only when I send something, like a new todo.

The server answers with an HTTP response. The response has two parts I read first: the status code, a number that says what happened, and the body, usually JSON, with the data or the error.

The method is the verb, the URL is the noun. I read with `GET`, I create with `POST`, I replace with `PUT`, I remove with `DELETE`. A URL names a thing: `/todos` is the list, `/todos/11111111-1111-1111-1111-111111111111` is one todo. No verb lives in the URL: I never write `/getTodos` or `/createTodo`.

## Status codes

I read the status code before I read the body. Three groups cover almost everything. A code starting with 2 means it worked: `200` means "done, here is the answer", `201` means "created, here is the new thing", `204` means "done, nothing to send back". A code starting with 4 means my request was wrong: `400` means "bad input, fix the request", `404` means "that thing does not exist". A code starting with 5 means the server failed: `500` means "something broke on the server, try again later". When a call fails, the status code tells me whose side the problem is on: 4 means I fix my request, 5 means I read the server log.

## JSON

JSON is the body format: plain text with braces, keys, and values. An object is braces with named fields, like `{"title": "Buy milk", "priority": 1}`. A list is square brackets. A string sits in quotes, a number has no quotes, `true` and `false` are lowercase, and `null` means "no value". The server reads the JSON body into a record, and it writes the answer back as JSON. I never guess the shape: the endpoint tells me which fields it wants, and the error shape tells me which field was wrong.

## Calling an API with curl

`curl` is a small terminal tool that sends one HTTP request and prints the answer. A plain `curl http://localhost:5000/todos` sends a `GET` and prints the body. To send data I add the method, a header that says the body is JSON, and the body itself: `curl -X POST http://localhost:5000/todos -H "Content-Type: application/json" -d '{"title": "Buy milk"}'`. The flag `-v` shows the status line and the headers too, so I can see the status code and any header like `X-Request-Id`. I read the status line first, then the body: a `201` with the created todo means the create worked, a `400` with an error message means my body was wrong.

## The ready-made `.http` files

I do not have to type `curl` every time. This repo has ready-made request files in `tools/api-testing/`: `todo-api.http` for Level 2, `store-api.http` for Level 3, `auth-api.http` for Level 4, and `ecommerce-api.http` for Level 5. I open one in VS Code with the REST Client extension, start the matching project, and press Send above a request. Each file has one request per endpoint, so it is also a list of every endpoint the project has. When a task says "test with curl", I can use the matching `.http` file instead — same requests, no typing.

> 💡 **Why this matters:** every API I call and every API I build speaks this shape: method, URL, status code, JSON body. Once I read it here, I can read any endpoint in this repo — and any API outside it — the same way.

> ⚠️ **Watch out:** a `200` with an error inside the body is a lie: the code is the result, so a success code must never carry a failure. And a URL never holds a verb — `/getTodos` is a remote procedure call wearing an HTTP costume.

> 📌 **Remember:** I read the status code first, then the body. A `201` means the thing was created. A `400` means my request was wrong. A `404` means the thing does not exist. The body only explains the number.

---

← Previous: [Pattern Matching](../../01-CSharp-for-Backend/notes/06-pattern-matching.md) | [Next: Minimal API vs Controller →](01-minimal-api-vs-controller.md) | [↑ Level contents](../README.md)
