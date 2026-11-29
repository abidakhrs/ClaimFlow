using ClaimFlow.Api.Models.Entities;

namespace ClaimFlow.Tests;

public class ClaimStatusRulesTests
{
    [Theory]
    [InlineData(ClaimStatus.Submitted, ClaimStatus.UnderReview)]
    [InlineData(ClaimStatus.UnderReview, ClaimStatus.AdditionalInformationRequired)]
    [InlineData(ClaimStatus.UnderReview, ClaimStatus.Approved)]
    [InlineData(ClaimStatus.UnderReview, ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.AdditionalInformationRequired, ClaimStatus.UnderReview)]
    [InlineData(ClaimStatus.AdditionalInformationRequired, ClaimStatus.Approved)]
    [InlineData(ClaimStatus.Approved, ClaimStatus.Settled)]
    public void ValidTransitions_AreAllowed(ClaimStatus from, ClaimStatus to)
        => Assert.True(ClaimStatusRules.CanTransition(from, to));

    [Theory]
    [InlineData(ClaimStatus.Submitted, ClaimStatus.Approved)]
    [InlineData(ClaimStatus.Submitted, ClaimStatus.Settled)]
    [InlineData(ClaimStatus.UnderReview, ClaimStatus.Settled)]
    [InlineData(ClaimStatus.AdditionalInformationRequired, ClaimStatus.Settled)]
    [InlineData(ClaimStatus.Approved, ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.Rejected, ClaimStatus.Settled)]
    [InlineData(ClaimStatus.Rejected, ClaimStatus.UnderReview)]
    [InlineData(ClaimStatus.Settled, ClaimStatus.UnderReview)]
    [InlineData(ClaimStatus.Settled, ClaimStatus.Approved)]
    public void InvalidTransitions_AreRejected(ClaimStatus from, ClaimStatus to)
        => Assert.False(ClaimStatusRules.CanTransition(from, to));

    [Fact]
    public void OutstandingStatuses_IncludeApprovedButNotRejectedOrSettled()
    {
        Assert.True(ClaimStatusRules.IsOutstanding(ClaimStatus.Submitted));
        Assert.True(ClaimStatusRules.IsOutstanding(ClaimStatus.UnderReview));
        Assert.True(ClaimStatusRules.IsOutstanding(ClaimStatus.AdditionalInformationRequired));
        Assert.True(ClaimStatusRules.IsOutstanding(ClaimStatus.Approved));
        Assert.False(ClaimStatusRules.IsOutstanding(ClaimStatus.Rejected));
        Assert.False(ClaimStatusRules.IsOutstanding(ClaimStatus.Settled));
    }
}
