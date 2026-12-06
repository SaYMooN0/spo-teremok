using System.Data;
using System.Text.Json;
using Dapper;
using Npgsql;
using Teremok.Catalog.Core.works;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;
using Teremok.SharedDatabase;

namespace Teremok.Catalog.Database;

internal sealed class WorksRepository(NpgsqlDataSource dataSource) : IWorksRepository
{
    private const string SummaryColumns = """
        id, import_key AS ImportKey, title, author, description, status, content_ready AS ContentReady,
        published_at AS PublishedAt, created_at AS CreatedAt, updated_at AS UpdatedAt
        """;
    private const string DocumentColumns = SummaryColumns + ", draft_document::text AS DocumentJson";
    private const string PublicFilter = "status = 'Published' AND content_ready";
    private const string SearchFilter = """
        (@Search = '' OR strpos(lower(title), lower(@Search)) > 0 OR strpos(lower(author), lower(@Search)) > 0)
        """;
    private const string ReadyConsumer = "catalog-work-content-ready";

    public async Task<WorkPage<PublicWork>> ListPublic(WorkListQuery query, CancellationToken ct) {
        var (rows, total) = await List(query, publicOnly: true, ct);
        return new WorkPage<PublicWork>(rows.Select(row => row.ToPublic()).ToArray(), total, query.Limit, query.Offset);
    }

    public async Task<WorkPage<AdminWorkSummary>> ListAdmin(WorkListQuery query, CancellationToken ct) {
        var (rows, total) = await List(query, publicOnly: false, ct);
        return new WorkPage<AdminWorkSummary>(rows.Select(row => row.ToSummary()).ToArray(), total, query.Limit, query.Offset);
    }

    private async Task<(WorkRow[] Rows, long Total)> List(WorkListQuery query, bool publicOnly, CancellationToken ct) {
        var sort = query.Sort switch {
            "title" => "title",
            "author" => "author",
            "createdAt" => "created_at",
            "updatedAt" => "updated_at",
            _ => "published_at"
        };
        var direction = query.Descending ? "DESC" : "ASC";
        var where = publicOnly ? $"{PublicFilter} AND {SearchFilter}" : SearchFilter;
        var sql = $"""
            SELECT count(*) FROM works WHERE {where};
            SELECT {SummaryColumns} FROM works WHERE {where}
            ORDER BY {sort} {direction} NULLS LAST, id {direction} LIMIT @Limit OFFSET @Offset;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        await using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            sql, query, transaction, cancellationToken: ct));
        var total = await results.ReadSingleAsync<long>();
        var rows = (await results.ReadAsync<WorkRow>()).ToArray();
        await transaction.CommitAsync(ct);
        return (rows, total);
    }

    public async Task<PublicWork?> GetPublic(Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<WorkRow>(new CommandDefinition(
            $"SELECT {SummaryColumns} FROM works WHERE id = @Id AND {PublicFilter}",
            new { Id = id }, cancellationToken: ct));
        return row?.ToPublic();
    }

    public async Task<AdminWork?> GetAdmin(Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<WorkRow>(new CommandDefinition(
            $"SELECT {DocumentColumns} FROM works WHERE id = @Id", new { Id = id }, cancellationToken: ct));
        return row?.ToAdmin();
    }

    public async Task<AdminWork> Create(WorkInput input, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await Insert(connection, null, input, null, ct);
    }

    public async Task<ErrOr<AdminWork>> Update(Guid id, WorkInput input, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var current = await FindForUpdate(connection, transaction, id, ct);
        if (current is null) { return WorkErrors.NotFound; }
        if (current.Status == "Published") { return WorkErrors.Immutable; }
        var saved = await SaveDraft(connection, transaction, current, input, ct);
        await transaction.CommitAsync(ct);
        return saved;
    }

    public async Task<ErrOrNothing> Delete(Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var status = await connection.QuerySingleOrDefaultAsync<string>(new CommandDefinition(
            "SELECT status FROM works WHERE id = @Id FOR UPDATE", new { Id = id }, transaction,
            cancellationToken: ct));
        if (status is null) { return WorkErrors.NotFound; }
        if (status == "Published") { return WorkErrors.Immutable; }
        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM works WHERE id = @Id", new { Id = id }, transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
        return ErrOrNothing.Nothing;
    }

    public async Task<ErrOr<WorkImportResult>> Import(WorkImportInput input, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        // Serialize concurrent imports even before the import key has a corresponding row.
        await connection.ExecuteAsync(new CommandDefinition(
            "SELECT pg_advisory_xact_lock(hashtextextended(@ImportKey, 5515033))", new { input.ImportKey },
            transaction, cancellationToken: ct));
        var row = await connection.QuerySingleOrDefaultAsync<WorkRow>(new CommandDefinition(
            $"SELECT {DocumentColumns} FROM works WHERE import_key = @ImportKey FOR UPDATE",
            new { input.ImportKey }, transaction, cancellationToken: ct));

        WorkImportResult result;
        if (row is null) {
            result = new WorkImportResult(await Insert(connection, transaction, input.Work, input.ImportKey, ct), true);
        }
        else {
            if (row.Status == "Published") { return WorkErrors.Immutable; }
            var current = row.ToAdmin();
            var document = DraftDocument.FromInput(input.Work, current.Document);
            var unchanged = current.Title == input.Work.Title && current.Author == input.Work.Author &&
                current.Description == input.Work.Description && Serialize(current.Document) == Serialize(document);
            result = unchanged ? new WorkImportResult(current, false) :
                new WorkImportResult(await SaveDraft(connection, transaction, current, input.Work, ct, document), true);
        }
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<ErrOr<AdminWork>> Publish(AdminWork validatedWork, string correlationId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var current = await FindForUpdate(connection, transaction, validatedWork.Id, ct);
        if (current is null) { return WorkErrors.NotFound; }
        if (current.Status == "Published") { return WorkErrors.Immutable; }
        if (current.UpdatedAt != validatedWork.UpdatedAt) { return WorkErrors.Changed; }

        var row = await connection.QuerySingleAsync<WorkRow>(new CommandDefinition($"""
            UPDATE works SET status = 'Published', published_at = statement_timestamp(),
                updated_at = greatest(clock_timestamp(), updated_at + interval '1 microsecond')
            WHERE id = @Id RETURNING {DocumentColumns}
            """, new { current.Id }, transaction, cancellationToken: ct));
        var work = row.ToAdmin();
        await Outbox.Add(connection, transaction, "WorkPublished", work.Id,
            work.Snapshot(work.PublishedAt!.Value), correlationId, ct);
        await transaction.CommitAsync(ct);
        return work;
    }

    public async Task MarkReady(Guid workId, Guid eventId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        if (await Outbox.Accept(connection, transaction, ReadyConsumer, eventId, ct)) {
            await connection.ExecuteAsync(new CommandDefinition("""
                UPDATE works SET content_ready = true,
                    updated_at = greatest(clock_timestamp(), updated_at + interval '1 microsecond')
                WHERE id = @WorkId AND status = 'Published' AND NOT content_ready
                """, new { WorkId = workId }, transaction, cancellationToken: ct));
        }
        await transaction.CommitAsync(ct);
    }

    public async Task<long> CountPublished(CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT count(*) FROM works WHERE status = 'Published'", cancellationToken: ct));
    }

    private static async Task<AdminWork?> FindForUpdate(
        NpgsqlConnection connection, NpgsqlTransaction transaction, Guid id, CancellationToken ct) {
        var row = await connection.QuerySingleOrDefaultAsync<WorkRow>(new CommandDefinition(
            $"SELECT {DocumentColumns} FROM works WHERE id = @Id FOR UPDATE",
            new { Id = id }, transaction, cancellationToken: ct));
        return row?.ToAdmin();
    }

    private static async Task<AdminWork> Insert(NpgsqlConnection connection, NpgsqlTransaction? transaction,
        WorkInput input, string? importKey, CancellationToken ct) {
        var row = await connection.QuerySingleAsync<WorkRow>(new CommandDefinition($"""
            INSERT INTO works (id, import_key, title, author, description, status, draft_document)
            VALUES (@Id, @ImportKey, @Title, @Author, @Description, 'Draft', CAST(@Document AS jsonb))
            RETURNING {DocumentColumns}
            """, new {
            Id = Guid.NewGuid(),
            ImportKey = importKey,
            input.Title,
            input.Author,
            input.Description,
            Document = Serialize(DraftDocument.FromInput(input))
        }, transaction, cancellationToken: ct));
        return row.ToAdmin();
    }

    private static async Task<AdminWork> SaveDraft(NpgsqlConnection connection, NpgsqlTransaction transaction,
        AdminWork current, WorkInput input, CancellationToken ct, DraftDocument? document = null) {
        var row = await connection.QuerySingleAsync<WorkRow>(new CommandDefinition($"""
            UPDATE works SET title = @Title, author = @Author, description = @Description,
                draft_document = CAST(@Document AS jsonb),
                updated_at = greatest(clock_timestamp(), updated_at + interval '1 microsecond')
            WHERE id = @Id RETURNING {DocumentColumns}
            """, new {
            current.Id,
            input.Title,
            input.Author,
            input.Description,
            Document = Serialize(document ?? DraftDocument.FromInput(input, current.Document))
        }, transaction, cancellationToken: ct));
        return row.ToAdmin();
    }

    private static string Serialize(DraftDocument document) => JsonSerializer.Serialize(document, WorkJson.Options);

    private sealed class WorkRow
    {
        public Guid Id { get; init; }
        public string? ImportKey { get; init; }
        public string Title { get; init; } = "";
        public string Author { get; init; } = "";
        public string Description { get; init; } = "";
        public string Status { get; init; } = "";
        public bool ContentReady { get; init; }
        public DateTime? PublishedAt { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime UpdatedAt { get; init; }
        public string? DocumentJson { get; init; }

        public PublicWork ToPublic() => new(Id, Title, Author, Description, PublishedAt!.Value);
        public AdminWorkSummary ToSummary() =>
            new(Id, ImportKey, Title, Author, Description, Status, ContentReady, PublishedAt, CreatedAt, UpdatedAt);
        public AdminWork ToAdmin() => new(Id, ImportKey, Title, Author, Description, Status, ContentReady,
            PublishedAt, CreatedAt, UpdatedAt,
            JsonSerializer.Deserialize<DraftDocument>(DocumentJson!, WorkJson.Options) ??
                throw new InvalidDataException("Missing work document."));
    }
}
