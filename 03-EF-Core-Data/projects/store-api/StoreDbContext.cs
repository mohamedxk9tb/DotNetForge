using Microsoft.EntityFrameworkCore;

public sealed class StoreDbContext : DbContext
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // One category has many products. Deleting a category that
        // still has products is blocked, so products are never
        // deleted by accident.
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // An order points at the product it bought. Deleting a product
        // that has orders is blocked too: an order is history, and I
        // never delete history as a side effect. I chose Restrict here
        // on purpose; Cascade would erase orders with the product.
        modelBuilder.Entity<Order>()
            .HasOne(o => o.Product)
            .WithMany()
            .HasForeignKey(o => o.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Names: 200 characters max. HasMaxLength is a model rule;
        // on SQLite it does not add a database check, so the length
        // is enforced by my API validation, not by the database.
        modelBuilder.Entity<Category>()
            .Property(c => c.Name)
            .HasMaxLength(200);
        modelBuilder.Entity<Product>()
            .Property(p => p.Name)
            .HasMaxLength(200);

        // Two categories must not share a name.
        modelBuilder.Entity<Category>()
            .HasIndex(c => c.Name)
            .IsUnique();

        // Money and stock can never go below zero. These CHECK
        // constraints run in the database, so even a bug in my code
        // cannot save a negative price or a negative stock.
        modelBuilder.Entity<Product>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_Products_Price_NonNegative", "\"Price\" >= 0");
                t.HasCheckConstraint("CK_Products_Stock_NonNegative", "\"Stock\" >= 0");
            });
        modelBuilder.Entity<Order>()
            .ToTable(t => t.HasCheckConstraint("CK_Orders_Quantity_NonNegative", "\"Quantity\" >= 0"));

        // SQLite notes I must not forget:
        // - Price is decimal(18, 2) in my model, but SQLite has no
        //   real DECIMAL type: it stores the value as TEXT. The
        //   precision is a promise in my code, not in the database.
        //   SQL Server keeps real decimal precision.
        // - DateTime loses its Kind on SQLite: a UTC value comes back
        //   as Unspecified. I always store UTC and I always treat a
        //   value read back as UTC.
        modelBuilder.Entity<Product>()
            .Property(p => p.Price)
            .HasPrecision(18, 2);

        // The order keeps the price from the moment of purchase, so the
        // snapshot gets the same decimal(18, 2) promise as Price. I
        // forgot this line once: the model then disagreed with the
        // snapshot, and MigrateAsync refused to run with "pending
        // model changes" — even though the database itself (TEXT on
        // SQLite) would not have changed at all.
        modelBuilder.Entity<Order>()
            .Property(o => o.UnitPrice)
            .HasPrecision(18, 2);

        // The search endpoint filters by name. This NOCASE index
        // helps only a prefix search (term%): the endpoint searches
        // %term%, so it scans the table anyway — I keep the % on
        // both sides so "phone" still matches "iPhone", and at real
        // size I need full-text search instead (see note 06). The
        // index still pays off for a prefix search, so the query
        // must not call ToLower() on the column: ToLower() would
        // stop the database from using this index even there.
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.Name)
            .HasDatabaseName("IX_Products_Name");
        modelBuilder.Entity<Product>()
            .Property(p => p.Name)
            .UseCollation("NOCASE");
    }
}
