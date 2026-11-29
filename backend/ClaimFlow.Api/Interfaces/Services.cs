using ClaimFlow.Api.Models.Entities;

namespace ClaimFlow.Api.Interfaces;

public interface ICurrentUser
{
    string? UserId { get; }
    string? Email { get; }
    bool IsInRole(string role);
    bool IsOfficerOrManager();
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(ApplicationUser user, IEnumerable<string> roles);
}
