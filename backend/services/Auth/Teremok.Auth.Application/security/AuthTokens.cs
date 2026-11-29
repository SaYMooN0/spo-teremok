using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;
using Teremok.Auth.Core.users;
using Teremok.SharedCore.ids;

namespace Teremok.Auth.Application.security;

internal sealed class AuthTokens(IConfiguration configuration)
{
    private readonly byte[] key = Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"]!);
    private readonly string issuer = configuration["Jwt:Issuer"]!;
    private readonly string audience = configuration["Jwt:Audience"]!;

    public static string NewRefreshToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public string RefreshSuccessor(string token) => Derive($"teremok/auth/refresh/v1/{token}");

    public EmailToken NewEmailToken(EmailTokenPurpose purpose) {
        var id = Guid.NewGuid();
        return new EmailToken(id, purpose, Hash(EmailTokenValue(id, purpose)));
    }

    public string EmailTokenValue(Guid id, EmailTokenPurpose purpose) => Derive($"teremok/auth/email/v1/{purpose}/{id:N}");

    public SessionResponse CreateResponse(User user, Guid sessionId, string refreshToken) {
        var claims = new[] {
            new Claim("sub", user.Id.Value.ToString()),
            new Claim("name", user.DisplayName),
            new Claim("role", user.Role),
            new Claim("email_confirmed", user.EmailConfirmed ? "true" : "false"),
            new Claim("must_change_password", user.MustChangePassword ? "true" : "false"),
            new Claim("sid", sessionId.ToString()),
            new Claim("security_version", user.SecurityVersion.ToString(CultureInfo.InvariantCulture)),
            new Claim("jti", Guid.NewGuid().ToString())
        };
        var now = DateTime.UtcNow;
        var jwt = new JwtSecurityToken(issuer, audience, claims, now, now.AddMinutes(15),
            new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256));
        return new SessionResponse(new JwtSecurityTokenHandler().WriteToken(jwt), refreshToken, UserResponse.From(user));
    }

    public static SessionIdentity? ReadIdentity(ClaimsPrincipal principal) {
        if (!Guid.TryParse(principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ||
            !UserId.Create(id).IsSuccess(out var userId) ||
            !Guid.TryParse(principal.FindFirstValue("sid"), out var sessionId) || sessionId == Guid.Empty ||
            !int.TryParse(principal.FindFirstValue("security_version"), NumberStyles.None,
                CultureInfo.InvariantCulture, out var securityVersion) || securityVersion < 1) {
            return null;
        }
        return new SessionIdentity(userId, sessionId, securityVersion);
    }

    private string Derive(string input) =>
        WebEncoders.Base64UrlEncode(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(input)));
}

internal sealed record SessionResponse(string AccessToken, string RefreshToken, UserResponse User);

internal sealed record UserResponse(Guid Id, string DisplayName, string Email, string Role,
    bool EmailConfirmed, bool MustChangePassword)
{
    public static UserResponse From(User user) =>
        new(user.Id.Value, user.DisplayName, user.Email.Value, user.Role, user.EmailConfirmed, user.MustChangePassword);
}
