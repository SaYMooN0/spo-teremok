using Teremok.Recordings.Core;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.publications;

public static class ListRolePublicationsEndpoint
{
    public static void MapListRolePublications(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/works/{workId:guid}/role-publications", Handle)
            .RequireAuthorization().WithName("Recordings.ListRolePublications");
    }

    private static async Task<IResult> Handle(Guid workId, HttpContext http, IRecordingsRepository repository,
        CancellationToken ct) {
        var query = http.Request.Query;
        var rawRoleId = query["roleId"].ToString();
        Guid? roleId = null;
        if (rawRoleId.Length != 0) {
            if (!Guid.TryParse(rawRoleId, out var parsed) || parsed == Guid.Empty) {
                return RecordingResponses.Error(http, "request.invalid_value", ErrCategory.Validation, "roleId");
            }
            roleId = parsed;
        }
        var page = RecordingResponses.ReadPage(query);
        if (page.IsErr(out var error)) {
            return error.ToHttpResult(http);
        }
        return Results.Ok(await repository.ListPublications(workId, roleId, page.AsSuccess(), ct));
    }
}
