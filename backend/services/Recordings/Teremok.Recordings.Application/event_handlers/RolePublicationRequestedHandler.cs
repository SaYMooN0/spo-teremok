namespace Teremok.Recordings.Application.event_handlers;

internal sealed class RolePublicationRequestedHandler
{
    // TODO: validate wire DTO and call a concrete Core repository port.
    // Inbox + local changes (+ any outgoing outbox) in one transaction; ack after commit.
}
