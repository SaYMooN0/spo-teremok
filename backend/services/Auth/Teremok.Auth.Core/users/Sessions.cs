using Teremok.SharedCore.ids;

namespace Teremok.Auth.Core.users;

public sealed record SessionIdentity(UserId UserId, Guid SessionId, int SecurityVersion);

public sealed record NewSession(Guid Id, string TokenHash);

public sealed record RefreshedSession(User User, Guid SessionId, bool UseSuccessor);
