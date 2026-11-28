using Teremok.SharedCore.ids;

namespace Teremok.Auth.Core.users;

public sealed record User(UserId Id, Email Email, string DisplayName, string PasswordHash,
    bool IsAdmin, bool EmailConfirmed, bool MustChangePassword);
