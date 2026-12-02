# auth-store-api

A small store API that puts Level 4 together: JWT login, role checks, and a cached product list with invalidation on update.

## What It Does

- `POST /login` — log in, get a JWT token (15 minutes).
- `GET /me` — show who you are, from the token. Login required.
- `GET /products` — cached product list. First request reads the list, second reads the cache.
- `POST /products` — Admin only. Clears the cache.
- `PUT /products/{id}` — Admin only. Clears the cache.
- `DELETE /products/{id}` — Admin only. Clears the cache.
- `GET /orders/{id}` — owner or Admin only.

Demo users (learning only). I set them with User Secrets — no password lives in this repo:

| User | Password | Role |
| --- | --- | --- |
| admin | from User Secrets | Admin |
| sara | from User Secrets | User |

Demo orders: order 1 belongs to sara (user id `2`), order 2 belongs to admin (user id `1`).

## How to Run

You need the .NET 10 SDK. The project file is already in this folder, so just run it:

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
dotnet user-secrets set "DemoUsers:Admin:UserName" "admin"
dotnet user-secrets set "DemoUsers:Admin:Password" "admin123"
dotnet user-secrets set "DemoUsers:Sara:UserName" "sara"
dotnet user-secrets set "DemoUsers:Sara:Password" "sara123"
dotnet run
```

User Secrets override `appsettings.json`. The demo passwords are hashed in memory at startup with `PasswordHasher` and checked with `VerifyHashedPassword` — I never compare a password with `==`, and no plain-text password lives in code or config. I use `admin123` and `sara123` here because they are the demo passwords the `.http` file in `tools/api-testing/auth-api.http` sends. They are learning-only demo values — never use them in a real app.

For Redis in production, replace `AddDistributedMemoryCache()` in `Program.cs` with `AddStackExchangeRedisCache()` and set `Redis:Connection` in config. No other code changes.

## How to Test with curl

Login as admin and save the token. Use the demo password you set with User Secrets:

```bash
curl -X POST http://localhost:5000/login \
  -H "Content-Type: application/json" \
  -d '{"userName":"admin","password":"<the password you set>"}'
```

Copy the `token` value from the response, then use it:

```bash
# Who am I?
curl http://localhost:5000/me \
  -H "Authorization: Bearer <TOKEN>"

# Product list: first call is a miss, second is a hit
curl http://localhost:5000/products
curl http://localhost:5000/products

# Create a product as Admin (201)
curl -X POST http://localhost:5000/products \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"id":4,"name":"Monitor","price":199.99}'

# Try the same create as sara (User) - must get 403
# Try with no token - must get 401
# Read order 1 as sara (200), read order 2 as sara (403)
```

## How to Test with a .http File

Create a file named `test.http` next to the project. Use the demo password you set with User Secrets in the login request:

```http
@base = http://localhost:5000
@token = <paste-token-here>

POST {{base}}/login
Content-Type: application/json

{"userName":"admin","password":"<the password you set>"}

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
- **Never commit a real secret.** The JWT secret must come from User Secrets in development and from env vars in production. `appsettings.json` ships no secret at all. The app throws at startup if `Jwt:Key` is missing or shorter than 32 characters.
- **Short token life.** Tokens live for 15 minutes. There are no refresh tokens here. A real app needs refresh tokens and a revoke plan.
- **Never log a token.** Do not log the full token, and do not put a token in a URL.
- **Cache is not a database.** The product list in memory is demo data. The cache is only a fast copy. The real data source must be a database in production.
- **No rate limiting in this project.** Add the limiter from note 06 before you expose login to the internet.

## 3 Decisions I Made

1. **JWT with a 15-minute life, secret from config only.** A stateless token works across many servers, and a short life limits the damage if a token leaks. The secret is never in code, so it can change per environment without a code change. Demo passwords are hashed in memory at startup with `PasswordHasher` and checked with `VerifyHashedPassword`, never compared as plain text.

2. **Role check on the server, plus ownership check for orders.** `RequireAuthorization("AdminOnly")` runs before the handler, so a forgotten check inside the handler cannot open an admin endpoint. For orders, the role alone is not enough: a User can read only their own order, checked against the user id from the signed token, never from client input.

3. **Cache with `IDistributedCache` and invalidation on every write.** The code uses an interface, so local work uses in-memory cache and production uses Redis with no code change. Every write clears the `products:all` key, so a price change shows at once. A 60-second expiry is a safety net: even if a clear is missed, stale data lasts at most one minute.
