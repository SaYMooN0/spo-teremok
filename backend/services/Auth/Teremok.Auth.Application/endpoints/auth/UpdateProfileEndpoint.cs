using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class UpdateProfileEndpoint
{
    public static void MapUpdateProfile(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPatch("/api/v1/auth/profile", Handle).RequireAuthorization()
            .WithValidatedRequest<Request, string>().WithName("Auth.UpdateProfile");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users, CancellationToken ct) {
        var identity = AuthTokens.ReadIdentity(http.User);
        if (identity is null) { return AuthRequests.SessionRequired(http); }
        var user = await users.UpdateDisplayName(identity, http.Validated<string>(), http.TraceIdentifier, ct);
        return user is null ? AuthRequests.SessionRequired(http) : Results.Ok(UserResponse.From(user));
    }

    private sealed record Request(string? DisplayName) : IValidatedRequest<string>
    {
        public ErrOr<string> Validate() => AuthRequests.DisplayName(DisplayName);
    }
}
