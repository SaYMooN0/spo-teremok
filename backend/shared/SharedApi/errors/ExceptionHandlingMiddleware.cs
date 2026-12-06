using System.Data.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Teremok.SharedCore.errs;

namespace Teremok.SharedApi.errors;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext http) {
        if (http.Request.Headers.TryGetValue("X-Request-ID", out var value) && value.Count == 1 &&
            value[0] is { Length: > 0 and <= 80 } id &&
            id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')) {
            http.TraceIdentifier = id;
        }
        http.Response.OnStarting(() => {
            http.Response.Headers["X-Request-ID"] = http.TraceIdentifier;
            return Task.CompletedTask;
        });
        try { await next(http); }
        catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested) { }
        catch (BadHttpRequestException exception) when (!http.Response.HasStarted) {
            http.Response.Clear();
            await TeremokErrors.Write(http, exception.StatusCode);
        }
        catch (Exception exception) {
            var endpoint = http.GetEndpoint()?.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName;
            var databaseError = exception.GetBaseException() as DbException;
            logger.LogError(
                "[{LogKind}] Request failed at {Endpoint}, request {RequestId}, error {ErrorType}, SQL state {SqlState}",
                "error", endpoint, http.TraceIdentifier, exception.GetType().Name, databaseError?.SqlState);
            if (http.Response.HasStarted) {
                http.Abort();
                return;
            }
            http.Response.Clear();
            await new Err("server.unexpected", ErrCategory.Unexpected).ToHttpResult(http).ExecuteAsync(http);
        }
    }
}

public static class TeremokErrors
{
    public static IApplicationBuilder UseTeremokErrors(this IApplicationBuilder app) =>
        app.UseMiddleware<ExceptionHandlingMiddleware>()
            .UseStatusCodePages(context => Write(context.HttpContext, context.HttpContext.Response.StatusCode));

    internal static Task Write(HttpContext http, int status) {
        var code = status switch {
            400 => "request.invalid",
            401 => "auth.required",
            403 => "auth.forbidden",
            404 => "request.not_found",
            405 => "request.method",
            409 => "request.conflict",
            413 => "request.too_large",
            415 => "request.content_type",
            416 => "audio.range",
            429 => "request.rate_limited",
            _ => "server.unexpected"
        };
        return Results.Json(new { errs = new[] { new { code } }, requestId = http.TraceIdentifier },
            statusCode: status).ExecuteAsync(http);
    }
}
