using TicketService.Domain.Tickets;

namespace TicketService.Domain.TicketEvents;

public enum TicketEventType { Created, StatusChanged }

/// <summary>Processed-event log: the EventId primary key is what makes re-delivery a DB-level no-op.</summary>
public sealed class TicketEvent
{
    private TicketEvent() { } // EF Core

    public string EventId { get; private set; } = null!;
    public string TicketId { get; private set; } = null!;
    public TicketEventType Type { get; private set; }
    public TicketStatus Status { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset ReceivedAt { get; private set; }

    public static TicketEvent Create(
        string eventId,
        string ticketId,
        TicketEventType type,
        TicketStatus status,
        DateTimeOffset occurredAt,
        DateTimeOffset receivedAt) =>
        new()
        {
            EventId = eventId,
            TicketId = ticketId,
            Type = type,
            Status = status,
            OccurredAt = occurredAt,
            ReceivedAt = receivedAt
        };
}
