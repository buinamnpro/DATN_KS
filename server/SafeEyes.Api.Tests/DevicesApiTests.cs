using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SafeEyes.Api.Dtos;

namespace SafeEyes.Api.Tests;

/// <summary>Luồng ghép đôi và gỡ máy qua HTTP: AC7, AC9, AC10 (phần máy), AC11.</summary>
public class DevicesApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    private static readonly int ValidYear = ApiTestHelpers.VietnamYear - 6;

    private async Task<(HttpClient Parent, ChildResponse Child)> ParentWithChildAsync()
    {
        var parent = await factory.CreateParentClientAsync();
        var child = (await (await parent.PostAsJsonAsync("/api/children", new ChildRequest("Bé An", ValidYear)))
            .Content.ReadFromJsonAsync<ChildResponse>())!;
        return (parent, child);
    }

    private async Task<string> NewCodeAsync(HttpClient parent, int childId)
    {
        var response = await parent.PostAsync($"/api/children/{childId}/pairing-codes", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PairingCodeResponse>())!.Code;
    }

    /// <summary>Máy trẻ (chưa có token) nhập mã → nhận HttpClient đã gắn token thiết bị.</summary>
    private async Task<(HttpClient Device, PairResponse Pair)> PairAsync(string code)
    {
        var device = factory.CreateClient();
        var response = await device.PostAsJsonAsync("/api/devices/pair", new PairRequest(code, "OPPO CPH2363"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var pair = (await response.Content.ReadFromJsonAsync<PairResponse>())!;
        device.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pair.DeviceToken);
        return (device, pair);
    }

    [Fact]
    public async Task Pair_ThenParentSeesDevice()
    {
        var (parent, child) = await ParentWithChildAsync();

        var (_, pair) = await PairAsync(await NewCodeAsync(parent, child.Id));

        Assert.Equal((child.Id, "Bé An"), (pair.ChildId, pair.ChildName));
        var list = await parent.GetFromJsonAsync<List<DeviceResponse>>($"/api/children/{child.Id}/devices");
        Assert.Equal("OPPO CPH2363", Assert.Single(list!).DeviceName);
    }

    [Fact]
    public async Task Pair_UsedCode_Returns400WithMessage()
    {
        var (parent, child) = await ParentWithChildAsync();
        var code = await NewCodeAsync(parent, child.Id);
        await PairAsync(code);

        var again = await factory.CreateClient().PostAsJsonAsync("/api/devices/pair", new PairRequest(code, "Máy khác"));

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Contains("Mã không đúng hoặc đã hết hạn", await again.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DeviceToken_CannotCallParentApis()
    {
        // AC11 / BR1.1: token máy trẻ không làm được việc của phụ huynh.
        var (parent, child) = await ParentWithChildAsync();
        var (device, _) = await PairAsync(await NewCodeAsync(parent, child.Id));

        Assert.Equal(HttpStatusCode.Forbidden, (await device.GetAsync("/api/children")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await device.PostAsJsonAsync("/api/children", new ChildRequest("Hack", ValidYear))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await device.PostAsync($"/api/children/{child.Id}/pairing-codes", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await device.PutAsJsonAsync("/api/auth/pin", new SetPinRequest("2580", null))).StatusCode);
    }

    [Fact]
    public async Task OtherParent_CannotSeeOrRemoveDevices()
    {
        // AC10 phần máy.
        var (parentA, child) = await ParentWithChildAsync();
        var (_, pair) = await PairAsync(await NewCodeAsync(parentA, child.Id));
        var parentB = await factory.CreateParentClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await parentB.GetAsync($"/api/children/{child.Id}/devices")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await parentB.PostAsync($"/api/children/{child.Id}/pairing-codes", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await parentB.DeleteAsync($"/api/devices/{pair.DeviceId}")).StatusCode);
        Assert.Single((await parentA.GetFromJsonAsync<List<DeviceResponse>>($"/api/children/{child.Id}/devices"))!);
    }

    [Fact]
    public async Task RemovedDevice_IsRejectedOnNextCall()
    {
        // AC9: phụ huynh gỡ máy → lần gọi kế tiếp của máy trẻ bị 401.
        var (parent, child) = await ParentWithChildAsync();
        var (device, pair) = await PairAsync(await NewCodeAsync(parent, child.Id));

        Assert.Equal(HttpStatusCode.NoContent, (await parent.DeleteAsync($"/api/devices/{pair.DeviceId}")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await device.DeleteAsync("/api/devices/me")).StatusCode);
    }

    // "Xóa hồ sơ trẻ → máy của trẻ bị từ chối" dựa vào ON DELETE CASCADE của MySQL;
    // CSDL InMemory không mô phỏng việc này nên được kiểm tra trên MySQL thật.

    [Fact]
    public async Task DeviceCanUnlinkItself()
    {
        // A7.1: gỡ liên kết ngay trên máy trẻ.
        var (parent, child) = await ParentWithChildAsync();
        var (device, _) = await PairAsync(await NewCodeAsync(parent, child.Id));

        Assert.Equal(HttpStatusCode.NoContent, (await device.DeleteAsync("/api/devices/me")).StatusCode);

        Assert.Empty((await parent.GetFromJsonAsync<List<DeviceResponse>>($"/api/children/{child.Id}/devices"))!);
        Assert.Equal(HttpStatusCode.Unauthorized, (await device.DeleteAsync("/api/devices/me")).StatusCode);
    }

    [Fact]
    public async Task RepairWithOldToken_MovesDeviceToNewChild()
    {
        // E6.3: máy đang của An, bố mẹ ghép lại sang Bình bằng chính máy đó (app gửi kèm token cũ).
        var (parent, an) = await ParentWithChildAsync();
        var binh = (await (await parent.PostAsJsonAsync("/api/children", new ChildRequest("Bé Bình", ValidYear)))
            .Content.ReadFromJsonAsync<ChildResponse>())!;
        var (device, _) = await PairAsync(await NewCodeAsync(parent, an.Id));

        var repair = await device.PostAsJsonAsync("/api/devices/pair",
            new PairRequest(await NewCodeAsync(parent, binh.Id), "OPPO CPH2363"));

        Assert.Equal(HttpStatusCode.OK, repair.StatusCode);
        Assert.Empty((await parent.GetFromJsonAsync<List<DeviceResponse>>($"/api/children/{an.Id}/devices"))!);
        Assert.Single((await parent.GetFromJsonAsync<List<DeviceResponse>>($"/api/children/{binh.Id}/devices"))!);
    }
}

/// <summary>Tách lớp riêng (server riêng) vì bộ đếm sai mã dùng chung cho cả server trong lúc test.</summary>
public class PairingRateLimitApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    [Fact]
    public async Task FiveWrongCodes_Returns429()
    {
        var device = factory.CreateClient();
        HttpResponseMessage last = null!;

        for (var i = 0; i < 5; i++)
        {
            last = await device.PostAsJsonAsync("/api/devices/pair", new PairRequest("999999", "OPPO"));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last.StatusCode);
        Assert.Contains("Thử lại sau 1 phút", await last.Content.ReadAsStringAsync());
    }
}
