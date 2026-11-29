using Microsoft.AspNetCore.Identity;
using Teremok.Auth.Core.users;
using Teremok.SharedCore.ids;

namespace Teremok.Auth.Application.security;

internal static class BootstrapAdmin
{
    public static async Task Start(WebApplication app) {
        var rawEmail = app.Configuration["BOOTSTRAP_ADMIN_EMAIL"];
        var rawPassword = app.Configuration["BOOTSTRAP_ADMIN_PASSWORD"];
        if (string.IsNullOrWhiteSpace(rawEmail) && string.IsNullOrEmpty(rawPassword)) { return; }
        var email = Email.Create(rawEmail);
        if (!email.IsSuccess(out var parsedEmail) || rawPassword is null ||
            !AuthRequests.Password(rawPassword, "password").IsSuccess(out var password)) {
            throw new InvalidOperationException("Configure BOOTSTRAP_ADMIN_EMAIL and a 12–128 character BOOTSTRAP_ADMIN_PASSWORD.");
        }

        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<IUsersRepository>();
        if (await users.FindByEmail(parsedEmail, app.Lifetime.ApplicationStopping) is not null) { return; }

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var user = new User(UserId.New(), parsedEmail, "Администратор", string.Empty,
            IsAdmin: true, EmailConfirmed: true, MustChangePassword: true);
        user = user with { PasswordHash = hasher.HashPassword(user, password) };
        await users.Bootstrap(user, app.Lifetime.ApplicationStopping);
    }
}
