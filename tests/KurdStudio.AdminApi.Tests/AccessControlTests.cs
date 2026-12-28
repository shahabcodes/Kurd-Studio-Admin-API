using System.Net;
using KurdStudio.AdminApi.Models.Entities;
using Microsoft.AspNetCore.Hosting;
using NSubstitute;

namespace KurdStudio.AdminApi.Tests;

public class AccessControlTests : IDisposable
{
    private readonly AdminApiFactory _factory = new();

    public AccessControlTests() => _factory.Dashboard.GetStatsAsync().Returns(new DashboardStats { ArtworkCount = 3 });

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("GET", "/api/dashboard/stats")]
    [InlineData("GET", "/api/artworks")]
    [InlineData("DELETE", "/api/artworks/1")]
    [InlineData("GET", "/api/writings")]
    [InlineData("GET", "/api/images")]
    [InlineData("DELETE", "/api/images/1")]
    [InlineData("GET", "/api/site/settings")]
    [InlineData("GET", "/api/navigation")]
    [InlineData("GET", "/api/social")]
    [InlineData("GET", "/api/contacts")]
    public async Task Admin_routes_need_a_token(string method, string url)
    {
        var response = await _factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_valid_token_is_accepted()
    {
        var response = await _factory.CreateClientWithToken(AdminApiFactory.CreateToken()).GetAsync("/api/dashboard/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_is_refused()
    {
        var response = await _factory.CreateClientWithToken(AdminApiFactory.CreateToken(minutes: -1)).GetAsync("/api/dashboard/stats");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_signed_with_another_key_is_refused()
    {
        var token = AdminApiFactory.CreateToken(secret: "a-different-signing-key-that-is-long-enough");

        var response = await _factory.CreateClientWithToken(token).GetAsync("/api/dashboard/stats");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public void The_api_does_not_start_without_a_strong_signing_key(string secret)
    {
        using var factory = _factory.WithWebHostBuilder(b => b.UseSetting("JwtSettings:Secret", secret));

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("JwtSettings:Secret", error.ToString());
    }
}
