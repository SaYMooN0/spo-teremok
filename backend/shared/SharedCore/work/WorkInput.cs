namespace Teremok.SharedCore.work;

public sealed record WorkInput(string Title, string Author, string Description, RoleInput[] Roles, SegmentInput[] Segments);

public sealed record RoleInput(string Key, string Name);

public sealed record SegmentInput(string Key, string Title, FragmentInput[] Fragments);

public sealed record FragmentInput(string Key, string RoleKey, string Text, int WordCount);
