# Part C — AI usage

**Tool used:** Claude Code, against an existing (empty-stub) Clean Architecture scaffold already present in the repo.

## 1. A meaningful prompt

> "Bug : 2 events for resolved for same ticketId created"

That one-line bug report was the entire prompt — no repro steps, no file pointers. I treated it as a real incoming bug: spawned an Explore subagent to trace the full path from `POST /api/ticket-events` to a persisted `TicketEvent` row. It found that `TicketEventServiceImpl.CreateAsync` only dedupes on `EventId`, and that `Ticket.ChangeStatus` was an unconditional setter with no awareness of the ticket's *current* status. So two different `EventId`s, both `StatusChanged`/`Resolved`, same `TicketId`, both pass the `EventId`-level dedup, both call `ChangeStatus`, both persist — two `Resolved` rows for one ticket.

**Resolution:** made `Resolved` a terminal status at the domain level. `Ticket.ChangeStatus` now returns a `Result` and rejects any further transition once the ticket is already `Resolved` (a new `TicketErrors.AlreadyResolved`, surfaced as `409 Conflict`); `TicketStatusChangedHandler` propagates that result instead of discarding it. Added a domain unit test (`ChangeStatus_when_already_resolved_is_rejected_and_does_not_mutate_the_ticket`) and an integration test (`A_second_distinct_resolved_event_for_an_already_resolved_ticket_is_rejected`) that reproduces the exact two-distinct-EventId scenario end to end.

Along the way I also confirmed two adjacent, easy-to-conflate behaviors were already correct and left them untouched: a `Created` event can only ever carry `status=Open` (`TicketEventTypeRules`), so a ticket can never be born already-resolved; and a ticket is allowed to jump straight from `Open` to `Resolved` without visiting `InProgress` — that's a deliberate, confirmed choice, not a gap.

## 2. Something I fixed / rejected

I had it keep `ITicketRepository`/`ITicketEventRepository` asymmetric on purpose rather than making every method `Task`-returning "by convention": `GetByIdAsync`/`GetByEventIdAsync` are real `async Task<T>` because they query the database, while `Add(...)` stays synchronous `void` — `DbSet.Add` is just in-memory change tracking, EF Core only talks to the database later inside `SaveChangesAsync`, so an `async` wrapper there would add ceremony with no actual asynchronous work behind it.

## 3. How I verified it, and what I'd improve before production

**Verification:** `dotnet build` on the full solution (0 warnings/errors under `TreatWarningsAsErrors`), then `dotnet test`: 8 domain unit tests (ticket creation/validation/status transitions) and 7 `WebApplicationFactory`-based integration tests against a private in-memory SQLite instance per test run — including one that posts the *same* `StatusChanged` event three times and asserts the ticket's `UpdatedAt` timestamp is identical after replay #2 and #3 (i.e. the status change was applied exactly once), plus 400 cases for invalid type/status combinations and 404 cases for unknown tickets. All pass.

For the duplicate-Resolved bug specifically, I also manually reproduced it with Apidog against the running API: `Created`/`Open` for a ticket, then two distinct `StatusChanged`/`Resolved` events (different `eventId`s, same `ticketId`) back to back. Before the fix both returned `201 Created`, writing two `Resolved` rows for the same ticket; after the fix the second request returns `409 Conflict` and `GET /api/tickets/{ticketId}` shows the ticket's status/`UpdatedAt` unchanged by the rejected attempt.

The repository async/sync split has no dedicated test of its own — a method's sync-vs-async signature isn't an observable behavior a test can assert on. What *is* covered is the round-trip through those methods: `Created_event_then_get_returns_the_open_ticket` exercises `TicketRepository.Add` + `GetByIdAsync`, and `Resending_the_same_eventId_does_not_apply_the_status_change_twice` exercises `TicketEventRepository.Add` + `GetByEventIdAsync`. I also drove the same `Created` → `GET /api/tickets/{ticketId}` round trip manually through Apidog and confirmed the ticket is created and immediately readable, consistent with `Add`'s synchronous, in-memory tracking behavior.

**Before production I would:**
- Replace `Database.EnsureCreated()` at startup with real EF Core migrations.
- Actually build the Part A.1 design: outbox table + relay + RabbitMQ + idempotent Worker, instead of the API updating the ticket synchronously in-request.
- Add structured logging correlated by `EventId`/`TicketId` across the whole pipeline.
- Add a true concurrency test (parallel requests racing on the same `EventId`, not just sequential replays) to exercise the `ConflictException` catch path directly.
- Rate-limit / size-limit the public ingestion endpoint, since it's an external-facing webhook.
