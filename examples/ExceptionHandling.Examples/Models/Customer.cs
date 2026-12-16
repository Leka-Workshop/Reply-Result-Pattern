namespace ExceptionHandling.Examples.Models;

/// <summary>Successful response of the Customer examples.</summary>
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly DateCreated { get; set; }
}

public sealed record RegisterCustomerRequest(string Name, string Email);
