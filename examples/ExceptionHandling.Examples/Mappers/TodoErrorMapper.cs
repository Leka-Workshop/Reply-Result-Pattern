using ExceptionHandling.AspNetCore;
using ExceptionHandling.Examples.Models;
using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.Examples.Mappers;

/// <summary>
/// Registered mapper for TodoError. Because the error carries its own status, one mapper covers every
/// endpoint that returns Reply&lt;T, TodoError&gt;.
/// </summary>
public sealed class TodoErrorMapper : IErrorResponseMapper<TodoError>
{
    public ActionResult Map(TodoError error, ControllerBase controller) =>
        new ObjectResult(error) { StatusCode = error.Status };
}
