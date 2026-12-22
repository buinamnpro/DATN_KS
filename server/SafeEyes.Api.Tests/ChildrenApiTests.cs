using System.Net;
using System.Net.Http.Json;
using SafeEyes.Api.Dtos;

namespace SafeEyes.Api.Tests;

/// <summary>API hồ sơ trẻ qua HTTP: AC6 (tuổi), AC10 (phụ huynh khác), cần token.</summary>
public class ChildrenApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    private static readonly int ValidYear = ApiTestHelpers.VietnamYear - 6;

    [Fact]
    public async Task Crud_ByOwner()
    {
        var parent = await factory.CreateParentClientAsync();

        var created = await parent.PostAsJsonAsync("/api/children", new ChildRequest("Bé An", ValidYear));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var child = (await created.Content.ReadFromJsonAsync<ChildResponse>())!;

        var updated = await parent.PutAsJsonAsync($"/api/children/{child.Id}", new ChildRequest("An", ValidYear - 1));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var list = await parent.GetFromJsonAsync<List<ChildResponse>>("/api/children");
        Assert.Equal("An", Assert.Single(list!).Name);

        Assert.Equal(HttpStatusCode.NoContent, (await parent.DeleteAsync($"/api/children/{child.Id}")).StatusCode);
        Assert.Empty((await parent.GetFromJsonAsync<List<ChildResponse>>("/api/children"))!);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(13)]
    public async Task Create_OutOfAgeRange_Returns400(int age)
    {
        var parent = await factory.CreateParentClientAsync();

        var response = await parent.PostAsJsonAsync("/api/children",
            new ChildRequest("An", ApiTestHelpers.VietnamYear - age));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("từ 4 đến 12 tuổi", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Create_EmptyName_Returns400()
    {
        var parent = await factory.CreateParentClientAsync();

        var response = await parent.PostAsJsonAsync("/api/children", new ChildRequest("   ", ValidYear));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Vui lòng nhập tên của con", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OtherParent_GetsNotFound_AndDataUnchanged()
    {
        var parentA = await factory.CreateParentClientAsync();
        var parentB = await factory.CreateParentClientAsync();
        var child = (await (await parentA.PostAsJsonAsync("/api/children", new ChildRequest("Bé An", ValidYear)))
            .Content.ReadFromJsonAsync<ChildResponse>())!;

        // AC10: B không thấy, không sửa, không xóa được con của A.
        Assert.Empty((await parentB.GetFromJsonAsync<List<ChildResponse>>("/api/children"))!);
        Assert.Equal(HttpStatusCode.NotFound,
            (await parentB.PutAsJsonAsync($"/api/children/{child.Id}", new ChildRequest("Hack", ValidYear))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await parentB.DeleteAsync($"/api/children/{child.Id}")).StatusCode);

        var stillThere = await parentA.GetFromJsonAsync<List<ChildResponse>>("/api/children");
        Assert.Equal("Bé An", Assert.Single(stillThere!).Name);
    }

    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/children")).StatusCode);
    }
}
