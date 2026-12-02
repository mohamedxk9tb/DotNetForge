# 04 — Docker and Deployment

Docker and Deployment: ship the same app everywhere, without "it works on my machine".

## The real problem

Your API works on your laptop. On the server it crashes: ".NET 10 runtime not found". The server has .NET 6. You fix that, then the config path is wrong, then the database connection fails, because the connection string was only in your local settings. A new developer needs a full day to run the app locally. Then a deploy goes wrong, and rollback takes an hour, because the server was updated in place and the old files are gone. The app is not just code. It is code plus runtime plus config plus database plus ports. Docker packs all of it into one image that runs everywhere.

## Options

**Option A: Deploy by copying files.** You publish with `dotnet publish` and copy the files. Simple, but the server must have the right runtime and config. Every server is a snowflake, and rollback is manual.

**Option B: Docker container, one image per version.** The same image runs in dev, test, and production. Rollback is `docker run` with the old image tag. This is the standard choice.

**Option C: Full platform — Kubernetes, or a cloud PaaS.** Kubernetes gives scaling and rolling updates, but it is complex. A PaaS is simpler, but you pay more and depend on the platform. Use these when you have real traffic and a team to run them.

## Trade-offs

Docker adds learning cost: images, containers, ports, volumes, and environment variables. A container that stores data inside itself loses it on restart, so use volumes or a real database outside it. Docker is not a fix for bad code: a slow API is still slow. When NOT to use Docker: a tiny script or a team with no one to learn it yet. YAGNI: do not start with Kubernetes. Start with one container, and add orchestration only when one container is not enough.

## My decision and why

I pick Option B for a real API, and Option A or a PaaS for a tiny demo. The image is the contract: version 1.4.2 means the same code, runtime, and config shape everywhere. I use multi-stage builds: the first stage builds with the SDK, the second copies only the published files into a small runtime image, with no SDK and no source code.

## Code

A multi-stage Dockerfile for a .NET 10 API. The C# code that goes with it is in `examples/04-docker-deployment.cs`.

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
USER app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "EcommerceApi.dll"]
```

Build and run. Run these from the capstone folder, where the `Dockerfile` lives:

```bash
cd ../projects/ecommerce-api
docker build -t ecommerce-api:1.0.0 .
docker run -d -p 8080:8080 --name shop ecommerce-api:1.0.0
docker logs shop
curl http://localhost:8080/health
```

The API has no database yet, so it needs no connection string to run — I add one as an environment variable when I connect a real database.

For local dev, a `docker-compose.yml` adds a database service named `db`, and the API connects with `Server=db`. See the capstone README for a full example. Connection strings come from environment variables, never from a file baked into the image.

## Line-by-line walkthrough

- `FROM .../sdk:10.0 AS build` starts the build stage. The SDK image never ships to production.
- `COPY *.csproj` then `dotnet restore` is a caching trick: if you only change code, restore is skipped.
- `dotnet publish -c Release` outputs to `/app/publish`.
- `FROM .../aspnet:10.0 AS final` starts the small runtime stage.
- `COPY --from=build` copies only the published files. No source code ships.
- `USER app` runs as a non-root user. Root is a security risk.
- `EXPOSE 8080` documents the port; `docker run -p` opens it.
- `ENTRYPOINT` runs when the container starts. One image, different environment variables per environment.

## What can go wrong in production

- **Secrets in the image.** Anyone with the image can read a baked-in password. Use environment variables or a secret manager.
- **Data loss on restart.** Containers are disposable. Store data in a database or a volume.
- **Port conflict.** Two containers try port 8080 on one host. Map different host ports.
- **No health check.** The process is alive but the app is stuck. Add a `/health` endpoint so the platform can restart it.
- **Huge image.** Copying `bin`, `obj`, and `.git` makes a 2 GB image. Use a `.dockerignore` file.
- **Latest tag.** You cannot tell which version is running. Always deploy a version tag like `1.0.0`.

## How to debug it

`docker ps` shows running containers; `docker ps -a` shows stopped ones too. `docker logs shop` shows the logs: read the first error, not the last, because the first is the cause. `docker exec -it shop /bin/bash` opens a shell inside the container to check files and variables. If the app cannot reach the database, check the connection string from inside the container: `Server=db` works only when the database container is named `db` on the same network. `localhost` inside a container means the container itself, not your laptop. Test the image locally before you push it.

## How I review this in a PR

- Is there a `.dockerignore` excluding `bin`, `obj`, and `.git`?
- Is the build multi-stage? A single-stage image is too big and leaks source code.
- Are secrets in environment variables, not in the Dockerfile or `appsettings.json`?
- Is there a version tag, not `latest`?
- Is there a health check, and does the deploy use it?
- Does the app retry the database on startup? `depends_on` alone is not enough.
- Does the container run as non-root?
- Can a new developer run the whole stack with one command?

## Common mistakes

1. **Baking config into the image.** One image, different environment variables.
2. **Forgetting `.dockerignore`.** Builds are slow, and secrets leak into the image.
3. **Using `latest` everywhere.** You cannot roll back to a version you cannot name. Tag every release.
4. **No retry on startup.** The API starts before the database is ready and crashes in a loop. Add a short retry with backoff.
5. **Storing uploads in the container.** User files disappear on restart. Use object storage or a mounted volume.

---

← Previous: [Testing with xUnit](03-testing-xunit.md) | [Next: Performance and Observability →](05-performance-observability.md) | [↑ Level contents](../README.md)
