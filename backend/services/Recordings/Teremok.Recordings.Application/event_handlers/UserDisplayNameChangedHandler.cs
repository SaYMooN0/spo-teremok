using System.Text.Json;
using Teremok.Recordings.Core;
using Teremok.SharedCore.messaging;

namespace Teremok.Recordings.Application.event_handlers;

internal sealed class UserDisplayNameChangedHandler(IRecordingsRepository repository)
{
    public Task Handle(KafkaEvent message, CancellationToken ct) {
        var change = message.Payload.Deserialize<DisplayNameChanged>(KafkaEvent.Json);
        if (change is null || change.UserId == Guid.Empty || change.UserId != message.AggregateId ||
            string.IsNullOrWhiteSpace(change.DisplayName)) {
            throw new JsonException("Invalid UserDisplayNameChanged payload.");
        }

        return repository.UpdateDisplayName(change, message.EventId, message.OccurredAt, ct);
    }
}
