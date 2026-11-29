namespace ClaimFlow.Api.Models.Entities;

public enum ClaimType
{
    Motor = 1,
    Property = 2
}

public enum ClaimStatus
{
    Submitted = 1,
    UnderReview = 2,
    AdditionalInformationRequired = 3,
    Approved = 4,
    Rejected = 5,
    Settled = 6
}

public static class ClaimStatusRules
{
    private static readonly IReadOnlyDictionary<ClaimStatus, ClaimStatus[]> AllowedTransitions =
        new Dictionary<ClaimStatus, ClaimStatus[]>
        {
            [ClaimStatus.Submitted] = new[] { ClaimStatus.UnderReview },
            [ClaimStatus.UnderReview] = new[]
            {
                ClaimStatus.AdditionalInformationRequired,
                ClaimStatus.Approved,
                ClaimStatus.Rejected
            },
            [ClaimStatus.AdditionalInformationRequired] = new[]
            {
                ClaimStatus.UnderReview,
                ClaimStatus.Approved,
                ClaimStatus.Rejected
            },
            [ClaimStatus.Approved] = new[] { ClaimStatus.Settled },
            [ClaimStatus.Rejected] = Array.Empty<ClaimStatus>(),
            [ClaimStatus.Settled] = Array.Empty<ClaimStatus>()
        };

    public static bool CanTransition(ClaimStatus from, ClaimStatus to) =>
        AllowedTransitions.TryGetValue(from, out var next) && next.Contains(to);

    public static bool IsOutstanding(ClaimStatus status) => status switch
    {
        ClaimStatus.Submitted => true,
        ClaimStatus.UnderReview => true,
        ClaimStatus.AdditionalInformationRequired => true,
        ClaimStatus.Approved => true,
        _ => false
    };
}
