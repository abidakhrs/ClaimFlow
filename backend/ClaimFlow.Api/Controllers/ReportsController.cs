using ClaimFlow.Api.Models.DTOs;
using ClaimFlow.Api.Models.Entities;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportingService _reports;

    public ReportsController(IReportingService reports)
    {
        _reports = reports;
    }

    [HttpGet("liability-exposure")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<ActionResult<LiabilityExposureDto>> LiabilityExposure(CancellationToken cancellationToken)
        => Ok(await _reports.GetLiabilityExposureAsync(cancellationToken));

    [HttpGet("outstanding")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<ActionResult<OutstandingClaimsSummaryDto>> Outstanding(CancellationToken cancellationToken)
        => Ok(await _reports.GetOutstandingSummaryAsync(cancellationToken));

    [HttpGet("officer-workload")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<ActionResult<IReadOnlyList<OfficerWorkloadDto>>> OfficerWorkload(CancellationToken cancellationToken)
        => Ok(await _reports.GetOfficerWorkloadAsync(cancellationToken));
}
