using System.Net;
using System.Text.Json;

namespace HeThongNopBai.Api.Tests;

public sealed class AssignmentApiTests
{
    [Fact]
    public async Task GetAssignmentsReturnsSeededAssignments()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/assignments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2, document.RootElement.GetArrayLength());
        Assert.Equal("Bài tập C# cơ bản", document.RootElement[0].GetProperty("title").GetString());
    }
}
