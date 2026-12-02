# Task 5 — One Error Shape for the Whole API

**Note:** 05 — Validation and Error Handling

## Goal

Take an API with messy errors and give it one error shape. Every failure returns the same JSON, with the right status code, and no stack trace ever reaches the client.

## Steps

1. Create a new folder `task5` and run `dotnet new web -n Task5Api` inside it.
2. Create a `CreateProductRequest` record with data annotations:
   - `Name`: required, 1 to 80 characters.
   - `Price`: range 0.01 to 10000.
   - `Stock`: range 0 to 1000.
3. Add `POST /products`. Validate with `Validator.TryValidateObject`. On failure, return 400 with this exact shape. On success, return 201 with the created product and its URL — a create that returns 200, or no body at all, is not done.
   ```json
   { "Error": "Validation failed.", "Errors": [ { "Field": "Name", "Message": "Name is required." } ] }
   ```
4. Add `GET /products/{id}` that returns 404 with `{ "Error": "Product {id} was not found." }` when the id does not exist.
5. Add `GET /crash` that throws an exception. Add error-handling middleware that catches it and returns 500 with `{ "Error": "Something went wrong." }`, and logs the exception with `LogError`.
6. Test with `curl`: send a product with an empty name, a negative price, and a valid product. Then call a missing id and `/crash`. Write down every status code and body.

## Acceptance Criteria

- [ ] Every error response has the same shape: an `error` field, plus `errors` for validation.
- [ ] Validation failures return 400, missing products return 404, crashes return 500.
- [ ] No response contains a stack trace.
- [ ] The server log for `/crash` contains the exception.
- [ ] A valid product returns 201 with the created product in the body.

## My Review Checklist

- [ ] Does validation run before any database or storage call?
- [ ] Is the error shape the same in every endpoint? Compare them side by side.
- [ ] Does the 500 response hide internal details?
- [ ] Is there a test for each validation rule?
- [ ] Would a client developer understand what to fix from the error alone?
