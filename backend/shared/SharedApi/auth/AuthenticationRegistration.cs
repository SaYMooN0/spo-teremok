using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Teremok.SharedApi.auth;

public static class AuthenticationRegistration
{
    private const string ServiceScheme = "Service";
    private const string CredentialHeader = "X-Service-Credential";

    public static IServiceCollection AddTeremokAuthentication(this IServiceCollection services, IConfiguration config) {
        var key = config["Jwt:SigningKey"] ?? throw new InvalidOperationException("Configure Jwt:SigningKey.");
        if (Encoding.UTF8.GetByteCount(key) < 32) { throw new InvalidOperationException("JWT signing key is too short."); }
        var issuer = Required(config, "Jwt:Issuer");
        var audience = Required(config, "Jwt:Audience");
        var credential = Credential(config);
        services.AddSingleton(new InternalCredential(SHA256.HashData(Encoding.UTF8.GetBytes(credential))));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options => {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(5),
                RoleClaimType = "role",
                NameClaimType = "sub",
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            };
        }).AddScheme<AuthenticationSchemeOptions, ServiceAuthenticationHandler>(ServiceScheme, _ => { });
        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(Confirmed(new AuthorizationPolicyBuilder()).Build())
            .AddPolicy("Admin", policy => Confirmed(policy).RequireRole("Admin"))
            .AddPolicy("Session", policy => policy.RequireAuthenticatedUser().RequireAssertion(HasUserId))
            .AddPolicy(ServiceScheme, policy => policy.AddAuthenticationSchemes(ServiceScheme).RequireAuthenticatedUser());
        return services;
    }

    private static AuthorizationPolicyBuilder Confirmed(AuthorizationPolicyBuilder policy) =>
        policy.RequireAuthenticatedUser().RequireAssertion(HasUserId)
            .RequireClaim("email_confirmed", "true").RequireClaim("must_change_password", "false");

    private static bool HasUserId(AuthorizationHandlerContext context) =>
        Guid.TryParse(context.User.FindFirstValue("sub"), out var id) && id != Guid.Empty;

    public static Guid UserId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);

    public static IServiceCollection AddServiceHttpClient(this IServiceCollection services, IConfiguration config, string envKey) {
        if (!Uri.TryCreate(Required(config, envKey), UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme is not ("http" or "https") || baseUri.UserInfo.Length > 0) {
            throw new InvalidOperationException($"Configure {envKey} as an HTTP service address.");
        }
        var credential = Credential(config);
        services.AddHttpClient(envKey, (provider, client) => {
            client.BaseAddress = baseUri;
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.Add(CredentialHeader, credential);
            var context = provider.GetService<IHttpContextAccessor>()?.HttpContext;
            if (context is not null) { client.DefaultRequestHeaders.Add("X-Request-ID", context.TraceIdentifier); }
        }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();
        services.AddHttpContextAccessor();
        return services;
    }

    private static string Required(IConfiguration config, string name) =>
        config[name] is { Length: > 0 } value && !string.IsNullOrWhiteSpace(value) ? value :
            throw new InvalidOperationException($"Configure {name}.");

    private static string Credential(IConfiguration config) {
        var credential = Required(config, "SERVICE_CREDENTIAL");
        if (Encoding.UTF8.GetByteCount(credential) < 32 || credential.Any(char.IsWhiteSpace)) {
            throw new InvalidOperationException("SERVICE_CREDENTIAL must contain at least 32 bytes without whitespace.");
        }
        return credential;
    }

    internal sealed record InternalCredential(byte[] Hash);

    internal sealed class ServiceAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        InternalCredential expected) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() {
            if (!Request.Headers.TryGetValue(CredentialHeader, out var header)) {
                return Task.FromResult(AuthenticateResult.NoResult());
            }
            var actual = SHA256.HashData(Encoding.UTF8.GetBytes(header.ToString()));
            if (header.Count != 1 || !CryptographicOperations.FixedTimeEquals(actual, expected.Hash)) {
                return Task.FromResult(AuthenticateResult.Fail("Invalid service credential."));
            }
            var service = new ClaimsIdentity([new Claim(ClaimTypes.Name, "teremok-service")], ServiceScheme);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(service), ServiceScheme)));
        }
    }
}
