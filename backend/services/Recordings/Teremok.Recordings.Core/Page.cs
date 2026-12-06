namespace Teremok.Recordings.Core;

public sealed record Page<T>(IReadOnlyList<T> Items, long Total);

public sealed record PageRequest(int Limit, long Offset, string Sort, bool Ascending);
