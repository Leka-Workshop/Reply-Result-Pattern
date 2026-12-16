using ExceptionHandling.Error;

namespace ExceptionHandling.Examples.Models;

/// <summary>
/// Error response of the Customer examples. It has no status code of its own, so the endpoint decides the
/// HTTP status when it maps the error (see CustomersController).
/// <para>
/// The <see cref="IReplyError{TSelf}"/> factories take only a message, which is what the reply helpers need:
/// <c>Reply&lt;Customer, CustomerError&gt;.ValidationError("...")</c>. The model also has an optional customer id,
/// so it also implements <see cref="IReplyPayloadError{TSelf, TPayload}"/> with a typed string payload:
/// <c>Reply&lt;Customer, CustomerError&gt;.NotFoundError(message, customerId)</c>.
/// The payload type is yours (a string here, a record or tuple works too).
/// </para>
/// </summary>
public class CustomerError : IReplyError<CustomerError>, IReplyPayloadError<CustomerError, string>
{
    public string CustomerId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateOnly Date { get; set; }

    // Required by IReplyError: message only.
    public static CustomerError ValidationError(string message) => Create(message, null);
    public static CustomerError ForbiddenError(string message) => Create(message, null);
    public static CustomerError NotFoundError(string message) => Create(message, null);
    public static CustomerError ConflictError(string message) => Create(message, null);
    public static CustomerError FatalError(string message) => Create(message, null);

    // IReplyPayloadError<CustomerError, string>: the payload is the customer id.
    public static CustomerError ValidationError(string message, string customerId) => Create(message, customerId);
    public static CustomerError ForbiddenError(string message, string customerId) => Create(message, customerId);
    public static CustomerError NotFoundError(string message, string customerId) => Create(message, customerId);
    public static CustomerError ConflictError(string message, string customerId) => Create(message, customerId);
    public static CustomerError FatalError(string message, string customerId) => Create(message, customerId);

    private static CustomerError Create(string message, string? customerId) => new()
    {
        CustomerId = customerId ?? string.Empty,
        Message = message,
        Date = DateOnly.FromDateTime(DateTime.UtcNow)
    };
}
