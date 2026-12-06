namespace Teremok.TextWorkContent.Application.fragments;

public interface IFragmentCache
{
    Task<string?> Get(Guid id, CancellationToken ct);
    Task Set(Guid id, string json, CancellationToken ct);
}
