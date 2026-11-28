using Dapper;
using Npgsql;
using Teremok.Auth.Core.users;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;
using Teremok.SharedCore.messaging;

namespace Teremok.Auth.Database.users;

internal sealed class UsersRepository(NpgsqlDataSource dataSource) : IUsersRepository
{
    public async Task<User?> FindById(UserId id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        const string sql = """
            SELECT id AS Id, email_normalized AS Email, display_name AS DisplayName,
                password_hash AS PasswordHash, is_admin AS IsAdmin, email_confirmed AS EmailConfirmed,
                must_change_password AS MustChangePassword FROM users WHERE id = @Id
            """;
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition(sql, new { Id = id.Value }, cancellationToken: ct));
        return row is null ? null : new User(UserId.Create(row.Id).AsSuccess(), Email.Create(row.Email).AsSuccess(),
            row.DisplayName, row.PasswordHash, row.IsAdmin, row.EmailConfirmed, row.MustChangePassword);
    }

    public async Task<ErrOrNothing> RegisterWithOutbox(User user, OutboxMessage message, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        try {
            const string sql = """
                INSERT INTO users(id,email_normalized,display_name,password_hash,is_admin,email_confirmed,must_change_password)
                VALUES (@Id,@Email,@DisplayName,@PasswordHash,@IsAdmin,@EmailConfirmed,@MustChangePassword);
                INSERT INTO outbox(id,type,version,aggregate_id,payload,occurred_at,correlation_id)
                VALUES (@EventId,@Type,@Version,@AggregateId,CAST(@PayloadJson AS jsonb),@OccurredAt,@CorrelationId);
                """;
            await connection.ExecuteAsync(new CommandDefinition(sql, new {
                Id = user.Id.Value, Email = user.Email.Value, user.DisplayName, user.PasswordHash,
                user.IsAdmin, user.EmailConfirmed, user.MustChangePassword,
                message.EventId, message.Type, message.Version, message.AggregateId,
                message.PayloadJson, message.OccurredAt, message.CorrelationId
            }, transaction, cancellationToken: ct));
            await transaction.CommitAsync(ct);
            return ErrOrNothing.Nothing;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation &&
            exception.ConstraintName == "users_email_normalized_key") {
            return new Err("auth.email_already_used", ErrCategory.Conflict, "email");
        }
    }

    private sealed record UserRow(Guid Id, string Email, string DisplayName, string PasswordHash,
        bool IsAdmin, bool EmailConfirmed, bool MustChangePassword);
}
