using ExceptionHandling.Error;
using ExceptionHandling.Reply;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace ExceptionHandling.AspNetCore
{
 public static class ReplyTErrorExtensions
 {
  #region Inline mapping

  public static IActionResult ToIActionResult<T, TError>(
   this Reply<T, TError> reply,
   ControllerBase controller,
   Func<TError, ActionResult> mapError) where TError : notnull
  {
   ArgumentNullException.ThrowIfNull(reply);
   ArgumentNullException.ThrowIfNull(controller);
   ArgumentNullException.ThrowIfNull(mapError);

   return reply.IsSuccess ? controller.Ok(reply.Value) : mapError(reply.Error);
  }

  public static ActionResult<T> ToActionResult<T, TError>(
   this Reply<T, TError> reply,
   ControllerBase controller,
   Func<TError, ActionResult> mapError) where TError : notnull
  {
   ArgumentNullException.ThrowIfNull(reply);
   ArgumentNullException.ThrowIfNull(controller);
   ArgumentNullException.ThrowIfNull(mapError);

   if (reply.IsSuccess)
   {
    return controller.Ok(reply.Value);
   }

   return mapError(reply.Error);
  }

  #endregion

  #region Registered mapping

  /// <summary>
  /// Maps the error with the registered <see cref="IErrorResponseMapper{TError}"/>.
  /// Errors that implement <see cref="IError"/> fall back to the standard Problem Details when no mapper is registered.
  /// </summary>
  public static IActionResult ToIActionResult<T, TError>(
   this Reply<T, TError> reply,
   ControllerBase controller) where TError : notnull =>
   reply.ToIActionResult(controller, error => MapWithRegisteredMapper(error, controller));

  /// <inheritdoc cref="ToIActionResult{T, TError}(Reply{T, TError}, ControllerBase)"/>
  public static ActionResult<T> ToActionResult<T, TError>(
   this Reply<T, TError> reply,
   ControllerBase controller) where TError : notnull =>
   reply.ToActionResult(controller, error => MapWithRegisteredMapper(error, controller));

  private static ActionResult MapWithRegisteredMapper<TError>(TError error, ControllerBase controller)
   where TError : notnull
  {
   var mapper = controller.HttpContext?.RequestServices?.GetService<IErrorResponseMapper<TError>>();

   if (mapper is not null)
   {
    return mapper.Map(error, controller);
   }

   if (error is IError standardError)
   {
    return ReplyExtensions.ToProblem(standardError, controller);
   }

   throw new InvalidOperationException(
    $"No IErrorResponseMapper<{typeof(TError).Name}> is registered. " +
    "Register one with services.AddReplyErrorMapper<TError, TMapper>() or pass a mapping function to ToActionResult.");
  }

  #endregion
 }
}
