using Microsoft.AspNetCore.Mvc;

namespace ExceptionHandling.AspNetCore
{
 /// <summary>
 /// Turns a custom error model into an HTTP response. Register one per error type with
 /// <see cref="ServiceCollectionExtensions.AddReplyErrorMapper{TError, TMapper}"/>.
 /// </summary>
 public interface IErrorResponseMapper<in TError> where TError : notnull
 {
  ActionResult Map(TError error, ControllerBase controller);
 }
}
