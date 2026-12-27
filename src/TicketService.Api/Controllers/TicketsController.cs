using Microsoft.AspNetCore.Mvc;
using TicketService.Api.Common;
using TicketService.Application.Tickets;

namespace TicketService.Api.Controllers;

[Route("api/tickets")]
public sealed class TicketsController(ITicketService tickets, ILogger<TicketsController> logger) : ApiControllerBase
{
    [HttpGet("{ticketId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketResponse>> GetById(string ticketId, CancellationToken ct)
    {
        logger.LogInformation("Fetching ticket {TicketId}", ticketId);

        var result = await tickets.GetByIdAsync(ticketId, ct);
        if (!result.IsSuccess)
            logger.LogWarning("Ticket {TicketId} not found", ticketId);

        return result.IsSuccess ? result.Value : ToProblem(result.Error!);
    }
}
