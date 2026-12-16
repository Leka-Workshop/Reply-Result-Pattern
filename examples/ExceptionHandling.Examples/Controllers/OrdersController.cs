using ExceptionHandling.AspNetCore;
using ExceptionHandling.Examples.Models;
using ExceptionHandling.Examples.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.Examples.Controllers;

/// <summary>
/// Reply&lt;Order, Order&gt;: success and failure share one JSON shape, only the HTTP status differs.
/// The mapper below returns the failed Order itself as the body.
/// </summary>
[ApiController]
[Route("api/orders")]
public class OrdersController(OrderService service) : ControllerBase
{
    [HttpPost]
    public ActionResult<Order> Place([FromBody] PlaceOrderRequest request) =>
        service.Place(request).ToActionResult(this, failed => UnprocessableEntity(failed));

    [HttpDelete("{orderId}")]
    public ActionResult<Order> Cancel(long orderId) =>
        service.Cancel(orderId).ToActionResult(this, failed => NotFound(failed));
}
