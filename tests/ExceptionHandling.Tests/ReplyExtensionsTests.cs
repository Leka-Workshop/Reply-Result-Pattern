using ExceptionHandling.AspNetCore;
using ExceptionHandling.Reply;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Options;

namespace ExceptionHandling.Tests;

public class ReplyExtensionsTests
{
    private sealed class TestController : ControllerBase { }

    private static TestController CreateController()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/api/things/1";

        return new TestController
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            ProblemDetailsFactory = new DefaultProblemDetailsFactory(Options.Create(new ApiBehaviorOptions()))
        };
    }

    [Fact]
    public void ToActionResult_Success_ReturnsOkWithValue()
    {
        var result = Reply<int>.Success(5).ToActionResult(CreateController());

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(5, ok.Value);
    }

    [Fact]
    public void ToIActionResult_Success_ReturnsOkWithValue()
    {
        var result = Reply<int>.Success(5).ToIActionResult(CreateController());

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(5, ok.Value);
    }

    [Fact]
    public void ToActionResult_Failure_ReturnsProblemDetails()
    {
        var result = Reply<int>.NotFoundError("no such thing").ToActionResult(CreateController());

        var obj = Assert.IsType<ObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(obj.Value);
        Assert.Equal(404, obj.StatusCode);
        Assert.Equal(404, problem.Status);
        Assert.Equal("ResourceNotFoundError", problem.Title);
        Assert.Equal("no such thing", problem.Detail);
        Assert.Equal("/api/things/1", problem.Instance);
        Assert.True(problem.Extensions.ContainsKey("timestamp"));
    }

    [Fact]
    public void ToIActionResult_Failure_IncludesPayload()
    {
        var payload = new { Field = "Name" };

        var result = Reply<int>.ValidationError("bad", payload).ToIActionResult(CreateController());

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result).Value);
        Assert.Same(payload, problem.Extensions["payload"]);
    }

    [Fact]
    public void ToIActionResult_Failure_WithoutPayload_OmitsExtension()
    {
        var result = Reply<int>.ValidationError("bad").ToIActionResult(CreateController());

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result).Value);
        Assert.False(problem.Extensions.ContainsKey("payload"));
    }
}
