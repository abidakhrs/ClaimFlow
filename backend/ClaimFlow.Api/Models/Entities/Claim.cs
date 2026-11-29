namespace ClaimFlow.Api.Models.Entities;

public class Claim
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;

    public string ClaimantId { get; set; } = string.Empty;
    public ApplicationUser? Claimant { get; set; }

    public ClaimType Type { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public DateTime IncidentDate { get; set; }
    public string IncidentLocation { get; set; } = string.Empty;

    public decimal EstimatedAmount { get; set; }
    public string? CurrentReviewRemarks { get; set; }

    public string? AssignedOfficerId { get; set; }
    public ApplicationUser? AssignedOfficer { get; set; }
    public DateTime? AssignedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }
    public DateTime? SettledAt { get; set; }

    public ICollection<ClaimStatusHistory> StatusHistory { get; set; } = new List<ClaimStatusHistory>();
    public ICollection<ClaimDocument> Documents { get; set; } = new List<ClaimDocument>();
    public ICollection<ClaimAssignmentHistory> AssignmentHistory { get; set; } = new List<ClaimAssignmentHistory>();
    public ICollection<AdditionalInformationRequest> InformationRequests { get; set; } = new List<AdditionalInformationRequest>();
}

public class ClaimStatusHistory
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public Claim? Claim { get; set; }
    public ClaimStatus? FromStatus { get; set; }
    public ClaimStatus ToStatus { get; set; }
    public string? Remarks { get; set; }
    public string ChangedById { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}

public class ClaimAssignmentHistory
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public Claim? Claim { get; set; }
    public string? FromOfficerId { get; set; }
    public string? ToOfficerId { get; set; }
    public string PerformedById { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
}

public class AdditionalInformationRequest
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public Claim? Claim { get; set; }
    public string RequestedById { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public string? Response { get; set; }
    public DateTime? RespondedAt { get; set; }
}

public class ClaimDocument
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public Claim? Claim { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string UploadedById { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
