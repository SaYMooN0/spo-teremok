using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Teremok.SharedApi.auth;

public static class AuthenticationRegistration
{
    public static IServiceCollection AddTeremokAuthentication(this IServiceCollection services, IConfiguration config) {
        var key = config["Jwt:SigningKey"] ?? throw new InvalidOperationException("Configure Jwt:SigningKey.");
        if (Encoding.UTF8.GetByteCount(key) < 32) { throw new InvalidOperationException("JWT signing key is too short."); }
        var issuer = config["Jwt:Issuer"] ?? throw new InvalidOperationException("Configure Jwt:Issuer.");
        var audience = config["Jwt:Audience"] ?? throw new InvalidOperationException("Configure Jwt:Audience.");
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options => {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters {
                ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ValidateIssuer = true, ValidIssuer = issuer, ValidateAudience = true, ValidAudience = audience,
                ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30), RoleClaimType = "role", NameClaimType = "sub"
            };
        });
        services.AddAuthorizationBuilder().AddPolicy("Admin", policy => policy.RequireRole("Admin"));
        // TODO: confirmed-email / forced-password-change policies and auth challenge Err envelopes.
        return services;
    }
}
