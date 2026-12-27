using TicketService.Domain.Common;

namespace TicketService.Domain.Tickets;

public enum TicketStatus { Open, InProgress, Resolved }

public sealed class Ticket
{
    private Ticket() { } // EF Core

    public string Id { get; private set; } = null!;
    public string CustomerId { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public TicketStatus Status { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<Ticket> Create(string ticketId, string? customerId, string? subject, DateTimeOffset occurredAt)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            return TicketErrors.MissingCustomerId;
        if (string.IsNullOrWhiteSpace(subject))
            return TicketErrors.MissingSubject;

        return new Ticket
        {
            Id = ticketId,
            CustomerId = customerId.Trim(),
            Subject = subject.Trim(),
            Status = TicketStatus.Open,
            UpdatedAt = occurredAt
        };
    }

    public Result ChangeStatus(TicketStatus status, DateTimeOffset occurredAt)
    {
        // Resolved is terminal: there is no "Reopened" event type, so once resolved a ticket
        // must never accept another status transition (otherwise two distinct Resolved events
        // for the same ticket would each apply and each persist their own TicketEvent row).
        if (Status == TicketStatus.Resolved)
            return TicketErrors.AlreadyResolved(Id);

        Status = status;
        UpdatedAt = occurredAt;
        return Result.Success();
    }
}
