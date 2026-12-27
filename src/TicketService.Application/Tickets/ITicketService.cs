using TicketService.Domain.Common;

namespace TicketService.Application.Tickets;

public interface ITicketService
{
    Task<Result<TicketResponse>> GetByIdAsync(string ticketId, CancellationToken ct);
}
