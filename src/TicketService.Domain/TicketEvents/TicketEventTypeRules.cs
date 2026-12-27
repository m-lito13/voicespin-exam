using TicketService.Domain.Tickets;

namespace TicketService.Domain.TicketEvents;

/// <summary>Single source of truth for which statuses a given event type may carry. Add a new
/// type by adding an entry here, not by editing conditional logic elsewhere.</summary>
public static class TicketEventTypeRules
{
    private static readonly IReadOnlyDictionary<TicketEventType, IReadOnlyCollection<TicketStatus>> AllowedStatusesByType =
        new Dictionary<TicketEventType, IReadOnlyCollection<TicketStatus>>
        {
            [TicketEventType.Created] = [TicketStatus.Open],
            [TicketEventType.StatusChanged] = [TicketStatus.InProgress, TicketStatus.Resolved]
        };

    public static IReadOnlyCollection<TicketStatus> AllowedStatuses(TicketEventType type) =>
        AllowedStatusesByType.TryGetValue(type, out var statuses) ? statuses : [];

    public static bool IsValidStatus(TicketEventType type, TicketStatus status) =>
        AllowedStatuses(type).Contains(status);
}
