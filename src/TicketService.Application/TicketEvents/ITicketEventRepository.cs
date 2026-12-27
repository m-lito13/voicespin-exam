using TicketService.Domain.TicketEvents;

namespace TicketService.Application.TicketEvents;

public interface ITicketEventRepository
{
    Task<TicketEvent?> GetByEventIdAsync(string eventId, CancellationToken ct);
    void Add(TicketEvent ticketEvent);
}
