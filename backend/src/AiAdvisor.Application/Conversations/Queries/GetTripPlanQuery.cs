using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Application.Conversations.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Application.Conversations.Queries;

public record GetTripPlanQuery(Guid ConversationId) : IRequest<TripPlanDto?>;

public class GetTripPlanHandler(IAppDbContext db)
    : IRequestHandler<GetTripPlanQuery, TripPlanDto?>
{
    public async Task<TripPlanDto?> Handle(
        GetTripPlanQuery request,
        CancellationToken cancellationToken)
    {
        var plan = await db.TripPlans
            .FirstOrDefaultAsync(p => p.ConversationId == request.ConversationId, cancellationToken);

        if (plan is null)
            return null;

        return new TripPlanDto(
            plan.Id,
            plan.ConversationId,
            plan.Destination,
            plan.StartDate,
            plan.EndDate,
            plan.BudgetUsd,
            plan.InterestsJson,
            plan.DayPlansJson,
            plan.Notes,
            plan.UpdatedAt);
    }
}
