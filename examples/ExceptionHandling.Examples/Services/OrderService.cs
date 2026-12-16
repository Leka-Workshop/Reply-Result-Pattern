using ExceptionHandling.Examples.Models;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Examples.Services;

/// <summary>
/// Reply&lt;Order, Order&gt;: the same model is used for success and failure. The helpers build a failed
/// Order (OrderStatus = false, reason in OrderMessage).
/// </summary>
public sealed class OrderService
{
    private readonly Dictionary<long, Order> _orders = new();
    private long _nextId = 1000;
    private readonly Dictionary<string, int> _stock = new() { ["book"] = 5, ["pen"] = 100 };

    public Reply<Order, Order> Place(PlaceOrderRequest request)
    {
        if (request.Quantity <= 0)
        {
            return Reply<Order, Order>.ValidationError("Quantity must be greater than zero");
        }

        if (_stock.TryGetValue(request.Item, out var available) && request.Quantity > available)
        {
            return Reply<Order, Order>.ConflictError($"Only {available} x {request.Item} in stock");
        }

        var order = new Order
        {
            OrderId = _nextId++,
            OrderDate = DateTime.UtcNow,
            OrderStatus = true,
            OrderMessage = $"{request.Quantity} x {request.Item} accepted"
        };
        _orders[order.OrderId] = order;

        return order; // success: T == TError, so this is always a success
    }

    public Reply<Order, Order> Cancel(long orderId)
    {
        if (!_orders.Remove(orderId, out var order))
        {
            return Reply<Order, Order>.NotFoundError($"Order {orderId} was not found");
        }

        order.OrderStatus = false;
        order.OrderMessage = "Order cancelled";

        return order;
    }
}
