---
phase: 02-accounts
plan: 12
subsystem: database
tags: [efcore, sqlite, outbox, queue, conditional-update, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 07: the table outbox_message with the entity OutboxMessage, the state enum OutboxState, the port enum MailKind and the time convention that lets the database compare and order moments"
  - phase: 02-accounts
    provides: "Plan 05: the test helper TestAccounts.AddStoredAsync, one stored account row with no route and no port"
provides:
  - "The queue port IOutboxStore in DAL.Abstractions with six members: FindDueAsync, TryTakeAsync, ReleaseExpiredAsync, DeleteAsync, RescheduleAsync, ParkAsync"
  - "The port DTO OutboxMessageDto: Id, AccountId, Kind, Language, Attempts, and no token, link or address"
  - "The adapter OutboxStore in DAL on the context factory, where every change of a row is one conditional update or delete"
  - "The singleton registration of IOutboxStore in AddDal"
  - "OutboxStoreTests: twelve proofs at the port, among them eight callers that race for one row"
affects: [02-15, 02-18, 02-21, phase-20, phase-33]

actuals:
  tokens: 11933
  tasks: 2
  commits: 4
plan_head_before: 4207e9f185390028566fb0112b5f675a34b92ea1
plan_head_after: 95a4da47e20dd1a17fbe21e6fb87152cd3b4dbf8

tech-stack:
  added: []
  patterns:
    - "A state change of a queue row is one ExecuteUpdateAsync or ExecuteDeleteAsync with the expected state in its filter; the adapter never reads a row before it writes"
    - "A port that needs the time takes it as an argument: the caller reads its TimeProvider, and a test passes any moment"
    - "A nullable time is cleared in an update with a typed null, (DateTimeOffset?)null"
    - "A race test opens one gate for a few callers on one row and counts the answers; it never races hundreds of attempts"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Outbox/IOutboxStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Outbox/OutboxMessageDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Outbox/OutboxStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md

key-decisions:
  - "FindDueAsync answers IReadOnlyList<OutboxMessageDto>, ordered by due time and then by id, so a limited answer is the same on every call"
  - "The attempts of a listed row are the count before the caller takes it; TryTakeAsync adds one in the same update that takes the row"
  - "ReleaseExpiredAsync sets the due time of a given-back row to the moment it was given, so the row is due at once, and keeps its attempts"
  - "RescheduleAsync and ParkAsync change a taken row only; DeleteAsync removes a row by its id whatever its state"
  - "ParkAsync keeps the taken time and the attempts of the row: they say when it was last tried and how often"
  - "The moments of OutboxStoreTests lie in the year 2100, so nothing that reads the real clock finds a row of a test due"

patterns-established:
  - "Queue rows are reached only through IOutboxStore outside DAL; a test of stored rows adds them through a context and reads them back by id"
  - "A test commit holds the port members its tests compile against, and members of the adapter that do nothing yet, so the tests fail on their assertions and not on the build"

requirements-completed: [ACCT-02, ACCT-05]

coverage:
  - id: D1
    description: "The queue port lists the pending rows that are due, the oldest due time first and then by id, up to a count, and leaves taken and parked rows out; a listed row carries the account, the kind, the language and the attempts"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#FindDueAsync_PendingRows_ReturnsTheDueOnesOldestFirst"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#FindDueAsync_Count_LimitsTheAnswer"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#FindDueAsync_TakenAndParkedRows_AreLeftOut"
        status: pass
    human_judgment: false
  - id: D2
    description: "A row is taken by one conditional update: a pending row becomes taken with the given taken time and one more attempt, a taken row is refused, and of eight callers at once exactly one takes the row"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#TryTakeAsync_PendingRow_TakesItAndCountsTheAttempt"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#TryTakeAsync_TakenRow_AnswersFalse"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#TryTakeAsync_EightCallersAtOnce_ExactlyOneTakes"
        status: pass
      - kind: other
        ref: "TryTakeAsync_EightCallersAtOnce_ExactlyOneTakes run alone ten times in a row with --filter-method: 10 of 10 passed, twice (after task 1 and on the final tree)"
        status: pass
    human_judgment: false
  - id: D3
    description: "A row taken at or before a moment is given back to pending, due at that moment, with its attempts kept; a row taken later stays taken"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#ReleaseExpiredAsync_RowTakenAtOrBeforeTheMoment_IsPendingAgain"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#ReleaseExpiredAsync_RowTakenLater_StaysTaken"
        status: pass
    human_judgment: false
  - id: D4
    description: "A failed row is made pending again with a later due time and is not due before it; a parked row is never due, taken, given back or rescheduled again; a sent row is deleted, and deleting a row that is not there does nothing"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#RescheduleAsync_TakenRow_IsPendingWithTheNewDueTime"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#ParkAsync_TakenRow_IsNeverDueAgain"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#DeleteAsync_TakenRow_RemovesIt"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs#DeleteAsync_MissingRow_DoesNothing"
        status: pass
    human_judgment: false
  - id: D5
    description: "The port names no EF Core type, its DTO holds the id, the account, the kind, the language and the attempts and nothing else, and the adapter is registered as a singleton on the context factory"
    requirement: ACCT-02
    verification:
      - kind: other
        ref: "grep: IOutboxStore.cs and OutboxMessageDto.cs name no Microsoft.EntityFrameworkCore; the twelve tests resolve IOutboxStore from the services of the host"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/TimeConventionTests.cs#OutboxMessage_Columns_HoldNoTokenLinkOrAddress"
        status: pass
    human_judgment: false
  - id: D6
    description: "No raw SQL and no SQLite-only function is used: the adapter is six EF Core queries, and no member calls SaveChangesAsync"
    verification:
      - kind: other
        ref: "The build of DAL with the banned-API list passes; grep: OutboxStore.cs holds no SaveChangesAsync, no ExecuteSql, FromSql or SqlQuery call"
        status: pass
    human_judgment: true
    rationale: "The plan marks this prohibition as verified by judgment: the banned-API list covers raw SQL through EF Core, and a reader of OutboxStore.cs confirms that every statement is a LINQ query with Where, OrderBy, Take, ExecuteUpdateAsync or ExecuteDeleteAsync and names no function of one database"

duration: 17min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 12: The queue store Summary

**The e-mail queue has its port: `IOutboxStore` lists the pending rows that are due, takes one row with a conditional update that exactly one of several callers wins, gives back rows whose taker did not finish, and ends a row as sent (deleted), failed (pending again, later) or parked. The adapter `OutboxStore` is six EF Core statements on the context factory, with no read before a write, and twelve tests prove each member at the port.**

## Performance

- **Duration:** 17 min
- **Started:** 2026-12-31T02:40:58Z
- **Completed:** 2026-12-31T02:58:00Z
- **Tasks:** 2
- **Files modified:** 6 (4 created, 2 changed)

## Accomplishments

- `IOutboxStore` and `OutboxMessageDto` in `DAL.Abstractions/Outbox/`. The port names no EF Core type and reads no clock: the caller passes every moment.
- `OutboxStore` in `DAL/Outbox/`, registered by `AddDal` as a singleton. Each call makes a short-lived context.
- Taking a row is one `UPDATE` whose filter holds the id and the pending state and which sets the state, the taken time and one more attempt. Eight callers that start at the same moment get one `true` and seven `false`, and the row has one attempt.
- Giving back, rescheduling and parking are each one conditional update, and deleting is one delete by id. `OutboxStore.cs` holds no `SaveChangesAsync`.
- The document of the ports project has a folder table and states what the queue port promises: one taker per row, and no token, link or address in a row.

## The port as built

| Member | What it does to a row | Answer |
|--------|-----------------------|--------|
| `FindDueAsync(now, count, token)` | Nothing. Lists pending rows with `due_at <= now`, by due time and then by id, at most `count` | `IReadOnlyList<OutboxMessageDto>` |
| `TryTakeAsync(id, now, token)` | Pending to taken, `taken_at = now`, `attempts + 1`; only when the row is pending | `true` when this caller took it |
| `ReleaseExpiredAsync(takenAtOrBefore, token)` | Every taken row with `taken_at <= takenAtOrBefore`: pending, `due_at = takenAtOrBefore`, `taken_at` cleared, attempts kept | The number of rows given back |
| `RescheduleAsync(id, dueAt, token)` | Taken to pending, `due_at = dueAt`, `taken_at` cleared, attempts kept; only when the row is taken | none |
| `ParkAsync(id, token)` | Taken to parked; taken time and attempts kept; only when the row is taken | none |
| `DeleteAsync(id, token)` | Removes the row, whatever its state; a missing row is not an error | none |

`OutboxMessageDto(id, accountId, kind, language, attempts)`: the attempts of a listed row are the count before the caller takes it, so the try the caller is about to make is number `Attempts + 1`.

## Task Commits

Each task was committed atomically, the failing tests first:

1. **Task 1: Find the due rows and take one, with exactly one taker** - `c297a11` (test, the failing tests) and `9c26641` (feat, the adapter and its registration)
2. **Task 2: Give back, reschedule, park and delete** - `07ada76` (test, the failing tests) and `95a4da4` (feat, the four members and the document)

## TDD record

**Task 1 (RED, GREEN).**

- RED: `OutboxStoreTests` with six tests, and the two types they compile against: `IOutboxStore` with its two first members and `OutboxMessageDto`. No adapter and no registration existed. Command: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*OutboxStoreTests"` with the JUnit report of the test runner written to the ignored evidence folder of the worktree; exit code 2, 6 failed and 0 passed. The evidence check on the report answered `RED_EVIDENCE_OK` (`target_test_failed`).
- Semantic assessment: valid RED. All six tests ran and failed inside their bodies for the planned reason, "No service for type IOutboxStore has been registered": the port existed as an interface and the host had no adapter for it. The host started and the account row and the queue rows were stored before the failing line. No build, discovery, load or fixture fault.
- GREEN: `OutboxStore` with `FindDueAsync` and `TryTakeAsync`, and the registration. The six tests passed; the race test passed ten runs in a row when run alone.
- REFACTOR: none.

**Task 2 (RED, GREEN).**

- RED: six more tests, the four new members of the port, and four members of the adapter that did nothing yet (they answered zero or completed), so the test assembly compiled. Same command; exit code 2, 6 failed and 6 passed (the six of task 1). The evidence check answered `RED_EVIDENCE_OK` for each of the six new tests by name.
- Semantic assessment: valid RED. Each new test failed on its planned assertion: the answer of `ReleaseExpiredAsync` was 0 and not 1 (two tests), the rescheduled row was still taken and not pending, the parked row was still taken and not parked, and the deleted row was still stored (two tests). No build, discovery, load or fixture fault.
- One test was changed before the RED commit. The first form of `DeleteAsync_MissingRow_DoesNothing` deleted only an id that never existed and so passed against a member that does nothing: a test that cannot fail. It now also deletes a row twice, as a second sender of the same e-mail does, and asserts that the row is gone and the other row is untouched. In that form it failed in RED and passes in GREEN.
- GREEN: the four members as conditional statements. The twelve tests and `TimeConventionTests` (4) passed.
- REFACTOR: none.

## Files Created/Modified

- `ResumeConstructor.Core.DAL.Abstractions/Outbox/IOutboxStore.cs` - the port, with a comment on each member that says what it does to the state of a row
- `ResumeConstructor.Core.DAL.Abstractions/Outbox/OutboxMessageDto.cs` - the row as the port gives it
- `ResumeConstructor.Core.DAL/Outbox/OutboxStore.cs` - the adapter (140 lines, six public members, one private mapping method)
- `ResumeConstructor.Core.DAL/DalRegistration.cs` - `AddSingleton<IOutboxStore, OutboxStore>()` beside the status reader, two usings, and the summary of `AddDal` names the queue
- `ResumeConstructor.Core.DAL.Abstractions/docs/README.md` - a folder table (`Persistence/`, `Account/`, `Outbox/`) and the two promises of the queue port
- `ResumeConstructor.Core.IntegrationTests/Outbox/OutboxStoreTests.cs` - twelve tests

## Decisions Made

- **The answer of `FindDueAsync`.** `IReadOnlyList<OutboxMessageDto>`. The adapter reads the entities without tracking and maps them to DTOs by hand, with the constructor.
- **The order.** By due time and then by id. The plan names both; the second makes a limited answer the same on every call when several rows are due at one moment. `FindDueAsync_Count_LimitsTheAnswer` proves it with three rows due at the same time.
- **The due time of a given-back row.** The moment the caller gave, which lies in the past for the worker (its time minus the time-out), so the row is due at once. The test asserts the stored value.
- **What stays on a parked row.** The taken time and the attempts: they tell when the row was last tried and how often. Parking changes the state only.
- **Delete is by id only.** A sender that finished its e-mail removes the row even when the row was given back and taken again in the meantime: the e-mail was sent. Reschedule and park need the taken state, so a row that was deleted, parked or never taken is not revived by a late caller.
- **The moments of the tests.** The year 2100, not a date near today. A worker that reads the real clock (plans 18 and 21) therefore never finds a row of these tests due and never gives one back, whenever the tests run.
- **The race test.** One row, eight callers behind one gate (`TaskCompletionSource` with asynchronous continuations), `Task.WhenAll` for the answers. It takes under four seconds with the start of its host.

## Deviations from Plan

### Auto-fixed Issues

None. No bug, missing critical part or blocker came up.

### Small additions inside the plan's files

- `ParkAsync_TakenRow_IsNeverDueAgain` also asserts that taking the parked row answers false, that rescheduling it changes nothing, and that parking a pending row leaves it pending. The last two are the only proofs of the "taken rows only" filter of `RescheduleAsync` and `ParkAsync`.
- `FindDueAsync_PendingRows_ReturnsTheDueOnesOldestFirst` also asserts the account, the kind, the language and the attempts of the first listed row.
- The document of the ports project gets a row for `Account/` too. Its old text said that the project holds one port, which was already untrue; a table with two of the three folders would have been wrong in a new way. The row names only `IAccountStore` and `DocumentKind` and says nothing about the shape of the account port, which plan 11 changes in this wave.
- Each `test` commit holds what its tests compile against: the port members, the DTO, and in task 2 four members of the adapter that did nothing. Every one of these files is in the plan's list.

---

**Total deviations:** 0 auto-fixed, 4 small additions
**Impact on plan:** No file outside the plan's list changed. The port has the six members and the DTO the plan names. No scope creep.

## Issues Encountered

- **The name of the report option.** The first RED run ended with exit code 5 and ran no test: the test runner's JUnit option is `--report-xunit-junit`, not `--report-junit`. The run was repeated with the right option; that run is the RED evidence.
- **A static field that was never assigned.** The first form of the adapter cleared the taken time with a private static field of type `DateTimeOffset?`. It was replaced by a typed null in the two updates before the first build, so no rule was touched.

## Known and bounded

- **Delivery is at least once.** A worker that stops after the mail adapter accepted an e-mail and before the row was deleted leaves a taken row; `ReleaseExpiredAsync` gives it back after the time-out and the e-mail is sent a second time, with a fresh link. The plan accepts this as the lesser harm.
- **The race is proved as far as SQLite can.** SQLite lets one writer in at a time, so the eight callers are serialized by the database and the filter on the state decides. That two workers never take one row on PostgreSQL is proved in Phase 33, as the context of the phase says.
- **Nothing calls the port yet.** The worker of plans 18 and 21 is its first caller.

## Checks run

| Check | Result |
|-------|--------|
| Task 1 verify: `OutboxStoreTests` (six tests at that point) | 6 passed, 0 failed |
| Task 1: `TryTakeAsync_EightCallersAtOnce_ExactlyOneTakes` alone, ten runs in a row | 10 of 10 passed |
| Task 2 verify: `OutboxStoreTests`, `TimeConventionTests` | 16 passed, 0 failed |
| Plan verification on the committed tree: the same two classes | 16 passed, 0 failed |
| The race test alone on the committed tree, ten runs in a row | 10 of 10 passed |
| The architecture tests (the changed document, the new source files and folders, the test names; not named by the plan, one second) | 35 passed, 0 failed |
| grep: no `Microsoft.EntityFrameworkCore` in the two port files; no `NewAccountDto`, `IAccountStore`, `PostAsync` or `SignUpAsync` in the tests; no `SaveChangesAsync` in the adapter; `Outbox/` in the document | all as required |
| `git diff --name-only` over the plan's commits | the 6 files of the plan; no lock file, no project file, no package |

The whole backend suite, the Release build of the whole solution and the frontend checks were not run here; the caller runs them once at the end of the phase. No program was started besides the test runs, and none is left running.

## Threats of the plan

| Threat | How it is met |
|--------|---------------|
| T-02-29 one e-mail sent by two passes | The conditional take; `TryTakeAsync_EightCallersAtOnce_ExactlyOneTakes` and `TryTakeAsync_TakenRow_AnswersFalse` |
| T-02-30 a row stuck in the state taken | `ReleaseExpiredAsync`; its two tests |
| T-02-31 a row retried for ever | `ParkAsync`; `ParkAsync_TakenRow_IsNeverDueAgain`. The worker of plan 21 decides when to park |
| T-02-SC package installs | No package was installed; no project file and no lock file changed |

The plan adds no route, no setting and no table, so it opens no surface outside its threat register.

## For the owner

Nothing new. The one assumption of the plan stands as written: in the rare case of a crash between sending and deleting, one e-mail is sent twice.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- **Plans 18 and 21 (the worker).** Inject `IOutboxStore`; it is a singleton, so the worker needs no scope for it. One pass: `ReleaseExpiredAsync(now - timeOut)`, then `FindDueAsync(now, count)`, then for each row `TryTakeAsync(id, now)`; `false` means another taker has the row, skip it. After a send: `DeleteAsync(id)`. After a failure: the try just made is number `dto.Attempts + 1`; below the limit `RescheduleAsync(id, now + delay)`, at the limit `ParkAsync(id)`. Every moment comes from the worker's `TimeProvider`. Application references `DAL.Abstractions` already.
- **Tests of the worker.** Rows of a test are added through the context with `new OutboxMessage(...)`; a test host whose clock is the real one finds a row due only when its due time is not in the future.
- **Plan 15 (the DAL document).** `DAL/docs/README.md` is outside this plan's list and lags: its folder table has no row for `Outbox/`, and its Responsibility names one port and one adapter. Lines for it: `Outbox/` holds the queue entity `OutboxMessage`, its mapping, its state enum `OutboxState` and the adapter `OutboxStore`; `AddDal` registers `IOutboxStore` as a singleton; a change of a queue row is one conditional statement, never a read followed by a write.
- **The test documents.** `IntegrationTests/docs/README.md` and `src/backend/docs/testing.md` list the test folders by name and do not name `Outbox/` (nor `Account/` and `Mail/` in the second). Both are outside this plan's list.
- **Phase 33.** The order "by due time and then by id" compares ids as text on SQLite and as `uuid` on PostgreSQL; both orders agree for the ids the product makes (version 7, time first). The race test is the place for the PostgreSQL proof with two real writers.

## Self-Check: PASSED

- The 4 created files exist and the 2 changed files are in the diff of the plan's commits.
- Commits `c297a11`, `9c26641`, `07ada76` and `95a4da4` are ancestors of `HEAD`; the count from the recorded base is 4. Each task has its `test` commit before its `feat` commit.
- Every acceptance criterion of both tasks was run again on the committed tree and passed.
- No stub: the members that did nothing in the RED commit of task 2 are implemented in `95a4da4`, and the scan of the plan's files found no placeholder text.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
