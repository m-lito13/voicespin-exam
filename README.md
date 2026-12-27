# TicketService

Small ASP.NET Core service that ingests ticket events from an external CRM (ticket opened / status changed) and
exposes the current state of a ticket. Built for the VoiceSpin full-stack take-home — Part B (practical
implementation). Part A's architecture/SQL/code-review answers are in [ANSWERS.md](ANSWERS.md), Part C's AI-usage
critique is in [AI_USAGE.md](AI_USAGE.md).

## Stack

- .NET 10, ASP.NET Core (Controllers)
- EF Core + SQLite (file-based; `ticketservice.db` is created automatically on first run)
- Clean Architecture: `Domain` → `Application` → `Infrastructure` → `Api`
- xUnit, `WebApplicationFactory` for integration tests

## Getting a local copy

Requires Git and the .NET 10 SDK on your `PATH`. Run the commands below from a terminal (cmd, PowerShell, or
Git Bash on Windows; any shell on macOS/Linux):

```bash
git clone https://github.com/m-lito13/voicespin-exam.git
cd voicespin-exam
```

## Running it

Run from the repo root (the folder containing this README and the `src/` directory):

```bash
dotnet run --project src/TicketService.Api
```

The API listens on `http://localhost:5100` (see `appsettings.json`). Swagger/OpenAPI is exposed at `/openapi/v1.json`
in Development.

## Logging

Logging is via Serilog, configured in `appsettings.json`.

Logs are written to two sinks at once:
- **Console** — stdout, for when you're running with `dotnet run`.
- **File** — `logs/log-.txt`, relative to the working directory the app is started from (i.e.
  `src/TicketService.Api/logs/` when run via `dotnet run --project src/TicketService.Api` from the repo root). Rolls
  over to a new file daily (`rollingInterval: Day`), e.g. `log-20261227.txt`.

## Running the tests

```bash
dotnet test
```

9 domain unit tests + 12 API integration tests (SQLite in-memory per test run), including the idempotency test
required by the task.

## API

### `POST /api/ticket-events`

Accepts a CRM event and updates ticket state. Same shape as the task's example payload:

```json
{
  "eventId": "evt-1001",
  "ticketId": "T-501",
  "customerId": "C-100",
  "type": "Created",
  "status": "Open",
  "subject": "Customer cannot log in",
  "occurredAt": "2026-10-20T10:30:00Z"
}
```

Rules enforced:
- `eventId`, `ticketId`, `type`, `status`, `occurredAt` are required; `type` must be `Created` or `StatusChanged`.
- `Created` requires `status: Open` plus a non-empty `subject` and `customerId`, and creates the ticket.
- `StatusChanged` requires `status: InProgress` or `Resolved` (no `subject`/`customerId` required), and the ticket
  must already exist. `Resolved` can follow either `Open` or `InProgress` directly — `InProgress` isn't mandatory
  first. `Resolved` is terminal: once a ticket is `Resolved`, no further status change is accepted.
- **Idempotency:** the same `eventId` is only ever applied once, even under concurrent re-delivery. `EventId` is the
  primary key of the `TicketEvents` table, so a repeat is a DB-level no-op, not just an application-level check — see
  `TicketEventServiceImpl.CreateAsync` and `ANSWERS.md` Part A.3 for why the check alone isn't enough.

Responses: `201 Created` (new or already-processed event), `400` (validation), `404` (`StatusChanged` for a ticket
that doesn't exist yet).

### `GET /api/tickets/{ticketId}`

Returns the ticket id, customer id, subject, current status, and last-updated timestamp. `404` if unknown.

### `GET /health`

Health check endpoint; verifies the app can connect to the SQLite database. Returns `200 Healthy` or
`503 Unhealthy`.

## What's implemented vs. out of scope

Implemented: both endpoints above, DB-level idempotency, SQLite persistence, automated tests (idempotency +
validation + not-found cases).

Out of scope per the task's "not required" list, and genuinely not built here: a real queue/RabbitMQ, a Worker
process, Oracle, a React/Angular UI, Docker/Kubernetes/CI-CD. 

## Known simplifications

- Schema is created via `Database.EnsureCreated()` at startup rather than EF Core migrations — fine for a local
  SQLite file in a take-home, not how I'd ship it.
- No authentication on the ingestion endpoint (not mentioned in the task; would need one before this is internet-facing).

