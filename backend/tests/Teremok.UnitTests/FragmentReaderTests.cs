using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;
using Teremok.SharedCore.work;
using Teremok.TextWorkContent.Application.fragments;
using Teremok.TextWorkContent.Core.works;

namespace Teremok.UnitTests;

public sealed class FragmentReaderTests
{
    private readonly FragmentDetails _fragment =
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Реплика мышки.", 2);
    private readonly CacheStub _cache = new();
    private readonly ContentStub _contents = new();
    private readonly FragmentReader _reader;

    public FragmentReaderTests() => _reader = new FragmentReader(_contents, _cache, NullLogger<FragmentReader>.Instance);

    [Fact]
    public async Task CacheHitReturnsTheFragmentWithoutReadingTheRepository() {
        _cache.Read = _ => Task.FromResult<string?>(JsonSerializer.Serialize(_fragment, JsonSerializerOptions.Web));

        var result = await _reader.Get(_fragment.Id, TestContext.Current.CancellationToken);

        Assert.Equal(_fragment, result);
        Assert.Equal(_fragment.Id, Assert.Single(_cache.Reads));
        Assert.Empty(_contents.Reads);
        Assert.Empty(_cache.Writes);
    }

    [Fact]
    public async Task CacheMissReadsTheRepositoryAndStoresTheFoundFragment() {
        _contents.Fragment = _fragment;

        var result = await _reader.Get(_fragment.Id, TestContext.Current.CancellationToken);

        Assert.Same(_fragment, result);
        Assert.Equal(_fragment.Id, Assert.Single(_contents.Reads));
        var (id, json) = Assert.Single(_cache.Writes);
        Assert.Equal(_fragment.Id, id);
        Assert.Equal(_fragment, JsonSerializer.Deserialize<FragmentDetails>(json, JsonSerializerOptions.Web));
    }

    [Fact]
    public async Task MissingFragmentRemainsUncached() {
        var result = await _reader.Get(_fragment.Id, TestContext.Current.CancellationToken);

        Assert.Null(result);
        Assert.Equal(_fragment.Id, Assert.Single(_contents.Reads));
        Assert.Empty(_cache.Writes);
    }

    [Theory]
    [InlineData("{broken json")]
    [InlineData("null")]
    [InlineData("{}")]
    public async Task MalformedCacheEntryIsReplacedFromTheRepository(string json) {
        _cache.Read = _ => Task.FromResult<string?>(json);
        await AssertCacheEntryReplaced();
    }

    [Fact]
    public async Task CacheEntryFromAnotherFragmentIsReplacedFromTheRepository() {
        var wrongFragment = _fragment with { Id = Guid.NewGuid() };
        _cache.Read = _ => Task.FromResult<string?>(JsonSerializer.Serialize(wrongFragment, JsonSerializerOptions.Web));
        await AssertCacheEntryReplaced();
    }

    [Fact]
    public async Task CacheReadTimeoutFallsBackWithoutAttemptingACacheWrite() {
        _cache.Read = _ => Task.FromException<string?>(new TimeoutException());
        _contents.Fragment = _fragment;

        var result = await _reader.Get(_fragment.Id, TestContext.Current.CancellationToken);

        Assert.Same(_fragment, result);
        Assert.Equal(_fragment.Id, Assert.Single(_contents.Reads));
        Assert.Empty(_cache.Writes);
    }

    [Fact]
    public async Task CacheWriteFailureStillReturnsTheRepositoryFragment() {
        _contents.Fragment = _fragment;
        _cache.Write = _ => Task.FromException(new RedisConnectionException(
            ConnectionFailureType.UnableToConnect, CommandFlags.None, "Test connection failure",
            innerException: null, commandStatus: CommandStatus.WaitingToBeSent));

        var result = await _reader.Get(_fragment.Id, TestContext.Current.CancellationToken);

        Assert.Same(_fragment, result);
        Assert.Equal(_fragment.Id, Assert.Single(_contents.Reads));
        Assert.Equal(_fragment.Id, Assert.Single(_cache.Writes).Id);
    }

    [Fact]
    public async Task CancelledRequestDoesNotReadTheCacheOrRepository() {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _reader.Get(_fragment.Id, cancellation.Token));

        Assert.Empty(_cache.Reads);
        Assert.Empty(_contents.Reads);
        Assert.Empty(_cache.Writes);
    }

    [Fact]
    public async Task CancellationDuringCacheTimeoutDoesNotFallBackToTheRepository() {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        _cache.Read = async _ => {
            await cancellation.CancelAsync();
            throw new TimeoutException();
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _reader.Get(_fragment.Id, cancellation.Token));

        Assert.Equal(_fragment.Id, Assert.Single(_cache.Reads));
        Assert.Empty(_contents.Reads);
        Assert.Empty(_cache.Writes);
    }

    private async Task AssertCacheEntryReplaced() {
        _contents.Fragment = _fragment;

        var result = await _reader.Get(_fragment.Id, TestContext.Current.CancellationToken);

        Assert.Same(_fragment, result);
        Assert.Equal(_fragment.Id, Assert.Single(_contents.Reads));
        var (id, json) = Assert.Single(_cache.Writes);
        Assert.Equal(_fragment.Id, id);
        Assert.Equal(_fragment, JsonSerializer.Deserialize<FragmentDetails>(json, JsonSerializerOptions.Web));
    }

    private sealed class CacheStub : IFragmentCache
    {
        public Func<CancellationToken, Task<string?>> Read { get; set; } = _ => Task.FromResult<string?>(null);
        public Func<CancellationToken, Task> Write { get; set; } = _ => Task.CompletedTask;
        public List<Guid> Reads { get; } = [];
        public List<(Guid Id, string Json)> Writes { get; } = [];

        public Task<string?> Get(Guid id, CancellationToken ct) {
            Reads.Add(id);
            return Read(ct);
        }

        public Task Set(Guid id, string json, CancellationToken ct) {
            Writes.Add((id, json));
            return Write(ct);
        }
    }

    private sealed class ContentStub : IContentRepository
    {
        public FragmentDetails? Fragment { get; set; }
        public List<Guid> Reads { get; } = [];

        public Task<FragmentDetails?> GetFragment(Guid id, CancellationToken ct) {
            Reads.Add(id);
            return Task.FromResult(Fragment);
        }

        public Task<PublishedContent?> GetWork(Guid workId, CancellationToken ct) => throw new NotSupportedException();
        public Task<RoleDetails?> GetRole(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<long> CountWorks(CancellationToken ct) => throw new NotSupportedException();
        public Task Save(PublishedContent content, Guid eventId, string correlationId, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
