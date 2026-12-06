using Dapper;
using Npgsql;
using Teremok.Auth.Core.users;

namespace Teremok.Auth.Database.users;

internal sealed partial class UsersRepository
{
    public async Task IssueEmailToken(Email email, EmailToken token, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition(
            $"SELECT {UserColumns} FROM users u WHERE u.email_normalized = @Email FOR UPDATE",
            new { Email = email.Value }, transaction, cancellationToken: ct));
        if (row is null || (token.Purpose == EmailTokenPurpose.Confirmation && row.EmailConfirmed) ||
            (token.Purpose == EmailTokenPurpose.PasswordReset && row.MustChangePassword)) {
            return;
        }

        // Limit deliveries per account even if requests come from different addresses or server instances.
        var recentlyIssued = await connection.QuerySingleAsync<bool>(new CommandDefinition("""
            SELECT EXISTS (SELECT 1 FROM email_tokens
                WHERE user_id = @UserId AND purpose = @Purpose AND used_at IS NULL
                    AND created_at > statement_timestamp() - interval '60 seconds')
            """, new { UserId = row.Id, Purpose = token.Purpose.ToString() }, transaction, cancellationToken: ct));
        if (recentlyIssued) { return; }

        await InsertEmailToken(connection, transaction, row.Id, token, ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<bool> ConfirmEmail(string tokenHash, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var user = await FindLockedTokenUser(connection, transaction, tokenHash, EmailTokenPurpose.Confirmation, ct);
        if (user is null || user.EmailConfirmed ||
            !await IsEmailTokenActive(connection, transaction, tokenHash, EmailTokenPurpose.Confirmation, ct)) {
            return false;
        }

        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE users SET email_confirmed = true WHERE id = @UserId;
            UPDATE email_tokens SET used_at = statement_timestamp()
            WHERE user_id = @UserId AND purpose = 'Confirmation' AND used_at IS NULL
            """, new { UserId = user.Id.Value }, transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task<User?> FindPasswordResetUser(string tokenHash, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition($"""
            SELECT {UserColumns} FROM users u JOIN email_tokens t ON t.user_id = u.id
            WHERE t.token_hash = @TokenHash AND t.purpose = 'PasswordReset'
                AND t.used_at IS NULL AND t.expires_at > statement_timestamp() AND NOT u.must_change_password
            """, new { TokenHash = tokenHash }, cancellationToken: ct));
        return row?.ToUser();
    }

    public async Task<bool> ResetPassword(string tokenHash, string passwordHash, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var user = await FindLockedTokenUser(connection, transaction, tokenHash, EmailTokenPurpose.PasswordReset, ct);
        if (user is null || user.MustChangePassword ||
            !await IsEmailTokenActive(connection, transaction, tokenHash, EmailTokenPurpose.PasswordReset, ct)) {
            return false;
        }
        await SavePassword(connection, transaction, user.Id.Value, passwordHash, ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private static Task<int> InsertEmailToken(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid userId,
        EmailToken token, CancellationToken ct) =>
        connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO email_tokens (id, user_id, purpose, token_hash, expires_at)
            VALUES (@Id, @UserId, @Purpose, @Hash, statement_timestamp() + @Lifetime)
            """, new { token.Id, UserId = userId, Purpose = token.Purpose.ToString(), token.Hash, token.Lifetime },
            transaction, cancellationToken: ct));

    private static async Task<User?> FindLockedTokenUser(NpgsqlConnection connection, NpgsqlTransaction transaction,
        string tokenHash, EmailTokenPurpose purpose, CancellationToken ct) {
        var userId = await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            SELECT user_id FROM email_tokens WHERE token_hash = @TokenHash AND purpose = @Purpose
                AND used_at IS NULL AND expires_at > statement_timestamp()
            """, new { TokenHash = tokenHash, Purpose = purpose.ToString() }, transaction, cancellationToken: ct));
        return userId is { } id ? await FindLockedUser(connection, transaction, id, ct) : null;
    }

    private static Task<bool> IsEmailTokenActive(NpgsqlConnection connection, NpgsqlTransaction transaction,
        string tokenHash, EmailTokenPurpose purpose, CancellationToken ct) =>
        connection.QuerySingleAsync<bool>(new CommandDefinition("""
            SELECT EXISTS (SELECT 1 FROM email_tokens
                WHERE token_hash = @TokenHash AND purpose = @Purpose
                    AND used_at IS NULL AND expires_at > statement_timestamp())
            """, new { TokenHash = tokenHash, Purpose = purpose.ToString() }, transaction, cancellationToken: ct));
}
