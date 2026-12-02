# Ecommerce API — multi-stage Dockerfile (.NET 10).
# Build it from this folder:
#   docker build -t ecommerce-api:1.0 .
# Run it:
#   docker run -p 8080:8080 ecommerce-api:1.0
# Then check: curl http://localhost:8080/health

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
