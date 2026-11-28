using Teremok.Auth.Core.users;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.Auth.Application.endpoints.auth;

public static class GetMeEndpoint
{
    public static void MapGetMe(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/auth/me", Handle).RequireAuthorization().WithName("Auth.Me");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users, CancellationToken ct) {
        if (!Guid.TryParse(http.User.FindFirst("sub")?.Value, out var rawId)) {
            return new Err("auth.required", ErrCategory.Unauthorized).ToHttpResult(http);
        }
        var id = UserId.Create(rawId);
        if (id.IsErr(out _)) { return new Err("auth.required", ErrCategory.Unauthorized).ToHttpResult(http); }
        var user = await users.FindById(id.AsSuccess(), ct);
        return user is null ? new Err("auth.required", ErrCategory.Unauthorized).ToHttpResult(http) :
            Results.Ok(new Response(user.Id.Value, user.Email.Value, user.DisplayName,
                user.IsAdmin, user.EmailConfirmed, user.MustChangePassword));
    }

    public sealed record Response(Guid Id, string Email, string DisplayName, bool IsAdmin,
        bool EmailConfirmed, bool MustChangePassword);
}
