using ExceptionHandling.AspNetCore;
using ExceptionHandling.Examples.Models;
using ExceptionHandling.Examples.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.Examples.Controllers;

/// <summary>The standard Reply&lt;T&gt;: failures are returned as Problem Details (application/problem+json).</summary>
[ApiController]
[Route("api/standard-todos")]
public class StandardTodosController(StandardTodoService service) : ControllerBase
{
    [HttpGet("{id}")]
    public ActionResult<Todo> Get(int id) => service.Get(id).ToActionResult(this);

    [HttpPut("{id}/title")]
    public ActionResult<Todo> Rename(int id, [FromBody] string title) => service.Rename(id, title).ToActionResult(this);
}
