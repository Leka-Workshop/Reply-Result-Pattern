# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/).

## [1.3.0] - 2026-12-16

Guides, with links to the examples: [docs/1.3.0-custom-error-models.md](docs/1.3.0-custom-error-models.md) (everything below) and [docs/reply-and-reply-of-t.md](docs/reply-and-reply-of-t.md) (the standard `Reply` / `Reply<T>`).

### Added
- `Reply<T, TError>`: a reply with a custom error model, for endpoints that need an error shape other
  than `IError`. Includes `Match`, `Map`, `Bind` and `MapError` (translate errors between layers).
  `Reply` and `Reply<T>` are unchanged; `Reply<T>` converts implicitly to and from `Reply<T, IError>`.
- `IReplyError<TSelf>`: opt-in interface for custom error types. Implementing it adds status helpers
  directly on the reply, e.g. `Reply<Order, OrderError>.NotFoundError("...")` (`ValidationError`, `ForbiddenError`,
  `NotFoundError`, `ConflictError`, `FatalError`, plus a `FatalError(Exception)` overload). The error type decides what each
  failure looks like. The factories take only a message; for extra data (a customer id,
  a field name, ...) see `IReplyPayloadError` below. Error types that don't
  implement it (such as `string`) keep using `Failure(...)`.
- `Reply<T, TError>.Failure(otherReply)`: pass the error of another reply with the same error model on, whatever its
  value type (typed counterpart of `Reply<T>.Failure(reply)`). Throws if the other reply is a success.
  `Failure(otherReply, map)` does the same across error models, translating the error with `map`.
- `IReplyPayloadError<TSelf, TPayload>` and `IReplyHttpPayloadError<TSelf, TPayload>`: opt-in interfaces for error
  types that carry extra data. They add typed payload overloads, e.g.
  `Reply<Customer, CustomerError>.NotFoundError("...", customerId)` and `HttpError(statusCode, message, payload)`.
  The helpers are C# 14 extension members, so callers need the .NET 10 SDK.
- ASP.NET Core support for custom errors: `ToActionResult` / `ToIActionResult` overloads for
  `Reply<T, TError>` that take a mapping function or resolve a registered `IErrorResponseMapper<TError>`
  (`services.AddReplyErrorMapper<TError, TMapper>()`). Errors that implement `IError` fall back to the
  standard Problem Details when no mapper is registered.
- `IReplyHttpError<TSelf>`: a second opt-in interface for custom error types. It adds
  `Reply<T, TError>.HttpError(statusCode, message)`, the typed counterpart of `Reply.HttpError`.
  The library normalizes the status code first (unsupported codes fall back to `500`
  `Internal Server Error`) and passes the status code and its title to `TError.HttpError(...)`.
  It is independent of `IReplyError<TSelf>`: implement either one, or both.
- `docs/`: guides for the standard `Reply` / `Reply<T>` and for custom error models (`Reply<T, TError>`, the `IReply*` interfaces, `AddReplyErrorMapper`), linked to the examples.
- `examples/ExceptionHandling.Examples`: compilable examples of `Reply<T, TError>` with different error
  models (an error with its own status code, an error without one, an envelope model used for both
  success and failure) next to the standard `Reply<T>`. They are covered by the test project.

### Repository layout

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

## [1.2.0] - 2026-12-15

### Added
- `Reply.HttpError(int statusCode, string errorMessage, object? payload = null)` and
  `Reply<T>.HttpError(...)` create a failure for any HTTP status code, not only the ones that have a
  dedicated helper (for example `429`, `503` or `422`). The error title is looked up from the status code.
  Status codes that are not supported fall back to `500` (`Internal Server Error`).
- Internal `StatusCodeTitles` lookup with titles for the common 4xx and 5xx status codes.
- Unit tests for `HttpError` covering supported codes, the `500` fallback, and the generic `Reply<T>` variant.

### Changed
- `ErrorCore` constructor is now `internal` (was `private`) so `Reply` / `Reply<T>` can build errors
  with an arbitrary status code. It is not part of the public API.

## [1.1.0] - 2026-12-09

### Changed
- **Target framework bumped from `net8.0` to `net10.0`** for both libraries. Consumers on .NET 8 or 9
  must upgrade (or stay on 1.0.0) before taking this version.
- `ToIActionResult` and `ToActionResult` now include the error `Payload` in the Problem Details
  response as `extensions.payload`. The key is omitted when the error has no payload.
  Previously the payload was accepted by every error helper but never reached the HTTP response.
  Do not put sensitive data in a payload.

### Added
- Nullable flow analysis on `Reply`: `IsSuccess` and `IsFailure` are annotated with
  `[MemberNotNullWhen]`, so `Error` is known to be non-null after a failure check
  (no more `reply.Error!`).
- Test project `tests/ExceptionHandling.Tests` (xUnit) covering `Reply` / `Reply<T>`, the error
  factories, the ASP.NET Core mapping, the global exception handler and its DI registration,
  plus realistic usage scenarios in `Scenarios/`.

### Fixed
- `ToIActionResult` / `ToActionResult` no longer carry the redundant `|| reply.Error is null`
  check; success is decided by `IsSuccess` alone.

## [1.0.0] - 2026-10-18
Initial release. A small Result pattern for .NET: `Reply` / `Reply<T>` put success and failure into the method signature, with consistent errors and an optional ASP.NET Core integration. MIT-licensed, free to copy. See [LICENSE.md](LICENSE.md).

### Repository layout

```
Reply/
├── Directory.Build.props              # shared settings (net8.0, nullable, version)
├── Reply.sln
└── src/
    ├── ExceptionHandling/             # core library, zero dependencies
    │   ├── Error/IError.cs
    │   ├── Error/ErrorCore.cs         # internal, created only via factory methods
    │   └── Reply/Reply.cs             # Reply and Reply<T>
    └── ExceptionHandling.AspNetCore/  # references the core library
        ├── ReplyExtensions.cs         # ToActionResult / ToIActionResult -> Problem Details
        ├── GlobalExceptionsHandler.cs # IExceptionHandler for unhandled exceptions
        └── ServiceCollectionExtensions.cs
```

Available helpers:
* `ValidationError` (400),
* `ForbiddenError` (403),
* `NotFoundError` (404),
* `ConflictError` (409),
* `FatalError` (500)
* `HttpError(statusCode, message)` (any other HTTP status code)

Each takes an optional `payload`. Use `Failure(reply)` to pass an error from one reply to another, even across different `Reply<T>` types.

### Docs
The full walkthrough, with the complete list of examples, is in the blog post: [Result Pattern in ASP.NET Core: Build Your Own API Error Handling](https://medium.com/@mirzaleka/result-pattern-in-asp-net-core-build-your-own-api-error-handling-1a1e307bb813).

It covers:
- `Reply` and `Reply<T>`, and the error factory helpers
- Passing errors between replies with `Failure()`
- Mapping replies to HTTP responses and Problem Details
- Handling unexpected exceptions with a global handler

To add the library to an existing solution, see [Manual-Installation.md](Manual-Installation.md).
