using System.Net.Mail;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Core.users;

public sealed record Email
{
    public string Value { get; }
    private Email(string value) { Value = value; }

    public static ErrOr<Email> Create(string? raw, string field = "email") {
        if (string.IsNullOrWhiteSpace(raw)) { return new Err("validation.required", ErrCategory.Validation, field); }
        var value = raw.Trim();
        if (value.Length > 254 || !MailAddress.TryCreate(value, out var address) ||
            !string.Equals(address.Address, value, StringComparison.Ordinal) ||
            !address.Host.Contains('.') || value.Any(char.IsWhiteSpace)) {
            return new Err("validation.email", ErrCategory.Validation, field);
        }
        // Product policy: email-based identity is case insensitive.
        return new Email(value.ToLowerInvariant());
    }

    public override string ToString() => Value;
}
