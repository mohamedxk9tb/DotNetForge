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

    public List<Todo> GetAll()
    {
        // ThenBy Id: two todos created in the same tick share a CreatedAt,
        // and without the second key the order is not deterministic.
        return _todos.Values.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id).ToList();
    }

    public Todo? GetById(Guid id)
    {
        _todos.TryGetValue(id, out var todo);
        return todo;
    }

    public Todo Add(string title)
    {
        // Guard at the store too, not only in the endpoint: a future caller
        // must not be able to save an empty title straight into the store.
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be empty.", nameof(title));
        }

        var todo = new Todo(Guid.NewGuid(), title, IsDone: false, DateTime.UtcNow);
        _todos[todo.Id] = todo;
        return todo;
    }

    public Todo? Update(Guid id, string title, bool isDone)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be empty.", nameof(title));
        }

        if (!_todos.TryGetValue(id, out var existing))
        {
            return null;
        }

        var updated = existing with { Title = title, IsDone = isDone };

        // Compare-and-swap: if another request deleted the todo after my
        // read, TryUpdate fails and I return null instead of bringing
        // the deleted todo back to life.
        return _todos.TryUpdate(id, updated, existing) ? updated : null;
    }

    public bool Delete(Guid id)
    {
        return _todos.TryRemove(id, out _);
    }
}
