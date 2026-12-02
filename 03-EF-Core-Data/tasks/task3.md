# Task 3 — Model Products and Categories

Related note: [notes/03-relationships.md](../notes/03-relationships.md)

## Goal

Model a one-to-many relationship between categories and products, load it correctly, and prove that deleting a category cannot silently delete its products.

## Steps

1. In the project from Task 2, add a `CategoryId` foreign key and a `Category` navigation property to `Product`, and a `Products` list to `Category`.
2. In `OnModelCreating`, configure the relationship with `HasOne` / `WithMany` / `HasForeignKey`, and set `OnDelete(DeleteBehavior.Restrict)`.
3. Add a migration for the change, read it, and check that it creates the foreign key and the delete rule. Apply it.
4. Seed 2 categories and 6 products. Write a query that loads products with their category using `Include`, and print each product name with its category name.
5. Try to delete a category that still has products. Record the exact error you get.
6. Create a `ProductDto` record with `Id`, `Name`, `Price`, and `CategoryName`. Write a query that returns DTOs with `Select` and no `Include`. Print the result.

## Acceptance Criteria

- [ ] `Product` has `CategoryId` and a `Category` navigation; `Category` has a `Products` list.
- [ ] The relationship is configured in `OnModelCreating` with `Restrict` delete behavior.
- [ ] The migration file shows the foreign key and the delete rule.
- [ ] The `Include` query prints product names with category names.
- [ ] Deleting a category with products fails with a recorded error.
- [ ] The DTO query works with `Select` and returns only the four DTO fields.

## My Review Checklist

- [ ] Does the relationship match the business rule: one category, many products?
- [ ] Is the delete behavior chosen on purpose, not left as a default?
- [ ] Does any API or print code return the entity instead of a DTO?
- [ ] Is the navigation property loaded with `Include` or `Select` wherever it is read?
- [ ] Would a new developer understand the relationship from the model alone?
