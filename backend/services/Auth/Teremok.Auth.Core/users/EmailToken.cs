namespace Teremok.Auth.Core.users;

public enum EmailTokenPurpose { Confirmation, PasswordReset }

public sealed record EmailToken(Guid Id, EmailTokenPurpose Purpose, string Hash)
{
    public TimeSpan Lifetime => Purpose == EmailTokenPurpose.Confirmation
        ? TimeSpan.FromHours(24)
        : TimeSpan.FromMinutes(30);
}

public sealed record PendingEmail(Guid TokenId, EmailTokenPurpose Purpose, Email Recipient, int Attempts);

public interface IEmailDeliveryRepository
{
    Task<PendingEmail?> Claim(CancellationToken ct);
    Task MarkSent(PendingEmail delivery, CancellationToken ct);
    Task ScheduleRetry(PendingEmail delivery, TimeSpan delay, CancellationToken ct);
}
