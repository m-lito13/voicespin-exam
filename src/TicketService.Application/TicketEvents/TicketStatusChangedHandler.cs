using Microsoft.Extensions.Logging;
using TicketService.Application.Tickets;
using TicketService.Domain.Common;
using TicketService.Domain.TicketEvents;
using TicketService.Domain.Tickets;

namespace TicketService.Application.TicketEvents;

public sealed class TicketStatusChangedHandler(ITicketRepository tickets, ILogger<TicketStatusChangedHandler> logger) : ITicketEventHandler
{
    public TicketEventType Type => TicketEventType.StatusChanged;

    public async Task<Result> ApplyAsync(CreateTicketEventRequest request, TicketStatus status, CancellationToken ct)
    {
        var ticket = await tickets.GetByIdAsync(request.TicketId, ct);
        if (ticket is null)
        {
            logger.LogWarning(
                "Rejected ticket event {EventId}: ticket {TicketId} not found", request.EventId, request.TicketId);
            return TicketErrors.NotFound(request.TicketId);
        }

        var changed = ticket.ChangeStatus(status, request.OccurredAt);
        if (!changed.IsSuccess)
        {
            logger.LogWarning(
                "Rejected ticket event {EventId}: ticket {TicketId} ({Error})",
                request.EventId, request.TicketId, changed.Error);
            return changed.Error!;
        }

        return Result.Success();
    }
}
