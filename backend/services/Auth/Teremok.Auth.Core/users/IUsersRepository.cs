using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;
using Teremok.SharedCore.messaging;

namespace Teremok.Auth.Core.users;

public interface IUsersRepository
{
    Task<User?> FindById(UserId id, CancellationToken ct);
    Task<ErrOrNothing> RegisterWithOutbox(User user, OutboxMessage message, CancellationToken ct);
}
