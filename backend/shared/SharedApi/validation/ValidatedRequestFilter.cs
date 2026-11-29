using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.SharedApi.validation;

public sealed class ValidatedRequestFilter<TRequest, TInput> : IEndpointFilter
    where TRequest : class, IValidatedRequest<TInput> where TInput : notnull
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) {
        var http = context.HttpContext;
        if (!http.Request.HasJsonContentType() ||
            !MediaTypeHeaderValue.TryParse(http.Request.ContentType, out var contentType) ||
            !SupportedCharset(HeaderUtilities.RemoveQuotes(contentType.Charset).Value)) {
            return new Err("request.content_type", ErrCategory.UnsupportedMediaType).ToHttpResult(http);
        }
        TRequest? request;
        try {
            request = await http.Request.ReadFromJsonAsync<TRequest>(http.RequestAborted);
        }
        catch (JsonException) {
            return new Err("request.invalid_json", ErrCategory.Validation).ToHttpResult(http);
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge) {
            return new Err("request.too_large", ErrCategory.PayloadTooLarge).ToHttpResult(http);
        }
        if (request is null) {
            return new Err("request.body_required", ErrCategory.Validation).ToHttpResult(http);
        }
        var validated = request.Validate();
        if (validated.IsErr(out var err)) { return err.ToHttpResult(http); }
        http.Items[typeof(TInput)] = validated.AsSuccess();
        return await next(context);
    }

    private static bool SupportedCharset(string? charset) {
        if (string.IsNullOrEmpty(charset)) { return true; }
        try {
            _ = Encoding.GetEncoding(charset);
            return true;
        }
        catch (ArgumentException) { return false; }
    }
}

public static class ValidatedRequestExtensions
{
    public static RouteHandlerBuilder WithValidatedRequest<TRequest, TInput>(this RouteHandlerBuilder route)
        where TRequest : class, IValidatedRequest<TInput> where TInput : notnull =>
        route.AddEndpointFilter<ValidatedRequestFilter<TRequest, TInput>>();

    public static TInput Validated<TInput>(this HttpContext http) where TInput : notnull =>
        http.Items.TryGetValue(typeof(TInput), out var input) && input is TInput typed
            ? typed : throw new InvalidOperationException("Request validation filter was not applied.");
}
