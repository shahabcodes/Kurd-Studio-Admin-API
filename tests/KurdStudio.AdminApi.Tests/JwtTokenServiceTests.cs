using System.IdentityModel.Tokens.Jwt;
using KurdStudio.AdminApi.Auth;
using KurdStudio.AdminApi.Models.Entities;
using Microsoft.Extensions.Options;

namespace KurdStudio.AdminApi.Tests;

public class JwtTokenServiceTests
{
    private readonly JwtTokenService _service = new(Options.Create(AdminApiFactory.Settings()));

    [Fact]
    public void AccessToken_carries_user_details_issuer_and_expiry()
    {
        var user = new AdminUser { Id = 7, Username = "sara", DisplayName = "Sara" };

        var token = new JwtSecurityTokenHandler().ReadJwtToken(_service.GenerateAccessToken(user));

        Assert.Equal("7", token.Subject);
        Assert.Equal("KurdStudio.AdminApi", token.Issuer);
        Assert.Contains("KurdStudio.AdminPanel", token.Audiences);
        Assert.Contains(token.Claims, c => c.Type == "displayName" && c.Value == "Sara");
        Assert.InRange(token.ValidTo, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));
    }

    [Fact]
    public void AccessToken_uses_username_when_there_is_no_display_name()
    {
        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(_service.GenerateAccessToken(new AdminUser { Id = 1, Username = "sara" }));

        Assert.Contains(token.Claims, c => c.Type == "displayName" && c.Value == "sara");
    }

    [Fact]
    public void RefreshTokens_are_64_random_bytes_and_unique()
    {
        var tokens = Enumerable.Range(0, 50).Select(_ => _service.GenerateRefreshToken()).ToList();

        Assert.Equal(50, tokens.Distinct().Count());
        Assert.All(tokens, t => Assert.Equal(64, Convert.FromBase64String(t).Length));
    }
}
