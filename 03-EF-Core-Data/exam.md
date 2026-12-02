# Level 3 Exam — Data with EF Core

Answer all 11 questions. Do not look at `exam-solutions.md` until you finish. Time: 45 minutes.

## Part A — Multiple Choice (4 questions)

### Q1. What is the N+1 problem?

A. The database runs one query too many because of a bad index.
B. A list page runs one query for the list, then one extra query for each row when the code runs a separate query per row inside a loop.
C. A migration runs twice and creates a duplicate table.
D. A transaction runs one extra time and saves the same order twice.

### Q2. You add a new non-nullable column to a table that already has 10,000 rows. What happens when the migration runs?

A. It works, because EF Core fills the old rows with zero.
B. It works, because the column is added as nullable first.
C. It fails, because the old rows have no value for the new column.
D. It works, but only on SQLite, not on SQL Server.

### Q3. Which line makes sure a list endpoint never returns the whole table?

A. `.OrderBy(p => p.Id)`
B. `.AsNoTracking()`
C. `.Take(pageSize)` with `pageSize` capped at 50
D. `.Include(p => p.Category)`

### Q4. A customer order must create an order row AND reduce stock. What is the correct rule?

A. Save the order first, then save the stock change. If the second save fails, fix it by hand.
B. Save both changes with one `SaveChangesAsync` call, so they succeed or fail together.
C. Save the stock first, because stock is more important than the order.
D. Do not use a transaction. Transactions are too slow for orders.

## Part B — Code Reading (3 questions)

### Q5. Read this code. How many database queries run when there are 30 products, and what is the problem?

Assume each product has a different category, and no category is already tracked.

```csharp
var products = await db.Products.ToListAsync();
foreach (var p in products)
{
    var category = await db.Categories.FindAsync(p.CategoryId);
    Console.WriteLine(p.Name + " - " + category!.Name);
}
```

### Q6. Read this code. What goes wrong when two customers buy the last item at the same time?

```csharp
var product = await db.Products.FindAsync(productId);
if (product!.Stock < quantity)
{
    throw new InvalidOperationException("Not enough stock.");
}
product.Stock -= quantity;
await db.SaveChangesAsync();
```

### Q7. Read this code. What is wrong with this pagination?

```csharp
var page = await db.Products
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();
```

## Part C — Design and Trade-offs (4 questions)

### Q8. A category has 2,000 products. A user opens the category page, which shows 20 products and the category name. You can use `Include` or `Select` into a DTO. Which do you choose, and why? When would you choose the other one?

### Q9. Your team needs to change the database: rename a column and add a new table. One developer says, "Just edit the production database by hand, it is faster." Explain why the team should use a migration instead, and what can go wrong if they edit by hand.

### Q10. A feed page shows new products as users scroll down, forever, with no page numbers. The table will grow to 1,000,000 rows. Would you use offset pagination (`Skip` / `Take`) or cursor pagination? Explain your choice, including one cost of the option you did not choose.

### Q11. Look at the timeline diagram in note 05. Two buyers buy the last item at the same time. Both read stock 1, both save stock 0. What went wrong, and what does the last box of the diagram say is the fix? What does the number of rows changed tell me?
