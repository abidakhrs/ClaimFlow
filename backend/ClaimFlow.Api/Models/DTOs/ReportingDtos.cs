namespace ClaimFlow.Api.Models.DTOs;

public class LiabilityExposureDto
{
    public decimal TotalExposure { get; set; }
    public int OutstandingClaimCount { get; set; }
    public IReadOnlyDictionary<string, decimal> ExposureByStatus { get; set; } = new Dictionary<string, decimal>();
    public string Note { get; set; } =
        "MVP estimate: sum of estimated amounts for outstanding claims (Submitted, Under Review, " +
        "Additional Information Required and Approved but not Settled). Not an actuarial reserve calculation.";
}

public class ClaimsByStatusDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal EstimatedAmount { get; set; }
}

public class OutstandingClaimsSummaryDto
{
    public int OutstandingCount { get; set; }
    public decimal OutstandingEstimatedAmount { get; set; }
    public int AwaitingPickupCount { get; set; }
    public int AwaitingClaimantInfoCount { get; set; }
    public IReadOnlyList<ClaimsByStatusDto> ByStatus { get; set; } = Array.Empty<ClaimsByStatusDto>();
}

public class OfficerWorkloadDto
{
    public string OfficerId { get; set; } = string.Empty;
    public string OfficerName { get; set; } = string.Empty;
    public int TotalAssigned { get; set; }
    public int UnderReview { get; set; }
    public int AdditionalInformationRequired { get; set; }
    public int Approved { get; set; }
    public int Settled { get; set; }
    public int Rejected { get; set; }
    public decimal AssignedExposure { get; set; }
}
