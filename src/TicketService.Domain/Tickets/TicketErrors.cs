using TicketService.Domain.Common;

namespace TicketService.Domain.Tickets;

public static class TicketErrors
{
    public static Error NotFound(string id) =>
        new("ticket.not_found", $"Ticket '{id}' was not found.", ErrorType.NotFound);

    public static Error AlreadyExists(string id) =>
        new("ticket.already_exists", $"Ticket '{id}' already exists.", ErrorType.Conflict);

    public static Error AlreadyResolved(string id) =>
        new("ticket.already_resolved", $"Ticket '{id}' is already resolved.", ErrorType.Conflict);

    public static readonly Error MissingCustomerId =
        new("ticket.missing_customer_id", "customerId is required when creating a ticket.", ErrorType.Validation);

    public static readonly Error MissingSubject =
        new("ticket.missing_subject", "subject is required when creating a ticket.", ErrorType.Validation);
}
