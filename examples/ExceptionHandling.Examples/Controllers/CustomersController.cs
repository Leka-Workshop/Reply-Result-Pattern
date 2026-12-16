using ExceptionHandling.AspNetCore;
using ExceptionHandling.Examples.Models;
using ExceptionHandling.Examples.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.Examples.Controllers;

/// <summary>
/// Inline mapping: CustomerError has no status code, so each endpoint decides what its failure means
/// (a missing customer is a 404 on GET, a duplicate is a 409 on POST).
/// </summary>
[ApiController]
[Route("api/customers")]
public class CustomersController(CustomerService service) : ControllerBase
{
    [HttpGet("{customerId}")]
    public ActionResult<Customer> Get(string customerId) =>
        service.Find(customerId).ToActionResult(this, error => NotFound(error));

    [HttpPost]
    public ActionResult<Customer> Register([FromBody] RegisterCustomerRequest request) =>
        service.Register(request).ToActionResult(this, error => Conflict(error));
}
