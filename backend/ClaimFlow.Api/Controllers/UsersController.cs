using ClaimFlow.Api.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Manager)]
public class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;

    public UsersController(UserManager<ApplicationUser> users)
    {
        _users = users;
    }

    [HttpGet("officers")]
    public async Task<IActionResult> Officers()
    {
        var officers = await _users.GetUsersInRoleAsync(Roles.Officer);
        return Ok(officers.Select(o => new
        {
            id = o.Id,
            fullName = o.FullName,
            email = o.Email
        }).OrderBy(o => o.fullName));
    }
}
