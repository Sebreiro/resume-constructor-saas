---
phase: 01-local-run-and-interface-languages
plan: 09
subsystem: database
tags: [dotnet, ef-core, sqlite, health-checks, banned-api, decision-record, integration-tests]

# Dependency graph
requires:
  - phase: 01-01
    provides: "IDatabaseStatusReader and DatabaseStatusReader, DalRegistration.AddDal, the Baseline migration, a database file per test host"
  - phase: 01-04
    provides: "The project documents, code-style.md, code-architecture.md, the backend index and record 0004"
  - phase: 01-07
    provides: "ApiRegistration with the OpenAPI document and the Published contract section of code-architecture.md"
provides:
  - "The health check database, registered by DAL with the tag critical, over the reader of the service status route"
  - "GET /health decides its overall status and its status code from the status and the tags of each check"
  - "Seventeen EF Core entries in build/BannedSymbols.txt: raw SQL and schema creation without migrations are RS0030"
  - "RawSqlBanTests, which proves every EF Core entry against the EF Core assemblies"
  - "Decision record 0003: database tests run on SQLite until Phase 33, with the accepted gaps"
  - "The section Database tests of src/backend/docs/testing.md"
affects: [01-15, 02, 33, persistence, health, monitoring, test-harness, banned-api]

# Actuals: chars/4 over the realized diff
actuals:
  tokens: 17855
  tasks: 3
  commits: 5
plan_head_before: 38c8b35f54c8ba061fd571e9875f1d6f62bcdf05
plan_head_after: 0083851d52e4c69af0ea624eba16265a46e9ddd9

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A health check is registered by hand by the layer that owns the dependency, with exactly one of the tags critical and non-critical"
    - "HealthResponseWriter is the one place that decides the overall status and the status code of /health; the endpoint options map no status code"
    - "A banned-API entry is proved: by a reflection test for the EF Core group, and once at the compiler with a scratch call"
    - "A file that a test must read as the build uses it is copied beside the test assembly with one content item"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseHealthCheck.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/RawSqlBanTests.cs
    - src/backend/docs/decisions/0003-database-tests-run-on-sqlite.md
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Health/HealthResponseWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Health/HealthResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/ResumeConstructor.Core.IntegrationTests.csproj
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/resume-constructor-core/build/BannedSymbols.txt
    - src/backend/resume-constructor-core/build/README.md
    - src/backend/docs/code-architecture.md
    - src/backend/docs/code-style.md
    - src/backend/docs/testing.md
    - src/backend/docs/decisions/0002-tests-are-integration-tests.md
    - src/backend/AGENTS.md

key-decisions:
  - "The writer of the health answer sets the status code itself and the endpoint options map none, so the tags are read in one place"
  - "The tag names are a constant in DAL (critical) and two constants in the HTTP layer; no project is shared by the two layers, and a test fails on a registration without exactly one of the two tags"
  - "RawSqlBanTests compares whole documentation ids, with the parameter list, and also fails when an overload that takes SQL text or creates the schema is missing on a type the list names"
  - "The review item about health checks was narrowed, not dropped: the tags are checked by a test, and that a new dependency comes with a check stays a review item"
  - "Record 0002 is not rewritten: a dated note under its status line names the two parts that record 0003 replaces"

patterns-established:
  - "Health check: an internal sealed class of the owning layer that implements IHealthCheck, returns no description, exception or data, and is registered with AddHealthChecks().AddCheck<T>(name, tags)"
  - "Proof of a banned entry: add the id, let RawSqlBanTests resolve it, and prove it once with a scratch call that fails with RS0030"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "GET /health reports a check named database, registered by DAL with the tag critical: Healthy on a migrated file, and 503 Unhealthy after the chain is migrated down"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_RealHost_ReportsTheDatabaseCheckAsHealthy"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_DatabaseNotMigrated_Returns503Unhealthy"
        status: pass
    human_judgment: false
  - id: D2
    description: "The HTTP layer reads the tags: a failing critical check gives 503 Unhealthy, a failing non-critical check gives 200 Degraded, and a check with neither tag or with both counts as critical; every registration of the product host has exactly one of the two tags"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_FailingNonCriticalCheck_Returns200Degraded"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_FailingCheckWithNoTag_Returns503Unhealthy"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_FailingCheckWithBothTags_Returns503Unhealthy"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_UnhealthyCheck_Returns503Unhealthy"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#HealthChecks_OfTheProductHost_CarryExactlyOneOfTheTwoTags"
        status: pass
    human_judgment: false
  - id: D3
    description: "The health body holds only statuses and durations: no description, no exception text, no data, no path and no tag"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs#GetHealth_FailingCheck_SendsOnlyStatusesAndDurations"
        status: pass
    human_judgment: false
  - id: D4
    description: "A raw SQL call through EF Core, and a call that creates the schema without migrations, is the build error RS0030 in every project; every entry names a member that exists"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/RawSqlBanTests.cs#BannedSymbols_ForEfCore_NameMembersThatExist"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/RawSqlBanTests.cs#BannedSymbols_ForEfCore_CoverRawSqlAndSchemaCreation"
        status: pass
      - kind: other
        ref: "scratch calls of MigrationBuilder.Sql, DatabaseFacade.EnsureCreated, EnsureCreatedAsync and ExecuteSqlRawAsync: dotnet build ResumeConstructor.Core.DAL -c Release failed with RS0030 on each; the files were restored byte for byte"
        status: pass
      - kind: other
        ref: "dotnet build ResumeConstructor.Core.slnx -c Release (exit 0, 0 warnings) with the seventeen entries"
        status: pass
    human_judgment: false
  - id: D5
    description: "Record 0003 says that the database tests run on SQLite files through EF Core, each test host on its own new database, with no container; it names the accepted gaps and Phase 33; record 0002 points to it, and the testing doc describes the built harness"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation (7 of 7: DecisionRecordTests, MarkdownLinkTests, AgentIndexTests)"
        status: pass
    human_judgment: true
    rationale: "The tests prove the form of the record and its links. Whether the list of gaps and the wording of the decision are what the owner wants to accept until Phase 33 is a reading of the text."

# Metrics
duration: 27min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 09: Guards around the database Summary

**`/health` now includes a `database` check that DAL registers as `critical` and decides 503 or a degraded 200 from each check's tag; seventeen EF Core members for raw SQL and schema creation are the build error `RS0030`, proved by a reflection test and four compiler probes; and record 0003 says that database tests run on SQLite files until Phase 33**

## Performance

- **Duration:** 27 min
- **Started:** 2026-12-30T16:11:31Z
- **Completed:** 2026-12-30T16:39:06Z (the final verification run; this summary was written after it)
- **Tasks:** 3
- **Files modified:** 19 (3 created, 16 changed)

## Accomplishments

- DAL registers the first health check of the product, `DatabaseHealthCheck`, under the name `database` with the
  tag `critical`. It asks `IDatabaseStatusReader`, the reader of the service status route, names no EF Core type
  and returns no description, exception or data.
- `HealthResponseWriter` is the one place that decides the overall status and the status code of `/health`. A
  check that is Unhealthy and `critical` gives 503 Unhealthy; one that is Unhealthy and `non-critical`, or
  Degraded, gives 200 Degraded; a check with neither tag, or with both, counts as `critical`. The body keeps its
  shape, and the entry of a check still shows the check's own status.
- `build/BannedSymbols.txt` holds seventeen EF Core entries: `MigrationBuilder.Sql`, the ten `ExecuteSql…`
  methods, `SqlQuery` and `SqlQueryRaw`, the three `FromSql…` methods, and `EnsureCreated` with
  `EnsureCreatedAsync`.
- `RawSqlBanTests` reads the real list beside the test assembly and proves that every EF Core entry is the
  documentation id of a method that exists, and that no overload is left out.
- Record 0003 replaces the PostgreSQL-in-a-container part of record 0002 and the section "When persistence
  arrives" of the testing doc. It names seven accepted gaps and says the tests move to PostgreSQL in Phase 33.

## Task Commits

Tasks 1 and 2 are TDD tasks: a failing test commit, then the commit that makes it pass.

1. **Task 1: The database health check, and `/health` reads the tags**
   - `68b5ad7` (test) the failing tests
   - `befcf5c` (feat) the check, the tag reading and the documents
2. **Task 2: Ban raw SQL and schema creation without migrations**
   - `04444a4` (test) the failing tests and the content item
   - `720a78e` (feat) the seventeen entries and the documents
3. **Task 3: Record 0003 and the testing doc** - `0083851` (docs)

## TDD Gate Compliance

The plan is of type `execute`; its first two tasks are marked `tdd="true"`. Both have a `test(01-09)` commit
before their `feat(01-09)` commit, and no refactor commit was needed.

- **Task 1, RED.** `HealthEndpointTests` with seven new tests was run before any production change: 10 tests,
  5 passed, 5 failed, exit code 2. The target, `GetHealth_FailingNonCriticalCheck_Returns200Degraded`, failed on
  its own assertion: `result.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.ServiceUnavailable`.
  The evidence check answered `RED_EVIDENCE_OK` (`target_test_failed`) on the JUnit report of that run.
  Assessment: the three earlier tests passed, and so did the two guards of behaviour the host already had (a
  failing check with no tag, and with both tags, gives 503). The five failures were assertions of the planned
  behaviour, none a build, load or fixture fault: no entry named `database`, 200 after the chain was migrated
  down, 503 for a non-critical failing check, no `database` among the checks of the body, and no registration
  named `database`.
- **Task 1, GREEN.** The same command: 10 of 10 passed.
- **Task 2, RED.** `RawSqlBanTests` was run with the list still without EF Core entries: 2 tests, 2 failed, exit
  code 2. The target, `BannedSymbols_ForEfCore_CoverRawSqlAndSchemaCreation`, failed on
  `bannedIds.Length should be greater than or equal to 17 but was 0`; the other test failed on
  `bannedIds should not be empty`. The evidence check answered `RED_EVIDENCE_OK`. Assessment: the list was read
  from the copy beside the test assembly, so both failures are the missing entries and not a missing file.
- **Task 2, GREEN.** The same command: 2 of 2 passed.

## Files Created/Modified

Paths are under `src/backend/`.

- `resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseHealthCheck.cs` - the health check, with
  the constants `Name` (`database`) and `Tag` (`critical`)
- `resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs` - `AddHealthChecks().AddCheck<DatabaseHealthCheck>`
- `resume-constructor-core/ResumeConstructor.Core.API/Health/HealthResponseWriter.cs` - the overall status and the
  status code from the status and the tags of each entry
- `resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs` - the endpoint options no longer map a
  status to a status code; the summary of `UseApi` says who decides
- `resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Health/HealthResponseDto.cs` - the XML comment
  of the overall status
- `resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs` - seven new tests
- `resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/RawSqlBanTests.cs` - two tests
- `resume-constructor-core/ResumeConstructor.Core.IntegrationTests/ResumeConstructor.Core.IntegrationTests.csproj` -
  one content item that copies `build/BannedSymbols.txt` beside the test assembly
- `resume-constructor-core/build/BannedSymbols.txt` - seventeen EF Core entries
- `resume-constructor-core/build/README.md` - the sections "The EF Core entries" and "Changing a list"
- `docs/code-architecture.md` - "Health checks" rewritten, a dependency rule for data access, two review items
- `docs/code-style.md` - the new group in "Banned APIs"
- `docs/testing.md` - "Database tests" and "Answers of external providers" in place of "When persistence
  arrives"; the database rule in "Writing an integration test"; the current test folders; one review item
- `docs/decisions/0003-database-tests-run-on-sqlite.md` - the new record
- `docs/decisions/0002-tests-are-integration-tests.md` - a dated note under the status line
- `resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md` - the health check rule, `DalLog` and its
  event id 2000, the rule for raw SQL
- `resume-constructor-core/ResumeConstructor.Core.API/docs/README.md` - the health endpoint section with the tag
  rules
- `resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md` - the database rules, the
  current test folders, the content item
- `AGENTS.md` - record 0003 in the list of records, a dependency rule, and the code rules line names the
  published contract and the database tests

## Decisions Made

- **The writer sets the status code.** The health middleware sets the code from the framework's own worst status
  before it calls the writer. The writer sets it again from the tags, before the body starts. The explicit map in
  `ApiRegistration` was removed, so no second place states a code.
- **Where the tag names live.** DAL holds `critical` as a constant of its check, and the HTTP layer holds both
  names as constants of the writer. The two layers share no project. A wrong tag cannot hide a failing
  dependency: a check with neither tag counts as critical, and a test fails on such a registration.
- **Whole documentation ids.** The plan asked for "a type and a method that reflection finds". The test builds
  the documentation id of every public method of the EF Core assemblies that DAL references and compares whole
  ids, because an entry with a wrong parameter list also bans nothing.
- **Record 0002 keeps its text.** Its paragraph still links to the anchor `#when-persistence-arrives` of the
  testing doc, which no longer exists. The link opens the testing doc, and the note above it gives the new
  section. The link test drops anchors, so it passes.
- **Where a choice was open, the safest default was taken:** one reason text for all seventeen entries; the
  health check answers Unhealthy and never Degraded; the gaps of record 0003 are stated as accepted, with no
  promise about how Phase 33 closes them.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing proof] A seventh health test, for a check with both tags**
- **Found during:** Task 1
- **Issue:** The plan's choice and threat T-01-17 say that a check with both tags counts as critical, but the six
  named tests cover only the check with no tag.
- **Fix:** Added `GetHealth_FailingCheckWithBothTags_Returns503Unhealthy`.
- **Files modified:** `ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs`
- **Verification:** passes with the other nine tests of the class
- **Committed in:** `68b5ad7`

**2. [Rule 1 - Stale text] The API document and the XML comment of the health DTO**
- **Found during:** Task 1
- **Issue:** `ResumeConstructor.Core.API/docs/README.md` showed a body with no check and a table that maps the
  overall status to a code, and `HealthResponseDto` said "the worst status of any check". Both became wrong with
  the tag reading. Neither file is in the plan's list.
- **Fix:** The document shows the `database` entry and a table of the tag rules; the comment says the overall
  status follows the status and the tag of every check.
- **Files modified:** `ResumeConstructor.Core.API/docs/README.md`,
  `ResumeConstructor.Core.API.Abstractions/Health/HealthResponseDto.cs`
- **Verification:** the Documentation tests pass; the health route is not part of the published contract, and
  the build removes the generator that would copy XML comments into it
- **Committed in:** `befcf5c`

**3. [Rule 2 - Review item kept] The health check item of the review checklist was narrowed, not removed**
- **Found during:** Task 1
- **Issue:** The plan takes "every external dependency has a tagged health check" out of the checklist, because a
  test now checks the tags. The test reads the checks that are registered; it cannot see a dependency that has no
  check. The code architecture doc says that a rule no tool checks is listed in the checklist.
- **Fix:** The item is now "a new external dependency comes with its health check". The tag part is gone from the
  checklist and is enforced by `HealthChecks_OfTheProductHost_CarryExactlyOneOfTheTwoTags`.
- **Files modified:** `docs/code-architecture.md`
- **Committed in:** `befcf5c`

**4. [Rule 2 - Stronger proof] `RawSqlBanTests` also fails on a missing overload**
- **Found during:** Task 2
- **Issue:** The planned second test asks for at least seventeen entries and five name patterns. A list with
  seventeen entries that lacks one overload would pass it, and a later EF Core version can add an overload.
- **Fix:** The test also takes every public method that has `Sql` in its name or starts with `EnsureCreated`, on
  each EF Core type the list names, and fails when its id is not in the list. The planned assertions are kept.
- **Verification:** with the list of the build output changed by hand, a wrong parameter list failed the first
  test, and a missing `FromSqlRaw` (count still seventeen) failed the second; the copy was restored and is equal
  to the source list
- **Committed in:** `04444a4`

**5. [Rule 2 - Review items stated] SQL text that the list does not ban**
- **Found during:** Task 2
- **Issue:** The new dependency rule says that data access goes through EF Core queries and the migration chain.
  The seventeen entries do not cover SQL text given to the model builder (`HasDefaultValueSql`,
  `HasComputedColumnSql`) or sent through the connection of the context.
- **Fix:** The rule says so, and the review checklist has the item "no code gives SQL text to the model builder
  or to the connection of the context". No entry was added beyond the seventeen the plan fixes.
- **Files modified:** `docs/code-architecture.md`
- **Committed in:** `720a78e`

**6. [Notes of the earlier waves] Documents brought up to date in files this plan edits**
- The DAL document names `DalLog` and its event id 2000.
- The testing doc and the test project document list the test folders that exist: `Health/`, `Json/`,
  `OpenApi/`, `Persistence/` and `ServiceStatus/`.
- The code rules line of `src/backend/AGENTS.md` names the published contract.
- The summary of `ProblemDetailsTests` still does not name the published contract: this plan does not edit that
  file, so it was left.

---

**Total deviations:** 5 auto-fixed (4 missing proof or missing statement, 1 stale text), and the document updates
the earlier waves asked for.
**Impact on plan:** No task was changed in its aim. The additions are one test, one stronger assertion, two
review items and corrected documents. No package, no lock file and no rule was changed.

## Verification

| Check | Result |
|-------|--------|
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*HealthEndpointTests"` | passed, 10 of 10 (3 earlier, 7 new) |
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*RawSqlBanTests"` | passed, 2 of 2 |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation` | passed, 7 of 7 |
| `dotnet build ResumeConstructor.Core.slnx -c Release` in the solution folder | exit 0, 0 warnings |
| `grep -c "Microsoft.EntityFrameworkCore" build/BannedSymbols.txt` | 17 |
| `git status --porcelain` under `ResumeConstructor.Core.DAL/Migrations/` after the probes | no change; the SHA-256 of the baseline migration equals the one taken before |
| `RequestLoggingTests` and `ProblemDetailsTests`, which call the health route | passed, 10 of 10 |
| Architecture tests of `Projects` and `Sources` (the project file, the documents, the new source files, the test names) | passed, 15 of 15 |
| `DatabaseHealthCheck` is internal and names no EF Core type | yes |
| `code-architecture.md` says "No health check is registered" | no |
| `testing.md` has a heading "When persistence arrives", or the words container, Testcontainers or Docker | no |
| Record 0003: a `Status:` line, Context, Decision, Consequences, Phase 33, linked from `src/backend/AGENTS.md` | yes |
| Record 0002: `Status: Accepted, 2026-12-24`, links record 0003 | yes |
| A use of a banned EF Core member in the C# sources | none |
| A lock file or `Directory.Packages.props` changed | none |

All three verify commands were run again at the last task commit. The whole backend suite, the coverage gate and
the frontend checks were not run: the caller runs them once at the end of the phase.

### The compiler probes

A scratch statement `migrationBuilder.Sql("select 1");` in the `Up` body of the baseline migration, then
`dotnet build ResumeConstructor.Core.DAL -c Release`:

```text
ResumeConstructor.Core.DAL\Migrations\20261230150136_Baseline.cs(13,13): error RS0030: The symbol 'MigrationBuilder.Sql(string, bool)' is banned in this project: Data access goes through EF Core queries and committed migrations only
```

The statement was removed by restoring the saved file. The error also shows that the ban applies in the
migrations folder, which is marked as generated code.

Three more scratch calls in `DatabaseStatusReader.cs`, because the two schema creation ids were not printed by
the compiler in the research:

```text
ResumeConstructor.Core.DAL\Persistence\DatabaseStatusReader.cs(31,13): error RS0030: The symbol 'DatabaseFacade.EnsureCreated()' is banned in this project: Data access goes through EF Core queries and committed migrations only
ResumeConstructor.Core.DAL\Persistence\DatabaseStatusReader.cs(32,19): error RS0030: The symbol 'DatabaseFacade.EnsureCreatedAsync(CancellationToken)' is banned in this project: Data access goes through EF Core queries and committed migrations only
ResumeConstructor.Core.DAL\Persistence\DatabaseStatusReader.cs(33,19): error RS0030: The symbol 'RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(DatabaseFacade, string, CancellationToken)' is banned in this project: Data access goes through EF Core queries and committed migrations only
```

That file was restored the same way and is unchanged in git.

## Threat Model

- **T-01-15** (the body of `/health`): the check returns no description, exception or data, and the writer maps
  statuses and durations only. `GetHealth_FailingCheck_SendsOnlyStatusesAndDurations` gives a failing check a
  description, an exception, a data entry with a path and a tag, and asserts the exact member names of the body
  and that none of those texts, nor the name of the database file, is in it.
- **T-01-16** (raw SQL): seventeen entries, `RawSqlBanTests`, and four entries proved at the compiler.
- **T-01-17** (a wrong tag): a check with no tag or with both counts as critical (two tests), and a test asserts
  exactly one tag per registration of the product host.
- **T-01-SC** (package installs): no package was installed and no lock file changed.

No surface outside the threat model was added. The health body now holds one more key, the check name
`database`, which is inside T-01-15.

## Issues Encountered

- The first RED run of Task 1 passed a report option the test runner does not have (`--report-junit`), so the
  run ended with "Zero tests ran". That run was discarded and is not the RED evidence. The option of this runner
  is `--report-xunit-junit`; the second run is the one recorded above.
- Shouldly's assertions on a sequence of strings need a comparer under the rule `MA0002`. The first build of
  the new health tests failed on four such calls; a `StringComparer.Ordinal` was added to each.
- The two compiler probes leave the DAL project with a failed build until the next build. The solution was built
  again afterwards and is green.

## Notes for the next plans

- `HealthResponseDto`, `HealthCheckEntryResponseDto` and the body shape did not change. A reader of `/health`
  now finds the key `database` under `checks`.
- A new health check goes into the registration of the layer that owns the dependency, with exactly one tag. A
  check with no tag works and counts as critical, but `HealthChecks_OfTheProductHost_CarryExactlyOneOfTheTwoTags`
  fails.
- `RawSqlBanTests` fails when a later EF Core version adds an overload that takes SQL text on
  `MigrationBuilder`, `RelationalDatabaseFacadeExtensions`, `RelationalQueryableExtensions` or `DatabaseFacade`.
  The fix is one more line in `build/BannedSymbols.txt`.
- Not banned, and stated as review items: SQL text through the model builder and through the connection of the
  context. "No in-memory database" is a review item of the testing doc too: `PackageReferenceTests` does not read
  the project files of the test projects.
- The blocker of `STATE.md` about record 0002 and the testing doc is answered by record 0003 and the section
  "Database tests". This plan did not change `STATE.md`.
- Plan 15 reads the section "Health checks" of `code-architecture.md` as this plan left it.

## Known Stubs

None.

## For the owner

Nothing in this plan needs the owner. Record 0003 lists what the tests cannot show until Phase 33; it is the text
to read if that list should be longer or shorter.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- The database is part of monitoring, and the tag rules are in place for the next dependency.
- Raw SQL cannot be compiled, so the data access of Phase 2 starts under the rule.
- The docs and the records say what the database tests do today and when that changes.
- Requirement I18N-01 is shared by every plan of the phase; it is not marked complete here, because sibling plans
  are still open.

## Self-Check: PASSED

- The three created files exist on disk.
- The commits `68b5ad7`, `befcf5c`, `04444a4`, `720a78e` and `0083851` are ancestors of HEAD, and the evaluation
  scope of plan 01-09 resolves to them.
- The key links are present: `DatabaseHealthCheck.Name` and `DatabaseHealthCheck.Tag` in `DalRegistration.cs`,
  `Tags` in `HealthResponseWriter.cs`, `BannedSymbols.txt` in the project file of the integration tests.
- Every acceptance criterion of the three tasks and the three verify commands were run again and pass.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
