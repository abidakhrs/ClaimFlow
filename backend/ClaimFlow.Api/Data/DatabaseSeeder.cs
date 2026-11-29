using ClaimFlow.Api.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClaimFlow.Api.Data;

public class DatabaseSeeder
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly AppDbContext _db;
    private readonly DatabaseSeederOptions _options;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        UserManager<ApplicationUser> users,
        RoleManager<IdentityRole> roles,
        AppDbContext db,
        IOptions<DatabaseSeederOptions> options,
        ILogger<DatabaseSeeder> logger)
    {
        _users = users;
        _roles = roles;
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureRolesAsync();
        if (!_options.Enabled)
        {
            return;
        }

        var officer = await EnsureUserAsync("officer@claimflow.local", "Olivia", "Officer", Roles.Officer);
        await EnsureUserAsync("officer2@claimflow.local", "Oscar", "Okafor", Roles.Officer);
        var manager = await EnsureUserAsync("manager@claimflow.local", "Maya", "Manager", Roles.Manager);
        var claimant = await EnsureUserAsync("claimant@claimflow.local", "Chris", "Claimant", Roles.Claimant);

        if (await _db.Claims.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var claims = new List<Claim>
        {
            new()
            {
                Reference = "CF-2026-000001",
                ClaimantId = claimant.Id,
                Type = ClaimType.Motor,
                Status = ClaimStatus.Submitted,
                Title = "Rear-end collision on highway",
                Description = "Stopped at a traffic light when another vehicle collided with the rear bumper.",
                IncidentDate = now.AddDays(-7),
                IncidentLocation = "North-South Expressway, Kuala Lumpur",
                EstimatedAmount = 14500m,
                CreatedAt = now.AddDays(-6),
                UpdatedAt = now.AddDays(-6)
            },
            new()
            {
                Reference = "CF-2026-000002",
                ClaimantId = claimant.Id,
                Type = ClaimType.Property,
                Status = ClaimStatus.UnderReview,
                Title = "Storm damage to roof",
                Description = "Heavy storm damaged roof tiles and caused water ingress into the ceiling.",
                IncidentDate = now.AddDays(-20),
                IncidentLocation = "12 Jalan Ampang, Kuala Lumpur",
                EstimatedAmount = 48200m,
                AssignedOfficerId = officer.Id,
                AssignedAt = now.AddDays(-18),
                CreatedAt = now.AddDays(-19),
                UpdatedAt = now.AddDays(-18)
            },
            new()
            {
                Reference = "CF-2026-000003",
                ClaimantId = claimant.Id,
                Type = ClaimType.Motor,
                Status = ClaimStatus.Approved,
                Title = "Hail damage to vehicle",
                Description = "Vehicle sustained hail damage across the bonnet and roof.",
                IncidentDate = now.AddDays(-30),
                IncidentLocation = "Petaling Jaya, Selangor",
                EstimatedAmount = 22100m,
                AssignedOfficerId = officer.Id,
                AssignedAt = now.AddDays(-28),
                DecidedAt = now.AddDays(-10),
                CurrentReviewRemarks = "Damage verified against photographs. Approved for repair.",
                CreatedAt = now.AddDays(-29),
                UpdatedAt = now.AddDays(-10)
            },
            new()
            {
                Reference = "CF-2026-000004",
                ClaimantId = claimant.Id,
                Type = ClaimType.Property,
                Status = ClaimStatus.Rejected,
                Title = "Water damage from burst pipe",
                Description = "Claim submitted for damage but incident was not covered under the policy.",
                IncidentDate = now.AddDays(-40),
                IncidentLocation = "George Town, Penang",
                EstimatedAmount = 8000m,
                AssignedOfficerId = officer.Id,
                AssignedAt = now.AddDays(-38),
                DecidedAt = now.AddDays(-15),
                CurrentReviewRemarks = "Damage occurred before policy inception. Claim rejected.",
                CreatedAt = now.AddDays(-39),
                UpdatedAt = now.AddDays(-15)
            }
        };

        foreach (var claim in claims)
        {
            claim.StatusHistory.Add(new ClaimStatusHistory
            {
                FromStatus = null,
                ToStatus = ClaimStatus.Submitted,
                ChangedById = claim.ClaimantId,
                ChangedAt = claim.CreatedAt,
                Remarks = "Claim submitted."
            });

            if (claim.AssignedOfficerId is not null)
            {
                claim.AssignmentHistory.Add(new ClaimAssignmentHistory
                {
                    FromOfficerId = null,
                    ToOfficerId = claim.AssignedOfficerId,
                    PerformedById = claim.AssignedOfficerId,
                    Action = "PickedUp",
                    PerformedAt = claim.AssignedAt ?? claim.CreatedAt
                });
            }

            if (claim.Status != ClaimStatus.Submitted)
            {
                claim.StatusHistory.Add(new ClaimStatusHistory
                {
                    FromStatus = ClaimStatus.Submitted,
                    ToStatus = claim.Status,
                    ChangedById = claim.AssignedOfficerId ?? manager.Id,
                    ChangedAt = claim.UpdatedAt,
                    Remarks = claim.CurrentReviewRemarks ?? "Status updated."
                });
            }
        }

        _db.Claims.AddRange(claims);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} demo claims.", claims.Count);
    }

    private async Task EnsureRolesAsync()
    {
        foreach (var role in Roles.All)
        {
            if (!await _roles.RoleExistsAsync(role))
            {
                await _roles.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private async Task<ApplicationUser> EnsureUserAsync(string email, string firstName, string lastName, string role)
    {
        var existing = await _users.FindByEmailAsync(email);
        if (existing is not null)
        {
            return existing;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName
        };

        var result = await _users.CreateAsync(user, _options.Password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to seed user {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        await _users.AddToRoleAsync(user, role);
        return user;
    }
}
