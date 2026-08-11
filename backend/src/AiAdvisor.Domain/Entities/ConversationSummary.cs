namespace AiAdvisor.Domain.Entities;

public class ConversationSummary
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }

    // Navigation property
    public Conversation Conversation { get; set; } = null!;
}
