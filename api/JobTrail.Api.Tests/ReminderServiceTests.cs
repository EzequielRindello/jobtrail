using JobTrail.Api.Data;
using JobTrail.Api.Exceptions;
using JobTrail.Api.Models;
using JobTrail.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace JobTrail.Api.Tests;

public class ReminderServiceTests : IDisposable
{
    private const string Argentina = "America/Argentina/Buenos_Aires";

    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid SomeoneElse = Guid.NewGuid();
    private static readonly DateOnly Today = DateOnly.FromDateTime(TestHelpers.Now.UtcDateTime);

    // 22:00 on Nov 10 in Buenos Aires (UTC-3) is already Nov 11 in UTC.
    private static readonly DateTimeOffset LateAtNightInArgentina = new(2026, 11, 11, 1, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext db = TestHelpers.CreateDbContext();
    private readonly FakeTimeProvider clock = TestHelpers.CreateClock();
    private ReminderService reminderService;

    public ReminderServiceTests()
    {
        reminderService = CreateService(null);
    }

    public void Dispose()
    {
        db.Dispose();
    }

    [Fact]
    public async Task Search_ReturnsOnlyMyPendingReminders()
    {
        await AddApplicationAsync(Me, "Pending", Today.AddDays(2));
        await AddApplicationAsync(Me, "Done", Today, done: true);
        await AddApplicationAsync(Me, "No date", null);
        await AddApplicationAsync(SomeoneElse, "Not mine", Today);

        var reminders = await reminderService.SearchAsync(Me, CancellationToken.None);

        Assert.Equal("Pending", Assert.Single(reminders).Company);
    }

    [Fact]
    public async Task Search_OrdersByDateAndMarksTodayAndOverdueAsDue()
    {
        await AddApplicationAsync(Me, "Next week", Today.AddDays(7));
        await AddApplicationAsync(Me, "Today", Today);
        await AddApplicationAsync(Me, "Yesterday", Today.AddDays(-1));
        await AddApplicationAsync(Me, "Tomorrow", Today.AddDays(1));

        var reminders = await reminderService.SearchAsync(Me, CancellationToken.None);

        Assert.Equal(["Yesterday", "Today", "Tomorrow", "Next week"], reminders.Select(r => r.Company));
        Assert.Equal([true, true, false, false], reminders.Select(r => r.IsDue));
    }

    [Theory]
    [InlineData(Argentina, false)]
    [InlineData(null, true)]
    public async Task Search_LateAtNight_CountsTheDayInTheClientsTimeZone(string? timeZone, bool expectedDue)
    {
        // At this moment it is still Nov 10 in Argentina but already Nov 11 in UTC.
        reminderService = CreateService(timeZone);
        clock.SetUtcNow(LateAtNightInArgentina);
        await AddApplicationAsync(Me, "Due on Nov 11", new DateOnly(2026, 11, 11));

        var reminders = await reminderService.SearchAsync(Me, CancellationToken.None);

        Assert.Equal(expectedDue, Assert.Single(reminders).IsDue);
    }

    [Fact]
    public async Task MarkDone_HidesTheReminderAndUpdatesTheApplication()
    {
        var application = await AddApplicationAsync(Me, "Example Co", Today);
        clock.Advance(TimeSpan.FromHours(1));

        await reminderService.MarkDoneAsync(Me, application.Id, CancellationToken.None);

        Assert.Empty(await reminderService.SearchAsync(Me, CancellationToken.None));
        var saved = await db.Applications.AsNoTracking().FirstAsync(a => a.Id == application.Id);
        Assert.True(saved.FollowUpDone);
        Assert.Equal(TestHelpers.Now.AddHours(1), saved.UpdatedAt);
    }

    [Fact]
    public async Task MarkDone_SomeoneElsesApplication_Throws404()
    {
        var application = await AddApplicationAsync(SomeoneElse, "Not mine", Today);

        var error = await Assert.ThrowsAsync<ApiException>(() => reminderService.MarkDoneAsync(Me, application.Id, CancellationToken.None));

        Assert.Equal(StatusCodes.Status404NotFound, error.StatusCode);
        Assert.False((await db.Applications.AsNoTracking().FirstAsync(a => a.Id == application.Id)).FollowUpDone);
    }

    [Fact]
    public async Task MarkDone_ApplicationWithoutDate_Throws404()
    {
        var application = await AddApplicationAsync(Me, "No date", null);

        var error = await Assert.ThrowsAsync<ApiException>(() => reminderService.MarkDoneAsync(Me, application.Id, CancellationToken.None));

        Assert.Equal(StatusCodes.Status404NotFound, error.StatusCode);
    }

    // A service as it runs for one request, with the X-Time-Zone header the client sent (null = no header).
    private ReminderService CreateService(string? timeZone)
    {
        var context = new DefaultHttpContext();
        if (timeZone != null)
        {
            context.Request.Headers[ClientTimeZone.HeaderName] = timeZone;
        }

        var clientTimeZone = new ClientTimeZone(new HttpContextAccessor { HttpContext = context });
        return new ReminderService(db, clock, clientTimeZone);
    }

    private async Task<Application> AddApplicationAsync(Guid userId, string company, DateOnly? followUpOn, bool done = false)
    {
        var application = new Application
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Software Engineer",
            Company = company,
            Stage = ApplicationStage.Applied,
            FollowUpOn = followUpOn,
            FollowUpDone = done,
            CreatedAt = TestHelpers.Now,
            UpdatedAt = TestHelpers.Now,
        };
        db.Applications.Add(application);
        await db.SaveChangesAsync();
        return application;
    }
}
