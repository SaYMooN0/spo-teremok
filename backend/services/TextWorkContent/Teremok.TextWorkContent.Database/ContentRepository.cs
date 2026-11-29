using Dapper;
using Npgsql;
using Teremok.SharedCore.work;
using Teremok.SharedDatabase;
using Teremok.TextWorkContent.Core.works;

namespace Teremok.TextWorkContent.Database;

internal sealed class ContentRepository(NpgsqlDataSource dataSource) : IContentRepository
{
    private const string PublishedConsumer = "text-work-content-work-published";

    public async Task<PublishedContent?> GetWork(Guid workId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var result = await connection.QueryMultipleAsync(new CommandDefinition("""
            SELECT title, published_at AS PublishedAt FROM works WHERE id = @WorkId;
            SELECT id, name FROM roles WHERE work_id = @WorkId ORDER BY position;
            SELECT id, title FROM segments WHERE work_id = @WorkId ORDER BY position;
            SELECT f.id, f.role_id AS RoleId, f.segment_id AS SegmentId, f.text, f.word_count AS WordCount
            FROM fragments f JOIN segments s ON s.id = f.segment_id
            WHERE s.work_id = @WorkId ORDER BY s.position, f.position;
            """, new { WorkId = workId }, cancellationToken: ct));

        var work = await result.ReadSingleOrDefaultAsync<PublishedRow>();
        if (work is null) { return null; }
        var roles = (await result.ReadAsync<ContentRole>()).ToArray();
        var segmentRows = (await result.ReadAsync<SegmentRow>()).ToArray();
        var fragmentRows = await result.ReadAsync<FragmentRow>();
        var bySegment = fragmentRows.ToLookup(fragment => fragment.SegmentId);
        var segments = segmentRows.Select(segment => new ContentSegment(segment.Id, segment.Title,
            bySegment[segment.Id].Select(fragment => new ContentFragment(fragment.Id, fragment.RoleId,
                fragment.Text, fragment.WordCount)).ToArray())).ToArray();
        return new PublishedContent(workId, work.Title, work.PublishedAt, roles, segments);
    }

    public async Task<RoleDetails?> GetRole(Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var result = await connection.QueryMultipleAsync(new CommandDefinition("""
            SELECT work_id AS WorkId, name FROM roles WHERE id = @Id;
            SELECT f.id FROM fragments f JOIN segments s ON s.id = f.segment_id
            WHERE f.role_id = @Id ORDER BY s.position, f.position;
            """, new { Id = id }, cancellationToken: ct));
        var role = await result.ReadSingleOrDefaultAsync<RoleRow>();
        return role is null ? null : new RoleDetails(id, role.WorkId, role.Name,
            (await result.ReadAsync<Guid>()).ToArray());
    }

    public async Task<FragmentDetails?> GetFragment(Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<FragmentDetails>(new CommandDefinition("""
            SELECT f.id, s.work_id AS WorkId, f.segment_id AS SegmentId, f.role_id AS RoleId, f.text,
                f.word_count AS WordCount
            FROM fragments f JOIN segments s ON s.id = f.segment_id
            WHERE f.id = @Id
            """, new { Id = id }, cancellationToken: ct));
    }

    public async Task<long> CountWorks(CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT count(*) FROM works", cancellationToken: ct));
    }

    public async Task Save(PublishedContent content, Guid eventId, string correlationId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        if (!await Outbox.Accept(connection, transaction, PublishedConsumer, eventId, ct)) {
            await transaction.CommitAsync(ct);
            return;
        }

        var added = await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO works(id, title, published_at)
            VALUES (@WorkId, @Title, @PublishedAt) ON CONFLICT (id) DO NOTHING
            """, new { content.WorkId, content.Title, PublishedAt = content.PublishedAt.ToUniversalTime() },
            transaction, cancellationToken: ct));
        if (added == 1) {
            await connection.ExecuteAsync(new CommandDefinition("""
                INSERT INTO roles(id, work_id, name, position)
                VALUES (@Id, @WorkId, @Name, @Position)
                """, content.Roles.Select((role, position) => new { role.Id, content.WorkId, role.Name, Position = position }),
                transaction, cancellationToken: ct));
            await connection.ExecuteAsync(new CommandDefinition("""
                INSERT INTO segments(id, work_id, title, position)
                VALUES (@Id, @WorkId, @Title, @Position)
                """, content.Segments.Select((segment, position) => new {
                segment.Id,
                content.WorkId,
                segment.Title,
                Position = position
            }), transaction, cancellationToken: ct));
            await connection.ExecuteAsync(new CommandDefinition("""
                INSERT INTO fragments(id, segment_id, role_id, text, position, word_count)
                VALUES (@Id, @SegmentId, @RoleId, @Text, @Position, @WordCount)
                """, content.Segments.SelectMany(segment => segment.Fragments.Select((fragment, position) => new {
                fragment.Id,
                SegmentId = segment.Id,
                fragment.RoleId,
                fragment.Text,
                Position = position,
                fragment.WordCount
            })), transaction, cancellationToken: ct));

            await Outbox.Add(connection, transaction, "WorkContentReady", content.WorkId,
                new WorkContentReady(content.WorkId), correlationId, ct);
        }

        await transaction.CommitAsync(ct);
    }

    private sealed record RoleRow(Guid WorkId, string Name);
    private sealed record PublishedRow(string Title, DateTime PublishedAt);
    private sealed record SegmentRow(Guid Id, string Title);
    private sealed record FragmentRow(Guid Id, Guid RoleId, Guid SegmentId, string Text, int WordCount);
}
