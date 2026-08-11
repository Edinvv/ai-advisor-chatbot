namespace AiAdvisor.Application.Conversations.Dtos;

public record MessageDto(
    Guid Id,
    string Role,
    string ContentJson,
    DateTime CreatedAt
);
