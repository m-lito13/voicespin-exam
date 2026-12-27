using Microsoft.AspNetCore.Mvc;
using TicketService.Api.Common;
using TicketService.Application.TicketEvents;

namespace TicketService.Api.Controllers;

[Route("api/ticket-events")]
public sealed class TicketEventsController(
    ITicketEventService ticketEvents, ILogger<TicketEventsController> logger) : ApiControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketEventResponse>> Create(CreateTicketEventRequest request, CancellationToken ct)
    {
        logger.LogInformation("Received ticket event {EventId} of type {Type} for ticket {TicketId}",
            request.EventId, request.Type, request.TicketId);

        var result = await ticketEvents.CreateAsync(request, ct);
        if (!result.IsSuccess)
        {
            logger.LogWarning("Ticket event {EventId} rejected: {Error}", request.EventId, result.Error);
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(nameof(TicketsController.GetById), "Tickets", new { ticketId = result.Value.TicketId }, result.Value);
    }
}
