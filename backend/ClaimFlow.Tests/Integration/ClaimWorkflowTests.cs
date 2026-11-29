using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClaimFlow.Api.Models.Entities;

namespace ClaimFlow.Tests.Integration;

public class ClaimWorkflowTests : IntegrationTestBase, IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ClaimWorkflowTests(ApiFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Submit_Returns201_WithReferenceAndSubmittedStatus()
    {
        var claimant = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);

        var response = await claimant.PostAsJsonAsync("/api/claims", new
        {
            type = "Motor",
            title = "Bumper scratch",
            description = "Scratched the rear bumper while reversing out of the garage.",
            incidentDate = DateTime.UtcNow.AddDays(-1),
            incidentLocation = "Sandton",
            estimatedAmount = 1200m
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Matches(@"^CF-\d{4}-\d{6}$", body.GetProperty("reference").GetString()!);
        Assert.Equal("Submitted", body.GetProperty("status").GetString());
        Assert.Equal(1200m, body.GetProperty("estimatedAmount").GetDecimal());
    }

    [Fact]
    public async Task Submit_FutureIncidentDate_Returns400()
    {
        var claimant = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);
        var response = await claimant.PostAsJsonAsync("/api/claims", new
        {
            type = "Motor",
            title = "Future claim",
            description = "This incident has not happened yet but is described anyway.",
            incidentDate = DateTime.UtcNow.AddDays(3),
            incidentLocation = "Nowhere",
            estimatedAmount = 100m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FullWorkflow_PickUp_Review_Info_Decide_Settle()
    {
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail), 2500m);
        var officer = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);
        var claimant = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);

        Assert.Equal("Submitted", await StatusAsync(await officer.PostAsync($"/api/claims/{id}/pick-up", null)));

        var review = await officer.PostAsync($"/api/claims/{id}/start-review", null);
        Assert.Equal("UnderReview", await StatusAsync(review));

        var info = await officer.PostAsJsonAsync($"/api/claims/{id}/request-information",
            new { message = "Please provide photographs of the damage." });
        var infoBody = await info.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("AdditionalInformationRequired", infoBody.GetProperty("status").GetString());
        var requestId = infoBody.GetProperty("informationRequests").EnumerateArray().Last().GetProperty("id").GetInt32();

        var answered = await claimant.PostAsJsonAsync(
            $"/api/claims/{id}/information-requests/{requestId}/respond",
            new { response = "Photographs attached." });
        Assert.Equal("UnderReview", await StatusAsync(answered));

        var decision = await officer.PostAsJsonAsync($"/api/claims/{id}/decision",
            new { decision = "Approve", remarks = "Damage verified from photographs." });
        Assert.Equal("Approved", await StatusAsync(decision));

        var settled = await officer.PostAsync($"/api/claims/{id}/settle", null);
        var settledBody = await settled.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Settled", settledBody.GetProperty("status").GetString());

        var history = settledBody.GetProperty("statusHistory").EnumerateArray().ToList();
        Assert.Equal(5, history.Count);
        Assert.All(history, h => Assert.False(string.IsNullOrWhiteSpace(h.GetProperty("changedAt").GetString())));
    }

    [Fact]
    public async Task Reject_TerminatesClaim()
    {
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));
        var officer = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);

        await officer.PostAsync($"/api/claims/{id}/pick-up", null);
        await officer.PostAsync($"/api/claims/{id}/start-review", null);
        var reject = await officer.PostAsJsonAsync($"/api/claims/{id}/decision",
            new { decision = "Reject", remarks = "Not covered under policy terms." });
        Assert.Equal("Rejected", await StatusAsync(reject));

        var further = await officer.PostAsync($"/api/claims/{id}/settle", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, further.StatusCode);
    }

    [Fact]
    public async Task Settle_UnderReview_Returns422_InvalidTransition()
    {
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));
        var officer = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);
        await officer.PostAsync($"/api/claims/{id}/pick-up", null);
        await officer.PostAsync($"/api/claims/{id}/start-review", null);

        var response = await officer.PostAsync($"/api/claims/{id}/settle", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("invalid_status_transition", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Decide_BeforeReview_Returns422()
    {
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));
        var officer = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);
        await officer.PostAsync($"/api/claims/{id}/pick-up", null);

        var response = await officer.PostAsJsonAsync($"/api/claims/{id}/decision",
            new { decision = "Approve", remarks = "Trying to skip the review." });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task PickUp_AlreadyAssigned_Returns409()
    {
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));
        var officer1 = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);
        var officer2 = await _factory.AuthenticatedClientAsync(ApiFactory.Officer2Email);

        Assert.Equal(HttpStatusCode.OK, (await officer1.PostAsync($"/api/claims/{id}/pick-up", null)).StatusCode);
        var conflict = await officer2.PostAsync($"/api/claims/{id}/pick-up", null);

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var body = await conflict.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("conflict", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Act_OnUnassignedClaim_Returns409()
    {
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));
        var officer = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);

        var response = await officer.PostAsync($"/api/claims/{id}/start-review", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Act_OnOtherOfficersClaim_Returns403()
    {
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));
        var officer1 = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);
        var officer2 = await _factory.AuthenticatedClientAsync(ApiFactory.Officer2Email);
        await officer1.PostAsync($"/api/claims/{id}/pick-up", null);

        var response = await officer2.PostAsync($"/api/claims/{id}/start-review", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<string> StatusAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("status").GetString()!;
    }
}
