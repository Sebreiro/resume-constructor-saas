---
phase: 01-local-run-and-interface-languages
plan: 06
subsystem: database
tags: [dotnet, ef-core, sqlite, migrations, logging, integration-tests, process-test]

# Dependency graph
requires:
  - phase: 01-01
    provides: "The DAL project with DatabaseMigrator, DatabaseStatusReader, DatabaseFile, the Baseline migration, the setting Database:Path and a database file per test host"
  - phase: 01-04
    provides: "PackageReferenceTests, which allow the SQLite namespace only in DatabaseProvider.cs and ResumeApiFactory.cs, and the documents of the host and of the test project"
provides:
  - "DalLog.DatabaseUnavailable, event id 2000, error level, with the full path of the database file"
  - "A start that cannot make or open the database file fails after exactly one DAL error entry and ends the process with a non-zero exit code"
  - "ResumeApiFactory: the optional constructor argument databasePath and the static method ClearConnectionPools"
  - "CapturedLogEntry.Level and CapturedLogEntry.EventId, and CapturedLogs.InNamespace"
  - "Tests of the status route for NotReady, the exact body and a throwing reader, and of the migration chain in both directions"
  - "The .gitignore patterns *.db, *.db-shm and *.db-wal"
affects: [01-09, 01-11, 01-12, 01-13, persistence, service-status, test-harness, health-check]

# Actuals: chars/4 over the realized diff
actuals:
  tokens: 12319
  tasks: 3
  commits: 5
plan_head_before: 52d07a443a68ca1faf2e05b159c8b563103782fc
plan_head_after: 9b0d5935c441b7cd52d2b314b13e093969e8f131

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A DAL log message is a [LoggerMessage] method of the one partial static class DalLog, with a constant event id from 2000 on"
    - "A start-up step logs a failure once through an exception filter and rethrows; nothing catches the failure, so the runtime ends the process"
    - "A test that needs the exit code starts the built host as a child process and puts every setting into the environment of the child only"
    - "A test that removes or replaces a database file first calls ResumeApiFactory.ClearConnectionPools"
    - "A test reads the log lines of a child process as JSON, one object per line, and counts the lines of the DAL namespace"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DalLog.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseMigrator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/CapturedLogs.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/CapturedLogEntry.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - .gitignore

key-decisions:
  - "The exception guard of DatabaseStatusReader stays: a file that is not a database reaches it, and without the guard the status route answers 500 instead of NotReady"
  - "The proof of the one error entry counts the entries of every logger in the namespace ResumeConstructor.Core.DAL, not only of the migrator, so a second DAL log line fails it"
  - "The process test sets Logging__Console__FormatterName to json in the child, so its output is one JSON object per log line whatever settings file the child finds"
  - "ResumeApiFactory deletes its temp folder only while the folder exists, because a synchronous dispose runs Dispose(bool) twice"
  - "Two DAL branches that no test reached got a test each instead of a code change: a root folder as the database path, and a missing setting Database:Path"

patterns-established:
  - "DAL event ids start at 2000; the host owns 1000"
  - "Start-up failure proof: Should.Throw on CreateClient, then exactly one captured entry in the DAL namespace with level, event id and Path"
  - "Status route proof: the body is compared with the expected JSON object as JSON values, through one helper of the test class"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "A host that cannot make or open its database file does not start, and the data access layer writes exactly one log entry: error level, event id 2000, Path equal to the full path"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs#CreateClient_DatabasePathUnderAFile_FailsAfterOneDalErrorEntry"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs#CreateClient_DatabasePathIsARootFolder_FailsAfterOneDalErrorEntry"
        status: pass
    human_judgment: false
  - id: D2
    description: "The real process of the host ends by itself with a non-zero exit code after one DAL error line with the full path"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs#Run_DatabasePathCannotBeMade_ExitsNonZeroAfterOneDalErrorLine"
        status: pass
    human_judgment: false
  - id: D3
    description: "GET /api/service-status answers 200 NotReady for a pending migration, a removed file and a file that is not a database; its body holds the one member status; a throwing reader gives a 500 ProblemDetails without the path or the exception text"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs#GetServiceStatus_PendingMigration_Returns200NotReady"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs#GetServiceStatus_FileIsNotADatabase_Returns200NotReady"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs#GetServiceStatus_DatabaseFileRemoved_Returns200NotReady"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs#GetServiceStatus_AnyState_SendsOnlyTheStatusMember"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs#GetServiceStatus_ReaderThrows_Returns500WithoutThePathOrTheExceptionText"
        status: pass
    human_judgment: false
  - id: D4
    description: "The Baseline migration runs down to the empty database and up again, and the design-time context reports no pending model change"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs#Migrate_DownAndUpAgain_RoundTrips"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs#CreateDbContext_AtDesignTime_HasNoPendingModelChanges"
        status: pass
    human_judgment: false
  - id: D5
    description: "The migrations are applied at start in every environment, a relative path is resolved against the content root, a missing folder is made, and every test host has a file of its own"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs#CreateClient_ProductionEnvironment_AppliesTheMigrations"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs#CreateClient_MissingFolder_MakesTheFolderAndTheFile"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs#CreateClient_TwoFactories_UseTheirOwnFiles"
        status: pass
      - kind: unit
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs#Resolve_RelativePath_IsCombinedWithTheContentRoot"
        status: pass
      - kind: unit
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs#Resolve_AbsolutePath_IsKept"
        status: pass
    human_judgment: false
  - id: D6
    description: "Git skips SQLite database files and the files SQLite writes beside them, also outside .local/"
    verification:
      - kind: other
        ref: "git check-ignore -q src/backend/probe.db (exit 0); git check-ignore -q src/backend/probe.db-wal (exit 0); grep -c -E '^\\*\\.db' .gitignore gives 3"
        status: pass
    human_judgment: false
  - id: D7
    description: "The CompositionRoot document states the setting Database:Path, its default, the override Database__Path, the base of a relative path, and the exit code and the error line of a failed start"
    verification:
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests --filter-class \"*ProjectDocumentationTests\" \"*MarkdownLinkTests\" (pass); the document names Database:Path and Database__Path"
        status: pass
    human_judgment: false

# Metrics
duration: 21min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 06: Database start failure, "not ready" and the migration chain Summary

**A host that cannot make or open its SQLite file stops with one DAL error line (event 2000) that names the full path and a non-zero exit code, the status route answers `NotReady` instead of an error, and the Baseline migration is run down and up by a test**

## Performance

- **Duration:** 21 min
- **Started:** 2026-12-30T15:41:01Z
- **Completed:** 2026-12-30T16:02:00Z
- **Tasks:** 3
- **Files modified:** 11 (4 created, 7 changed)

## Accomplishments

- `DatabaseMigrator` logs `DalLog.DatabaseUnavailable` once, with the full path, when the folder cannot be made or
  the file cannot be opened (`IOException`, `UnauthorizedAccessException`, `DbException`), and passes the failure
  on. Nothing catches it, so the host does not start and the runtime ends the process.
- The exit code is proven on the real process: `HostProcessTests` starts the built host as a child process and
  reads its exit code and its output.
- The status route is proven for every answer it has: `Ready`, `NotReady` for a pending migration, for a removed
  file and for a file that is not a database, and a 500 ProblemDetails with no path and no exception text when the
  reader throws. Its body holds the one member `status`.
- The migration chain is proven in both directions, and the design-time context has a test.
- Every branch of DAL is reached by a test. The integration test run of 64 tests covers 98.6% of the lines and
  93.8% of the branches of the product assemblies, and DAL at 98.4% of the lines and 100% of the branches.
- Git skips `*.db`, `*.db-shm` and `*.db-wal` everywhere in the repository.

## Task Commits

1. **Task 1: One error line with the full path when the file cannot be made or opened**
   - `cd1830c` (test): the failing test and the test harness changes
   - `225d6df` (feat): `DalLog` and the exception filter in `DatabaseMigrator`
2. **Task 2: The non-zero exit code of the real process, and the files git skips**
   - `2471717` (test): `HostProcessTests`
   - `31329cc` (chore): `.gitignore` and the CompositionRoot document
3. **Task 3: "Not ready", the exact body, and the migration chain in both directions**
   - `9b0d593` (test): the status tests, `MigrationChainTests`, two more start tests and
     `ResumeApiFactory.ClearConnectionPools`

## Files Created/Modified

Paths are under `src/backend/resume-constructor-core/`, except `.gitignore`.

- `ResumeConstructor.Core.DAL/Persistence/DalLog.cs` - the one log class of DAL, with `DatabaseUnavailable`
  (event id 2000, error level, `{Path}`)
- `ResumeConstructor.Core.DAL/Persistence/DatabaseMigrator.cs` - takes `ILogger<DatabaseMigrator>`; one exception
  filter around the folder creation and the migration logs once and rethrows
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs` - the optional argument
  `databasePath`, the static method `ClearConnectionPools`, and a folder delete that runs once
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/CapturedLogEntry.cs` - `Level` and `EventId`
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/CapturedLogs.cs` - `InNamespace`, and the level and the
  event id of every captured entry
- `ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs` - eight tests of the start
- `ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs` - the exit code of the child process
- `ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs` - down and up, and the design-time
  context
- `ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs` - six tests (eight cases)
  beside the test of plan 01, which now uses the shared helper of the class
- `ResumeConstructor.Core.CompositionRoot/docs/README.md` - two rules: the setting `Database:Path`, and what a
  failed start does
- `.gitignore` - the SQLite patterns, and the comment on `/.local/` names the local database

`DatabaseStatusReader.cs` is in the plan's file list and did not change: its guard stays (see below).

## Decisions Made

- **The guard of `DatabaseStatusReader` stays.** The plan asks to check it against a real input. With the catch
  of `DbException` turned into a rethrow (an uncommitted change), `GetServiceStatus_FileIsNotADatabase_Returns200NotReady`
  failed with 500 in place of 200 `NotReady`; with the guard it passes. So a file that is not a database reaches
  the guard, and both the guard and the test are kept. Assumption A3 of the research holds.
- **A removed file is answered by the other branch.** `CanConnectAsync` is false for a missing file, and the
  question does not make the file again; the test asserts both.
- **"Exactly one DAL entry" is counted over the namespace.** The tests count the entries of every logger whose
  category is in `ResumeConstructor.Core.DAL`, in process and in the output of the child process. EF Core's own
  Information lines are in `Microsoft.EntityFrameworkCore.*` and are not counted.
- **The child process logs JSON.** The test sets `Logging__Console__FormatterName=json` in the environment of the
  child, beside `Database__Path` and `ASPNETCORE_URLS=http://127.0.0.1:0`. The test process's own environment is
  never changed.
- **Where a choice was open, the safest default was taken:** the two DAL branches without a test got tests and no
  production code changed for them; the failure test asserts `IOException` and the engine test `DbException`, the
  types the filter names, so a change of the failure type fails a test.

## TDD record

| Task | RED | GREEN |
|------|-----|-------|
| 1 | `CreateClient_DatabasePathUnderAFile_FailsAfterOneDalErrorEntry` failed on its planned assertion: the start already failed with `IOException`, and the DAL entries "should have single item but had 0". The other five tests passed; they prove what plan 01 built. Classifier verdict: `RED_EVIDENCE_OK`. | `DalLog` and the filter; 6 of 6 passed. |
| 2 | The behaviour existed after Task 1, so the test passes on the committed tree. To see it fail for the planned reason it was run once on a working tree without the one call `DalLog.DatabaseUnavailable` (not committed, restored at once): the exit code assertion passed and the single DAL line assertion failed with 0 lines. Verdict: `RED_EVIDENCE_OK`. | No production change; the test passes on the committed tree, also through the `dotnet run` fallback (the runtime configuration file was hidden in the build output for one run). |
| 3 | The reader, the route and the migration existed from plan 01, so the tests pass on the committed tree. The guard check above is the one RED observation: `GetServiceStatus_FileIsNotADatabase_Returns200NotReady` failed with 500 when the guard rethrew. Verdict: `RED_EVIDENCE_OK`. | No production change; 10 of 10 passed. |

An earlier run of the Task 1 command was not RED evidence and was not used: two tests failed in the dispose of
the test factory (deviation 2). The evidence files (JUnit reports, console output, records) are under
`.gsd/tdd-evidence/01-06/`, which git skips.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The captured log entry held no level and no event id**
- **Found during:** Task 1
- **Issue:** The behaviour list asks for an entry "at error level, with event id 2000", and `CapturedLogEntry`
  kept only the category and the named values. Two files outside the plan's list had to change.
- **Fix:** `CapturedLogEntry` got `Level` and `EventId`, and `CapturedLogs` passes them and got `InNamespace`.
- **Files modified:** `Infrastructure/CapturedLogEntry.cs`, `Infrastructure/CapturedLogs.cs`
- **Verification:** the whole integration test project passes (64 tests), `RequestLoggingTests` included
- **Committed in:** `cd1830c`

**2. [Rule 1 - Bug] The test factory deleted its temp folder twice on a synchronous dispose**
- **Found during:** Task 1, first run of the new tests
- **Issue:** `WebApplicationFactory.Dispose()` calls `Dispose(bool)`, whose base calls `DisposeAsync()`, which
  calls `Dispose(bool)` again. The override therefore ran twice, nested, and the second `Directory.Delete` threw
  `DirectoryNotFoundException`. Every earlier test used `await using`, which runs the override once.
- **Fix:** the override clears the pools and deletes the folder only while the folder exists.
- **Files modified:** `Infrastructure/ResumeApiFactory.cs`
- **Verification:** the two synchronous tests pass; no temp folder `resume-constructor-*` is left after the run
- **Committed in:** `cd1830c`

**3. [Rule 2 - Missing critical] Four tests beyond the behaviour lists, so that DAL holds no branch without a test**
- **Found during:** Task 3, in a coverage measure of the DAL assembly
- **Issue:** Task 3 is done when "DAL holds no branch without a test". Two branches had none: the missing setting
  in `AddDal`, and the fallback of the folder name in `DatabaseMigrator` (a path with no parent folder). The
  cannot-connect branch of the reader had none either.
- **Fix:** `AddDal_MissingDatabasePath_NamesTheSetting` (a direct test of the registration),
  `CreateClient_DatabasePathIsARootFolder_FailsAfterOneDalErrorEntry` (it also proves the "cannot be opened" case
  with the engine's own error), `GetServiceStatus_DatabaseFileRemoved_Returns200NotReady`, and
  `GetServiceStatus_FileIsNotADatabase_Returns200NotReady` (the guard check the plan asks for).
- **Files modified:** `Persistence/DatabaseStartupTests.cs`, `ServiceStatus/ServiceStatusEndpointTests.cs`
- **Verification:** DAL branch coverage 100% in the run of the integration test project
- **Committed in:** `9b0d593`

### Other differences

- **Commits.** Tasks 2 and 3 have no `feat` commit, because they change no production code. Task 2 is two
  commits (the test, then `.gitignore` and the document).
- **Two tests are theories.** `GetServiceStatus_AnyState_SendsOnlyTheStatusMember` runs for a ready and for a not
  ready database, and `GetServiceStatus_ReaderThrows_Returns500WithoutThePathOrTheExceptionText` for Development
  and Production.
- **Runs beyond the plan's verify commands**, with no file changed for them: the integration test project once,
  with coverage (64 tests, all passed), because the shared factory and the captured log changed and every test
  of the project uses them; and five classes of the architecture tests that read the changed files
  (`PackageReferenceTests`, `SourceFileTests`, `TestNameTests`, `ProjectDocumentationTests`, `MarkdownLinkTests`,
  17 tests, all passed). The whole solution's tests were not run.

---

**Total deviations:** 3 auto-fixed (1 blocking, 1 bug, 1 missing critical)
**Impact on plan:** The fixes are in the test harness and in tests. No production code beyond `DalLog` and
`DatabaseMigrator` changed, no project file and no lock file.

## Verification

| Check | Result |
|-------|--------|
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*DatabaseStartupTests"` | passed, 8 of 8 |
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*HostProcessTests"` | passed, 1 of 1 |
| `dotnet test ... --filter-class "*MigrationChainTests" "*ServiceStatusEndpointTests"` and `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*PackageReferenceTests"` | passed, 10 of 10 and 2 of 2 |
| `dotnet build ResumeConstructor.Core.DAL -c Release` in the solution folder | exit 0 |
| `grep -c -E '^\*\.db' .gitignore` | 3 |
| `git check-ignore -q src/backend/probe.db`, `... probe.db-wal` | exit 0, exit 0 |
| `ClearConnectionPools` in `ResumeApiFactory.cs` | 2 mentions; `SqliteConnection.ClearAllPools()` is called in that one method only |
| Files of the solution with a using directive for `Microsoft.Data.Sqlite` | `DatabaseProvider.cs` and `ResumeApiFactory.cs` |
| `[LoggerMessage]` in DAL | one, in `DalLog`; `DatabaseMigrator` is the only class with a logger |
| `Down` of the baseline | run by `Migrate_DownAndUpAgain_RoundTrips`; the migration class is covered 100% |
| Temp folders `resume-constructor-*` left after the runs | 0 |
| A file `design-time.db` after the design-time test | none |

The one line of DAL that the coverage measure counts as not run is line 39 of `DatabaseStatusReader.cs`, the
closing brace of the `try` block after its `return`. No statement is there.

## Threat Model

- **T-01-08 (mitigated):** the path goes to the log only, through `DalLog` event 2000. The test with a throwing
  reader asserts that the 500 body holds neither the path in the exception message, nor the message, nor the name
  of the host's database file, in Development and in Production. The `NotReady` bodies are compared as whole
  JSON values.
- **T-01-09 (mitigated):** exactly one DAL error entry with the full path, proven in process for a path that
  cannot be made and for a path that cannot be opened, and on the real process with a non-zero exit code.
- **T-01-10 (mitigated):** `.gitignore` skips `/.local/`, `*.db`, `*.db-shm` and `*.db-wal`; `git check-ignore`
  passes on a path outside `.local/`.
- **T-01-SC (mitigated):** no package was installed; no project file and no lock file changed.

No surface outside the threat model was added. The child process is started by a test only.

## Issues Encountered

- The compiler rejects a catch filter that is the constant `false`, so the guard check rethrew from the catch
  instead.
- A test host writes its log as JSON lines to the console, EF Core's commands included, so one test run prints
  about 50 KB. Reading a result needs a filter on the summary lines.

## Notes for the next plans

- The document of the test project still names `Health/`, `Json/` and `ServiceStatus/` as the test folders that
  exist; `Persistence/` exists now. The plan left that document unchanged, and plan 09 edits it.
- The document of DAL does not name `DalLog` yet. Plan 09 edits that document too.
- A JUnit report of a test run: `--report-xunit-junit --report-xunit-junit-filename <name> --results-directory <folder>`.
- A new test may dispose a `ResumeApiFactory` synchronously now.
- Not proven on Linux by this run, and first proven by CI: `Directory.CreateDirectory` under a file throws an
  `IOException` there (assumption A4 of the research), and opening the root folder `/` as a database gives an
  error of the engine. Both tests assert the exception type.

## For the owner

Nothing in this plan needs the owner.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Success criterion 2, "the backend names the file when it cannot make or open it", is proven in process and on
  the real process.
- Plan 09 can build the health check on `IDatabaseStatusReader`: its three "not ready" inputs and its guard have
  tests, and `ResumeApiFactory.ClearConnectionPools` and the `databasePath` argument are there for its tests.
- The coverage gate is measured once, by the caller, at the end of the phase.

## Self-Check: PASSED

- The four created files exist on disk.
- The commits `cd1830c`, `225d6df`, `2471717`, `31329cc` and `9b0d593` are ancestors of HEAD, and the evaluation
  scope of plan 01-06 resolves to these five.
- The key links are present: `DatabaseUnavailable` in `DatabaseMigrator.cs`, `Database__Path` in
  `HostProcessTests.cs`.
- The acceptance criteria of the three tasks and the three verify commands were run again on the committed tree,
  and all passed.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
