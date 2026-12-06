using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.validation;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ResendConfirmationEndpoint
{
    public static void MapResendConfirmation(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/resend-confirmation", Handle).AllowAnonymous()
            .RequireRateLimiting(AuthRateLimits.SendMail)
            .WithValidatedRequest<EmailRequest, Email>().WithName("Auth.ResendConfirmation");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users,
        AuthTokens tokens, CancellationToken ct) {
        await users.IssueEmailToken(http.Validated<Email>(), tokens.NewEmailToken(EmailTokenPurpose.Confirmation), ct);
        return Results.Accepted();
    }
}
