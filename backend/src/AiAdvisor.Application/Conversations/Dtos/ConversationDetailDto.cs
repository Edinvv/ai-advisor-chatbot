namespace AiAdvisor.Application.Conversations.Dtos;

public record ConversationDetailDto(
    Guid Id,
    string Title,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<MessageDto> Messages
);
