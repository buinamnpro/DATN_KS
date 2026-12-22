using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SafeEyes.Api.Dtos;

namespace SafeEyes.Api.Tests;

/// <summary>API máy trẻ dùng ở UC3: danh sách video, cấu hình, gửi phiên xem (AC1, AC10 phần server; UC2 AC8).</summary>
public class DeviceMeApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    private static readonly int ValidYear = ApiTestHelpers.VietnamYear - 6;

    private record Family(HttpClient Parent, ChildResponse Child, HttpClient Device);

    private async Task<Family> FamilyAsync(string childName = "An")
    {
        var parent = await factory.CreateParentClientAsync();
        var child = (await (await parent.PostAsJsonAsync("/api/children", new ChildRequest(childName, ValidYear)))
            .Content.ReadFromJsonAsync<ChildResponse>())!;
        var code = (await (await parent.PostAsync($"/api/children/{child.Id}/pairing-codes", null))
            .Content.ReadFromJsonAsync<PairingCodeResponse>())!.Code;
        var device = factory.CreateClient();
        var pair = (await (await device.PostAsJsonAsync("/api/devices/pair", new PairRequest(code, "OPPO")))
            .Content.ReadFromJsonAsync<PairResponse>())!;
        device.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pair.DeviceToken);
        return new Family(parent, child, device);
    }

    private static async Task<VideoResponse> AddVideoAsync(Family f, string youtubeId)
        => (await (await f.Parent.PostAsJsonAsync("/api/videos",
                new AddVideoRequest($"https://youtu.be/{youtubeId}", [f.Child.Id])))
            .Content.ReadFromJsonAsync<AddVideoResponse>())!.Results.Single().Video;

    private static async Task<List<VideoResponse>> DeviceVideosAsync(Family f)
        => (await f.Device.GetFromJsonAsync<List<VideoResponse>>("/api/devices/me/videos"))!;

    [Fact]
    public async Task DeviceVideos_OnlyThisChild_HidesRemovedAndUnplayable()
    {
        var an = await FamilyAsync();
        var other = await FamilyAsync("Bình");
        var keep = await AddVideoAsync(an, "AAAAAAAAAAA");
        var removed = await AddVideoAsync(an, "BBBBBBBBBBB");
        var broken = await AddVideoAsync(an, "CCCCCCCCCCC");
        await AddVideoAsync(other, "DDDDDDDDDDD");

        await an.Parent.DeleteAsync($"/api/children/{an.Child.Id}/videos/{removed.Id}");   // UC2 AC8
        await an.Device.PostAsync($"/api/devices/me/videos/{broken.Id}/unplayable", null); // Q2-7

        var list = await DeviceVideosAsync(an);
        Assert.Equal([keep.Id], list.Select(v => v.Id));
    }

    [Fact]
    public async Task DeviceApis_RejectParentToken()
    {
        var f = await FamilyAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Parent.GetAsync("/api/devices/me/videos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Parent.GetAsync("/api/devices/me/config")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/devices/me/config")).StatusCode);
    }

    [Fact]
    public async Task Config_HasDefaults_AndPinHashAfterParentSetsPin()
    {
        var f = await FamilyAsync();

        var before = (await f.Device.GetFromJsonAsync<DeviceConfigResponse>("/api/devices/me/config"))!;
        Assert.Equal((30, 60, 90, 20), (before.DistanceThresholdCm, before.WeekdayLimitMinutes,
            before.WeekendLimitMinutes, before.BreakIntervalMinutes));
        Assert.Equal("An", before.ChildName);
        Assert.Null(before.PinHash);

        Assert.Equal(HttpStatusCode.NoContent,
            (await f.Parent.PutAsJsonAsync("/api/auth/pin", new SetPinRequest("2580", null))).StatusCode);

        var after = (await f.Device.GetFromJsonAsync<DeviceConfigResponse>("/api/devices/me/config"))!;
        Assert.StartsWith("$2", after.PinHash);                       // bản băm BCrypt, không phải PIN thật
        Assert.True(BCrypt.Net.BCrypt.Verify("2580", after.PinHash)); // máy trẻ tự so được PIN
    }

    private static object Session(Guid id, int videoId, string start = "2026-12-22T15:00:00+07:00",
        string end = "2026-12-22T15:10:00+07:00", int watched = 540) => new
    {
        clientSessionId = id,
        allowedVideoId = videoId,
        startAt = start,
        endAt = end,
        watchedSeconds = watched,
        avgDistanceCm = 36.2,
        alerts = new object[]
        {
            new { type = "TooClose", occurredAt = "2026-12-22T15:02:00+07:00", distanceCm = 24.5, durationSeconds = 9 },
            new { type = "NoFace", occurredAt = "2026-12-22T15:06:00+07:00", durationSeconds = 6 },
        },
    };

    [Fact]
    public async Task PostSession_Created_ThenResendReturnsSame()   // AC10 (server), AC11 (server)
    {
        var f = await FamilyAsync();
        var video = await AddVideoAsync(f, "AAAAAAAAAAA");
        var id = Guid.NewGuid();

        var first = await f.Device.PostAsJsonAsync("/api/sessions", Session(id, video.Id));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var saved = (await first.Content.ReadFromJsonAsync<SessionResponse>())!;
        Assert.Equal(2, saved.AlertCount);

        var again = await f.Device.PostAsJsonAsync("/api/sessions", Session(id, video.Id));
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(saved.Id, (await again.Content.ReadFromJsonAsync<SessionResponse>())!.Id);
    }

    [Fact]
    public async Task PostSession_UnknownAlertType_Returns400()
    {
        var f = await FamilyAsync();
        var video = await AddVideoAsync(f, "AAAAAAAAAAA");

        var response = await f.Device.PostAsJsonAsync("/api/sessions", new
        {
            clientSessionId = Guid.NewGuid(), allowedVideoId = video.Id,
            startAt = "2026-12-22T15:00:00+07:00", endAt = "2026-12-22T15:10:00+07:00", watchedSeconds = 10,
            alerts = new[] { new { type = "Sleepy", occurredAt = "2026-12-22T15:02:00+07:00" } },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostSession_InvalidNumbers_Returns400WithMessage()
    {
        var f = await FamilyAsync();
        var video = await AddVideoAsync(f, "AAAAAAAAAAA");

        var response = await f.Device.PostAsJsonAsync("/api/sessions", Session(Guid.NewGuid(), video.Id, watched: 3600));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        Assert.Equal("Thời gian xem dài hơn thời gian của phiên", problem!.Title);
    }

    [Fact]
    public async Task PostSession_VideoOfOtherFamily_Returns404()
    {
        var a = await FamilyAsync();
        var b = await FamilyAsync("Bình");
        var videoOfB = await AddVideoAsync(b, "AAAAAAAAAAA");

        var response = await a.Device.PostAsJsonAsync("/api/sessions", Session(Guid.NewGuid(), videoOfB.Id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostSession_WithParentToken_Returns403()
    {
        var f = await FamilyAsync();
        var video = await AddVideoAsync(f, "AAAAAAAAAAA");
        Assert.Equal(HttpStatusCode.Forbidden,
            (await f.Parent.PostAsJsonAsync("/api/sessions", Session(Guid.NewGuid(), video.Id))).StatusCode);
    }
}
