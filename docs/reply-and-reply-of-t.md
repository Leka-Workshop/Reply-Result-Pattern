# Reply and `Reply<T>` (the standard pattern, up to 1.3)

How the plain `Reply` and `Reply<T>` work. Both fail with the same error shape, `IError`. This is the model the
rest of the library builds on; for different error shapes per endpoint see
[1.3.0-custom-error-models.md](1.3.0-custom-error-models.md). Paths are relative to this file.

- [The idea](#the-idea)
- [`Reply` vs `Reply<T>`](#reply-vs-replyt)
- [The error: `IError`](#the-error-ierror)
- [Error helpers](#error-helpers)
- [Returning success: implicit return](#returning-success-implicit-return)
- [Passing an error on: `Failure(reply)`](#passing-an-error-on-failurereply)
- [Returning a status code from the controller](#returning-a-status-code-from-the-controller)
- [Unhandled exceptions](#unhandled-exceptions)
- [Notes](#notes)

## The idea

A method that can fail says so in its signature, instead of throwing or returning `null`:

```csharp
public async Task<Reply<Blog>> GetBlogByID(int id)
{
    var blog = await _dbContext.Blog.FirstOrDefaultAsync(x => x.Id == id);

    if (blog is null)
        return Reply<Blog>.NotFoundError($"Blog with id '{id}' was not found.");

    return blog;   // implicit success
}
```

The caller gets a reply to inspect: `IsSuccess`, `IsFailure`, `Value` (on `Reply<T>`) and `Error`.

## `Reply` vs `Reply<T>`

| | Carries | Use it for |
|---|---|---|
| `Reply` | success or an error, no value | operations that return nothing (delete, send, update) |
| `Reply<T>` | a `T` on success, or an error | operations that return something (get, create) |

`Reply<T>` derives from `Reply`, so the helpers and `Failure(...)` exist on both, and any `Reply<T>` can be passed
where a `Reply` is expected.

```csharp
Reply.Success();                      // no value
Reply.NotFoundError("Not found");

Reply<Blog>.Success(blog);            // with a value
Reply<Blog>.NotFoundError("Not found");
```

`IsSuccess` and `IsFailure` carry nullable annotations: after `if (reply.IsFailure)` the compiler knows `Error` is
not null (no `reply.Error!`).

## The error: `IError`

```csharp
public interface IError
{
    string Title { get; }
    string Message { get; }
    int StatusCode { get; }
    object? Payload { get; }
}
```

You cannot create one by hand: the implementation (`ErrorCore`) is `internal`, so every error comes from a helper
below. That keeps titles and status codes consistent across the whole API.

## Error helpers

Each helper exists on `Reply` and on `Reply<T>`, takes a message and an optional `payload`, and sets the status
code and title:

| Helper | Status | Title |
|---|---|---|
| `ValidationError(message, payload?)` | 400 | `ValidationError` |
| `ForbiddenError(message, payload?)` | 403 | `ForbiddenError` |
| `NotFoundError(message, payload?)` | 404 | `ResourceNotFoundError` |
| `ConflictError(message, payload?)` | 409 | `ConflictError` |
| `FatalError(message, payload?)` | 500 | `FatalError` |
| `FatalError(Exception, payload?)` | 500 | `FatalError` (message is `ex.Message`) |
| `HttpError(statusCode, message, payload?)` | any supported 4xx/5xx | looked up from the status code |

```csharp
Reply<Blog>.ValidationError("Title is required", new { field = "title" });
Reply<Blog>.HttpError(429, "Too many requests, slow down");   // title "Too Many Requests"
Reply<Blog>.HttpError(299, "x");                              // unsupported code: 500, "Internal Server Error"
```

- `HttpError` is for anything the five dedicated helpers do not cover (`429`, `503`, `423`, ...). Unsupported codes
  fall back to `500`.
- `FatalError(Exception)` puts `ex.Message` into the response, so avoid it where messages could leak internals.
- The `payload` is returned to the client (see [Problem Details](#2-problem-details-toactionresult)), so do not put
  sensitive data in it.

## Returning success: implicit return

For `Reply<T>`, a plain `T` converts to a successful reply, so you can just return the value:

```csharp
public Reply<Blog> Find(int id) =>
    _blogs.TryGetValue(id, out var blog)
        ? blog                                           // implicit Reply<Blog>.Success(blog)
        : Reply<Blog>.NotFoundError($"Blog {id} was not found.");
```

It is the same as `Reply<Blog>.Success(blog)`, which you can still write if you prefer to be explicit. There is
no implicit conversion for the non-generic `Reply`: use `Reply.Success()`.

## Passing an error on: `Failure(reply)`

When a method calls another method and the failure should just continue, hand the error over instead of rebuilding
it. It works across different value types, and from a `Reply<T>` to a `Reply`:

```csharp
public Reply<BlogDto> GetDto(int id)
{
    var blog = Find(id);                    // Reply<Blog>

    if (blog.IsFailure)
    {
        return Reply<BlogDto>.Failure(blog);   // same error, same status, different T
    }

    return new BlogDto(blog.Value!.Title);
}
```

`Failure(reply)` throws `InvalidOperationException` if the source reply is a success. `Failure(IError)` also exists,
for an error you already have.

## Returning a status code from the controller

Three ways to turn a `Reply<T>` into a response. All give `200 OK` with the value on success; they differ in how a
failure looks.

### 1. Manual

You check the reply and choose the response yourself. Full control, a bit repetitive.

```csharp
[HttpGet("{id}")]
public async Task<ActionResult<Blog>> GetBlog(int id)
{
    var reply = await _blogService.GetBlogByID(id);

    if (reply.IsSuccess)
    {
        return reply.Value;
    }

    return StatusCode(reply.Error.StatusCode, reply.Error);
}
```

The body is the serialized `IError` (`title`, `message`, `statusCode`, `payload`). Because you decide, you can also
return something else, such as `NotFound(reply.Error)`, or add logging and headers before returning. This works the
same for the non-generic `Reply` (there is no `Value` to return, so return `NoContent()` on success).

### 2. Problem Details (`ToActionResult`)

```csharp
using ExceptionHandling.AspNetCore;

[HttpGet("{id}")]
public async Task<ActionResult<Blog>> GetBlog(int id)
{
    var reply = await _blogService.GetBlogByID(id);
    return reply.ToActionResult(this);        // or ToIActionResult(this) for IActionResult actions
}
```

Failure becomes `application/problem+json` (RFC 9457) with the error's status code:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "ResourceNotFoundError",
  "status": 404,
  "detail": "Blog with id '7' was not found.",
  "instance": "/api/blogs/7",
  "timestamp": "2026-12-15T10:00:00Z",
  "payload": { "id": 7 }
}
```

`payload` appears only when the error has one. `timestamp` is always added. `ToActionResult` is defined for
`Reply<T>`; for the non-generic `Reply`, use the manual form.

Examples: [`StandardTodosController`](../examples/ExceptionHandling.Examples/Controllers/StandardTodosController.cs)
and [`StandardTodoService`](../examples/ExceptionHandling.Examples/Services/StandardTodoService.cs) (404 with a
payload, and a `423 Locked` through `HttpError`).

### 3. Your own `ActionResult` (the `(this)` overloads)

`ToActionResult(this)` and `ToIActionResult(this)` are extension methods that take the controller, because Problem
Details needs its `ProblemDetailsFactory` and request context. When the standard Problem Details shape is not what
you want, write the mapping once as your own small extension and call it the same way:

```csharp
public static class MyReplyExtensions
{
    public static ActionResult<T> ToApiResult<T>(this Reply<T> reply, ControllerBase controller)
    {
        if (reply.IsSuccess)
        {
            return controller.Ok(reply.Value);
        }

        return controller.StatusCode(reply.Error.StatusCode, new { reply.Error.Message, reply.Error.Title });
    }
}

// in a controller
return reply.ToApiResult(this);
```

It keeps controllers one line long, like the library's own, and you control the body. For error types other than
`IError`, the library already has this idea built in; see `AddReplyErrorMapper` in
[1.3.0-custom-error-models.md](1.3.0-custom-error-models.md#addreplyerrormapper-what-it-is-for).

### Which to pick

| You want | Use |
|---|---|
| Standard, consistent error responses with no code per endpoint | `ToActionResult(this)` |
| A custom body, extra logging or headers, or the non-generic `Reply` | manual |
| A custom body used everywhere | your own extension |

## Unhandled exceptions

Anything that escapes the pattern (a database outage, a null reference) is not a `Reply`. Register the global
handler to log it and return a generic `500` Problem Details instead of leaking the exception:

```csharp
// Program.cs
builder.Services.AddReplyExceptionHandling();
// ...
app.UseExceptionHandler();
```

The response never contains the exception message; it carries a `traceId` to find the log entry.

## Notes

- `Reply` and `Reply<T>` convert implicitly to and from `Reply<T, IError>`, so they mix with the custom-error
  composition methods (`Map`, `Bind`, `Match`, `MapError`).
- Error titles and status codes are fixed by the library; the `message` and `payload` are yours.
- Tests that show the behaviour: [`ReplyTests`](../tests/ExceptionHandling.Tests/ReplyTests.cs),
  [`ReplyExtensionsTests`](../tests/ExceptionHandling.Tests/ReplyExtensionsTests.cs) and the realistic
  [`UsageScenarioTests`](../tests/ExceptionHandling.Tests/Scenarios/UsageScenarioTests.cs).
