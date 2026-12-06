using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;
using Teremok.Auth.Core.users;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;
using Teremok.SharedDatabase;

namespace Teremok.Auth.Database.users;

internal sealed partial class UsersRepository(NpgsqlDataSource dataSource, ILogger<UsersRepository> logger) : IUsersRepository
{
    private const string UserColumns = """
        u.id AS Id, u.email_normalized AS Email, u.display_name AS DisplayName,
        u.password_hash AS PasswordHash, u.is_admin AS IsAdmin, u.email_confirmed AS EmailConfirmed,
        u.must_change_password AS MustChangePassword, u.security_version AS SecurityVersion
        """;

    public async Task<User?> FindByEmail(Email email, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition(
            $"SELECT {UserColumns} FROM users u WHERE u.email_normalized = @Email",
            new { Email = email.Value }, cancellationToken: ct));
        return row?.ToUser();
    }

    public async Task<User?> FindActiveUser(SessionIdentity identity, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition($"""
            SELECT {UserColumns} FROM users u JOIN refresh_sessions s ON u.id = s.user_id
            WHERE u.id = @UserId AND s.id = @SessionId AND u.security_version = @SecurityVersion
                AND s.revoked_at IS NULL AND s.expires_at > now()
            """, SessionParameters(identity), cancellationToken: ct));
        return row?.ToUser();
    }

    public async Task<ErrOrNothing> Register(User user, EmailToken token, string correlationId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        if (!await InsertUser(connection, transaction, user, ct)) {
            return new Err("auth.email_already_used", ErrCategory.Conflict, "email");
        }
        await InsertEmailToken(connection, transaction, user.Id.Value, token, ct);
        await Outbox.Add(connection, transaction, "UserCreated", user.Id.Value,
            new { userId = user.Id.Value, displayName = user.DisplayName }, correlationId, ct);
        await transaction.CommitAsync(ct);
        logger.LogInformation("[{LogKind}] User registered {UserId}, request {RequestId}",
            "business", user.Id.Value, correlationId);
        return ErrOrNothing.Nothing;
    }

    public async Task Bootstrap(User user, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        if (await InsertUser(connection, transaction, user, ct)) {
            await Outbox.Add(connection, transaction, "UserCreated", user.Id.Value,
                new { userId = user.Id.Value, displayName = user.DisplayName }, $"bootstrap-{user.Id.Value:N}", ct);
        }
        await transaction.CommitAsync(ct);
    }

    public async Task<User?> UpdateDisplayName(
        SessionIdentity identity, string displayName, string correlationId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var user = await FindLockedUser(connection, transaction, identity.UserId.Value, ct);
        if (user is null || user.MustChangePassword || !user.EmailConfirmed ||
            !await IsActive(connection, transaction, user, identity, ct)) {
            return null;
        }
        if (user.DisplayName != displayName) {
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE users SET display_name = @DisplayName WHERE id = @UserId",
                new { DisplayName = displayName, UserId = user.Id.Value }, transaction, cancellationToken: ct));
            await Outbox.Add(connection, transaction, "UserDisplayNameChanged", user.Id.Value,
                new { userId = user.Id.Value, displayName }, correlationId, ct);
        }
        await transaction.CommitAsync(ct);
        return user with { DisplayName = displayName };
    }

    public async Task<long> CountUsers(CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleAsync<long>(
            new CommandDefinition("SELECT count(*) FROM users", cancellationToken: ct));
    }

    private static async Task<bool> InsertUser(
        NpgsqlConnection connection, NpgsqlTransaction transaction, User user, CancellationToken ct) =>
        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO users(id, email_normalized, display_name, password_hash, is_admin,
                              email_confirmed, must_change_password)
            VALUES (@Id, @Email, @DisplayName, @PasswordHash, @IsAdmin, @EmailConfirmed, @MustChangePassword)
            ON CONFLICT (email_normalized) DO NOTHING
            """, new {
            Id = user.Id.Value,
            Email = user.Email.Value,
            user.DisplayName,
            user.PasswordHash,
            user.IsAdmin,
            user.EmailConfirmed,
            user.MustChangePassword
        }, transaction, cancellationToken: ct)) == 1;

    private static async Task<User?> FindLockedUser(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid userId, CancellationToken ct) {
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition(
            $"SELECT {UserColumns} FROM users u WHERE u.id = @UserId FOR UPDATE",
            new { UserId = userId }, transaction, cancellationToken: ct));
        return row?.ToUser();
    }

    private static object SessionParameters(SessionIdentity identity) => new {
        UserId = identity.UserId.Value,
        identity.SessionId,
        identity.SecurityVersion
    };

    private sealed record UserRow(Guid Id, string Email, string DisplayName, string PasswordHash,
        bool IsAdmin, bool EmailConfirmed, bool MustChangePassword, int SecurityVersion)
    {
        public User ToUser() => new(UserId.Create(Id).AsSuccess(),
            Core.users.Email.Create(Email).AsSuccess(), DisplayName, PasswordHash,
            IsAdmin, EmailConfirmed, MustChangePassword, SecurityVersion);
    }
}
