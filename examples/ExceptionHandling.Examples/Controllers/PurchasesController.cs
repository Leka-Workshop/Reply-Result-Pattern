using ExceptionHandling.AspNetCore;
using ExceptionHandling.Examples.Models;
using ExceptionHandling.Examples.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.Examples.Controllers;

/// <summary>
/// PurchaseError carries its own status, so the inline mapper just uses it.
/// </summary>
[ApiController]
[Route("api/purchases")]
public class PurchasesController(PurchaseService service) : ControllerBase
{
    [HttpPost]
    public ActionResult<Purchase> Create([FromBody] CreatePurchaseRequest request) =>
        service.Create(request).ToActionResult(this, e => new ObjectResult(e) { StatusCode = e.Status });

    [HttpGet("{id:int}")]
    public ActionResult<Purchase> Get(int id) =>
        service.Get(id).ToActionResult(this, e => new ObjectResult(e) { StatusCode = e.Status });

    // Bind + Map in the service
    [HttpPost("quote")]
    public ActionResult<decimal> Quote([FromBody] CreatePurchaseRequest request) =>
        service.Quote(request).ToActionResult(this, e => new ObjectResult(e) { StatusCode = e.Status });

    // Match in the service: the controller only returns the string
    [HttpGet("{id:int}/summary")]
    public ActionResult<string> Summary(int id) => Ok(service.Describe(id));

    // MapError in the service: the error is a plain string, so the mapper is a one-liner
    [HttpGet("{id:int}/text")]
    public ActionResult<Purchase> GetWithTextError(int id) =>
        service.GetWithTextError(id).ToActionResult(this, message => NotFound(message));
}
