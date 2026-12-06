using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.UnitTests;

public sealed class AuthTests
{
    private const string SigningKey = "test-signing-key-at-least-32-bytes";
    private const string Issuer = "teremok.tests";
    private const string Audience = "teremok.tests.users";

    [Theory]
    [InlineData(11, false)]
    [InlineData(12, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void PasswordPreservesSpacesAndEnforcesLength(int length, bool valid) {
        var password = new string('x', length - 2).Insert(0, " ") + " ";
        var result = AuthRequests.Password(password, "newPassword");

        if (valid) {
            Assert.Equal(password, result.AsSuccess());
        }
        else {
            Assert.True(result.IsErr(out var error));
            Assert.Equal(("validation.length", ErrCategory.Validation, "newPassword"),
                (error.Code, error.Category, error.Field));
        }
    }

    [Fact]
    public void EmailIdentityIsTrimmedAndCaseInsensitive() {
        var email = new EmailRequest("  Reader@Example.ORG ").Validate().AsSuccess();
        Assert.Equal("reader@example.org", email.Value);
        Assert.Equal(Email.Create("reader@example.org").AsSuccess(), email);
    }

    [Fact]
    public void RefreshTokensAndSuccessorsPassValidation() {
        var tokens = CreateTokens();
        var initial = AuthTokens.NewRefreshToken();
        var successor = tokens.RefreshSuccessor(initial);

        Assert.Equal(initial, new RefreshTokenRequest(initial).Validate().AsSuccess());
        Assert.Equal(successor, new RefreshTokenRequest(successor).Validate().AsSuccess());
        Assert.Equal(successor, CreateTokens().RefreshSuccessor(initial));
        Assert.NotEqual(initial, successor);
        Assert.NotEqual(AuthTokens.Hash(initial), AuthTokens.Hash(successor));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa=")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa+")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaя")]
    public void RefreshRequestRejectsMalformedTokens(string? refreshToken) {
        Assert.True(new RefreshTokenRequest(refreshToken).Validate().IsErr(out var error));
        Assert.Equal(("validation.invalid", "refreshToken"), (error.Code, error.Field));
    }

    [Fact]
    public void AccessTokenCarriesTheSessionIdentityAndAccountFlags() {
        var user = new User(UserId.Create(Guid.NewGuid()).AsSuccess(), Email.Create("reader@example.org").AsSuccess(),
            "Reader", "unused-password-hash", IsAdmin: true, EmailConfirmed: true, MustChangePassword: true,
            SecurityVersion: 7);
        var sessionId = Guid.NewGuid();
        var refreshToken = AuthTokens.NewRefreshToken();

        var session = CreateTokens().CreateResponse(user, sessionId, refreshToken);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(session.AccessToken, new TokenValidationParameters {
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            ValidateIssuerSigningKey = true,
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            ValidateLifetime = true
        }, out var jwt);

        Assert.Equal(new SessionIdentity(user.Id, sessionId, 7), AuthTokens.ReadIdentity(principal));
        Assert.Equal("Admin", principal.FindFirst("role")?.Value);
        Assert.Equal("true", principal.FindFirst("email_confirmed")?.Value);
        Assert.Equal("true", principal.FindFirst("must_change_password")?.Value);
        Assert.Equal(TimeSpan.FromMinutes(15), jwt.ValidTo - jwt.ValidFrom);
        Assert.Equal(refreshToken, session.RefreshToken);
        Assert.Equal("reader@example.org", session.User.Email);
    }

    [Theory]
    [InlineData("sub", "invalid")]
    [InlineData("sub", "00000000-0000-0000-0000-000000000000")]
    [InlineData("sid", null)]
    [InlineData("sid", "00000000-0000-0000-0000-000000000000")]
    [InlineData("security_version", null)]
    [InlineData("security_version", "0")]
    [InlineData("security_version", "+1")]
    public void InvalidIdentityClaimsDoNotIdentifyASession(string claimType, string? value) {
        var claims = new Dictionary<string, string> {
            ["sub"] = Guid.NewGuid().ToString(),
            ["sid"] = Guid.NewGuid().ToString(),
            ["security_version"] = "1"
        };
        if (value is null) {
            claims.Remove(claimType);
        }
        else {
            claims[claimType] = value;
        }
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims.Select(claim => new Claim(claim.Key, claim.Value))));

        Assert.Null(AuthTokens.ReadIdentity(principal));
    }

    private static AuthTokens CreateTokens() => new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> {
            ["Jwt:SigningKey"] = SigningKey,
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience
        }).Build());
}
