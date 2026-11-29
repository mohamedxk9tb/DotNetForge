# 03 — Relationships

## The real problem

A store has products and categories. A product belongs to one category. A category has many products. That sounds simple, until the API returns a product and the category is `null`, or the JSON response loops forever because a category holds products and each product holds its category again. Or a developer deletes a category and all its products vanish with no warning. Relationships are where EF Core stops being a simple table mapper and starts being a model of your real business. Get the relationship wrong, and your data is wrong in ways that look fine until production.

## Options

**Option A: Store only the foreign key, no navigation property.** The `Product` has a `CategoryId` integer and nothing else. This is simple and safe. To show a category name, you join by hand. But every query needs a manual join, and the code gets noisy fast.

**Option B: Use navigation properties and let EF Core manage the relationship.** `Product` has a `Category` object, and `Category` has a `Products` list. EF Core handles the join and the foreign key. This is the normal path, but you must control loading, or you get extra queries.

**Option C: Model everything as many-to-many with a join table you own.** This is the right choice only when a product really belongs to many categories and a category really has many products. If the business is one-to-many, a many-to-many model adds a table and confusion for nothing.

## Trade-offs

Option A never surprises you, but it makes simple reads painful. You write joins for things EF Core would do in one line. Option B is the most productive, but it has two costs: you must learn eager loading, and you must stop JSON loops, usually by returning a DTO instead of the entity. Option C is the most flexible, but flexibility you do not need is just complexity. A join table with no business meaning is a bug waiting to happen. Pick the model that matches the real business, not the model that looks clever.

## The senior decision and why

Choose Option B for the normal case: navigation properties, one-to-many, with the foreign key shown on the entity too. Keep the `CategoryId` so you can set a relationship without loading the whole category. Keep the `Category` navigation so you can load it when you need it. And never return entities from an API. Return a DTO with only the fields the client needs.

## Code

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
// In OnModelCreating, make the rule clear: deleting a category is blocked
// while it still has products.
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

## Line-by-line walkthrough

`Category.Products` is a list of products. `Product.CategoryId` is the foreign key column in the database. It is an `int`, not nullable, so every product must have a category. `Product.Category` is the navigation property. It is nullable (`Category?`) because EF Core fills it only when you load it. If you do not load it, it stays `null`, and that is normal. In `OnModelCreating`, `HasOne` and `WithMany` describe the one-to-many shape. `HasForeignKey` names the key column. `OnDelete(Restrict)` says the database will refuse to delete a category that still has products. The `Include` call tells EF Core to join the category table in the same query, so `p.Category.Name` works without a second trip to the database.

## What can go wrong in production

`DeleteBehavior.Cascade` is the default in some setups, and it can delete a whole category of products with one delete call. That is a data loss bug, not a feature. A missing `Include` means the navigation is `null`, and code that reads `p.Category.Name` throws a `NullReferenceException` on the live site. Returning entities from an API can loop forever, or leak fields you did not mean to share. A many-to-many that should be one-to-many lets a product appear in two categories, and reports double-count it. An optional foreign key (`int?`) lets products exist with no category, and the store page shows blank categories.

## How to debug it

When a navigation is `null`, first ask: did I `Include` it? If not, add `Include` or use a `Select` that reads the field. When a delete removes too much, open `OnModelCreating` and read the `OnDelete` rule. When JSON loops, stop returning the entity and return a DTO. When a query is slow, log the SQL and count the queries. One `Include` is one join. Ten separate loads mean the loading code is wrong. To check what EF Core thinks the relationship is, run `dotnet ef migrations add Test` and read the migration: the foreign key and the delete rule are written there in plain code.

## How a senior would review this in a PR

A senior checks four things. Does the relationship match the business rule, in words, not just in code? Is the delete behavior chosen on purpose, and is it `Restrict` or `SetNull` unless cascade is truly wanted? Does the API return a DTO, not the entity? Does the query load the navigation it uses, with `Include` or `Select`, and nothing it does not use? If a new collection navigation appears on a hot endpoint, the senior asks for the query count, because a new list on an entity is often a new N+1 problem.

## Common mistakes

- Returning entities from API endpoints and getting JSON loops or leaked fields.
- Reading a navigation property without `Include` and getting `null`.
- Leaving cascade delete on, then deleting a parent by accident.
- Adding a many-to-many when the business is one-to-many.
- Making the foreign key nullable when every product must have a category.
- Setting the navigation object instead of the foreign key id, which loads a row you do not need.
- Forgetting to configure the relationship and letting EF Core guess, then being surprised by the guess.

---

← Previous: [EF Core Setup and Migrations](02-ef-core-setup-migrations.md) | [Next: Good Queries and the N+1 Problem →](04-good-queries-n-plus-1.md) | [↑ Level contents](../README.md)
