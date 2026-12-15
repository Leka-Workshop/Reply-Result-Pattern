# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/).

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

Each takes an optional `payload`. Use `Failure(reply)` to pass an error from one reply to another, even across different `Reply<T>` types.

### Docs
The full walkthrough, with the complete list of examples, is in the blog post: [Result Pattern in ASP.NET Core: Build Your Own API Error Handling](https://medium.com/@mirzaleka/result-pattern-in-asp-net-core-build-your-own-api-error-handling-1a1e307bb813).

It covers:
- `Reply` and `Reply<T>`, and the error factory helpers
- Passing errors between replies with `Failure()`
- Mapping replies to HTTP responses and Problem Details
- Handling unexpected exceptions with a global handler

To add the library to an existing solution, see [Manual-Installation.md](Manual-Installation.md).
