using TicketService.Domain.Tickets;

namespace TicketService.Domain.UnitTests.Tickets;

public class TicketTests
{
    private static readonly DateTimeOffset OccurredAt = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_with_valid_data_returns_an_open_ticket()
    {
        var result = Ticket.Create("T-501", "C-100", "Customer cannot log in", OccurredAt);

        Assert.True(result.IsSuccess);
        Assert.Equal("T-501", result.Value.Id);
        Assert.Equal("C-100", result.Value.CustomerId);
        Assert.Equal(TicketStatus.Open, result.Value.Status);
        Assert.Equal(OccurredAt, result.Value.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_without_a_customerId_fails(string? customerId)
    {
        var result = Ticket.Create("T-501", customerId, "Subject", OccurredAt);

        Assert.False(result.IsSuccess);
        Assert.Equal("ticket.missing_customer_id", result.Error!.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_without_a_subject_fails(string? subject)
    {
        var result = Ticket.Create("T-501", "C-100", subject, OccurredAt);

        Assert.False(result.IsSuccess);
        Assert.Equal("ticket.missing_subject", result.Error!.Code);
    }

    [Fact]
    public void ChangeStatus_updates_status_and_updatedAt()
    {
        var ticket = Ticket.Create("T-501", "C-100", "Subject", OccurredAt).Value;
        var changedAt = OccurredAt.AddHours(1);

        var result = ticket.ChangeStatus(TicketStatus.InProgress, changedAt);

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal(changedAt, ticket.UpdatedAt);
    }

    [Fact]
    public void ChangeStatus_when_already_resolved_is_rejected_and_does_not_mutate_the_ticket()
    {
        var ticket = Ticket.Create("T-501", "C-100", "Subject", OccurredAt).Value;
        var resolvedAt = OccurredAt.AddHours(1);
        ticket.ChangeStatus(TicketStatus.Resolved, resolvedAt);

        var secondAttempt = ticket.ChangeStatus(TicketStatus.Resolved, resolvedAt.AddHours(1));

        Assert.False(secondAttempt.IsSuccess);
        Assert.Equal("ticket.already_resolved", secondAttempt.Error!.Code);
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.Equal(resolvedAt, ticket.UpdatedAt);
    }
}
