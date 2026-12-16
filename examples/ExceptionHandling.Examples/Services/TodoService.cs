using ExceptionHandling.Examples.Models;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Examples.Services;

/// <summary>
/// Reply&lt;Todo, TodoError&gt;: the error model carries its own status code and implements both opt-in
/// interfaces, so every helper is available on the reply.
/// </summary>
public sealed class TodoService
{
    private readonly Dictionary<int, Todo> _todos = new()
    {
        [1] = new Todo { Id = 1, Title = "Write docs", Description = "Document Reply", PublishDate = new DateOnly(2026, 12, 1), AuthorId = 7 },
        [2] = new Todo { Id = 2, Title = "Ship 1.3.0", Description = "Release", PublishDate = new DateOnly(2026, 12, 15), AuthorId = 7 },
    };

    private readonly HashSet<int> _lockedIds = [2];
    private int _nextId = 3;

    public Reply<Todo, TodoError> Get(int id) =>
        _todos.TryGetValue(id, out var todo)
            ? todo                                                              // implicit success
            : Reply<Todo, TodoError>.NotFoundError($"Todo {id} was not found");      // 404 via IReplyError

    public Reply<Todo, TodoError> Create(CreateTodoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return Reply<Todo, TodoError>.ValidationError("Title is required");      // 400
        }

        if (_todos.Values.Any(t => t.Title == request.Title))
        {
            return Reply<Todo, TodoError>.ConflictError($"A todo titled '{request.Title}' already exists"); // 409
        }

        var todo = new Todo
        {
            Id = _nextId++,
            Title = request.Title,
            Description = request.Description,
            AuthorId = request.AuthorId,
            PublishDate = DateOnly.FromDateTime(DateTime.UtcNow)
        };
        _todos[todo.Id] = todo;

        return todo;
    }

    public Reply<Todo, TodoError> Rename(int id, string title)
    {
        var existing = Get(id);

        if (existing.IsFailure)
        {
            return existing;                                                    // pass the failure through
        }

        if (_lockedIds.Contains(id))
        {
            // Any status code, via IReplyHttpError: 423 Locked.
            return Reply<Todo, TodoError>.HttpError(423, $"Todo {id} is locked");
        }

        existing.Value!.Title = title;

        return existing;
    }
}
