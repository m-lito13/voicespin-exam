using Microsoft.Extensions.Logging;
using TicketService.Application.Tickets;
using TicketService.Domain.Common;
using TicketService.Domain.TicketEvents;
using TicketService.Domain.Tickets;

namespace TicketService.Application.TicketEvents;

public sealed class TicketCreatedHandler(ITicketRepository tickets, ILogger<TicketCreatedHandler> logger) : ITicketEventHandler
{
    public TicketEventType Type => TicketEventType.Created;

    public async Task<Result> ApplyAsync(CreateTicketEventRequest request, TicketStatus status, CancellationToken ct)
    {
        if (await tickets.GetByIdAsync(request.TicketId, ct) is not null)
        {
            logger.LogWarning(
                "Rejected ticket event {EventId}: ticket {TicketId} already exists", request.EventId, request.TicketId);
            return TicketErrors.AlreadyExists(request.TicketId);
        }

        var created = Ticket.Create(request.TicketId, request.CustomerId, request.Subject, request.OccurredAt);
        if (!created.IsSuccess)
        {
            logger.LogWarning(
                "Rejected ticket event {EventId}: failed to create ticket {TicketId} ({Error})",
                request.EventId, request.TicketId, created.Error);
            return created.Error!;
        }

        tickets.Add(created.Value);
        return Result.Success();
    }
}
