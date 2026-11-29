using System.Security.Claims;
using ClaimFlow.Api.Common;
using ClaimFlow.Api.Interfaces;
using ClaimFlow.Api.Models.DTOs;
using ClaimFlow.Api.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ITokenService _tokens;

    public AuthController(UserManager<ApplicationUser> users, ITokenService tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        if (!Roles.All.Contains(request.Role))
        {
            throw AppException.BadRequest("Role must be Claimant, Officer or Manager.");
        }

        if (await _users.FindByEmailAsync(request.Email) is not null)
        {
            throw AppException.Conflict("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim()
        };

        var result = await _users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            throw new AppException(
                "Registration failed.",
                400,
                new Dictionary<string, string[]>
                {
                    [ErrorCodes.ValidationFailed] = result.Errors.Select(e => e.Description).ToArray()
                });
        }

        await _users.AddToRoleAsync(user, request.Role);
        return Ok(await BuildAuthResponseAsync(user));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null || !await _users.CheckPasswordAsync(user, request.Password))
        {
            return Unauthorized(new { error = ErrorCodes.Unauthorized, message = "Invalid email or password." });
        }

        return Ok(await BuildAuthResponseAsync(user));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserProfileDto>> Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = id is null ? null : await _users.FindByIdAsync(id);
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(await ToProfileAsync(user));
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        var (token, expiresAt) = _tokens.CreateToken(user, roles);
        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = await ToProfileAsync(user, roles)
        };
    }

    private async Task<UserProfileDto> ToProfileAsync(ApplicationUser user, IList<string>? roles = null)
    {
        roles ??= await _users.GetRolesAsync(user);
        return new UserProfileDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            Roles = roles.ToList()
        };
    }
}
