using ClaimFlow.Api.Common;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Interfaces;
using ClaimFlow.Api.Messaging;
using ClaimFlow.Api.Models.DTOs;
using ClaimFlow.Api.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

public interface IClaimService
{
    Task<ClaimDetailDto> SubmitAsync(SubmitClaimRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ClaimSummaryDto>> ListMineAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<ClaimSummaryDto>> ListAsync(ClaimStatus? status, ClaimType? type, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<ClaimSummaryDto>> ListQueueAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<ClaimSummaryDto>> ListMyWorkloadAsync(ClaimStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> GetAsync(int id, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> PickUpAsync(int id, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> AssignAsync(int id, AssignClaimRequest request, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> StartReviewAsync(int id, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> RequestInformationAsync(int id, RequestInfoRequest request, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> ProvideInformationAsync(int id, int requestId, ProvideInfoRequest request, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> DecideAsync(int id, DecisionRequest request, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> SettleAsync(int id, CancellationToken cancellationToken = default);
}

public class ClaimService : IClaimService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IEventPublisher _events;
    private readonly UserManager<ApplicationUser> _users;

    public ClaimService(AppDbContext db, ICurrentUser user, IEventPublisher events, UserManager<ApplicationUser> users)
    {
        _db = db;
        _user = user;
        _events = events;
        _users = users;
    }

    public async Task<ClaimDetailDto> SubmitAsync(SubmitClaimRequest request, CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        if (request.IncidentDate.Date > DateTime.UtcNow.Date)
        {
            throw AppException.BadRequest("Incident date cannot be in the future.");
        }

        if (!Enum.IsDefined(request.Type))
        {
            throw AppException.BadRequest("Claim type must be Motor or Property.");
        }

        var claim = new Claim
        {
            ClaimantId = userId,
            Type = request.Type,
            Status = ClaimStatus.Submitted,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            IncidentDate = request.IncidentDate,
            IncidentLocation = request.IncidentLocation.Trim(),
            EstimatedAmount = decimal.Round(request.EstimatedAmount, 2),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        claim.StatusHistory.Add(new ClaimStatusHistory
        {
            FromStatus = null,
            ToStatus = ClaimStatus.Submitted,
            ChangedById = userId,
            ChangedAt = claim.CreatedAt,
            Remarks = "Claim submitted."
        });

        _db.Claims.Add(claim);
        await _db.SaveChangesAsync(cancellationToken);

        claim.Reference = ClaimReferences.Generate(claim.Id);
        await _db.SaveChangesAsync(cancellationToken);

        await _events.PublishAsync("ClaimSubmitted", new
        {
            claimId = claim.Id,
            claim.Reference,
            claim.EstimatedAmount,
            claim.Type,
            claim.ClaimantId
        }, cancellationToken);

        return await GetAsync(claim.Id, cancellationToken);
    }

    public async Task<PagedResult<ClaimSummaryDto>> ListMineAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var query = _db.Claims.AsNoTracking()
            .Include(c => c.AssignedOfficer)
            .Where(c => c.ClaimantId == userId)
            .OrderByDescending(c => c.CreatedAt);

        return await ToPagedAsync(query, page, pageSize, cancellationToken);
    }

    public async Task<PagedResult<ClaimSummaryDto>> ListAsync(ClaimStatus? status, ClaimType? type, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (!_user.IsOfficerOrManager())
        {
            throw AppException.Forbidden("Only officers and managers can list all claims.");
        }

        var query = _db.Claims.AsNoTracking()
            .Include(c => c.AssignedOfficer)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status);
        }

        if (type.HasValue)
        {
            query = query.Where(c => c.Type == type);
        }

        return await ToPagedAsync(query.OrderByDescending(c => c.CreatedAt), page, pageSize, cancellationToken);
    }

    public async Task<PagedResult<ClaimSummaryDto>> ListQueueAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (!_user.IsInRole(Roles.Officer) && !_user.IsInRole(Roles.Manager))
        {
            throw AppException.Forbidden("Only officers can view the claim queue.");
        }

        var query = _db.Claims.AsNoTracking()
            .Include(c => c.AssignedOfficer)
            .Where(c => c.AssignedOfficerId == null &&
                        (c.Status == ClaimStatus.Submitted || c.Status == ClaimStatus.UnderReview))
            .OrderBy(c => c.CreatedAt);

        return await ToPagedAsync(query, page, pageSize, cancellationToken);
    }

    public async Task<PagedResult<ClaimSummaryDto>> ListMyWorkloadAsync(ClaimStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var query = _db.Claims.AsNoTracking()
            .Include(c => c.AssignedOfficer)
            .Where(c => c.AssignedOfficerId == userId);

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status);
        }

        return await ToPagedAsync(query.OrderByDescending(c => c.UpdatedAt), page, pageSize, cancellationToken);
    }

    public async Task<ClaimDetailDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var claim = await LoadAsync(id, tracking: false, cancellationToken);
        EnsureVisible(claim);
        return ClaimMapping.ToDetail(claim);
    }

    public async Task<ClaimDetailDto> PickUpAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!_user.IsInRole(Roles.Officer))
        {
            throw AppException.Forbidden("Only officers can pick up claims.");
        }

        var officerId = RequireUserId();

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claim = await LoadAsync(id, tracking: true, cancellationToken);
        EnsureVisible(claim);

        if (claim.AssignedOfficerId is not null)
        {
            throw AppException.Conflict(
                claim.AssignedOfficerId == officerId
                    ? "This claim is already assigned to you."
                    : "This claim has already been assigned to another officer.");
        }

        if (claim.Status is ClaimStatus.Rejected or ClaimStatus.Settled or ClaimStatus.Approved)
        {
            throw AppException.InvalidTransition($"A claim in status '{claim.Status}' cannot be picked up.");
        }

        var now = DateTime.UtcNow;
        claim.AssignedOfficerId = officerId;
        claim.AssignedAt = now;
        claim.UpdatedAt = now;
        claim.AssignmentHistory.Add(new ClaimAssignmentHistory
        {
            ToOfficerId = officerId,
            PerformedById = officerId,
            Action = "PickedUp",
            PerformedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _events.PublishAsync("ClaimAssigned", new
        {
            claimId = claim.Id,
            claim.Reference,
            officerId
        }, cancellationToken);

        return await GetAsync(claim.Id, cancellationToken);
    }

    public async Task<ClaimDetailDto> AssignAsync(int id, AssignClaimRequest request, CancellationToken cancellationToken = default)
    {
        if (!_user.IsInRole(Roles.Manager))
        {
            throw AppException.Forbidden("Only managers can assign claims to officers.");
        }

        if (string.IsNullOrWhiteSpace(request.OfficerId))
        {
            throw AppException.BadRequest("OfficerId is required.");
        }

        var officer = await _users.FindByIdAsync(request.OfficerId);
        if (officer is not null && !await _users.IsInRoleAsync(officer, Roles.Officer))
        {
            officer = null;
        }

        if (officer is null)
        {
            throw AppException.BadRequest("Selected user is not a valid officer.");
        }

        var actorId = RequireUserId();

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claim = await LoadAsync(id, tracking: true, cancellationToken);

        if (claim.AssignedOfficerId == officer.Id)
        {
            throw AppException.Conflict("This claim is already assigned to that officer.");
        }

        if (claim.Status is ClaimStatus.Rejected or ClaimStatus.Settled)
        {
            throw AppException.InvalidTransition($"A claim in status '{claim.Status}' cannot be reassigned.");
        }

        var now = DateTime.UtcNow;
        var from = claim.AssignedOfficerId;
        claim.AssignedOfficerId = officer.Id;
        claim.AssignedAt = now;
        claim.UpdatedAt = now;
        claim.AssignmentHistory.Add(new ClaimAssignmentHistory
        {
            FromOfficerId = from,
            ToOfficerId = officer.Id,
            PerformedById = actorId,
            Action = from is null ? "Assigned" : "Reassigned",
            PerformedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _events.PublishAsync("ClaimAssigned", new
        {
            claimId = claim.Id,
            claim.Reference,
            officerId = officer.Id,
            assignedBy = actorId
        }, cancellationToken);

        return await GetAsync(claim.Id, cancellationToken);
    }

    public async Task<ClaimDetailDto> StartReviewAsync(int id, CancellationToken cancellationToken = default)
    {
        var actorId = RequireUserId();
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claim = await LoadAsync(id, tracking: true, cancellationToken);
        EnsureAssignedOfficer(claim);

        TransitionStatus(claim, ClaimStatus.UnderReview, actorId, "Review started.");
        claim.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return await GetAsync(claim.Id, cancellationToken);
    }

    public async Task<ClaimDetailDto> RequestInformationAsync(int id, RequestInfoRequest request, CancellationToken cancellationToken = default)
    {
        var actorId = RequireUserId();
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claim = await LoadAsync(id, tracking: true, cancellationToken);
        EnsureAssignedOfficer(claim);

        if (claim.Status != ClaimStatus.UnderReview && claim.Status != ClaimStatus.AdditionalInformationRequired)
        {
            throw AppException.InvalidTransition(
                $"Additional information can only be requested while a claim is under review. Current status: {claim.Status}.");
        }

        var now = DateTime.UtcNow;
        claim.InformationRequests.Add(new AdditionalInformationRequest
        {
            RequestedById = actorId,
            Message = request.Message.Trim(),
            RequestedAt = now
        });

        if (claim.Status == ClaimStatus.UnderReview)
        {
            TransitionStatus(claim, ClaimStatus.AdditionalInformationRequired, actorId, request.Message.Trim());
        }

        claim.UpdatedAt = now;
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _events.PublishAsync("AdditionalInformationRequested", new
        {
            claimId = claim.Id,
            claim.Reference,
            requestedBy = actorId
        }, cancellationToken);

        return await GetAsync(claim.Id, cancellationToken);
    }

    public async Task<ClaimDetailDto> ProvideInformationAsync(int id, int requestId, ProvideInfoRequest request, CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claim = await LoadAsync(id, tracking: true, cancellationToken);

        if (claim.ClaimantId != userId)
        {
            throw AppException.Forbidden("Only the claimant can respond to information requests.");
        }

        if (claim.Status != ClaimStatus.AdditionalInformationRequired)
        {
            throw AppException.InvalidTransition(
                $"No additional information is currently required for this claim. Current status: {claim.Status}.");
        }

        var infoRequest = claim.InformationRequests.FirstOrDefault(r => r.Id == requestId)
            ?? throw AppException.NotFound("Information request not found for this claim.");

        if (infoRequest.RespondedAt is not null)
        {
            throw AppException.Conflict("This information request has already been answered.");
        }

        var now = DateTime.UtcNow;
        infoRequest.Response = request.Response.Trim();
        infoRequest.RespondedAt = now;

        TransitionStatus(claim, ClaimStatus.UnderReview, userId, "Additional information provided by claimant.");
        claim.UpdatedAt = now;

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return await GetAsync(claim.Id, cancellationToken);
    }

    public async Task<ClaimDetailDto> DecideAsync(int id, DecisionRequest request, CancellationToken cancellationToken = default)
    {
        var actorId = RequireUserId();
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claim = await LoadAsync(id, tracking: true, cancellationToken);
        EnsureAssignedOfficer(claim);

        var target = request.Decision.Equals("Approve", StringComparison.OrdinalIgnoreCase)
            ? ClaimStatus.Approved
            : ClaimStatus.Rejected;

        if (claim.Status != ClaimStatus.UnderReview && claim.Status != ClaimStatus.AdditionalInformationRequired)
        {
            throw AppException.InvalidTransition(
                $"A decision can only be made on a claim under review. Current status: {claim.Status}.");
        }

        var now = DateTime.UtcNow;
        TransitionStatus(claim, target, actorId, request.Remarks.Trim());
        claim.CurrentReviewRemarks = request.Remarks.Trim();
        claim.DecidedAt = now;
        claim.UpdatedAt = now;

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _events.PublishAsync("ClaimDecisionMade", new
        {
            claimId = claim.Id,
            claim.Reference,
            decision = target.ToString(),
            decidedBy = actorId
        }, cancellationToken);

        return await GetAsync(claim.Id, cancellationToken);
    }

    public async Task<ClaimDetailDto> SettleAsync(int id, CancellationToken cancellationToken = default)
    {
        var actorId = RequireUserId();
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claim = await LoadAsync(id, tracking: true, cancellationToken);

        if (!_user.IsOfficerOrManager())
        {
            throw AppException.Forbidden("Only officers or managers can settle claims.");
        }

        if (_user.IsInRole(Roles.Officer))
        {
            EnsureAssignedOfficer(claim);
        }

        if (claim.Status != ClaimStatus.Approved)
        {
            throw AppException.InvalidTransition("Only an approved claim can be settled.");
        }

        var now = DateTime.UtcNow;
        TransitionStatus(claim, ClaimStatus.Settled, actorId, "Claim settled.");
        claim.SettledAt = now;
        claim.UpdatedAt = now;

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return await GetAsync(claim.Id, cancellationToken);
    }

    private void TransitionStatus(Claim claim, ClaimStatus target, string actorId, string? remarks)
    {
        if (!ClaimStatusRules.CanTransition(claim.Status, target))
        {
            throw AppException.InvalidTransition($"Cannot change claim status from {claim.Status} to {target}.");
        }

        claim.StatusHistory.Add(new ClaimStatusHistory
        {
            FromStatus = claim.Status,
            ToStatus = target,
            ChangedById = actorId,
            ChangedAt = DateTime.UtcNow,
            Remarks = remarks
        });
        claim.Status = target;
    }

    private void EnsureAssignedOfficer(Claim claim)
    {
        var userId = RequireUserId();
        if (!_user.IsInRole(Roles.Officer))
        {
            throw AppException.Forbidden("Only the assigned officer can perform this action.");
        }

        if (claim.AssignedOfficerId is null)
        {
            throw AppException.Conflict("Pick up this claim before performing this action.");
        }

        if (claim.AssignedOfficerId != userId)
        {
            throw AppException.Forbidden("This claim is assigned to another officer.");
        }
    }

    private void EnsureVisible(Claim claim)
    {
        if (_user.IsOfficerOrManager())
        {
            return;
        }

        if (claim.ClaimantId != RequireUserId())
        {
            throw AppException.Forbidden("You are not allowed to access this claim.");
        }
    }

    private string RequireUserId() => _user.UserId ?? throw AppException.Forbidden(ErrorCodes.Unauthorized);

    private async Task<Claim> LoadAsync(int id, bool tracking, CancellationToken cancellationToken)
    {
        var query = _db.Claims
            .Include(c => c.Claimant)
            .Include(c => c.AssignedOfficer)
            .Include(c => c.StatusHistory)
            .Include(c => c.AssignmentHistory)
            .Include(c => c.InformationRequests)
            .Include(c => c.Documents)
            .AsQueryable();

        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw AppException.NotFound($"Claim {id} was not found.");
    }

    private static async Task<PagedResult<ClaimSummaryDto>> ToPagedAsync(
        IQueryable<Claim> query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var (p, size) = Pagination.Normalize(page, pageSize);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((p - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new PagedResult<ClaimSummaryDto>
        {
            Items = items.Select(ClaimMapping.ToSummary).ToList(),
            Page = p,
            PageSize = size,
            TotalCount = total
        };
    }
}
