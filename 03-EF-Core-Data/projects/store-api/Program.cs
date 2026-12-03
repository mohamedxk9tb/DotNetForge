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

    var query = db.Products.AsNoTracking();

    if (!string.IsNullOrWhiteSpace(search))
    {
        // EF.Functions.Like becomes SQL LIKE. On SQLite, LIKE is
        // case-insensitive for plain letters. But my term starts
        // with %, so this search scans the table: the NOCASE index
        // on Product.Name only helps a prefix search (term%), not
        // a %term% search. I keep the % on both sides on purpose:
        // "phone" must still match "iPhone". At real size I need
        // full-text search instead (see note 06). I never call
        // ToLower() on the column: it would stop the index from
        // being used where it could help.
        var clean = search.Trim();
        if (clean.Length > 100) clean = clean[..100];
        var term = $"%{clean}%";
        query = query.Where(p => EF.Functions.Like(p.Name, term));
    }

    if (categoryId is not null)
    {
        query = query.Where(p => p.CategoryId == categoryId);
    }

    var totalCount = await query.CountAsync();

    // I compute the offset in long: (page - 1) * pageSize passes
    // int.MaxValue for a huge page, and a wrapped-around negative
    // offset would silently return page 1's rows again. Past the
    // last row, I return an empty page with the requested page
    // number, not page 1's rows.
    var offset = (long)(page - 1) * pageSize;

    var items = offset >= totalCount
        ? new List<ProductDto>()
        : await query
            .OrderBy(p => p.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Stock, p.Category!.Name))
            .ToListAsync();

    return Results.Ok(new PagedResult<ProductDto>(items, totalCount, page, pageSize));
});

app.MapGet("/products/{id:int}", async (StoreDbContext db, int id) =>
{
    // No AsNoTracking() here: Select into a DTO is never tracked,
    // so the call would change nothing.
    var product = await db.Products
        .Where(p => p.Id == id)
        .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Stock, p.Category!.Name))
        .FirstOrDefaultAsync();

    return product is null ? Results.NotFound(new { Error = "Product not found." }) : Results.Ok(product);
});

app.MapPost("/products", async (StoreDbContext db, CreateProductRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) || request.Price < 0 || request.Stock < 0)
    {
        return Results.BadRequest(new { Error = "Name is required. Price and stock must be zero or more." });
    }

    var category = await db.Categories
        .Where(c => c.Id == request.CategoryId)
        .Select(c => c.Name)
        .FirstOrDefaultAsync();
    if (category is null)
    {
        return Results.BadRequest(new { Error = "Category does not exist." });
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

    // The category exists, so I return its real name, not an empty string.
    return Results.Created($"/products/{product.Id}", new ProductDto(product.Id, product.Name, product.Price, product.Stock, category));
});

// POST /products/1/purchase  { "quantity": 2 }
// The stock change is a conditional update: it only succeeds when
// Stock >= quantity, and I check how many rows changed. Two buyers
// of the last item cannot both pass: the second update changes
// zero rows and gets "Not enough stock." instead of selling stock
// that does not exist.
app.MapPost("/products/{id:int}/purchase", async (StoreDbContext db, int id, PurchaseRequest request) =>
{
    if (request.Quantity <= 0)
    {
        return Results.BadRequest(new { Error = "Quantity must be at least 1." });
    }

    await using var transaction = await db.Database.BeginTransactionAsync();

    var affected = await db.Products
        .Where(p => p.Id == id && p.Stock >= request.Quantity)
        .ExecuteUpdateAsync(p => p.SetProperty(x => x.Stock, x => x.Stock - request.Quantity));

    if (affected == 0)
    {
        await transaction.RollbackAsync();
        var exists = await db.Products.AnyAsync(p => p.Id == id);
        return exists ? Results.BadRequest(new { Error = "Not enough stock." }) : Results.NotFound(new { Error = "Product not found." });
    }

    var product = await db.Products.FindAsync(id);
    if (product is null)
    {
        // The row existed when the stock update ran, but it is gone
        // now: someone deleted it in between. I roll the stock change
        // back instead of crashing on a null product.
        await transaction.RollbackAsync();
        return Results.NotFound(new { Error = "Product not found." });
    }

    var order = new Order
    {
        ProductId = id,
        Quantity = request.Quantity,
        // Price and name snapshot: the order keeps what the customer
        // paid and saw, even if the product price changes later.
        UnitPrice = product.Price,
        ProductName = product.Name,
    };
    db.Orders.Add(order);
    await db.SaveChangesAsync();
    await transaction.CommitAsync();

    var total = Pricing.ApplyDiscount(Pricing.LineTotal(order.UnitPrice, order.Quantity));
    // FindAsync reads the stock after the conditional update, so
    // product.Stock is already the remaining stock.
    return Results.Ok(new { product.Id, product.Name, remainingStock = product.Stock, total });
});

app.Run();

public record ProductDto(int Id, string Name, decimal Price, int Stock, string CategoryName);
public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize);
public record CreateProductRequest(string Name, decimal Price, int Stock, int CategoryId);
public record PurchaseRequest(int Quantity);

// Lets WebApplicationFactory find Program in tests.
// See tests/DotNetForge.Tests.
public partial class Program { }
