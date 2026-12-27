using TicketService.Domain.Common;
using TicketService.Domain.Tickets;

namespace TicketService.Domain.TicketEvents;

public static class TicketEventErrors
{
    public static readonly Error InvalidType =
        new("ticket_event.invalid_type", "type must be 'Created' or 'StatusChanged'.", ErrorType.Validation);

    public static Error InvalidStatusForType(TicketEventType type, IEnumerable<TicketStatus> allowedStatuses) =>
        new(
            "ticket_event.invalid_status",
            $"A {type} event must have status '{string.Join("' or '", allowedStatuses)}'.",
            ErrorType.Validation);
}
