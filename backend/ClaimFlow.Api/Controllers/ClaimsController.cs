using ClaimFlow.Api.Models.DTOs;
using ClaimFlow.Api.Models.Entities;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/claims")]
[Authorize]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claims;

    public ClaimsController(IClaimService claims)
    {
        _claims = claims;
    }

    [HttpPost]
    [Authorize(Roles = Roles.Claimant)]
    public async Task<ActionResult<ClaimDetailDto>> Submit([FromBody] SubmitClaimRequest request, CancellationToken cancellationToken)
    {
        var result = await _claims.SubmitAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpGet("mine")]
    [Authorize(Roles = Roles.Claimant)]
    public async Task<ActionResult<object>> Mine([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await _claims.ListMineAsync(page, pageSize, cancellationToken));

    [HttpGet]
    [Authorize(Roles = Roles.Officer + "," + Roles.Manager)]
    public async Task<ActionResult<object>> ListAll(
        [FromQuery] ClaimStatus? status,
        [FromQuery] ClaimType? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _claims.ListAsync(status, type, page, pageSize, cancellationToken));

    [HttpGet("queue")]
    [Authorize(Roles = Roles.Officer + "," + Roles.Manager)]
    public async Task<ActionResult<object>> Queue([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await _claims.ListQueueAsync(page, pageSize, cancellationToken));

    [HttpGet("workload")]
    [Authorize(Roles = Roles.Officer)]
    public async Task<ActionResult<object>> Workload(
        [FromQuery] ClaimStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _claims.ListMyWorkloadAsync(status, page, pageSize, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClaimDetailDto>> Get(int id, CancellationToken cancellationToken)
        => Ok(await _claims.GetAsync(id, cancellationToken));

    [HttpPost("{id:int}/pick-up")]
    [Authorize(Roles = Roles.Officer)]
    public async Task<ActionResult<ClaimDetailDto>> PickUp(int id, CancellationToken cancellationToken)
        => Ok(await _claims.PickUpAsync(id, cancellationToken));

    [HttpPost("{id:int}/assign")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<ActionResult<ClaimDetailDto>> Assign(int id, [FromBody] AssignClaimRequest request, CancellationToken cancellationToken)
        => Ok(await _claims.AssignAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/start-review")]
    [Authorize(Roles = Roles.Officer)]
    public async Task<ActionResult<ClaimDetailDto>> StartReview(int id, CancellationToken cancellationToken)
        => Ok(await _claims.StartReviewAsync(id, cancellationToken));

    [HttpPost("{id:int}/request-information")]
    [Authorize(Roles = Roles.Officer)]
    public async Task<ActionResult<ClaimDetailDto>> RequestInformation(int id, [FromBody] RequestInfoRequest request, CancellationToken cancellationToken)
        => Ok(await _claims.RequestInformationAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/information-requests/{requestId:int}/respond")]
    [Authorize(Roles = Roles.Claimant)]
    public async Task<ActionResult<ClaimDetailDto>> Respond(int id, int requestId, [FromBody] ProvideInfoRequest request, CancellationToken cancellationToken)
        => Ok(await _claims.ProvideInformationAsync(id, requestId, request, cancellationToken));

    [HttpPost("{id:int}/decision")]
    [Authorize(Roles = Roles.Officer)]
    public async Task<ActionResult<ClaimDetailDto>> Decide(int id, [FromBody] DecisionRequest request, CancellationToken cancellationToken)
        => Ok(await _claims.DecideAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/settle")]
    [Authorize(Roles = Roles.Officer + "," + Roles.Manager)]
    public async Task<ActionResult<ClaimDetailDto>> Settle(int id, CancellationToken cancellationToken)
        => Ok(await _claims.SettleAsync(id, cancellationToken));
}
