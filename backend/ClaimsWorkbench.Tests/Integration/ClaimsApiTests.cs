using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.OutputData;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Tests.Integration;

// Each test uses a different seeded claim, so they can share one API instance.
public class ClaimsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Caseload_returns_seeded_claims_filtered_and_paged()
    {
        // Arrange
        const string url = "/api/claims/adjuster/1750?status=New&pageSize=5&page=1";

        // Act
        var page = await _client.GetFromJsonAsync<PagedResult<Claim>>(url, Json);

        // Assert
        Assert.NotNull(page);
        Assert.Equal(5, page.Items.Count);
        Assert.True(page.TotalCount > 5);
        Assert.All(page.Items, c => Assert.Equal(ClaimStatus.New, c.Status));
        Assert.Equal((int)Math.Ceiling(page.TotalCount / 5.0), page.TotalPages);
    }

    [Fact]
    public async Task Caseload_rejects_an_invalid_page()
    {
        // Arrange
        const string url = "/api/claims/adjuster/1750?page=0";

        // Act
        var response = await _client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patching_an_invalid_status_change_returns_400_with_a_readable_message()
    {
        // Arrange: c02 is seeded as New.
        var body = new { status = "Approved" };

        // Act
        var response = await _client.PatchAsJsonAsync("/api/claims/c02", body);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("A claim cannot move from New to Approved.", problem!.Detail);
    }

    [Fact]
    public async Task Patching_a_claim_saves_the_change_and_adds_it_to_history()
    {
        // Arrange: c08 is seeded as a Low priority, New property claim.
        var body = new { priority = "High" };

        // Act
        var response = await _client.PatchAsJsonAsync("/api/claims/c08", body);
        var events = await _client.GetFromJsonAsync<List<ClaimEvent>>("/api/claims/c08/events", Json);

        // Assert
        response.EnsureSuccessStatusCode();
        var claim = await response.Content.ReadFromJsonAsync<Claim>(Json);
        Assert.Equal(ClaimPriority.High, claim!.Priority);
        Assert.Equal("Priority changed from Low to High", events![0].Description);
        Assert.Equal(ClaimEventType.ClaimCreated, events[^1].Type);
    }

    [Fact]
    public async Task Uploaded_file_can_be_listed_and_downloaded()
    {
        // Arrange
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3, 4 };
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "roof.png");

        // Act
        var upload = await _client.PostAsync("/api/claims/c04/files", form);
        var listed = await _client.GetFromJsonAsync<List<ClaimFileResponse>>("/api/claims/c04/files", Json);
        var content = await _client.GetByteArrayAsync(listed![0].ContentUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        Assert.Equal("roof.png", Assert.Single(listed).Name);
        Assert.Equal(bytes, content);
    }

    [Fact]
    public async Task Uploading_an_svg_is_rejected()
    {
        // Arrange
        using var form = new MultipartFormDataContent();
        var file = new StringContent("<svg onload=\"alert(1)\"/>");
        file.Headers.ContentType = new MediaTypeHeaderValue("image/svg+xml");
        form.Add(file, "file", "sketch.svg");

        // Act
        var response = await _client.PostAsync("/api/claims/c05/files", form);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Caseload_summary_excludes_revoked_claims_from_exposure()
    {
        // Arrange
        const string url = "/api/claims/adjuster/1750/summary";

        // Act
        var summary = await _client.GetFromJsonAsync<CaseloadSummary>(url, Json);

        // Assert
        var revoked = summary!.ByStatus.Single(s => s.Status == ClaimStatus.Revoked).Count;
        Assert.Equal(summary.TotalClaims - revoked, summary.OpenClaims);
        Assert.Equal(summary.OpenClaims, summary.Exposure.Sum(e => e.Claims) + summary.OpenWithoutEstimate);
    }

    [Theory]
    [InlineData("/api/claims/nope")]
    [InlineData("/api/claims/nope/events")]
    [InlineData("/api/claims/nope/files")]
    [InlineData("/api/claims/nope/messages")]
    public async Task Unknown_claims_return_404(string url)
    {
        // Arrange
        // (no setup: the claim id does not exist)

        // Act
        var response = await _client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
