namespace AiAdvisor.Domain.Entities;

public class SystemPromptConfig
{
    /// <summary>
    /// Always 1 — this is a singleton row. There is exactly one system prompt in the app.
    /// </summary>
    public int Id { get; set; } = 1;

    public string Content { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
