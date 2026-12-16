using ExceptionHandling.Error;

namespace ExceptionHandling.Examples.Models;

/// <summary>
/// What was wrong, in three parts: the field, the value that was rejected and the rule it broke.
/// The payload of <see cref="PurchaseError"/>. One typed object carries any number of values.
/// </summary>
public sealed record PurchaseIssue(string Field, object? Rejected, string Rule);

/// <summary>
/// Error of the Purchase examples. It has its own <see cref="Status"/> and an optional <see cref="Issue"/>.
/// <list type="bullet">
/// <item><see cref="IReplyError{TSelf}"/>: message-only helpers, e.g. <c>Reply&lt;Purchase, PurchaseError&gt;.ConflictError("...")</c>.</item>
/// <item><see cref="IReplyPayloadError{TSelf, TPayload}"/> with <see cref="PurchaseIssue"/>:
/// <c>Reply&lt;Purchase, PurchaseError&gt;.ValidationError("...", new PurchaseIssue("Quantity", 0, "must be 1-10"))</c>.</item>
/// </list>
/// The interface takes one payload parameter, so several values travel together in a record (or a tuple).
/// </summary>
public sealed class PurchaseError : IReplyError<PurchaseError>, IReplyPayloadError<PurchaseError, PurchaseIssue>
{
    public string Message { get; init; } = string.Empty;
    public int Status { get; init; }
    public PurchaseIssue? Issue { get; init; }

    // IReplyError: message only.
    public static PurchaseError ValidationError(string message) => new() { Message = message, Status = 400 };
    public static PurchaseError ForbiddenError(string message) => new() { Message = message, Status = 403 };
    public static PurchaseError NotFoundError(string message) => new() { Message = message, Status = 404 };
    public static PurchaseError ConflictError(string message) => new() { Message = message, Status = 409 };
    public static PurchaseError FatalError(string message) => new() { Message = message, Status = 500 };

    // IReplyPayloadError: message + PurchaseIssue (field, rejected value, rule).
    public static PurchaseError ValidationError(string message, PurchaseIssue issue) => new() { Message = message, Status = 400, Issue = issue };
    public static PurchaseError ForbiddenError(string message, PurchaseIssue issue) => new() { Message = message, Status = 403, Issue = issue };
    public static PurchaseError NotFoundError(string message, PurchaseIssue issue) => new() { Message = message, Status = 404, Issue = issue };
    public static PurchaseError ConflictError(string message, PurchaseIssue issue) => new() { Message = message, Status = 409, Issue = issue };
    public static PurchaseError FatalError(string message, PurchaseIssue issue) => new() { Message = message, Status = 500, Issue = issue };
}
