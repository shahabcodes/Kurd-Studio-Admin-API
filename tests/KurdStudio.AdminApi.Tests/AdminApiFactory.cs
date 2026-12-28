using System.Net.Http.Headers;
using KurdStudio.AdminApi.Auth;
using KurdStudio.AdminApi.Models.Entities;
using KurdStudio.AdminApi.Repositories.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace KurdStudio.AdminApi.Tests;

/// <summary>
/// Runs the real API pipeline in memory. Only the repositories are replaced, so no database is needed.
/// </summary>
public class AdminApiFactory : WebApplicationFactory<Program>
{
    public const string TestSecret = "test-only-signing-key-that-is-long-enough-1234";

    public IAuthRepository Auth { get; } = Substitute.For<IAuthRepository>();
    public IArtworkRepository Artworks { get; } = Substitute.For<IArtworkRepository>();
    public IImageRepository Images { get; } = Substitute.For<IImageRepository>();
    public IDashboardRepository Dashboard { get; } = Substitute.For<IDashboardRepository>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("JwtSettings:Secret", TestSecret);
        builder.ConfigureTestServices(services =>
        {
            services.AddScoped(_ => Auth);
            services.AddScoped(_ => Artworks);
            services.AddScoped(_ => Images);
            services.AddScoped(_ => Dashboard);
        });
    }

    public static JwtSettings Settings(string secret = TestSecret, int minutes = 15) => new()
    {
        Secret = secret,
        Issuer = "KurdStudio.AdminApi",
        Audience = "KurdStudio.AdminPanel",
        AccessTokenExpirationMinutes = minutes
    };

    public static string CreateToken(string secret = TestSecret, int minutes = 15) =>
        new JwtTokenService(Options.Create(Settings(secret, minutes)))
            .GenerateAccessToken(new AdminUser { Id = 1, Username = "admin" });

    public HttpClient CreateClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
