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

    // What an update can end in. A failed compare-and-swap alone
    // cannot tell me which: the todo may have changed (retry, then
    // it may still succeed) or may have been deleted (a 404). I only
    // call it a conflict after retries, when the todo is still there.
    public enum TodoUpdateOutcome
    {
        Updated,
        NotFound,
        Conflict
    }

    public (TodoUpdateOutcome Outcome, Todo? Todo) Update(Guid id, string title, bool isDone)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be empty.", nameof(title));
        }

        // Read, then compare-and-swap, up to 3 tries. A failed swap
        // means another request changed or deleted the todo after my
        // read. I retry the whole read-and-swap: a concurrent update
        // usually lands on the next try, and only a todo that keeps
        // changing under me reaches the end of the loop.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (!_todos.TryGetValue(id, out var existing))
            {
                return (TodoUpdateOutcome.NotFound, null);
            }

            var updated = existing with { Title = title, IsDone = isDone };

            // Compare-and-swap: if another request deleted the todo
            // after my read, TryUpdate fails and I never bring the
            // deleted todo back to life with a plain assignment.
            if (_todos.TryUpdate(id, updated, existing))
            {
                return (TodoUpdateOutcome.Updated, updated);
            }
        }

        // Three swaps failed. I re-check existence once, so I can tell
        // the two outcomes apart: still there means the update kept
        // colliding with other updates (a conflict), gone means the
        // todo was deleted while I worked (a 404).
        return _todos.ContainsKey(id)
            ? (TodoUpdateOutcome.Conflict, null)
            : (TodoUpdateOutcome.NotFound, null);
    }

    public bool Delete(Guid id)
    {
        return _todos.TryRemove(id, out _);
    }
}
