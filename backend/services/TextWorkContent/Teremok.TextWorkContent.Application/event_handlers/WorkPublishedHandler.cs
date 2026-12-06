using System.Text.Json;
using Teremok.SharedCore.audio;
using Teremok.SharedCore.messaging;
using Teremok.SharedCore.work;
using Teremok.TextWorkContent.Core.works;

namespace Teremok.TextWorkContent.Application.event_handlers;

internal static class WorkPublishedHandler
{
    public static async Task Handle(IServiceProvider services, KafkaEvent message, CancellationToken ct) {
        if (message.Type != "WorkPublished") { return; }
        var content = message.Version == 1 ? message.Payload.Deserialize<PublishedContent>(WorkJson.Options) : null;
        if (content is null || content.WorkId == Guid.Empty || content.WorkId != message.AggregateId ||
            !ValidSnapshot(content)) {
            throw new InvalidDataException("Invalid WorkPublished event.");
        }
        await services.GetRequiredService<IContentRepository>()
            .Save(content, message.EventId, message.CorrelationId, ct);
    }

    private static bool ValidSnapshot(PublishedContent content) {
        if (string.IsNullOrWhiteSpace(content.Title) || content.PublishedAt == default ||
            content.Roles is not { Length: > 0 } || content.Segments is not { Length: > 0 }) {
            return false;
        }
        var roleIds = new HashSet<Guid>();
        var segmentIds = new HashSet<Guid>();
        var fragmentIds = new HashSet<Guid>();
        var usedRoleIds = new HashSet<Guid>();
        foreach (var role in content.Roles) {
            if (role is null || role.Id == Guid.Empty || !roleIds.Add(role.Id) || string.IsNullOrWhiteSpace(role.Name)) {
                return false;
            }
        }
        foreach (var segment in content.Segments) {
            if (segment is null || segment.Id == Guid.Empty || !segmentIds.Add(segment.Id) ||
                string.IsNullOrWhiteSpace(segment.Title) || segment.Fragments is not { Length: > 0 }) {
                return false;
            }
            foreach (var fragment in segment.Fragments) {
                if (fragment is null || fragment.Id == Guid.Empty || !fragmentIds.Add(fragment.Id) ||
                    !roleIds.Contains(fragment.RoleId) || string.IsNullOrWhiteSpace(fragment.Text) ||
                    fragment.WordCount != WorkWords.Count(fragment.Text) ||
                    RecordingDuration.ForWordCount(fragment.WordCount).IsErr(out _)) {
                    return false;
                }
                usedRoleIds.Add(fragment.RoleId);
            }
        }
        return usedRoleIds.SetEquals(roleIds);
    }
}
