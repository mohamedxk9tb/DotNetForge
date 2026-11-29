# Level 1 Exam - Modern C# for Backend

Answer all 10 questions. No notes. No AI. Write your answers on paper or in a file, then check them in `exam-solutions.md`.

## Multiple choice

### Q1. What does `string? name` mean?

A. The string is always empty.
B. The string can be null.
C. The string is read-only.
D. The string is a value type.

### Q2. What does this line do?

```csharp
var paid = order with { Status = "Paid" };
```

A. It changes the `Status` of `order` to "Paid".
B. It creates a new record with `Status` set to "Paid". The old record does not change.
C. It deletes the old record.
D. It copies only the `Status` field.

### Q3. A LINQ query is lazy. What does that mean?

A. It runs slowly.
B. It runs only when you use its result, for example with `ToList()` or a `foreach`.
C. It runs on a background thread.
D. It runs only once per day.

### Q4. Which method signature is correct for an async method that returns a number?

A. `async void GetTotal()`
B. `async Task<int> GetTotal()`
C. `Task GetTotalAsync()`
D. `async int GetTotal()`

## Code reading

### Q5. What is printed?

```csharp
string? code = null;
int length = code?.Length ?? 0;
Console.WriteLine(length);
```

### Q6. What is printed, and why?

```csharp
var orders = new List<int> { 10, 20, 30 };
var query = orders.Where(x => x > 15);
orders.Add(40);
foreach (var x in query)
{
    Console.WriteLine(x);
}
```

### Q7. What is printed?

```csharp
string Describe(int total) => total switch
{
    > 500 => "Large",
    > 100 => "Medium",
    _ => "Small"
};

Console.WriteLine(Describe(50));
Console.WriteLine(Describe(200));
Console.WriteLine(Describe(600));
```

## Design / trade-off questions

### Q8. Your API returns a 500 error when a user sends an order with no email. The email field is optional in the business rules. What is the senior fix, and why is adding a `?.` at the crash line not enough?

### Q9. You need a report: total paid sales per customer, sorted from largest to smallest. A junior writes three loops and a dictionary. A senior writes one LINQ chain. What does the senior gain, and what must they be careful about with lazy evaluation?

### Q10. Your code calls a payment API and a shipping API for the same order. The two calls do not depend on each other. You run them one after another, and the request takes 4 seconds. How would you make it faster with async, and what is the risk if you start too many parallel calls at once?
