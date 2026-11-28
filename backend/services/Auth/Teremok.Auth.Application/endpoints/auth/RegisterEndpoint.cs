using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;
using Teremok.SharedCore.messaging;

namespace Teremok.Auth.Application.endpoints.auth;

public static class RegisterEndpoint
{
    public static void MapRegister(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/register", Handle).AllowAnonymous()
            .WithValidatedRequest<Request, Input>().WithName("Auth.Register");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users,
        IPasswordHasher<User> passwordHasher, CancellationToken ct) {
        var input = http.Validated<Input>();
        var user = new User(UserId.New(), input.Email, input.DisplayName, string.Empty, false, false, false);
        user = user with { PasswordHash = passwordHasher.HashPassword(user, input.Password) };
        var message = new OutboxMessage(Guid.NewGuid(), "UserCreated", 1, user.Id.Value,
            DateTimeOffset.UtcNow, http.TraceIdentifier,
            JsonSerializer.Serialize(new { userId = user.Id.Value, displayName = user.DisplayName }));
        var saved = await users.RegisterWithOutbox(user, message, ct);
        if (saved.Error is { } err) { return err.ToHttpResult(http); }
        // Example transaction only. TODO: persist email-confirmation token and mail delivery intent.
        // Do not treat this scaffold as completed registration or expose password/token data.
        return Results.Accepted(value: new Response(user.Id.Value));
    }

    public sealed record Request(string? Email, string? Password, string? DisplayName) : IValidatedRequest<Input>
    {
        public ErrOr<Input> Validate() {
            var email = Teremok.Auth.Core.users.Email.Create(Email);
            Err? errors = email.IsErr(out var emailErr) ? emailErr : null;
            void Add(Err err) { errors = errors is null ? err : errors.WithNext(err); }
            if (Password is null || Password.Length is < 12 or > 128) {
                Add(new Err("validation.length", ErrCategory.Validation, "password",
                    new Dictionary<string, object?> { ["min"] = 12, ["max"] = 128 }));
            }
            var displayName = DisplayName?.Trim();
            if (displayName is null || displayName.Length is < 2 or > 60) {
                Add(new Err("validation.length", ErrCategory.Validation, "displayName",
                    new Dictionary<string, object?> { ["min"] = 2, ["max"] = 60 }));
            }
            if (errors is not null) { return errors; }
            return new Input(email.AsSuccess(), Password!, displayName!);
        }
    }

    public sealed record Input(Email Email, string Password, string DisplayName);
    public sealed record Response(Guid UserId);
}
