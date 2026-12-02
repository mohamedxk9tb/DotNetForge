# 03 — Relationships

## TL;DR

I model the real business: one category has many products. I keep the foreign key and the navigation property, I block deletes that would wipe data, and I never return entities from an API.

## The problem I hit

I deleted a category and all its products vanished with no warning. Then my API returned a product and the category was `null`. Then my JSON looped forever, because a category held products and each product held its category again. Three bugs, one cause: I had not said what the relationship really was.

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

    // Foreign key: the link to the category row.
    public int CategoryId { get; set; }

    // Navigation property: the category object itself.
    public Category? Category { get; set; }
}
```

```csharp
// In OnModelCreating, I make the rule clear: deleting a category is
// blocked while it still has products.
modelBuilder.Entity<Product>()
    .HasOne(p => p.Category)
    .WithMany(c => c.Products)
    .HasForeignKey(p => p.CategoryId)
    .OnDelete(DeleteBehavior.Restrict);
```

```csharp
// Load products with their category in one query.
var products = await db.Products
    .Include(p => p.Category)
    .ToListAsync();
```

`CategoryId` is an `int`, not nullable, so every product must have a category. I keep it so I can set a relationship without loading the whole category. `Category` stays `null` until I load it with `Include` or `Select`. And I return a DTO from my API, never the entity — that stops JSON loops and leaked fields in one move.

💡 **Why this matters:** the delete rule is a data safety rule. `Restrict` turns a silent wipe of 40 products into a loud error I can handle.

### Delete behavior: the default is Cascade, not nothing

A required foreign key (`int`, not `int?`) defaults to `Cascade`: deleting the parent deletes the children. An optional foreign key defaults to `ClientSetNull`. I never rely on the default — I write `OnDelete` in `OnModelCreating` so the choice is visible in review. In the store-api I use `Restrict` for both `Category → Product` and `Order → Product`: an order is history, and I never delete history as a side effect.

### Many-to-many: when a product really has many tags

One-to-many is the default. I use many-to-many only when the business is really many-to-many, for example products and tags:

```csharp
public class Tag
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Product> Products { get; set; } = [];
}

// In OnModelCreating: no join entity class needed for a plain link.
modelBuilder.Entity<Product>()
    .HasMany(p => p.Tags)
    .WithMany(t => t.Products);

// With a join entity, when the link itself carries data (for example,
// when the tag was added):
public class ProductTag
{
    public int ProductId { get; set; }
    public int TagId { get; set; }
    public DateTime AddedAt { get; set; }
}
```

A many-to-many that should be one-to-many lets a product appear in two categories, and my reports double-count it. I pick the model that matches the business, not the one that looks clever.

## What can go wrong

- `Cascade` left on by default, then one delete wipes a whole category.
- A missing `Include`: the navigation is `null`, and reading `p.Category.Name` throws a `NullReferenceException`.
- Returning entities: JSON loops, or fields I did not mean to share.
- An optional foreign key (`int?`): products with no category, and a blank on the store page.
- Setting the navigation object instead of the foreign key id, which loads a row I do not need.

⚠️ **Watch out:** to check what EF Core thinks my relationship is, I run `dotnet ef migrations add AddProductCategory` and read the migration — never a throwaway name like `Test`, which leaves a junk migration behind. The foreign key and the delete rule are written there in plain code.

## When to use it

| Situation | My choice |
|---|---|
| One parent, many children | One-to-many with `Restrict` delete |
| A real many-to-many (tags) | `HasMany().WithMany()`, join entity only if the link carries data |
| A read endpoint | `Select` into a DTO, no `Include` needed |
| An edit endpoint | `Include`, then save the tracked entity |

## Try it

1. Seed 2 categories and 6 products. Load them with `Include` and print each product with its category name.
2. Try to delete a category that still has products. I record the exact error.
3. Write a `ProductDto` with `Select` and no `Include`, and print the result.

📌 **Remember:** the relationship must match the business rule in words, not just in code. If I cannot say the rule in one sentence, my model is wrong.

## Exit checklist

- [ ] My foreign key is required when every child needs a parent.
- [ ] My delete behavior is written down, not left as a default.
- [ ] My API returns DTOs, not entities.
- [ ] I can say when many-to-many is right — and when it is not.

---

← Previous: [EF Core Setup and Migrations](02-ef-core-setup-migrations.md) | [Next: Good Queries and the N+1 Problem →](04-good-queries-n-plus-1.md) | [↑ Level contents](../README.md)
