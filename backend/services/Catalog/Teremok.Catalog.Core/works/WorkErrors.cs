using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Core.works;

public static class WorkErrors
{
    public static Err NotFound => new("work.not_found", ErrCategory.NotFound);
    public static Err Immutable => new("work.published_immutable", ErrCategory.Conflict);
    public static Err Changed => new("work.changed", ErrCategory.Conflict);
}
