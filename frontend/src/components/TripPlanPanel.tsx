import { useConversation } from '../context/ConversationContext'

interface DayPlan {
  day: number
  title: string
  activities?: string[]
}

function parseJson<T>(json: string | null): T | null {
  if (!json) return null
  try {
    return JSON.parse(json) as T
  } catch {
    return null
  }
}

export function TripPlanPanel() {
  const { tripPlan } = useConversation()

  const interests = parseJson<string[]>(tripPlan?.interestsJson ?? null)
  const dayPlans = parseJson<DayPlan[]>(tripPlan?.dayPlansJson ?? null)

  const hasContent =
    tripPlan &&
    (tripPlan.destination ||
      tripPlan.startDate ||
      tripPlan.endDate ||
      tripPlan.budgetUsd != null ||
      (interests && interests.length > 0) ||
      (dayPlans && dayPlans.length > 0) ||
      tripPlan.notes)

  return (
    <aside className="trip-plan-panel">
      <h2 className="trip-plan-heading">Trip Plan</h2>

      {!hasContent && (
        <p className="trip-plan-empty">
          Your trip plan will appear here as you chat with the advisor.
        </p>
      )}

      {tripPlan?.destination && (
        <section className="trip-plan-section">
          <h3 className="trip-plan-label">Destination</h3>
          <p className="trip-plan-value">{tripPlan.destination}</p>
        </section>
      )}

      {(tripPlan?.startDate || tripPlan?.endDate) && (
        <section className="trip-plan-section">
          <h3 className="trip-plan-label">Dates</h3>
          <p className="trip-plan-value">
            {tripPlan.startDate ?? '?'} → {tripPlan.endDate ?? '?'}
          </p>
        </section>
      )}

      {tripPlan?.budgetUsd != null && (
        <section className="trip-plan-section">
          <h3 className="trip-plan-label">Budget</h3>
          <p className="trip-plan-value">
            ${Number(tripPlan.budgetUsd).toLocaleString()} USD
          </p>
        </section>
      )}

      {interests && interests.length > 0 && (
        <section className="trip-plan-section">
          <h3 className="trip-plan-label">Interests</h3>
          <ul className="trip-plan-tags">
            {interests.map((interest, i) => (
              <li key={i} className="trip-plan-tag">{interest}</li>
            ))}
          </ul>
        </section>
      )}

      {dayPlans && dayPlans.length > 0 && (
        <section className="trip-plan-section">
          <h3 className="trip-plan-label">Day Plans</h3>
          <div className="day-plans">
            {dayPlans.map((day, i) => (
              <div key={i} className="day-plan">
                <p className="day-plan-title">Day {day.day}: {day.title}</p>
                {day.activities && day.activities.length > 0 && (
                  <ul className="day-plan-activities">
                    {day.activities.map((activity, j) => (
                      <li key={j}>{activity}</li>
                    ))}
                  </ul>
                )}
              </div>
            ))}
          </div>
        </section>
      )}

      {tripPlan?.notes && (
        <section className="trip-plan-section">
          <h3 className="trip-plan-label">Notes</h3>
          <p className="trip-plan-value">{tripPlan.notes}</p>
        </section>
      )}
    </aside>
  )
}
