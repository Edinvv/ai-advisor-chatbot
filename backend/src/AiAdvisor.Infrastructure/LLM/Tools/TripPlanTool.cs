using System.Text.Json;
using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Infrastructure.LLM.Tools;

public sealed class TripPlanTool(IAppDbContext db)
{
    public async Task<string> UpdateAsync(
        Guid conversationId, string arguments, CancellationToken ct = default)
    {
        using var doc = JsonDocument.Parse(arguments);
        var args = doc.RootElement;

        // Find existing plan or create a new one (upsert)
        var plan = await db.TripPlans
            .FirstOrDefaultAsync(p => p.ConversationId == conversationId, ct);

        if (plan is null)
        {
            plan = new TripPlan { Id = Guid.NewGuid(), ConversationId = conversationId };
            db.TripPlans.Add(plan);
        }

        // Only update fields the AI actually provided — preserve everything else
        if (args.TryGetProperty("destination", out var dest) && dest.ValueKind != JsonValueKind.Null)
            plan.Destination = dest.GetString();

        if (args.TryGetProperty("start_date", out var startDate) && startDate.ValueKind != JsonValueKind.Null)
            plan.StartDate = startDate.GetString();

        if (args.TryGetProperty("end_date", out var endDate) && endDate.ValueKind != JsonValueKind.Null)
            plan.EndDate = endDate.GetString();

        if (args.TryGetProperty("budget_usd", out var budget) && budget.ValueKind == JsonValueKind.Number)
            plan.BudgetUsd = (decimal)budget.GetDouble();

        // Arrays — GetRawText() returns the JSON string as-is, which is exactly what the column stores
        if (args.TryGetProperty("interests", out var interests) && interests.ValueKind == JsonValueKind.Array)
            plan.InterestsJson = interests.GetRawText();

        if (args.TryGetProperty("day_plans", out var dayPlans) && dayPlans.ValueKind == JsonValueKind.Array)
            plan.DayPlansJson = dayPlans.GetRawText();

        if (args.TryGetProperty("notes", out var notes) && notes.ValueKind != JsonValueKind.Null)
            plan.Notes = notes.GetString();

        plan.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        return "Trip plan updated successfully.";
    }
}
