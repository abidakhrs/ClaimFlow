using ClaimFlow.Api.Data;
using ClaimFlow.Api.Models.DTOs;
using ClaimFlow.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

public interface IReportingService
{
    Task<LiabilityExposureDto> GetLiabilityExposureAsync(CancellationToken cancellationToken = default);
    Task<OutstandingClaimsSummaryDto> GetOutstandingSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OfficerWorkloadDto>> GetOfficerWorkloadAsync(CancellationToken cancellationToken = default);
}

public class ReportingService : IReportingService
{
    private readonly AppDbContext _db;

    public ReportingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<LiabilityExposureDto> GetLiabilityExposureAsync(CancellationToken cancellationToken = default)
    {
        var outstandingStatuses = Enum.GetValues<ClaimStatus>().Where(ClaimStatusRules.IsOutstanding).ToArray();

        var grouped = await _db.Claims.AsNoTracking()
            .Where(c => outstandingStatuses.Contains(c.Status))
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), Amount = g.Sum(c => c.EstimatedAmount) })
            .ToListAsync(cancellationToken);

        return new LiabilityExposureDto
        {
            TotalExposure = grouped.Sum(g => g.Amount),
            OutstandingClaimCount = grouped.Sum(g => g.Count),
            ExposureByStatus = grouped.ToDictionary(g => g.Status.ToString(), g => g.Amount)
        };
    }

    public async Task<OutstandingClaimsSummaryDto> GetOutstandingSummaryAsync(CancellationToken cancellationToken = default)
    {
        var outstandingStatuses = Enum.GetValues<ClaimStatus>().Where(ClaimStatusRules.IsOutstanding).ToArray();

        var byStatus = await _db.Claims.AsNoTracking()
            .Where(c => outstandingStatuses.Contains(c.Status))
            .GroupBy(c => c.Status)
            .Select(g => new ClaimsByStatusDto
            {
                Status = g.Key.ToString(),
                Count = g.Count(),
                EstimatedAmount = g.Sum(c => c.EstimatedAmount)
            })
            .ToListAsync(cancellationToken);

        var awaitingPickup = await _db.Claims.AsNoTracking()
            .CountAsync(c => c.AssignedOfficerId == null && outstandingStatuses.Contains(c.Status), cancellationToken);

        var awaitingInfo = await _db.Claims.AsNoTracking()
            .CountAsync(c => c.Status == ClaimStatus.AdditionalInformationRequired, cancellationToken);

        return new OutstandingClaimsSummaryDto
        {
            OutstandingCount = byStatus.Sum(s => s.Count),
            OutstandingEstimatedAmount = byStatus.Sum(s => s.EstimatedAmount),
            AwaitingPickupCount = awaitingPickup,
            AwaitingClaimantInfoCount = awaitingInfo,
            ByStatus = byStatus.OrderBy(s => s.Status).ToList()
        };
    }

    public async Task<IReadOnlyList<OfficerWorkloadDto>> GetOfficerWorkloadAsync(CancellationToken cancellationToken = default)
    {
        var officers = await _db.Users.AsNoTracking()
            .Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Officer)))
            .Select(u => new { u.Id, u.FirstName, u.LastName })
            .ToListAsync(cancellationToken);

        var assignments = await _db.Claims.AsNoTracking()
            .Where(c => c.AssignedOfficerId != null)
            .GroupBy(c => new { c.AssignedOfficerId, c.Status })
            .Select(g => new { g.Key.AssignedOfficerId, g.Key.Status, Count = g.Count(), Amount = g.Sum(c => c.EstimatedAmount) })
            .ToListAsync(cancellationToken);

        return officers.Select(o =>
        {
            var rows = assignments.Where(a => a.AssignedOfficerId == o.Id).ToList();
            return new OfficerWorkloadDto
            {
                OfficerId = o.Id,
                OfficerName = $"{o.FirstName} {o.LastName}".Trim(),
                TotalAssigned = rows.Sum(r => r.Count),
                UnderReview = rows.Where(r => r.Status == ClaimStatus.UnderReview).Sum(r => r.Count),
                AdditionalInformationRequired = rows.Where(r => r.Status == ClaimStatus.AdditionalInformationRequired).Sum(r => r.Count),
                Approved = rows.Where(r => r.Status == ClaimStatus.Approved).Sum(r => r.Count),
                Settled = rows.Where(r => r.Status == ClaimStatus.Settled).Sum(r => r.Count),
                Rejected = rows.Where(r => r.Status == ClaimStatus.Rejected).Sum(r => r.Count),
                AssignedExposure = rows.Where(r => ClaimStatusRules.IsOutstanding(r.Status)).Sum(r => r.Amount)
            };
        })
        .OrderByDescending(o => o.TotalAssigned)
        .ToList();
    }
}
