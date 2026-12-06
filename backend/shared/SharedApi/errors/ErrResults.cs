using Microsoft.AspNetCore.Http;
using Teremok.SharedCore.errs;

namespace Teremok.SharedApi.errors;

public static class ErrResults
{
    private static readonly ErrCategory[] Priority = [ErrCategory.Unexpected, ErrCategory.Unauthorized,
        ErrCategory.Forbidden, ErrCategory.PayloadTooLarge, ErrCategory.UnsupportedMediaType,
        ErrCategory.RateLimited, ErrCategory.Conflict, ErrCategory.NotFound, ErrCategory.Validation];

    public static IResult ToHttpResult(this Err err, HttpContext http) {
        var all = err.Flatten().ToArray();
        var category = Priority.First(category => all.Any(item => item.Category == category));
        var status = category switch {
            ErrCategory.Validation => 400,
            ErrCategory.Unauthorized => 401,
            ErrCategory.Forbidden => 403,
            ErrCategory.NotFound => 404,
            ErrCategory.Conflict => 409,
            ErrCategory.PayloadTooLarge => 413,
            ErrCategory.UnsupportedMediaType => 415,
            ErrCategory.RateLimited => 429,
            _ => 500
        };
        return Results.Json(new {
            Errs = all.Select(item => new { item.Code, item.Field, item.Args }),
            RequestId = http.TraceIdentifier
        }, statusCode: status);
    }
}
