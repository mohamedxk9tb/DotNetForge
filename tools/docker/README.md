# Docker — Local Dev Stack

SQL Server 2022 and Redis for your local machine. Nothing here is for production.

## Start

Set the SQL Server password first. It comes from the environment — it is never written in `docker-compose.yml` or committed to Git:

```bash
export MSSQL_SA_PASSWORD='Your-Strong-Password-123'
export REDIS_PASSWORD='Your-Redis-Password-123'
cd tools/docker
docker compose up -d
```

Check that both are healthy:

```bash
docker compose ps
```

Both services should say `healthy`. SQL Server takes 20 to 30 seconds on the first start. Be patient.

## Stop

```bash
# Stop the containers, keep the data
docker compose stop

# Stop and delete the containers, keep the data
docker compose down

# Stop, delete the containers AND delete all data (fresh start)
docker compose down -v
```

## Connection Strings

Use these in `appsettings.Development.json` or User Secrets. Never put them in code that you commit. `<your MSSQL_SA_PASSWORD>` is the password you exported before `docker compose up`.

**SQL Server:**

```text
Server=localhost,1433;Database=DotNetForgeDb;User Id=sa;Password=<your MSSQL_SA_PASSWORD>;TrustServerCertificate=True
```

**Redis:**

```text
localhost:6379
```

In C#:

```csharp
// SQL Server (EF Core)
options.UseSqlServer("Server=localhost,1433;Database=DotNetForgeDb;User Id=sa;Password=<your MSSQL_SA_PASSWORD>;TrustServerCertificate=True");

// Redis (caching)
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "localhost:6379";
});
```

## Check It Works

**SQL Server:**

```bash
docker exec -it dotnetforge-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -Q "SELECT @@VERSION"
```

**Redis:**

```bash
docker exec -it dotnetforge-redis redis-cli ping
```

You should see `PONG`.

## Warnings

- The `sa` password comes from the `MSSQL_SA_PASSWORD` environment variable. It is never written in `docker-compose.yml` and never committed to Git. Compose refuses to start without it. The same rule holds for `REDIS_PASSWORD`.
- Never expose ports 1433 or 6379 to the internet.
- If you use this on a shared machine, keep the passwords out of Git and out of shared shell history (put them in a local `.env` file that Git ignores, or export them per session).
- Data lives in Docker volumes (`sqlserver-data`, `redis-data`). `docker compose down -v` deletes it forever.
