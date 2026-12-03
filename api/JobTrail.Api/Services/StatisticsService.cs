using JobTrail.Api.Contracts.Statistics;
using JobTrail.Api.Data;
using JobTrail.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace JobTrail.Api.Services;

// Application statistics for the Dashboard: applications per week, response rate, average days per stage,
// a summary of the current stages, the Applied -> Offer funnel and the response rate per resume version.
// Everything is counted from the user's own applications and their stage history.
public class StatisticsService
{
    #region Consts

    public const int WeekCount = 8;

    // An application still in Applied after this many days counts as awaiting a response.
    public const int AwaitingAfterDays = 14;

    private static readonly ApplicationStage[] ResponseStages =
    [
        ApplicationStage.Interview,
        ApplicationStage.Offer,
        ApplicationStage.Rejected,
    ];

    #endregion

    #region Models

    private record ApplicationRow(Guid Id, ApplicationStage Stage, string? ResumeVersion);

    // What happened to one application, read from its stage history once and shared by every statistic.
    private record Outcome(
        ApplicationStage Stage,
        string? ResumeVersion,
        bool Applied,
        bool Responded,
        bool Interview,
        bool Offer,
        double? DaysToFirstResponse,
        DateTimeOffset? EnteredCurrentStageAt);

    #endregion

    #region Constructor

    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly ClientTimeZone _clientTimeZone;

    public StatisticsService(AppDbContext db, TimeProvider timeProvider, ClientTimeZone clientTimeZone)
    {
        _db = db;
        _timeProvider = timeProvider;
        _clientTimeZone = clientTimeZone;
    }

    #endregion

    #region Query

    public async Task<StatisticsResponse> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var today = _clientTimeZone.ToLocalDate(now);
        var firstWeekStart = GetWeekStart(today).AddDays(-7 * (WeekCount - 1));
        var lastWeekEnd = GetWeekStart(today).AddDays(6);

        var appliedDates = await _db.Applications
            .Where(a => a.UserId == userId && a.AppliedOn >= firstWeekStart && a.AppliedOn <= lastWeekEnd)
            .Select(a => a.AppliedOn!.Value)
            .ToListAsync(cancellationToken);

        var applications = await _db.Applications
            .Where(a => a.UserId == userId)
            .Select(a => new ApplicationRow(a.Id, a.Stage, a.ResumeVersion))
            .ToListAsync(cancellationToken);

        var stageChanges = await _db.Applications
            .Where(a => a.UserId == userId)
            .SelectMany(a => a.StageChanges)
            .ToListAsync(cancellationToken);

        var historyByApplication = stageChanges
            .GroupBy(c => c.ApplicationId)
            .ToDictionary(g => g.Key, g => g.OrderBy(c => c.ChangedAt).ThenBy(c => c.Id).ToList());

        var outcomes = applications
            .Select(a => GetOutcome(a, historyByApplication.GetValueOrDefault(a.Id, [])))
            .ToList();

        return new StatisticsResponse(
            CountPerWeek(appliedDates, firstWeekStart),
            CalculateResponseRate(outcomes),
            CalculateAverageDays(historyByApplication.Values),
            CalculateSummary(outcomes, now),
            CalculateFunnel(outcomes),
            CalculateResumeVersions(outcomes));
    }

    #endregion

    #region Private Helpers

    // Reads one history (oldest first). Responded, Interview and Offer only count when they happen after Applied.
    private static Outcome GetOutcome(ApplicationRow application, List<ApplicationStageChange> history)
    {
        var appliedIndex = history.FindIndex(c => c.ToStage == ApplicationStage.Applied);
        var enteredCurrentStageAt = history.Count == 0 ? (DateTimeOffset?)null : history[^1].ChangedAt;

        if (appliedIndex < 0)
        {
            return new Outcome(application.Stage, application.ResumeVersion, false, false, false, false, null, enteredCurrentStageAt);
        }

        var afterApplied = history.Skip(appliedIndex + 1).ToList();
        var firstResponse = afterApplied.FirstOrDefault(c => ResponseStages.Contains(c.ToStage));
        double? daysToFirstResponse = firstResponse == null ? null : (firstResponse.ChangedAt - history[appliedIndex].ChangedAt).TotalDays;

        return new Outcome(
            application.Stage,
            application.ResumeVersion,
            true,
            firstResponse != null,
            afterApplied.Any(c => c.ToStage == ApplicationStage.Interview),
            afterApplied.Any(c => c.ToStage == ApplicationStage.Offer),
            daysToFirstResponse,
            enteredCurrentStageAt);
    }

    // One entry per week, including the empty ones, so the bar chart always has 8 bars.
    private static List<StatisticsResponse.WeekCount> CountPerWeek(List<DateOnly> appliedDates, DateOnly firstWeekStart)
    {
        return Enumerable.Range(0, WeekCount)
            .Select(i => firstWeekStart.AddDays(7 * i))
            .Select(weekStart => new StatisticsResponse.WeekCount(weekStart, appliedDates.Count(d => GetWeekStart(d) == weekStart)))
            .ToList();
    }

    // Responded = reached Applied and later moved to Interview, Offer or Rejected.
    private static StatisticsResponse.ResponseRateStats CalculateResponseRate(List<Outcome> outcomes)
    {
        var applied = outcomes.Count(o => o.Applied);
        var responded = outcomes.Count(o => o.Responded);
        var responseDays = outcomes.Where(o => o.DaysToFirstResponse != null).Select(o => o.DaysToFirstResponse!.Value).ToList();
        double? averageDays = responseDays.Count == 0 ? null : Math.Round(responseDays.Average(), 1);

        return new StatisticsResponse.ResponseRateStats(applied, responded, Percentage(responded, applied), averageDays);
    }

    // A stage lasts from the change that entered it to the next change. The current stage has no end yet, so it is skipped.
    private static List<StatisticsResponse.StageDuration> CalculateAverageDays(IEnumerable<List<ApplicationStageChange>> histories)
    {
        var durations = histories
            .SelectMany(history => history.Zip(history.Skip(1), (entered, left) => new
            {
                Stage = entered.ToStage,
                Days = (left.ChangedAt - entered.ChangedAt).TotalDays,
            }))
            .ToList();

        return Enum.GetValues<ApplicationStage>()
            .Select(stage =>
            {
                var days = durations.Where(d => d.Stage == stage).Select(d => d.Days).ToList();
                double? average = days.Count == 0 ? null : Math.Round(days.Average(), 1);
                return new StatisticsResponse.StageDuration(stage, average);
            })
            .ToList();
    }

    private static StatisticsResponse.SummaryStats CalculateSummary(List<Outcome> outcomes, DateTimeOffset now)
    {
        var awaitingSince = now.AddDays(-AwaitingAfterDays);

        return new StatisticsResponse.SummaryStats(
            outcomes.Count,
            outcomes.Count(o => o.Stage == ApplicationStage.Saved),
            outcomes.Count(o => o.Stage == ApplicationStage.Applied || o.Stage == ApplicationStage.Interview),
            outcomes.Count(o => o.Stage == ApplicationStage.Rejected),
            outcomes.Count(o => o.Stage == ApplicationStage.Applied && o.EnteredCurrentStageAt <= awaitingSince));
    }

    private static StatisticsResponse.FunnelStats CalculateFunnel(List<Outcome> outcomes)
    {
        return new StatisticsResponse.FunnelStats(
            outcomes.Count(o => o.Applied),
            outcomes.Count(o => o.Responded),
            outcomes.Count(o => o.Interview),
            outcomes.Count(o => o.Offer));
    }

    // Most used version first; ties by name so the order never changes between requests.
    private static List<StatisticsResponse.ResumeVersionStats> CalculateResumeVersions(List<Outcome> outcomes)
    {
        return outcomes
            .Where(o => o.Applied)
            .GroupBy(o => string.IsNullOrWhiteSpace(o.ResumeVersion) ? null : o.ResumeVersion.Trim())
            .Select(g =>
            {
                var applied = g.Count();
                var responded = g.Count(o => o.Responded);
                return new StatisticsResponse.ResumeVersionStats(g.Key, applied, responded, Percentage(responded, applied));
            })
            .OrderByDescending(v => v.Applied)
            .ThenBy(v => v.Version == null)
            .ThenBy(v => v.Version, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static double? Percentage(int part, int total)
    {
        if (total == 0)
        {
            return null;
        }

        return Math.Round(100.0 * part / total, 1);
    }

    private static DateOnly GetWeekStart(DateOnly day)
    {
        var daysSinceMonday = ((int)day.DayOfWeek + 6) % 7;
        return day.AddDays(-daysSinceMonday);
    }

    #endregion
}
