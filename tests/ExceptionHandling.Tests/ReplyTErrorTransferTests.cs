using ExceptionHandling.Reply;

namespace ExceptionHandling.Tests;

public class ReplyTErrorTransferTests
{
    private sealed record Err(string Code);

    [Fact]
    public void Failure_FromReplyOfOtherValueType_CarriesTheSameError()
    {
        var error = new Err("X");
        var source = Reply<int, Err>.Failure(error);

        var transferred = Reply<string, Err>.Failure(source);

        Assert.True(transferred.IsFailure);
        Assert.Same(error, transferred.Error);
    }

    [Fact]
    public void Failure_FromSuccessfulReply_Throws()
    {
        var source = Reply<int, Err>.Success(1);

        Assert.Throws<InvalidOperationException>(() => Reply<string, Err>.Failure(source));
    }

    [Fact]
    public void Failure_FromNull_Throws() =>
        Assert.Throws<ArgumentNullException>(() => Reply<string, Err>.Failure((Reply<int, Err>)null!));

    private sealed record Other(string Reason);

    [Fact]
    public void Failure_WithMapper_TranslatesTheErrorOfAnotherModel()
    {
        var source = Reply<int, Other>.Failure(new Other("stock"));

        var transferred = Reply<string, Err>.Failure(source, o => new Err(o.Reason.ToUpperInvariant()));

        Assert.Equal("STOCK", transferred.Error!.Code);
    }

    [Fact]
    public void Failure_WithMapper_FromSuccessfulReply_Throws()
    {
        var source = Reply<int, Other>.Success(1);

        Assert.Throws<InvalidOperationException>(() => Reply<string, Err>.Failure(source, o => new Err(o.Reason)));
    }

    [Fact]
    public void Failure_WithMapper_NullMapper_Throws()
    {
        var source = Reply<int, Other>.Failure(new Other("x"));

        Assert.Throws<ArgumentNullException>(() => Reply<string, Err>.Failure(source, null!));
    }
}
