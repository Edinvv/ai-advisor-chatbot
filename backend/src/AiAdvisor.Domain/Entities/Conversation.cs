namespace AiAdvisor.Domain.Entities;

public class Conversation
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public ICollection<Message> Messages { get; set; } = [];
    public TripPlan? TripPlan { get; set; }
    public ConversationSummary? Summary { get; set; }
}
