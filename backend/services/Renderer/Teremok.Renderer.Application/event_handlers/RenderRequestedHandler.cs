using System.Text.Json;
using Teremok.SharedCore.messaging;

namespace Teremok.Renderer.Application.event_handlers;

internal sealed class RenderRequestedHandler(RenderWakeup wakeup)
{
    public Task Handle(KafkaEvent message) {
        if (message.Type != "RenderRequested") {
            return Task.CompletedTask;
        }
        var request = message.Payload.Deserialize<Request>(KafkaEvent.Json);
        if (request is null || request.RenderId == Guid.Empty || request.RenderId != message.AggregateId) {
            throw new JsonException("Invalid RenderRequested payload.");
        }
        wakeup.Notify();
        return Task.CompletedTask;
    }

    private sealed record Request(Guid RenderId);
}
