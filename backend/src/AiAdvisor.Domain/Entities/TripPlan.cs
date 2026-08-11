namespace AiAdvisor.Domain.Entities;

public class TripPlan
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }

    public string? Destination { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public decimal? BudgetUsd { get; set; }

    /// <summary>
    /// JSON array of interest strings, e.g. ["history", "food", "hiking"].
    /// </summary>
    public string? InterestsJson { get; set; }

    /// <summary>
    /// JSON array of day plans: [{day, title, activities:[]}].
    /// Stored as JSON to avoid a separate table for a simple nested list.
    /// </summary>
    public string? DayPlansJson { get; set; }

    public string? Notes { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation property
    public Conversation Conversation { get; set; } = null!;
}
