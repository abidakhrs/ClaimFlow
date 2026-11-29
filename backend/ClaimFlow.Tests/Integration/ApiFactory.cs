using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClaimFlow.Api.Common;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Models.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClaimFlow.Tests.Integration;

/// <summary>
/// Boots the real ClaimFlow API pipeline (routing, auth, authorization, middleware) against an
/// isolated, file-backed SQLite database. No PostgreSQL or Kafka required.
/// Schema and demo data are created once (lazily) on the first call that touches the database.
/// Each factory instance uses its own database file, so classes that rely on an untouched
/// baseline (e.g. the seeded outstanding total) can construct a fresh factory.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "Passw0rd!";
    public const string ClaimantEmail = "claimant@test.local";
    public const string OfficerEmail = "officer@test.local";
    public const string Officer2Email = "officer2@test.local";
    public const string ManagerEmail = "manager@test.local";

    private readonly string _databaseFile =
        Path.Combine(Path.GetTempPath(), "claimflow-it-" + Guid.NewGuid().ToString("N") + ".db");

    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;
    private int _referenceSequence;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:MigrateOnStartup"] = "false",
                ["Seed:Enabled"] = "false",
                ["Kafka:Enabled"] = "false",
                ["Swagger:Enabled"] = "true",
                ["Jwt:Key"] = "integration-test-signing-key-0123456789abcdef",
                ["FileStorage:RootPath"] = Path.Combine(Path.GetTempPath(), "claimflow-test-" + Guid.NewGuid().ToString("N"))
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(
                new SqliteConnectionStringBuilder { DataSource = _databaseFile }.ToString()));
        });
    }

    public void Initialize() => EnsureInitializedAsync().GetAwaiter().GetResult();

    public Task InitializeAsync() => EnsureInitializedAsync();


    private async Task EnsureInitializedAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _initLock.WaitAsync();
        try
        {
            if (_initialized)
            {
                return;
            }

            // Use the host's own DI-built context so the schema is guaranteed to live on the same
            // connection string the running application uses.
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();

            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in Roles.All)
            {
                if (!await roles.RoleExistsAsync(role))
                {
                    await roles.CreateAsync(new IdentityRole(role));
                }
            }

            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await EnsureUserAsync(users, ClaimantEmail, "Chris", "Claimant", Roles.Claimant);
            await EnsureUserAsync(users, OfficerEmail, "Olivia", "Officer", Roles.Officer);
            await EnsureUserAsync(users, Officer2Email, "Oscar", "Okoro", Roles.Officer);
            await EnsureUserAsync(users, ManagerEmail, "Maya", "Manager", Roles.Manager);

            if (!await db.Claims.AnyAsync())
            {
                var claimant = await users.FindByEmailAsync(ClaimantEmail);
                var now = DateTime.UtcNow;
                db.Claims.AddRange(
                    NewClaim(claimant!.Id, ClaimType.Motor, ClaimStatus.Submitted, 14500m, now.AddDays(-2)),
                    NewClaim(claimant!.Id, ClaimType.Property, ClaimStatus.UnderReview, 48200m, now.AddDays(-3)),
                    NewClaim(claimant!.Id, ClaimType.Motor, ClaimStatus.Approved, 22100m, now.AddDays(-4)),
                    NewClaim(claimant!.Id, ClaimType.Property, ClaimStatus.Rejected, 8000m, now.AddDays(-5)));
                await db.SaveChangesAsync();
            }

            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<HttpClient> AuthenticatedClientAsync(string email)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<AuthResponseBody>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    public async Task<string> UserIdAsync(string email)
    {
        await EnsureInitializedAsync();
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        return user!.Id;
    }

    public async Task<int> CreateClaimAsync(string claimantId, decimal amount = 1000m, ClaimType type = ClaimType.Motor)
    {
        await EnsureInitializedAsync();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var claim = NewClaim(claimantId, type, ClaimStatus.Submitted, amount, DateTime.UtcNow);
        db.Claims.Add(claim);
        await db.SaveChangesAsync();
        return claim.Id;
    }

    private Claim NewClaim(string claimantId, ClaimType type, ClaimStatus status, decimal amount, DateTime createdAt) => new()
    {
        // Seeded rows use a high sequence band so they never collide with the references the API
        // service generates from the claim Id (CF-<year>-0000NN) when a test submits a new claim.
        Reference = ClaimReferences.Generate(900_000 + System.Threading.Interlocked.Increment(ref _referenceSequence)),
        ClaimantId = claimantId,
        Type = type,
        Status = status,
        Title = $"{type} claim",
        Description = "Automated integration test claim with a valid description.",
        IncidentDate = createdAt.AddDays(-1),
        IncidentLocation = "Test location",
        EstimatedAmount = amount,
        CreatedAt = createdAt,
        UpdatedAt = createdAt
    };

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> users, string email, string first, string last, string role)
    {
        if (await users.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = first,
            LastName = last
        };
        var result = await users.CreateAsync(user, Password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        await users.AddToRoleAsync(user, role);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _initLock.Dispose();
            try
            {
                SqliteConnection.ClearAllPools();
                if (File.Exists(_databaseFile))
                {
                    File.Delete(_databaseFile);
                }
            }
            catch (IOException)
            {
                // Best-effort cleanup of the throwaway test database file.
            }
        }
    }

    private sealed record AuthResponseBody(string Token);
}
