using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.validation;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ForgotPasswordEndpoint
{
    public static void MapForgotPassword(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/forgot-password", Handle).AllowAnonymous()
            .RequireRateLimiting(AuthRateLimits.SendMail)
            .WithValidatedRequest<EmailRequest, Email>().WithName("Auth.ForgotPassword");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users,
        AuthTokens tokens, CancellationToken ct) {
        await users.IssueEmailToken(http.Validated<Email>(), tokens.NewEmailToken(EmailTokenPurpose.PasswordReset), ct);
        return Results.Accepted();
    }
}
