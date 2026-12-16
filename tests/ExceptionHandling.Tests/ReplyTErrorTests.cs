using ExceptionHandling.Error;
using ExceptionHandling.Reply;

namespace ExceptionHandling.Tests;

public class ReplyTErrorTests
{
    private sealed record OrderError(string Code, int Line);
    private sealed record ApiError(string Message);

    private static Reply<int, OrderError> Ok(int v) => Reply<int, OrderError>.Success(v);
    private static Reply<int, OrderError> Fail() => Reply<int, OrderError>.Failure(new OrderError("E1", 3));

    [Fact]
    public void Success_HoldsValueAndNoError()
    {
        var reply = Ok(5);

        Assert.True(reply.IsSuccess);
        Assert.False(reply.IsFailure);
        Assert.Equal(5, reply.Value);
        Assert.Null(reply.Error);
    }

    [Fact]
    public void Failure_HoldsTypedErrorAndNoValue()
    {
        var reply = Fail();

        Assert.True(reply.IsFailure);
        Assert.Equal(new OrderError("E1", 3), reply.Error);
        Assert.Equal(0, reply.Value);
    }

    [Fact]
    public void Failure_NullError_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Reply<int, OrderError>.Failure(null!));
    }

    [Fact]
    public void ImplicitOperator_WrapsValueAsSuccess()
    {
        Reply<string, OrderError> reply = "hello";

        Assert.True(reply.IsSuccess);
        Assert.Equal("hello", reply.Value);
    }

    [Fact]
    public void Match_PicksTheMatchingBranch()
    {
        Assert.Equal("ok 5", Ok(5).Match(v => $"ok {v}", e => $"fail {e.Code}"));
        Assert.Equal("fail E1", Fail().Match(v => $"ok {v}", e => $"fail {e.Code}"));
    }

    [Fact]
    public void Map_TransformsValue_AndPassesFailureThrough()
    {
        Assert.Equal("10", Ok(5).Map(v => (v * 2).ToString()).Value);

        var failed = Fail().Map(v => v.ToString());
        Assert.True(failed.IsFailure);
        Assert.Equal("E1", failed.Error!.Code);
    }

    [Fact]
    public void Map_DoesNotInvokeFunctionOnFailure()
    {
        var called = false;

        Fail().Map(v => { called = true; return v; });

        Assert.False(called);
    }

    [Fact]
    public void Bind_ChainsReplies_AndShortCircuitsOnFailure()
    {
        var chained = Ok(5).Bind(v => Reply<int, OrderError>.Success(v + 1));
        Assert.Equal(6, chained.Value);

        var failedInside = Ok(5).Bind(_ => Fail());
        Assert.Equal("E1", failedInside.Error!.Code);

        var called = false;
        var skipped = Fail().Bind(v => { called = true; return Ok(v); });
        Assert.False(called);
        Assert.True(skipped.IsFailure);
    }

    [Fact]
    public void MapError_TranslatesError_AndKeepsValueOnSuccess()
    {
        var api = Fail().MapError(e => new ApiError($"{e.Code}@{e.Line}"));
        Assert.Equal(new ApiError("E1@3"), api.Error);

        var ok = Ok(5).MapError(e => new ApiError(e.Code));
        Assert.True(ok.IsSuccess);
        Assert.Equal(5, ok.Value);
    }

    [Fact]
    public void NullDelegates_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => Ok(1).Match<int>(null!, _ => 0));
        Assert.Throws<ArgumentNullException>(() => Ok(1).Match(_ => 0, null!));
        Assert.Throws<ArgumentNullException>(() => Ok(1).Map<int>(null!));
        Assert.Throws<ArgumentNullException>(() => Ok(1).Bind<int>(null!));
        Assert.Throws<ArgumentNullException>(() => Ok(1).MapError<ApiError>(null!));
    }

    // ---- Bridges between Reply<T> and Reply<T, IError> ----

    [Fact]
    public void ReplyOfT_ConvertsToTypedReply_Success()
    {
        Reply<int, IError> typed = Reply<int>.Success(7);

        Assert.True(typed.IsSuccess);
        Assert.Equal(7, typed.Value);
    }

    [Fact]
    public void ReplyOfT_ConvertsToTypedReply_FailureKeepsSameError()
    {
        var source = Reply<int>.NotFoundError("missing");

        Reply<int, IError> typed = source;

        Assert.True(typed.IsFailure);
        Assert.Same(source.Error, typed.Error);
    }

    [Fact]
    public void TypedReply_ConvertsBackToReplyOfT()
    {
        Reply<int> ok = Reply<int, IError>.Success(7);
        Assert.True(ok.IsSuccess);
        Assert.Equal(7, ok.Value);

        var source = Reply<int>.ConflictError("dup");
        Reply<int> back = (Reply<int, IError>)source;
        Assert.Same(source.Error, back.Error);
        Assert.Equal(409, back.Error!.StatusCode);
    }

    [Fact]
    public void ReplyOfT_CanUseComposition_ViaTheBridge()
    {
        Reply<int, IError> typed = Reply<int>.Success(2);

        var mapped = typed.Map(v => v * 10);

        Assert.Equal(20, mapped.Value);
    }

    [Fact]
    public void Bridges_NullInput_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => { Reply<int, IError> _ = (Reply<int>)null!; });
        Assert.Throws<ArgumentNullException>(() => { Reply<int> _ = (Reply<int, IError>)null!; });
    }
}
