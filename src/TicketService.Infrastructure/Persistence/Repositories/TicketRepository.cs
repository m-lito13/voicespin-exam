using Microsoft.EntityFrameworkCore;
using TicketService.Application.Tickets;
using TicketService.Domain.Tickets;

namespace TicketService.Infrastructure.Persistence.Repositories;

public sealed class TicketRepository(AppDbContext db) : ITicketRepository
{
    public async Task<Ticket?> GetByIdAsync(string ticketId, CancellationToken ct) =>
        await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);

    public void Add(Ticket ticket) => db.Tickets.Add(ticket);
}
