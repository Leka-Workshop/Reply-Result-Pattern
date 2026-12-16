using ExceptionHandling.Error;

namespace ExceptionHandling.Examples.Models;

/// <summary>
/// Error response of the Todo examples. It carries its own <see cref="Status"/>, so one registered mapper
/// can turn every kind of failure into the right HTTP response. That makes it the best fit for both opt-in
/// interfaces:
/// <list type="bullet">
/// <item><see cref="IReplyError{TSelf}"/> gives Reply&lt;Todo, TodoError&gt;.NotFound / Validation / Conflict ...</item>
/// <item><see cref="IReplyHttpError{TSelf}"/> gives Reply&lt;Todo, TodoError&gt;.HttpError(423, ...) for any other status.</item>
/// </list>
/// </summary>
public class TodoError : IReplyError<TodoError>, IReplyHttpError<TodoError>
{
    public string Message { get; set; } = string.Empty;
    public int Status { get; set; }

    public static TodoError ValidationError(string message) => new() { Message = message, Status = 400 };
    public static TodoError ForbiddenError(string message) => new() { Message = message, Status = 403 };
    public static TodoError NotFoundError(string message) => new() { Message = message, Status = 404 };
    public static TodoError ConflictError(string message) => new() { Message = message, Status = 409 };
    public static TodoError FatalError(string message) => new() { Message = message, Status = 500 };

    // The library already normalized the status code (unsupported codes arrive as 500) and looked up its title.
    public static TodoError HttpError(int statusCode, string title, string message) =>
        new() { Message = message, Status = statusCode };
}
