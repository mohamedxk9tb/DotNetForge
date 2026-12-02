# 03 — Relationships

## TL;DR

I model the real business: one category has many products. I keep the foreign key and the navigation property, I block deletes that would wipe data, and my API never returns entities.

## The problem I hit

I deleted a category and all its products vanished with no warning. Then my API returned a product with a `null` category. Then my JSON looped forever: a category held products, each product held its category. Three bugs, one cause: I had not said what the relationship really was.

## How it works

```csharp
public class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Product> Products { get; set; } = [];
}

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }

    // Foreign key.
    public int CategoryId { get; set; }

    // Navigation property.
    public Category? Category { get; set; }

    // Many-to-many: the tags on this product (see below).
    public List<Tag> Tags { get; set; } = [];
}
```

```csharp
// In StoreDbContext.OnModelCreating — it runs once when EF Core builds
// the model, and modelBuilder is how I describe each relationship.
// Deleting a category is blocked while it has products.
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Product>()
        .HasOne(p => p.Category)
        .WithMany(c => c.Products)
        .HasForeignKey(p => p.CategoryId)
        .OnDelete(DeleteBehavior.Restrict);
}
```

```csharp
// One query, products with their category.
var products = await db.Products
    .Include(p => p.Category)
    .ToListAsync();
```

`CategoryId` is an `int`, not nullable, so every product must have a category. I keep it to set a relationship without loading the whole category. `Category` stays `null` until I load it with `Include` or `Select`. I return a DTO from my API, never the entity. A DTO (data transfer object — see [tools/glossary.md](../../tools/glossary.md)) is a small shape I build for the client — only the fields the client needs, so there are no JSON loops and no leaked fields.

> 💡 **Why this matters:** the delete rule is a data safety rule: `Restrict` turns a silent wipe of 40 products into a loud error.

### Delete behavior: the default is Cascade, not nothing

A required foreign key (`int`, not `int?`) defaults to `Cascade`: deleting the parent deletes the children. An optional one defaults to `ClientSetNull`. I never rely on the default — I write `OnDelete` so the choice is visible in review. In the store-api I use `Restrict` for `Category → Product` and `Order → Product`: an order is history, never deleted as a side effect.

### Many-to-many: products and tags

I use many-to-many only when the business really is many-to-many:

```csharp
public class Tag
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Product> Products { get; set; } = [];
}

// No join entity class needed for a plain link.
// Same method as above: OnModelCreating in StoreDbContext.
modelBuilder.Entity<Product>()
    .HasMany(p => p.Tags)
    .WithMany(t => t.Products);

// With a join entity, when the link itself carries data:
public class ProductTag
{
    public int ProductId { get; set; }
    public int TagId { get; set; }
    public DateTime AddedAt { get; set; }
}

// The link itself is the key: the two ids together identify one row.
modelBuilder.Entity<ProductTag>()
    .HasKey(pt => new { pt.ProductId, pt.TagId });
```

Tags are many-to-many on purpose: one product carries many tags, and one tag sits on many products. If the business really means one tag per product, a many-to-many link lets a product carry two tags that say the same thing, and my filters count it twice.

## What can go wrong

- `Cascade` left as default: one delete wipes a whole category.
- A missing `Include`: `p.Category.Name` throws a `NullReferenceException`.
- Returning entities: JSON loops and leaked fields.
- An optional foreign key (`int?`): products with no category, blank on the store page.
- Setting the navigation instead of the foreign key id loads a row I do not need.

> ⚠️ **Watch out:** to check what EF Core thinks my relationship is, I run `dotnet ef migrations add AddProductCategory` and read it — never a throwaway name like `Test`, which leaves junk behind. Then I run `dotnet ef migrations remove` if I only wanted to look. The foreign key and delete rule are written there in plain code.

## When to use it

| Situation | My choice |
|---|---|
| One parent, many children | One-to-many with `Restrict` delete |
| A real many-to-many (tags) | `HasMany().WithMany()`; join entity only if the link has data |
| A read endpoint | `Select` into a DTO, no `Include` |
| An edit endpoint | `Include`, then save the tracked entity |

## Try it

1. Seed 2 categories and 6 products, load them with `Include`, print each product with its category name.
2. Try to delete a category that still has products, and record the error.
3. Write a `ProductDto` with `Select` and no `Include`, and print the result.

> 📌 **Remember:** the relationship must match the business rule in words, not just in code. If I cannot say the rule in one sentence, the model is wrong.

## Exit checklist

- [ ] My foreign key is required when every child needs a parent.
- [ ] My delete behavior is written down, not a default.
- [ ] My API returns DTOs, not entities.
- [ ] I can say when many-to-many is right — and when not.

---

← Previous: [Migrations](07-migrations.md) | [Next: Good Queries and the N+1 Problem →](04-good-queries-n-plus-1.md) | [↑ Level contents](../README.md)

Task: [task3.md](../tasks/task3.md) | Example: [03-relationships.cs](../examples/03-relationships.cs)
