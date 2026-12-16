# Reply
A small Result pattern for .NET: `Reply` / `Reply<T>` put success and failure into the method signature, with consistent errors, and `Reply<T, TError>` lets each endpoint use its own error model. Includes an optional ASP.NET Core integration. MIT-licensed, free to copy. See [LICENSE.md](LICENSE.md).

## Repository layout

```
Reply/
├── Directory.Build.props                  # shared settings (net10.0, nullable, version)
├── Reply.sln
├── README.md
├── CHANGELOG.md
├── ROADMAP.md                             # planned for 1.4.0
├── LICENSE.md
├── Manual-Installation.md
├── docs/
│   ├── reply-and-reply-of-t.md            # the standard Reply / Reply<T> with IError
│   └── 1.3.0-custom-error-models.md       # Reply<T, TError>, the IReply* interfaces, examples
├── src/
│   ├── ExceptionHandling/                 # core library, zero dependencies
│   │   ├── Error/
│   │   │   ├── IError.cs
│   │   │   ├── ErrorCore.cs               # internal, created only via factory methods
│   │   │   ├── StatusCodeTitles.cs        # internal, status code -> title for HttpError
│   │   │   └── IReply/                    # opt-in interfaces for custom error types
│   │   │       ├── IReplyError.cs
│   │   │       ├── IReplyHttpError.cs
│   │   │       ├── IReplyPayloadError.cs
│   │   │       └── IReplyHttpPayloadError.cs
│   │   └── Reply/
│   │       ├── Reply.cs                   # Reply and Reply<T>
│   │       └── ReplyTError/
│   │           ├── ReplyTError.cs         # Reply<T, TError>
│   │           └── ReplyTErrorHelpers.cs  # status helpers, unlocked by the IReply* interfaces
│   └── ExceptionHandling.AspNetCore/      # references the core library
│       ├── ReplyExtensions.cs             # ToActionResult / ToIActionResult -> Problem Details
│       ├── ReplyTErrorExtensions.cs       # the same for Reply<T, TError> (mapping function or mapper)
│       ├── IErrorResponseMapper.cs        # turns a custom error into an HTTP response
│       ├── GlobalExceptionsHandler.cs     # IExceptionHandler for unhandled exceptions
│       └── ServiceCollectionExtensions.cs # AddReplyExceptionHandling, AddReplyErrorMapper
├── tests/
│   └── ExceptionHandling.Tests/           # xUnit tests (library, examples and usage scenarios)
└── examples/
    └── ExceptionHandling.Examples/        # compilable examples
        ├── Models/                        # Todo, Customer, Order, Purchase and their error types
        ├── Services/                      # return Reply<T> / Reply<T, TError>
        ├── Controllers/                   # map replies to HTTP responses
        └── Mappers/                       # registered IErrorResponseMapper<TError>
```

## Get started

**1. Reference the projects** (copy the folders, or add them to your solution):

```bash
dotnet add <YourApi> reference src/ExceptionHandling/ExceptionHandling.csproj
dotnet add <YourApi> reference src/ExceptionHandling.AspNetCore/ExceptionHandling.AspNetCore.csproj
```

Non-web projects only need the core `ExceptionHandling` library.

**2. Return a `Reply` from your services**

```csharp
using ExceptionHandling.Reply;

public async Task<Reply<Blog>> GetBlogByID(int id)
{
    var blog = await _dbContext.Blog.FirstOrDefaultAsync(x => x.Id == id);

    if (blog is null)
        return Reply<Blog>.NotFoundError($"Blog with id '{id}' was not found.");

    return blog; // implicit Reply<Blog>.Success(blog)
}
```

Available helpers:
* `ValidationError` (400),
* `ForbiddenError` (403),
* `NotFoundError` (404),
* `ConflictError` (409),
* `FatalError` (500),
* `HttpError(statusCode, message)` (any other HTTP status code)

Each takes an optional `payload`. Use `Failure(reply)` to pass an error from one reply to another, even across different `Reply<T>` types.

**3. Map it to an HTTP response**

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
Success returns `200 OK` with the value.
Failure returns the shape of the error you've defined (`IError`).

*Problem Details*

```csharp
using ExceptionHandling.AspNetCore;

[HttpGet("{id}")]
public async Task<ActionResult<Blog>> GetBlog(int id)
{
    var reply = await _blogService.GetBlogByID(id);
    return reply.ToActionResult(this);
}
```

Success returns `200 OK` with the value.
Failure returns `application/problem+json` (RFC 9457) with the error's status code and `timestamp` extension.

**4. Catch unhandled exceptions (optional)**

```csharp
// Program.cs
builder.Services.AddReplyExceptionHandling();
// ...
app.UseExceptionHandler();
```

Anything that escapes the pattern (database outage, null reference) is logged and returned as a generic 500 Problem Details response.

**5. Custom error models per endpoint (optional)**

Full guide with links to every example: [docs/1.3.0-custom-error-models.md](docs/1.3.0-custom-error-models.md).

You own the error type, so you decide what each failure looks like. Any value works as `TError`, and you create failures with `Failure(error)`.

Optionally, implement `IReplyError<TSelf>` on your error type to get the same status helpers that `Reply<T>` has, directly on the reply (`ValidationError`, `ForbiddenError`, `NotFoundError`, `ConflictError`, `FatalError`):

```csharp
public sealed record OrderError(string Code, string Message, int StatusCode) : IReplyError<OrderError>
{
    public static OrderError ValidationError(string message) => new("INVALID", message, 400);
    public static OrderError ForbiddenError(string message) => new("FORBIDDEN", message, 403);
    public static OrderError NotFoundError(string message) => new("ORDER_NOT_FOUND", message, 404);
    public static OrderError ConflictError(string message) => new("OUT_OF_STOCK", message, 409);
    public static OrderError FatalError(string message) => new("FATAL", message, 500);
}

public Reply<Order, OrderError> Place(Cart cart)
{
    if (cart.Skus.Any(OutOfStock))
    {
        return Reply<Order, OrderError>.ConflictError("An item is out of stock"); // builds OrderError.ConflictError(...)
    }

    return order; // implicit success
}
```

For any other status code (`429`, `503`, `422`, ...), implement `IReplyHttpError<TSelf>` as well. It adds `Reply<T, TError>.HttpError(statusCode, message)`, the typed counterpart of `Reply.HttpError`. The library normalizes the status code first (unsupported codes fall back to `500`) and hands your type the status code and its title:

```csharp
public sealed record OrderError(string Code, string Message, int StatusCode)
    : IReplyError<OrderError>, IReplyHttpError<OrderError>
{
    // ... the five helpers above ...
    public static OrderError HttpError(int statusCode, string title, string message) =>
        new(title.Replace(" ", "_").ToUpperInvariant(), message, statusCode);
}

return Reply<Order, OrderError>.HttpError(429, "Too many orders, slow down"); // 429, "TOO_MANY_REQUESTS"
```

The two interfaces are independent, so implement either one or both. The helpers only exist for error types that implement the matching interface; for others (such as `string`) they don't compile and you use `Failure(...)`.
They use C# 14 extension members, so code that calls them needs the .NET 10 SDK.
Without the interface you can still write your own factory methods on the error type and pass the result to `Failure(...)`.

The interface factories take only a message. If your error type carries extra data (a customer id, a field name, ...), also implement `IReplyPayloadError<TSelf, TPayload>`. It adds the same helpers with a typed payload parameter (`TPayload` is yours: a `string`, a record, a tuple):

```csharp
public sealed class CustomerError : IReplyError<CustomerError>, IReplyPayloadError<CustomerError, string>
{
    public static CustomerError NotFoundError(string message) => new(message, "");                // IReplyError
    public static CustomerError NotFoundError(string message, string customerId) => new(message, customerId); // IReplyPayloadError
    // ... the other four of each ...
}

Reply<Customer, CustomerError>.NotFoundError("not found");            // message only
Reply<Customer, CustomerError>.NotFoundError("not found", "C-001");   // with the typed payload
```

To pass an error on from another reply with the same error model, use `Reply<B, TError>.Failure(replyOfA)`. For a different model, give a translation: `Reply<B, TError>.Failure(replyOfA, e => new TError(...))`.

Likewise, `IReplyHttpPayloadError<TSelf, TPayload>` adds `HttpError(statusCode, message, payload)` (status code normalized by the library). All four interfaces are independent: implement any combination. `Failure(...)` stays available for anything else.
```csharp
// compose without if-chains
var total = Place(cart).Map(o => o.Total);
var text  = Place(cart).Match(o => $"Placed {o.Id}", e => e.Message);
var api   = Place(cart).MapError(e => new ApiError(e.Code)); // translate between layers
```

Turn the error into an HTTP response with a function, or register a mapper once. The status code comes from your own error type:

```csharp
// inline
return Place(cart).ToActionResult(this, e => new ObjectResult(e) { StatusCode = e.StatusCode });

// registered: services.AddReplyErrorMapper<OrderError, OrderErrorMapper>();
return Place(cart).ToActionResult(this);
```

The error can be as simple as a `string`, e.g. when an endpoint just returns `NotFound("message")`:

```csharp
public Reply<Order, string> Find(int id) =>
    _orders.TryGetValue(id, out var order)
        ? order
        : Reply<Order, string>.Failure($"Order {id} was not found");

[HttpGet("{id}")]
public ActionResult<Order> Get(int id) =>
    Find(id).ToActionResult(this, message => NotFound(message));
```

Use the inline overload for common types such as `string`. A registered `IErrorResponseMapper<string>` would apply to every `Reply<T, string>` in the app.

`Reply<T>` converts implicitly to and from `Reply<T, IError>`, so both styles mix freely.
Errors that implement `IError` fall back to the standard Problem Details when no mapper is registered.

## Build

```bash
dotnet build Reply.sln
```

## Docs
Guides live in the [docs/](docs/) folder:
- [Reply and `Reply<T>`](docs/reply-and-reply-of-t.md): the standard pattern with `IError`: helpers, implicit return, `Failure(reply)`, and returning status codes from a controller (manual, Problem Details, your own extension).
- [Custom error models (1.3.0)](docs/1.3.0-custom-error-models.md): `Reply<T, TError>`, the `IReply*` interfaces and why they exist, `Map` / `Bind` / `Match` / `MapError`, `AddReplyErrorMapper`, with links to every example.

The compilable examples are in [examples/](examples/ExceptionHandling.Examples).

Otherwise, the full walkthrough of the original pattern is in the blog post: [Result Pattern in ASP.NET Core: Build Your Own API Error Handling](https://medium.com/@mirzaleka/result-pattern-in-asp-net-core-build-your-own-api-error-handling-1a1e307bb813).

It covers:
- `Reply` and `Reply<T>`, and the error factory helpers
- Passing errors between replies with `Failure()`
- Mapping replies to HTTP responses and Problem Details
- Handling unexpected exceptions with a global handler

To add the library to an existing solution, see [Manual-Installation.md](Manual-Installation.md).


## Notes

- `FatalError(Exception)` puts `ex.Message` into the response. Avoid it where messages could leak internals.
- `ErrorCore` is `internal`: callers can only create errors through the factory helpers.
- A `payload` is returned to the client (as `extensions.payload` in Problem Details, or in the body of a custom error). Never put sensitive data in it.
- `HttpError` supports the common 4xx and 5xx codes. Any other code, including 2xx, falls back to `500` (`Internal Server Error`). Variations of successful status codes are planned for 1.4.0.
- `ToActionResult` / `ToIActionResult` exist for `Reply<T>` and `Reply<T, TError>`, not for the non-generic `Reply`. For `Reply`, check `IsFailure` and return the response yourself.
- `Reply<T, TError>` has no implicit conversion from `TError` (it would be ambiguous when `T` and `TError` are the same type). Create failures with `Failure(error)` or a helper.
- The `Reply<T, TError>` status helpers (`NotFoundError`, `HttpError`, ...) are C# 14 extension members, so callers need the .NET 10 SDK. `Reply<T, TError>` itself and `Failure(...)` do not.
- A `Reply<T, TError>` failure whose `TError` is not an `IError` needs a mapping function or a registered `IErrorResponseMapper<TError>` to become an HTTP response; otherwise `ToActionResult(this)` throws.
