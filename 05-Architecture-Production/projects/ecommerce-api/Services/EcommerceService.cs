// EcommerceService — the Application layer in one small class.
// It owns the persistent store (EF Core), the validation, and the order rules.
// The API layer (Api/Program.cs) only maps HTTP to this service.
// The API never returns entities: every method below returns a DTO.
// Paging always returns { items, total, page, pageSize }, never a bare list.

using EcommerceApi.Data;
using EcommerceApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EcommerceApi.Services;

public sealed record CreateProductRequest(string Name, string Category, decimal Price, int Stock);
public sealed record UpdateProductRequest(string Name, string Category, decimal Price, int Stock);
public sealed record CreateOrderRequest(string CustomerName, List<CreateOrderItemRequest> Items);
public sealed record CreateOrderItemRequest(Guid ProductId, int Quantity);

public sealed record ProductDto(Guid Id, string Name, string Category, decimal Price, int Stock, DateTimeOffset CreatedAt);
public sealed record OrderLineDto(Guid ProductId, string ProductName, decimal Price, int Quantity);
public sealed record OrderDto(Guid Id, string CustomerName, string Status, decimal Total, DateTimeOffset CreatedAt, List<OrderLineDto> Lines);
public sealed record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize);

public sealed class EcommerceService
{
    private readonly ShopDbContext _db;
    private readonly ILogger<EcommerceService> _logger;

    public EcommerceService(ShopDbContext db, ILogger<EcommerceService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<ProductDto>> GetProductsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var size = Math.Clamp(pageSize, 1, 50);
        var number = Math.Max(page, 1);
        var total = await _db.Products.CountAsync(ct);
        // The offset is a long: (page - 1) * size in int wraps past
        // int.MaxValue, and a wrapped (negative) offset would Skip
        // backwards into the middle of the list. Past the end there
        // is simply an empty page — never a wrapped one.
        var offset = (long)(number - 1) * size;
        if (offset >= total)
            return new PagedResult<ProductDto>([], total, number, size);
        var items = await _db.Products.AsNoTracking()
            .OrderBy(p => p.Name)
            .Skip((int)offset).Take(size)
            .ToListAsync(ct);
        return new PagedResult<ProductDto>(items.Select(ToDto).ToList(), total, number, size);
    }

    public async Task<ProductDto?> GetProductAsync(Guid id, CancellationToken ct = default)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        return product is null ? null : ToDto(product);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        ValidateProduct(request.Name, request.Category, request.Price, request.Stock);

        var product = new Product
        {
            Name = request.Name,
            Category = request.Category,
            Price = request.Price,
            Stock = request.Stock
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Product created: {ProductId} {Name}", product.Id, product.Name);
        return ToDto(product);
    }

    public async Task<ProductDto?> UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default)
    {
        ValidateProduct(request.Name, request.Category, request.Price, request.Stock);

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null)
            return null;

        product.Name = request.Name;
        product.Category = request.Category;
        product.Price = request.Price;
        product.Stock = request.Stock;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Product updated: {ProductId} {Name}", product.Id, product.Name);
        return ToDto(product);
    }

    public async Task<bool> DeleteProductAsync(Guid id, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null)
            return false;

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Product deleted: {ProductId}", id);
        return true;
    }

    public async Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, string userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User id is required.", nameof(userId));
        if (string.IsNullOrWhiteSpace(request.CustomerName))
            throw new ArgumentException("Customer name is required.", nameof(request));
        if (request.Items is null || request.Items.Count == 0)
            throw new ArgumentException("Order must contain at least one item.", nameof(request));

        // I check every item's quantity FIRST, before I look up any product.
        // A bad quantity is a 400 (bad input), not a 404 (missing product):
        // the validation order decides which error the client sees.
        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
                throw new ArgumentException("Quantity must be positive.", nameof(request));
        }

        // Phase 1: validate everything first. No stock changes here,
        // so a failing item can never leave a partial deduction behind.
        // I check each item (product exists), then I check the combined
        // quantity per product, so the same product listed twice in one
        // order is judged on its total.
        var wanted = new Dictionary<Guid, int>();
        var products = new Dictionary<Guid, Product>();
        foreach (var item in request.Items)
        {
            // AsNoTracking: I only read the products here. The stock change
            // below is an atomic UPDATE, not a write of these entities.
            var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == item.ProductId, ct)
                ?? throw new KeyNotFoundException($"Product {item.ProductId} was not found.");
            wanted[item.ProductId] = wanted.TryGetValue(item.ProductId, out var total)
                ? total + item.Quantity
                : item.Quantity;
            products[item.ProductId] = product;
        }

        foreach (var (productId, quantity) in wanted)
        {
            var product = products[productId];
            if (product.Stock < quantity)
                throw new InvalidOperationException($"Not enough stock for {product.Name}.");
        }

        // Phase 2: every check passed, so I deduct the stock and save the
        // order in one transaction. The deduction is one atomic UPDATE per
        // product (WHERE Stock >= qty): two orders racing for the last item
        // cannot both pass, because the second UPDATE matches zero rows.
        // A read-then-check in C# cannot promise that — the stock can
        // change between my check and my save.
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            foreach (var (productId, quantity) in wanted)
            {
                var deducted = await _db.Products
                    .Where(p => p.Id == productId && p.Stock >= quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(p => p.Stock, p => p.Stock - quantity), ct);
                if (deducted == 0)
                    throw new InvalidOperationException($"Not enough stock for {products[productId].Name}.");
            }

            // Prices come from my own store, never from the client.
            var lines = request.Items
                .Select(item =>
                {
                    var product = products[item.ProductId];
                    return new OrderLine(product.Id, product.Name, product.Price, item.Quantity);
                })
                .ToList();

            var order = Order.Create(request.CustomerName, userId, lines);
            _db.Orders.Add(order);
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            _logger.LogInformation(
                "Order created: {OrderId} for {Customer} total {Total}",
                order.Id, order.CustomerName, order.Total);
            return ToDto(order);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    // A customer sees only their own orders; an Admin sees all of them.
    // The total counts only the orders this caller can see, so a
    // customer can never learn how many orders other people placed.
    public async Task<PagedResult<OrderDto>> ListOrdersAsync(int page, int pageSize, string? callerUserId, bool isAdmin, CancellationToken ct = default)
    {
        var size = Math.Clamp(pageSize, 1, 50);
        var number = Math.Max(page, 1);
        var visible = isAdmin
            ? _db.Orders.AsNoTracking()
            : _db.Orders.AsNoTracking().Where(o => o.UserId == callerUserId);
        var total = await visible.CountAsync(ct);
        // Long offset, same as GetProductsAsync: an int offset wraps
        // past int.MaxValue, and a page past the end is empty.
        var offset = (long)(number - 1) * size;
        if (offset >= total)
            return new PagedResult<OrderDto>([], total, number, size);
        // Newest first — sorted here, in memory, not in the query:
        // SQLite cannot ORDER BY a DateTimeOffset column at all, and
        // no translatable form of the sort holds on every query shape
        // (UtcTicks translates on the filtered query but not on the
        // unfiltered one). Sorting in memory is also the exact sort:
        // a text sort of the stored values would mis-order orders
        // whose offsets differ. The page still comes from the ordered
        // list, so the response shape is unchanged.
        var all = await visible
            .Include(o => o.Lines)
            .ToListAsync(ct);
        var items = all
            .OrderByDescending(o => o.CreatedAt)
            .Skip((int)offset).Take(size)
            .ToList();
        return new PagedResult<OrderDto>(items.Select(ToDto).ToList(), total, number, size);
    }

    // Owner or Admin only. A non-owner gets null — the same 404 as a
    // missing order — so nobody can probe whether an order id exists.
    public async Task<OrderDto?> GetOrderAsync(Guid id, string? callerUserId, bool isAdmin, CancellationToken ct = default)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null)
            return null;
        if (!isAdmin && order.UserId != callerUserId)
            return null;
        return ToDto(order);
    }

    // Owner or Admin only (same 404-as-missing rule as GetOrderAsync).
    // The cancel is one transaction: first a conditional transition —
    // the UPDATE only matches a Created order, so two cancels racing
    // each other cannot both succeed — then the stock goes back, then
    // the commit. If the transition matches zero rows the order is
    // gone or already non-Created, and I throw: the endpoint turns
    // that into a 409 with its fixed message.
    public async Task<OrderDto?> CancelOrderAsync(Guid id, string? callerUserId, bool isAdmin, CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null)
            return null;
        if (!isAdmin && order.UserId != callerUserId)
            return null;

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var transitioned = await _db.Orders
                .Where(o => o.Id == id && o.Status == "Created")
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(o => o.Status, "Cancelled"), ct);
            if (transitioned == 0)
                throw new InvalidOperationException("Only a Created order can be cancelled.");

            // Cancelling returns the stock, so a cancelled order never holds items hostage.
            // The return is one atomic UPDATE per line: two cancels racing for the
            // same product add their quantities instead of overwriting each other.
            // A product deleted since the order is simply skipped (zero rows match).
            // This runs inside the transaction above, so a failed cancel
            // can never leave the stock half-restored.
            foreach (var line in order.Lines)
            {
                await _db.Products
                    .Where(p => p.Id == line.ProductId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(p => p.Stock, p => p.Stock + line.Quantity), ct);
            }

            // ExecuteUpdateAsync writes straight to the database and
            // leaves this tracked order untouched, so I set its status
            // in memory too: the DTO I return must say Cancelled.
            order.Status = "Cancelled";
            await transaction.CommitAsync(ct);

            _logger.LogInformation("Order cancelled: {OrderId}", order.Id);
            return ToDto(order);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    private static void ValidateProduct(string name, string category, decimal price, int stock)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category is required.", nameof(category));
        if (price <= 0)
            throw new ArgumentException("Price must be positive.", nameof(price));
        if (stock < 0)
            throw new ArgumentException("Stock cannot be negative.", nameof(stock));
    }

    private static ProductDto ToDto(Product p)
        => new(p.Id, p.Name, p.Category, p.Price, p.Stock, p.CreatedAt);

    private static OrderDto ToDto(Order o)
        => new(o.Id, o.CustomerName, o.Status, o.Total, o.CreatedAt,
            o.Lines.Select(l => new OrderLineDto(l.ProductId, l.ProductName, l.Price, l.Quantity)).ToList());
}
