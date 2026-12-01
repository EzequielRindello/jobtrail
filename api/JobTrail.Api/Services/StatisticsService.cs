using JobTrail.Api.Contracts.Statistics;
using JobTrail.Api.Data;
using JobTrail.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace JobTrail.Api.Services;

// Application statistics for the Dashboard: applications per week, response rate and average days per stage.
// Everything is counted from the user's own applications and their stage history.
public class StatisticsService
{
    #region Consts

    public const int WeekCount = 8;

    private static readonly ApplicationStage[] ResponseStages =
    [
        ApplicationStage.Interview,
        ApplicationStage.Offer,
        ApplicationStage.Rejected,
    ];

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
        var today = _clientTimeZone.ToLocalDate(_timeProvider.GetUtcNow());
        var firstWeekStart = GetWeekStart(today).AddDays(-7 * (WeekCount - 1));
        var lastWeekEnd = GetWeekStart(today).AddDays(6);

        var appliedDates = await _db.Applications
            .Where(a => a.UserId == userId && a.AppliedOn >= firstWeekStart && a.AppliedOn <= lastWeekEnd)
            .Select(a => a.AppliedOn!.Value)
            .ToListAsync(cancellationToken);

        var stageChanges = await _db.Applications
            .Where(a => a.UserId == userId)
            .SelectMany(a => a.StageChanges)
            .ToListAsync(cancellationToken);

        var historyByApplication = stageChanges
            .GroupBy(c => c.ApplicationId)
            .Select(g => g.OrderBy(c => c.ChangedAt).ThenBy(c => c.Id).ToList())
            .ToList();

        return new StatisticsResponse(
            CountPerWeek(appliedDates, firstWeekStart),
            CalculateResponseRate(historyByApplication),
            CalculateAverageDays(historyByApplication));
    }

    #endregion

    #region Private Helpers

    // One entry per week, including the empty ones, so the bar chart always has 8 bars.
    private static List<StatisticsResponse.WeekCount> CountPerWeek(List<DateOnly> appliedDates, DateOnly firstWeekStart)
    {
        return Enumerable.Range(0, WeekCount)
            .Select(i => firstWeekStart.AddDays(7 * i))
            .Select(weekStart => new StatisticsResponse.WeekCount(weekStart, appliedDates.Count(d => GetWeekStart(d) == weekStart)))
            .ToList();
    }

    // Responded = reached Applied and later moved to Interview, Offer or Rejected.
    private static StatisticsResponse.ResponseRateStats CalculateResponseRate(List<List<ApplicationStageChange>> historyByApplication)
    {
        var applied = 0;
        var responded = 0;

        foreach (var history in historyByApplication)
        {
            var appliedIndex = history.FindIndex(c => c.ToStage == ApplicationStage.Applied);
            if (appliedIndex < 0)
            {
                continue;
            }

            applied++;
            if (history.Skip(appliedIndex + 1).Any(c => ResponseStages.Contains(c.ToStage)))
            {
                responded++;
            }
        }

        double? percentage = applied == 0 ? null : Math.Round(100.0 * responded / applied, 1);
        return new StatisticsResponse.ResponseRateStats(applied, responded, percentage);
    }

    // A stage lasts from the change that entered it to the next change. The current stage has no end yet, so it is skipped.
    private static List<StatisticsResponse.StageDuration> CalculateAverageDays(List<List<ApplicationStageChange>> historyByApplication)
    {
        var durations = historyByApplication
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

    private static DateOnly GetWeekStart(DateOnly day)
    {
        var daysSinceMonday = ((int)day.DayOfWeek + 6) % 7;
        return day.AddDays(-daysSinceMonday);
    }

    #endregion
}
