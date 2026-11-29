using System.Security.Claims;
using ClaimFlow.Api.Interfaces;
using ClaimFlow.Api.Models.Entities;

namespace ClaimFlow.Api.Services;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    private ClaimsPrincipal? User => _accessor.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? Email => User?.FindFirstValue(ClaimTypes.Email);

    public bool IsInRole(string role) => User?.IsInRole(role) ?? false;

    public bool IsOfficerOrManager() => IsInRole(Roles.Officer) || IsInRole(Roles.Manager);
}
