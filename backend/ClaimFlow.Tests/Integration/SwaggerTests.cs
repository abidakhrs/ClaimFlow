using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClaimFlow.Tests.Integration;

public class SwaggerTests : IntegrationTestBase, IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public SwaggerTests(ApiFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SwaggerDocument_GeneratesSuccessfully()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(document.GetProperty("paths").TryGetProperty("/api/claims/{claimId}/documents", out _));
    }
}
