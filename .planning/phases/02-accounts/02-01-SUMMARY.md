---
phase: 02-accounts
plan: 01
subsystem: database
tags: [efcore, sqlite, aspnet-identity, data-protection, migrations, architecture-tests]

requires:
  - phase: 01-foundation
    provides: ResumeDbContext with the empty baseline migration, DalRegistration.AddDal, the migration chain tests and the package reference test
provides:
  - The table account in the committed migration Accounts (20261231011654), with pk_account, ux_account_normalized_email and ux_account_normalized_user_name
  - The model-wide time convention UtcTicksConverter, set once in ResumeDbContext.ConfigureConventions
  - ResumeDbContext applies every mapping class of the DAL assembly, so a later entity adds a mapping class and does not edit the context
  - The account entity Account on Identity's user type with a Guid key, internal to DAL
  - Identity's user manager with the EF Core stores registered in DalRegistration.AddDal, with unique addresses
  - The two package pins at 10.0.16 and the three rewritten lock files
  - The EF Core package test widened to every package whose name contains EntityFrameworkCore
  - Decision record 0005 and the entity exemption in the type rules
affects: [02-05, 02-07, 02-17, phase-03-google-sign-in, phase-04, phase-33]

actuals:
  tokens: 12762
  tasks: 2
  commits: 2
plan_head_before: 468c308d5231c3137d3a6ed65015d244fe934398
plan_head_after: 1c10847262f035de64cd1b078150bfbeb290d59e

tech-stack:
  added:
    - Microsoft.AspNetCore.Identity.EntityFrameworkCore [10.0.16]
    - Microsoft.AspNetCore.DataProtection.EntityFrameworkCore [10.0.16]
  patterns:
    - "One mapping class per entity (IEntityTypeConfiguration), beside the entity; the context applies every mapping class of the assembly"
    - "Every table, column, key and index is named in snake_case in the mapping; no naming package"
    - "Every DateTimeOffset is stored as UTC ticks by one convention of the context; no mapping sets a time conversion"
    - "Configuration methods are passed as method groups (ConfigureIdentity)"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/Account.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/UtcTicksConverter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261231011654_Accounts.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261231011654_Accounts.Designer.cs
    - src/backend/docs/decisions/0005-accounts-on-identity-inside-dal.md
  modified:
    - src/backend/resume-constructor-core/Directory.Packages.props
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ResumeConstructor.Core.DAL.csproj
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/ResumeDbContextModelSnapshot.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Projects/PackageReferenceTests.cs
    - src/backend/docs/code-architecture.md
    - src/backend/AGENTS.md

key-decisions:
  - "The four address columns of account (user_name, normalized_user_name, email, normalized_email) are NOT NULL with a length of 256; the plan left this open, and a unique index lets any number of rows with NULL in, so required columns are what keeps one account per address"
  - "The language column has a length of 16; SQLite ignores it, PostgreSQL will use it"
  - "The Account constructor takes id, email, language and createdAt and sets the user name to the address"
  - "The Data Protection package is pinned and referenced here and used by no code yet; plan 07 adds the key table"

patterns-established:
  - "Entity mapping: a mapping class beside the entity, split into small private methods to stay under the body limit"
  - "A package rule is widened by the name part it must contain, with the expected list unchanged"

requirements-completed: [ACCT-01]

coverage:
  - id: D1
    description: "The committed migration Accounts makes the table account, and the chain goes down and up again with no pending model change"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs#Migrate_DownAndUpAgain_RoundTrips"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs#CreateDbContext_AtDesignTime_HasNoPendingModelChanges"
        status: pass
    human_judgment: false
  - id: D2
    description: "Every DateTimeOffset of the model is stored as UTC ticks by one convention, present in the migration that makes the first table (created_at and lockout_end are INTEGER)"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs#CreateDbContext_AtDesignTime_HasNoPendingModelChanges"
        status: pass
      - kind: other
        ref: "grep of 20261231011654_Accounts.cs: created_at and lockout_end are table.Column<long>(type: \"INTEGER\"), no phone_number column"
        status: pass
    human_judgment: false
  - id: D3
    description: "Identity's user manager with its EF Core stores is registered in DAL on the one context, and a host with it starts and answers; the published document is unchanged"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*DatabaseStartupTests\" \"*ServiceStatusEndpointTests\" \"*ApiContractTests\" (11 + 8 + 13 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Only DAL references a package whose name holds EntityFrameworkCore, and the test fails for any other project"
    requirement: ACCT-01
    verification:
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests/Projects/PackageReferenceTests.cs#PackageReferences_InProductProjects_NameEfCoreOnlyInDal"
        status: pass
      - kind: other
        ref: "probe: the Identity stores package added to the API project file made the same test fail and name that file; the file was put back unchanged"
        status: pass
    human_judgment: false
  - id: D5
    description: "The account entity is the one recorded exemption of the entity rule: record 0005 and the type rules name it, and the docs tree stays valid"
    requirement: ACCT-01
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ...Projects ...Documentation (15 tests: DecisionRecordTests, MarkdownLinkTests, AgentIndexTests, ProjectDocumentationTests, PackageReferenceTests)"
        status: pass
    human_judgment: false
  - id: D6
    description: "Nothing else of Identity is registered: no endpoint group, no sign-in manager, no cookie scheme, no roles, no token provider"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs (13 tests; the served document equals the committed copy)"
        status: pass
    human_judgment: true
    rationale: "The plan marks this prohibition as verified by judgment: the contract tests prove that no route appeared, and a reader of DalRegistration.cs confirms that only AddIdentityCore and AddEntityFrameworkStores are called"

duration: 10min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 01: Account table, time convention and Identity in DAL Summary

**The table `account` on Identity's user type in a committed migration, every `DateTimeOffset` stored as UTC ticks by one convention, Identity's user manager with EF Core stores registered in DAL, and the rules of that shape: the widened package test and decision record 0005.**

## Performance

- **Duration:** 10 min
- **Started:** 2026-12-31T01:13:18Z
- **Completed:** 2026-12-31T01:23:00Z
- **Tasks:** 2
- **Files modified:** 18

## Accomplishments

- The two packages are pinned at `[10.0.16]` and referenced by DAL only. The forced restore changed the content of exactly three lock files (DAL, CompositionRoot, IntegrationTests), and the locked restore passes.
- `ResumeDbContext` sets the time convention once (`HaveConversion<UtcTicksConverter>()`) and applies every mapping class of its assembly.
- `Account` derives from `IdentityUser<Guid>` and adds `Language` and `CreatedAt`. `AccountMapping` names the table, the fourteen columns, the key and the two unique indexes in snake_case, marks `ConcurrencyStamp` as the concurrency token and leaves out the phone and two-factor members.
- The migration `20261231011654_Accounts` is committed as scaffolded: `created_at` and `lockout_end` are `INTEGER`, and there is no `phone_number` column.
- `AddDal` calls `AddIdentityCore<Account>` with `User.RequireUniqueEmail = true` and `AddEntityFrameworkStores<ResumeDbContext>()`, and nothing else of Identity.
- `PackageReferenceTests` matches every package whose name contains `EntityFrameworkCore`. Record 0005, the type rules, the DAL document and the backend index state the new shape.

## Task Commits

Each task was committed atomically:

1. **Task 1: The two packages, the time convention, the account table and Identity in DAL** - `c8391a4` (feat)
2. **Task 2: The rules this shape needs: the widened package test, the entity exemption and record 0005** - `1c10847` (docs)

## Files Created/Modified

- `src/backend/resume-constructor-core/Directory.Packages.props` - the two pins, each with a comment on its purpose
- `src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ResumeConstructor.Core.DAL.csproj` - the two package references
- `ResumeConstructor.Core.DAL/packages.lock.json`, `ResumeConstructor.Core.CompositionRoot/packages.lock.json`, `ResumeConstructor.Core.IntegrationTests/packages.lock.json` - rewritten by the forced restore
- `ResumeConstructor.Core.DAL/Persistence/UtcTicksConverter.cs` - the time convention
- `ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs` - `ConfigureConventions` and `OnModelCreating`
- `ResumeConstructor.Core.DAL/Accounts/Account.cs` - the account entity
- `ResumeConstructor.Core.DAL/Accounts/AccountMapping.cs` - the table `account`
- `ResumeConstructor.Core.DAL/Migrations/20261231011654_Accounts.cs`, `.Designer.cs`, `ResumeDbContextModelSnapshot.cs` - the scaffolded migration
- `ResumeConstructor.Core.DAL/DalRegistration.cs` - the Identity registration and its summary
- `ResumeConstructor.Core.DAL/docs/README.md` - the packages, the `Accounts/` row, the Identity rule, the entity exemption, the mapping rule, the time convention
- `ResumeConstructor.Core.ArchitectureTests/Projects/PackageReferenceTests.cs` - `EfCoreContainedName` and `ReferencesNameThatContainsEfCore`
- `src/backend/docs/decisions/0005-accounts-on-identity-inside-dal.md` - the record
- `src/backend/docs/code-architecture.md` - the entity rule with its one exemption; the sentence on `TimeProvider.System`
- `src/backend/AGENTS.md` - the link to record 0005

## Decisions Made

- **Required address columns.** `user_name`, `normalized_user_name`, `email` and `normalized_email` are `NOT NULL`, with a length of 256. The plan named the unique indexes and left nullability open. Identity's own default is nullable, and a unique index accepts many `NULL` rows, so the safer choice was taken: an account always has an address. The user manager sets all four before the insert. A later feature that needs an account without an address changes this with a migration.
- **Length of `language`.** 16 characters, enough for a language code with a region.
- **Constructor of `Account`.** It takes the id, the address, the language and the creation time, and sets the user name to the address. Plan 05 calls it.
- **The Data Protection package** is referenced with no code that uses it, as the plan asks; the DAL document says so. Plan 07 adds the key table.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The four address columns are required**
- **Found during:** Task 1 (the mapping)
- **Issue:** With Identity's default nullability, the unique indexes on the normalized columns would let any number of accounts with no address in, so "one account per address" would not hold in the database for those rows.
- **Fix:** `IsRequired()` and `HasMaxLength(256)` on the four address columns.
- **Files modified:** `ResumeConstructor.Core.DAL/Accounts/AccountMapping.cs`, the scaffolded migration files
- **Verification:** the migration shows `nullable: false` for the four columns; `MigrationChainTests` pass.
- **Committed in:** `c8391a4`

---

**Total deviations:** 1 auto-fixed (1 missing critical)
**Impact on plan:** The table is stricter than Identity's default and no wider than the plan. No scope creep.

## Issues Encountered

- **The forced restore rewrote all eleven lock files with Windows line endings.** Only three changed in content, as the research measured. Git showed the other eight as modified although their normalized content was the same, so their working copies were put back one by one with `git checkout -- <file>`, after a check that each had no content change. `git status` then showed the three expected lock files only.
- **The `dotnet ef` tool was not restored in the new checkout.** `dotnet tool restore` restored the pinned tool (10.0.16) from the committed manifest; no file changed.

## Checks run

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | exit 0 |
| Task 1 verify: `MigrationChainTests`, `DatabaseStartupTests`, `ServiceStatusEndpointTests`, `ApiContractTests` | 34 passed (2 + 11 + 8 + 13), 0 failed |
| Task 2 verify: namespaces `Projects` and `Documentation` of the architecture tests | 15 passed, 0 failed |
| `SourceFileTests` (the new source files and the migrations folder; not named by the plan, one second) | 6 passed, 0 failed |
| Probe: the Identity stores package in the API project file | the package test failed and named that file, as it must; the file was put back unchanged |

The whole backend suite, the Release build of the whole solution and the frontend checks were not run here; the caller runs them once at the end of the phase.

## For the owner

- `.planning/QUESTIONS.md`, row 41 (no phone and two-factor columns in the account table): the build assumes "keep".
- The four address columns are required (see Decisions Made). Say so if an account without an address must be possible.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 05 can add the account port and its adapter: `UserManager<Account>` and the scoped `ResumeDbContext` resolve, and `AddDal` takes one more line.
- Plan 07 adds the second migration, `AccountMailAndKeys`, on top of `20261231011654_Accounts`; a new entity needs only its class and its mapping class.
- Plan 17 adds the clock exception to the section "Time" of `code-architecture.md`; this plan added only the sentence on `TimeProvider.System`, which holds once plan 05 has written the registration of Application.
- The methods of the user manager that read claims, logins, roles or stored tokens fail on this model, as record 0005 states.

## Self-Check: PASSED

- Created files exist: `Account.cs`, `AccountMapping.cs`, `UtcTicksConverter.cs`, the two files of the migration, record 0005.
- Commits `c8391a4` and `1c10847` are ancestors of `HEAD`.
- Every acceptance criterion of both tasks was run again on the committed tree and passed.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
