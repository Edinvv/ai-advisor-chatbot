namespace AiAdvisor.Application.Conversations.Dtos;

public record TripPlanDto(
    Guid Id,
    Guid ConversationId,
    string? Destination,
    string? StartDate,
    string? EndDate,
    decimal? BudgetUsd,
    string? InterestsJson,
    string? DayPlansJson,
    string? Notes,
    DateTime UpdatedAt);
