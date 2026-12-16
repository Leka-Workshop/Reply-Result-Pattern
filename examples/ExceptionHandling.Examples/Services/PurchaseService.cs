using ExceptionHandling.Examples.Models;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Examples.Services;

/// <summary>
/// Reply&lt;Purchase, PurchaseError&gt;, a reference for the composition methods. Look up by method:
/// <list type="bullet">
/// <item>Payload helper with three values: <see cref="Validate"/>, <see cref="Price"/>, <see cref="Get"/>.</item>
/// <item>Failure(reply): <see cref="Create"/> passes the error of <see cref="Validate"/> / <see cref="Price"/> on (same model).</item>
/// <item>Failure(reply, map): <see cref="Create"/> translates the Order error of OrderService (another model).</item>
/// <item>Bind + Map: <see cref="Quote"/> chains steps that can fail and transforms the value.</item>
/// <item>Match: <see cref="Describe"/> collapses a reply into one string.</item>
/// <item>MapError: <see cref="GetWithTextError"/> turns the error model into a plain string.</item>
/// </list>
/// </summary>
public sealed class PurchaseService(OrderService orders)
{
    private readonly Dictionary<string, decimal> _catalog = new() { ["book"] = 12.50m, ["pen"] = 1.20m };
    private readonly List<Purchase> _purchases = [];

    // ---- Failure(reply) and Failure(reply, map): pass errors on step by step ----

    public Reply<Purchase, PurchaseError> Create(CreatePurchaseRequest request)
    {
        var validated = Validate(request);

        if (validated.IsFailure)
        {
            // Same error model (PurchaseError), different value type: pass the error on as it is.
            return Reply<Purchase, PurchaseError>.Failure(validated);
        }

        var price = Price(request);

        if (price.IsFailure)
        {
            return Reply<Purchase, PurchaseError>.Failure(price);
        }

        var order = orders.Place(new PlaceOrderRequest(request.Item, request.Quantity));

        if (order.IsFailure)
        {
            // Another error model (Order): say how an Order failure becomes a PurchaseError.
            return Reply<Purchase, PurchaseError>.Failure(order, failed =>
                PurchaseError.ConflictError(
                    failed.OrderMessage,
                    new PurchaseIssue("Quantity", request.Quantity, "must not exceed the stock")));
        }

        var purchase = new Purchase
        {
            Id = _purchases.Count + 1,
            CustomerId = request.CustomerId,
            Item = request.Item,
            Quantity = request.Quantity,
            Total = price.Value * request.Quantity
        };
        _purchases.Add(purchase);

        return purchase;
    }

    public Reply<Purchase, PurchaseError> Get(int id)
    {
        var purchase = _purchases.FirstOrDefault(p => p.Id == id);

        return purchase is null
            ? Reply<Purchase, PurchaseError>.NotFoundError(
                $"Purchase {id} was not found", new PurchaseIssue("Id", id, "must reference an existing purchase"))
            : purchase;
    }

    // ---- Bind + Map: a chain without if-checks ----

    /// <summary>
    /// Validate, look up the unit price, then compute the total. Bind: the next step can fail (returns a reply).
    /// Map: the last step cannot fail (returns a plain value). The first failure ends the chain.
    /// </summary>
    public Reply<decimal, PurchaseError> Quote(CreatePurchaseRequest request) =>
        Validate(request)
            .Bind(Price)
            .Map(unitPrice => unitPrice * request.Quantity);

    // ---- Match: end of the line, one plain result ----

    public string Describe(int id) =>
        Get(id).Match(
            purchase => $"Purchase {purchase.Id}: {purchase.Quantity} x {purchase.Item} = {purchase.Total}",
            error => $"Failed ({error.Status}): {error.Message}");

    // ---- MapError: keep the value, change the error model ----

    public Reply<Purchase, string> GetWithTextError(int id) =>
        Get(id).MapError(error => error.Message);

    // ---- Steps ----

    private static Reply<CreatePurchaseRequest, PurchaseError> Validate(CreatePurchaseRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerId))
        {
            return Reply<CreatePurchaseRequest, PurchaseError>.ValidationError("A customer id is required");
        }

        if (request.Quantity is < 1 or > 10)
        {
            // Three values in one payload: field, rejected value, rule.
            return Reply<CreatePurchaseRequest, PurchaseError>.ValidationError(
                "Quantity is out of range",
                new PurchaseIssue("Quantity", request.Quantity, "must be between 1 and 10"));
        }

        return request;
    }

    private Reply<decimal, PurchaseError> Price(CreatePurchaseRequest request) =>
        _catalog.TryGetValue(request.Item, out var price)
            ? price
            : Reply<decimal, PurchaseError>.NotFoundError(
                $"Item '{request.Item}' is not in the catalog",
                new PurchaseIssue("Item", request.Item, "must be one of: " + string.Join(", ", _catalog.Keys)));
}
