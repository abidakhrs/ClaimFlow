using ClaimFlow.Api.Messaging;
using ClaimFlow.Api.Models.Entities;
using ClaimFlow.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Tests;

public class ClaimServiceTests
{
    [Fact]
    public async Task SubmitAsync_AssignsReferenceAndCreatesInitialHistory()
    {
        var (db, ctx) = TestDatabase.Create();
        ctx.UserId = TestDatabase.TestClaimantId;
        var service = new ClaimService(db.Context, ctx, new NullEventPublisher(TestDatabase.Logger<NullEventPublisher>()), TestDatabase.UserManager(db.Context));

        var claim = await service.SubmitAsync(new Api.Models.DTOs.SubmitClaimRequest
        {
            Type = ClaimType.Motor,
            Title = "Bumper damage",
            Description = "The rear bumper was damaged in a parking lot.",
            IncidentDate = DateTime.UtcNow.AddDays(-1),
            IncidentLocation = "Sandton",
            EstimatedAmount = 1000m
        });

        Assert.StartsWith("CF-", claim.Reference);
        Assert.Equal(ClaimStatus.Submitted, claim.Status);
        Assert.Single(claim.StatusHistory);
        Assert.Null(claim.StatusHistory[0].FromStatus);
        Assert.Equal(ClaimStatus.Submitted, claim.StatusHistory[0].ToStatus);
    }

    [Fact]
    public async Task SubmitAsync_RejectsFutureIncidentDate()
    {
        var (db, ctx) = TestDatabase.Create();
        ctx.UserId = TestDatabase.TestClaimantId;
        var service = new ClaimService(db.Context, ctx, new NullEventPublisher(TestDatabase.Logger<NullEventPublisher>()), TestDatabase.UserManager(db.Context));

        await Assert.ThrowsAsync<Api.Common.AppException>(() => service.SubmitAsync(new Api.Models.DTOs.SubmitClaimRequest
        {
            Type = ClaimType.Motor,
            Title = "Future claim",
            Description = "This incident has not happened yet.",
            IncidentDate = DateTime.UtcNow.AddDays(2),
            IncidentLocation = "Nowhere",
            EstimatedAmount = 100m
        }));
    }

    [Fact]
    public async Task PickUpAsync_PreventsConflictingAssignment()
    {
        var (db, ctx) = TestDatabase.Create();
        db.Context.Users.Add(TestDatabase.Officer("officer-1", "Olive"));
        db.Context.Users.Add(TestDatabase.Officer("officer-2", "Owen"));
        var claim = TestDatabase.Claim(TestDatabase.TestClaimantId);
        db.Context.Claims.Add(claim);
        await db.Context.SaveChangesAsync();

        ctx.UserId = "officer-1";
        ctx.Roles.Add(Roles.Officer);
        var service = new ClaimService(db.Context, ctx, new NullEventPublisher(TestDatabase.Logger<NullEventPublisher>()), TestDatabase.UserManager(db.Context));

        var assigned = await service.PickUpAsync(claim.Id);
        Assert.Equal("officer-1", assigned.AssignedOfficerId);

        ctx.UserId = "officer-2";
        await Assert.ThrowsAsync<Api.Common.AppException>(() => service.PickUpAsync(claim.Id));
    }

    [Fact]
    public async Task FullWorkflow_FromSubmissionToSettlement()
    {
        var (db, ctx) = TestDatabase.Create();
        db.Context.Users.Add(TestDatabase.Officer("officer-1", "Olive"));
        var claim = TestDatabase.Claim(TestDatabase.TestClaimantId);
        db.Context.Claims.Add(claim);
        await db.Context.SaveChangesAsync();

        var service = new ClaimService(db.Context, ctx, new NullEventPublisher(TestDatabase.Logger<NullEventPublisher>()), TestDatabase.UserManager(db.Context));

        ctx.UserId = "officer-1";
        ctx.Roles.Add(Roles.Officer);

        var picked = await service.PickUpAsync(claim.Id);
        Assert.Equal(ClaimStatus.Submitted, picked.Status);

        var review = await service.StartReviewAsync(claim.Id);
        Assert.Equal(ClaimStatus.UnderReview, review.Status);

        var info = await service.RequestInformationAsync(claim.Id, new Api.Models.DTOs.RequestInfoRequest
        {
            Message = "Please provide photographs of the damage."
        });
        Assert.Equal(ClaimStatus.AdditionalInformationRequired, info.Status);
        var infoRequestId = info.InformationRequests.Single().Id;

        ctx.UserId = TestDatabase.TestClaimantId;
        ctx.Roles.Clear();
        ctx.Roles.Add(Roles.Claimant);
        var responded = await service.ProvideInformationAsync(claim.Id, infoRequestId, new Api.Models.DTOs.ProvideInfoRequest
        {
            Response = "Photographs uploaded."
        });
        Assert.Equal(ClaimStatus.UnderReview, responded.Status);

        ctx.UserId = "officer-1";
        ctx.Roles.Clear();
        ctx.Roles.Add(Roles.Officer);
        var decided = await service.DecideAsync(claim.Id, new Api.Models.DTOs.DecisionRequest
        {
            Decision = "Approve",
            Remarks = "Damage verified from photos."
        });
        Assert.Equal(ClaimStatus.Approved, decided.Status);

        var settled = await service.SettleAsync(claim.Id);
        Assert.Equal(ClaimStatus.Settled, settled.Status);
        Assert.Equal(5, settled.StatusHistory.Count);
    }

    [Fact]
    public async Task SettleAsync_RejectsClaimThatIsNotApproved()
    {
        var (db, ctx) = TestDatabase.Create();
        db.Context.Users.Add(TestDatabase.Officer("officer-1", "Olive"));
        var claim = TestDatabase.Claim(TestDatabase.TestClaimantId);
        db.Context.Claims.Add(claim);
        await db.Context.SaveChangesAsync();

        ctx.UserId = "officer-1";
        ctx.Roles.Add(Roles.Officer);
        var service = new ClaimService(db.Context, ctx, new NullEventPublisher(TestDatabase.Logger<NullEventPublisher>()), TestDatabase.UserManager(db.Context));

        await Assert.ThrowsAsync<Api.Common.AppException>(() => service.SettleAsync(claim.Id));
    }

    [Fact]
    public async Task GetAsync_ForbidsClaimantAccessingSomeoneElsesClaim()
    {
        var (db, ctx) = TestDatabase.Create();
        var claim = TestDatabase.Claim(TestDatabase.TestClaimantId);
        db.Context.Claims.Add(claim);
        await db.Context.SaveChangesAsync();

        ctx.UserId = "intruder";
        ctx.Roles.Add(Roles.Claimant);
        var service = new ClaimService(db.Context, ctx, new NullEventPublisher(TestDatabase.Logger<NullEventPublisher>()), TestDatabase.UserManager(db.Context));

        await Assert.ThrowsAsync<Api.Common.AppException>(() => service.GetAsync(claim.Id));
    }

    [Fact]
    public async Task DecideAsync_RequiresUnderReviewState()
    {
        var (db, ctx) = TestDatabase.Create();
        db.Context.Users.Add(TestDatabase.Officer("officer-1", "Olive"));
        var claim = TestDatabase.Claim(TestDatabase.TestClaimantId);
        claim.AssignedOfficerId = "officer-1";
        db.Context.Claims.Add(claim);
        await db.Context.SaveChangesAsync();

        ctx.UserId = "officer-1";
        ctx.Roles.Add(Roles.Officer);
        var service = new ClaimService(db.Context, ctx, new NullEventPublisher(TestDatabase.Logger<NullEventPublisher>()), TestDatabase.UserManager(db.Context));

        await Assert.ThrowsAsync<Api.Common.AppException>(() => service.DecideAsync(claim.Id, new Api.Models.DTOs.DecisionRequest
        {
            Decision = "Approve",
            Remarks = "Trying to skip review."
        }));
    }

    [Fact]
    public async Task PickUpAsync_ForbidsNonOfficer()
    {
        var (db, ctx) = TestDatabase.Create();
        var claim = TestDatabase.Claim(TestDatabase.TestClaimantId);
        db.Context.Claims.Add(claim);
        await db.Context.SaveChangesAsync();

        ctx.UserId = TestDatabase.TestClaimantId;
        ctx.Roles.Add(Roles.Claimant);
        var service = new ClaimService(db.Context, ctx, new NullEventPublisher(TestDatabase.Logger<NullEventPublisher>()), TestDatabase.UserManager(db.Context));

        await Assert.ThrowsAsync<Api.Common.AppException>(() => service.PickUpAsync(claim.Id));
    }
}
