using AiAdvisor.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<Conversation> Conversations { get; }
    DbSet<Message> Messages { get; }
    DbSet<TripPlan> TripPlans { get; }
    DbSet<ConversationSummary> ConversationSummaries { get; }
    DbSet<SystemPromptConfig> SystemPromptConfigs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
