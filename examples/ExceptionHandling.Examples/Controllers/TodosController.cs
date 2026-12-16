using ExceptionHandling.AspNetCore;
using ExceptionHandling.Examples.Models;
using ExceptionHandling.Examples.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.Examples.Controllers;

/// <summary>Registered mapper: the controllers stay one-liners, the status comes from TodoError.Status.</summary>
[ApiController]
[Route("api/todos")]
public class TodosController(TodoService service) : ControllerBase
{
    [HttpGet("{id}")]
    public ActionResult<Todo> Get(int id) => service.Get(id).ToActionResult(this);

    [HttpPost]
    public ActionResult<Todo> Create([FromBody] CreateTodoRequest request) => service.Create(request).ToActionResult(this);

    [HttpPut("{id}/title")]
    public ActionResult<Todo> Rename(int id, [FromBody] string title) => service.Rename(id, title).ToActionResult(this);
}
