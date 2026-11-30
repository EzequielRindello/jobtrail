using JobTrail.Api.Models;

namespace JobTrail.Api.Contracts.Reminders;

// A pending follow-up of one application. IsDue is true when the date is today or already passed,
// counted in the user's time zone.
public record ReminderResponse(Guid ApplicationId, string Title, string Company, ApplicationStage Stage, DateOnly FollowUpOn, bool IsDue);
