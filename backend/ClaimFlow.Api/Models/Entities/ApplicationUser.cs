using Microsoft.AspNetCore.Identity;

namespace ClaimFlow.Api.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Claim> SubmittedClaims { get; set; } = new List<Claim>();
    public ICollection<Claim> AssignedClaims { get; set; } = new List<Claim>();

    public string FullName => $"{FirstName} {LastName}".Trim();
}

public static class Roles
{
    public const string Claimant = "Claimant";
    public const string Officer = "Officer";
    public const string Manager = "Manager";

    public static readonly string[] All = { Claimant, Officer, Manager };
}
