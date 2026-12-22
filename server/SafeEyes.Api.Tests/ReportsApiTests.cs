using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SafeEyes.Api.Dtos;

namespace SafeEyes.Api.Tests;

/// <summary>UC5 qua HTTP: AC2 (phần API), AC6, AC7 và kiểm tra tham số.</summary>
public class ReportsApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    private static readonly int ValidYear = ApiTestHelpers.VietnamYear - 6;
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);

    private async Task<(HttpClient Parent, HttpClient Device, int ChildId, int VideoId)> SetupAsync()
    {
        var parent = await factory.CreateParentClientAsync();
        var child = (await (await parent.PostAsJsonAsync("/api/children", new ChildRequest("An", ValidYear)))
            .Content.ReadFromJsonAsync<ChildResponse>())!;
        var code = (await (await parent.PostAsync($"/api/children/{child.Id}/pairing-codes", null))
            .Content.ReadFromJsonAsync<PairingCodeResponse>())!.Code;
        var device = factory.CreateClient();
        var pair = (await (await device.PostAsJsonAsync("/api/devices/pair", new PairRequest(code, "OPPO")))
            .Content.ReadFromJsonAsync<PairResponse>())!;
        device.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pair.DeviceToken);
        var added = (await (await parent.PostAsJsonAsync("/api/videos",
            new AddVideoRequest("https://youtu.be/AAAAAAAAAAA", [child.Id]))).Content.ReadFromJsonAsync<AddVideoResponse>())!;
        return (parent, device, child.Id, added.Results.Single().Video.Id);
    }

    /// <summary>Một ngày cố định trong quá khứ gần (trong 7 ngày gửi muộn cho phép), 10 giờ sáng giờ Việt Nam.</summary>
    private static DateTimeOffset DayAt10(out DateOnly date)
    {
        var day = DateTimeOffset.UtcNow.ToOffset(Vn).Date.AddDays(-2);
        date = DateOnly.FromDateTime(day);
        return new DateTimeOffset(day.AddHours(10), Vn);
    }

    [Fact]
    public async Task Report_ReflectsSessionAlertsAndExtension()   // AC2 phần API
    {
        var (parent, device, childId, videoId) = await SetupAsync();
        var start = DayAt10(out var date);
        var session = new SessionRequest(Guid.NewGuid(), videoId, start, start.AddMinutes(12), 600, 34.5m,
        [
            new AlertRequest(SafeEyes.Api.Data.Entities.AlertType.TooClose, start.AddMinutes(2), 22m, 10),
            new AlertRequest(SafeEyes.Api.Data.Entities.AlertType.Break, start.AddMinutes(10), null, 20),
        ]);
        Assert.Equal(HttpStatusCode.Created, (await device.PostAsJsonAsync("/api/sessions", session)).StatusCode);
        Assert.Equal(HttpStatusCode.Created,
            (await device.PostAsJsonAsync("/api/devices/me/extensions", new ExtensionRequest(15, start.AddMinutes(30)))).StatusCode);

        var report = (await parent.GetFromJsonAsync<ReportResponse>($"/api/children/{childId}/reports?from={date:yyyy-MM-dd}&to={date:yyyy-MM-dd}"))!;
        var day = report.Days.Single();
        Assert.Equal((600, 34.5m, 1, 10, 1, 15), (day.WatchedSeconds, day.AvgDistanceCm, day.TooCloseCount,
            day.TooClosePausedSeconds, day.BreakCount, day.ExtensionMinutes));
        Assert.Equal(30, report.DistanceThresholdCm);

        var alerts = (await parent.GetFromJsonAsync<List<AlertReportResponse>>($"/api/children/{childId}/alerts?from={date:yyyy-MM-dd}"))!;
        Assert.Equal(3, alerts.Count);
        var onlyBreak = (await parent.GetFromJsonAsync<List<AlertReportResponse>>($"/api/children/{childId}/alerts?from={date:yyyy-MM-dd}&type=Break"))!;
        Assert.Single(onlyBreak);
    }

    [Fact]
    public async Task Videos_RemovedVideoStillHasTitle()   // AC6
    {
        var (parent, device, childId, videoId) = await SetupAsync();
        var start = DayAt10(out var date);
        await device.PostAsJsonAsync("/api/sessions", new SessionRequest(Guid.NewGuid(), videoId, start, start.AddMinutes(6), 300, null, null));
        Assert.Equal(HttpStatusCode.NoContent, (await parent.DeleteAsync($"/api/children/{childId}/videos/{videoId}")).StatusCode);

        var videos = (await parent.GetFromJsonAsync<List<VideoReportResponse>>($"/api/children/{childId}/reports/videos?date={date:yyyy-MM-dd}"))!;

        var v = Assert.Single(videos);
        Assert.Equal(("Video AAAAAAAAAAA", true, 300), (v.Title, v.IsRemoved, v.WatchedSeconds));
    }

    [Fact]
    public async Task OtherParent_Gets404_DeviceGets403()   // AC7
    {
        var (_, device, childId, _) = await SetupAsync();
        var other = await factory.CreateParentClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/children/{childId}/reports")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/children/{childId}/reports/videos")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/children/{childId}/alerts")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await device.GetAsync($"/api/children/{childId}/reports")).StatusCode);
    }

    [Fact]
    public async Task DefaultIsToday_OneDay()
    {
        var (parent, _, childId, _) = await SetupAsync();

        var report = (await parent.GetFromJsonAsync<ReportResponse>($"/api/children/{childId}/reports"))!;

        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(Vn).DateTime);
        Assert.Equal((today, today), (report.From, report.To));
        Assert.Single(report.Days);
    }

    [Fact]
    public async Task Month_31Days_ReturnsEveryDay()   // UC5.4, AC10 phần server
    {
        var (parent, _, childId, _) = await SetupAsync();

        var report = (await parent.GetFromJsonAsync<ReportResponse>($"/api/children/{childId}/reports?from=2026-12-01&to=2026-12-31"))!;

        Assert.Equal(31, report.Days.Count);
        Assert.Equal(new DateOnly(2026, 12, 31), report.Days[^1].Date);
    }

    [Theory]
    [InlineData("reports?from=2026-12-22&to=2026-12-21")]   // từ ngày sau đến ngày
    [InlineData("reports?from=2026-01-01&to=2026-03-01")]   // quá 31 ngày
    [InlineData("alerts?type=Abc")]
    [InlineData("alerts?type=1")]
    public async Task InvalidParams_Return400(string query)
    {
        var (parent, _, childId, _) = await SetupAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await parent.GetAsync($"/api/children/{childId}/{query}")).StatusCode);
    }
}
