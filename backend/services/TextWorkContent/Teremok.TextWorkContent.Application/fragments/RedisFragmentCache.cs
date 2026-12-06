using StackExchange.Redis;

namespace Teremok.TextWorkContent.Application.fragments;

internal sealed class RedisFragmentCache : IFragmentCache, IAsyncDisposable
{
    private readonly Lock _connectionLock = new();
    private readonly ConfigurationOptions? _options;
    private readonly TimeSpan _timeout;
    private readonly TimeSpan _ttl;
    private Task<ConnectionMultiplexer>? _connection;

    public RedisFragmentCache(IConfiguration configuration, ILogger<RedisFragmentCache> logger) {
        var ttlSeconds = ReadPositiveInt(configuration["FragmentCache:TtlSeconds"], 3600);
        var timeoutMilliseconds = ReadPositiveInt(configuration["FragmentCache:TimeoutMilliseconds"], 250);
        _ttl = TimeSpan.FromSeconds(ttlSeconds);
        _timeout = TimeSpan.FromMilliseconds(timeoutMilliseconds);

        var endpoint = configuration["FragmentCache:Endpoint"];
        if (string.IsNullOrWhiteSpace(endpoint)) { return; }
        try {
            var options = ConfigurationOptions.Parse(endpoint);
            if (options.EndPoints.Count == 0) {
                logger.LogWarning("[{LogKind}] Fragment cache endpoint is invalid", "infrastructure");
                return;
            }
            options.AbortOnConnectFail = false;
            options.ConnectRetry = 0;
            options.ConnectTimeout = timeoutMilliseconds;
            options.AsyncTimeout = timeoutMilliseconds;
            options.BacklogPolicy = BacklogPolicy.FailFast;
            _options = options;
        }
        catch (ArgumentException) {
            logger.LogWarning("[{LogKind}] Fragment cache endpoint is invalid", "infrastructure");
        }
    }

    public async Task<string?> Get(Guid id, CancellationToken ct) {
        if (_options is null) { return null; }
        var database = await GetDatabase(ct);
        var value = await database.StringGetAsync(Key(id)).WaitAsync(_timeout, ct);
        return (string?)value;
    }

    public async Task Set(Guid id, string json, CancellationToken ct) {
        if (_options is null) { return; }
        var database = await GetDatabase(ct);
        await database.StringSetAsync(Key(id), json, _ttl).WaitAsync(_timeout, ct);
    }

    public async ValueTask DisposeAsync() {
        var connection = _connection;
        if (connection is null) { return; }
        try {
            await (await connection).DisposeAsync();
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException) {
            // A failed connection has no resources to release.
        }
    }

    private async Task<IDatabase> GetDatabase(CancellationToken ct) {
        ct.ThrowIfCancellationRequested();
        Task<ConnectionMultiplexer> connection;
        lock (_connectionLock) {
            if (_connection is null || _connection.IsFaulted) {
                _connection = ConnectionMultiplexer.ConnectAsync(_options!);
            }
            connection = _connection;
        }
        return (await connection.WaitAsync(_timeout, ct)).GetDatabase();
    }

    private static string Key(Guid id) => $"teremok:content:fragment:v1:{id:D}";

    private static int ReadPositiveInt(string? value, int defaultValue) =>
        int.TryParse(value, out var number) && number > 0 ? number : defaultValue;
}
