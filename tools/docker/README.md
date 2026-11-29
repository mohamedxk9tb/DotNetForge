# Docker — Local Dev Stack

SQL Server 2022 and Redis for your local machine. Nothing here is for production.

## Start

```bash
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

Use these in `appsettings.Development.json` or User Secrets. Never put them in code that you commit.

**SQL Server:**

```text
Server=localhost,1433;Database=DotNetForgeDb;User Id=sa;Password=Dev-Password-1234!;TrustServerCertificate=True
```

**Redis:**

```text
localhost:6379
```

In C#:

```csharp
// SQL Server (EF Core)
options.UseSqlServer("Server=localhost,1433;Database=DotNetForgeDb;User Id=sa;Password=Dev-Password-1234!;TrustServerCertificate=True");

// Redis (caching)
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "localhost:6379";
});
```

## Check It Works

**SQL Server:**

```bash
docker exec -it dotnetforge-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Dev-Password-1234!" -C -Q "SELECT @@VERSION"
```

**Redis:**

```bash
docker exec -it dotnetforge-redis redis-cli ping
```

You should see `PONG`.

## Warnings

- The `sa` password in `docker-compose.yml` is a **fake dev password**. It is fine on your own laptop. It is not safe anywhere else.
- Never expose ports 1433 or 6379 to the internet.
- If you use this on a shared machine, change the password and keep it out of Git.
- Data lives in Docker volumes (`sqlserver-data`, `redis-data`). `docker compose down -v` deletes it forever.
