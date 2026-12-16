using ExceptionHandling.Error;
using ExceptionHandling.Reply;
using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.AspNetCore
{
 public static class ReplyExtensions
 {
  public static IActionResult ToIActionResult<T>(this Reply<T> reply, ControllerBase controller)
  {
   if (reply.IsSuccess)
   {
    return controller.Ok(reply.Value);
   }

   return ToProblem(reply.Error, controller);
  }

  public static ActionResult<T> ToActionResult<T>(this Reply<T> reply, ControllerBase controller)
  {
   if (reply.IsSuccess)
   {
    return controller.Ok(reply.Value);
   }

   return ToProblem(reply.Error, controller);
  }

  internal static ObjectResult ToProblem(IError error, ControllerBase controller)
  {
   var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
    controller.HttpContext,
    statusCode: error.StatusCode,
    title: error.Title,
    detail: error.Message,
    instance: controller.Request.Path);

   problem.Extensions["timestamp"] = DateTime.UtcNow;

   if (error.Payload is not null)
   {
    problem.Extensions["payload"] = error.Payload;
   }

   return new ObjectResult(problem) { StatusCode = problem.Status };
  }
 }
}
