using JobTrail.Api.Models;

namespace JobTrail.Api.Contracts.Statistics;

// The numbers behind the Dashboard charts. Weeks start on Monday in the user's time zone, oldest first.
public record StatisticsResponse(
    IReadOnlyList<StatisticsResponse.WeekCount> ApplicationsPerWeek,
    StatisticsResponse.ResponseRateStats ResponseRate,
    IReadOnlyList<StatisticsResponse.StageDuration> AverageDaysPerStage)
{
    public record WeekCount(DateOnly WeekStart, int Count);

    // Percentage is null when no application reached Applied yet, so the chart can show its empty state.
    public record ResponseRateStats(int AppliedCount, int RespondedCount, double? Percentage);

    // AverageDays is null when no application has left that stage yet.
    public record StageDuration(ApplicationStage Stage, double? AverageDays);
}
