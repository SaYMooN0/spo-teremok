using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;
using Teremok.Auth.Core.users;

namespace Teremok.Auth.Database.users;

internal sealed partial class UsersRepository
{
    public async Task<User?> StartSession(User verified, NewSession session, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var user = await FindLockedUser(connection, transaction, verified.Id.Value, ct);
        if (user is null || user.SecurityVersion != verified.SecurityVersion) { return null; }

        await InsertSession(connection, transaction, user.Id.Value, session, ct);
        await transaction.CommitAsync(ct);
        return user;
    }

    public async Task<RefreshedSession?> Refresh(string tokenHash, string successorHash, string requestId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var identity = await connection.QuerySingleOrDefaultAsync<RefreshIdentity>(new CommandDefinition("""
            SELECT id AS SessionId, user_id AS UserId FROM refresh_sessions
            WHERE (token_hash = @TokenHash OR previous_token_hash = @TokenHash)
                AND revoked_at IS NULL AND expires_at > statement_timestamp()
            """, new { TokenHash = tokenHash }, transaction, cancellationToken: ct));
        if (identity is null) { return null; }

        // All writers lock the user first. Re-read the session after any concurrent rotation or revocation.
        var user = await FindLockedUser(connection, transaction, identity.UserId, ct);
        if (user is null) {
            var active = await connection.QuerySingleAsync<bool>(new CommandDefinition("""
                SELECT EXISTS (SELECT 1 FROM refresh_sessions WHERE id = @SessionId AND user_id = @UserId
                    AND revoked_at IS NULL AND expires_at > statement_timestamp())
                """, identity, transaction, cancellationToken: ct));
            if (active) {
                logger.LogError("[{LogKind}] Active refresh session references a missing user {UserId}, request {RequestId}",
                    "error", identity.UserId, requestId);
            }
            return null;
        }
        var rotation = await connection.QuerySingleOrDefaultAsync<RefreshState>(new CommandDefinition("""
            SELECT token_hash AS CurrentHash, previous_token_hash AS PreviousHash,
                COALESCE(previous_valid_until > statement_timestamp(), false) AS InGrace
            FROM refresh_sessions
            WHERE id = @SessionId AND revoked_at IS NULL AND expires_at > statement_timestamp()
            """, new { identity.SessionId }, transaction, cancellationToken: ct));
        if (rotation is null) { return null; }

        if (rotation.InGrace) {
            if (rotation.CurrentHash == tokenHash) {
                return new RefreshedSession(user, identity.SessionId, UseSuccessor: false);
            }
            if (rotation.PreviousHash == tokenHash && rotation.CurrentHash == successorHash) {
                return new RefreshedSession(user, identity.SessionId, UseSuccessor: true);
            }
            return null;
        }
        if (rotation.CurrentHash != tokenHash) { return null; }

        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE refresh_sessions SET previous_token_hash = token_hash, token_hash = @SuccessorHash,
                previous_valid_until = statement_timestamp() + interval '30 seconds',
                expires_at = statement_timestamp() + interval '30 days'
            WHERE id = @SessionId
            """, new { identity.SessionId, SuccessorHash = successorHash }, transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
        return new RefreshedSession(user, identity.SessionId, UseSuccessor: true);
    }

    public async Task Logout(SessionIdentity identity, string tokenHash, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var user = await FindLockedUser(connection, transaction, identity.UserId.Value, ct);
        if (user is null || user.SecurityVersion != identity.SecurityVersion) { return; }
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE refresh_sessions SET revoked_at = statement_timestamp()
            WHERE id = @SessionId AND user_id = @UserId AND revoked_at IS NULL
                AND (token_hash = @TokenHash OR previous_token_hash = @TokenHash)
            """, new {
            identity.SessionId,
            UserId = user.Id.Value,
            TokenHash = tokenHash
        }, transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
    }

    public async Task<User?> ChangePassword(SessionIdentity identity, string passwordHash,
        NewSession replacement, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var user = await FindLockedUser(connection, transaction, identity.UserId.Value, ct);
        if (user is null || !await IsActive(connection, transaction, user, identity, ct)) { return null; }

        await SavePassword(connection, transaction, user.Id.Value, passwordHash, ct);
        await InsertSession(connection, transaction, user.Id.Value, replacement, ct);
        await transaction.CommitAsync(ct);
        return user with {
            PasswordHash = passwordHash,
            MustChangePassword = false,
            SecurityVersion = user.SecurityVersion + 1
        };
    }

    private static Task<int> InsertSession(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid userId,
        NewSession session, CancellationToken ct) =>
        connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO refresh_sessions (id, user_id, token_hash, expires_at)
            VALUES (@Id, @UserId, @TokenHash, statement_timestamp() + interval '30 days')
            """, new { session.Id, UserId = userId, session.TokenHash }, transaction, cancellationToken: ct));

    private static async Task<bool> IsActive(NpgsqlConnection connection, NpgsqlTransaction transaction,
        User user, SessionIdentity identity, CancellationToken ct) =>
        user.SecurityVersion == identity.SecurityVersion &&
        await connection.QuerySingleAsync<bool>(new CommandDefinition("""
            SELECT EXISTS (SELECT 1 FROM refresh_sessions WHERE id = @SessionId AND user_id = @UserId
                AND revoked_at IS NULL AND expires_at > statement_timestamp())
            """, SessionParameters(identity), transaction, cancellationToken: ct));

    private static Task<int> SavePassword(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid userId, string passwordHash, CancellationToken ct) =>
        connection.ExecuteAsync(new CommandDefinition("""
            UPDATE users SET password_hash = @PasswordHash, must_change_password = false,
                security_version = security_version + 1 WHERE id = @UserId;
            UPDATE refresh_sessions SET revoked_at = statement_timestamp() WHERE user_id = @UserId AND revoked_at IS NULL;
            UPDATE email_tokens SET used_at = statement_timestamp()
            WHERE user_id = @UserId AND purpose = 'PasswordReset' AND used_at IS NULL
            """, new { UserId = userId, PasswordHash = passwordHash }, transaction, cancellationToken: ct));

    private sealed record RefreshIdentity(Guid SessionId, Guid UserId);
    private sealed record RefreshState(string CurrentHash, string? PreviousHash, bool InGrace);
}
