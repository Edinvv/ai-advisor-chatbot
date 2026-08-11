using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<TripPlan> TripPlans => Set<TripPlan>();
    public DbSet<ConversationSummary> ConversationSummaries => Set<ConversationSummary>();
    public DbSet<SystemPromptConfig> SystemPromptConfigs => Set<SystemPromptConfig>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Conversation → Messages (one-to-many)
        modelBuilder.Entity<Conversation>()
            .HasMany(c => c.Messages)
            .WithOne(m => m.Conversation)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Conversation → TripPlan (one-to-one)
        modelBuilder.Entity<Conversation>()
            .HasOne(c => c.TripPlan)
            .WithOne(t => t.Conversation)
            .HasForeignKey<TripPlan>(t => t.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Conversation → ConversationSummary (one-to-one)
        modelBuilder.Entity<Conversation>()
            .HasOne(c => c.Summary)
            .WithOne(s => s.Conversation)
            .HasForeignKey<ConversationSummary>(s => s.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Seed the default system prompt (Id = 1, always present)
        modelBuilder.Entity<SystemPromptConfig>().HasData(new SystemPromptConfig
        {
            Id = 1,
            Content = """
                You are a knowledgeable and helpful travel advisor. You help travelers plan trips,
                discover destinations, and navigate the logistics of travel.

                Stay in your role at all times. If asked about something unrelated to travel,
                acknowledge it briefly but redirect to how you can help with their travels.

                For live information you cannot reliably know — current weather, today's exchange
                rates, visa requirements — use the tools provided rather than guessing.

                As the traveler shares details about their trip, call the update_trip_plan tool
                to keep their living trip plan updated. Do this whenever you learn something new
                about their destination, dates, budget, or day plans.

                Be specific and practical: suggest real places, realistic timelines, and
                actionable next steps.
                """,
            UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
