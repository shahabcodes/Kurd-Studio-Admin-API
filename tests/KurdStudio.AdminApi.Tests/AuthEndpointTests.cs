using System.Net;
using System.Net.Http.Json;
using KurdStudio.AdminApi.Models.DTOs;
using KurdStudio.AdminApi.Models.Entities;
using NSubstitute;

namespace KurdStudio.AdminApi.Tests;

public class AuthEndpointTests : IDisposable
{
    private readonly AdminApiFactory _factory = new();

    public AuthEndpointTests()
    {
        _factory.Auth.GetUserByUsernameAsync("admin").Returns(new AdminUser
        {
            Id = 1,
            Username = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("correct-password", 4)
        });
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Login_with_correct_password_returns_tokens_and_stores_the_refresh_token()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "correct-password"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotEmpty(body!.AccessToken);
        await _factory.Auth.Received(1).SaveRefreshTokenAsync(1, body.RefreshToken, Arg.Any<DateTime>());
        await _factory.Auth.Received(1).UpdateLastLoginAsync(1);
    }

    [Theory]
    [InlineData("admin", "wrong-password")]
    [InlineData("nobody", "correct-password")]
    public async Task Login_with_wrong_details_is_refused_and_stores_nothing(string username, string password)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await _factory.Auth.DidNotReceiveWithAnyArgs().SaveRefreshTokenAsync(default, default!, default);
    }

    [Fact]
    public async Task Login_without_a_password_is_a_bad_request()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_replaces_the_old_refresh_token()
    {
        _factory.Auth.GetRefreshTokenAsync("old").Returns(new RefreshToken { AdminUserId = 1, Username = "admin", Token = "old" });

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/refresh", new RefreshRequest("old"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotEqual("old", body!.RefreshToken);
        await _factory.Auth.Received(1).RevokeRefreshTokenAsync("old");
        await _factory.Auth.Received(1).SaveRefreshTokenAsync(1, body.RefreshToken, Arg.Any<DateTime>());
    }

    [Fact]
    public async Task Refresh_with_an_unknown_token_is_refused()
    {
        _factory.Auth.GetRefreshTokenAsync("unknown").Returns((RefreshToken?)null);

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/refresh", new RefreshRequest("unknown"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
