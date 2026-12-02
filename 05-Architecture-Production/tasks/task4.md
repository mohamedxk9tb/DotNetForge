# Task 4 — Docker: Ship the API in a Container

Related note: [notes/04-docker-deployment.md](../notes/04-docker-deployment.md)

## Goal

Put a small .NET 10 API into a Docker container with a multi-stage build, run it, and prove that the same image works with different config. Add a `.dockerignore` file and a health check endpoint.

## Steps

1. Read `notes/04-docker-deployment.md` and `examples/04-docker-deployment.cs`.
2. Create a minimal API with two endpoints: `GET /health` that returns `{ "status": "healthy" }`, and `GET /products` that returns a short hard-coded list.
3. Add a `.dockerignore` file that excludes `bin/`, `obj/`, `.git/`, and any local settings file.
4. Write a multi-stage Dockerfile: stage 1 uses `mcr.microsoft.com/dotnet/sdk:10.0` to restore and publish in Release mode; stage 2 uses `mcr.microsoft.com/dotnet/aspnet:10.0`, copies only the published files, runs as the `app` user, exposes port 8080, and sets `ASPNETCORE_URLS=http://+:8080`.
5. Build the image with a version tag, not `latest`: `docker build -t shop-api:1.0.0 .`
6. Run it: `docker run -d -p 8080:8080 --name shop shop-api:1.0.0`. Call `curl http://localhost:8080/health` and `curl http://localhost:8080/products`. Both must work.
7. Stop the container, and run it again with a different environment variable, for example a different log level. Prove the same image runs with different config.
8. Check the image size with `docker images shop-api`. Compare it with a single-stage build (build one on purpose, check the size, then delete it). The multi-stage image should be much smaller.
9. Write a `docker-compose.yml` that runs the API and a SQL Server container together, with the connection string passed as an environment variable. You do not need a real database query yet; the API only needs to start and answer `/health`. Use this shape — a SQL Server container will not start without `ACCEPT_EULA`, a strong `MSSQL_SA_PASSWORD`, a pinned image, and a mapped port (or copy the working file from the capstone, `projects/ecommerce-api/docker-compose.yml`):

```yaml
services:
  api:
    build: .
    environment:
      ConnectionStrings__ShopDb: "Server=sqlserver;Database=ShopDb;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True"
    ports:
      - "127.0.0.1:8080:8080"
    depends_on:
      sqlserver:
        condition: service_healthy
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-CU12-ubuntu-20.04
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: "${MSSQL_SA_PASSWORD}"
    ports:
      - "127.0.0.1:1433:1433"
    healthcheck:
      test: ["CMD", "/opt/mssql-tools18/bin/sqlcmd", "-S", "localhost", "-U", "sa", "-P", "${MSSQL_SA_PASSWORD}", "-C", "-Q", "SELECT 1"]
      interval: 10s
      timeout: 5s
      retries: 10
      start_period: 20s
```

The double underscore `__` in `ConnectionStrings__ShopDb` is how an environment variable names a nested setting: it means `ConnectionStrings` → `ShopDb`. `TrustServerCertificate=True` tells the driver to accept the container's self-signed certificate instead of failing the connection.

Run it with `MSSQL_SA_PASSWORD='Your-Strong-Password-123' docker compose up --build`. On PowerShell the same run is `$env:MSSQL_SA_PASSWORD='Your-Strong-Password-123'; docker compose up --build`.

The SQL Server image is about 2 GB to download the first time — start the download early and do not stop it halfway.

## Acceptance criteria

- [ ] The Dockerfile has two stages: SDK for build, ASP.NET runtime for run.
- [ ] The final image contains no source code and no SDK.
- [ ] `.dockerignore` exists and excludes `bin`, `obj`, and `.git`.
- [ ] The container runs as a non-root user.
- [ ] The image is tagged with a version, not `latest`.
- [ ] `/health` and `/products` both answer from inside the container.
- [ ] No secret is baked into the image. Check with `docker history` or by reading the Dockerfile.

## My review checklist

- [ ] Is `dotnet restore` cached? The `COPY *.csproj` step must come before `COPY . ./`.
- [ ] Are secrets in environment variables, not in the Dockerfile or in `appsettings.json`?
- [ ] Does the app retry the database connection on startup, or does it crash if the database is not ready yet?
- [ ] Can a new developer run the whole stack with one command? If not, the README or compose file is incomplete.
- [ ] Is there a rollback plan? Which tag would you run to go back?
- [ ] Would you deploy this image to production as it is? If not, what is missing?
