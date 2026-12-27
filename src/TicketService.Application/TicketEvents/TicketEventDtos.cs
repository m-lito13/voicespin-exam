using System.ComponentModel.DataAnnotations;
using TicketService.Domain.TicketEvents;

namespace TicketService.Application.TicketEvents;

public sealed record CreateTicketEventRequest(
    [Required(AllowEmptyStrings = false)] string EventId,
    [Required(AllowEmptyStrings = false)] string TicketId,
    string? CustomerId,
    [Required(AllowEmptyStrings = false)] string Type,
    [Required(AllowEmptyStrings = false)] string Status,
    string? Subject,
    DateTimeOffset OccurredAt);

public sealed record TicketEventResponse(
    string EventId,
    string TicketId,
    string Type,
    string Status,
    DateTimeOffset OccurredAt);

internal static class TicketEventMappings
{
    public static TicketEventResponse ToResponse(this TicketEvent ticketEvent) =>
        new(ticketEvent.EventId, ticketEvent.TicketId, ticketEvent.Type.ToString(), ticketEvent.Status.ToString(), ticketEvent.OccurredAt);
}
