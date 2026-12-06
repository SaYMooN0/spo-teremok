using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using Teremok.DraftRecordings.Core;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.audio;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;
using Teremok.SharedCore.work;
using Teremok.SharedStorage;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class UploadTakeEndpoint
{
    private const long FileLimit = 100L * 1024 * 1024;
    private const long BodyLimit = FileLimit + 64 * 1024;
    private static readonly Encoding FieldEncoding = new UTF8Encoding(false, true);

    public static void MapUploadTake(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/fragments/{fragmentId:guid}/takes", Handle)
            .WithMetadata(new RequestSizeLimitAttribute(BodyLimit))
            .RequireAuthorization().WithName("DraftRecordings.UploadTake");
    }

    private static async Task<IResult> Handle(
        Guid fragmentId, HttpContext http, ContentClient content, IDraftsRepository repository,
        ITakeAudioProcessor audio, ObjectStorage storage, ILoggerFactory loggerFactory, CancellationToken ct) {
        if (!MediaTypeHeaderValue.TryParse(http.Request.ContentType, out var type) ||
            !type.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase)) {
            return new Err("request.content_type", ErrCategory.UnsupportedMediaType).ToHttpResult(http);
        }
        var boundary = HeaderUtilities.RemoveQuotes(type.Boundary).Value;
        if (boundary is not { Length: > 0 and <= 70 }) { return InvalidForm().ToHttpResult(http); }
        if (http.Request.ContentLength > BodyLimit) { return TooLarge().ToHttpResult(http); }
        if (fragmentId == Guid.Empty) { return new Err("validation.id", ErrCategory.Validation, "fragmentId").ToHttpResult(http); }

        var logger = loggerFactory.CreateLogger(nameof(UploadTakeEndpoint));
        var owner = UserId.Create(http.User.UserId()).AsSuccess();
        var directory = Directory.CreateTempSubdirectory("teremok-take-");
        try {
            var input = Path.Combine(directory.FullName, "input");
            var form = await ReadUpload(http.Request.Body, boundary, input, ct);
            if (form.IsErr(out var formError)) { return formError.ToHttpResult(http); }
            var upload = form.AsSuccess();

            var lookup = await content.GetFragment(fragmentId, ct);
            if (lookup.IsErr(out var contentError)) { return contentError.ToHttpResult(http); }
            var fragment = lookup.AsSuccess();
            var range = RecordingDuration.ForWordCount(WorkWords.Count(fragment.Text));
            if (range.IsErr(out var durationError)) { return durationError.ToHttpResult(http); }

            var output = Path.Combine(directory.FullName, $"output.{upload.Format.Value}");
            var measured = await audio.Convert(input, output, upload.Format, range.AsSuccess(), ct);
            if (measured.IsErr(out var audioError)) { return audioError.ToHttpResult(http); }

            var id = Guid.NewGuid();
            var key = $"takes/{owner.Value}/{id}.{upload.Format.Value}";
            await repository.TrackObjects([key], ct);
            await storage.Put(key, output, upload.Format.ContentType, ct);

            var take = new Take(id, owner, fragment.WorkId, fragment.RoleId, fragmentId, upload.Name,
                key, upload.Format, measured.AsSuccess(), new FileInfo(output).Length, DateTimeOffset.UtcNow);
            await repository.Add(take, ct);
            logger.LogInformation(
                "[{LogKind}] Take saved {TakeId} for fragment {FragmentId}, work {WorkId}, role {RoleId}, user {UserId}, request {RequestId}",
                "business", take.Id, fragmentId, take.WorkId, take.RoleId, owner.Value, http.TraceIdentifier);
            return Results.Created($"/api/v1/takes/{take.Id}/audio", TakeResponse.From(take));
        }
        finally {
            try { directory.Delete(recursive: true); }
            catch (IOException ex) {
                logger.LogWarning("[{LogKind}] Could not remove temporary audio files ({ErrorType}), request {RequestId}",
                    "infrastructure", ex.GetType().Name, http.TraceIdentifier);
            }
        }
    }

    private static async Task<ErrOr<Upload>> ReadUpload(Stream body, string boundary, string path, CancellationToken ct) {
        var reader = new MultipartReader(boundary, body);
        var fields = new HashSet<string>(StringComparer.Ordinal);
        string? name = null;
        var format = "mp3";
        var hasFile = false;
        try {
            while (await reader.ReadNextSectionAsync(ct) is { } section) {
                if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition)) {
                    return InvalidForm();
                }
                var field = HeaderUtilities.RemoveQuotes(disposition.Name).ToString();
                if (!fields.Add(field)) { return InvalidForm(); }
                if (field == "file" && disposition.IsFileDisposition()) {
                    var size = await SaveFile(section.Body, path, ct);
                    if (size > FileLimit) { return TooLarge(); }
                    hasFile = size > 0;
                }
                else if ((field is "name" or "format") && disposition.IsFormDisposition()) {
                    var buffer = new byte[513];
                    var count = await section.Body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, ct);
                    if (count == buffer.Length) { return new Err("validation.length", ErrCategory.Validation, field); }
                    var value = FieldEncoding.GetString(buffer, 0, count);
                    if (field == "name") { name = value; }
                    else { format = value; }
                }
                else { return InvalidForm(); }
            }
        }
        catch (InvalidDataException) { return InvalidForm(); }
        catch (DecoderFallbackException) { return InvalidForm(); }
        catch (IOException ex) when (ex is not BadHttpRequestException &&
            ex.Message.StartsWith("Unexpected end of Stream", StringComparison.OrdinalIgnoreCase)) {
            return InvalidForm();
        }

        var validatedName = TakeName.Create(name);
        var validatedFormat = AudioFormat.Create(format);
        Err? errors = hasFile ? null : new Err("validation.required", ErrCategory.Validation, "file");
        if (validatedName.IsErr(out var nameError)) { errors = errors?.WithNext(nameError) ?? nameError; }
        if (validatedFormat.IsErr(out var formatError)) { errors = errors?.WithNext(formatError) ?? formatError; }
        return errors is null ? new Upload(validatedName.AsSuccess(), validatedFormat.AsSuccess()) : errors;
    }

    private static async Task<long> SaveFile(Stream body, string path, CancellationToken ct) {
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        var buffer = new byte[64 * 1024];
        long total = 0;
        while (true) {
            var bytes = await body.ReadAsync(buffer, ct);
            if (bytes == 0) { return total; }
            total += bytes;
            if (total > FileLimit) { return total; }
            await file.WriteAsync(buffer.AsMemory(0, bytes), ct);
        }
    }

    private static Err InvalidForm() => new("request.invalid_multipart", ErrCategory.Validation);
    private static Err TooLarge() => new("request.too_large", ErrCategory.PayloadTooLarge, "file");
    private sealed record Upload(TakeName Name, AudioFormat Format);
}
