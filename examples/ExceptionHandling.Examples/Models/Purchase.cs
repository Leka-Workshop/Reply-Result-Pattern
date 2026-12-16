namespace ExceptionHandling.Examples.Models;

public sealed class Purchase
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string Item { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Total { get; set; }
}

public sealed record CreatePurchaseRequest(string CustomerId, string Item, int Quantity);
