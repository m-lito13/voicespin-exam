using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TicketService.Domain.TicketEvents;

namespace TicketService.Infrastructure.Persistence.Configurations;

internal sealed class TicketEventConfiguration : IEntityTypeConfiguration<TicketEvent>
{
    public void Configure(EntityTypeBuilder<TicketEvent> builder)
    {
        builder.ToTable("TicketEvents");
        // EventId is the primary key: a repeat insert hits this constraint and fails at the DB level,
        // which is what makes re-delivery idempotent even under concurrent duplicate requests.
        builder.HasKey(e => e.EventId);
        builder.Property(e => e.EventId).HasMaxLength(100).ValueGeneratedNever();
        builder.Property(e => e.TicketId).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(e => e.TicketId);
    }
}
