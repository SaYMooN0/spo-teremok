using Dapper;
using Npgsql;
using Teremok.Auth.Core.users;

namespace Teremok.Auth.Database.users;

internal sealed class EmailDeliveryRepository(NpgsqlDataSource dataSource) : IEmailDeliveryRepository
{
    public async Task<PendingEmail?> Claim(CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<EmailRow>(new CommandDefinition("""
            WITH pending AS (
                SELECT id FROM email_tokens
                WHERE used_at IS NULL AND delivered_at IS NULL AND expires_at > statement_timestamp()
                    AND next_delivery_at <= statement_timestamp()
                ORDER BY next_delivery_at, id
                LIMIT 1 FOR UPDATE SKIP LOCKED
            )
            UPDATE email_tokens t SET delivery_attempts = t.delivery_attempts + 1,
                next_delivery_at = statement_timestamp() + interval '60 seconds'
            FROM pending, users u WHERE t.id = pending.id AND t.user_id = u.id
            RETURNING t.id AS TokenId, t.purpose AS Purpose, u.email_normalized AS Recipient,
                t.delivery_attempts AS Attempts
            """, cancellationToken: ct));
        return row is null ? null : new PendingEmail(row.TokenId, Enum.Parse<EmailTokenPurpose>(row.Purpose),
            Email.Create(row.Recipient).AsSuccess(), row.Attempts);
    }

    public async Task MarkSent(PendingEmail delivery, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE email_tokens SET delivered_at = statement_timestamp()
            WHERE id = @TokenId AND delivery_attempts = @Attempts
            """, new { delivery.TokenId, delivery.Attempts }, cancellationToken: ct));
    }

    public async Task ScheduleRetry(PendingEmail delivery, TimeSpan delay, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE email_tokens SET next_delivery_at = statement_timestamp() + @Delay
            WHERE id = @TokenId AND delivery_attempts = @Attempts AND delivered_at IS NULL
            """, new { delivery.TokenId, delivery.Attempts, Delay = delay }, cancellationToken: ct));
    }

    private sealed record EmailRow(Guid TokenId, string Purpose, string Recipient, int Attempts);
}
