using Microsoft.Extensions.DependencyInjection;
using Teremok.DraftRecordings.Core;
using Teremok.SharedCore.messaging;

namespace Teremok.DraftRecordings.Application.event_handlers;

internal static class RolePublishedHandler
{
    public static Task Handle(IServiceProvider services, KafkaEvent message, CancellationToken ct) {
        if (message.Type != "RolePublished") { return Task.CompletedTask; }
        if (message.Version != 1 || message.EventId == Guid.Empty ||
            !message.Payload.TryGetProperty("publicationId", out var value) ||
            !value.TryGetGuid(out var publicationId) || publicationId == Guid.Empty || publicationId != message.AggregateId) {
            throw new InvalidDataException("Invalid RolePublished event.");
        }

        return services.GetRequiredService<IDraftsRepository>().CompletePublication(message.EventId, publicationId, ct);
    }
}
