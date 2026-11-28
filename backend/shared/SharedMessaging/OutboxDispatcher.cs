namespace Teremok.SharedMessaging;

internal sealed class OutboxDispatcher
{
    // TODO: hosted dispatcher -> IOutboxRepository -> confirmed Kafka produce -> mark published.
    // Single active dispatcher per service; preserve order per aggregate through retries.
    // A crash after broker ack may duplicate delivery: consumers need transactional inbox.
}
