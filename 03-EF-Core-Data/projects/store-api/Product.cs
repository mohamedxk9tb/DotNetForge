// Models for the store API: a category has many products,
// and a product belongs to one category.

public sealed class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Product> Products { get; set; } = [];
}

public sealed class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign key: every product must belong to a category.
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}

public sealed class Order
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }

    // Price snapshot: the price at the moment of purchase. I copy it
    // from the product when the order is created, so a later price
    // change never rewrites what the customer paid.
    public decimal UnitPrice { get; set; }

    // Name snapshot, for the same reason: the order keeps the name
    // the customer saw, even if the product is renamed later.
    public string ProductName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
