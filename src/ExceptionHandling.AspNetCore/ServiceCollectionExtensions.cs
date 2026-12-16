using Microsoft.Extensions.DependencyInjection;

namespace ExceptionHandling.AspNetCore
{
 public static class ServiceCollectionExtensions
 {
  /// <summary>
  /// Registers the global exception handler and Problem Details.
  /// Don't forget app.UseExceptionHandler() in the request pipeline.
  /// </summary>
  public static IServiceCollection AddReplyExceptionHandling(this IServiceCollection services)
  {
   services.AddExceptionHandler<GlobalExceptionsHandler>();
   services.AddProblemDetails();

   return services;
  }

  /// <summary>
  /// Registers the mapper that turns <typeparamref name="TError"/> into an HTTP response
  /// for Reply&lt;T, TError&gt;.ToActionResult(this) / ToIActionResult(this).
  /// </summary>
  public static IServiceCollection AddReplyErrorMapper<TError, TMapper>(this IServiceCollection services)
   where TError : notnull
   where TMapper : class, IErrorResponseMapper<TError>
  {
   services.AddScoped<IErrorResponseMapper<TError>, TMapper>();

   return services;
  }
 }
}
