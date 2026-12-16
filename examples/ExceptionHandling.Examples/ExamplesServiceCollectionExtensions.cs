using ExceptionHandling.AspNetCore;
using ExceptionHandling.Examples.Mappers;
using ExceptionHandling.Examples.Models;
using ExceptionHandling.Examples.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ExceptionHandling.Examples;

public static class ExamplesServiceCollectionExtensions
{
    /// <summary>
    /// Registers the example services and the mapper for TodoError. CustomerError and Order are mapped inline
    /// in their controllers, so they need no registration.
    /// </summary>
    public static IServiceCollection AddReplyExamples(this IServiceCollection services)
    {
        services.AddSingleton<TodoService>();
        services.AddSingleton<CustomerService>();
        services.AddSingleton<OrderService>();
        services.AddSingleton<PurchaseService>();
        services.AddSingleton<StandardTodoService>();

        services.AddReplyErrorMapper<TodoError, TodoErrorMapper>();

        return services;
    }
}
