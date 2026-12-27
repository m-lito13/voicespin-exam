namespace TicketService.Infrastructure.Persistence;

public interface IUniqueConstraintViolationDetector
{
    bool IsUniqueConstraintViolation(Exception exception);
}
