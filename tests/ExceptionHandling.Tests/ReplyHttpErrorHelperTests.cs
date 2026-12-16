using ExceptionHandling.Error;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Tests;

public class ReplyHttpErrorHelperTests
{
    // Implements only IReplyHttpError: the two opt-in interfaces are independent.
    private sealed record ApiError(int Status, string Title, string Message) : IReplyHttpError<ApiError>
    {
        public static ApiError HttpError(int statusCode, string title, string message) => new(statusCode, title, message);
    }

    // Implements both interfaces.
    private sealed record OrderError(string Code, int Status, string Title)
        : IReplyError<OrderError>, IReplyHttpError<OrderError>
    {
        public static OrderError ValidationError(string message) => new("INVALID", 400, "Bad Request");
        public static OrderError ForbiddenError(string message) => new("FORBIDDEN", 403, "Forbidden");
        public static OrderError NotFoundError(string message) => new("NOT_FOUND", 404, "Not Found");
        public static OrderError ConflictError(string message) => new("CONFLICT", 409, "Conflict");
        public static OrderError FatalError(string message) => new("FATAL", 500, "Internal Server Error");
        public static OrderError HttpError(int statusCode, string title, string message) => new("HTTP", statusCode, title);
    }

    [Theory]
    [InlineData(400, "Bad Request")]
    [InlineData(404, "Not Found")]
    [InlineData(422, "Unprocessable Content")]
    [InlineData(429, "Too Many Requests")]
    [InlineData(503, "Service Unavailable")]
    public void HttpError_SupportedStatusCode_PassesStatusAndTitleToTheErrorType(int status, string title)
    {
        var reply = Reply<int, ApiError>.HttpError(status, "msg");

        Assert.True(reply.IsFailure);
        Assert.Equal(status, reply.Error!.Status);
        Assert.Equal(title, reply.Error.Title);
        Assert.Equal("msg", reply.Error.Message);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(302)]
    [InlineData(499)]
    [InlineData(599)]
    [InlineData(0)]
    [InlineData(-1)]
    public void HttpError_UnsupportedStatusCode_FallsBackToInternalServerError(int status)
    {
        var reply = Reply<int, ApiError>.HttpError(status, "msg");

        Assert.Equal(500, reply.Error!.Status);
        Assert.Equal("Internal Server Error", reply.Error.Title);
    }

    [Fact]
    public void HttpError_MatchesTheStandardReplyForTheSameStatusCode()
    {
        var standard = Reply<int>.HttpError(429, "slow down");
        var typed = Reply<int, ApiError>.HttpError(429, "slow down");

        Assert.Equal(standard.Error!.StatusCode, typed.Error!.Status);
        Assert.Equal(standard.Error.Title, typed.Error.Title);
    }

    [Fact]
    public void HttpError_ComposesWithTheRestOfTheApi()
    {
        var mapped = Reply<int, ApiError>.HttpError(503, "down").Map(v => v.ToString());

        Assert.True(mapped.IsFailure);
        Assert.Equal(503, mapped.Error!.Status);
    }

    [Fact]
    public void ErrorTypeImplementingBothInterfaces_GetsBothHelperSets()
    {
        Assert.Equal("NOT_FOUND", Reply<int, OrderError>.NotFoundError("m").Error!.Code);
        Assert.Equal(418, Reply<int, OrderError>.HttpError(418, "m").Error!.Status);
    }

    // Reply<int, string>.HttpError(...) and Reply<int, ApiError>.NotFoundError(...) intentionally do not compile:
    // each helper set exists only for error types that implement the matching interface.
}
