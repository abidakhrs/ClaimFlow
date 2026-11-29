using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClaimFlow.Tests.Integration;

public class AuthorizationTests : IntegrationTestBase, IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AuthorizationTests(ApiFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Anonymous_CannotAccessProtectedRoutes()
    {
        var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/claims")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/reports/liability-exposure")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/claims/queue")).StatusCode);
    }

    [Fact]
    public async Task Claimant_CannotListAllClaimsOrViewReports()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/claims")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/claims/queue")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/claims/workload")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/reports/liability-exposure")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/reports/outstanding")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users/officers")).StatusCode);
    }

    [Fact]
    public async Task OwnerClaimant_CanReadOwnClaim_ButNotAnotherClaimants()
    {
        var otherClaimantClient = await RegisterClaimantAsync();
        var claimantId = await _factory.UserIdAsync(ApiFactory.ClaimantEmail);
        var id = await _factory.CreateClaimAsync(claimantId);

        var owner = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/claims/{id}")).StatusCode);

        var forbidden = await otherClaimantClient.GetAsync($"/api/claims/{id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task Officer_LimitedToWorkflowEndpoints()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));

        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync($"/api/claims/{id}/assign", new { officerId = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/reports/officer-workload")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users/officers")).StatusCode);
    }

    [Fact]
    public async Task Manager_CannotPickUpClaims()
    {
        var manager = await _factory.AuthenticatedClientAsync(ApiFactory.ManagerEmail);
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));

        var response = await manager.PostAsync($"/api/claims/{id}/pick-up", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Manager_CanAssignToOfficerOnly()
    {
        var manager = await _factory.AuthenticatedClientAsync(ApiFactory.ManagerEmail);
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));
        var officerId = await _factory.UserIdAsync(ApiFactory.OfficerEmail);

        var assign = await manager.PostAsJsonAsync($"/api/claims/{id}/assign", new { officerId });
        Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        var body = await assign.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Assigned", body.GetProperty("assignmentHistory").EnumerateArray().Last().GetProperty("action").GetString());

        var claimantId = await _factory.UserIdAsync(ApiFactory.ClaimantEmail);
        var invalid = await manager.PostAsJsonAsync($"/api/claims/{id}/assign", new { officerId = claimantId });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    private async Task<HttpClient> RegisterClaimantAsync()
    {
        var client = _factory.CreateClient();
        var email = $"claimant-{Guid.NewGuid():N}@test.local";
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = ApiFactory.Password,
            firstName = "Second",
            lastName = "Claimant",
            role = "Claimant"
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        return client;
    }
}
