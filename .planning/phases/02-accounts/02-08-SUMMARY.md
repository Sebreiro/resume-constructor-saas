---
phase: 02-accounts
plan: 08
subsystem: integration
tags: [mail, integration-port, options-validation, file-system, logging, integration-tests, layer-graph]

requires:
  - phase: 02-accounts
    provides: "Plan 02: the settings Mail:Adapter and MailCatcher:Folder with their Development defaults, and the test values of ResumeApiFactory (MailFolder, the adapter name, the sender)"
  - phase: 02-accounts
    provides: "Plan 05: TimeProvider registered once in AddApplication, and the test clock TestClock"
provides:
  - "The project ResumeConstructor.Core.Integration.Abstractions with the mail port IMailSender.SendAsync(MailMessageDto, CancellationToken) and MailMessageDto (Recipient, SenderName, SenderAddress, Subject, Language, Body)"
  - "The project ResumeConstructor.Core.Integration.MailCatcher: LocalMailCatcher (a singleton IMailSender that writes one UTF-8 file per e-mail), MailCatcherOptions, MailCatcherOptionsValidator, MailCatcherLog (event id 5000) and MailCatcherRegistration.AddMailCatcher with the constant AdapterName = LocalCatcher"
  - "The registration order of the host: AddDal, AddApplication, AddMailCatcher, AddApi"
  - "The test helper CaughtMail (ReadAll, WaitForAsync, the record CaughtMail.Message) and LocalMailCatcherTests (11 tests, 17 cases)"
affects: [02-15, 02-18, 02-21, 02-34, phase-34-real-mail]

actuals:
  tokens: 17984
  tasks: 3
  commits: 4
plan_head_before: fd5420ac30a1c9b473598e851106c3d6585f409d
plan_head_after: 37e99754cc0fedd085ce2834f1910e0b7fc26a1f

tech-stack:
  added: []
  patterns:
    - "An options class is internal and sealed with private setters, bound with BindConfiguration and BindNonPublicProperties, checked by an IValidateOptions class registered by type, with ValidateOnStart; each failure names its setting"
    - "An integration adapter is a project Integration.<Name> that references Integration.Abstractions only and has one public type, its registration class"
    - "A file that another reader takes is written under a .part name in the same folder and renamed"
    - "Each project has its own thousand of log event ids: the host 1000, DAL 2000, the mail catcher 5000"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/Mail/IMailSender.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/Mail/MailMessageDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/LocalMailCatcher.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/MailCatcherRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/MailCatcherOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/MailCatcherOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/MailCatcherLog.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/CaughtMail.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.slnx
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Program.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/ResumeConstructor.Core.IntegrationTests.csproj
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md

key-decisions:
  - "The options of the catcher are bound by two BindConfiguration calls, the section Mail for Adapter and the section MailCatcher for Folder, and checked at start by ValidateOnStart"
  - "The catcher resolves its folder in each send, not in its constructor, so a blank folder is always reported by the validator with the name of the setting"
  - "The six values of a caught e-mail are the nested record CaughtMail.Message, with a written constructor, because one file holds one top-level type and positional records are not allowed"
  - "A wait for an e-mail that its token ends fails with a TimeoutException that names the recipient and the folder"
  - "The proof that no log entry holds anything of an e-mail reads every entry of every logger through a small provider of the test class, because CapturedLogs has no query over all entries and is not a file of this plan"

patterns-established:
  - "Mail tests: resolve IMailSender from the services of a ResumeApiFactory host, send, read with CaughtMail from ResumeApiFactory.MailFolder"
  - "A start that must be refused: a derived host with UseSetting, Should.Throw<OptionsValidationException> on CreateClient, and the message names the setting"

requirements-completed: [ACCT-02, ACCT-05]

coverage:
  - id: D1
    description: "The solution has the projects Integration.Abstractions and Integration.MailCatcher, each with its docs/README.md, its allowed dependencies and its lock file; neither references an implementation project, an EF Core package or a mail package"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Projects (ProjectDocumentationTests and PackageReferenceTests, 8 tests)"
        status: pass
      - kind: other
        ref: "dotnet restore ResumeConstructor.Core.slnx --locked-mode (exit 0); both new lock files hold the three analyzer packages and, for the catcher, the project Integration.Abstractions"
        status: pass
    human_judgment: false
  - id: D2
    description: "The catcher writes one UTF-8 file without a byte order mark per e-mail into the folder of MailCatcher:Folder: the header lines To, From, Subject and Language, an empty line and the body; it makes a missing folder; the file name starts with the time of the injected clock"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_OneMessage_WritesOneFileWithTheHeadersAndTheBody"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_TextOutsideAscii_IsReadBackUnchanged"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_TwoMessages_AreReadInSendingOrder"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_MissingFolder_MakesTheFolder"
        status: pass
    human_judgment: false
  - id: D3
    description: "A file is written under a name that ends in .part and renamed: after a send the folder holds the .txt file and no .part file, and a send whose folder cannot be made throws and writes nothing"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_AnyMessage_LeavesNoPartFile"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_FolderCannotBeMade_ThrowsAndWritesNothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "A carriage return or a line feed in the recipient, the sender name, the sender address, the subject or the language never starts a header line: each is written as one space, and the body is unchanged (threat T-02-18)"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_HeaderValueWithLineBreak_WritesOneHeaderLine (5 cases)"
        status: pass
    human_judgment: false
  - id: D5
    description: "A host does not start with the catcher unless Mail:Adapter is LocalCatcher, and does not start with a blank MailCatcher:Folder; each error names its setting; a Production host that names the catcher starts (threat T-02-16)"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#CreateClient_AdapterNotNamed_FailsAndNamesTheSetting (2 cases)"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#CreateClient_BlankFolder_FailsAndNamesTheSetting (2 cases)"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#CreateClient_AdapterNamedInProduction_Starts"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs (2 tests: the real process in Production still behaves as before)"
        status: pass
    human_judgment: false
  - id: D6
    description: "The catcher logs one entry per e-mail, event id 5000, with the file name only; no log entry of any logger of the host holds the recipient, the subject, the body or the link (threat T-02-17)"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_AnyMessage_LogsTheFileNameAndNoAddress"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_FolderCannotBeMade_ThrowsAndWritesNothing"
        status: pass
    human_judgment: false
  - id: D7
    description: "Program.cs registers AddDal, AddApplication, AddMailCatcher, AddApi in this order, and the host document states the order with its reason"
    verification:
      - kind: other
        ref: "Program.cs lines 9-12 read after the change; no test asserts the order itself"
        status: pass
      - kind: integration
        ref: "ServiceStatusEndpointTests (8), HostSettingsTests, HealthEndpointTests and DatabaseStartupTests (32 together): the host starts and answers with the new order"
        status: pass
    human_judgment: false
  - id: D8
    description: "Both new project documents are reached from the root index: the host document links the catcher's document, which links the document of Integration.Abstractions; no index document and no decision record is changed"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation (AgentIndexTests, MarkdownLinkTests, DecisionRecordTests, 7 tests)"
        status: pass
    human_judgment: false
  - id: D9
    description: "The test helper CaughtMail reads the e-mails of a folder in file-name order, none for a missing folder, and waits for the newest e-mail of a recipient"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs#SendAsync_OneMessage_WritesOneFileWithTheHeadersAndTheBody (WaitForAsync), #SendAsync_TwoMessages_AreReadInSendingOrder (ReadAll), #SendAsync_FolderCannotBeMade_ThrowsAndWritesNothing (a folder that does not exist)"
        status: pass
    human_judgment: false

duration: 22min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 08: The mail port and the local mail catcher Summary

**The layer graph has its two integration projects: `Integration.Abstractions` with the mail port `IMailSender`, and `Integration.MailCatcher`, whose `LocalMailCatcher` writes each e-mail as one whole UTF-8 file into the folder of `MailCatcher:Folder`. A host uses the catcher only when `Mail:Adapter` names it, and the host now registers DAL, Application, the catcher and API in that order.**

## Performance

- **Duration:** 22 min
- **Started:** 2026-12-31T02:04:43Z
- **Completed:** 2026-12-31T02:26:30Z
- **Tasks:** 3
- **Files modified:** 23 (16 created, 7 changed), exactly the list of the plan

## Accomplishments

- `IMailSender.SendAsync(MailMessageDto, CancellationToken)` is the mail port. The port and its DTO name no file, no folder, no protocol and no provider.
- `LocalMailCatcher` writes `To`, `From` (name, then the address in angle brackets), `Subject`, `Language`, an empty line and the body, with line feeds and no byte order mark. The file name is the UTC time of the injected clock as `yyyyMMddTHHmmssfffffff`, a hyphen, a new Guid without hyphens, and `.txt`. It writes under `<name>.txt.part` and renames.
- A carriage return or a line feed in any of the five header values is written as one space; the body is written as it is.
- `MailCatcherOptionsValidator` runs at the start of the host: `Mail:Adapter` must equal `LocalCatcher`, and `MailCatcher:Folder` must hold a path. Each failure names its setting, and the host does not start.
- The catcher logs event 5000 with the file name and nothing else. It has the event ids from 5000 to 5999.
- `Program.cs` registers `AddDal`, `AddApplication`, `AddMailCatcher`, `AddApi`. The host document states the order and its reason and links the catcher's document.
- `CaughtMail` reads caught e-mails for every later test, and `LocalMailCatcherTests` proves the catcher through the real host.

## Task Commits

Each task was committed atomically:

1. **Task 1: Two projects, the mail port, and the catcher that writes one file per e-mail** - `865cfb6` (feat)
2. **Task 2: The host registers the catcher, in the measured order** - `eb62727` (feat)
3. **Task 3: The catcher proved through the host, and the helper that reads caught e-mails** - `f08b77d` (test, the failing tests) and `37e9975` (feat, the helper)

## TDD record

**Task 1.** The plan gives this task no test of its own: its behaviour is "the solution builds and the Projects tests pass", and the tests of the catcher are Task 3. So no failing test precedes `865cfb6`. The Release build has 0 warnings and 0 errors, and the 8 tests of the namespace `Projects` pass.

**Task 3 (RED, GREEN).**

- RED: `LocalMailCatcherTests` with `CaughtMail` as a signature that reads nothing (`ReadAll` gave an empty list, `WaitForAsync` a message of six empty values), so the test assembly compiled. Command, in `src/backend/resume-constructor-core`: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*LocalMailCatcherTests" --report-xunit-junit --report-xunit-junit-filename red-task3.junit.xml --results-directory <the ignored evidence folder>`. Exit code 2: 17 cases, 3 failed, 14 passed. The record passed `check tdd-red-evidence` with `RED_EVIDENCE_OK` (`target_test_failed`) for `SendAsync_OneMessage_WritesOneFileWithTheHeadersAndTheBody`.
- Semantic assessment: valid RED for the three tests that read through the helper. They ran and failed with `ShouldAssertException` on the planned assertions: the e-mail read back was not the e-mail sent, "should have single item but had 0 items", and `["First", "Second"]` was `[]`. No build, load or fixture fault. The other 14 cases passed at once: they prove the catcher, which the plan builds in Task 1, and they read the files themselves.
- GREEN: the helper was written; all 17 cases pass, with `HostProcessTests` (2) and `ServiceStatusEndpointTests` (8): 27 of 27.
- A check that the 14 cases are not empty proofs: with three changes of the catcher that were never committed (header values written as they are, the recipient added to the log line, `ValidateOnStart` removed), 10 cases failed: the 5 line-break cases, the 4 start-refusal cases and the log test. The two files were restored and the run was green again.
- REFACTOR: none.

## Files Created/Modified

- `ResumeConstructor.Core.slnx` - the two new projects, before `IntegrationTests`
- `ResumeConstructor.Core.Integration.Abstractions/` - the empty project file, `Mail/IMailSender.cs`, `Mail/MailMessageDto.cs`, `docs/README.md`, `packages.lock.json`
- `ResumeConstructor.Core.Integration.MailCatcher/` - the project file (the framework reference and one project reference), `LocalMailCatcher.cs`, `MailCatcherRegistration.cs`, `MailCatcherOptions.cs`, `MailCatcherOptionsValidator.cs`, `MailCatcherLog.cs`, `docs/README.md`, `packages.lock.json`
- `ResumeConstructor.Core.CompositionRoot/Program.cs` - the registration order
- `ResumeConstructor.Core.CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj`, `packages.lock.json` - the two project references
- `ResumeConstructor.Core.CompositionRoot/docs/README.md` - the two allowed dependencies, the rule on the order with the link to the catcher's document, and the rule that a host uses the catcher only by name
- `ResumeConstructor.Core.IntegrationTests/ResumeConstructor.Core.IntegrationTests.csproj`, `packages.lock.json` - the two project references
- `ResumeConstructor.Core.IntegrationTests/docs/README.md` - the two allowed dependencies, and how a test reads an e-mail
- `ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs` - 11 tests, 17 cases
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/CaughtMail.cs` - the helper

## Decisions Made

- **How the options are bound.** Two `BindConfiguration` calls on one `AddOptions<MailCatcherOptions>()`: the section `Mail` gives `Adapter`, the section `MailCatcher` gives `Folder`. The other members of `Mail` have no property in the class and are ignored. The setting keys are constants of `MailCatcherOptions` (`AdapterKey`, `FolderKey`).
- **Where the folder is resolved.** In `SendAsync`, with `Path.GetFullPath(path, basePath)` against the content root, as `DatabaseFile` does. The constructor does not touch the folder, so a blank folder never fails anywhere but in the validator.
- **The error of a wrong adapter does not repeat the value** that the host was given; it names the setting and the name it must hold.
- **`CaughtMail.Message`.** The six values are a nested record with a written constructor and public members, so a failed comparison prints both e-mails.
- **A wait that ends.** `WaitForAsync` turns the cancellation of its own token into a `TimeoutException` that names the recipient and the folder.
- **Two start-refusal tests are theories:** the adapter is blank or `Smtp`, the folder is empty or two blanks. The plan names one case of each.
- **The order test uses the test clock** and moves it by one tick between the two sends, and asserts the time prefix of both file names. It does not rest on how fine the system clock is.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The lock file of the integration tests changed in Task 2, not in Task 3**
- **Found during:** Task 2 (the host references the two projects)
- **Issue:** `IntegrationTests` references the host, so its lock file lists what the host references. After the host got its two references, `dotnet restore --locked-mode`, the check of Task 2, could pass only with the changed lock file of the test project.
- **Fix:** The lock file of the test project was committed with Task 2. The direct references of Task 3 did not change it again.
- **Files modified:** `ResumeConstructor.Core.IntegrationTests/packages.lock.json`
- **Verification:** `dotnet restore ResumeConstructor.Core.slnx --locked-mode` exits 0 after Task 2 and after Task 3.
- **Committed in:** `eb62727` (Task 2 commit)

**2. [Rule 2 - Missing critical] A log proof over every logger of the host**
- **Found during:** Task 3 (`SendAsync_AnyMessage_LogsTheFileNameAndNoAddress`)
- **Issue:** The plan asks that no captured entry holds the recipient, the subject or the body. `CapturedLogs` can only be asked by category or namespace, and `CapturedLogEntry` gives a value only by its name, so neither can say "no entry at all". Both are files outside this plan.
- **Fix:** A private provider in the test class, `LogTexts`, keeps the formatted message, every state value and the exception text of every entry of every logger. The two log tests read it, and assert first that it holds entries.
- **Files modified:** `ResumeConstructor.Core.IntegrationTests/Mail/LocalMailCatcherTests.cs`
- **Verification:** With the recipient added to the log line of the catcher (never committed), the test failed.
- **Committed in:** `f08b77d`

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 missing critical)
**Impact on plan:** Both stay inside the files the plan lists. No scope was added.

## Issues Encountered

- On Windows `dotnet restore --force-evaluate` writes every lock file again with CRLF line ends. The content of the nine lock files this plan does not own is unchanged, and no commit holds them; the index was refreshed so the working tree is clean.
- Between the commits of Task 1 and Task 2 the two new documents are not yet linked, so `AgentIndexTests` is green from `eb62727` on. The plan puts the link into Task 2.

## Checks run

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | exit 0 |
| Architecture tests, namespaces `Projects`, `Documentation`, `Sources` | 22 of 22 pass |
| `--filter-class "*LocalMailCatcherTests" "*HostProcessTests" "*ServiceStatusEndpointTests"` | 27 of 27 pass |
| `--filter-class "*HostSettingsTests" "*HealthEndpointTests" "*DatabaseStartupTests"` (the other tests of the host's start, because the order changed) | 32 of 32 pass |

The whole test suite was not run; the caller runs it once at the end of the phase.

## What the tests of this plan do not prove

- That a relative `MailCatcher:Folder` is resolved against the content root. The code does it with `Path.GetFullPath(path, basePath)`; every test gives a full path, because the content root of a test host is the project folder of the host.
- That a reader never sees half a file while the catcher writes. The tests prove the state after a send (the `.txt` file and no `.part` file); the write under another name and the rename are read in the code.
- The registration order itself. `Program.cs` holds it, and the hosts start with it; the proof "a fresh host logs no entry at Error" becomes possible when a hosted service that reads the database exists (Data Protection, the e-mail worker).
- The time-out branch of `CaughtMail.WaitForAsync`.

## Files outside the plan's list that now lag

None was changed. These say something that this plan made out of date:

- `src/backend/docs/code-architecture.md`: "The domain project and the integration projects do not exist yet" (Layer graph), and "no options class exists yet" (Type rules). The thousands of log event ids are not recorded there.
- `src/backend/AGENTS.md`: the table "Projects" has no row for the two projects, and the sentence under it still names Integration as a layer that is not created. Plan 15 writes the rows and record 0006.
- The section "Settings" of the host document still opens with "before the code that reads them exists"; `Mail:Adapter` and `MailCatcher:Folder` are read now. The rule this plan added to the same document says so.

## For the owner

- The real e-mail provider is a later phase. Until then no e-mail leaves the machine: the only adapter writes files. On a host outside Development the product does not start unless `Mail:Adapter` is set to `LocalCatcher` on purpose and `MailCatcher:Folder` is given.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Notes for later plans:

- **Plan 18 (the worker).** Application does not reference `Integration.Abstractions` yet: the plan that first uses `IMailSender` adds the project reference, the lock file and the list item in the document of Application. `IMailSender` is a singleton, and `SendAsync` passes on every failure of the file system.
- **Plan 21 (the health check).** The folder is resolved inside `LocalMailCatcher.SendAsync`; no shared type holds the resolved folder. A check needs `IOptions<MailCatcherOptions>` and `IHostEnvironment`, or a small type that both use. New messages of the catcher continue at event id 5001.
- **Tests that read e-mails.** `CaughtMail.WaitForAsync(folder, recipient, token)` compares the recipient exactly, as it was sent. "Newest" is the last file name, and the name starts with the time of the host's clock: under a `TestClock` that does not move, two e-mails of one recipient have no order. Move the clock between two sends when a test needs the second one.
- **A second options class.** When two options classes fail at one start, the host throws an `AggregateException`, not one `OptionsValidationException`. A test of one setting gives every other setting a good value, as `ResumeApiFactory` does.
- **Plan 15.** The documents listed above, the rows of the table "Projects" and record 0006.

## Self-Check: PASSED

- Every created file exists on disk, and `git diff --name-status fd5420a..HEAD` lists the 23 files of the plan and no other.
- The commits `865cfb6`, `eb62727`, `f08b77d` and `37e9975` are ancestors of HEAD.
- No commit changes `src/backend/AGENTS.md` or a file of `src/backend/docs/decisions/`.
- No stub and no placeholder text is in the changed files.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
