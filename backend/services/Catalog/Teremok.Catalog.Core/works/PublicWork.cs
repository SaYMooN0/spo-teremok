namespace Teremok.Catalog.Core.works;

public sealed record PublicWork(Guid Id, string Title, string Author, string Description, DateTimeOffset PublishedAt);
