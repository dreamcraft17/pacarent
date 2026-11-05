using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PacaRent.Tests;

public class ApiIntegrationTests : IClassFixture<PacaRentWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ApiIntegrationTests(PacaRentWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_returns_ok()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Partners_search_returns_json_array()
    {
        var response = await _client.GetAsync("/api/partners");
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, json.ValueKind);
    }

    [Fact]
    public async Task Categories_list_is_available()
    {
        var response = await _client.GetAsync("/api/categories");
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, json.ValueKind);
        Assert.True(json.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Login_demo_mitra_succeeds()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { login = "mitra@pacarent.local", password = "Mitra123!" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("accessToken", out var token));
        Assert.False(string.IsNullOrWhiteSpace(token.GetString()));
    }
}
