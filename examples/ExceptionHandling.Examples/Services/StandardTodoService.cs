using ExceptionHandling.Examples.Models;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Examples.Services;

/// <summary>
/// The same Todo with the library's standard error (Title, Message, StatusCode, Payload), for comparison.
/// Reply&lt;Todo&gt; needs no error type and no interfaces: the helpers are built in. The standard error is
/// returned as Problem Details.
/// </summary>
public sealed class StandardTodoService
{
    private readonly Dictionary<int, Todo> _todos = new()
    {
        [1] = new Todo { Id = 1, Title = "Write docs", Description = "Document Reply", PublishDate = new DateOnly(2026, 12, 1), AuthorId = 7 },
        [2] = new Todo { Id = 2, Title = "Ship 1.3.0", Description = "Release", PublishDate = new DateOnly(2026, 12, 15), AuthorId = 7 },
    };

    private readonly HashSet<int> _lockedIds = [2];

    public Reply<Todo> Get(int id) =>
        _todos.TryGetValue(id, out var todo)
            ? todo
            : Reply<Todo>.NotFoundError($"Todo {id} was not found", new { id });

    public Reply<Todo> Rename(int id, string title)
    {
        var existing = Get(id);

        if (existing.IsFailure)
        {
            return existing;
        }

        if (_lockedIds.Contains(id))
        {
            // HttpError works on the standard Reply<T> for any status code: 423 Locked.
            return Reply<Todo>.HttpError(423, $"Todo {id} is locked");
        }

        existing.Value!.Title = title;

        return existing;
    }
}
