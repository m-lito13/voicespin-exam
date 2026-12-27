namespace TicketService.Application.Common;

public interface IUnitOfWork
{
    /// <exception cref="ConflictException">A concurrent write already committed (e.g. duplicate EventId).</exception>
    Task SaveChangesAsync(CancellationToken ct);
}

public sealed class ConflictException(string message, Exception? inner = null) : Exception(message, inner);
