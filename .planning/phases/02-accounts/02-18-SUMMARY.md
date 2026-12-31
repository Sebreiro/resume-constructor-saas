---
phase: 02-accounts
plan: 18
subsystem: mail
tags: [mail, outbox, hosted-service, background-worker, options, embedded-resources, logging, links]

requires:
  - phase: 02-accounts
    provides: "Plan 08: the mail port IMailSender with MailMessageDto in Integration.Abstractions, and the local mail catcher that writes each e-mail as one file"
  - phase: 02-accounts
    provides: "Plan 11: the account port IAccountStore (FindByIdAsync, QueueMailAsync, CreateEmailVerificationTokenAsync, CreatePasswordResetTokenAsync)"
  - phase: 02-accounts
    provides: "Plan 12: the queue port IOutboxStore (FindDueAsync, TryTakeAsync, ReleaseExpiredAsync, DeleteAsync) and OutboxMessageDto"
provides:
  - "The hosted worker OutboxWorker: one pass of OutboxSender at each tick of a timer with the poll time Mail:PollInterval, the first tick one poll time after the start"
  - "OutboxSender: one pass gives back expired rows, takes up to twenty due rows, composes, sends through the mail port and deletes"
  - "MailComposer, MailTexts, MailLinkBuilder: the three e-mails as plain text in English and Spanish, with links built from App:PublicAddress only"
  - "The settings classes MailOptions and PublicAddressOptions with their validators: a host without the public address or the sender does not start"
  - "MailLog with the event ids 3000, 3001 and 3002"
  - "The reference of Application to Integration.Abstractions (project file, three lock files, the list item of Application's document)"
affects: [02-16, 02-17, 02-19, 02-20, 02-21, 02-22, phase-34-real-mail]

actuals:
  tokens: 28088
  tasks: 2
  commits: 4
plan_head_before: 0284f0829208b4caf84d06a70b8012326017f86c
plan_head_after: ddcf0a2d5d1b55a7a3d93cfb17a1e9beae91c81a

tech-stack:
  added: []
  patterns:
    - "A hosted worker waits on a PeriodicTimer driven by the injected TimeProvider and opens one scope for each pass; the banned scope factory carries a SuppressMessage with its reason on the constructor, the field and the one method"
    - "A failure inside a background loop is caught by a filter that lets through only a cancellation caused by the stop token"
    - "A log line of a failed send names the type of the failure and leaves out its text"
    - "Texts of e-mails are JSON files embedded in the assembly, read once at the start; every file must hold every text"
    - "A test that reads a sent e-mail sets Mail:PollInterval to 100 ms on its own host; every other test host keeps one hour, so its worker runs no pass"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/PublicAddressOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/PublicAddressOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailTexts.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/Texts/en.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/Texts/es.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailLinkBuilder.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailComposer.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/OutboxSender.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/OutboxWorker.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailLog.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/MailRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Mail/MailSettingsTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ResumeConstructor.Core.Application.csproj
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/packages.lock.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/packages.lock.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/packages.lock.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ApplicationRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md

key-decisions:
  - "The language of an e-mail is found by an exact match that ignores case, and falls back to English; a region subtag such as es-MX is not cut down to es"
  - "The token is escaped when it is put into a link, although the tokens of today hold only letters, digits, hyphens and underscores"
  - "A row whose account is gone is deleted without an e-mail"
  - "The line of a failed send (3001) holds the id of the row, the kind and the type of the failure, and not the failure itself, because the failure of a mail adapter can name the recipient"
  - "The line of a sent e-mail (3002) is written after the mail port took the e-mail and before the row is deleted"
  - "A failed row stays taken and comes back after Mail:TakeTimeout; Mail:MaxAttempts and Mail:RetryBaseDelay are bound and checked but not read until plan 21"

patterns-established:
  - "OutboxWorker is the one place of the application layer that opens a scope"
  - "The event ids of the mail feature are constants of MailLog: 3000, 3001, 3002"

requirements-completed: [ACCT-02, ACCT-05]

coverage:
  - id: D1
    description: "After a sign-up the worker sends one verification e-mail to the address of the account, from the sender of the settings, with one link that starts with the public address, holds the account id and ends with a token"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#SignUp_NewAccount_SendsTheVerificationMail"
        status: pass
    human_judgment: false
  - id: D2
    description: "The e-mail is in the language of the queue row, English or Spanish, and in English for any other language"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#SignUp_InSpanish_SendsTheSpanishText"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#SignUp_LanguageWithoutTexts_SendsTheEnglishText"
        status: pass
    human_judgment: false
  - id: D3
    description: "The reset e-mail links to the reset page with the id and a token in the fragment; the notice of an existing account links to the sign-in and the forgot-password page and holds no token"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#QueuedRow_ResetPassword_SendsALinkToTheResetPage"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#QueuedRow_AccountExists_SendsTheNoticeWithoutAToken"
        status: pass
    human_judgment: false
  - id: D4
    description: "A link is built from App:PublicAddress and never from a header of a request; the id and the token stand in the fragment, never in the path or the query; a trailing slash of the setting is dropped"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#SignUp_RequestWithAnotherHostHeader_StillLinksToThePublicAddress"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#Link_AnyKind_KeepsTheTokenOutOfPathAndQuery"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/MailSettingsTests.cs#CreateClient_PublicAddressWithATrailingSlash_Starts"
        status: pass
    human_judgment: false
  - id: D5
    description: "A sent row is deleted, and no log entry of the host holds the recipient, a token, the text token= or the public address"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#SentRow_AfterTheMail_IsDeleted"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#Worker_AfterSending_LoggedNoAddressTokenOrLink"
        status: pass
    human_judgment: false
  - id: D6
    description: "A host without App:PublicAddress, with a public address that is not an absolute http or https address without path, query and fragment, without a sender address, or with a poll time of zero does not start and names the setting"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/MailSettingsTests.cs (5 tests, 10 cases)"
        status: pass
    human_judgment: false
  - id: D7
    description: "A pass or a send that fails is a warning (3000, 3001) and the worker goes on; a failed row stays taken; a host whose database is not ready keeps running"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#Worker_PassThatFails_LogsAWarningAndGoesOn"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#Worker_SendThatFails_LogsAWarningAndLeavesTheRowTaken"
        status: pass
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*DatabaseStartupTests\" \"*ServiceStatusEndpointTests\""
        status: pass
    human_judgment: false
  - id: D8
    description: "The worker of a default test host runs no pass by time: a queued row stays stored, pending and never taken; the classes that assert on stored queue rows pass with the worker registered"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/OutboxWorkerTests.cs#DefaultTestHost_QueuedRow_StaysStored"
        status: pass
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*AccountStoreTests\" \"*OutboxStoreTests\" \"*TimeConventionTests\" \"*SignUpTests\""
        status: pass
    human_judgment: false
  - id: D9
    description: "Application references Integration.Abstractions, its document allows it, and OutboxWorker.cs is the only file of Application that names IServiceScopeFactory, each use with its recorded reason"
    requirement: ACCT-02
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Projects ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Sources (22 tests)"
        status: pass
      - kind: other
        ref: "grep of ResumeConstructor.Core.Application for IServiceScopeFactory: two lines, both in Mail/OutboxWorker.cs; three SuppressMessage attributes with a Justification"
        status: pass
    human_judgment: false
  - id: D10
    description: "The wording of the three e-mails in English and Spanish"
    verification: []
    human_judgment: true
    rationale: "The wording is a draft (.planning/QUESTIONS.md, row 34); only the owner can accept the texts a user reads"

duration: 23min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 18: The mail worker Summary

**One hosted worker of the application layer sends each queued e-mail through the mail port, in English or
Spanish, with a link built from `App:PublicAddress` that holds the account id and a fresh token in its fragment;
a host without the public address or the sender does not start.**

## Performance

- **Duration:** 23 min
- **Started:** 2026-12-31T03:12:30Z
- **Completed:** 2026-12-31T03:35:00Z
- **Tasks:** 2
- **Files changed:** 21 (15 created, 6 changed)

## Accomplishments

- A sign-up now leads to one caught e-mail. The worker takes the queue row, finds the account, makes the token
  of the kind, composes the plain text in the language of the row, hands it to the mail port and deletes the row.
- The three e-mails exist in English and Spanish as embedded JSON files: verify your address, set a new password,
  you already have an account. The third holds two links and no token. Any other language gets English.
- Links come from `App:PublicAddress` only. The id and the token stand in the fragment:
  `/verify-email#id=…&token=…` and `/reset-password#id=…&token=…`; the notice links to `/sign-in` and
  `/forgot-password`.
- The settings are checked at the start: `App:PublicAddress` must be an absolute http or https address without
  path, query and fragment; `Mail:SenderName`, `Mail:SenderAddress` must be set; `Mail:PollInterval`,
  `Mail:MaxAttempts`, `Mail:RetryBaseDelay` and `Mail:TakeTimeout` must be greater than zero. An error names the
  setting and never its value.
- The worker waits one poll time before its first pass. A pass that fails is the warning 3000, a send that fails
  is the warning 3001, and the worker goes on. A sent e-mail is the line 3002 with the id of the row and the kind.
- Application references `Integration.Abstractions`; its document lists the reference, the folder `Mail/`, the
  rules of the links, the texts, the event ids and the one exemption for the scope of the worker.

## Task Commits

1. **Task 1: the settings, the texts, the links and the composer**
   - `218e179` test(02-18): add failing tests for the mail settings (RED)
   - `c364d52` feat(02-18): add the mail settings, the texts, the links and the composer (GREEN)
2. **Task 2: the sender, the worker and the proofs on the caught file**
   - `adfa883` test(02-18): add failing tests for the mail worker (RED)
   - `ddcf0a2` feat(02-18): add the mail worker that sends the queued e-mails (GREEN)

## TDD evidence

| Task | RED run | Target test | Verdict of the evidence check | GREEN run |
|------|---------|-------------|-------------------------------|-----------|
| 1 | 10 cases, 9 failed, 1 passed, exit 2 | `MailSettingsTests.CreateClient_ProductionWithoutPublicAddress_FailsAndNamesTheSetting` | `RED_EVIDENCE_OK` (`target_test_failed`) | 12 passed with `HostProcessTests` |
| 2 | 12 cases, 11 failed, 1 passed, exit 2 | `OutboxWorkerTests.SignUp_NewAccount_SendsTheVerificationMail` | `RED_EVIDENCE_OK` (`target_test_failed`) | 12 passed |

- Task 1, what the failures meant: each failing case expected the host to refuse its start and got a host that
  started, because no settings class existed. The one passing case is the host that must start.
- Task 2, what the failures meant: nine cases ended in the planned wait for a caught e-mail with a
  `TimeoutException`, and two failed on their assertion about the log entry and the state of the row, because no
  worker existed. The one passing case is the guard that a default test host runs no pass.
- No build, discovery or fixture fault in either RED run. The records are under `.gsd/tdd-evidence/02-18/`, which
  git ignores.

## Files Created/Modified

Created in `src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/`:

- `MailOptions.cs`, `MailOptionsValidator.cs` - the section `Mail` and its checks
- `PublicAddressOptions.cs`, `PublicAddressOptionsValidator.cs` - the section `App` and the form of the address
- `Texts/en.json`, `Texts/es.json` - the texts; keys `verifyEmail`, `resetPassword`, `accountExists`, each with
  `subject` and `body`
- `MailTexts.cs` - reads the embedded files once; `LanguageFor`, `Subject`, `Body`
- `MailLinkBuilder.cs` - `VerifyEmail`, `ResetPassword`, `SignIn`, `ForgotPassword`
- `MailComposer.cs` - `ComposeAsync(message, account, cancellationToken)`; null when the account is gone
- `OutboxSender.cs` - `SendDueAsync(cancellationToken)`, one pass
- `OutboxWorker.cs` - the hosted worker
- `MailLog.cs` - 3000, 3001, 3002
- `MailRegistration.cs` - `AddMail`

Created in `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Mail/`:

- `MailSettingsTests.cs` - 5 tests, 10 cases
- `OutboxWorkerTests.cs` - 12 tests

Changed:

- `ResumeConstructor.Core.Application.csproj` - the project reference and the embedded texts
- `packages.lock.json` of Application, CompositionRoot and IntegrationTests - the new project reference only
- `ApplicationRegistration.cs` - calls `AddMail`
- `ResumeConstructor.Core.Application/docs/README.md` - the folder, the reference, the rules

## Decisions Made

- **Language.** The lookup is an exact match that ignores case, with English as the fallback. A region subtag is
  not cut down: the account stores `en` or `es` today.
- **Token in a link.** The token is escaped when the link is built. The tokens of today need no escaping; the
  escape keeps a link whole if the form of a token changes.
- **Public address.** The check follows the plan: absolute, http or https, no path, no query, no fragment. An
  address with a user name is not refused. The builder keeps only the scheme, the host and the port.
- **Account gone.** A row whose account is not found, or whose token cannot be made because the account went
  between the two calls, is deleted without an e-mail.
- **A kind without an e-mail.** The composer throws for it. The row is logged with 3001, stays taken and comes
  back after every time-out until plan 21 parks it. No code path queues such a kind today.
- **What 3001 holds.** The id of the row, the kind and the full name of the type of the failure. The plan asks
  for the id and the kind; the type is added so the line is of use, and the text of the failure is left out.
- **Order of a row.** Take, find the account, compose, send, write 3002, delete. An e-mail whose delete failed
  is sent again after the time-out: delivery is at least once, as record 0006 states.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The line of a failed send does not hold the failure itself**
- **Found during:** Task 2
- **Issue:** A source-generated log line that gets the exception writes its text. The failure of a mail adapter
  can name the recipient, which no log may hold (T-02-51 and the rule of the layer's document).
- **Fix:** `MailLog.SendFailed` gets the type name of the failure and not the exception.
  `Worker_SendThatFails_LogsAWarningAndLeavesTheRowTaken` uses a mail port whose failure names the recipient and
  asserts that no entry of the host holds it.
- **Files modified:** `Mail/MailLog.cs`, `Mail/OutboxSender.cs`, `Mail/OutboxWorkerTests.cs`
- **Commit:** `ddcf0a2` (test in `adfa883`)

**2. [Rule 2 - Missing proof] Two tests beyond the ten of the plan**
- **Found during:** Task 2
- **Issue:** The truth "a failing pass is a warning and the worker goes on" was proven only by classes whose
  hosts poll once an hour, so their worker runs no pass at all.
- **Fix:** `Worker_PassThatFails_LogsAWarningAndGoesOn` (a queue port that throws: two entries 3000, the host
  still answers) and `Worker_SendThatFails_LogsAWarningAndLeavesTheRowTaken` (one entry 3001, the row taken
  after one attempt, no e-mail caught).
- **Files modified:** `Mail/OutboxWorkerTests.cs`
- **Commit:** `adfa883`

### Small additions inside the plan's files

- `MailSettingsTests`: the theory of a wrong address has six values, two more than the plan (`app.test` and
  `http://app.test#top`), so every branch of the validator is run.
- `MailSettingsTests.CreateClient_PublicAddressWithATrailingSlash_Starts` was extended in Task 2: it signs up and
  reads the caught e-mail, whose link must have one slash between the address and the page. The file is in the
  plan's list but not among the files of Task 2.
- The hosts of both mail test classes that sign up set `Documents:TermsVersion` and `Documents:PrivacyVersion`
  to the version of `TestAccounts`, as the rules of the run ask, so the tests hold after the merge with the
  plans built at the same time.
- `OutboxWorkerTests` has a private provider that keeps the text, the failure and the values of every log entry,
  like the one of `LocalMailCatcherTests`; the shared `CapturedLogs` gives no list of all entries, and the shared
  test files are outside the plan's list.

## Issues Encountered

- The first evidence check of Task 1 answered `INVALID_RED` because the target was named by its method only.
  Named as the report writes it (namespace, class, method), the same report gave `RED_EVIDENCE_OK`. No product
  code was written between the two checks.
- `dotnet restore --force-evaluate` rewrote thirteen lock files. Three changed in content. The other ten
  differed only in line endings, were confirmed equal with `git diff --quiet` and were put back one by one.
- One build error on the way (`IDE0007` in `MailTexts.cs`), fixed in the code.

## Checks run

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | exit 0 (after Task 1 and at the end) |
| `dotnet build ResumeConstructor.Core.slnx -c Release` | succeeded, 0 warnings, 0 errors (at the end) |
| `--filter-class "*MailSettingsTests" "*HostProcessTests"` (Task 1) | 12 passed |
| Architecture tests, namespaces Projects, Documentation, Sources | 22 passed (after each task) |
| `--filter-class "*OutboxWorkerTests"` | 12 passed |
| The verify command of Task 2 plus `"*MailSettingsTests" "*HostProcessTests"`: OutboxWorkerTests, DatabaseStartupTests, ServiceStatusEndpointTests, SignUpTests, AccountStoreTests, OutboxStoreTests, TimeConventionTests | 88 passed, 0 failed |
| `"*OutboxWorkerTests" "*MailSettingsTests"` three times in a row | 22 passed each time |
| `IServiceScopeFactory` in Application | only `Mail/OutboxWorker.cs`; three `SuppressMessage` with a reason |
| Both text files | the same six keys, no markup, no byte order mark |
| `Mail/` of Application | names no `HttpContext`, no `HttpRequest`, no `Microsoft.AspNetCore.Http` |

The whole test suite of the solution, `pnpm check` and the end-to-end tests were not run, as the rules of the
run ask.

## Threat register

| Threat | State |
|--------|-------|
| T-02-50 link to another host | Links from the setting only; proven with a `Host` and an `X-Forwarded-Host` header |
| T-02-51 token in a log or a path | Fragment only; no log entry holds the recipient, a token or the public address, also when a send fails |
| T-02-52 token at rest | The token is made when the row is sent; nothing stores it |
| T-02-53 worker dies on a failure | Proven with a queue port that throws and a mail port that throws |
| T-02-SC package installs | No package installed; the lock files changed by the project reference only |

No new surface outside the threat model: no endpoint, no file access, no table.

## Files outside the plan's list that now lag

Not changed, because they are outside the plan's list:

- `src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md`, lines 56 and 57: the
  paragraph "The worker does not exist yet: this record states what it must hold to. The change that builds the
  worker removes this paragraph." The worker exists now; the paragraph must be removed.
- `src/backend/docs/code-architecture.md`, line 80: "no options class exists yet". Options classes exist.
- `src/backend/docs/testing.md` and the document of the integration tests do not yet state the rule that a test
  host polls once an hour and that a test which reads a sent e-mail sets `Mail:PollInterval` on its own host.

## Not recorded in the shared ledgers

`STATE.md`, `ROADMAP.md` and `.planning/WINDOWS.md` were not written: the caller owns them, and three other
plans are built at the same time. Nothing of this plan is a stub, a skipped test or a check that was not run.

## Known Stubs

None. `Mail:MaxAttempts` and `Mail:RetryBaseDelay` are bound and checked and are read first by plan 21.

## For the owner

- The wording of the three e-mails is a draft (`.planning/QUESTIONS.md`, row 34). The texts live in
  `Mail/Texts/en.json` and `es.json` of the application layer and can be replaced without a code change, as long
  as every file keeps the six texts and the names in braces.
- Record 0006 still says that the worker does not exist; see the list above.

## User Setup Required

None. A deployed host needs `App:PublicAddress`, `Mail:SenderName` and `Mail:SenderAddress`; the base settings
and the settings of the test host already hold them.

## Next Phase Readiness

- **Plan 21 (retry, parking, the signal):** the place is the catch of `OutboxSender.TrySendAsync`. Today a failed
  row stays taken until `Mail:TakeTimeout` gives it back, with no limit of attempts. The message of 3001 says so
  and changes with plan 21. `MailOptions.MaxAttempts` and `RetryBaseDelay` are ready.
- **Plans that add an e-mail:** a new kind needs its texts in every file of `Mail/Texts/`, a case in
  `MailTexts` and in `MailComposer`, and a link method in `MailLinkBuilder` if it has a page.
- **Plans of the web app:** the pages read the id and the token from the fragment: `/verify-email#id=…&token=…`,
  `/reset-password#id=…&token=…`. The id is in the form with hyphens.
- **Tests of later plans:** a default test host sends nothing. A test that needs the e-mail sets
  `Mail:PollInterval` to `00:00:00.100` on its own host and waits with `CaughtMail.WaitForAsync`. A test that
  asserts on a stored queue row stays on the default host.
- **Merge with plans 16, 17 and 19:** `ApplicationRegistration.cs`, Application's project file, its lock file and
  its document are touched here; the same lines may be touched there.

## Self-Check: PASSED

- All 21 changed files exist.
- The commits `218e179`, `c364d52`, `adfa883` and `ddcf0a2` are ancestors of HEAD.
- `commits: 4` is measured with `git rev-list --count 0284f08..HEAD` before the commit of this summary.
