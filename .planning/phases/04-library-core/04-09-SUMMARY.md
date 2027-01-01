---
phase: 04-library-core
plan: 09
subsystem: database
tags: [dotnet, ef-core, sqlite, isolation, query-filter, migration]
status: complete

# Dependency graph
requires:
  - phase: 04-library-core
    provides: "plan 05: the library of the domain and IOwnedEntity; plan 06: record 0008 and the bans on a lifted filter and on bulk writes"
provides:
  - "Five tables of user data in the migration Library: library, profile, library_item, change_set, change_entry"
  - "OwnedContexts.OpenAsync, the one opener of a context for an account"
  - "OwnerFilter: the filter owner on every entity that implements IOwnedEntity, read from the context at every query"
  - "OwnerCheck: both forms of saving refuse a new, changed or deleted row of another account"
  - "OwnedModelCheck: the walk over the model that fails on a table without an owner, with a list of six exceptions"
  - "user-data.md: what a table, a use case, a port, a job and a test of user data need"
affects: [04-12, 04-13, 04-14, 04-15, 04-16, 04-21, library routes, resumes, account export and deletion, row-level security]

# Actuals - chars/4 over the realized diff (197,448 characters of git diff base..HEAD, 938 lines of it scaffolded additions to the model snapshot and the designer file)
actuals:
  tokens: 49362
  tasks: 3
  commits: 6
plan_head_before: 32b1081cd52827d3807fd7f580fed757b57a48d3
plan_head_after: eaca442dea6fb68287638a27186214cba5c69ef5

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A named query filter that reads a property of the context, so one cached model serves every owner"
    - "A key between two owned rows starts with the owner on both sides and has the delete rule NoAction"
    - "A check over the model returns a list of findings, and small models with one mistake each prove it"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/OwnedContexts.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/OwnerFilter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/OwnerCheck.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/FormattedTextConverter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/PartialDateConverter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Library/LibraryItemMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ChangeSet.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20270101110349_Library.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedContextTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedSaveTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedModelCheck.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedModelTests.cs
    - src/backend/docs/user-data.md
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/TimeConventionTests.cs

key-decisions:
  - "The owner of a context is set once; setting it again throws, also with the same id"
  - "The check on save compares the owner a row was read with and the owner it would get, and names only the kind and the key of the row"
  - "The check over the model also looks at the primary key, at every foreign key with its delete rule, and at a hierarchy that is stored in a second table"
  - "ChangeSet has a navigation to its entries, so a read with an include is proved too"

patterns-established:
  - "A new table of user data follows the eight steps of user-data.md, and OwnedModelTests fail until it does"

# The plan's requirements, copied. They are shared with later plans of the phase and are not finished by this one.
requirements-completed: [ACCT-07, LIB-01, LIB-03, LIB-04]

coverage:
  - id: D1
    description: "A context that is opened for an account reads only the rows of that account, and a context without an owner reads none"
    requirement: "ACCT-07"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/OwnedContextTests.cs#Read_TwoOwnersInTurn_EachSeesOnlyItsOwnRows"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/OwnedContextTests.cs#Read_ContextWithoutAnOwner_FindsNothing"
        status: pass
    human_judgment: false
  - id: D2
    description: "A save refuses a new, changed or deleted row of another account and a change of the owner, and stores nothing"
    requirement: "ACCT-07"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/OwnedSaveTests.cs (19 runs)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The database refuses a row whose parent belongs to another account"
    requirement: "ACCT-07"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/OwnedSaveTests.cs#SaveChanges_ParentOfAnotherAccount_IsRefusedByTheDatabase"
        status: pass
    human_judgment: false
  - id: D4
    description: "A table without an owner, a key or the filter fails a test, and six tables are the only exceptions"
    requirement: "ACCT-07"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/OwnedModelTests.cs (9 tests)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The profile, the contacts, the jobs, the roles and the bullets are stored and come back as they were, with their runs and dates"
    requirement: "LIB-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/OwnedContextTests.cs#Save_RunsAndDates_ComeBackAsTheyWereStored"
        status: pass
    human_judgment: false
  - id: D6
    description: "Deleting an account with a full library leaves no row of it, and a sign-up writes no row of a library"
    requirement: "ACCT-07"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/OwnedContextTests.cs#DeleteAccount_WithAFullLibrary_LeavesNoRow"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs"
        status: pass
    human_judgment: false

# Metrics
duration: 26min
completed: 2027-01-01
---

# Phase 4 Plan 09: The tables of user data and their isolation Summary

**Five SQLite tables hold the library and its change log. A filter that reads the owner from the context, a check on
both forms of saving, keys that carry the owner, and a test over the whole model keep each account's rows apart.**

## Performance

- **Duration:** about 26 minutes
- **Completed:** 2027-01-01
- **Tasks:** 3 of 3
- **Files:** 35 (22 created in DAL and the tests' persistence folder, 1 new document, 12 changed)

## Accomplishments

- The migration `Library` makes `library`, `profile`, `library_item`, `change_set` and `change_entry`. Each has
  `account_id`, never null, with a foreign key to `account` that deletes the rows with the account.
- `OwnedContexts` opens a context for one account. `ResumeDbContext` puts the filter `owner` on every owned entity,
  and both forms of its save run `OwnerCheck` first.
- `OwnedModelCheck` walks the model. Six tables are its only exceptions, each with a reason.
- `src/backend/docs/user-data.md` says what a new table, use case, port, job or test of user data needs.

## Task Commits

1. **Task 1: the tables, the filter and the opener** - `bf744cf` (feat)
2. **Task 2: the check on save** - `ba611df` (test), `bf0aded` (feat), `eaca442` (test, a gap that the proofs found)
3. **Task 3: the check over the model, and the documents** - `a461a57` (test), `49200f5` (feat)

### RED and GREEN

| Task | RED | Record | GREEN |
|------|-----|--------|-------|
| 2 | 10 of 18 runs of `OwnedSaveTests` failed on an assertion, with an empty check | `RED_EVIDENCE_OK` | 63 of 63 |
| 3 | 4 of 8 tests of `OwnedModelTests` failed on an assertion, with an empty check | `RED_EVIDENCE_OK` | 33 of 33 |

`Check_SampleWithASecondTable_FindsIt` was added after the check existed, so it has no RED run.

## The guards, each proved by breaking it

Each row is a scratch change that was undone. The run was `OwnedModelTests`, `OwnedContextTests`, `OwnedSaveTests`,
`AccountStoreTests` and `MigrationChainTests`. A change of the schema got a migration scaffolded from the broken model.

| What was taken away | Tests that turned red |
|---------------------|-----------------------|
| The filter (the call of `OwnerFilter.Apply`) | `Read_TwoOwnersInTurn_EachSeesOnlyItsOwnRows`, `Read_ContextWithoutAnOwner_FindsNothing`, `Read_DeletedItem_IsFoundByNobody`, `Model_OwnedTable_HasAColumnAKeyAndTheFilter`, `Model_FilterOfAnOwnedTable_ReadsTheOwnerOfTheContext` |
| The read of the owner from the context (a fixed value in the model) | `Read_TwoOwnersInTurn_EachSeesOnlyItsOwnRows`, `Read_DeletedItem_IsFoundByNobody`, `Save_RunsAndDates_ComeBackAsTheyWereStored`, `Model_FilterOfAnOwnedTable_ReadsTheOwnerOfTheContext`, `SaveChanges_RevisionRaisedMeanwhile_IsRefused` |
| The column `account_id` of `profile` | `Model_OwnedTable_HasAColumnAKeyAndTheFilter` ("profile: has no column account_id that is never empty"), `Read_TwoOwnersInTurn_EachSeesOnlyItsOwnRows`, `Read_ContextWithoutAnOwner_FindsNothing`, `Read_DeletedItem_IsFoundByNobody`, `DeleteAccount_WithAFullLibrary_LeavesNoRow` |
| The interface of `ChangeEntry` | The tests do not compile (`CS0311` in `OwnedContextTests`) |
| The owner of a new table (a scratch table `stray`) | `Model_EveryTable_IsOwnedOrOnTheListWithAReason`, `Model_OwnedTable_HasAColumnAKeyAndTheFilter` |
| The check in `SaveChanges` | The four `isAsync: False` runs: new, changed and deleted row of another account, and the context without an owner |
| The check in `SaveChangesAsync` | The same four with `isAsync: True`, and `SaveChanges_ErrorOfTheCheck_NamesNoContent` |
| The comparison of the owner a row was read with | `Run_OwnerOutsideTheKeyChanges_Throws(isGivenAway: False)` |
| The comparison of the owner a row would get | At first **none**; after `eaca442` `Run_OwnerOutsideTheKeyChanges_Throws(isGivenAway: True)` |
| The owner in the key from an item to its parent | `SaveChanges_ParentOfAnotherAccount_IsRefusedByTheDatabase`, `Model_OwnedTable_HasAColumnAKeyAndTheFilter` |
| `NoAction` on that key (`Restrict` instead) | `DeleteAccount_WithAFullLibrary_LeavesNoRow`, `Model_OwnedTable_HasAColumnAKeyAndTheFilter` |

## Checks

| Check | Result |
|-------|--------|
| Build of the solution, Release | 0 warnings, 0 errors |
| The nine test classes that the three tasks name, after the last edit | 105 passed, 0 failed |
| `ResumeConstructor.Core.ArchitectureTests` after the last edit | 35 passed, 0 failed |
| `ReferentialAction.Restrict` in the migration | 0 |
| `CreateTable(` in the migration | 5 |
| "six tables" in the DAL document | 0 |
| `git status` after the proofs | clean |

The full suite was not run; that is the work of the end of the phase.

## Decisions Made

- The owner of a context is set once, and the opener refuses the empty id.
- EF Core already refuses another owner for a stored row, because `account_id` is part of every key of today. The check
  compares both owners anyway, for a later table whose key does not hold it. A small model in the tests proves that.
- The model check covers more than the plan names: the primary key, every foreign key with its delete rule, and a kind
  that is stored in a second table.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The start-up project of the migration command**
- **Found during:** Task 1
- **Issue:** the command of the plan names CompositionRoot as the start-up project, and the tool refuses it, because
  the host does not reference the design-time package.
- **Fix:** the start-up project was DAL, as for the earlier migrations. The files are unedited.
- **Commit:** `bf744cf`

**2. [Rule 1 - Bug] One half of the check on save had no proof**
- **Found during:** the proofs after Task 3
- **Issue:** without the comparison of the new owner no test failed.
- **Fix:** the test of a changed owner now runs in both directions.
- **Files modified:** `OwnedSaveTests.cs`
- **Commit:** `eaca442`

### Added beyond the plan

Tests for the owner that is set twice, for the revision that was raised meanwhile, for the expression of the filter,
for keys without the owner, and for a second table.

**Files changed outside the plan's list:** none.

## Issues Encountered

- SQLite cannot rebuild `library_item` in a second migration when its key to itself changes ("foreign key mismatch").
  The proof of the loose key therefore scaffolded the whole migration again. A later change of that key needs care.

## Known Stubs

None. Nothing outside the tests calls `OwnedContexts` and `LibraryCounter.RaiseRevision` yet; the ports of the next
plans do.

## For the owner

Nothing.

## Next Phase Readiness

- A port opens its context with `OwnedContexts.OpenAsync(accountId, cancellationToken)`.
- Plan 12 overrides the save again: `OwnerCheck` has to stay first, and its rows of the change log pass the check only
  with the owner of the context.
- `IgnoreQueryFilters()` in a test lifts `deleted` too; `IgnoreQueryFilters([OwnerFilter.Name])` lifts only the owner.
- For plan 21: record 0008 says "The tables, the filter, the check on save and the library routes come with the library
  in Phase 4". The first three exist now, so that sentence can name only the routes. `testing.md` still does not list
  the folder `Domain/`. Neither was changed here.

## Self-Check: PASSED

The created files exist, the six commits are in the history of the branch, and the work tree is clean.
