using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.security;

internal static class AuthRateLimits
{
    public const string Login = "auth-login";
    public const string Registration = "auth-registration";
    public const string SendMail = "auth-send-mail";
    public const string Redeem = "auth-redeem";
    public const string Refresh = "auth-refresh";
    public const string ChangePassword = "auth-change-password";

    public static void Register(IServiceCollection services, IConfiguration configuration) {
        var proxyKey = configuration["BFF_AUTH_PROXY_CREDENTIAL"];
        if (proxyKey is { Length: > 0 } && Encoding.UTF8.GetByteCount(proxyKey) < 32) {
            throw new InvalidOperationException("BFF_AUTH_PROXY_CREDENTIAL is too short.");
        }
        var proxyHash = string.IsNullOrEmpty(proxyKey) ? null : SHA256.HashData(Encoding.UTF8.GetBytes(proxyKey));
        services.AddSingleton<AccountLoginLimiter>();
        services.AddRateLimiter(options => {
            AddIpLimit(options, proxyHash, Login, 120);
            AddIpLimit(options, proxyHash, Registration, 30);
            AddIpLimit(options, proxyHash, SendMail, 60);
            AddIpLimit(options, proxyHash, Redeem, 60);
            AddIpLimit(options, proxyHash, Refresh, 300);
            AddIpLimit(options, proxyHash, ChangePassword, 30);
            options.OnRejected = (context, _) => new ValueTask(Reject(context.HttpContext, context.Lease));
        });
    }

    public static async Task Reject(HttpContext http, RateLimitLease lease) {
        await Rejection(http, lease).ExecuteAsync(http);
    }

    public static IResult Rejection(HttpContext http, RateLimitLease lease) {
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out var retry)) {
            http.Response.Headers.RetryAfter = Math.Ceiling(retry.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }
        return new Err("request.rate_limited", ErrCategory.RateLimited).ToHttpResult(http);
    }

    public static FixedWindowRateLimiterOptions Window(int count) => new() {
        PermitLimit = count,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
        AutoReplenishment = true
    };

    private static void AddIpLimit(RateLimiterOptions options, byte[]? proxyHash, string policy, int count) =>
        options.AddPolicy(policy, http => RateLimitPartition.GetFixedWindowLimiter(
            ClientAddress(http, proxyHash), _ => Window(count)));

    private static string ClientAddress(HttpContext http, byte[]? proxyHash) {
        var ip = http.Connection.RemoteIpAddress;
        if (proxyHash is not null &&
            http.Request.Headers.TryGetValue("X-Teremok-Proxy-Key", out var key) && key.Count == 1 &&
            http.Request.Headers.TryGetValue("X-Teremok-Client-IP", out var claimed) && claimed.Count == 1 &&
            IPAddress.TryParse(claimed[0], out var forwarded) &&
            CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(key[0]!)), proxyHash)) {
            ip = forwarded;
        }
        if (ip?.IsIPv4MappedToIPv6 == true) { ip = ip.MapToIPv4(); }
        return ip?.ToString() ?? "unknown";
    }
}

internal sealed class AccountLoginLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<string> limiter = PartitionedRateLimiter.Create<string, string>(
        email => RateLimitPartition.GetFixedWindowLimiter(email, _ => AuthRateLimits.Window(10)));

    public RateLimitLease Acquire(string email) => limiter.AttemptAcquire(email);

    public void Dispose() => limiter.Dispose();
}
