using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SafeEyes.Api.Dtos;

namespace SafeEyes.Api.Tests;

/// <summary>UC4 qua HTTP: cài đặt (AC1 phần server, AC2), thời gian hôm nay (AC8), cho thêm giờ (AC10).</summary>
public class SettingsApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    private static readonly int ValidYear = ApiTestHelpers.VietnamYear - 6;

    private async Task<(HttpClient Parent, ChildResponse Child)> ParentWithChildAsync()
    {
        var parent = await factory.CreateParentClientAsync();
        var child = (await (await parent.PostAsJsonAsync("/api/children", new ChildRequest("An", ValidYear)))
            .Content.ReadFromJsonAsync<ChildResponse>())!;
        return (parent, child);
    }

    private async Task<HttpClient> PairAsync(HttpClient parent, int childId)
    {
        var code = (await (await parent.PostAsync($"/api/children/{childId}/pairing-codes", null))
            .Content.ReadFromJsonAsync<PairingCodeResponse>())!.Code;
        var device = factory.CreateClient();
        var pair = (await (await device.PostAsJsonAsync("/api/devices/pair", new PairRequest(code, "OPPO")))
            .Content.ReadFromJsonAsync<PairResponse>())!;
        device.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pair.DeviceToken);
        return device;
    }

    [Fact]
    public async Task Settings_DefaultsThenSave_DeviceSeesNewValues()
    {
        var (parent, child) = await ParentWithChildAsync();
        var device = await PairAsync(parent, child.Id);

        var defaults = await parent.GetFromJsonAsync<ChildSettingsDto>($"/api/children/{child.Id}/settings");
        Assert.Equal(new ChildSettingsDto(60, 90, 20, 30), defaults);

        var saved = await parent.PutAsJsonAsync($"/api/children/{child.Id}/settings", new ChildSettingsDto(45, 120, 15, 35));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var config = (await device.GetFromJsonAsync<DeviceConfigResponse>("/api/devices/me/config"))!;
        Assert.Equal((45, 120, 15, 35), (config.WeekdayLimitMinutes, config.WeekendLimitMinutes,
            config.BreakIntervalMinutes, config.DistanceThresholdCm));
    }

    [Fact]
    public async Task Settings_OutOfRange_Returns400_AndKeepsOldValues()   // AC2
    {
        var (parent, child) = await ParentWithChildAsync();

        var response = await parent.PutAsJsonAsync($"/api/children/{child.Id}/settings", new ChildSettingsDto(50, 90, 20, 30));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        Assert.Equal("Giới hạn mỗi ngày từ 15 đến 240 phút, theo bước 15 phút", problem!.Title);
        Assert.Equal(60, (await parent.GetFromJsonAsync<ChildSettingsDto>($"/api/children/{child.Id}/settings"))!.WeekdayLimitMinutes);
    }

    [Fact]
    public async Task Settings_OtherParent_Returns404()
    {
        var (_, child) = await ParentWithChildAsync();
        var other = await factory.CreateParentClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/children/{child.Id}/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await other.PutAsJsonAsync($"/api/children/{child.Id}/settings", new ChildSettingsDto(60, 90, 20, 30))).StatusCode);
    }

    [Fact]
    public async Task Config_TodayCountsBothDevices_AndExtensions()   // AC8, AC10 (server)
    {
        var (parent, child) = await ParentWithChildAsync();
        var phone = await PairAsync(parent, child.Id);
        var tablet = await PairAsync(parent, child.Id);
        var video = (await (await parent.PostAsJsonAsync("/api/videos",
                new AddVideoRequest("https://youtu.be/AAAAAAAAAAA", [child.Id])))
            .Content.ReadFromJsonAsync<AddVideoResponse>())!.Results.Single().Video;

        // Máy 1 xem tối đa 10 phút (phiên vừa kết thúc). Không cho phiên bắt đầu trước 0 giờ hôm nay
        // (giờ Việt Nam), để test không sai khi chạy lúc vừa qua nửa đêm.
        var now = DateTimeOffset.UtcNow;
        var vnNow = now.ToOffset(TimeSpan.FromHours(7));
        var midnight = new DateTimeOffset(vnNow.Date, TimeSpan.FromHours(7));
        var start = now.AddMinutes(-11) < midnight ? midnight : now.AddMinutes(-11);
        var watched = (int)Math.Min(600, (now - start).TotalSeconds);
        var session = await phone.PostAsJsonAsync("/api/sessions", new
        {
            clientSessionId = Guid.NewGuid(), allowedVideoId = video.Id,
            startAt = start, endAt = now, watchedSeconds = watched,
        });
        Assert.Equal(HttpStatusCode.Created, session.StatusCode);

        // Máy 2: phụ huynh cho thêm 15 phút; gửi 2 lần (giả lập mất mạng) vẫn chỉ cộng 1 lần.
        var grant = new ExtensionRequest(15, now);
        Assert.Equal(HttpStatusCode.Created, (await tablet.PostAsJsonAsync("/api/devices/me/extensions", grant)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await tablet.PostAsJsonAsync("/api/devices/me/extensions", grant)).StatusCode);

        var config = (await tablet.GetFromJsonAsync<DeviceConfigResponse>("/api/devices/me/config"))!;
        Assert.Equal(watched, config.WatchedSecondsToday);
        Assert.Equal(15, config.ExtensionMinutesToday);
        Assert.Equal(DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(7)).DateTime), config.Today);
    }

    [Fact]
    public async Task Extension_InvalidMinutes_Returns400()
    {
        var (parent, child) = await ParentWithChildAsync();
        var device = await PairAsync(parent, child.Id);

        var response = await device.PostAsJsonAsync("/api/devices/me/extensions", new ExtensionRequest(20, DateTimeOffset.UtcNow));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Extension_WithParentToken_Returns403()
    {
        var (parent, _) = await ParentWithChildAsync();
        Assert.Equal(HttpStatusCode.Forbidden,
            (await parent.PostAsJsonAsync("/api/devices/me/extensions", new ExtensionRequest(15, DateTimeOffset.UtcNow))).StatusCode);
    }
}
