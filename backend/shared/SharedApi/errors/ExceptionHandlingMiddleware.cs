using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Teremok.SharedCore.errs;

namespace Teremok.SharedApi.errors;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext http) {
        try { await next(http); }
        catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested) { }
        catch (Exception exception) {
            logger.LogError(exception, "Unhandled request {RequestId}", http.TraceIdentifier);
            if (http.Response.HasStarted) { throw; }
            http.Response.Clear();
            await new Err("server.unexpected", ErrCategory.Unexpected).ToHttpResult(http).ExecuteAsync(http);
        }
    }
}
