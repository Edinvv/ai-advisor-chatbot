namespace AiAdvisor.Application.Conversations.Dtos;

public record ConversationDto(
    Guid Id,
    string Title,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
