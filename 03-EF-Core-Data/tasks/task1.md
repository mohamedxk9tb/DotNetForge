# Task 1 — Write SQL for a Store Report

Related note: [notes/01-sql-basics-for-backend.md](../notes/01-sql-basics-for-backend.md)

## Goal

Write the SQL for a small store report, run it on a real SQLite database, and prove that it filters and limits in the database — not in your code.

## Steps

1. Create a SQLite database with two tables: `Categories (Id, Name)` and `Products (Id, Name, Price, Stock, CategoryId, CreatedAt)`. Add at least 5 categories and 30 products, with some products out of stock and some categories empty. These are the commands — run them in DB Browser for SQLite (see note 01) or with the `sqlite3` command line:

   ```sql
   CREATE TABLE Categories (
       Id INTEGER PRIMARY KEY,
       Name TEXT NOT NULL
   );

   CREATE TABLE Products (
       Id INTEGER PRIMARY KEY,
       Name TEXT NOT NULL,
       Price REAL NOT NULL,
       Stock INTEGER NOT NULL,
       CategoryId INTEGER NOT NULL,
       CreatedAt TEXT NOT NULL,
       FOREIGN KEY (CategoryId) REFERENCES Categories (Id)
   );

   INSERT INTO Categories (Id, Name) VALUES
       (1, 'Books'), (2, 'Games'), (3, 'Toys'), (4, 'Food'), (5, 'Tools');

   INSERT INTO Products (Id, Name, Price, Stock, CategoryId, CreatedAt) VALUES
       (1, 'C# in Depth', 45, 12, 1, '2026-01-10'),
       (2, 'Chess Set', 30, 0, 3, '2026-01-09'),
       (3, 'Board Game', 120, 5, 2, '2026-01-08');

   CREATE INDEX IX_Products_Price ON Products (Price);
   ```

   The three `INSERT` rows above are the pattern: repeat the same shape to reach 30 products, with different prices, some `Stock` of 0, and leave one category with no products at all.
2. Write a query that returns the name and price of in-stock products under 100, newest first, limited to 10 rows. Select only the columns you need.
3. Write a query that returns each category id and name with its product count, including categories with zero products. Group by `Id` and `Name` together: two categories can share a name, and grouping by name alone would merge them.
4. Write a query that returns the total stock value (`Price * Stock`) per category, ordered from highest to lowest.
5. Run each query, save the SQL and its result in a file called `task1-report.md`, and add one line under each query saying what it returns.
6. For query 2, run `EXPLAIN QUERY PLAN` before it and write down whether the database scans the full table or uses an index. If it scans, add an index on `Price` and run the plan again.

## Acceptance Criteria

- [ ] The database has 5 or more categories and 30 or more products.
- [ ] Query 1 filters by price and stock in SQL, orders newest first, and limits to 10 rows.
- [ ] Query 2 uses `LEFT JOIN`, groups by `Id` and `Name`, and shows categories with zero products.
- [ ] Query 3 uses `GROUP BY` and `SUM(Price * Stock)`.
- [ ] No query uses `SELECT *`.
- [ ] `task1-report.md` has the SQL, the result, and one explanation line per query.
- [ ] The `EXPLAIN QUERY PLAN` result is recorded, with an index added if a full scan was found.

## My Review Checklist

- [ ] Does every query filter in SQL, not in code?
- [ ] Does every list query have a `LIMIT`?
- [ ] Is `LEFT JOIN` used only where empty groups must appear?
- [ ] Would this query still be fast with 100,000 products? If not, what index is missing?
- [ ] Is any user input in the query? If yes, is it a parameter, not string concatenation?
