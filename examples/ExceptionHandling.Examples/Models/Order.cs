using ExceptionHandling.Error;

namespace ExceptionHandling.Examples.Models;

/// <summary>
/// One model for both the successful and the error response (an "envelope"), so the example uses
/// <c>Reply&lt;Order, Order&gt;</c>. Failed orders have <see cref="OrderStatus"/> = false and the reason in
/// <see cref="OrderMessage"/>.
/// Because T and TError are the same type, <c>return order;</c> is always a success. A failure must be created
/// with a helper (<c>Reply&lt;Order, Order&gt;.NotFoundError(...)</c>) or with <c>Failure(order)</c>. This is why
/// there is no implicit conversion from TError.
/// </summary>
public class Order : IReplyError<Order>
{
    public long OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public bool OrderStatus { get; set; }
    public string OrderMessage { get; set; } = string.Empty;

    public static Order ValidationError(string message) => Failed(message);
    public static Order ForbiddenError(string message) => Failed(message);
    public static Order NotFoundError(string message) => Failed(message);
    public static Order ConflictError(string message) => Failed(message);
    public static Order FatalError(string message) => Failed(message);

    private static Order Failed(string message) => new()
    {
        OrderId = 0,
        OrderDate = DateTime.UtcNow,
        OrderStatus = false,
        OrderMessage = message
    };
}

public sealed record PlaceOrderRequest(string Item, int Quantity);
