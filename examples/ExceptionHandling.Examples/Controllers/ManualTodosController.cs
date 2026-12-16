using ExceptionHandling.Examples.Models;
using ExceptionHandling.Examples.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.Examples.Controllers;

/// <summary>
/// The manual way, no ToActionResult and no mapper: check IsFailure and build the response yourself.
/// TodoError carries its own Status, so it is used directly.
/// </summary>
[ApiController]
[Route("api/manual/todos")]
public class ManualTodosController(TodoService service) : ControllerBase
{
    [HttpGet("{id:int}")]
    public ActionResult<Todo> Get(int id)
    {
        var reply = service.Get(id);

        if (reply.IsFailure)
        {
            return StatusCode(reply.Error.Status, reply.Error);
        }

        return reply.Value;
    }
}
