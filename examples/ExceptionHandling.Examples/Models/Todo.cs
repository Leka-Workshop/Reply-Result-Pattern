namespace ExceptionHandling.Examples.Models;

/// <summary>Successful response of the Todo examples.</summary>
public class Todo
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly PublishDate { get; set; }
    public int AuthorId { get; set; }
}

public sealed record CreateTodoRequest(string Title, string Description, int AuthorId);
