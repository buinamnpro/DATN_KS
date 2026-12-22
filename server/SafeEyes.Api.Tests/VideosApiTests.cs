using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>API video qua HTTP: AC2, AC5, AC6, AC7, AC9, AC10 (phần server).</summary>
public class VideosApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    private const string Url = "https://www.youtube.com/watch?v=M7lc1UVf-VE";
    private static readonly int ValidYear = ApiTestHelpers.VietnamYear - 6;

    private static async Task<ChildResponse> NewChildAsync(HttpClient parent, string name)
        => (await (await parent.PostAsJsonAsync("/api/children", new ChildRequest(name, ValidYear)))
            .Content.ReadFromJsonAsync<ChildResponse>())!;

    private static async Task<AddVideoResponse> AddAsync(HttpClient parent, string url, params int[] childIds)
    {
        var response = await parent.PostAsJsonAsync("/api/videos", new AddVideoRequest(url, [.. childIds]));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AddVideoResponse>())!;
    }

    private static async Task<List<VideoResponse>> ListAsync(HttpClient parent, int childId)
        => (await parent.GetFromJsonAsync<List<VideoResponse>>($"/api/children/{childId}/videos"))!;

    private static async Task<string?> TitleAsync(HttpResponseMessage r)
        => (await r.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>())?.Title;

    [Fact]
    public async Task Lookup_ReturnsPreview()
    {
        var parent = await factory.CreateParentClientAsync();

        var preview = await parent.GetFromJsonAsync<VideoPreviewResponse>(
            $"/api/videos/lookup?url={Uri.EscapeDataString(Url + "&list=PL1")}");

        Assert.Equal("M7lc1UVf-VE", preview!.YoutubeVideoId);
        Assert.Equal("Kênh Thiếu Nhi", preview.ChannelTitle);
    }

    [Theory]
    [InlineData("https://www.google.com", HttpStatusCode.BadRequest, "Link không hợp lệ, hãy dán link video YouTube")]
    [InlineData("https://youtu.be/PrivateVid1", HttpStatusCode.UnprocessableEntity, "Video này không xem được trong ứng dụng")]
    [InlineData("https://youtu.be/OfflineVid1", HttpStatusCode.ServiceUnavailable, "Không kết nối được, thử lại sau")]
    public async Task Lookup_Errors_HaveVietnameseMessage(string url, HttpStatusCode code, string message)
    {
        var parent = await factory.CreateParentClientAsync();

        var response = await parent.GetAsync($"/api/videos/lookup?url={Uri.EscapeDataString(url)}");

        Assert.Equal(code, response.StatusCode);
        Assert.Equal(message, await TitleAsync(response));
    }

    [Fact]
    public async Task Lookup_WithoutToken_Returns401()
        => Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.CreateClient().GetAsync($"/api/videos/lookup?url={Url}")).StatusCode);

    [Fact]
    public async Task Add_InvalidLink_SavesNothing()   // AC2
    {
        var parent = await factory.CreateParentClientAsync();
        var an = await NewChildAsync(parent, "An");

        var response = await parent.PostAsJsonAsync("/api/videos", new AddVideoRequest("không phải link", [an.Id]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ListAsync(parent, an.Id));
    }

    [Fact]
    public async Task Add_NoChildSelected_Returns400()
    {
        var parent = await factory.CreateParentClientAsync();
        var response = await parent.PostAsJsonAsync("/api/videos", new AddVideoRequest(Url, []));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Add_Duplicate_ReportsAlreadyExists()   // AC5
    {
        var parent = await factory.CreateParentClientAsync();
        var an = await NewChildAsync(parent, "An");
        await AddAsync(parent, Url, an.Id);

        var again = await AddAsync(parent, "https://youtu.be/M7lc1UVf-VE", an.Id);

        Assert.Equal(AddOutcome.AlreadyExists, again.Results.Single().Outcome);
        Assert.Single(await ListAsync(parent, an.Id));
    }

    [Fact]
    public async Task EachChild_HasOwnList()   // AC6
    {
        var parent = await factory.CreateParentClientAsync();
        var an = await NewChildAsync(parent, "An");
        var binh = await NewChildAsync(parent, "Bình");

        await AddAsync(parent, "https://youtu.be/AAAAAAAAAAA", an.Id);
        await AddAsync(parent, "https://youtu.be/BBBBBBBBBBB", binh.Id);

        Assert.Equal("AAAAAAAAAAA", (await ListAsync(parent, an.Id)).Single().YoutubeVideoId);
        Assert.Equal("BBBBBBBBBBB", (await ListAsync(parent, binh.Id)).Single().YoutubeVideoId);
    }

    [Fact]
    public async Task OtherParent_CannotSeeAddOrRemove()   // AC7
    {
        var parentA = await factory.CreateParentClientAsync();
        var an = await NewChildAsync(parentA, "An");
        var video = (await AddAsync(parentA, Url, an.Id)).Results.Single().Video;
        var parentB = await factory.CreateParentClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await parentB.GetAsync($"/api/children/{an.Id}/videos")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await parentB.PostAsJsonAsync("/api/videos", new AddVideoRequest(Url, [an.Id]))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await parentB.DeleteAsync($"/api/children/{an.Id}/videos/{video.Id}")).StatusCode);
        Assert.Single(await ListAsync(parentA, an.Id));
    }

    [Fact]
    public async Task Remove_HidesFromList_ThenReAddRestores()   // UC2.3, Q2-6
    {
        var parent = await factory.CreateParentClientAsync();
        var an = await NewChildAsync(parent, "An");
        var video = (await AddAsync(parent, Url, an.Id)).Results.Single().Video;

        Assert.Equal(HttpStatusCode.NoContent,
            (await parent.DeleteAsync($"/api/children/{an.Id}/videos/{video.Id}")).StatusCode);
        Assert.Empty(await ListAsync(parent, an.Id));

        var again = (await AddAsync(parent, Url, an.Id)).Results.Single();
        Assert.Equal(AddOutcome.Restored, again.Outcome);
        Assert.Equal(video.Id, again.Video.Id);
    }

    [Fact]
    public async Task DeviceReportsUnplayable_ParentSeesWarning()   // AC10 (phần server)
    {
        var parent = await factory.CreateParentClientAsync();
        var an = await NewChildAsync(parent, "An");
        var video = (await AddAsync(parent, Url, an.Id)).Results.Single().Video;
        Assert.False(video.IsUnplayable);

        var code = (await (await parent.PostAsync($"/api/children/{an.Id}/pairing-codes", null))
            .Content.ReadFromJsonAsync<PairingCodeResponse>())!.Code;
        var device = factory.CreateClient();
        var pair = (await (await device.PostAsJsonAsync("/api/devices/pair", new PairRequest(code, "OPPO")))
            .Content.ReadFromJsonAsync<PairResponse>())!;
        device.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pair.DeviceToken);

        Assert.Equal(HttpStatusCode.NoContent,
            (await device.PostAsync($"/api/devices/me/videos/{video.Id}/unplayable", null)).StatusCode);
        Assert.True((await ListAsync(parent, an.Id)).Single().IsUnplayable);

        // Token phụ huynh không gọi được API dành cho máy trẻ.
        Assert.Equal(HttpStatusCode.Forbidden,
            (await parent.PostAsync($"/api/devices/me/videos/{video.Id}/unplayable", null)).StatusCode);
    }

    [Fact]
    public async Task AddResponse_OutcomeIsText()
    {
        var parent = await factory.CreateParentClientAsync();
        var an = await NewChildAsync(parent, "An");

        var json = await (await parent.PostAsJsonAsync("/api/videos", new AddVideoRequest(Url, [an.Id])))
            .Content.ReadAsStringAsync();

        Assert.Contains("\"outcome\":\"Added\"", json);
    }
}
