using TicketService.Domain.Tickets;

namespace TicketService.Application.Tickets;

public interface ITicketRepository
{
    Task<Ticket?> GetByIdAsync(string ticketId, CancellationToken ct);
    void Add(Ticket ticket);
}
