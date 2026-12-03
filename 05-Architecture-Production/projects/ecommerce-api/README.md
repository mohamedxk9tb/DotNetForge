# Ecommerce API — Level 5 Capstone

A small e-commerce API, production-shaped: products, orders, validation, JWT auth with an admin role, a persistent database, error handling, logging with a request Id, a health check, paging with totals, and Docker with a health check. I built it to show the whole level in one project — not to take real payments.

## What it actually does

- **Products:** list (paged), get one, create, update, delete. Create, update, and delete need the `Admin` role.
- **Orders:** create, list (paged), get one, cancel. Creating and cancelling need a logged-in user.
- **Auth:** JWT login at `POST /auth/login` (demo users, see below). Access tokens live 15 minutes.
- **Persistence:** EF Core. SQLite by default (a local `shop.db` file, created on first run in Development). SQL Server when I run `docker-compose.yml`.
- **Validation:** bad price, bad quantity, missing name, and missing product all fail with a clear 400 or 404. I check the quantity before I look up the product, so a bad quantity is a 400, not a 404.
- **Stock:** creating an order reduces stock. An order for more than the stock fails. Cancelling an order returns the stock.
- **Logging:** every request logs one line with request Id, method, path, time in milliseconds, and status code. Order and product creation log the new Id.
- **Health check:** `/health` is the endpoint a load balancer or Docker calls to know if the app is alive.
- **Paging:** list endpoints return `{ items, total, page, pageSize }`. Max page size is 50. No endpoint returns a bare list or an unbounded list.
- **DTOs:** the API returns `ProductDto` and `OrderDto`, never entities.

## What it does NOT do (yet)

- **No real migrations.** In Development the app uses `EnsureCreated` to make the local database file. The real migration (`dotnet ef migrations add ...`) is the next step, and I do not claim one exists — see "Swapping the database" below for the two install commands the migration needs first. In Production the database must already exist and be migrated by the deploy pipeline. So a first deploy against an empty SQL Server fails on first database access — there is no schema bootstrap of any kind: the Dockerfile sets no `ASPNETCORE_ENVIRONMENT` and contains no migration step.
- **No tests in this folder.** The test project (`tests/DotNetForge.Tests`) is added separately. See `tools/code-review-checklist.md`.
- **No payments.** A payment provider goes behind an interface later. I never store card numbers.
- **Demo login only.** The `/auth/login` users (`admin` / `customer`) are for learning. Their passwords live in the local `appsettings.Development.json` (dev-only defaults, never committed) or in `DemoAuth__*` environment variables / user secrets, which win over the file. No password lives in the code. I never ship these defaults to production.

## Architecture

```text
Client (curl / front-end)
        |
        v
Api/Program.cs  — HTTP only: routes, status codes, error mapping, auth
        |
        v
Services/EcommerceService.cs — validation, order rules, stock checks
        |
        v
Models: Product.cs, Order.cs — data + order rules (computed Total)
        |
        v
Data/ShopDbContext.cs — EF Core: SQLite by default, SQL Server in compose
```

Layers in one project, in real folders with real namespaces:

- `Models` (`EcommerceApi.Models`) — `Product.cs`, `Order.cs`. The Order keeps the rules: a computed `Total`, and `Order.Create` rejects a missing customer, an empty order, and a bad price or quantity.
- `Data` (`EcommerceApi.Data`) — `ShopDbContext.cs`. `DbSet<Product>`, `DbSet<Order>`, order lines as an owned collection.
- `Services` (`EcommerceApi.Services`) — `EcommerceService.cs`. It owns the store, the validation, and the stock check. Creating an order reduces stock, and fails with a clear error when stock is not enough.
- `Api` — `Program.cs`. It only maps HTTP to the service. No business rules live here.

This is the Clean Architecture idea from note 01, in small form. The service does not know it is a web API. The API does not know how orders are stored.

I keep two shortcuts in this capstone, and I name them so I do not mistake this shape for the full form. First, there is no repository interface: the service calls `ShopDbContext` directly, so swapping the database touches `Services`, not just `Data`. Second, `Models/Order` doubles as the EF entity: there is no separate `OrderEntity`. Task 1 builds the four-project version with the full split, and its stretch task is the full form I grow toward.

## How to run

I need the .NET 10 SDK.

```bash
cd 05-Architecture-Production/projects/ecommerce-api
dotnet run
```

The API starts on `http://localhost:5000` by default (check the console output for the real port). Test it:

```bash
curl http://localhost:5000/health
curl http://localhost:5000/products
curl "http://localhost:5000/products?page=1&pageSize=2"
```

The first run creates `shop.db` next to the project and seeds three products. The data survives a restart — it lives in the file, not in memory.

## Auth (demo login)

Log in as admin to get a token (15 minutes), then use it on protected endpoints:

```bash
# Log in (dev-only default passwords; change them with DemoAuth__AdminPassword)
TOKEN=$(curl -s -X POST http://localhost:5000/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"admin-dev-only"}' | python3 -c "import sys,json;print(json.load(sys.stdin)['accessToken'])")

# Create a product (admin only)
curl -X POST http://localhost:5000/products \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"name":"Headphones","category":"Accessories","price":80,"stock":10}'
```

Demo users: `admin` (role `Admin`) and `customer` (role `Customer`). Passwords come from `DemoAuth:AdminPassword` / `DemoAuth:CustomerPassword`. The dev-only defaults live in the local `appsettings.Development.json` (never committed). To change them, set user secrets or environment variables — those win over the file:

```bash
dotnet user-secrets set "DemoAuth:AdminPassword" "a-password-you-pick"
dotnet user-secrets set "DemoAuth:CustomerPassword" "another-password-you-pick"
# or: DemoAuth__AdminPassword='...' DemoAuth__CustomerPassword='...' dotnet run
```

If no password is set anywhere, demo login stays off and the app says so loudly at startup. In Production a missing password always means login stays off.

The JWT signing key (`Jwt:Key`) also comes from the environment or user secrets, never from a committed file. In Development only, a missing key means the app generates a random one for the run — dev tokens will not survive a restart.

I check the demo passwords with `PasswordHasher`, not with a SHA-256 hash comparison. A plain SHA-256 hash is fast, so an attacker can guess many passwords quickly, and it has no salt, so two users with the same password get the same hash. `PasswordHasher` is slow on purpose and salts each password, so a stolen hash is much harder to use. I learned this rule in Level 4, and I keep it here: a plain-text password check is never acceptable, not even in a demo.

Create an order. Use a real product Id from the `GET /products` response. Any logged-in user can order; `customer` works here:

```bash
curl -X POST http://localhost:5000/orders \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"customerName":"Sara","items":[{"productId":"<id-here>","quantity":2}]}'
```

Then check it:

```bash
curl http://localhost:5000/orders
curl http://localhost:5000/orders/<order-id-here>
```

Cancel an order (logged-in user; only a `Created` order can be cancelled, and cancelling returns the stock):

```bash
curl -X POST http://localhost:5000/orders/<order-id-here>/cancel \
  -H "Authorization: Bearer $TOKEN"
```

## Endpoints

| Method | Path | Auth | What it does |
|---|---|---|---|
| GET | `/health` | — | Health check: status, environment, time |
| POST | `/auth/login` | — | Demo login, returns a JWT (15 min) |
| GET | `/products?page=1&pageSize=20` | — | List products, paged, max 50 per page |
| GET | `/products/{id}` | — | One product, or 404 |
| POST | `/products` | Admin | Create a product, or 400 on bad input |
| PUT | `/products/{id}` | Admin | Update a product, or 400 / 404 |
| DELETE | `/products/{id}` | Admin | Delete a product, or 404 |
| GET | `/orders?page=1&pageSize=20` | — | List orders, paged, max 50 per page |
| GET | `/orders/{id}` | — | One order, or 404 |
| POST | `/orders` | Logged in | Create an order, or 400 / 404 on bad input |
| POST | `/orders/{id}/cancel` | Logged in | Cancel a `Created` order (returns stock), or 404 / 409 |

Errors are safe: a bad request returns `{ "Error": "..." }` with a clear message, and an unexpected error returns a generic message while the real details go to the server logs. No stack trace is sent to the client in production.

List responses look like this:

```json
{
  "items": [ { "id": "...", "name": "Keyboard", "category": "Accessories", "price": 50, "stock": 20 } ],
  "total": 3,
  "page": 1,
  "pageSize": 20
}
```

## Deployment notes

A real multi-stage Dockerfile for this API is in this folder (`Dockerfile`, with a `.dockerignore` next to it). It has a `HEALTHCHECK` that calls `/health` with `curl`. Build and run it:

```bash
docker build -t ecommerce-api:1.0 .
docker run -p 8080:8080 ecommerce-api:1.0
curl http://localhost:8080/health
```

The same Dockerfile is explained line by line in `notes/04-docker-deployment.md`.

For local dev with a real database, use `docker-compose.yml` in this folder (API + SQL Server). It needs two environment variables — a strong SQL Server password and a JWT key of at least 32 characters:

```bash
MSSQL_SA_PASSWORD='Your-Strong-Password-123' Jwt__Key='a-long-random-key-at-least-32-chars' docker compose up --build
curl http://localhost:8080/health
```

The compose file sets `Database:Provider=sqlserver` and passes the connection string as an environment variable. The connection string name is `ShopDb` — the same name in the whole track.

Rules for deploy: one image, one version tag (never `latest`), secrets in environment variables (never in the image), and a `.dockerignore` that excludes `bin`, `obj`, and `.git`. Before I deploy, I run the production checklist in `notes/06-production-checklist.md`.

## Swapping the database

The store is a `DbContext` (`Data/ShopDbContext.cs`) behind the service's methods. To change provider, I change configuration only:

1. SQLite (default): `Database:Provider=sqlite`, connection string `Data Source=shop.db`. No server needed.
2. SQL Server (compose or Azure): `Database:Provider=sqlserver`, connection string `Server=...;Database=ShopDb;...` from an environment variable.
3. The next step is a real migration, run on deploy. The migration command needs two installs first — the Design package in this project, and the `dotnet-ef` tool (once per machine):

```bash
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
```

`EnsureCreated` in Development is a stand-in, not a migration.

The Domain rules in `Order.Create` do not change. That is the point of the split.

## What to build next

- **Real migrations:** `dotnet ef migrations add`, run on deploy, as described above.
- **Payments:** a payment provider behind an interface, so I can swap providers without touching the order code. Never store card numbers.
- **Tests:** xUnit tests for `Order.Create` and for `EcommerceService` with an in-memory store, plus one integration test that calls `/health` and creates one order through the real API. The test project is `tests/DotNetForge.Tests`.
- **CQRS:** split the order read and write handlers, as in note 02, when the dashboard reads get heavy.
- **Observability:** metrics for requests per minute and errors per minute, and a dashboard for the slowest endpoints.
