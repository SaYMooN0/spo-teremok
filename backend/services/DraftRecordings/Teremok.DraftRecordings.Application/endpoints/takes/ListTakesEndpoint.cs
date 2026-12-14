using System.Globalization;
using Teremok.DraftRecordings.Core;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class ListTakesEndpoint
{
    public static void MapListTakes(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/roles/{roleId:guid}/takes", Handle)
            .RequireAuthorization().WithName("DraftRecordings.ListTakes");
    }

    private static async Task<IResult> Handle(
        Guid roleId, Guid? fragmentId, HttpContext http, IDraftsRepository repository, CancellationToken ct) {
        var query = http.Request.Query;
        var sort = query["sort"].ToString() switch {
            "" or "date" => TakeSort.Date,
            "duration" => TakeSort.Duration,
            "name" => TakeSort.Name,
            _ => (TakeSort?)null
        };
        var direction = query["direction"].ToString();
        var limit = query.TryGetValue("limit", out var rawLimit) ? Number(rawLimit.ToString()) : 20;
        var offset = query.TryGetValue("offset", out var rawOffset) ? Number(rawOffset.ToString()) : 0;
        Err? errors = null;
        if (roleId == Guid.Empty) { Add(new Err("validation.id", ErrCategory.Validation, "roleId")); }
        if (fragmentId == Guid.Empty || query["fragmentId"].Count > 1) {
            Add(new Err("validation.id", ErrCategory.Validation, "fragmentId"));
        }
        if (sort is null || query["sort"].Count > 1) { Add(new Err("validation.sort", ErrCategory.Validation, "sort")); }
        if (direction is not ("" or "asc" or "desc") || query["direction"].Count > 1) {
            Add(new Err("validation.sort", ErrCategory.Validation, "direction"));
        }
        if (limit is < 1 or > 100) { Add(new Err("validation.pagination", ErrCategory.Validation, "limit")); }
        if (offset < 0) { Add(new Err("validation.pagination", ErrCategory.Validation, "offset")); }
        if (errors is not null) { return errors.ToHttpResult(http); }

        var owner = UserId.Create(http.User.UserId()).AsSuccess();
        var page = await repository.List(owner, roleId, fragmentId, sort!.Value, direction != "asc", limit, offset, ct);
        return Results.Ok(new {
            Items = page.Items.Select(TakeResponse.From), page.Total, page.NextNumber,
            page.RecordedFragments, page.Selections
        });

        void Add(Err error) => errors = errors is null ? error : errors.WithNext(error);
    }

    private static int Number(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : -1;
}
