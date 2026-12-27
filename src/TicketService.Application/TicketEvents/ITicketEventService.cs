using TicketService.Domain.Common;

namespace TicketService.Application.TicketEvents;

public interface ITicketEventService
{
    Task<Result<TicketEventResponse>> CreateAsync(CreateTicketEventRequest request, CancellationToken ct);
}
