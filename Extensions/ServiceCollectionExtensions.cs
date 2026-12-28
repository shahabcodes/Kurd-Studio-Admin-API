using System.Text;
using FluentValidation;
using KurdStudio.AdminApi.Auth;
using KurdStudio.AdminApi.Data;
using KurdStudio.AdminApi.Repositories.Implementations;
using KurdStudio.AdminApi.Repositories.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace KurdStudio.AdminApi.Extensions;

public static class ServiceCollectionExtensions
{
    // HMAC-SHA256 needs a key of at least 256 bits.
    private const int MinimumSecretBytes = 32;

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Data
        services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

        // Auth
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        // Repositories
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IArtworkRepository, ArtworkRepository>();
        services.AddScoped<IWritingRepository, WritingRepository>();
        services.AddScoped<IImageRepository, ImageRepository>();
        services.AddScoped<ISiteRepository, SiteRepository>();
        services.AddScoped<INavigationRepository, NavigationRepository>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();

        // Validators
        services.AddValidatorsFromAssemblyContaining<Program>();

        return services;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("JwtSettings");
        services.Configure<JwtSettings>(jwtSettings);

        var secret = jwtSettings["Secret"];
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < MinimumSecretBytes)
        {
            throw new InvalidOperationException(
                "JwtSettings:Secret must be set to at least 32 bytes. " +
                "Use user secrets in development or the JwtSettings__Secret environment variable in production.");
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwtSettings["Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();

        return services;
    }

    public static IServiceCollection AddCorsPolicy(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:4300", "https://localhost:4300"];

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.WithOrigins(origins)
                      .AllowAnyMethod()
                      .AllowAnyHeader()
                      .AllowCredentials();
            });
        });

        return services;
    }
}
