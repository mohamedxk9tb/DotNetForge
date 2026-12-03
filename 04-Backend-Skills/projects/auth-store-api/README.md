# auth-store-api

A small store API that puts Level 4 together: JWT login (rate-limited), role checks, a cached product list with invalidation on update, and a safe product image upload with a download endpoint.

## What It Does

- `POST /login` — log in, get a JWT token (15 minutes). Rate-limited: 5 tries per minute per IP, `429` with a `Retry-After` header over the limit.
- `GET /me` — show who I am, from the token. Login required.
- `GET /products` — cached product list, one page at a time, with an `X-Cache: HIT` / `MISS` header. First request reads the list, second reads the cache.
- `POST /products` — Admin only. Clears the cache.
- `PUT /products/{id}` — Admin only. Clears the cache. The id in the URL wins: a different id in the body is rejected with `400`.
- `DELETE /products/{id}` — Admin only. Clears the cache.
- `POST /products/{id}/image` — Admin only. Safe image upload: JPG/PNG only, max 2 MB, magic bytes checked, GUID name, stored outside `wwwroot`. The product must exist first.
- `GET /products/{id}/image` — download the product image with the right content type. Login required.
- `GET /orders/{id}` — owner or Admin only.
- `POST /orders` — create an order fast (201). I save the order, enqueue the confirmation email, and return at once. The email runs in the background worker (`EmailWorker`), with up to 3 tries. Order 999 fails the first try on purpose, so I can watch a retry in the logs.

Demo users (learning only). I set them with User Secrets — no password lives in this repo:

| User | Password | Role |
| --- | --- | --- |
| admin | from User Secrets | Admin |
| sara | from User Secrets | User |

Demo orders: order 1 belongs to sara (user id `2`), order 2 belongs to admin (user id `1`).

## How to Run

You need the .NET 10 SDK and the 7 User Secrets below. A plain `dotnet run` with no setup throws at startup — the app needs its secret and demo users from User Secrets, and it has no "no setup" mode:

```bash
cd 04-Backend-Skills/projects/auth-store-api
dotnet run
```

The API runs on `http://localhost:5000` by default (check the console output for the exact port). Use that port in the curl commands below.

`appsettings.json` ships no secret. I set the JWT secret and the demo users with User Secrets before the first run — the app throws at startup if any of them is missing:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "a-long-random-dev-secret-at-least-32-chars"
dotnet user-secrets set "Jwt:Issuer" "DotNetForge"
dotnet user-secrets set "Jwt:Audience" "DotNetForge-Api"
dotnet user-secrets set "DemoUsers:Admin:UserName" "admin"
dotnet user-secrets set "DemoUsers:Admin:Password" "admin123"
dotnet user-secrets set "DemoUsers:Sara:UserName" "sara"
dotnet user-secrets set "DemoUsers:Sara:Password" "sara123"
dotnet run
```

User Secrets override `appsettings.json`. The demo passwords are hashed in memory at startup with `PasswordHasher` and checked with `VerifyHashedPassword` — I never compare a password with `==`, and no plain-text password lives in code or config. I use `admin123` and `sara123` here because they are the demo passwords the `.http` file in `tools/api-testing/auth-api.http` sends. They are learning-only demo values — never use them in a real app.

For Redis in production, first add the package, then replace `AddDistributedMemoryCache()` in `Program.cs` with `AddStackExchangeRedisCache()` and set `Redis:Connection` in config. The cache API code stays the same; the version counter must live in the shared store (Redis) before invalidation works across instances — cross-instance staleness is capped only by the 60s TTL.

```bash
dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis
```

## How to Test with curl

Login as admin and save the token. I use the demo password I set with User Secrets:

```bash
curl -X POST http://localhost:5000/login \
  -H "Content-Type: application/json" \
  -d '{"userName":"admin","password":"<the password I set>"}'
```

Copy the `token` value from the response, then use it:

```bash
# Who am I?
curl http://localhost:5000/me \
  -H "Authorization: Bearer <TOKEN>"

# Product list: first call is a miss, second is a hit
curl http://localhost:5000/products
curl http://localhost:5000/products
curl -i http://localhost:5000/products | grep -i x-cache

# Upload a product image as Admin (real JPG/PNG, under 2 MB)
curl -X POST http://localhost:5000/products/1/image \
  -H "Authorization: Bearer <TOKEN>" \
  -F "file=@photo.jpg"

# Download it back
curl http://localhost:5000/products/1/image \
  -H "Authorization: Bearer <TOKEN>" -o photo-back.jpg

# Create a product as Admin (201)
curl -X POST http://localhost:5000/products \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"id":4,"name":"Monitor","price":199.99}'

# Try the same create as sara (User) - must get 403
# Try with no token - must get 401
# Read order 1 as sara (200), read order 2 as sara (403)

# Create an order as sara: returns 201 at once, the email runs after it
curl -X POST http://localhost:5000/orders \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"total":25.50,"email":"sara@example.com"}'

# Order 999 fails the first email try on purpose: watch the console log
# "Email try 1 ... failed", a 2-second wait, then "Email sent for order 999"
curl -X POST http://localhost:5000/orders \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"id":999,"total":10.00,"email":"sara@example.com"}'

# Order 998 always fails: after 3 tries it lands in the dead-letter queue.
# Wait about 10 seconds, then read it back as admin (reading only peeks —
# acknowledge it with POST /admin/dead-letters/998/acknowledge after you fix the cause).
curl -X POST http://localhost:5000/orders \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"id":998,"total":10.00,"email":"sara@example.com"}'

curl http://localhost:5000/admin/dead-letters \
  -H "Authorization: Bearer <ADMIN_TOKEN>"
```

## How to Test with a .http File

Create a file named `test.http` next to the project. I use the demo password I set with User Secrets in the login request:

```http
@base = http://localhost:5000
@token = <paste-token-here>

POST {{base}}/login
Content-Type: application/json

{"userName":"admin","password":"<the password I set>"}

###
GET {{base}}/me
Authorization: Bearer {{token}}

###
GET {{base}}/products

###
POST {{base}}/products
Authorization: Bearer {{token}}
Content-Type: application/json

{"id":4,"name":"Monitor","price":199.99}
```

In Visual Studio Code, the REST Client extension can run this file. In Visual Studio, `.http` files run directly.

## Security Warnings

- **Demo only.** Demo users come from User Secrets, and their passwords are hashed in memory at startup. A real app must store users in a database with a strong hash, never a plain password.
- **Never commit a real secret.** The JWT secret must come from User Secrets in development and from env vars in production. `appsettings.json` ships no secret at all. The app throws `InvalidOperationException` at startup if `Jwt:Key` is missing or shorter than 32 characters.
- **Short token life.** Tokens live for 15 minutes. There are no refresh tokens here. A real app needs refresh tokens with rotation and a revoke plan — see note 01. I never store a token in `localStorage`.
- **Never log a token.** Do not log the full token, and do not put a token in a URL.
- **Cache is not a database.** The product list in memory is demo data. The cache is only a fast copy. The real data source must be a database in production.
- **Login is rate-limited (5 tries per minute per IP).** Background jobs run in this project: `POST /orders` saves the order and enqueues an `EmailJob`; `EmailWorker` sends it with up to 3 tries (2 seconds, then 4 seconds), logs each try, and after the third failure the job lands in the dead-letter queue, which I peek at with `GET /admin/dead-letters` (admin only; reading never clears it — I acknowledge an entry with `POST /admin/dead-letters/{id}/acknowledge` after I fixed its cause). Order 999 fails the first try on purpose, so I can watch a retry in the logs; order 998 always fails, so I can watch a job land in the dead-letter queue. Jobs live only in memory: a restart loses queued jobs, so I never use this for money-critical work — for that I use Hangfire or a message queue.

## 5 Decisions I Made

1. **JWT with a 15-minute life, secret from config only.** A stateless token works across many servers, and a short life limits the damage if a token leaks. The secret is never in code, so it can change per environment without a code change. Demo passwords are hashed in memory at startup with `PasswordHasher` and checked with `VerifyHashedPassword`, never compared as plain text.

2. **Role check on the server, plus ownership check for orders.** `RequireAuthorization("AdminOnly")` runs before the handler, so a forgotten check inside the handler cannot open an admin endpoint. For orders, the role alone is not enough: a User can read only their own order, checked against the user id from the signed token, never from client input.

3. **Cache with `IDistributedCache` and invalidation on every write.** The code uses an interface, so local work uses in-memory cache and production uses Redis with the cache API code unchanged — the version counter lives in the shared store, so invalidation works across instances. Every write clears the `products:all` key, so a price change shows at once. A 60-second expiry is a safety net: even if a clear is missed, stale data lasts at most one minute. The list endpoint caches one page of DTOs at a time, answers `X-Cache: HIT` / `MISS` so I can see the cache working, and falls back to the source when the cache is down. A short lock stops a stampede: only one request rebuilds a page.

4. **Thread-safe demo store, and uploads that check first.** Products and orders live in a `ConcurrentDictionary`, not a shared `List`, because many requests read and write them at the same time. A `PUT` with a different id in the body than in the URL is rejected instead of silently saving the wrong product. An image upload checks that the product exists before it accepts any file, and the file is served back only through a controlled download endpoint with the right content type.

5. **Order emails run in a background worker, not in the request.** `POST /orders` saves the order and enqueues an `EmailJob` in a bounded `Channel` (100 jobs, the writer waits when it is full), then returns `201` at once. `EmailWorker` sends each email with up to 3 tries, waits 2 seconds then 4 seconds, and logs every try; after the third failure the job lands in the dead-letter queue, which I peek at with `GET /admin/dead-letters` (admin only; reading never clears it — I acknowledge an entry with `POST /admin/dead-letters/{id}/acknowledge` after I fixed its cause). A shutdown cancels the token, and the worker rethrows `OperationCanceledException` instead of logging a fake retry. The queue is in memory, so a restart loses queued jobs — that is fine for learning, and it is why I never use this shape for money-critical work.
