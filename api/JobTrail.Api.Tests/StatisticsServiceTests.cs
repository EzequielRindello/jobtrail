using JobTrail.Api.Contracts.Statistics;
using JobTrail.Api.Data;
using JobTrail.Api.Models;
using JobTrail.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Time.Testing;

namespace JobTrail.Api.Tests;

public class StatisticsServiceTests : IDisposable
{
    private const string Argentina = "America/Argentina/Buenos_Aires";

    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid SomeoneElse = Guid.NewGuid();

    // TestHelpers.Now is Tuesday Nov 10, 2026, so the current week starts Monday Nov 9 and the first of 8 on Sep 21.
    private static readonly DateOnly CurrentWeek = new(2026, 11, 9);
    private static readonly DateOnly FirstWeek = new(2026, 9, 21);

    private readonly AppDbContext db = TestHelpers.CreateDbContext();
    private readonly FakeTimeProvider clock = TestHelpers.CreateClock();
    private StatisticsService statisticsService;

    public StatisticsServiceTests()
    {
        statisticsService = CreateService(null);
    }

    public void Dispose()
    {
        db.Dispose();
    }

    [Fact]
    public async Task Get_NoData_ReturnsEmptyWeeksAndNoRates()
    {
        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        Assert.Equal(StatisticsService.WeekCount, statistics.ApplicationsPerWeek.Count);
        Assert.All(statistics.ApplicationsPerWeek, w => Assert.Equal(0, w.Count));
        Assert.Equal(0, statistics.ResponseRate.AppliedCount);
        Assert.Equal(0, statistics.ResponseRate.RespondedCount);
        Assert.Null(statistics.ResponseRate.Percentage);
        Assert.Equal(Enum.GetValues<ApplicationStage>(), statistics.AverageDaysPerStage.Select(s => s.Stage));
        Assert.All(statistics.AverageDaysPerStage, s => Assert.Null(s.AverageDays));
        Assert.Null(statistics.ResponseRate.AverageDaysToFirstResponse);
        Assert.Equal(new StatisticsResponse.SummaryStats(0, 0, 0, 0, 0), statistics.Summary);
        Assert.Equal(new StatisticsResponse.FunnelStats(0, 0, 0, 0), statistics.Funnel);
        Assert.Empty(statistics.ResumeVersions);
    }

    [Fact]
    public async Task Get_CountsMyApplicationsPerWeekInsideTheLastEightWeeks()
    {
        await AddApplicationAsync(Me, FirstWeek.AddDays(-1), (ApplicationStage.Applied, 0));
        await AddApplicationAsync(Me, FirstWeek, (ApplicationStage.Applied, 0));
        await AddApplicationAsync(Me, CurrentWeek, (ApplicationStage.Applied, 0));
        await AddApplicationAsync(Me, CurrentWeek.AddDays(6), (ApplicationStage.Applied, 0));
        await AddApplicationAsync(Me, CurrentWeek.AddDays(7), (ApplicationStage.Applied, 0));
        await AddApplicationAsync(Me, null, (ApplicationStage.Saved, 0));
        await AddApplicationAsync(SomeoneElse, CurrentWeek, (ApplicationStage.Applied, 0));

        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        Assert.Equal(Enumerable.Range(0, 8).Select(i => FirstWeek.AddDays(7 * i)), statistics.ApplicationsPerWeek.Select(w => w.WeekStart));
        Assert.Equal([1, 0, 0, 0, 0, 0, 0, 2], statistics.ApplicationsPerWeek.Select(w => w.Count));
    }

    [Theory]
    [InlineData(Argentina, "2026-11-09")]
    [InlineData(null, "2026-11-16")]
    public async Task Get_LateAtNight_StartsTheWeekInTheClientsTimeZone(string? timeZone, string expectedCurrentWeek)
    {
        // 22:00 on Sunday Nov 15 in Buenos Aires (UTC-3) is already Monday Nov 16 in UTC.
        statisticsService = CreateService(timeZone);
        clock.SetUtcNow(new DateTimeOffset(2026, 11, 16, 1, 0, 0, TimeSpan.Zero));

        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        Assert.Equal(DateOnly.Parse(expectedCurrentWeek), statistics.ApplicationsPerWeek[^1].WeekStart);
    }

    [Fact]
    public async Task Get_ResponseRate_CountsOnlyMyApplicationsThatReachedApplied()
    {
        await AddApplicationAsync(Me, CurrentWeek, (ApplicationStage.Saved, 0), (ApplicationStage.Applied, 1), (ApplicationStage.Interview, 5));
        await AddApplicationAsync(Me, CurrentWeek, (ApplicationStage.Applied, 0), (ApplicationStage.Rejected, 3));
        await AddApplicationAsync(Me, CurrentWeek, (ApplicationStage.Applied, 0));
        await AddApplicationAsync(Me, null, (ApplicationStage.Saved, 0));
        await AddApplicationAsync(Me, null, (ApplicationStage.Interview, 0));
        await AddApplicationAsync(SomeoneElse, CurrentWeek, (ApplicationStage.Applied, 0), (ApplicationStage.Offer, 2));

        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        Assert.Equal(3, statistics.ResponseRate.AppliedCount);
        Assert.Equal(2, statistics.ResponseRate.RespondedCount);
        Assert.Equal(66.7, statistics.ResponseRate.Percentage);
    }

    [Fact]
    public async Task Get_AverageDays_IgnoresTheCurrentStageAndOtherUsers()
    {
        await AddApplicationAsync(Me, CurrentWeek, (ApplicationStage.Saved, 0), (ApplicationStage.Applied, 2), (ApplicationStage.Interview, 12));
        await AddApplicationAsync(Me, CurrentWeek, (ApplicationStage.Applied, 0), (ApplicationStage.Interview, 4), (ApplicationStage.Offer, 10));
        await AddApplicationAsync(SomeoneElse, null, (ApplicationStage.Saved, 0), (ApplicationStage.Applied, 40));

        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        Assert.Equal([2.0, 7.0, 6.0, null, null], statistics.AverageDaysPerStage.Select(s => s.AverageDays));
    }

    [Fact]
    public async Task Get_AverageDaysToFirstResponse_CountsFromAppliedToTheFirstAnswer()
    {
        // Days are counted back from now: applied 20 days ago, interview 14 days ago (6 days later), then an offer.
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -20), (ApplicationStage.Interview, -14), (ApplicationStage.Offer, -2));
        await AddApplicationAsync(Me, null, (ApplicationStage.Saved, -30), (ApplicationStage.Applied, -25), (ApplicationStage.Rejected, -15));
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -5));

        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        Assert.Equal(8.0, statistics.ResponseRate.AverageDaysToFirstResponse);
    }

    [Fact]
    public async Task Get_Summary_CountsCurrentStagesAndApplicationsAwaitingAnAnswer()
    {
        await AddApplicationAsync(Me, null, (ApplicationStage.Saved, -3));
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -StatisticsService.AwaitingAfterDays));
        await AddApplicationAsync(Me, null, (ApplicationStage.Saved, -40), (ApplicationStage.Applied, -30));
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -StatisticsService.AwaitingAfterDays + 1));
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -30), (ApplicationStage.Interview, -20));
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -30), (ApplicationStage.Rejected, -20));
        await AddApplicationAsync(SomeoneElse, null, (ApplicationStage.Applied, -30));

        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        // Active: the three in Applied and the one in Interview. Awaiting: the two in Applied for 14 days or more.
        Assert.Equal(new StatisticsResponse.SummaryStats(6, 1, 4, 1, 2), statistics.Summary);
    }

    [Fact]
    public async Task Get_Funnel_CountsOnlyStepsReachedAfterApplied()
    {
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -30), (ApplicationStage.Interview, -20), (ApplicationStage.Offer, -10));
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -30), (ApplicationStage.Interview, -20), (ApplicationStage.Rejected, -10));
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -30), (ApplicationStage.Rejected, -25));
        await AddApplicationAsync(Me, null, (ApplicationStage.Applied, -30));
        await AddApplicationAsync(Me, null, (ApplicationStage.Interview, -30), (ApplicationStage.Offer, -10));

        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        Assert.Equal(new StatisticsResponse.FunnelStats(4, 3, 2, 1), statistics.Funnel);
    }

    [Fact]
    public async Task Get_ResumeVersions_GroupsAppliedApplicationsByVersion_MostUsedFirst()
    {
        await AddApplicationWithResumeAsync(Me, null, "Backend v2", (ApplicationStage.Applied, -30), (ApplicationStage.Interview, -20));
        await AddApplicationWithResumeAsync(Me, null, "Backend v2", (ApplicationStage.Applied, -30));
        await AddApplicationWithResumeAsync(Me, null, " Backend v2 ", (ApplicationStage.Applied, -30), (ApplicationStage.Rejected, -25));
        await AddApplicationWithResumeAsync(Me, null, "Frontend v1", (ApplicationStage.Applied, -30));
        await AddApplicationWithResumeAsync(Me, null, "  ", (ApplicationStage.Applied, -30), (ApplicationStage.Rejected, -20));
        await AddApplicationWithResumeAsync(Me, null, "Frontend v1", (ApplicationStage.Saved, -3));

        var statistics = await statisticsService.GetAsync(Me, CancellationToken.None);

        Assert.Equal(
            [
                new StatisticsResponse.ResumeVersionStats("Backend v2", 3, 2, 66.7),
                new StatisticsResponse.ResumeVersionStats("Frontend v1", 1, 0, 0.0),
                new StatisticsResponse.ResumeVersionStats(null, 1, 1, 100.0),
            ],
            statistics.ResumeVersions);
    }

    // A service as it runs for one request, with the X-Time-Zone header the client sent (null = no header).
    private StatisticsService CreateService(string? timeZone)
    {
        var context = new DefaultHttpContext();
        if (timeZone != null)
        {
            context.Request.Headers[ClientTimeZone.HeaderName] = timeZone;
        }

        var clientTimeZone = new ClientTimeZone(new HttpContextAccessor { HttpContext = context });
        return new StatisticsService(db, clock, clientTimeZone);
    }

    // Each step is a stage and the day it was entered, counted from TestHelpers.Now. The last step is the current stage.
    private Task AddApplicationAsync(Guid userId, DateOnly? appliedOn, params (ApplicationStage Stage, int Day)[] steps)
    {
        return AddApplicationWithResumeAsync(userId, appliedOn, null, steps);
    }

    private async Task AddApplicationWithResumeAsync(Guid userId, DateOnly? appliedOn, string? resumeVersion, params (ApplicationStage Stage, int Day)[] steps)
    {
        var application = new Application
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Software Engineer",
            Company = "Example Co",
            ResumeVersion = resumeVersion,
            Stage = steps[^1].Stage,
            AppliedOn = appliedOn,
            CreatedAt = TestHelpers.Now,
            UpdatedAt = TestHelpers.Now,
        };

        ApplicationStage? previous = null;
        foreach (var step in steps)
        {
            application.StageChanges.Add(new ApplicationStageChange
            {
                Id = Guid.NewGuid(),
                ApplicationId = application.Id,
                FromStage = previous,
                ToStage = step.Stage,
                ChangedAt = TestHelpers.Now.AddDays(step.Day),
            });
            previous = step.Stage;
        }

        db.Applications.Add(application);
        await db.SaveChangesAsync();
    }
}
