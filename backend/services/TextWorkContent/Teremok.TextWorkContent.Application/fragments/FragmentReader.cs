using System.Text.Json;
using StackExchange.Redis;
using Teremok.SharedCore.operations;
using Teremok.SharedCore.work;
using Teremok.TextWorkContent.Core.works;

namespace Teremok.TextWorkContent.Application.fragments;

public sealed class FragmentReader(IContentRepository contents, IFragmentCache cache, ILogger<FragmentReader> logger)
{
    private static readonly OutageState CacheReads = new();
    private static readonly OutageState CacheWrites = new();

    public async Task<FragmentDetails?> Get(Guid id, CancellationToken ct) {
        ct.ThrowIfCancellationRequested();
        string? json;
        try {
            json = await cache.Get(id, ct);
            if (CacheReads.Recovered()) {
                logger.LogInformation("[{LogKind}] Fragment cache reads recovered", "infrastructure");
            }
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException) {
            if (CacheReads.Failed()) {
                logger.LogWarning("[{LogKind}] Fragment cache read failed ({ErrorType})",
                    "infrastructure", exception.GetType().Name);
            }
            ct.ThrowIfCancellationRequested();
            return await contents.GetFragment(id, ct);
        }

        ct.ThrowIfCancellationRequested();
        if (json is not null) {
            var cached = ReadCachedFragment(id, json);
            if (cached is not null) { return cached; }
            logger.LogWarning("[{LogKind}] Fragment cache entry is invalid", "infrastructure");
        }

        var fragment = await contents.GetFragment(id, ct);
        ct.ThrowIfCancellationRequested();
        if (fragment is null) { return null; }

        try {
            await cache.Set(id, JsonSerializer.Serialize(fragment, JsonSerializerOptions.Web), ct);
            if (CacheWrites.Recovered()) {
                logger.LogInformation("[{LogKind}] Fragment cache writes recovered", "infrastructure");
            }
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException) {
            if (CacheWrites.Failed()) {
                logger.LogWarning("[{LogKind}] Fragment cache write failed ({ErrorType})",
                    "infrastructure", exception.GetType().Name);
            }
        }
        ct.ThrowIfCancellationRequested();
        return fragment;
    }

    private static FragmentDetails? ReadCachedFragment(Guid id, string json) {
        try {
            var fragment = JsonSerializer.Deserialize<FragmentDetails>(json, JsonSerializerOptions.Web);
            return fragment is not null && fragment.Id == id && fragment.WorkId != Guid.Empty &&
                fragment.SegmentId != Guid.Empty && fragment.RoleId != Guid.Empty &&
                !string.IsNullOrWhiteSpace(fragment.Text) && fragment.WordCount > 0 ? fragment : null;
        }
        catch (JsonException) {
            return null;
        }
    }
}
