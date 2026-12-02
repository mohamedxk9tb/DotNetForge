# Level 1 Exam - Modern C# for Backend

I answer all 11 questions. No notes. No AI. I write my answers on paper or in a file, then I check them in `exam-solutions.md`.

## Multiple choice

### Q1. What does `string? name` mean?

A. The string is always empty.
B. The string can be null.
C. The string is read-only.
D. The string is a value type.

### Q2. What does this line do?

```csharp
var paid = order with { Status = OrderStatus.Paid };
```

A. It changes the `Status` of `order` to `Paid`.
B. It creates a new record with `Status` set to `Paid`. The old record does not change.
C. It deletes the old record.
D. It copies only the `Status` field.

### Q3. `ParsePrice` throws `ArgumentOutOfRangeException` for `"0"` and `ArgumentException` for `"abc"`. Which catch block handles `"0"`, and why does the order of the catch blocks matter?

A. The `ArgumentException` catch, because it comes first in the file.
B. The `ArgumentOutOfRangeException` catch, because it is more specific and `ArgumentOutOfRangeException` is a kind of `ArgumentException`.
C. The general `Exception` catch, because `"0"` is a valid number.
D. No catch block: `"0"` is not an error, so nothing is thrown.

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

### Q8. My API returns a 500 error — 500 means the server broke, not the request — when a user sends an order with no email. The email field is optional in the business rules. What is my fix, and why is adding a `?.` at the crash line not enough?

### Q9. I need a report: total paid sales per customer, sorted from largest to smallest. I used to write three loops and a dictionary. Now I write one LINQ chain. What do I gain, and what must I be careful about with lazy evaluation?

### Q10. My code calls a payment API and a shipping API for the same order. The two calls do not depend on each other. I run them one after another, and the request takes 4 seconds. How do I make it faster with async, and what is the risk if I start too many parallel calls at once?

### Q11. Look at the async timeline diagram in note 04. My code starts two calls at the same time: LoadOrderAsync takes 300 ms and ChargeAsync takes 500 ms, and I wait for both with `Task.WhenAll`. How long does the whole thing take, and why is it not 800 ms? What would change if I awaited the load first and only started the charge after it finished?
