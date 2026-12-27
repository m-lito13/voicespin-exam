using System.Net;
using System.Net.Http.Json;
using TicketService.Application.TicketEvents;
using TicketService.Application.Tickets;

namespace TicketService.Api.IntegrationTests;

public sealed class TicketEventsEndpointTests(TicketApiFactory factory) : IClassFixture<TicketApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static object CreatedEvent(string eventId, string ticketId) => new
    {
        eventId,
        ticketId,
        customerId = "C-100",
        type = "Created",
        status = "Open",
        subject = "Customer cannot log in",
        occurredAt = "2026-10-20T10:30:00Z"
    };

    private static object StatusChangedEvent(string eventId, string ticketId, string status, string occurredAt) => new
    {
        eventId,
        ticketId,
        type = "StatusChanged",
        status,
        occurredAt
    };

    [Fact]
    public async Task Resending_the_same_eventId_does_not_apply_the_status_change_twice()
    {
        const string ticketId = "T-idem-1";
        await _client.PostAsJsonAsync("/api/ticket-events", CreatedEvent("evt-idem-1", ticketId));

        var statusChanged = StatusChangedEvent("evt-idem-2", ticketId, "InProgress", "2026-10-20T11:00:00Z");

        var first = await _client.PostAsJsonAsync("/api/ticket-events", statusChanged);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var afterFirst = await _client.GetFromJsonAsync<TicketResponse>($"/api/tickets/{ticketId}");

        // Re-deliver the exact same event (same eventId) a second and third time.
        await _client.PostAsJsonAsync("/api/ticket-events", statusChanged);
        var third = await _client.PostAsJsonAsync("/api/ticket-events", statusChanged);
        var afterReplays = await _client.GetFromJsonAsync<TicketResponse>($"/api/tickets/{ticketId}");

        Assert.Equal(HttpStatusCode.Created, third.StatusCode);
        Assert.Equal("InProgress", afterReplays!.Status);
        Assert.Equal(afterFirst!.UpdatedAt, afterReplays.UpdatedAt);
    }

    [Fact]
    public async Task Created_event_then_get_returns_the_open_ticket()
    {
        const string ticketId = "T-happy-1";

        var response = await _client.PostAsJsonAsync("/api/ticket-events", CreatedEvent("evt-happy-1", ticketId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var ticket = await _client.GetFromJsonAsync<TicketResponse>($"/api/tickets/{ticketId}");

        Assert.NotNull(ticket);
        Assert.Equal(ticketId, ticket.TicketId);
        Assert.Equal("C-100", ticket.CustomerId);
        Assert.Equal("Customer cannot log in", ticket.Subject);
        Assert.Equal("Open", ticket.Status);
    }

    [Fact]
    public async Task Unknown_ticketId_returns_404()
    {
        var response = await _client.GetAsync("/api/tickets/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("Bogus", "Open")]
    [InlineData("Created", "Resolved")]
    [InlineData("StatusChanged", "Open")]
    public async Task Invalid_type_or_status_combination_returns_400(string type, string status)
    {
        var payload = new
        {
            eventId = $"evt-invalid-{type}-{status}",
            ticketId = "T-invalid-1",
            customerId = "C-100",
            type,
            status,
            subject = "Subject",
            occurredAt = "2026-10-20T10:30:00Z"
        };

        var response = await _client.PostAsJsonAsync("/api/ticket-events", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Resending_a_processed_eventId_with_an_invalid_type_or_status_still_returns_400()
    {
        const string ticketId = "T-idem-invalid-1";
        const string eventId = "evt-idem-invalid-1";
        var created = await _client.PostAsJsonAsync("/api/ticket-events", CreatedEvent(eventId, ticketId));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var replayWithBadType = new
        {
            eventId,
            ticketId,
            customerId = "C-100",
            type = "Bogus",
            status = "Open",
            subject = "Customer cannot log in",
            occurredAt = "2026-10-20T10:30:00Z"
        };

        var response = await _client.PostAsJsonAsync("/api/ticket-events", replayWithBadType);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StatusChanged_for_an_unknown_ticket_returns_404()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/ticket-events",
            StatusChangedEvent("evt-missing-ticket-1", "T-does-not-exist", "InProgress", "2026-10-20T10:30:00Z"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_second_distinct_resolved_event_for_an_already_resolved_ticket_is_rejected()
    {
        const string ticketId = "T-double-resolve-1";
        await _client.PostAsJsonAsync("/api/ticket-events", CreatedEvent("evt-double-resolve-1", ticketId));

        var firstResolve = await _client.PostAsJsonAsync(
            "/api/ticket-events",
            StatusChangedEvent("evt-double-resolve-2", ticketId, "Resolved", "2026-10-20T11:00:00Z"));
        Assert.Equal(HttpStatusCode.Created, firstResolve.StatusCode);

        // A different EventId carrying the same ticketId/Resolved status: not a replay, so the
        // EventId-based idempotency check alone would let it through.
        var secondResolve = await _client.PostAsJsonAsync(
            "/api/ticket-events",
            StatusChangedEvent("evt-double-resolve-3", ticketId, "Resolved", "2026-10-20T12:00:00Z"));

        Assert.Equal(HttpStatusCode.Conflict, secondResolve.StatusCode);

        var ticket = await _client.GetFromJsonAsync<TicketResponse>($"/api/tickets/{ticketId}");
        Assert.Equal("Resolved", ticket!.Status);
    }

    [Fact]
    public async Task A_second_distinct_created_event_for_the_same_ticketId_is_rejected()
    {
        const string ticketId = "T-double-create-1";
        var firstCreate = await _client.PostAsJsonAsync(
            "/api/ticket-events", CreatedEvent("evt-double-create-1", ticketId));
        Assert.Equal(HttpStatusCode.Created, firstCreate.StatusCode);

        // A different EventId carrying the same ticketId: not a replay, so the EventId-based
        // idempotency check alone would let it through.
        var secondCreate = await _client.PostAsJsonAsync(
            "/api/ticket-events", CreatedEvent("evt-double-create-2", ticketId));

        Assert.Equal(HttpStatusCode.Conflict, secondCreate.StatusCode);

        var ticket = await _client.GetFromJsonAsync<TicketResponse>($"/api/tickets/{ticketId}");
        Assert.Equal("Open", ticket!.Status);
    }

    [Fact]
    public async Task Batch_of_events_returns_a_result_per_event()
    {
        var payload = new
        {
            events = new[]
            {
                CreatedEvent("evt-batch-1", "T-batch-1"),
                CreatedEvent("evt-batch-2", "T-batch-2")
            }
        };

        var response = await _client.PostAsJsonAsync("/api/ticket-events/batch", payload);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<TicketEventBatchResponse>();
        Assert.NotNull(body);
        Assert.Equal(2, body!.Results.Count);
        Assert.All(body.Results, r => Assert.True(r.Success));
    }

    [Fact]
    public async Task Requests_get_a_correlationId_response_header_echoing_any_supplied_value()
    {
        const string suppliedCorrelationId = "33333333-3333-3333-3333-333333333333";
        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "/api/tickets/does-not-exist");
        requestMessage.Headers.Add("X-Correlation-Id", suppliedCorrelationId);

        var response = await _client.SendAsync(requestMessage);

        Assert.True(response.Headers.TryGetValues("X-Correlation-Id", out var values));
        Assert.Equal(suppliedCorrelationId, values!.Single());
    }

    [Fact]
    public async Task Requests_without_a_correlationId_header_get_one_generated()
    {
        var response = await _client.GetAsync("/api/tickets/does-not-exist");

        Assert.True(response.Headers.TryGetValues("X-Correlation-Id", out var values));
        Assert.True(Guid.TryParse(values!.Single(), out _));
    }

    [Fact]
    public async Task Batch_reports_per_item_failures_without_failing_the_whole_batch()
    {
        var payload = new
        {
            events = new[]
            {
                CreatedEvent("evt-batch-mixed-1", "T-batch-mixed-1"),
                StatusChangedEvent("evt-batch-mixed-2", "T-does-not-exist", "InProgress", "2026-10-20T10:30:00Z")
            }
        };

        var response = await _client.PostAsJsonAsync("/api/ticket-events/batch", payload);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<TicketEventBatchResponse>();
        Assert.NotNull(body);
        Assert.True(body!.Results.Single(r => r.EventId == "evt-batch-mixed-1").Success);
        Assert.False(body.Results.Single(r => r.EventId == "evt-batch-mixed-2").Success);
    }
}
