using Teremok.Auth.Core.users;

namespace Teremok.Auth.Application.endpoints.internal_api;

public static class GetUserStatisticsEndpoint
{
    public static void MapGetUserStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/internal/statistics", Handle).RequireAuthorization("Service").WithName("Auth.GetUserStatistics");
    }

    private static async Task<IResult> Handle(IUsersRepository users, CancellationToken ct) =>
        Results.Ok(new { users = await users.CountUsers(ct) });
}
