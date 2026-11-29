using ClaimFlow.Api.Models.DTOs;
using ClaimFlow.Api.Models.Entities;

namespace ClaimFlow.Api.Services;

internal static class ClaimMapping
{
    public static ClaimSummaryDto ToSummary(Claim c) => new()
    {
        Id = c.Id,
        Reference = c.Reference,
        Type = c.Type,
        Status = c.Status,
        Title = c.Title,
        EstimatedAmount = c.EstimatedAmount,
        AssignedOfficerName = c.AssignedOfficer?.FullName,
        IncidentDate = c.IncidentDate,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt
    };

    public static ClaimDetailDto ToDetail(Claim c) => new()
    {
        Id = c.Id,
        Reference = c.Reference,
        Type = c.Type,
        Status = c.Status,
        Title = c.Title,
        Description = c.Description,
        EstimatedAmount = c.EstimatedAmount,
        AssignedOfficerName = c.AssignedOfficer?.FullName,
        IncidentDate = c.IncidentDate,
        IncidentLocation = c.IncidentLocation,
        CurrentReviewRemarks = c.CurrentReviewRemarks,
        ClaimantId = c.ClaimantId,
        ClaimantName = c.Claimant?.FullName ?? string.Empty,
        AssignedOfficerId = c.AssignedOfficerId,
        AssignedAt = c.AssignedAt,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt,
        DecidedAt = c.DecidedAt,
        SettledAt = c.SettledAt,
        StatusHistory = c.StatusHistory
            .OrderBy(h => h.ChangedAt)
            .Select(h => new StatusHistoryDto
            {
                FromStatus = h.FromStatus,
                ToStatus = h.ToStatus,
                Remarks = h.Remarks,
                ChangedByName = h.ChangedById,
                ChangedAt = h.ChangedAt
            }).ToList(),
        AssignmentHistory = c.AssignmentHistory
            .OrderBy(h => h.PerformedAt)
            .Select(h => new AssignmentHistoryDto
            {
                Action = h.Action,
                FromOfficerName = h.FromOfficerId,
                ToOfficerName = h.ToOfficerId,
                PerformedByName = h.PerformedById,
                PerformedAt = h.PerformedAt
            }).ToList(),
        InformationRequests = c.InformationRequests
            .OrderBy(r => r.RequestedAt)
            .Select(r => new InformationRequestDto
            {
                Id = r.Id,
                Message = r.Message,
                RequestedAt = r.RequestedAt,
                Response = r.Response,
                RespondedAt = r.RespondedAt
            }).ToList(),
        Documents = c.Documents
            .OrderBy(d => d.UploadedAt)
            .Select(d => new DocumentDto
            {
                Id = d.Id,
                FileName = d.OriginalFileName,
                ContentType = d.ContentType,
                SizeBytes = d.SizeBytes,
                UploadedAt = d.UploadedAt
            }).ToList()
    };
}
