using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.Auth.Core.users;

public interface IUsersRepository
{
    Task<User?> FindByEmail(Email email, CancellationToken ct);
    Task<User?> FindActiveUser(SessionIdentity identity, CancellationToken ct);
    Task<ErrOrNothing> Register(User user, EmailToken token, string correlationId, CancellationToken ct);
    Task Bootstrap(User user, CancellationToken ct);
    Task<User?> StartSession(User verified, NewSession session, CancellationToken ct);
    Task<RefreshedSession?> Refresh(string tokenHash, string successorHash, string requestId, CancellationToken ct);
    Task Logout(SessionIdentity identity, string tokenHash, CancellationToken ct);
    Task<User?> UpdateDisplayName(SessionIdentity identity, string displayName, string correlationId, CancellationToken ct);
    Task<User?> ChangePassword(SessionIdentity identity, string passwordHash, NewSession replacement, CancellationToken ct);
    Task IssueEmailToken(Email email, EmailToken token, CancellationToken ct);
    Task<bool> ConfirmEmail(string tokenHash, CancellationToken ct);
    Task<User?> FindPasswordResetUser(string tokenHash, CancellationToken ct);
    Task<bool> ResetPassword(string tokenHash, string passwordHash, CancellationToken ct);
    Task<long> CountUsers(CancellationToken ct);
}
