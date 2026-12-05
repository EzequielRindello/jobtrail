using JobTrail.Api.Models;

namespace JobTrail.Api.Contracts.Statistics;

// The numbers behind the Dashboard charts. Weeks start on Monday in the user's time zone, oldest first.
public record StatisticsResponse(
    IReadOnlyList<StatisticsResponse.WeekCount> ApplicationsPerWeek,
    StatisticsResponse.ResponseRateStats ResponseRate,
    IReadOnlyList<StatisticsResponse.StageDuration> AverageDaysPerStage,
    StatisticsResponse.SummaryStats Summary,
    StatisticsResponse.FunnelStats Funnel,
    IReadOnlyList<StatisticsResponse.ResumeVersionStats> ResumeVersions)
{
    public record WeekCount(DateOnly WeekStart, int Count);

    // Percentage is null when no application reached Applied yet, so the chart can show its empty state.
    // AverageDaysToFirstResponse is null when no application got an answer yet.
    public record ResponseRateStats(int AppliedCount, int RespondedCount, double? Percentage, double? AverageDaysToFirstResponse);

    // AverageDays is null when no application has left that stage yet.
    public record StageDuration(ApplicationStage Stage, double? AverageDays);

    // Counts by the stage each application is in now. Active = Applied or Interview.
    // AwaitingResponse = in Applied for StatisticsService.AwaitingAfterDays days or more without an answer.
    public record SummaryStats(int Total, int Saved, int Active, int Rejected, int AwaitingResponse);

    // Of the applications that reached Applied: how many got an answer, reached Interview and reached Offer afterwards.
    public record FunnelStats(int Applied, int Responded, int Interview, int Offer);

    // Response rate per resume version, for the applications that reached Applied. Version is null when none was set.
    public record ResumeVersionStats(string? Version, int Applied, int Responded, double? Percentage);
}
