using TicketService.Domain.Tickets;

namespace TicketService.Application.Tickets;

public sealed record TicketResponse(
    string TicketId,
    string CustomerId,
    string Subject,
    string Status,
    DateTimeOffset UpdatedAt);

internal static class TicketMappings
{
    public static TicketResponse ToResponse(this Ticket ticket) =>
        new(ticket.Id, ticket.CustomerId, ticket.Subject, ticket.Status.ToString(), ticket.UpdatedAt);
}
