using System.Text.Json;
using Teremok.Recordings.Core;
using Teremok.SharedCore.messaging;

namespace Teremok.Recordings.Application.event_handlers;

internal sealed class RolePublicationRequestedHandler(IRecordingsRepository repository)
{
    public Task Handle(KafkaEvent message, CancellationToken ct) {
        var publication = message.Payload.Deserialize<RolePublication>(KafkaEvent.Json);
        if (publication is null || publication.PublicationId == Guid.Empty ||
            publication.PublicationId != message.AggregateId || publication.OwnerId == Guid.Empty ||
            publication.WorkId == Guid.Empty || publication.RoleId == Guid.Empty ||
            string.IsNullOrWhiteSpace(publication.DisplayName) || publication.Items is not { Length: > 0 } ||
            publication.Items.Any(item => item is null || item.FragmentId == Guid.Empty ||
                item.DurationMs <= 0 || string.IsNullOrWhiteSpace(item.ObjectKey) || !RecordingFormats.IsSupported(item.Format)) ||
            publication.Items.Select(item => item.FragmentId).Distinct().Count() != publication.Items.Length) {
            throw new JsonException("Invalid RolePublicationRequested payload.");
        }

        return repository.PublishRole(publication, message.EventId, message.CorrelationId, ct);
    }
}
