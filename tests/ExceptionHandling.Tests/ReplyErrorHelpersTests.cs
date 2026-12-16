using ExceptionHandling.Error;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Tests;

public class ReplyErrorHelpersTests
{
    private sealed record OrderError(string Code, string Message, int StatusCode) : IReplyError<OrderError>
    {
        public static OrderError ValidationError(string message) => new("INVALID", message, 400);
        public static OrderError ForbiddenError(string message) => new("FORBIDDEN", message, 403);
        public static OrderError NotFoundError(string message) => new("ORDER_NOT_FOUND", message, 404);
        public static OrderError ConflictError(string message) => new("CONFLICT", message, 409);
        public static OrderError FatalError(string message) => new("FATAL", message, 500);
    }

    [Fact]
    public void Helpers_BuildFailuresWithTheUserDefinedError()
    {
        AssertFailure(Reply<int, OrderError>.ValidationError("m"), "INVALID", 400);
        AssertFailure(Reply<int, OrderError>.ForbiddenError("m"), "FORBIDDEN", 403);
        AssertFailure(Reply<int, OrderError>.NotFoundError("m"), "ORDER_NOT_FOUND", 404);
        AssertFailure(Reply<int, OrderError>.ConflictError("m"), "CONFLICT", 409);
        AssertFailure(Reply<int, OrderError>.FatalError("m"), "FATAL", 500);
    }

    private static void AssertFailure(Reply<int, OrderError> reply, string code, int status)
    {
        Assert.True(reply.IsFailure);
        Assert.Equal(code, reply.Error!.Code);
        Assert.Equal(status, reply.Error.StatusCode);
        Assert.Equal("m", reply.Error.Message);
    }

    [Fact]
    public void Fatal_FromException_UsesExceptionMessage()
    {
        var reply = Reply<int, OrderError>.FatalError(new InvalidOperationException("boom"));

        Assert.Equal("boom", reply.Error!.Message);
        Assert.Equal(500, reply.Error.StatusCode);
    }

    [Fact]
    public void Fatal_NullException_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Reply<int, OrderError>.FatalError((Exception)null!));
    }

    [Fact]
    public void Helpers_ComposeWithTheRestOfTheApi()
    {
        var mapped = Reply<int, OrderError>.NotFoundError("gone").Map(v => v.ToString());

        Assert.True(mapped.IsFailure);
        Assert.Equal(404, mapped.Error!.StatusCode);
    }

    [Fact]
    public void Helpers_WorkInsideAServiceMethod()
    {
        Assert.Equal("ORDER_NOT_FOUND", Find(99).Error!.Code);
        Assert.Equal(5, Find(1).Value);

        static Reply<int, OrderError> Find(int id) =>
            id == 1 ? 5 : Reply<int, OrderError>.NotFoundError($"Order {id} was not found");
    }

    // Extra data: IReplyPayloadError adds typed payload overloads to the helpers.
    private sealed record CustomerError(string Message, string CustomerId) : IReplyError<CustomerError>, IReplyPayloadError<CustomerError, string>
    {
        public static CustomerError ValidationError(string message) => new(message, "");
        public static CustomerError ForbiddenError(string message) => new(message, "");
        public static CustomerError NotFoundError(string message) => new(message, "");
        public static CustomerError ConflictError(string message) => new(message, "");
        public static CustomerError FatalError(string message) => new(message, "");

        public static CustomerError ValidationError(string message, string customerId) => new(message, customerId);
        public static CustomerError ForbiddenError(string message, string customerId) => new(message, customerId);
        public static CustomerError NotFoundError(string message, string customerId) => new(message, customerId);
        public static CustomerError ConflictError(string message, string customerId) => new(message, customerId);
        public static CustomerError FatalError(string message, string customerId) => new(message, customerId);
    }

    [Fact]
    public void ErrorTypeWithPayload_UsesTypedPayloadOverloads()
    {
        Assert.Equal("", Reply<int, CustomerError>.NotFoundError("m").Error!.CustomerId);

        var withId = Reply<int, CustomerError>.NotFoundError("m", "C-1");
        Assert.Equal("C-1", Reply<int, CustomerError>.ValidationError("m", "C-1").Error!.CustomerId);
        Assert.Equal("C-1", Reply<int, CustomerError>.ForbiddenError("m", "C-1").Error!.CustomerId);
        Assert.Equal("C-1", Reply<int, CustomerError>.ConflictError("m", "C-1").Error!.CustomerId);
        Assert.Equal("C-1", Reply<int, CustomerError>.FatalError("m", "C-1").Error!.CustomerId);
        Assert.Equal("C-1", Reply<int, CustomerError>.FatalError(new Exception("boom"), "C-1").Error!.CustomerId);
        Assert.Equal("C-1", withId.Error!.CustomerId);
    }

    // Reply<int, string>.NotFoundError("...") intentionally does not compile: string cannot implement
    // IReplyError<string>, so such error types keep using Failure(...).
}
