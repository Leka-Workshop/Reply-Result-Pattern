using ExceptionHandling.Error;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Tests;

public class ReplyHttpPayloadErrorHelperTests
{
    private sealed record ApiError(int Status, string Title, string Message, string Id) : IReplyHttpPayloadError<ApiError, string>
    {
        public static ApiError HttpError(int statusCode, string title, string message, string payload) =>
            new(statusCode, title, message, payload);
    }

    [Fact]
    public void HttpError_PassesNormalizedStatusTitleMessageAndPayload()
    {
        var error = Reply<int, ApiError>.HttpError(429, "slow down", "C-1").Error!;

        Assert.Equal(429, error.Status);
        Assert.Equal("Too Many Requests", error.Title);
        Assert.Equal("slow down", error.Message);
        Assert.Equal("C-1", error.Id);
    }

    [Fact]
    public void HttpError_UnsupportedStatus_FallsBackTo500()
    {
        var error = Reply<int, ApiError>.HttpError(299, "x", "C-1").Error!;

        Assert.Equal(500, error.Status);
        Assert.Equal("Internal Server Error", error.Title);
    }
}
