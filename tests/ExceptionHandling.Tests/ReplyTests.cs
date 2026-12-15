using ExceptionHandling.Error;
using ReplyType = ExceptionHandling.Reply.Reply;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Tests;

public class ReplyTests
{
    [Fact]
    public void Success_HasNoError()
    {
        var reply = ReplyType.Success();

        Assert.True(reply.IsSuccess);
        Assert.False(reply.IsFailure);
        Assert.Null(reply.Error);
    }

    [Theory]
    [InlineData("ValidationError", 400)]
    [InlineData("ForbiddenError", 403)]
    [InlineData("ResourceNotFoundError", 404)]
    [InlineData("ConflictError", 409)]
    [InlineData("FatalError", 500)]
    public void ErrorHelpers_SetTitleAndStatusCode(string title, int status)
    {
        var reply = title switch
        {
            "ValidationError" => ReplyType.ValidationError("msg", 1),
            "ForbiddenError" => ReplyType.ForbiddenError("msg", 1),
            "ResourceNotFoundError" => ReplyType.NotFoundError("msg", 1),
            "ConflictError" => ReplyType.ConflictError("msg", 1),
            _ => ReplyType.FatalError("msg", 1),
        };

        Assert.True(reply.IsFailure);
        Assert.Equal(title, reply.Error!.Title);
        Assert.Equal(status, reply.Error.StatusCode);
        Assert.Equal("msg", reply.Error.Message);
        Assert.Equal(1, reply.Error.Payload);
    }

    [Fact]
    public void FatalError_FromException_UsesExceptionMessage()
    {
        var reply = ReplyType.FatalError(new InvalidOperationException("boom"));

        Assert.Equal("boom", reply.Error!.Message);
        Assert.Equal(500, reply.Error.StatusCode);
    }

    [Fact]
    public void Failure_NullError_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ReplyType.Failure((IError)null!));
        Assert.Throws<ArgumentNullException>(() => ReplyType.Failure((ReplyType)null!));
        Assert.Throws<ArgumentNullException>(() => Reply<int>.Failure((IError)null!));
        Assert.Throws<ArgumentNullException>(() => Reply<int>.Failure((ReplyType)null!));
    }

    [Fact]
    public void Failure_FromSuccessfulReply_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => ReplyType.Failure(ReplyType.Success()));
        Assert.Throws<InvalidOperationException>(() => Reply<int>.Failure(Reply<string>.Success("x")));
    }

    [Fact]
    public void Failure_FromFailedReply_CarriesSameError()
    {
        var source = Reply<string>.NotFoundError("missing");

        var plain = ReplyType.Failure(source);
        var typed = Reply<int>.Failure(source);

        Assert.Same(source.Error, plain.Error);
        Assert.Same(source.Error, typed.Error);
        Assert.True(typed.IsFailure);
    }

    [Fact]
    public void Generic_Success_HoldsValue()
    {
        var reply = Reply<int>.Success(42);

        Assert.True(reply.IsSuccess);
        Assert.Equal(42, reply.Value);
        Assert.Null(reply.Error);
    }

    [Fact]
    public void Generic_Failure_HasDefaultValue()
    {
        var reply = Reply<string>.ConflictError("dup");

        Assert.True(reply.IsFailure);
        Assert.Null(reply.Value);
        Assert.Equal(409, reply.Error!.StatusCode);
    }

    [Fact]
    public void ImplicitOperator_WrapsValueAsSuccess()
    {
        Reply<int> reply = 7;

        Assert.True(reply.IsSuccess);
        Assert.Equal(7, reply.Value);
    }

    [Fact]
    public void Generic_ErrorHelpers_ReturnFailures()
    {
        Assert.Equal(400, Reply<int>.ValidationError("m").Error!.StatusCode);
        Assert.Equal(403, Reply<int>.ForbiddenError("m").Error!.StatusCode);
        Assert.Equal(404, Reply<int>.NotFoundError("m").Error!.StatusCode);
        Assert.Equal(409, Reply<int>.ConflictError("m").Error!.StatusCode);
        Assert.Equal(500, Reply<int>.FatalError("m").Error!.StatusCode);
        Assert.Equal(500, Reply<int>.FatalError(new Exception("m")).Error!.StatusCode);
    }

    [Theory]
    [InlineData(400, "Bad Request")]
    [InlineData(401, "Unauthorized")]
    [InlineData(404, "Not Found")]
    [InlineData(418, "I'm a teapot")]
    [InlineData(422, "Unprocessable Content")]
    [InlineData(429, "Too Many Requests")]
    [InlineData(500, "Internal Server Error")]
    [InlineData(503, "Service Unavailable")]
    public void HttpError_SupportedStatusCode_SetsTitleAndStatusCode(int status, string title)
    {
        var reply = ReplyType.HttpError(status, "msg", 1);

        Assert.True(reply.IsFailure);
        Assert.Equal(status, reply.Error!.StatusCode);
        Assert.Equal(title, reply.Error.Title);
        Assert.Equal("msg", reply.Error.Message);
        Assert.Equal(1, reply.Error.Payload);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(200)]
    [InlineData(302)]
    [InlineData(499)]
    [InlineData(599)]
    public void HttpError_UnsupportedStatusCode_FallsBackToInternalServerError(int status)
    {
        var reply = ReplyType.HttpError(status, "msg");

        Assert.True(reply.IsFailure);
        Assert.Equal(500, reply.Error!.StatusCode);
        Assert.Equal("Internal Server Error", reply.Error.Title);
        Assert.Equal("msg", reply.Error.Message);
    }

    [Fact]
    public void HttpError_WithoutPayload_HasNullPayload()
    {
        Assert.Null(ReplyType.HttpError(404, "msg").Error!.Payload);
        Assert.Null(Reply<int>.HttpError(404, "msg").Error!.Payload);
    }

    [Theory]
    [InlineData(409, "Conflict")]
    [InlineData(451, "Unavailable For Legal Reasons")]
    [InlineData(502, "Bad Gateway")]
    public void Generic_HttpError_SupportedStatusCode_ReturnsFailure(int status, string title)
    {
        var reply = Reply<int>.HttpError(status, "msg", "p");

        Assert.True(reply.IsFailure);
        Assert.Equal(default, reply.Value);
        Assert.Equal(status, reply.Error!.StatusCode);
        Assert.Equal(title, reply.Error.Title);
        Assert.Equal("msg", reply.Error.Message);
        Assert.Equal("p", reply.Error.Payload);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(599)]
    public void Generic_HttpError_UnsupportedStatusCode_FallsBackToInternalServerError(int status)
    {
        var reply = Reply<string>.HttpError(status, "msg");

        Assert.True(reply.IsFailure);
        Assert.Null(reply.Value);
        Assert.Equal(500, reply.Error!.StatusCode);
        Assert.Equal("Internal Server Error", reply.Error.Title);
    }
}
