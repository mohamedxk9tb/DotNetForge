# 04 — Docker and Deployment

## TL;DR

I ship the same image everywhere, without "it works on my machine": one image, one version tag, secrets in environment variables — never in the image.

## The problem I hit

My API worked on my laptop. On the server it crashed: ".NET 10 runtime not found". The server had .NET 6. I fixed that, then the config path was wrong, then the database connection failed: the connection string lived only in my local settings. A new developer needed a full day to run it.

Then a deploy went wrong, and rollback took an hour: the server was updated in place, the old files gone. The app is not just code: code plus runtime, config, database, and ports. Docker packs it all into one image.

> ⚠️ **Watch out:** a container that stores data inside itself loses it on restart. I store data in a database or a volume, never in the container.

## How it works

I use a multi-stage build: the first stage builds with the SDK, the second copies only the published files into a small runtime image, no SDK, no source code.

```dockerfile
# Stage 1: build with the full SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY *.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish -c Release -o /app/publish --no-restore

# Stage 2: run with the small runtime only
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
USER app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "EcommerceApi.dll"]
```

Build and run, from the capstone folder, where the `Dockerfile` lives:

```bash
cd ../projects/ecommerce-api
docker build -t ecommerce-api:1.0.0 .
docker run -d -p 8080:8080 --name shop ecommerce-api:1.0.0
docker logs shop
curl http://localhost:8080/health
```

The walkthrough:

- `COPY *.csproj` then `dotnet restore` caches restore: code-only changes skip it.
- `COPY --from=build` copies only published files, no source code.
- `USER app` runs as a non-root user: root is a risk.
- `HEALTHCHECK` calls `/health` with `curl` (installed above). Docker restarts the container on failure — in Azure, the platform does it. Without it, a stuck app looks alive.
- `ENTRYPOINT` runs when the container starts: one image, different variables per environment.

The database is often not ready yet when the app starts, so I retry the first connection instead of crashing. Five tries, two seconds apart:

```csharp
// db is the ShopDbContext, resolved from a scope, as in the capstone's Program.cs.
for (var attempt = 1; attempt <= 5; attempt++)
{
    try
    {
        await db.Database.CanConnectAsync();
        break;
    }
    catch when (attempt < 5)
    {
        await Task.Delay(TimeSpan.FromSeconds(2));
    }
}
```

![From code to Docker deployment](../../assets/docker-deploy.svg)

Read the diagram: my code builds into an image, the image goes to a registry, and `docker compose up` runs it. Below, the running stack has three boxes: the API on port 8080, SQL Server on 1433, and Redis on 6379. One warning: this picture shows the full local stack from `tools/docker/docker-compose.yml`, with SQL Server and Redis. The capstone's own `projects/ecommerce-api/docker-compose.yml` has only the API and SQL Server — no Redis, and no registry step. I read the right compose file before copying a command from it.

For local dev with a database, I use `docker-compose.yml`: API plus SQL Server, with the connection string as an environment variable. The full file lives in `projects/ecommerce-api/docker-compose.yml`.

> 💡 **Why this matters:** the image is the contract: version 1.0.0 means the same code, runtime, and config everywhere. Rollback is `docker run` with the old image tag.

## What can go wrong

- **Secrets in the image.** Anyone with the image reads a baked-in password — I use environment variables or a secret manager.
- **Data loss on restart.** Containers are disposable — I store data in a database or a volume.
- **No health check.** The process is alive but the app is stuck — I add a `/health` endpoint so Docker (or Azure) can restart it.
- **Huge image.** Copying `bin`, `obj`, and `.git` bloats the image — I use a `.dockerignore` file.
- **`latest` tag.** I cannot tell the running version, so I always deploy a version tag like `1.0.0`.

## When to use it

| Situation | My call |
|---|---|
| Tiny script, no team to learn Docker yet | I copy files with `dotnet publish`. |
| A real API I must run anywhere | Docker, one image per version. |
| Real traffic, many services, a team to run it | Kubernetes — a platform running many containers across servers — or a cloud PaaS. |
| One container is enough today | I do not start with Kubernetes. |

## Try it

1. I write a multi-stage Dockerfile with a `HEALTHCHECK` and a non-root user.
2. I build with a version tag, never `latest`: `docker build -t ecommerce-api:1.0.0 .`
3. I run it, then run the same image again with a different environment variable: same image, different config.
4. I stop it and check the size with `docker images ecommerce-api`.

> 📌 **Remember:** `depends_on` alone does not mean the database is ready. My app retries the database on startup, or gate startup as the capstone does (`depends_on: condition: service_healthy`) — otherwise it crashes in a loop.

## Exit checklist

- [ ] The build is multi-stage, and the final image has no source code or SDK.
- [ ] `.dockerignore` excludes `bin`, `obj`, and `.git`.
- [ ] The image has a version tag and a working `HEALTHCHECK`.
- [ ] No secret is baked into the image, and the container runs non-root.

---

← Previous: [Testing with xUnit](03-testing-xunit.md) | [Next: Performance and Observability →](05-performance-observability.md) | [↑ Level contents](../README.md)

Official docs: [Containerize a .NET app — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/docker/build-container)

Task: [task4.md](../tasks/task4.md) | Example: [04-docker-deployment.cs](../examples/04-docker-deployment.cs)
