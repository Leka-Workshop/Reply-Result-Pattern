using ExceptionHandling.AspNetCore;
using ExceptionHandling.Error;
using ExceptionHandling.Reply;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ExceptionHandling.Tests;

public class ReplyTErrorExtensionsTests
{
    private sealed record OrderError(string Code, IReadOnlyList<string> Lines);

    private sealed class OrderErrorMapper : IErrorResponseMapper<OrderError>
    {
        public ActionResult Map(OrderError error, ControllerBase controller) =>
            new UnprocessableEntityObjectResult(new { error.Code, error.Lines });
    }

    private sealed class TestController : ControllerBase { }

    private static TestController CreateController(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        configure?.Invoke(services);

        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        httpContext.Request.Path = "/api/orders/1";

        return new TestController
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            ProblemDetailsFactory = new DefaultProblemDetailsFactory(Options.Create(new ApiBehaviorOptions()))
        };
    }

    private static readonly OrderError Error = new("OUT_OF_STOCK", ["sku-1", "sku-2"]);

    [Fact]
    public void InlineMapper_Success_ReturnsOk()
    {
        var reply = Reply<int, OrderError>.Success(5);

        var result = reply.ToActionResult(CreateController(), e => new BadRequestObjectResult(e));

        Assert.Equal(5, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public void InlineMapper_Failure_UsesMappingFunction()
    {
        var reply = Reply<int, OrderError>.Failure(Error);

        var result = reply.ToIActionResult(CreateController(), e => new ConflictObjectResult(e.Code));

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal("OUT_OF_STOCK", conflict.Value);
    }

    [Fact]
    public void RegisteredMapper_Failure_UsesMapperFromDi()
    {
        var controller = CreateController(s => s.AddReplyErrorMapper<OrderError, OrderErrorMapper>());
        var reply = Reply<int, OrderError>.Failure(Error);

        var result = reply.ToActionResult(controller);

        Assert.IsType<UnprocessableEntityObjectResult>(result.Result);
    }

    [Fact]
    public void RegisteredMapper_Success_ReturnsOkWithoutNeedingMapper()
    {
        var result = Reply<int, OrderError>.Success(3).ToIActionResult(CreateController());

        Assert.Equal(3, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public void NoMapper_CustomError_Throws_WithHelpfulMessage()
    {
        var reply = Reply<int, OrderError>.Failure(Error);

        var ex = Assert.Throws<InvalidOperationException>(() => reply.ToActionResult(CreateController()));

        Assert.Contains("AddReplyErrorMapper", ex.Message);
    }

    [Fact]
    public void NoMapper_StandardIError_FallsBackToProblemDetails()
    {
        Reply<int, IError> reply = Reply<int>.NotFoundError("nope", new { id = 1 });

        var result = reply.ToIActionResult(CreateController());

        var obj = Assert.IsType<ObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(obj.Value);
        Assert.Equal(404, obj.StatusCode);
        Assert.Equal("ResourceNotFoundError", problem.Title);
        Assert.True(problem.Extensions.ContainsKey("payload"));
    }

    [Fact]
    public void StringError_InlineMapper_ReturnsNotFoundWithMessage()
    {
        var controller = CreateController();
        var reply = Reply<int, string>.Failure("Order 42 was not found");

        var result = reply.ToActionResult(controller, message => controller.NotFound(message));

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal("Order 42 was not found", notFound.Value);
    }

    [Fact]
    public void StringError_Success_ReturnsOk()
    {
        var controller = CreateController();
        Reply<int, string> reply = 42;

        var result = reply.ToActionResult(controller, message => controller.NotFound(message));

        Assert.Equal(42, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public void AddReplyErrorMapper_RegistersMapper()
    {
        var services = new ServiceCollection();
        services.AddReplyErrorMapper<OrderError, OrderErrorMapper>();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<OrderErrorMapper>(provider.GetRequiredService<IErrorResponseMapper<OrderError>>());
    }

    [Fact]
    public void MapError_ThenRegisteredMapper_TranslatesDomainErrorAtTheBoundary()
    {
        // domain layer returns IError-less custom error; API layer translates it
        var domain = Reply<int, string>.Failure("stock");

        var result = domain
            .MapError(code => new OrderError(code, []))
            .ToIActionResult(CreateController(), e => new BadRequestObjectResult(e.Code));

        Assert.Equal("stock", Assert.IsType<BadRequestObjectResult>(result).Value);
    }
}
