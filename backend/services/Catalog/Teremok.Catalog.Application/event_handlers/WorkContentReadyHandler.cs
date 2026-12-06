using System.Text.Json;
using Teremok.Catalog.Core.works;
using Teremok.SharedCore.messaging;
using Teremok.SharedCore.work;

namespace Teremok.Catalog.Application.event_handlers;

internal static class WorkContentReadyHandler
{
    public static async Task Handle(IServiceProvider services, KafkaEvent message, CancellationToken ct) {
        if (message.Type != "WorkContentReady") { return; }
        var result = message.Version == 1 ? message.Payload.Deserialize<WorkContentReady>(WorkJson.Options) : null;
        if (result is null || result.WorkId == Guid.Empty || result.WorkId != message.AggregateId) {
            throw new InvalidDataException("Invalid WorkContentReady event.");
        }
        await services.GetRequiredService<IWorksRepository>().MarkReady(result.WorkId, message.EventId, ct);
    }
}
