using ExceptionHandling.Examples.Models;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Examples.Services;

/// <summary>
/// Reply&lt;Customer, CustomerError&gt;: CustomerError has no status code, so the endpoint chooses the HTTP
/// status when it maps the error. Failures that report a customer id use the payload overloads
/// (message + customer id); the message-only helpers are used when there is no id to report.
/// </summary>
public sealed class CustomerService
{
    private readonly List<Customer> _customers =
    [
        new() { Id = 1, Name = "Ann", CustomerId = "C-001", Email = "ann@example.com", DateCreated = new DateOnly(2026, 1, 5) }
    ];

    public Reply<Customer, CustomerError> Find(string customerId)
    {
        var customer = _customers.FirstOrDefault(c => c.CustomerId == customerId);

        return customer is null
            ? Reply<Customer, CustomerError>.NotFoundError($"Customer '{customerId}' was not found", customerId)
            : customer;
    }

    public Reply<Customer, CustomerError> Register(RegisterCustomerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            return Reply<Customer, CustomerError>.ValidationError("A valid email is required");
        }

        var existing = _customers.FirstOrDefault(c => c.Email == request.Email);

        if (existing is not null)
        {
            return Reply<Customer, CustomerError>.ConflictError(
                $"A customer with email '{request.Email}' already exists", existing.CustomerId);
        }

        var customer = new Customer
        {
            Id = _customers.Count + 1,
            Name = request.Name,
            CustomerId = $"C-{_customers.Count + 1:000}",
            Email = request.Email,
            DateCreated = DateOnly.FromDateTime(DateTime.UtcNow)
        };
        _customers.Add(customer);

        return customer;
    }
}
