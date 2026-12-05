using JobTrail.Api.Contracts.Auth;
using JobTrail.Api.Data;
using JobTrail.Api.Models;
using JobTrail.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace JobTrail.Api.Tests;

public class DemoSeedServiceTests : IDisposable
{
    private readonly AppDbContext db = TestHelpers.CreateDbContext();
    private readonly FakeTimeProvider clock = TestHelpers.CreateClock();
    private readonly DemoSeedService seedService;
    private readonly AuthService authService;

    public DemoSeedServiceTests()
    {
        var passwordHasher = new PasswordHasher<User>();
        seedService = new DemoSeedService(db, passwordHasher, clock);
        authService = new AuthService(
            db,
            passwordHasher,
            clock,
            Microsoft.Extensions.Options.Options.Create(TestHelpers.JwtOptions));
    }

    public void Dispose()
    {
        db.Dispose();
    }

    [Fact]
    public async Task Seed_ThenLogin_ReturnsTokenForDemoUser()
    {
        await seedService.SeedAsync(CancellationToken.None);

        var login = new LoginRequest { Email = DemoSeedService.DemoEmail, Password = DemoSeedService.DemoPassword };
        var response = await authService.LoginAsync(login, CancellationToken.None);

        Assert.NotEmpty(response.Token);
        Assert.Equal(DemoSeedService.DemoEmail, response.User.Email);
        Assert.Equal(DemoSeedService.DemoDisplayName, response.User.DisplayName);
    }

    [Fact]
    public async Task Seed_EveryStartup_CreatesTheUserOnlyOnce()
    {
        await seedService.SeedAsync(CancellationToken.None);
        await seedService.SeedAsync(CancellationToken.None);

        Assert.Equal(1, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Seed_CreatesApplicationsInEveryStageAndSkills_ForTheDemoUser()
    {
        await seedService.SeedAsync(CancellationToken.None);

        var demoUserId = await GetDemoUserIdAsync();
        var applications = await db.Applications.ToListAsync();
        Assert.Equal(DemoSeedData.Applications.Length, applications.Count);
        Assert.InRange(applications.Count, 40, 50);
        Assert.All(applications, a => Assert.Equal(demoUserId, a.UserId));
        Assert.Equal(Enum.GetValues<ApplicationStage>().Order(), applications.Select(a => a.Stage).Distinct().Order());

        var skills = await db.UserSkills.ToListAsync();
        Assert.Equal(DemoSeedData.Skills.Length, skills.Count);
        Assert.All(skills, s => Assert.Equal(demoUserId, s.UserId));
    }

    [Fact]
    public async Task Seed_SecondRun_ChangesNothing()
    {
        await seedService.SeedAsync(CancellationToken.None);
        var before = await CountRowsAsync();

        await seedService.SeedAsync(CancellationToken.None);

        Assert.Equal(before, await CountRowsAsync());
    }

    [Fact]
    public async Task Seed_DemoUserAlreadyExists_DoesNotTouchItsData()
    {
        var demoUser = AddUser(DemoSeedService.DemoEmail);
        AddApplication(demoUser.Id, "My own application");
        await db.SaveChangesAsync();

        await seedService.SeedAsync(CancellationToken.None);

        var application = Assert.Single(await db.Applications.ToListAsync());
        Assert.Equal("My own application", application.Title);
        Assert.Empty(await db.UserSkills.ToListAsync());
    }

    [Fact]
    public async Task Seed_DemoUserFromTheOldSeed_IsReplacedOnceByTheCurrentSeed()
    {
        var oldDemoUser = AddUser(DemoSeedService.DemoEmail, DemoSeedService.OldSeedDisplayName);
        AddApplication(oldDemoUser.Id, "Old demo application");
        db.UserSkills.Add(new UserSkill { Id = Guid.NewGuid(), UserId = oldDemoUser.Id, Name = "Old skill" });
        var otherUser = AddUser("someone@example.com");
        AddApplication(otherUser.Id, "Not a demo application");
        await db.SaveChangesAsync();

        await seedService.SeedAsync(CancellationToken.None);

        var demoUser = await db.Users.SingleAsync(u => u.Email == DemoSeedService.DemoEmail);
        Assert.NotEqual(oldDemoUser.Id, demoUser.Id);
        Assert.Equal(DemoSeedService.DemoDisplayName, demoUser.DisplayName);
        Assert.Equal(DemoSeedData.Applications.Length, await db.Applications.CountAsync(a => a.UserId == demoUser.Id));
        Assert.False(await db.Applications.AnyAsync(a => a.UserId == oldDemoUser.Id));
        Assert.False(await db.UserSkills.AnyAsync(s => s.UserId == oldDemoUser.Id));
        Assert.Single(await db.Applications.Where(a => a.UserId == otherUser.Id).ToListAsync());

        // The next startup finds the current demo user and leaves it alone.
        var before = await CountRowsAsync();
        await seedService.SeedAsync(CancellationToken.None);
        Assert.Equal(before, await CountRowsAsync());
        Assert.Equal(demoUser.Id, (await db.Users.SingleAsync(u => u.Email == DemoSeedService.DemoEmail)).Id);
    }

    [Fact]
    public async Task Seed_NeverAddsDataToOtherUsers()
    {
        var otherUser = AddUser("someone@example.com");
        AddApplication(otherUser.Id, "Not a demo application");
        await db.SaveChangesAsync();

        await seedService.SeedAsync(CancellationToken.None);

        Assert.Single(await db.Applications.Where(a => a.UserId == otherUser.Id).ToListAsync());
        Assert.Empty(await db.UserSkills.Where(s => s.UserId == otherUser.Id).ToListAsync());
    }

    // Run at noon and right after midnight (UTC): the history must always be in the past.
    [Theory]
    [InlineData(12, 0)]
    [InlineData(0, 1)]
    public async Task Seed_EveryHistoryIsAValidChainInThePast(int hour, int minute)
    {
        // The fake clock cannot go back, so the test moves it to the next day.
        var now = new DateTimeOffset(TestHelpers.Now.UtcDateTime.Date, TimeSpan.Zero).AddDays(1).AddHours(hour).AddMinutes(minute);
        clock.SetUtcNow(now);

        await seedService.SeedAsync(CancellationToken.None);

        var applications = await db.Applications.Include(a => a.StageChanges).ToListAsync();
        foreach (var application in applications)
        {
            var history = application.StageChanges.OrderBy(c => c.ChangedAt).ToList();
            Assert.NotEmpty(history);
            Assert.Null(history[0].FromStage);
            for (var i = 1; i < history.Count; i++)
            {
                Assert.Equal(history[i - 1].ToStage, history[i].FromStage);
                Assert.True(history[i].ChangedAt > history[i - 1].ChangedAt, $"{application.Company}: history out of order");
            }

            Assert.Equal(history[^1].ToStage, application.Stage);
            Assert.Equal(history[0].ChangedAt, application.CreatedAt);
            Assert.Equal(history[^1].ChangedAt, application.UpdatedAt);
            Assert.All(history, c => Assert.True(c.ChangedAt < now, $"{application.Company}: a stage change is in the future"));

            var applied = history.FirstOrDefault(c => c.ToStage == ApplicationStage.Applied);
            var expectedAppliedOn = applied == null ? (DateOnly?)null : DateOnly.FromDateTime(applied.ChangedAt.UtcDateTime);
            Assert.Equal(expectedAppliedOn, application.AppliedOn);
        }
    }

    [Fact]
    public async Task Seed_AppliedDates_FitTheStatisticsChartOfTheLastEightWeeks()
    {
        await seedService.SeedAsync(CancellationToken.None);

        // 49 days back is the oldest day that is always inside the last 8 weeks, whatever day of the week it is.
        var oldestDay = DateOnly.FromDateTime(TestHelpers.Now.UtcDateTime).AddDays(-49);
        var appliedDates = await db.Applications.Where(a => a.AppliedOn != null).Select(a => a.AppliedOn!.Value).ToListAsync();
        Assert.True(appliedDates.Count >= 10, "Too few applied applications for the weekly chart.");
        Assert.All(appliedDates, day => Assert.True(day >= oldestDay, $"{day} is older than 8 weeks"));
    }

    [Fact]
    public async Task Seed_FollowUps_ShowOverdueTodayAndUpcomingReminders()
    {
        await seedService.SeedAsync(CancellationToken.None);

        var today = DateOnly.FromDateTime(TestHelpers.Now.UtcDateTime);
        var followUps = await db.Applications
            .Where(a => a.FollowUpOn != null)
            .OrderBy(a => a.FollowUpOn)
            .Select(a => new { a.FollowUpOn, a.FollowUpDone })
            .ToListAsync();
        var expectedDays = new[] { -2, -1, 0, 1, 2, 3, 5, 6, 8 };
        Assert.Equal(expectedDays.Select(today.AddDays), followUps.Select(f => f.FollowUpOn!.Value));
        Assert.All(followUps, f => Assert.False(f.FollowUpDone));
    }

    [Fact]
    public async Task Seed_UsesOnlyFictionalLinksAndEmails()
    {
        await seedService.SeedAsync(CancellationToken.None);

        var applications = await db.Applications.ToListAsync();
        foreach (var application in applications)
        {
            if (application.Url != null)
            {
                var host = new Uri(application.Url).Host;
                var reserved = new[] { "example.com", "example.org", "example.net" };
                Assert.True(reserved.Any(domain => host == domain || host.EndsWith("." + domain)), $"{application.Url} is not a reserved example domain");
            }

            if (application.ContactEmail != null)
            {
                Assert.EndsWith("@example.com", application.ContactEmail);
            }
        }
    }

    [Fact]
    public async Task Seed_FitsTheLimitsOfEveryField()
    {
        await seedService.SeedAsync(CancellationToken.None);

        var applications = await db.Applications.ToListAsync();
        foreach (var application in applications)
        {
            Assert.InRange(application.Title.Length, 1, ApplicationLimits.Title);
            Assert.InRange(application.Company.Length, 1, ApplicationLimits.Company);
            Assert.True((application.Location?.Length ?? 0) <= ApplicationLimits.Location);
            Assert.True((application.Url?.Length ?? 0) <= ApplicationLimits.Url);
            Assert.True((application.Description?.Length ?? 0) <= ApplicationLimits.Description);
            Assert.True((application.SalaryRange?.Length ?? 0) <= ApplicationLimits.SalaryRange);
            Assert.True((application.ContactName?.Length ?? 0) <= ApplicationLimits.ContactName);
            Assert.True((application.ContactEmail?.Length ?? 0) <= ApplicationLimits.ContactEmail);
            Assert.True((application.ResumeVersion?.Length ?? 0) <= ApplicationLimits.ResumeVersion);
            Assert.True((application.Notes?.Length ?? 0) <= ApplicationLimits.Notes);
            Assert.DoesNotContain('\r', application.Description ?? string.Empty);
        }

        Assert.All(await db.UserSkills.ToListAsync(), s => Assert.InRange(s.Name.Length, 1, SkillService.MaxNameLength));
    }

    // The demo video shows a strong match, a weak one and the empty state of a post without description.
    [Fact]
    public async Task Seed_SkillsMatch_ShowsAStrongAndAWeakMatch()
    {
        await seedService.SeedAsync(CancellationToken.None);

        var skills = await db.UserSkills.Select(s => s.Name).ToListAsync();
        var descriptions = await db.Applications.Select(a => a.Description).ToListAsync();
        var results = descriptions.Select(d => SkillMatcher.Match(d, skills)).ToList();
        var withDescription = results.Where(r => r.HasDescription).ToList();

        Assert.Contains(results, r => !r.HasDescription);
        Assert.All(withDescription, r => Assert.NotEmpty(r.Matched));
        Assert.All(withDescription, r => Assert.NotEmpty(r.Missing));
        Assert.Contains(withDescription, r => r.Score >= 70);
        Assert.Contains(withDescription, r => r.Score <= 40);
    }

    private async Task<Guid> GetDemoUserIdAsync()
    {
        return await db.Users.Where(u => u.Email == DemoSeedService.DemoEmail).Select(u => u.Id).SingleAsync();
    }

    private async Task<(int Users, int Applications, int StageChanges, int Skills)> CountRowsAsync()
    {
        return (await db.Users.CountAsync(), await db.Applications.CountAsync(), await db.ApplicationStageChanges.CountAsync(), await db.UserSkills.CountAsync());
    }

    private User AddUser(string email, string displayName = "Someone")
    {
        var user = new User { Id = Guid.NewGuid(), Email = email, DisplayName = displayName, CreatedAt = TestHelpers.Now };
        db.Users.Add(user);
        return user;
    }

    private void AddApplication(Guid userId, string title)
    {
        db.Applications.Add(new Application { Id = Guid.NewGuid(), UserId = userId, Title = title, Company = "Fictional Labs" });
    }
}
