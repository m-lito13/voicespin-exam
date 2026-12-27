using Microsoft.EntityFrameworkCore;
using TicketService.Application.Common;
using TicketService.Domain.TicketEvents;
using TicketService.Domain.Tickets;

namespace TicketService.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, IUniqueConstraintViolationDetector uniqueConstraintViolationDetector)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketEvent> TicketEvents => Set<TicketEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is not null && uniqueConstraintViolationDetector.IsUniqueConstraintViolation(ex.InnerException))
        {
            throw new ConflictException("A resource with the same unique value already exists.", ex);
        }
    }
}
