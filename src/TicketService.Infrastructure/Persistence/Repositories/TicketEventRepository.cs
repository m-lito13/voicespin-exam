using Microsoft.EntityFrameworkCore;
using TicketService.Application.TicketEvents;
using TicketService.Domain.TicketEvents;

namespace TicketService.Infrastructure.Persistence.Repositories;

public sealed class TicketEventRepository(AppDbContext db) : ITicketEventRepository
{
    public async Task<TicketEvent?> GetByEventIdAsync(string eventId, CancellationToken ct) =>
        await db.TicketEvents.FirstOrDefaultAsync(e => e.EventId == eventId, ct);

    public void Add(TicketEvent ticketEvent) => db.TicketEvents.Add(ticketEvent);
}
