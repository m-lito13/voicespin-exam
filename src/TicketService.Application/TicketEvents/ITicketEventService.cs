using TicketService.Domain.Common;

namespace TicketService.Application.TicketEvents;

public interface ITicketEventService
{
    Task<Result<TicketEventResponse>> CreateAsync(CreateTicketEventRequest request, CancellationToken ct);

    /// <summary>Processes several events in one call. All events in the batch share the request's
    /// ambient correlation id (set by the API's correlation-id middleware), so their log entries
    /// can be tied together.</summary>
    Task<TicketEventBatchResponse> CreateBatchAsync(IReadOnlyCollection<CreateTicketEventRequest> requests, CancellationToken ct);
}
