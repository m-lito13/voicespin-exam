using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TicketService.Application.Common;
using TicketService.Application.TicketEvents;
using TicketService.Application.Tickets;
using TicketService.Infrastructure.Persistence;
using TicketService.Infrastructure.Persistence.Repositories;

namespace TicketService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Data Source=ticketservice.db";

        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddSingleton<IUniqueConstraintViolationDetector, SqliteUniqueConstraintViolationDetector>();

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ITicketEventRepository, TicketEventRepository>();

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("database");

        return services;
    }
}
