using System.Text.Json;

namespace Teremok.SharedCore.messaging;

public sealed record KafkaEvent(Guid EventId, string Type, int Version, Guid AggregateId,
    DateTimeOffset OccurredAt, string CorrelationId, JsonElement Payload)
{
    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web);
}
