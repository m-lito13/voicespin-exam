using TicketService.Domain.Common;
using TicketService.Domain.TicketEvents;
using TicketService.Domain.Tickets;

namespace TicketService.Application.TicketEvents;

/// <summary>Applies the type-specific side effect of a ticket event (create a ticket, transition
/// one, etc). A new event type is added by registering a new handler, not by editing the service.</summary>
public interface ITicketEventHandler
{
    TicketEventType Type { get; }

    Task<Result> ApplyAsync(CreateTicketEventRequest request, TicketStatus status, CancellationToken ct);
}
