# Task 1 — Clean Architecture: Split a Messy Shop API

Related note: [notes/01-clean-architecture.md](../notes/01-clean-architecture.md)

## Goal

Take a small shop API where the controller talks to the database directly, and split it into clean layers: Domain, Application, Infrastructure, and API. By the end, the Domain has no database code, and you can test the order rules with no database at all.

## Steps

1. Read `notes/01-clean-architecture.md` and `examples/01-clean-architecture.cs`.
2. Create a new solution with four projects: `Shop.Domain`, `Shop.Application`, `Shop.Infrastructure`, and `Shop.Api`. Or, for a small version, use four folders in one project: `Domain/`, `Application/`, `Infrastructure/`, `Api/`. These are the exact commands for the four-project version — run them in an empty folder:

   ```bash
   dotnet new sln -n Shop
   dotnet new classlib -n Shop.Domain
   dotnet new classlib -n Shop.Application
   dotnet new classlib -n Shop.Infrastructure
   dotnet new webapi -n Shop.Api
   dotnet sln add Shop.Domain/Shop.Domain.csproj Shop.Application/Shop.Application.csproj Shop.Infrastructure/Shop.Infrastructure.csproj Shop.Api/Shop.Api.csproj
   dotnet add Shop.Application/Shop.Application.csproj reference Shop.Domain/Shop.Domain.csproj
   dotnet add Shop.Infrastructure/Shop.Infrastructure.csproj reference Shop.Application/Shop.Application.csproj Shop.Domain/Shop.Domain.csproj
   dotnet add Shop.Api/Shop.Api.csproj reference Shop.Application/Shop.Application.csproj Shop.Infrastructure/Shop.Infrastructure.csproj
   ```

   What each reference means: Application references Domain so the handlers can use `Order` and `IOrderRepository` lives next to its callers; Infrastructure references Application and Domain so the repository can implement the interface and convert the Domain `Order`; Api references Application and Infrastructure so the controller can call the handler and the app can register the real repository. No project ever references outward: Domain references nothing, and nothing references Api.
3. Move the order rules into the Domain: an `Order` class with `AddLine`, a computed `Total`, and checks for bad price and bad quantity. The Domain project must not reference Entity Framework Core, ASP.NET Core, or any database package.
4. Add an `IOrderRepository` interface in the Application layer, with `SaveAsync` and `GetByIdAsync`. Add a `CreateOrderHandler` that builds the order and saves it once.
5. Add a fake repository in a test project (or a simple in-memory one in Infrastructure) that stores orders in a `List<Order>`. Use it to test the handler without a database. No test project is needed yet: a fake repository in Infrastructure plus a small console check is enough for this step — the unit tests come in step 8, after note 03.
6. Optional stretch — a real repository in Infrastructure that maps the Domain `Order` to a database entity. This step is optional: you do not need a real database to finish this level, and the capstone uses a local SQLite file by default. The mapping is taught in note 01: the database gets its own `OrderEntity` in Infrastructure, and the repository converts between `OrderEntity` and the Domain `Order` in one place. If you take this stretch, add the EF Core packages to Infrastructure (`Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design` with `PrivateAssets="All"`), add a `ShopDbContext` with a `DbSet<OrderEntity>`, register it in `Shop.Api` with `UseSqlite`, then run `dotnet ef migrations add InitialCreate` and `dotnet ef database update` from the Infrastructure folder. Keep all SQL or EF Core code in this project only.
7. Make the API controller thin: it reads the request, calls the handler, and returns the new order Id. No price checks in the controller.
8. After you read note 03 (Testing with xUnit), create the test project with these four commands, then write three unit tests: a valid order has the right total; a negative price is rejected; an order with no lines is rejected.

   ```bash
   dotnet new xunit -n Shop.Tests
   dotnet add Shop.Tests/Shop.Tests.csproj package xunit xunit.runner.visualstudio
   dotnet add Shop.Tests/Shop.Tests.csproj reference Shop.Application/Shop.Application.csproj
   dotnet test
   ```

   I can also open `tests/DotNetForge.Tests` in this repo to see a working xUnit project before I write my own.
9. Run `dotnet build` and `dotnet test`. Fix every error before you move on.

## Acceptance criteria

- [ ] `Order.Total` is computed from the lines, never set by hand.
- [ ] A bad price or a bad quantity throws before anything is saved.
- [ ] The controller contains no business rules.
- [ ] The handler is tested with a fake repository, with no database.
- [ ] All three unit tests pass.
- [ ] The Domain project has no reference to EF Core, ASP.NET Core, or a database package. Check it for real: run `dotnet list Shop.Domain/Shop.Domain.csproj package` and confirm no EF Core or ASP.NET Core package is listed — a build never warns about layering, so there is no warning to look for.

## My review checklist

- [ ] Can you change the database without touching the Domain or the Application? If not, the split is fake.
- [ ] Is there one place for each rule? Search for the price check: it should appear once.
- [ ] Are the names honest? `CreateOrderHandler` is honest. `OrderManager` is not.
- [ ] Is the repository interface small? A repository with 20 methods is a smell.
- [ ] Did you add a layer without a reason? Every new project or folder should protect against a real change.
- [ ] Would a new reader find the order rule without asking where it lives? If not, the structure is unclear.
