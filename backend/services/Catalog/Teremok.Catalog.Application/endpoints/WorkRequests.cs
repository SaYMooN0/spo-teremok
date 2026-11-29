using Teremok.Catalog.Core.works;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints;

internal static class WorkRequests
{
    public static ErrOr<WorkListQuery> Page(IQueryCollection query, bool admin) {
        Err? errors = null;
        void Add(string field) {
            var error = new Err("validation.invalid", ErrCategory.Validation, field);
            errors = errors is null ? error : errors.WithNext(error);
        }
        int Number(string field, int fallback, int min, int max) {
            if (!query.TryGetValue(field, out var raw)) { return fallback; }
            if (raw.Count == 1 && int.TryParse(raw[0], out var value) && value >= min && value <= max) { return value; }
            Add(field);
            return fallback;
        }

        var limit = Number("limit", 20, 1, 100);
        var offset = Number("offset", 0, 0, int.MaxValue);
        var search = query["search"].ToString().Trim();
        if (search.Length > 200 || search.Contains('\0')) { Add("search"); }
        var sort = query.TryGetValue("sort", out var rawSort) ? rawSort.ToString() : admin ? "updatedAt" : "publishedAt";
        if (sort is not ("title" or "author" or "publishedAt") &&
            !(admin && sort is "createdAt" or "updatedAt")) {
            Add("sort");
        }
        var direction = query.TryGetValue("direction", out var rawDirection)
            ? rawDirection.ToString()
            : sort is "title" or "author" ? "asc" : "desc";
        if (direction is not ("asc" or "desc")) { Add("direction"); }
        return errors is null ? new WorkListQuery(search, sort, direction == "desc", limit, offset) : errors;
    }
}
