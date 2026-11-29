// TodoStore.cs — the in-memory store for the Todo API.
// It holds todos in a thread-safe dictionary. No database, no files.
// The store is registered as a singleton: one store for the whole app,
// shared by all requests. That is safe here because the store holds
// no per-user data — it is the app's data, like a tiny database.

using System.Collections.Concurrent;

namespace TodoApi;

public sealed class TodoStore
{
    private readonly ConcurrentDictionary<Guid, Todo> _todos = new();

    public IEnumerable<Todo> GetAll()
    {
        return _todos.Values.OrderBy(t => t.CreatedAt).ToList();
    }

    public Todo? GetById(Guid id)
    {
        _todos.TryGetValue(id, out var todo);
        return todo;
    }

    public Todo Add(string title)
    {
        var todo = new Todo(Guid.NewGuid(), title, IsDone: false, DateTime.UtcNow);
        _todos[todo.Id] = todo;
        return todo;
    }

    public Todo? Update(Guid id, string title, bool isDone)
    {
        if (!_todos.TryGetValue(id, out var existing))
        {
            return null;
        }

        var updated = existing with { Title = title, IsDone = isDone };
        _todos[id] = updated;
        return updated;
    }

    public bool Delete(Guid id)
    {
        return _todos.TryRemove(id, out _);
    }
}
