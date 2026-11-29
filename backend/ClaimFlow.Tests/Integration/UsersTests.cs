using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClaimFlow.Tests.Integration;

public class UsersTests : IntegrationTestBase, IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public UsersTests(ApiFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Manager_CanListOfficers()
    {
        var manager = await _factory.AuthenticatedClientAsync(ApiFactory.ManagerEmail);
        var response = await manager.GetAsync("/api/users/officers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var officers = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(officers.GetArrayLength() >= 2);
        Assert.All(officers.EnumerateArray(), o =>
            Assert.False(string.IsNullOrWhiteSpace(o.GetProperty("fullName").GetString())));
    }

    [Fact]
    public async Task NonManager_CannotListOfficers()
    {
        var officer = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);
        var claimant = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);

        Assert.Equal(HttpStatusCode.Forbidden, (await officer.GetAsync("/api/users/officers")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await claimant.GetAsync("/api/users/officers")).StatusCode);
    }
}
