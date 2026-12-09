using ExceptionHandling.AspNetCore;
using ExceptionHandling.Reply;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ReplyType = ExceptionHandling.Reply.Reply;

namespace ExceptionHandling.Tests.Scenarios;

// Realistic usage scenarios for the Reply library: a small domain service that returns
// https://mirzaleka.medium.com/result-pattern-in-asp-net-core-build-your-own-api-error-handling-1a1e307bb813
// Reply / Reply<T>, consumed the way a controller would.

public sealed class Author
{
    public string Email { get; set; } = "";
}

public sealed class Blog
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
}

public sealed record BlogDTO(string? Title, string? Author);

public sealed class BlogService
{
    private readonly List<Blog> _blogs =
    [
        new() { Id = 1, Title = "First", Author = "ann@example.com" },
        new() { Id = 2, Title = "Second", Author = "ann@example.com" },
    ];

    private readonly List<Author> _authors = [new() { Email = "ann@example.com" }];

    public static ReplyType ValidateBlogID(int? id)
    {
        if (id is null) return ReplyType.ValidationError("Id is null!");
        if (id < 1) return ReplyType.ValidationError("Id is not within range!");
        return ReplyType.Success();
    }

    public Reply<Blog> GetBlogByID(int id)
    {
        var validateReply = ValidateBlogID(id);
        if (validateReply.IsFailure)
        {
            return Reply<Blog>.Failure(validateReply);
        }

        var blog = _blogs.FirstOrDefault(x => x.Id == id);
        return blog is null
            ? Reply<Blog>.NotFoundError($"Blog with id '{id}' was not found.")
            : Reply<Blog>.Success(blog);
    }

    public Reply<Blog> UpdateBlog(int id, BlogDTO? dto)
    {
        try
        {
            if (dto is null) return Reply<Blog>.ValidationError("DTO is null!");

            var existing = _blogs.FirstOrDefault(x => x.Id == id);
            if (existing is null) return Reply<Blog>.NotFoundError($"Blog with id '{id}' was not found.");
            if (existing.Author != dto.Author) return Reply<Blog>.ForbiddenError("You are not authorized to update this blog!");

            if (dto.Title == "boom") throw new Exception("Something went wrong!");

            existing.Title = dto.Title ?? existing.Title;
            return Reply<Blog>.Success(existing);
        }
        catch (Exception ex)
        {
            return Reply<Blog>.FatalError(ex, new { id, dto });
        }
    }

    public Reply<Author> GetAuthorByEmail(string email)
    {
        var author = _authors.FirstOrDefault(x => x.Email == email);
        return author is null
            ? Reply<Author>.NotFoundError($"Author with email '{email}' was not found!")
            : Reply<Author>.Success(author);
    }

    public Reply<List<Blog>> GetBlogsByAuthorEmail(string email)
    {
        var authorReply = GetAuthorByEmail(email);
        if (authorReply.IsFailure) return Reply<List<Blog>>.Failure(authorReply);

        return _blogs.Where(x => x.Author == email).ToList(); // implicit conversion to Reply<T>
    }

    public ReplyType SendWelcomeEmail(string receiver)
    {
        var authorReply = GetAuthorByEmail(receiver);
        return authorReply.IsFailure ? ReplyType.Failure(authorReply) : ReplyType.Success();
    }

    public Reply<Blog> CreateBlog(BlogDTO dto, string email)
    {
        var authorReply = GetAuthorByEmail(email);
        if (authorReply.IsFailure) return Reply<Blog>.Failure(authorReply);

        var blog = new Blog { Id = _blogs.Count + 1, Title = dto.Title ?? "", Author = authorReply.Value!.Email };
        _blogs.Add(blog);
        return blog; // implicit conversion to Reply<T>
    }
}

public class UsageScenarioTests
{
    private readonly BlogService _service = new();

    private sealed class BlogController : ControllerBase { }

    private static BlogController CreateController() => new()
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        ProblemDetailsFactory = new DefaultProblemDetailsFactory(Options.Create(new ApiBehaviorOptions()))
    };

    [Fact]
    public void GetBlog_Existing_ReturnsValue()
    {
        var reply = _service.GetBlogByID(1);

        Assert.True(reply.IsSuccess);
        Assert.Equal("First", reply.Value!.Title);
    }

    [Fact]
    public void GetBlog_Missing_ReturnsNotFound()
    {
        var reply = _service.GetBlogByID(99);

        Assert.Equal(404, reply.Error!.StatusCode);
        Assert.Equal("Blog with id '99' was not found.", reply.Error.Message);
    }

    [Fact]
    public void UpdateBlog_NullDto_ReturnsValidationError()
    {
        Assert.Equal(400, _service.UpdateBlog(1, null).Error!.StatusCode);
    }

    [Fact]
    public void UpdateBlog_MissingBlog_ReturnsNotFound()
    {
        Assert.Equal(404, _service.UpdateBlog(99, new BlogDTO("t", "ann@example.com")).Error!.StatusCode);
    }

    [Fact]
    public void UpdateBlog_DifferentAuthor_ReturnsForbidden()
    {
        Assert.Equal(403, _service.UpdateBlog(1, new BlogDTO("t", "eve@example.com")).Error!.StatusCode);
    }

    [Fact]
    public void UpdateBlog_Valid_ReturnsUpdatedBlog()
    {
        var reply = _service.UpdateBlog(1, new BlogDTO("Renamed", "ann@example.com"));

        Assert.True(reply.IsSuccess);
        Assert.Equal("Renamed", reply.Value!.Title);
    }

    [Fact]
    public void UpdateBlog_ThrowingOperation_BecomesFatalReplyWithPayload()
    {
        var reply = _service.UpdateBlog(1, new BlogDTO("boom", "ann@example.com"));

        Assert.Equal(500, reply.Error!.StatusCode);
        Assert.Equal("FatalError", reply.Error.Title);
        Assert.Equal("Something went wrong!", reply.Error.Message);
        Assert.NotNull(reply.Error.Payload); // original request travels with the error
    }

    [Fact]
    public void GetBlogsByAuthor_ReturnsListOrPropagatesNotFound()
    {
        Assert.Equal(2, _service.GetBlogsByAuthorEmail("ann@example.com").Value!.Count);
        Assert.Equal(404, _service.GetBlogsByAuthorEmail("nobody@example.com").Error!.StatusCode);
    }

    [Theory]
    [InlineData(null, "Id is null!")]
    [InlineData(0, "Id is not within range!")]
    public void ValidationReply_CanBeConvertedToReplyOfT_KeepingTheError(int? id, string message)
    {
        var validate = BlogService.ValidateBlogID(id);
        var reply = Reply<Blog>.Failure(validate);

        Assert.Equal(400, reply.Error!.StatusCode);
        Assert.Equal(message, reply.Error.Message);
    }

    [Fact]
    public void GetBlog_InvalidId_ReturnsValidationErrorFromValidator()
    {
        var reply = _service.GetBlogByID(0);

        Assert.Equal("Id is not within range!", reply.Error!.Message);
        Assert.Equal(400, reply.Error.StatusCode);
    }

    [Fact]
    public void ReplyOfT_FailureCanBePassedToPlainReply()
    {
        Assert.True(_service.SendWelcomeEmail("ann@example.com").IsSuccess);

        var failed = _service.SendWelcomeEmail("nobody@example.com");
        Assert.Equal(404, failed.Error!.StatusCode);
    }

    [Fact]
    public void ReplyOfK_FailureCanBePassedToReplyOfT()
    {
        var failed = _service.CreateBlog(new BlogDTO("t", null), "nobody@example.com");
        Assert.Equal(404, failed.Error!.StatusCode);

        var created = _service.CreateBlog(new BlogDTO("New", null), "ann@example.com");
        Assert.Equal("New", created.Value!.Title);
    }

    [Fact]
    public void Controller_ToActionResultAndToIActionResult_MapReplies()
    {
        var controller = CreateController();

        var ok = _service.GetBlogByID(1).ToActionResult(controller);
        Assert.IsType<OkObjectResult>(ok.Result);

        var notFound = _service.GetBlogByID(99).ToIActionResult(controller);
        Assert.Equal(404, Assert.IsType<ObjectResult>(notFound).StatusCode);
    }

    [Fact]
    public void Controller_FailureProblemDetails_CarryPayload()
    {
        var reply = _service.UpdateBlog(1, new BlogDTO("boom", "ann@example.com"));

        var result = reply.ToIActionResult(CreateController());

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result).Value);
        Assert.Equal(500, problem.Status);
        Assert.True(problem.Extensions.ContainsKey("payload"));
    }

    [Fact]
    public async Task GlobalExceptionHandler_ReturnsSanitizedProblemDetails()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/blog/1";
        context.Response.Body = new MemoryStream();
        var handler = new GlobalExceptionsHandler(NullLogger<GlobalExceptionsHandler>.Instance);

        var handled = await handler.TryHandleAsync(context, new Exception("secret connection string"), default);

        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("secret", body);
        Assert.Contains("traceId", body);
    }

    [Fact]
    public void AddReplyExceptionHandling_RegistersHandler()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddReplyExceptionHandling();

        using var provider = services.BuildServiceProvider();

        Assert.Contains(provider.GetServices<IExceptionHandler>(), h => h is GlobalExceptionsHandler);
    }
}
