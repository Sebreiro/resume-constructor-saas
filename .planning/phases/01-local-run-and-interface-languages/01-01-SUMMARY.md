---
phase: 01-local-run-and-interface-languages
plan: 01
subsystem: database
tags: [dotnet, ef-core, sqlite, migrations, minimal-api, integration-tests]

# Dependency graph
requires: []
provides:
  - "GET /api/service-status through API, Application, DAL, EF Core and a SQLite file"
  - "The projects Application.Abstractions, Application, DAL.Abstractions and DAL, listed in the solution"
  - "The EF Core context ResumeDbContext with the empty Baseline migration 20261230150136"
  - "The start-up step DatabaseMigrator, which makes the database folder and applies the committed migrations"
  - "The setting Database:Path, with the environment variable Database__Path as its override"
  - "A new SQLite file per test host in ResumeApiFactory, deleted with the factory"
  - "The local tool dotnet-ef 10.0.16 and the EF Core pins [10.0.16]"
affects: [01-04, 01-06, 01-07, 01-10, 01-11, 01-12, 01-13, persistence, service-status, test-harness]

# Actuals: chars/4 over the realized diff
actuals:
  tokens: 18942
  tasks: 1
  commits: 1
plan_head_before: ed29e1550ca031fd8b02a4e333563ee2f9355011
plan_head_after: 367148dee4cbfc13e274892b5349691e3ff24ec1

# Tech tracking
tech-stack:
  added:
    - "Microsoft.EntityFrameworkCore.Sqlite [10.0.16]"
    - "Microsoft.EntityFrameworkCore.Design [10.0.16] (private to DAL)"
    - "dotnet-ef 10.0.16 (local tool, rollForward off)"
  patterns:
    - "DAL registration takes IConfiguration and the content root path, reads Database:Path once and registers the context factory with a closure, so no service provider is used"
    - "One class, DatabaseProvider, names the database engine"
    - "A DAL service takes IDbContextFactory<ResumeDbContext> and makes a short-lived context per call"
    - "An internal class that the container builds has a public constructor"
    - "Scaffolded migration files are committed as EF Core writes them; one .editorconfig section marks only DAL/Migrations as generated code"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseFile.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseProvider.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseMigrator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseStatusReader.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DesignTimeContextFactory.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261230150136_Baseline.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261230150136_Baseline.Designer.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/ResumeDbContextModelSnapshot.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Persistence/IDatabaseStatusReader.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ApplicationRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ServiceStatus/ServiceStatusService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/ServiceStatus/IServiceStatusService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/ServiceStatus/ServiceState.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ServiceStatus/ServiceStatusEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ServiceStatus/ServiceStatusResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ServiceStatus/ServiceReadiness.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs
  modified:
    - src/backend/resume-constructor-core/Directory.Packages.props
    - src/backend/resume-constructor-core/.config/dotnet-tools.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.slnx
    - src/backend/resume-constructor-core/.editorconfig
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Program.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs

key-decisions:
  - "Directory.Packages.props pins the two EF Core packages that DAL references (the SQLite provider and the design-time package); the core package arrives through them and is fixed by the lock files"
  - "DatabaseFile.Resolve turns the configured path into a full path against the content root; the constructor takes a path as it is, for the design-time factory"
  - "ServiceStatusService and DatabaseStatusReader are singletons: they hold no state, and the context factory is a singleton"
  - "The status test compares the body with the expected JSON object as JSON values, so it fails on any extra member"
  - "The handler maps ServiceState to ServiceReadiness with a switch that throws for a value with no contract value, as the health writer does"

patterns-established:
  - "Layer registration: one public static class per implementation project (ApplicationRegistration.AddApplication, DalRegistration.AddDal), everything else internal"
  - "Status route shape: an internal static endpoint class with one handler that takes the application port and the request's cancellation token and returns TypedResults.Ok of a contract DTO"
  - "Test database: ResumeApiFactory makes a temp folder per factory and passes a new file name through UseSetting for Database:Path"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "GET /api/service-status on the real host answers 200 with the JSON body {\"status\":\"Ready\"}, through API, Application, DAL, EF Core and SQLite"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs#GetServiceStatus_MigratedDatabase_Returns200Ready"
        status: pass
    human_judgment: false
  - id: D2
    description: "The host makes the SQLite file and its folder when they are missing and applies the committed migrations at start, with no container and no database server"
    verification:
      - kind: other
        ref: "the built host started once with the default Database:Path: .local/data/ was missing before, held resume-constructor.db after, and the route answered {\"status\":\"Ready\"}"
        status: pass
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release (46 tests, every host migrates a new file)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every host built by ResumeApiFactory has its own new SQLite file in a temp folder, and the folder is gone after the factory is disposed"
    verification:
      - kind: other
        ref: "no folder resume-constructor-tests-* was left in the temp folder after the run of the 46 integration tests; no test asserts it yet"
        status: pass
    human_judgment: false
  - id: D4
    description: "The Baseline migration is committed as EF Core scaffolds it, and one .editorconfig section marks only ResumeConstructor.Core.DAL/Migrations/*.cs as generated code"
    verification:
      - kind: other
        ref: "dotnet ef migrations has-pending-model-changes --project ResumeConstructor.Core.DAL --startup-project ResumeConstructor.Core.DAL --configuration Release (exit 0)"
        status: pass
      - kind: other
        ref: "grep -c generated_code .editorconfig gives 1; the Migrations folder holds exactly the three scaffolded files"
        status: pass
    human_judgment: false
  - id: D5
    description: "The integration test project references DAL and DAL.Abstractions directly, and every lock file is restored with the new references"
    verification:
      - kind: other
        ref: "dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode (exit 0)"
        status: pass
    human_judgment: false

# Metrics
duration: 10min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 01: End-to-end service status Summary

**`GET /api/service-status` answers `{"status":"Ready"}` through API, Application and DAL from a SQLite file that the host makes and migrates at start with EF Core 10.0.16, and every test host gets a database file of its own**

## Performance

- **Duration:** 10 min
- **Started:** 2026-12-30T14:53:55Z
- **Completed:** 2026-12-30T15:04:32Z
- **Tasks:** 1
- **Files modified:** 42 (19 of them are the scaffolded migration files and lock files)

## Accomplishments

- The first product route works end to end on the real host: the handler asks `IServiceStatusService`, the
  application service asks `IDatabaseStatusReader`, and the reader asks EF Core whether the file opens and no
  migration is pending.
- Four new projects are in the solution: `Application.Abstractions`, `Application`, `DAL.Abstractions` and `DAL`.
  EF Core is referenced by the DAL project file only.
- The host applies the committed migrations at every start and makes the database folder and file when they are
  missing. The schema is made by the migration chain only.
- The empty `Baseline` migration is committed exactly as `dotnet ef` wrote it.
- `ResumeApiFactory` gives every host a new SQLite file in a temp folder of the factory and deletes the folder
  when it is disposed.

## Task Commits

1. **Task 1: End-to-end "service status" — one path from the route to the SQLite file** - `367148d` (feat)

The task is a tracer. After its commit the verify command was run again and passed, and the plan has no
expansion task.

## Files Created/Modified

Paths are under `src/backend/resume-constructor-core/`.

- `Directory.Packages.props` - the persistence item group with the two EF Core pins
- `.config/dotnet-tools.json` - the local tool `dotnet-ef` 10.0.16
- `ResumeConstructor.Core.slnx` - the four new projects
- `.editorconfig` - the section `[ResumeConstructor.Core.DAL/Migrations/*.cs]` with `generated_code = true`
- `ResumeConstructor.Core.Application.Abstractions/ServiceStatus/` - `IServiceStatusService`, `ServiceState`
- `ResumeConstructor.Core.Application/` - `ApplicationRegistration`, `ServiceStatus/ServiceStatusService`
- `ResumeConstructor.Core.DAL.Abstractions/Persistence/IDatabaseStatusReader.cs` - the DAL port
- `ResumeConstructor.Core.DAL/DalRegistration.cs` - `AddDal(configuration, contentRootPath)`
- `ResumeConstructor.Core.DAL/Persistence/` - `ResumeDbContext`, `DatabaseFile`, `DatabaseProvider`,
  `DesignTimeContextFactory`, `DatabaseMigrator`, `DatabaseStatusReader`
- `ResumeConstructor.Core.DAL/Migrations/` - `20261230150136_Baseline.cs`, its `.Designer.cs` and
  `ResumeDbContextModelSnapshot.cs`
- `ResumeConstructor.Core.API.Abstractions/` - `ApiRoutes.ServiceStatus`, `ServiceStatus/ServiceStatusResponseDto`,
  `ServiceStatus/ServiceReadiness`
- `ResumeConstructor.Core.API/` - `ServiceStatus/ServiceStatusEndpoint`, the `MapGet` line and the corrected
  summary in `ApiRegistration`
- `ResumeConstructor.Core.CompositionRoot/` - `Program.cs` calls `AddApplication` and `AddDal`; `appsettings.json`
  has `Database:Path`
- `ResumeConstructor.Core.IntegrationTests/` - the factory with a database file per host,
  `ServiceStatus/ServiceStatusEndpointTests`, the references to `DAL` and `DAL.Abstractions`
- `packages.lock.json` of the four new projects, and of `API`, `CompositionRoot` and `IntegrationTests`

## Decisions Made

- **Two EF Core pins, not three.** `Directory.Packages.props` pins the SQLite provider and the design-time
  package, as the plan says. The core package `Microsoft.EntityFrameworkCore` comes through them at 10.0.16 and
  the lock files fix it.
- **`DatabaseFile.Resolve`.** The resolution of a relative path against the content root is a static method of
  `DatabaseFile`, so `AddDal` only reads the setting. The constructor takes a path as given, which the
  design-time factory uses.
- **Singletons.** `ServiceStatusService` and `DatabaseStatusReader` hold no state and depend on the singleton
  context factory.
- **The test compares JSON values.** The body is compared with `{"status":"Ready"}` through
  `JsonElement.DeepEquals`, so an extra member fails the test and whitespace does not.
- **Where a choice was open, the safest default was taken:** the hosted service only makes the folder and
  migrates; the error line and the health check stay with plan 06, as the plan says.

## Deviations from Plan

None - the plan was executed as written.

Two checks were run beyond the plan's verify command, and no file was changed for them:

- The whole `IntegrationTests` project was run once (46 tests, all passed), because the shared host factory
  changed and every existing test builds a host through it. The other two test projects were not run.
- The built host was started once on a free local port with the default `Database:Path`, asked for the status
  route and stopped by its process id. The database file it made in the worktree was deleted afterwards.

## Verification

| Check | Result |
|-------|--------|
| The status test before the path existed (red) | failed with 404, as expected |
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ServiceStatusEndpointTests"` | passed, 1 of 1; run again after the commit, passed |
| `dotnet ef migrations has-pending-model-changes ...` in the solution folder | exit 0, "No changes have been made to the model since the last migration." |
| `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode` | exit 0 |
| `grep -c` counts: solution 2, pins 2, tool 2, appsettings 1, test project 2, `generated_code` 1 | all as the plan expects |
| `Migrations/` holds exactly three files, and `Up` and `Down` of the baseline are empty | yes |
| Temp folders `resume-constructor-tests-*` left after the test runs | 0 |
| `EnsureCreated` in the C# sources | 0 mentions |
| EF Core in a project file other than DAL | none |

`ProjectDocumentationTests` and `SourceFileTests` were not run, as the plan says. They fail on this commit until
plan 04 adds the four `docs/README.md` files, the changed dependency lists and the changed generated-code rule
with record 0004.

## Threat Model

- T-01-01: the body is one contract enum, and the test fails on any other member.
- T-01-02: the connection string is built by `SqliteConnectionStringBuilder` from the resolved full path.
- T-01-03: the `.editorconfig` section names the one glob `ResumeConstructor.Core.DAL/Migrations/*.cs`.
- T-01-SC: exact pins `[10.0.16]`, `rollForward` off for `dotnet-ef`, committed lock files, and the restore in
  locked mode passes.

No surface outside the threat model was added.

## Issues Encountered

- The first build failed on two style rules in `DalRegistration.cs` (`IDE0005`, an unused using, and `IDE0007`,
  a local that must be `var`). Both were fixed in the code before the migration was scaffolded.
- On Windows `dotnet restore --force-evaluate` writes every lock file with CRLF line ends. Four lock files with
  no change in content showed as modified until they were staged; git stores LF, so they are not in the commit.

## Notes for the next plans

- EF Core writes its commands at the Information level: a host start adds 11 lines of the category
  `Microsoft.EntityFrameworkCore.Database.Command` and 2 of `Microsoft.EntityFrameworkCore.Migrations` to the
  log. This plan sets no log level for them.
- Branches that no test reaches yet: the `NotReady` answer, the `DbException` path and the "cannot connect" path
  of `DatabaseStatusReader`, the missing `Database:Path` in `AddDal`, and the throw for an unknown state in the
  handler. Plan 06 owns the proofs of "not ready" and of a file that cannot be made; the coverage gate is
  measured at the end of the phase.
- `.gitignore` does not skip SQLite files by extension yet. The default file is under `.local/`, which is
  skipped, and the design-time factory's `design-time.db` was never made by the two `dotnet ef` commands.
- The id of the baseline migration is `20261230150136_Baseline`.

## For the owner

Nothing in this plan needs the owner.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- The backend path that plans 04, 06, 07 and 10 build on is in place, with the names the plan fixed:
  `ApiRoutes.ServiceStatus`, `ServiceStatusResponseDto`, `ServiceReadiness`, `IServiceStatusService`,
  `ServiceState`, `IDatabaseStatusReader`, `DalRegistration.AddDal`, the setting `Database:Path`.
- Plan 04 must run next for the backend: until it does, two classes of the architecture tests fail on the new
  projects and on the scaffolded files.

## Self-Check: PASSED

- The created files named above exist on disk.
- Commit `367148d` is an ancestor of HEAD, and the evaluation scope of plan 01-01 resolves to it.
- The key links are present: `AddDal` in `Program.cs`, `IServiceStatusService` in the endpoint,
  `IDatabaseStatusReader` in the application service, `Database:Path` in the test factory.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
