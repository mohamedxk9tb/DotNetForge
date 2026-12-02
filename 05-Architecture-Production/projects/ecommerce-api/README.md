# Ecommerce API — Level 5 Capstone

A small but production-shaped e-commerce API: products, orders, validation, error handling, logging, and a health check. It uses clean layers in one project, so it is easy to run and easy to grow.

## Architecture

```text
Client (curl / front-end)
        |
        v
Program.cs  — HTTP only: routes, status codes, error mapping
        |
        v
EcommerceService.cs — validation, order rules, stock checks
        |
        v
Models: Product.cs, Order.cs — data + order rules (computed Total)
        |
        v
In-memory store (List<Product>, List<Order>)
        |
        v  (swap this layer later)
EF Core + SQL Server repository
```

Layers in one project, with clear folders in code:

- `Models` — `Product.cs`, `Order.cs`. The Order keeps the rules: a computed `Total`, and `Order.Create` rejects a missing customer, an empty order, and a bad price or quantity.
- `Services` — `EcommerceService.cs`. It owns the store, the validation, and the stock check. Creating an order reduces stock, and fails with a clear error when stock is not enough.
- `Api` — `Program.cs`. It only maps HTTP to the service. No business rules live here.

This is the Clean Architecture idea from note 01, in small form. The service does not know it is a web API. The API does not know how orders are stored.

## How to run

You need the .NET 10 SDK.

```bash
cd projects/ecommerce-api
dotnet run
```

The API starts on `http://localhost:5000` by default (check the console output for the real port). Test it:

```bash
curl http://localhost:5000/health
curl http://localhost:5000/products
curl http://localhost:5000/products?page=1&pageSize=2
```

Create a product:

```bash
curl -X POST http://localhost:5000/products \
  -H "Content-Type: application/json" \
  -d '{"name":"Headphones","category":"Accessories","price":80,"stock":10}'
```

Create an order. Use a real product Id from the `GET /products` response:

```bash
curl -X POST http://localhost:5000/orders \
  -H "Content-Type: application/json" \
  -d '{"customerName":"Sara","items":[{"productId":"<id-here>","quantity":2}]}'
```

Then check it:

```bash
curl http://localhost:5000/orders
curl http://localhost:5000/orders/<order-id-here>
```

## Endpoints

| Method | Path | What it does |
|---|---|---|
| GET | `/health` | Health check: status, environment, time |
| GET | `/products?page=1&pageSize=20` | List products, paged, max 50 per page |
| GET | `/products/{id}` | One product, or 404 |
| POST | `/products` | Create a product, or 400 on bad input |
| GET | `/orders?page=1&pageSize=20` | List orders, paged, max 50 per page |
| GET | `/orders/{id}` | One order, or 404 |
| POST | `/orders` | Create an order, or 400 / 404 on bad input |

Errors are safe: a bad request returns `{ "error": "..." }` with a clear message, and an unexpected error returns a generic message while the real details go to the server logs. No stack trace is sent to the client in production.

## What the code shows

- **Validation:** bad price, bad quantity, missing name, and missing product all fail with a clear 400 or 404.
- **Stock:** creating an order reduces stock. An order for more than the stock fails.
- **Logging:** every request logs one line with method, path, time in milliseconds, and status code. Order and product creation log the new Id.
- **Health check:** `/health` is the endpoint a load balancer or Docker calls to know if the app is alive.
- **Paging:** list endpoints never return an unbounded list. Max page size is 50.
- **No database yet:** the app runs with an in-memory store and needs no connection string. When I connect a real database, I will add its connection string as an environment variable and fail fast at startup if it is missing.

## Deployment notes

A real multi-stage Dockerfile for this API is in this folder (`Dockerfile`, with a `.dockerignore` next to it). Build and run it:

```bash
docker build -t ecommerce-api:1.0 .
docker run -p 8080:8080 ecommerce-api:1.0
curl http://localhost:8080/health
```

The same Dockerfile is explained line by line in `notes/04-docker-deployment.md`. The short version:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY *.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./
USER app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "EcommerceApi.dll"]
```

Rules for deploy: one image, one version tag (never `latest`), secrets in environment variables (never in the image), and a `.dockerignore` that excludes `bin`, `obj`, and `.git`. Before you deploy, run the production checklist in `notes/06-production-checklist.md`. For local dev with a database, use `docker-compose.yml` with an API service and a SQL Server service, and pass the connection string as an environment variable.

## Swapping the in-memory store for EF Core + SQL Server

The store is a `List<Product>` and a `List<Order>` inside `EcommerceService`, behind its own methods. To swap it:

1. Add a `DbContext` with `DbSet<Product>` and `DbSet<Order>` in an Infrastructure project.
2. Add an `IProductRepository` and `IOrderRepository` interface, and implement them with EF Core.
3. Change `EcommerceService` to take the repositories in its constructor instead of holding the lists.
4. Keep `Program.cs` the same. The endpoints do not change.
5. Add a migration, run it on deploy, and set the connection string from an environment variable.

The Domain rules in `Order.Create` do not change. That is the point of the split.

## What to build next

- **Real database:** EF Core + SQL Server, with migrations, as described above.
- **Payments:** a payment provider behind an interface, so you can swap providers without touching the order code. Never store card numbers.
- **Auth:** JWT login, with roles for admin and customer. Protect `POST /products` so only an admin can add products.
- **Tests:** xUnit tests for `Order.Create` and for `EcommerceService` with an in-memory store, plus one integration test that calls `/health` and creates one order through the real API.
- **CQRS:** split the order read and write handlers, as in note 02, when the dashboard reads get heavy.
- **Observability:** metrics for requests per minute and errors per minute, and a dashboard for the slowest endpoints.
