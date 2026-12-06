using Teremok.SharedCore.errs;

namespace Teremok.SharedCore.work;

public sealed record WorkImportDocument(
    int? SchemaVersion, string? ImportKey, string? Title, string? Author, string? Description,
    RoleRequest?[]? Roles, SegmentRequest?[]? Segments)
{
    public ErrOr<WorkImportInput> Validate() {
        var errors = new WorkValidationErrors();
        if (SchemaVersion != 1) { errors.Add("content.unsupported_schema_version", "schemaVersion"); }
        var importKey = errors.Text(ImportKey, "importKey", 128);
        var work = new WorkDocumentRequest(Title, Author, Description, Roles, Segments).Validate(complete: true);
        if (work.IsErr(out var err)) { errors.Add(err); }
        return errors.ToErr() is { } combined ? combined : new WorkImportInput(importKey, work.AsSuccess());
    }
}

public sealed record WorkImportInput(string ImportKey, WorkInput Work);
