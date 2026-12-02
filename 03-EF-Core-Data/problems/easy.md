# Easy Problems — Level 3

Solve each problem with SQL or a small EF Core query. Use the hints if you get stuck. Do not look for a full solution.

## 1. The Empty Shelf

**Story:** A store owner opens the admin page and sees only categories that have products. The "Winter Sale" category is empty, but it must still appear in the list, with a count of 0.

**Goal:** Write a query that returns every category name with its product count, including empty categories.

**Hints:**
- An `INNER JOIN` drops rows with no match. What join keeps them?
- Count the product id, not the category id.
- Group the result by the category id and name together, not by name alone.

## 2. The Top 5

**Story:** The home page has a "Newest arrivals" box with room for exactly 5 products. Right now it shows 5 random products, because the query has no order.

**Goal:** Write a LINQ query that returns the 5 newest in-stock products, with only `Id`, `Name`, and `Price`.

**Hints:**
- You need a date column to sort by, such as `CreatedAt`.
- Newest first means descending order.
- Take the rows after you sort, not before.

## 3. The Missing Category

**Story:** A new product was added through a form, but the code only set the category name, not the category id. The product saved with no category, and the store page shows a blank where the category should be.

**Goal:** Explain why the product has no category, and change the model so a product cannot be saved without a category.

**Hints:**
- Look at the type of the foreign key. Is it `int` or `int?`?
- A required foreign key blocks the bad save at the database level.
- Setting the navigation object is not the same as setting the id.

## 4. The Slow Search

**Story:** A user searches for "phone". The search takes 6 seconds, even though the table has only 2,000 products. The code loads all products into memory first, then filters them in C#.

**Goal:** Rewrite the query so the filter runs in the database, and return only the first 20 matches.

**Hints:**
- The filter must be before `ToListAsync()`, not after it.
- `Contains` in LINQ becomes `LIKE` in SQL.
- Limit the result with `Take`.

## 5. The Vanishing Products

**Story:** An admin deleted a category called "Old Stock" to clean up the store. All 40 products in that category disappeared too, and no one noticed for a week.

**Goal:** Change the delete behavior so deleting a category with products is blocked, and explain what the old behavior was doing.

**Hints:**
- The delete rule lives in `OnModelCreating`, in the relationship setup.
- The old rule was probably `Cascade`.
- The safe rule for this case is `Restrict`.
- After the change, you need a new migration.
