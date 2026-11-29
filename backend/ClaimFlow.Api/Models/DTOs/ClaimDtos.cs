using System.ComponentModel.DataAnnotations;
using ClaimFlow.Api.Models.Entities;

namespace ClaimFlow.Api.Models.DTOs;

public class SubmitClaimRequest
{
    [Required]
    public ClaimType Type { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(4000), MinLength(10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime IncidentDate { get; set; }

    [Required, MaxLength(300)]
    public string IncidentLocation { get; set; } = string.Empty;

    [Range(1, 100_000_000)]
    public decimal EstimatedAmount { get; set; }
}

public class ClaimSummaryDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public ClaimType Type { get; set; }
    public ClaimStatus Status { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal EstimatedAmount { get; set; }
    public string? AssignedOfficerName { get; set; }
    public DateTime IncidentDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ClaimDetailDto : ClaimSummaryDto
{
    public string Description { get; set; } = string.Empty;
    public string IncidentLocation { get; set; } = string.Empty;
    public string? CurrentReviewRemarks { get; set; }
    public string ClaimantId { get; set; } = string.Empty;
    public string ClaimantName { get; set; } = string.Empty;
    public string? AssignedOfficerId { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime? SettledAt { get; set; }
    public IReadOnlyList<StatusHistoryDto> StatusHistory { get; set; } = Array.Empty<StatusHistoryDto>();
    public IReadOnlyList<AssignmentHistoryDto> AssignmentHistory { get; set; } = Array.Empty<AssignmentHistoryDto>();
    public IReadOnlyList<InformationRequestDto> InformationRequests { get; set; } = Array.Empty<InformationRequestDto>();
    public IReadOnlyList<DocumentDto> Documents { get; set; } = Array.Empty<DocumentDto>();
}

public class StatusHistoryDto
{
    public ClaimStatus? FromStatus { get; set; }
    public ClaimStatus ToStatus { get; set; }
    public string? Remarks { get; set; }
    public string ChangedByName { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}

public class AssignmentHistoryDto
{
    public string Action { get; set; } = string.Empty;
    public string? FromOfficerName { get; set; }
    public string? ToOfficerName { get; set; }
    public string PerformedByName { get; set; } = string.Empty;
    public DateTime PerformedAt { get; set; }
}

public class InformationRequestDto
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public string? Response { get; set; }
    public DateTime? RespondedAt { get; set; }
}

public class DocumentDto
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class UploadDocumentRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;
}

public class RequestInfoRequest
{
    [Required, MinLength(5), MaxLength(2000)]
    public string Message { get; set; } = string.Empty;
}

public class ProvideInfoRequest
{
    [Required, MinLength(5), MaxLength(2000)]
    public string Response { get; set; } = string.Empty;
}

public class DecisionRequest
{
    [Required]
    [RegularExpression("^(Approve|Reject)$", ErrorMessage = "Decision must be Approve or Reject.")]
    public string Decision { get; set; } = string.Empty;

    [Required, MinLength(5), MaxLength(2000)]
    public string Remarks { get; set; } = string.Empty;
}

public class AssignClaimRequest
{
    public string? OfficerId { get; set; }
}
