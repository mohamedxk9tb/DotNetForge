# HTTP Status Codes — Cheat Sheet

Use the right code. The client reads the code before it reads your message.

## 2xx — Success

| Code | Name | When to use it |
|---|---|---|
| 200 | OK | GET worked. PUT/PATCH worked. The thing is in the body. |
| 201 | Created | POST made a new thing. Return it, with its `Location` header. |
| 204 | No Content | DELETE worked, or PUT worked and there is nothing to return. |

## 3xx — Redirect

| Code | Name | When to use it |
|---|---|---|
| 301 | Moved Permanently | The URL moved forever. Old links should update. |
| 302 | Found | Temporary move. Rare in APIs. |
| 304 | Not Modified | The client already has the fresh copy (caching). |

## 4xx — Client Error (the caller did something wrong)

| Code | Name | When to use it |
|---|---|---|
| 400 | Bad Request | The body is invalid: missing field, wrong type, bad value. |
| 401 | Unauthorized | No token, or the token is bad/expired. The caller must log in. |
| 403 | Forbidden | Logged in, but not allowed. A normal user cannot delete another user. |
| 404 | Not Found | The ID does not exist. A short generic message is fine ("Product not found"); do not leak internals. |
| 405 | Method Not Allowed | The route exists, but not for this verb (`DELETE` on a read-only route). |
| 409 | Conflict | The request fights the current state: duplicate email, already paid order. |
| 422 | Unprocessable Entity | The shape is fine, but the rules say no (e.g. end date before start date). |
| 429 | Too Many Requests | Rate limit hit. Tell the client when to retry (`Retry-After`). |

## 5xx — Server Error (we did something wrong)

| Code | Name | When to use it |
|---|---|---|
| 500 | Internal Server Error | Something broke on our side. Log it. Do not leak details to the client. |
| 502 | Bad Gateway | A service we call (payment, email) gave a bad answer. |
| 503 | Service Unavailable | We are down or overloaded. Temporary. |
| 504 | Gateway Timeout | A service we call took too long. |

## The Rules That Matter

1. **401 vs 403:** 401 = "I do not know who you are." 403 = "I know who you are, and the answer is no."
2. **404 vs 400:** a bad ID format (like `abc` for a number) is 400 — but only if you do not use a route constraint. With a `:int` constraint (`/products/{id:int}`), `abc` never reaches your code: the route does not match and ASP.NET Core returns 404 with an empty body. A good ID that does not exist is 404.
3. **Never return 200 with an error inside the body.** The code IS the result.
4. **Never return 500 for a client mistake.** 500 means our bug, not theirs.
5. **Always return the same error shape.** Example: `{ "Error": "Product not found" }`. For validation errors, add `Errors`: `{ "Error": "Validation failed.", "Errors": { "Name": ["Name is required."] } }`. PascalCase keys, no `code` field — the same shape in every note, every example, and every project.
6. **On 201, set the `Location` header** to the URL of the new thing.
