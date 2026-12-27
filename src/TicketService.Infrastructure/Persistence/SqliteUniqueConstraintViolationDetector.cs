using Microsoft.Data.Sqlite;

namespace TicketService.Infrastructure.Persistence;

internal sealed class SqliteUniqueConstraintViolationDetector : IUniqueConstraintViolationDetector
{
    public bool IsUniqueConstraintViolation(Exception exception) =>
        exception is SqliteException { SqliteErrorCode: 19 };
}
