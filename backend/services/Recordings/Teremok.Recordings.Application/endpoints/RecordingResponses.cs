using System.Globalization;
using System.Security.Claims;
using Teremok.Recordings.Core;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints;

internal static class RecordingResponses
{
    public static IResult Error(HttpContext http, string code, ErrCategory category, string? field = null) =>
        new Err(code, category, field).ToHttpResult(http);

    public static Guid? Owner(ClaimsPrincipal user) {
        var value = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return user.Identity?.IsAuthenticated is true && Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    }

    public static bool CanViewPrivate(ClaimsPrincipal user) =>
        user.HasClaim("email_confirmed", "true") && user.HasClaim("must_change_password", "false");

    public static ErrOr<PageRequest> ReadPage(IQueryCollection query) {
        var pageText = query["page"].ToString();
        var limitText = query["limit"].ToString();
        var sort = query["sort"].ToString();
        var direction = query["direction"].ToString();
        var page = 1;
        var limit = 20;
        Err? errors = null;

        void Add(string field) {
            var err = new Err("request.invalid_value", ErrCategory.Validation, field);
            errors = errors is null ? err : errors.WithNext(err);
        }

        if (pageText.Length != 0 &&
            (!int.TryParse(pageText, NumberStyles.None, CultureInfo.InvariantCulture, out page) || page < 1)) {
            Add("page");
        }
        if (limitText.Length != 0 &&
            (!int.TryParse(limitText, NumberStyles.None, CultureInfo.InvariantCulture, out limit) || limit is < 1 or > 100)) {
            Add("limit");
        }
        if (sort is not ("" or "createdAt" or "displayName")) {
            Add("sort");
        }
        if (direction is not ("" or "asc" or "desc")) {
            Add("direction");
        }
        return errors is null ? new PageRequest(limit, (page - 1L) * limit, sort, direction == "asc") : errors;
    }

    public static IResult Created(HttpContext http, CreationResult result) {
        if (result.Id is { } id) {
            var statusUrl = $"/api/v1/renders/{id:D}";
            return Results.Accepted(statusUrl, new { id, statusUrl });
        }
        return Error(http, result.ErrorCode!, result.ErrorCode == "recordings.idempotency_conflict"
            ? ErrCategory.Conflict : ErrCategory.Validation);
    }

    public static IResult FromLease(HttpContext http, LeaseResult result) => result switch {
        LeaseResult.Applied => Results.NoContent(),
        LeaseResult.InvalidOutputs => Error(http, "recordings.invalid_outputs", ErrCategory.Validation, "outputs"),
        _ => Error(http, "recordings.lease_lost", ErrCategory.Conflict)
    };

    public static object Render(RenderJob job) => new {
        job.Id,
        job.WorkId,
        job.DisplayName,
        job.Status,
        job.Format,
        job.SplitBySegment,
        job.ErrorCode,
        job.CreatedAt,
        job.CompletedAt,
        Outputs = job.Outputs.Select(output => new {
            output.Index,
            output.SegmentId,
            output.Format,
            output.DurationMs,
            output.ByteSize,
            Url = $"/api/v1/renders/{job.Id:D}/outputs/{output.Index}"
        })
    };
}
