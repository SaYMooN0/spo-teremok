using System.Net;
using System.Net.Mail;
using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedCore.operations;

namespace Teremok.Auth.Application.mail;

internal sealed class SmtpDelivery(SmtpSettings settings, AuthTokens tokens, IEmailDeliveryRepository repository,
    ILogger<SmtpDelivery> logger) : BackgroundService
{
    private readonly OutageState _smtp = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        var queue = new OutageState();
        while (!stoppingToken.IsCancellationRequested) {
            try {
                var delivery = await repository.Claim(stoppingToken);
                if (delivery is not null) { await Deliver(delivery, stoppingToken); }
                if (queue.Recovered()) {
                    logger.LogInformation("[{LogKind}] Email delivery queue recovered", "infrastructure");
                }
                if (delivery is null) {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                break;
            }
            catch (Exception exception) {
                if (queue.Failed()) {
                    logger.LogWarning("[{LogKind}] Email delivery queue operation failed ({ErrorType})",
                        "infrastructure", exception.GetType().Name);
                }
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task Deliver(PendingEmail delivery, CancellationToken stoppingToken) {
        var isConfirmation = delivery.Purpose == EmailTokenPurpose.Confirmation;
        var token = tokens.EmailTokenValue(delivery.TokenId, delivery.Purpose);
        var path = isConfirmation ? "/confirm-email" : "/reset-password";
        var link = new Uri(settings.Origin, $"{path}?token={Uri.EscapeDataString(token)}");
        var title = isConfirmation ? "Подтверждение почты" : "Сброс пароля";
        var validity = isConfirmation ? "24 часа" : "30 минут";
        using var message = new MailMessage(settings.From, new MailAddress(delivery.Recipient.Value)) {
            Subject = $"Теремок — {title}",
            Body = $"{title} в Теремке\n\n{link}\n\nСсылка действует {validity}. Если вы не отправляли запрос, проигнорируйте это письмо."
        };
        using var client = new SmtpClient(settings.Host, settings.Port) { EnableSsl = settings.EnableSsl };
        if (settings.Credentials is not null) { client.Credentials = settings.Credentials; }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try {
            await client.SendMailAsync(message, timeout.Token);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested) {
            var delay = TimeSpan.FromSeconds(Math.Min(1800, 15 * Math.Pow(2, Math.Min(delivery.Attempts, 7))));
            if (_smtp.Failed()) {
                logger.LogWarning("[{LogKind}] SMTP delivery failed on attempt {Attempt} ({ErrorType})",
                    "infrastructure", delivery.Attempts, exception.GetType().Name);
            }
            await repository.ScheduleRetry(delivery, delay, stoppingToken);
            return;
        }
        if (_smtp.Recovered()) {
            logger.LogInformation("[{LogKind}] SMTP delivery recovered", "infrastructure");
        }
        await repository.MarkSent(delivery, stoppingToken);
    }
}

internal sealed record SmtpSettings(string Host, int Port, MailAddress From, Uri Origin, bool EnableSsl, NetworkCredential? Credentials)
{
    public static SmtpSettings Read(IConfiguration config) {
        var host = config["Smtp:Host"];
        var port = config.GetValue("Smtp:Port", 25);
        if (string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535 ||
            !MailAddress.TryCreate(config["Smtp:From"], out var from)) {
            throw new InvalidOperationException("Configure Smtp:Host, Smtp:Port and Smtp:From.");
        }

        if (!Uri.TryCreate(config["PUBLIC_ORIGIN"], UriKind.Absolute, out var origin) ||
            origin.Scheme is not ("http" or "https") || origin.AbsolutePath != "/" ||
            origin.UserInfo.Length > 0 || origin.Query.Length > 0 || origin.Fragment.Length > 0) {
            throw new InvalidOperationException("Configure PUBLIC_ORIGIN as the public HTTP(S) origin.");
        }

        var username = config["Smtp:Username"];
        var password = config["Smtp:Password"];
        if (string.IsNullOrEmpty(username) != string.IsNullOrEmpty(password)) {
            throw new InvalidOperationException("Configure Smtp:Username and Smtp:Password together.");
        }

        var credentials = string.IsNullOrEmpty(username) ? null : new NetworkCredential(username, password);
        return new SmtpSettings(host, port, from, origin, config.GetValue("Smtp:EnableSsl", false), credentials);
    }
}
