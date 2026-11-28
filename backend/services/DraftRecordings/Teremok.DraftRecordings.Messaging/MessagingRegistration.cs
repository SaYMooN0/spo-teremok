namespace Teremok.DraftRecordings.Messaging;

public static class MessagingRegistration
{
    // TODO: internal transport adapters. ALL Kafka sends must come from a committed outbox.
    // Consumers commit inbox + domain changes together before acknowledging the offset.
}
