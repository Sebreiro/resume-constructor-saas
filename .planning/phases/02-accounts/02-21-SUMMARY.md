---
phase: 02-accounts
plan: 21
subsystem: mail
tags: [mail, outbox, retry, backoff, parking, signal, hosted-service, health-check, logging]

requires:
  - phase: 02-accounts
    provides: "Plan 16: the queue port with RescheduleAsync and ParkAsync, the attempts counter and the parked state of a row"
  - phase: 02-accounts
    provides: "Plan 18: the hosted worker OutboxWorker, OutboxSender with its catch in TrySendAsync, MailOptions with MaxAttempts and RetryBaseDelay bound and checked, MailLog with the event ids 3000 to 3002"
  - phase: 02-accounts
    provides: "Plan 08: the local mail catcher and its registration AddMailCatcher"
provides:
  - "RetryDelay.For(attempts, baseDelay): the delay before the next try, the base delay doubled with each failed try and never above one hour"
  - "OutboxSender retries a failed e-mail: the row becomes pending with a later due time, and after Mail:MaxAttempts failed tries it is parked"
  - "Log event 3003 (error): a row was parked after its last try; the text of 3001 now says that the e-mail is tried again later"
  - "OutboxSignal (Notify, WaitAsync): the signal inside the process by which a use case tells the worker of a queued e-mail"
  - "OutboxWorker waits on the signal with Mail:PollInterval as the time-out, also before its first pass; it has no timer"
  - "SignUpService notifies the signal after a row was queued, for a new address and for a known one"
  - "MailCatcherHealthCheck: the health check mail, tagged non-critical, registered by AddMailCatcher"
  - "The test double ScriptedMailSender: a mail port that fails a given number of times and then keeps what it was given"
affects: [02-22, 02-23, 02-25, phase-34-real-mail]

actuals:
  tokens: 23082
  tasks: 3
  commits: 6
plan_head_before: 6e05b23a0f2335bd207e620e263568fbe5f243c3
plan_head_after: f59783dc50dd288237e67370f54319ffa974a971

tech-stack:
  added: []
  patterns:
    - "A failed send is handled in two steps: the row is taken first, only compose and send stand inside the catch, and the catch reschedules or parks the row; a failure of the queue itself ends the pass"
    - "A signal inside the process is one TaskCompletionSource that is swapped after a wait ended by it; the time-out of a wait runs through Task.WaitAsync on the injected TimeProvider"
    - "A use case notifies the signal only after the port answered that a row was stored"
    - "A health check of an adapter is registered by the adapter's own project, with its name and its tag as internal constants of the check, and returns no description, exception or data"
    - "A test reaches an internal type of the application layer by its name through reflection, because the test project does not reference that layer"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/RetryDelay.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/OutboxSignal.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/MailCatcherHealthCheck.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ScriptedMailSender.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Mail/OutboxSignalTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/OutboxSender.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/OutboxWorker.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailLog.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/MailCatcherRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs
    - src/backend/docs/code-architecture.md

key-decisions:
  - "The delay before the next try is the base delay doubled with each failed try, and never above one hour"
  - "The try that fails is counted as attempts before the take plus one; the row is parked when that count reaches Mail:MaxAttempts"
  - "Only compose and send stand inside the catch of a failed send; a failure of take, reschedule, park or delete ends the pass with the warning 3000"
  - "A parked row is logged once as an error (3003) with the row id, the kind and the type name of the failure"
  - "The signal keeps a notification until the next wait and counts several as one; it holds no row, account or address"
  - "The worker waits before every pass, also the first, so a host runs no pass at its start"
  - "A sign-up notifies the signal only when a row was stored; a sign-up that queued nothing notifies nobody"
  - "The mail check is non-critical: a folder that cannot be made degrades /health with 200 and never fails it"
  - "The tests reach RetryDelay, OutboxSender and OutboxSignal by reflection, because the project file of the tests is outside the plan's list"

patterns-established:
  - "The event ids of the mail feature are constants of MailLog: 3000, 3001, 3002, 3003"
  - "A later use case that queues an e-mail calls OutboxSignal.Notify() after QueueMailAsync answered true"
  - "The product host registers exactly two health checks: database (critical) and mail (non-critical)"

requirements-completed: [ACCT-02, ACCT-05]

coverage:
  - id: D1
    description: "A send that fails makes the row pending with a due time of now plus a delay that doubles with each try from Mail:RetryBaseDelay, and the row is not sent before that time"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#For_AttemptsOneToFour_DoublesTheBaseDelay"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#For_ManyAttempts_IsNeverAboveOneHour"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_SendFails_MakesTheRowPendingWithALaterDueTime"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_BeforeTheDueTime_DoesNotTryAgain"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_AfterTheDueTime_TriesAgainWithADoubledDelay"
        status: pass
    human_judgment: false
  - id: D2
    description: "After Mail:MaxAttempts failed tries the row is parked, no pass finds it again, and one log entry names the row and the kind"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_LastTryFails_ParksTheRow"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_ParkedRow_IsNeverSent"
        status: pass
    human_judgment: false
  - id: D3
    description: "A row taken by a worker that died is given back after Mail:TakeTimeout and is then sent; a row taken within the time-out is left alone"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_RowTakenBeforeTheTimeout_IsGivenBackAndSent"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_RowTakenWithinTheTimeout_IsLeftAlone"
        status: pass
    human_judgment: false
  - id: D4
    description: "A send that succeeds after failures deletes the row, and exactly one e-mail was handed over for it"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_SendWorksOnTheThirdTry_DeletesTheRowAfterOneMail"
        status: pass
    human_judgment: false
  - id: D5
    description: "A failed try or a parked row is logged with the row id, the kind and the type name of the failure only: no address, token or exception text"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs#RunAsync_FailedTry_LogsNoAddressTokenOrExceptionText"
        status: pass
    human_judgment: false
  - id: D6
    description: "The signal ends a wait by a notification that came before or during it, counts several as one, ends a wait without one at its time-out, and a cancelled wait throws"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxSignalTests.cs (WaitAsync_NotifiedBefore_ReturnsAtOnce, WaitAsync_NotifiedWhileWaiting_Returns, WaitAsync_NeverNotified_ReturnsAfterTheTimeout, WaitAsync_NotifiedTwiceBefore_WakesOnce, WaitAsync_Cancelled_Throws)"
        status: pass
    human_judgment: false
  - id: D7
    description: "With a poll time of one hour the e-mail of a sign-up leaves at once, for a new address and for a known one"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxSignalTests.cs#SignUp_PollIntervalOneHour_SendsTheMailAtOnce"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxSignalTests.cs#SignUp_KnownAddress_AlsoSendsAtOnce"
        status: pass
    human_judgment: false
  - id: D8
    description: "The worker waits before every pass, also the first: a host that finds a queued row at its start sends it only after its first wait ended"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxSignalTests.cs#Start_RowLeftByAnEarlierHost_IsNotSentBeforeTheFirstWaitEnds"
        status: pass
    human_judgment: false
  - id: D9
    description: "Without a signal the worker still polls at Mail:PollInterval: the hosts of OutboxWorkerTests, which poll every 100 ms, still send their e-mails"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs (11 of 12 pass; the twelfth is the test this plan's rule makes wrong, see Issues Encountered)"
        status: pass
    human_judgment: false
  - id: D10
    description: "The mail catcher has a health check named mail, tagged non-critical: a folder that cannot be made turns /health Degraded with 200 and never Unhealthy, and the body names no folder"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_RealHost_ReportsTheMailCheckAsHealthy"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_MailFolderCannotBeMade_Returns200Degraded"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#HealthChecks_OfTheProductHost_CarryExactlyOneOfTheTwoTags"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_FailingCheck_SendsOnlyStatusesAndDurations"
        status: pass
    human_judgment: false

duration: 7h 47min wall clock, with a stop by a usage limit inside it
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 21: Mail retries, parking, the signal and the health check Summary

**A failed e-mail is tried again with a delay that doubles from `Mail:RetryBaseDelay` and is parked after
`Mail:MaxAttempts` tries; a sign-up wakes the mail worker through a signal inside the process, so its e-mail
leaves at once; and the mail catcher reports its health as the non-critical check `mail`.**

## Read this first

One test outside this plan's file list is red, and it is red because of a rule of this plan:
`OutboxWorkerTests.Worker_SendThatFails_LogsAWarningAndLeavesTheRowTaken`. It asserts that a failed row stays
taken, which was the rule of plan 18. This plan's first must-have makes such a row pending with a later due
time. The file `Mail/OutboxWorkerTests.cs` is not in the plan's list, so it was not changed. The exact change is
under [Issues Encountered](#issues-encountered). Until it is made, the full backend test run has this one
failure.

## Performance

- **Duration:** 7 h 47 min of wall clock, from the start to the last check. A stop by a usage limit lies inside
  it; the working time was far shorter and was not measured.
- **Started:** 2026-12-31T03:42:44Z
- **Completed:** 2026-12-31T11:29:52Z
- **Tasks:** 3
- **Files changed:** 16 (6 created, 10 changed), all of them in the plan's list

## Accomplishments

- A send that fails no longer leaves its row taken. The sender takes the row, and when compose or send fails it
  gives the row a due time of now plus `RetryDelay.For(failedTries, Mail:RetryBaseDelay)`: 30 s, 60 s, 120 s,
  240 s with the default, and never more than one hour. The warning 3001 now says that the e-mail is tried again
  later.
- After `Mail:MaxAttempts` failed tries the row is parked. No pass finds it again, and the error 3003 names the
  row id, the kind and the type name of the failure, with no address, token or text of the failure.
- A send that works after failures deletes the row, and one e-mail was handed over for it.
- `OutboxSignal` is the signal inside the process. `Notify()` ends a running wait, or the next one at once;
  several notifications count as one. `WaitAsync(timeout, cancellationToken)` answers true for a notification
  and false for the time-out, and its time-out runs on the injected `TimeProvider`.
- `OutboxWorker` has no timer. It waits on the signal with `Mail:PollInterval` as the time-out before every
  pass, also the first, so the poll remains and a host runs no pass at its start.
- `SignUpService` notifies the signal after a row was stored: for a new account, and for the owner of a known
  address when the port answered that it queued the e-mail.
- `MailCatcherHealthCheck` resolves the folder of the catcher, makes it when it is missing and answers Healthy;
  an input-output or access error is Unhealthy with no description, exception or data. `AddMailCatcher`
  registers it as `mail` with the tag `non-critical`, so a failing mail adapter gives `/health` 200 Degraded.
- The documents follow: the application document (retry, parking, event ids, the signal and the wait of the
  worker), the catcher's document (the check), and the code architecture (the second dependency with a check,
  why it is non-critical, and `Integration.MailCatcher` as the first integration project in the layer graph).

## Task Commits

1. **Task 1: retry with a growing delay, and parking**
   - `b1027d6` test(02-21): add failing tests for mail retries, parking and take-back (RED)
   - `0dc06e2` feat(02-21): retry a failed e-mail with a growing delay and park it after the last try (GREEN)
2. **Task 2: the signal inside the process**
   - `6f288ba` test(02-21): add failing tests for the signal between a use case and the mail worker (RED)
   - `315f9a0` feat(02-21): send a queued e-mail at once through a signal inside the process (GREEN)
3. **Task 3: the health check of the mail catcher**
   - `12fcd86` test(02-21): add failing tests for the health check of the mail catcher (RED)
   - `f59783d` feat(02-21): report the health of the mail catcher as a non-critical check (GREEN)

## TDD evidence

| Task | RED run | Target test | Verdict of the evidence check | GREEN run |
|------|---------|-------------|-------------------------------|-----------|
| 1 | 14 cases, 11 failed, 3 passed, exit 2 | `OutboxRetryTests.RunAsync_SendFails_MakesTheRowPendingWithALaterDueTime` | `RED_EVIDENCE_OK` (`target_test_failed`) | 14 of 14 pass |
| 2 | 8 cases, 8 failed, exit 2 | `OutboxSignalTests.SignUp_PollIntervalOneHour_SendsTheMailAtOnce` | `RED_EVIDENCE_OK` (`target_test_failed`) | 8 of 8 pass |
| 3 | 12 cases, 4 failed, 8 passed, exit 2 | `HealthEndpointTests.GetHealth_MailFolderCannotBeMade_Returns200Degraded` | `RED_EVIDENCE_OK` (`target_test_failed`) | 12 of 12 pass |

- Task 1, what the failures meant: the five cases of `RetryDelay.For` failed on the lookup of the missing type,
  and six behaviour cases failed on their assertions (the row was taken and not pending or parked, the count of
  calls of the mail port, no entry 3003, the row not deleted). The three passing cases describe behaviour that
  plan 18 already had: no second try before the due time, and the two cases of the take time-out.
- Task 1, a weak test found by the RED run and fixed before the commit: `RunAsync_SendWorksOnTheThirdTry_…`
  passed without the implementation in a first run, because the test moved the clock one hour between two
  passes, so the take time-out gave the row back. The clock now moves two minutes, less than the time-out of
  five minutes and more than the delays; the test then failed as intended.
- Task 2, what the failures meant: six cases failed on the lookup of the missing type `OutboxSignal`, and the
  two sign-up cases failed on their assertion, because no e-mail was caught within five seconds on a host that
  polls once an hour.
- Task 3, what the failures meant: the two new cases found no check `mail` (status null, overall Healthy), and
  the two changed cases found one registered check where two were expected. The eight passing cases are the
  existing proofs that do not name the checks.
- No build, discovery or fixture fault in a RED run. The records are under `.gsd/tdd-evidence/02-21/`, which git
  ignores.

## Files Created/Modified

Created:

- `ResumeConstructor.Core.Application/Mail/RetryDelay.cs`: the delay as one pure function.
- `ResumeConstructor.Core.Application/Mail/OutboxSignal.cs`: the signal.
- `ResumeConstructor.Core.Integration.MailCatcher/MailCatcherHealthCheck.cs`: the health check.
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/ScriptedMailSender.cs`: the test double.
- `ResumeConstructor.Core.IntegrationTests/Mail/OutboxRetryTests.cs`: 11 tests, 14 cases.
- `ResumeConstructor.Core.IntegrationTests/Mail/OutboxSignalTests.cs`: 8 tests.

Changed:

- `ResumeConstructor.Core.Application/Mail/OutboxSender.cs`: take first, catch only compose and send,
  reschedule or park.
- `ResumeConstructor.Core.Application/Mail/OutboxWorker.cs`: the wait on the signal in place of the timer.
- `ResumeConstructor.Core.Application/Mail/MailLog.cs`: event 3003, the new text of 3001.
- `ResumeConstructor.Core.Application/Mail/MailRegistration.cs`: the signal as a singleton.
- `ResumeConstructor.Core.Application/Account/SignUpService.cs`: the notification after a queued row.
- `ResumeConstructor.Core.Application/docs/README.md`
- `ResumeConstructor.Core.Integration.MailCatcher/MailCatcherRegistration.cs`: the registration of the check.
- `ResumeConstructor.Core.Integration.MailCatcher/docs/README.md`
- `ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs`: two new tests, two changed.
- `src/backend/docs/code-architecture.md`

All paths but the last are below `src/backend/resume-constructor-core/`.

## Decisions Made

- **The count of tries.** `OutboxMessageDto.Attempts` is the count before the take, so the try that fails is
  `Attempts + 1`. The row is parked when that count reaches `Mail:MaxAttempts`; with the default of five, the
  fifth failure parks the row.
- **The narrow catch.** Only compose and send stand inside the catch. Before this plan a failure of the take or
  of the delete was also logged as 3001. Now a failure of the queue itself (take, reschedule, park, delete) ends
  the pass with the warning 3000, and the next pass starts over. A row that was sent and could not be deleted
  stays taken and comes back after `Mail:TakeTimeout`, so an e-mail leaves at least once.
- **The cancellation filter.** A cancellation caused by the stop of the host is not a failed try: the catch lets
  it through, and the row stays taken until the time-out gives it back.
- **The signal without a lock.** The signal holds one `TaskCompletionSource`, completed by `Notify` and swapped
  by the wait that it ended. A notification that falls between the end of a wait and the swap is not kept, and
  that loses nothing: the caller stored its row before it notified, and the pass that follows the wait finds
  the row.
- **No bound for `Mail:PollInterval`.** `MailOptionsValidator.cs` is not in the plan's list, so no lower or
  upper bound was added. The browser run's 200 ms keeps working. A value above about 49.7 days is refused by the
  wait at run time, as it was by the timer before.
- **The check makes the folder.** The health check makes the folder when it is missing, as the plan says, so a
  host that never sent an e-mail has the folder after its first `/health` call.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The tests reach the application layer by reflection**

- **Found during:** Task 1
- **Issue:** The plan's tests call `RetryDelay.For`, `OutboxSender.SendDueAsync` and `OutboxSignal` directly.
  The test project does not reference `ResumeConstructor.Core.Application`, transitive references are off, and
  neither the project file nor the list of references in the test project's document is in the plan's list.
- **Fix:** The tests load the assembly by name and call the internal members through reflection. A missing type
  fails the test with a text that names it.
- **Files modified:** `Mail/OutboxRetryTests.cs`, `Mail/OutboxSignalTests.cs`
- **Commits:** `b1027d6`, `6f288ba`

**2. [Rule 1 - Bug] A test that passed without the implementation**

- **Found during:** Task 1, the first RED run
- **Issue:** `RunAsync_SendWorksOnTheThirdTry_DeletesTheRowAfterOneMail` passed before the retry existed,
  because one hour between two passes let the take time-out give the row back.
- **Fix:** Two minutes between two passes.
- **Files modified:** `Mail/OutboxRetryTests.cs`
- **Commit:** `b1027d6`

### Parts of the plan that were not done as written

**3. The folder helper shared by the catcher and its check**

- **The plan:** the check resolves the folder through "the same private helper, moved to one internal place of
  the project so both use it".
- **What is there:** the catcher has no helper; it resolves the folder in one expression inside `SendAsync`. To
  share it, `LocalMailCatcher.cs` has to change, and that file is not in the plan's list. The check holds the
  same one expression, `Path.GetFullPath(path: options.Folder, basePath: environment.ContentRootPath)`.
- **What is left:** one internal method, for example on `MailCatcherOptions`, called by both. It needs
  `LocalMailCatcher.cs` and `MailCatcherOptions.cs`.

**4. The criterion "`OutboxWorkerTests` pass unchanged"**

- It cannot hold together with the first must-have. See [Issues Encountered](#issues-encountered).

### Small additions inside the plan's files

- `code-architecture.md`: the sentence above the layer graph said that the integration projects do not exist
  yet. It now names the integrations and the catcher, and says that only the domain project does not exist yet.
- `OutboxSignalTests` has a bounded wait of its own for a count of caught e-mails (five seconds), because the
  known-address test waits for the second e-mail of one recipient.

## Issues Encountered

**The red test `OutboxWorkerTests.Worker_SendThatFails_LogsAWarningAndLeavesTheRowTaken`**

- **Failure:** `row.State should be OutboxState.Taken but was OutboxState.Pending`.
- **Why:** the test states the rule of plan 18, that a failed row stays taken. This plan replaces that rule.
- **Why it is not fixed here:** `Mail/OutboxWorkerTests.cs` is not in the plan's list.
- **The fix, for the plan or the person that owns the file:**
  - rename the test, for example to `Worker_SendThatFails_LogsAWarningAndMakesTheRowPending`;
  - assert `row.State` is `OutboxState.Pending`, `row.Attempts` is 1 and `row.TakenAt` is null. The row is
    rescheduled before the entry 3001 is written, so a read after the entry is safe;
  - change its summary and the sentence of the class summary that says a failed row stays taken.
- **Effect on the checks:** the verify commands of Task 1 and Task 2 name `OutboxWorkerTests` and so end with
  exit code 2, with this one failure and no other.

## Checks run

Only the tests the plan names were run. The full backend suite, the frontend checks and the browser tests were
not run.

| Check | Result |
|-------|--------|
| Branch and base of the worktree | pass: `worktree-agent-add33ff2e48c71c3a` on `6e05b23` |
| Task 1 verify: `OutboxRetryTests`, `OutboxWorkerTests`, `OutboxStoreTests` | 38 cases, 37 pass, 1 fail (the known one), exit 2 |
| Task 2 verify: `OutboxSignalTests`, `OutboxWorkerTests`, `OutboxRetryTests`, `SignUpTests`, `SignUpKnownAddressTests` | 44 cases, 43 pass, 1 fail (the known one), exit 2 |
| Task 3 verify, first run: `HealthEndpointTests`, `LocalMailCatcherTests` | 29 cases, 29 pass, exit 0 |
| Task 3 verify, second run: architecture tests of the namespaces `Documentation` and `Projects` | 15 cases, 15 pass, exit 0 |
| All eight named classes once more on the final tree | 85 cases, 84 pass, 1 fail (the known one), exit 2 |
| The three RED evidence records | `RED_EVIDENCE_OK` each |
| Build of the test run, Release, with the analyzers | no error |
| `OutboxWorker.cs` names no timer and no `TimeProvider`; it waits only through the signal | pass, by search |
| `OutboxSignal.cs` has no field or parameter of a row, an account or an address | pass, by search |
| `MailLog.cs`: the event ids 3000 to 3003, each used once | pass, by search |
| `RetryDelay.cs` names no clock and no settings class | pass, by search |

## Threat register

| Threat | Mitigation in the code | Proof |
|--------|------------------------|-------|
| T-02-63 a failing adapter makes the worker spin | the growing delay and parking | `RunAsync_BeforeTheDueTime_DoesNotTryAgain`, `RunAsync_LastTryFails_ParksTheRow`, `RunAsync_ParkedRow_IsNeverSent` |
| T-02-64 an exception text with an address in a log | 3001 and 3003 hold the type name of the failure only | `RunAsync_FailedTry_LogsNoAddressTokenOrExceptionText` |
| T-02-65 a failing mail adapter takes `/health` to 503 | the check is `non-critical` | `GetHealth_MailFolderCannotBeMade_Returns200Degraded` |
| T-02-66 `/health` names the mail folder or an error | the result has no description, exception or data | `GetHealth_FailingCheck_SendsOnlyStatusesAndDurations`, and the new test asserts that the body does not name the blocking file |
| T-02-SC package installs | no package was installed | the lock files are unchanged |

No new surface outside the threat model. `/health` now touches the file system at each call: it makes the
configured folder when it is missing. The path comes from the configuration only.

## Files outside the plan's list that now lag

- `src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md`, lines 56 and 57: the
  paragraph "The worker does not exist yet: this record states what it must hold to. The change that builds the
  worker removes this paragraph." The worker exists since plan 18. The record is not in this plan's list, so
  the paragraph is still there and has to be removed.
- `ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs`: the red test above and the sentence of
  the class summary about a row that stays taken.
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs`, the comment of the constant
  `MailPollInterval`: it says that the worker of a test host runs no pass by time. That is still true, and it
  no longer says the whole: a sign-up through the route now starts a pass on every test host.
- `ResumeConstructor.Core.IntegrationTests/docs/README.md`: it does not name `ScriptedMailSender` and the two
  new test files, and the sentence "`Mail/` holds the tests of the catcher itself" is too narrow.
- `ResumeConstructor.Core.Integration.MailCatcher/LocalMailCatcher.cs` and `MailCatcherOptions.cs`: the shared
  folder helper, deviation 3.

## Not recorded in the shared ledgers

`STATE.md`, `ROADMAP.md`, `REQUIREMENTS.md` and `.planning/WINDOWS.md` were not changed: they are shared with
the plan that runs at the same time, and the run's coordinator updates them after the merge. ACCT-02 and
ACCT-05 are shared with later plans of the phase and stay open there.

## Known Stubs

None. No placeholder, no empty value that reaches an answer, no skipped test.

## For the owner

Nothing that only a person can do. Two choices are waiting for whoever plans the next change:

- whether the test project gets a reference to the application layer (its project file and the list item in
  its document), so the three new test files can call the internal types directly;
- whether `Mail:PollInterval` gets an upper bound in `MailOptionsValidator`.

## User Setup Required

None.

## Next Phase Readiness

- Plans 23 and 25 (send again, forgot password): take `OutboxSignal` in the constructor of the use case and
  call `Notify()` after `QueueMailAsync` answered true, as `SignUpService` does. A call that queued nothing
  must not notify.
- A test host still polls once an hour, and a sign-up through the route now sends its e-mail at once and
  deletes the row. A test that asserts on stored queue rows must queue through `IAccountStore.QueueMailAsync`
  or through `TestAccounts.AddStoredAsync`, and not through a route that queues.
- A test that needs a failing mail port registers `ScriptedMailSender` as the `IMailSender` of its host;
  `ScriptedMailSender.Always` makes every send fail.
- The real mail adapter of a later phase brings its own health check with the name `mail` in place of the
  catcher's, or a name of its own, and the tag `non-critical`.
- Open from this plan: the red test in `OutboxWorkerTests`, the paragraph of record 0006, and the shared folder
  helper of the catcher.

## Self-Check: PASSED

- The 16 files of the lists above exist in the worktree.
- The six commits `b1027d6`, `0dc06e2`, `6f288ba`, `315f9a0`, `12fcd86` and `f59783d` are ancestors of HEAD.
- `commits: 6` is the count of `git rev-list` from `plan_head_before` to `plan_head_after`.
