using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// SQLite: a single local file, no server to install.
// To switch to SQL Server, see the project README.
builder.Services.AddDbContext<StoreDbContext>(options =>
    options.UseSqlite("Data Source=store.db"));

var app = builder.Build();

// Create the database from migrations and seed it on first run.
// Development only: in production, run migrations in the deploy step
// instead, so a production start never seeds demo data.
if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
        await db.Database.MigrateAsync();
        await SeedData.SeedAsync(db);
    }
}

app.MapGet("/", () => Results.Ok(new { name = "Store API", version = "1.0" }));

// GET /products?page=1&pageSize=20&search=phone&categoryId=1
app.MapGet("/products", async (StoreDbContext db, string? search, int? categoryId, int page = 1, int pageSize = 20) =>
{
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 50);

    var query = db.Products.AsNoTracking().AsQueryable();

    if (!string.IsNullOrWhiteSpace(search))
    {
        // Lowercase both sides: Contains is case-sensitive on SQLite,
        // so searching "phone" would miss "Phone Stand" without this.
        var term = search.Trim().ToLowerInvariant();
        query = query.Where(p => p.Name.ToLower().Contains(term));
    }

    if (categoryId is not null)
    {
        query = query.Where(p => p.CategoryId == categoryId);
    }

    var totalCount = await query.CountAsync();

    var items = await query
        .OrderBy(p => p.Id)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Stock, p.Category!.Name))
        .ToListAsync();

    return Results.Ok(new PagedResult<ProductDto>(items, totalCount, page, pageSize));
});

app.MapGet("/products/{id:int}", async (StoreDbContext db, int id) =>
{
    var product = await db.Products
        .AsNoTracking()
        .Where(p => p.Id == id)
        .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Stock, p.Category!.Name))
        .FirstOrDefaultAsync();

    return product is null ? Results.NotFound() : Results.Ok(product);
});

app.MapPost("/products", async (StoreDbContext db, CreateProductRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) || request.Price < 0 || request.Stock < 0)
    {
        return Results.BadRequest("Name is required. Price and stock must be zero or more.");
    }

    var categoryExists = await db.Categories.AnyAsync(c => c.Id == request.CategoryId);
    if (!categoryExists)
    {
        return Results.BadRequest("Category does not exist.");
    }

    var product = new Product
    {
        Name = request.Name.Trim(),
        Price = request.Price,
        Stock = request.Stock,
        CategoryId = request.CategoryId,
    };

    db.Products.Add(product);
    await db.SaveChangesAsync();

    return Results.Created($"/products/{product.Id}", new ProductDto(product.Id, product.Name, product.Price, product.Stock, string.Empty));
});

// POST /products/1/purchase  { "quantity": 2 }
// The order and the stock change save in one SaveChangesAsync call,
// so they succeed together or fail together. There is no half order.
app.MapPost("/products/{id:int}/purchase", async (StoreDbContext db, int id, PurchaseRequest request) =>
{
    if (request.Quantity <= 0)
    {
        return Results.BadRequest("Quantity must be at least 1.");
    }

    var product = await db.Products.FindAsync(id);
    if (product is null)
    {
        return Results.NotFound();
    }

    if (product.Stock < request.Quantity)
    {
        return Results.BadRequest("Not enough stock.");
    }

    product.Stock -= request.Quantity;
    db.Orders.Add(new Order { ProductId = id, Quantity = request.Quantity });
    await db.SaveChangesAsync();

    return Results.Ok(new { product.Id, product.Name, remainingStock = product.Stock });
});

app.Run();

public record ProductDto(int Id, string Name, decimal Price, int Stock, string CategoryName);
public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize);
public record CreateProductRequest(string Name, decimal Price, int Stock, int CategoryId);
public record PurchaseRequest(int Quantity);
