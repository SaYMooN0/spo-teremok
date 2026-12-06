namespace Teremok.Catalog.Core.works;

public sealed record WorkPage<T>(IReadOnlyList<T> Items, long Total, int Limit, int Offset);

public sealed record WorkListQuery(string Search, string Sort, bool Descending, int Limit, int Offset);
