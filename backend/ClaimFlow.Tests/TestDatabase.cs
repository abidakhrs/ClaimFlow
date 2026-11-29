using ClaimFlow.Api.Data;
using ClaimFlow.Api.Interfaces;
using ClaimFlow.Api.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ClaimFlow.Tests;

public sealed class TestDatabase : IDisposable
{
    public DbContextOptions<AppDbContext> Options { get; }
    public AppDbContext Context { get; }

    private TestDatabase(string connectionString)
    {
        Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;
        Context = new AppDbContext(Options);
        Context.Database.OpenConnection();
        Context.Database.EnsureCreated();
    }

    public static (TestDatabase db, FakeCurrentUser ctx) Create()
    {
        var db = new TestDatabase($"DataSource=file:test-{Guid.NewGuid():N}?mode=memory&cache=shared");
        var ctx = new FakeCurrentUser();
        var claimant = new ApplicationUser
        {
            Id = ctx.UserId ?? TestClaimantId,
            UserName = "claimant@test.local",
            Email = "claimant@test.local",
            FirstName = "Test",
            LastName = "Claimant"
        };
        db.Context.Users.Add(claimant);
        db.Context.Users.Add(new ApplicationUser
        {
            Id = "intruder",
            UserName = "intruder@test.local",
            Email = "intruder@test.local",
            FirstName = "Intruder",
            LastName = "User"
        });
        db.Context.SaveChanges();
        return (db, ctx);
    }

    public const string TestClaimantId = "claimant-1";

    public static ApplicationUser Officer(string id, string firstName) => new()
    {
        Id = id,
        UserName = $"officer-{id}@test.local",
        Email = $"officer-{id}@test.local",
        FirstName = firstName,
        LastName = "Officer"
    };

    public static Claim Claim(string claimantId) => new()
    {
        ClaimantId = claimantId,
        Type = Api.Models.Entities.ClaimType.Motor,
        Status = ClaimStatus.Submitted,
        Title = "Test claim",
        Description = "A test claim description that is long enough.",
        IncidentDate = DateTime.UtcNow.AddDays(-3),
        IncidentLocation = "Test location",
        EstimatedAmount = 5000m,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    public static ILogger<T> Logger<T>() => Microsoft.Extensions.Logging.Abstractions.NullLogger<T>.Instance;

    public static UserManager<ApplicationUser> UserManager(AppDbContext context)
    {
        var store = new Microsoft.AspNetCore.Identity.EntityFrameworkCore.UserStore<ApplicationUser, IdentityRole, AppDbContext>(context);
        return new UserManager<ApplicationUser>(
            store,
            Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<UserManager<ApplicationUser>>.Instance);
    }

    public void Dispose()
    {
        Context.Database.CloseConnection();
        Context.Dispose();
    }
}

public class FakeCurrentUser : ICurrentUser
{
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public HashSet<string> Roles { get; } = new();

    public bool IsInRole(string role) => Roles.Contains(role);

    public bool IsOfficerOrManager() =>
        Roles.Contains(Api.Models.Entities.Roles.Officer) || Roles.Contains(Api.Models.Entities.Roles.Manager);
}
