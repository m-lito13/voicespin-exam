using TicketService.Domain.Common;
using TicketService.Domain.Tickets;

namespace TicketService.Application.Tickets;

public sealed class TicketServiceImpl(ITicketRepository tickets) : ITicketService
{
    public async Task<Result<TicketResponse>> GetByIdAsync(string ticketId, CancellationToken ct)
    {
        var ticket = await tickets.GetByIdAsync(ticketId, ct);
        return ticket is null ? TicketErrors.NotFound(ticketId) : ticket.ToResponse();
    }
}
