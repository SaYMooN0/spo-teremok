using System.Globalization;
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

    public static void Register(IServiceCollection services) {
        services.AddSingleton<AccountLoginLimiter>();
        services.AddRateLimiter(options => {
            AddIpLimit(options, Login, 120);
            AddIpLimit(options, Registration, 30);
            AddIpLimit(options, SendMail, 60);
            AddIpLimit(options, Redeem, 60);
            AddIpLimit(options, Refresh, 300);
            AddIpLimit(options, ChangePassword, 30);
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

    private static void AddIpLimit(RateLimiterOptions options, string policy, int count) {
        // A private BFF can represent several users with one network address.
        options.AddPolicy(policy, http => RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => Window(count)));
    }
}

internal sealed class AccountLoginLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<string> limiter = PartitionedRateLimiter.Create<string, string>(
        email => RateLimitPartition.GetFixedWindowLimiter(email, _ => AuthRateLimits.Window(10)));

    public RateLimitLease Acquire(string email) => limiter.AttemptAcquire(email);

    public void Dispose() => limiter.Dispose();
}
