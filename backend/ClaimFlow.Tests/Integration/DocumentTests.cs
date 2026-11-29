using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using ClaimFlow.Api.Models.Entities;

namespace ClaimFlow.Tests.Integration;

public class DocumentTests : IntegrationTestBase, IClassFixture<ApiFactory>
{
    private static readonly byte[] PngBytes =
    {
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    };

    private readonly ApiFactory _factory;

    public DocumentTests(ApiFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Upload_And_Download_ValidPng_RoundTrips()
    {
        var claimant = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));

        var upload = await UploadAsync(claimant, id, "photo.png", "image/png", PngBytes);
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var body = await upload.Content.ReadFromJsonAsync<JsonElement>();
        var documentId = body.GetProperty("id").GetInt32();
        Assert.Equal("photo.png", body.GetProperty("fileName").GetString());

        var download = await claimant.GetAsync($"/api/claims/{id}/documents/{documentId}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(PngBytes, await download.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Upload_DisallowedExtension_Returns400()
    {
        var claimant = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));

        var response = await UploadAsync(claimant, id, "malware.exe", "application/octet-stream",
            new byte[] { 0x4D, 0x5A, 0x90, 0x00 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_ContentSignatureMismatch_Returns400()
    {
        var claimant = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);
        var id = await _factory.CreateClaimAsync(await _factory.UserIdAsync(ApiFactory.ClaimantEmail));

        var response = await UploadAsync(claimant, id, "fake.pdf", "application/pdf",
            "this is plain text, not a pdf"u8.ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_ToSettledClaim_Returns422()
    {
        var claimantId = await _factory.UserIdAsync(ApiFactory.ClaimantEmail);
        var id = await _factory.CreateClaimAsync(claimantId);
        var officer = await _factory.AuthenticatedClientAsync(ApiFactory.OfficerEmail);
        var claimant = await _factory.AuthenticatedClientAsync(ApiFactory.ClaimantEmail);

        await officer.PostAsync($"/api/claims/{id}/pick-up", null);
        await officer.PostAsync($"/api/claims/{id}/start-review", null);
        await officer.PostAsJsonAsync($"/api/claims/{id}/decision",
            new { decision = "Approve", remarks = "Approved for testing." });
        await officer.PostAsync($"/api/claims/{id}/settle", null);

        var response = await UploadAsync(claimant, id, "late.png", "image/png", PngBytes);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    private static Task<HttpResponseMessage> UploadAsync(
        HttpClient client, int claimId, string fileName, string contentType, byte[] bytes)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(file, "file", fileName);
        return client.PostAsync($"/api/claims/{claimId}/documents", content);
    }
}
