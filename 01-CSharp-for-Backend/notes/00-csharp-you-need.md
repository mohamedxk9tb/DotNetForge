# 00 — The C# I Need Before Level 2

## TL;DR

Six small C# tools I use in Level 2 and Level 3, each in two lines: interfaces, attributes, generics, properties, inheritance with `base()`, and object initializers. I read this note when a later note uses a word I have not seen yet.

Level 1 taught me records, LINQ, async, and exceptions. Level 2 and Level 3 use six more C# tools that Level 1 never named. None of them is hard. Each one is two lines: what it is, and what it looks like. I do not memorize this page. When a later note uses one of these words, I come back here, read the two lines, and keep going.

## Interfaces

An interface is a promise: it lists the methods a class must have, with no code inside. I write code against the promise, not against one class, so I can swap the real class for a fake one in a test.

```csharp
public interface IGreeter { string Greet(string name); }
public sealed class Greeter : IGreeter
{
    public string Greet(string name) => $"Hello, {name}!";
}
```

I meet it first in Level 2, note 03: the endpoint asks for `IGreeter`, and the container hands it a `Greeter`.

## Attributes

An attribute is a label I stick on a class, a property, or a method, in square brackets. It adds a rule or a fact that the framework reads at runtime — it is not code that runs line by line.

```csharp
[Required]
public string Name { get; set; } = "My Shop";
```

I meet it first in Level 2, note 04: `[Required]` and `[Range(1, 100)]` on `ShopOptions` are the validation rules the options pattern checks at startup. I meet the same idea again in Level 5, note 03, where `[Fact]` and `[Theory]` are labels the test runner reads.

## Generics

A generic is a placeholder type, written as `<T>`: one class or method that works for many types, with the real type filled in when I use it. `Result<T>` means "a result that carries a value of type T". `PagedResult<T>` means "one page of items of type T".

```csharp
public sealed record Result<T>(bool Ok, T? Value, string? Error);
```

I meet `Result<T>` in Level 1, note 05, and `PagedResult<T>` when I paginate lists in Level 2, note 06. I read `Result<Order>` as "a result that carries an Order".

## Properties with `{ get; set; }`

A property looks like a field from the outside, but it is a pair of methods: `get` reads the value, `set` writes it. `{ get; set; }` means both are public and the value is stored for me. `{ get; private set; }` means only the class itself can change it.

```csharp
public string Name { get; set; } = "My Shop";
public Guid Id { get; private set; } = Guid.NewGuid();
```

I meet it first in Level 2, note 04: `ShopOptions` is a class of properties bound from `appsettings.json`.

## Inheritance and `base()`

Inheritance means a class takes everything from a parent class and adds its own part: `class Child : Parent`. The parent's constructor runs first, and I pass its arguments with `base(...)` after the child's constructor.

```csharp
public class StoreDbContext : DbContext
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options)
        : base(options) { }
}
```

I meet it first in Level 3, note 02: `StoreDbContext` inherits from EF Core's `DbContext`, and `base(options)` hands the connection options to the parent.

## Object initializers

An object initializer sets properties right after `new`, inside braces, instead of one assignment per line. It is the same assignments, written shorter.

```csharp
var product = new Product { Name = "Book", Price = 20 };
```

I meet it in Level 3, when I build entities and seed data: `new Product { ... }` fills the columns in one place.

> 💡 **Why this matters:** Level 2 and Level 3 use these six words on every page without stopping to explain them. Two lines each here is what keeps the later notes readable instead of foreign.

> ⚠️ **Watch out:** an attribute is not a comment: the framework reads it at runtime, so a label in the wrong place changes behavior instead of doing nothing. And `base()` runs before my own constructor code, so I cannot use my own fields to build the parent's arguments.

> 📌 **Remember:** I do not memorize this page. When a later note uses one of these six words, I come back here, read the two lines, and keep going.

---

← [Start: DotNetForge README](../../README.md) | [Next: Types and Nullable →](01-types-and-nullable.md) | [↑ Level contents](../README.md)
