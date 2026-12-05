using System.Text.Json;
using System.Text.Json.Serialization;
using JobTrail.Api.Data;
using JobTrail.Api.Exceptions;
using JobTrail.Api.Extensions;
using JobTrail.Api.Models;
using JobTrail.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Locally from user-secrets; on Render from the ConnectionStrings__Default env var, as a postgresql:// URL.
var connectionString = PostgresConnectionString.Normalize(builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is missing. Set it with dotnet user-secrets."));

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(connectionString)
    .UseSnakeCaseNamingConvention());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ClientTimeZone>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<SkillService>();
builder.Services.AddScoped<ReminderService>();
builder.Services.AddScoped<StatisticsService>();
builder.Services.AddScoped<DemoSeedService>();

builder.Services.AddJwtAuthentication(builder.Configuration);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

// Enums travel as text ("saved", "applied"), never as numbers.
builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.Converters
    .Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSwaggerDocs();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// A fresh clone only needs "dotnet run": Development always migrates and seeds. The deploy turns each step on
// with Database__MigrateOnStartup and Database__SeedDemoData (see render.yaml), because Render's free plan
// has no separate step to run migrations before the new version starts.
var migrateOnStartup = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup");
var seedDemoData = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:SeedDemoData");

if (migrateOnStartup || seedDemoData)
{
    using var scope = app.Services.CreateScope();

    if (migrateOnStartup)
    {
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    if (seedDemoData)
    {
        await scope.ServiceProvider.GetRequiredService<DemoSeedService>().SeedAsync(CancellationToken.None);
    }
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Render calls this to know the new version started before it sends traffic to it.
app.MapHealthChecks("/health");

app.Run();
