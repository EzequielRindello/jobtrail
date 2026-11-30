using JobTrail.Api.Contracts.Reminders;
using JobTrail.Api.Data;
using JobTrail.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace JobTrail.Api.Services;

// Follow-up reminders. The date lives on the application (set in the add form or the details page);
// this service lists the pending ones and marks one as done.
public class ReminderService
{
    #region Constructor

    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly ClientTimeZone _clientTimeZone;

    public ReminderService(AppDbContext db, TimeProvider timeProvider, ClientTimeZone clientTimeZone)
    {
        _db = db;
        _timeProvider = timeProvider;
        _clientTimeZone = clientTimeZone;
    }

    #endregion

    #region Setup

    // Every pending reminder of the user, soonest first. Overdue ones stay due until they are marked done.
    public async Task<List<ReminderResponse>> SearchAsync(Guid userId, CancellationToken cancellationToken)
    {
        var today = _clientTimeZone.ToLocalDate(_timeProvider.GetUtcNow());

        return await _db.Applications
            .Where(a => a.UserId == userId && a.FollowUpOn != null && !a.FollowUpDone)
            .OrderBy(a => a.FollowUpOn)
            .ThenBy(a => a.Company)
            .ThenBy(a => a.Id)
            .Select(a => new ReminderResponse(a.Id, a.Title, a.Company, a.Stage, a.FollowUpOn!.Value, a.FollowUpOn <= today))
            .ToListAsync(cancellationToken);
    }

    public async Task MarkDoneAsync(Guid userId, Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await _db.Applications
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId && a.FollowUpOn != null, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Application not found.");

        application.FollowUpDone = true;
        application.UpdatedAt = GetNow();
        await _db.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Private Helpers

    // Same cut as ApplicationService.GetNow: PostgreSQL keeps microseconds, so the saved date reads back equal.
    private DateTimeOffset GetNow()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    #endregion
}
