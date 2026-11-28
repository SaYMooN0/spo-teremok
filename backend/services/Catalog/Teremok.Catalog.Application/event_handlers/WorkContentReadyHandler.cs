namespace Teremok.Catalog.Application.event_handlers;

internal sealed class WorkContentReadyHandler
{
    // TODO: validate wire DTO and call a concrete Core repository port.
    // Inbox + local changes (+ any outgoing outbox) in one transaction; ack after commit.
}
