using Microsoft.Extensions.Logging;
using TicketService.Application.Common;
using TicketService.Domain.Common;
using TicketService.Domain.TicketEvents;
using TicketService.Domain.Tickets;

namespace TicketService.Application.TicketEvents;

public sealed class TicketEventServiceImpl(
    ITicketEventRepository ticketEvents,
    IEnumerable<ITicketEventHandler> handlers,
    IUnitOfWork unitOfWork,
    ILogger<TicketEventServiceImpl> logger) : ITicketEventService
{
    public async Task<TicketEventBatchResponse> CreateBatchAsync(
        IReadOnlyCollection<CreateTicketEventRequest> requests, CancellationToken ct)
    {
        // One HTTP request = one ambient correlation id (set by CorrelationIdMiddleware), already
        // flowing into every CreateAsync call below via the logger's scope - nothing extra to thread.
        var results = new List<TicketEventBatchItemResult>(requests.Count);
        foreach (var request in requests)
        {
            var result = await CreateAsync(request, ct);
            results.Add(result.IsSuccess
                ? new TicketEventBatchItemResult(request.EventId, true, result.Value, null, null)
                : new TicketEventBatchItemResult(request.EventId, false, null, result.Error!.Code, result.Error!.Message));
        }

        return new TicketEventBatchResponse(results);
    }

    public async Task<Result<TicketEventResponse>> CreateAsync(CreateTicketEventRequest request, CancellationToken ct)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["EventId"] = request.EventId,
            ["TicketId"] = request.TicketId
        });

        if (!Enum.TryParse<TicketEventType>(request.Type, ignoreCase: true, out var type))
        {
            logger.LogWarning("Rejected ticket event {EventId}: invalid type {Type}", request.EventId, request.Type);
            return TicketEventErrors.InvalidType;
        }

        var statusParsed = Enum.TryParse<TicketStatus>(request.Status, ignoreCase: true, out var status);

        if (!statusParsed || !TicketEventTypeRules.IsValidStatus(type, status))
        {
            logger.LogWarning(
                "Rejected ticket event {EventId}: status {Status} invalid for type {Type}",
                request.EventId, request.Status, type);
            return TicketEventErrors.InvalidStatusForType(type, TicketEventTypeRules.AllowedStatuses(type));
        }

        // Fast path: already processed this EventId, so skip re-applying it entirely.
        var existing = await ticketEvents.GetByEventIdAsync(request.EventId, ct);
        if (existing is not null)
        {
            logger.LogInformation("Ticket event {EventId} already processed; returning existing result", request.EventId);
            return existing.ToResponse();
        }

        var handler = handlers.FirstOrDefault(h => h.Type == type)
            ?? throw new InvalidOperationException($"No handler registered for ticket event type '{type}'.");

        var applied = await handler.ApplyAsync(request, status, ct);
        if (!applied.IsSuccess)
            return applied.Error!;

        // DateTime.UtcNow instead of an injected TimeProvider: no test currently asserts on this
        // timestamp, so the testability win doesn't pay for itself yet. Revisit if that changes.
        var ticketEvent = TicketEvent.Create(
            request.EventId, request.TicketId, type, status, request.OccurredAt, DateTimeOffset.UtcNow);
        ticketEvents.Add(ticketEvent);

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConflictException)
        {
            // Lost a race to a concurrent request carrying the same EventId; it already won and persisted.
            logger.LogInformation(
                "Lost race on ticket event {EventId}; returning the winning result", request.EventId);
            var winner = await ticketEvents.GetByEventIdAsync(request.EventId, ct)
                ?? throw new InvalidOperationException($"Expected EventId '{request.EventId}' to already be persisted.");
            return winner.ToResponse();
        }

        logger.LogInformation(
            "Applied ticket event {EventId} of type {Type} to ticket {TicketId}", request.EventId, type, request.TicketId);
        return ticketEvent.ToResponse();
    }
}
