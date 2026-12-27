using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;
using TicketService.Api.Common;
using TicketService.Application.TicketEvents;
using TicketService.Application.Tickets;
using TicketService.Infrastructure;
using TicketService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, config) => config
    .ReadFrom.Configuration(context.Configuration));

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Application
builder.Services.AddScoped<ITicketService, TicketServiceImpl>();
builder.Services.AddScoped<ITicketEventService, TicketEventServiceImpl>();
builder.Services.AddScoped<ITicketEventHandler, TicketCreatedHandler>();
builder.Services.AddScoped<ITicketEventHandler, TicketStatusChangedHandler>();

// Infrastructure
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
