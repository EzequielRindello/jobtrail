using JobTrail.Api.Data;
using JobTrail.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JobTrail.Api.Services;

// Demo account to make the app easy to try and to record the demo. Runs on every startup in Development only.
// It is created once, together with its applications, stage history and skills (the content is in
// DemoSeedData). If the demo user already exists nothing is touched, so the data people add or change stays.
// To start over, delete the demo user (its data goes with it) and restart the API (see README).
public class DemoSeedService
{
    #region Consts

    public const string DemoEmail = "jobtrail@jobtrail.com";
    public const string DemoPassword = "Password1!";
    public const string DemoDisplayName = "jobtrail";

    #endregion

    #region Constructor

    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly TimeProvider _timeProvider;

    public DemoSeedService(AppDbContext db, IPasswordHasher<User> passwordHasher, TimeProvider timeProvider)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
    }

    #endregion

    #region Setup

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await _db.Users.AnyAsync(u => u.Email == DemoEmail, cancellationToken))
        {
            return;
        }

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = DemoEmail,
            DisplayName = DemoDisplayName,
            CreatedAt = _timeProvider.GetUtcNow(),
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, DemoPassword);

        // The steps of the demo data count days back from the start of today (UTC).
        var today = new DateTimeOffset(_timeProvider.GetUtcNow().UtcDateTime.Date, TimeSpan.Zero);

        _db.Users.Add(user);
        _db.UserSkills.AddRange(DemoSeedData.Skills.Select(name => new UserSkill { Id = Guid.CreateVersion7(), UserId = user.Id, Name = name }));
        _db.Applications.AddRange(DemoSeedData.Applications.Select(data => CreateApplication(user.Id, data, today)));

        // One save: the user and all the demo data are created together or not at all.
        await _db.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Private Helpers

    // Builds the application and one history row per step, the same rows the board creates when a card
    // is saved and moved: the first row has no FromStage, and each next row starts where the last one ended.
    private static Application CreateApplication(Guid userId, DemoSeedData.DemoApplication data, DateTimeOffset today)
    {
        var application = new Application
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Title = data.Title,
            Company = data.Company,
            Location = data.Location,
            Url = data.Url,
            // Same line breaks on every machine, whatever the source file uses.
            Description = data.Description?.ReplaceLineEndings("\n"),
            SalaryRange = data.SalaryRange,
            ContactName = data.ContactName,
            ContactEmail = data.ContactEmail,
            ResumeVersion = data.ResumeVersion,
            Notes = data.Notes,
        };

        if (data.FollowUpInDays != null)
        {
            application.FollowUpOn = DateOnly.FromDateTime(today.UtcDateTime).AddDays(data.FollowUpInDays.Value);
        }

        ApplicationStage? previousStage = null;
        foreach (var step in data.Steps)
        {
            var changedAt = today.AddDays(-step.DaysAgo).AddHours(step.Hour).AddMinutes(step.Minute);
            application.StageChanges.Add(new ApplicationStageChange
            {
                Id = Guid.CreateVersion7(),
                ApplicationId = application.Id,
                FromStage = previousStage,
                ToStage = step.Stage,
                ChangedAt = changedAt,
            });

            // The day it reached Applied is its applied date, as when a card is moved there.
            if (step.Stage == ApplicationStage.Applied)
            {
                application.AppliedOn = DateOnly.FromDateTime(changedAt.UtcDateTime);
            }

            previousStage = step.Stage;
        }

        application.Stage = data.Steps[^1].Stage;
        application.CreatedAt = application.StageChanges[0].ChangedAt;
        application.UpdatedAt = application.StageChanges[^1].ChangedAt;
        return application;
    }

    #endregion
}
