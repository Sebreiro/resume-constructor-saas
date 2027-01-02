---
phase: 06-resume-selection
plan: 09
subsystem: database
tags: [ef-core, sqlite, migration, change-log, scope, resume, user-data]

requires:
  - phase: 06-resume-selection
    provides: "Plan 01: Resume, ResumeItem, ResumeSection and FixedSection of the domain"
  - phase: 06-resume-selection
    provides: "Plan 02: IChangeCounter, ChangeStamp.ScopeId, and Scope, ScopeIdOf and IsDeleted of a state writer"
provides:
  - "The tables resume, resume_item, resume_section and resume_revision, in the one migration Resumes"
  - "The scope 2 of the change log with its counter ResumeRevision"
  - "The kinds 101, 102 and 103 of the change log with a state writer each"
  - "ResumeFiller, which stores a resume with every form of a row for the tests"
affects: [06-10, 06-16, 06-19, 06-25, phase-08, phase-09, phase-16, phase-20]

actuals:
  tokens: 39964
  tasks: 3
  commits: 3
plan_head_before: ac894fc45c4768c12ebd0e7869603fd62025fe97
plan_head_after: 60db5d1b3275d3fdc8f31eef913e4d2929e9bf08

tech-stack:
  added: []
  patterns:
    - "A key between two tables of one owner carries the owner and has no delete rule"
    - "A test of a migration names the migration it stops at, and reads no table that is not there yet"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Resumes/ResumeItemMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Resumes/ResumeRevision.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Resumes/ResumeItemStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20270102110435_Resumes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeFiller.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/StateWriters.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/ChangeLogTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedModelTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs

key-decisions:
  - "ResumeFiller writes exactly the rows the plan names, and not a whole order, so each form of a row stands alone"
  - "The refusals of the database are proved with the mapping alone, so no guard of the context answers first"
  - "The tests of the migration Resumes read no table of a resume by its columns, so a later column does not break them"

patterns-established:
  - "The kinds of the change log are split at ChangedItemKind.Resume: below it is a library, from it on a resume"

requirements-completed: [RES-01, RES-02, RES-11]

coverage:
  - id: D1
    description: "A resume with one tick is stored and recorded in one save, as change 1 of the scope 2 with the action 1010"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "ChangeLogTests.cs#SaveChanges_ResumeWithOneTick_WritesOneSetInTheScopeOfTheResume"
        status: pass
    human_judgment: false
  - id: D2
    description: "A state of each kind of a resume holds every stored field, before and after a change, and a deleted resume has no state after"
    requirement: RES-11
    verification:
      - kind: integration
        ref: "ChangeLogTests.cs#State_EveryKindOfAResume_HoldsEveryStoredField"
        status: pass
      - kind: integration
        ref: "ChangeLogTests.cs#State_BeforeAChangeOfAResume_IsTheRowAsItWasStored"
        status: pass
    human_judgment: false
  - id: D3
    description: "The database refuses a second row about one item or one section in a resume"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "OwnedModelTests.cs#SaveChanges_SecondRowAboutOneThingInAResume_IsRefusedByTheDatabase"
        status: pass
    human_judgment: false
  - id: D4
    description: "The database refuses a row that names an item or a resume of another account, and a query gives only own resumes that exist"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "OwnedModelTests.cs#SaveChanges_RowOfAResumeThatNamesAnotherAccount_IsRefusedByTheDatabase"
        status: pass
      - kind: integration
        ref: "OwnedModelTests.cs#Read_ResumesOfTwoAccounts_GivesOnlyTheOwnOnesThatExist"
        status: pass
    human_judgment: false
  - id: D5
    description: "The deletion of an account leaves no row of it in any table"
    verification:
      - kind: integration
        ref: "AccountStoreTests.cs#DeleteAccount_WithALibraryAndAResume_LeavesNoRowOfIt"
        status: pass
    human_judgment: false
  - id: D6
    description: "A filled database takes the migration up, down and up again and keeps every row and every older table"
    verification:
      - kind: integration
        ref: "MigrationChainTests.cs#Migrate_LibraryStoredBeforeTheResumes_KeepsEveryRowAndTable"
        status: pass
      - kind: integration
        ref: "MigrationChainTests.cs#Migrate_DownAndUpWithAResume_LosesTheResumeAndKeepsItsChanges"
        status: pass
    human_judgment: false

duration: 17min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 09: The tables of a resume Summary

**A resume, its ticks and places, the order of its sections and its counter stand in four new tables whose keys start
with the owner, and each change of a resume is recorded in the scope 2 of the change log.**

## Performance

- **Duration:** 17 min
- **Started:** 2027-01-02T11:01:55Z
- **Completed:** 2027-01-02T11:18:22Z
- **Tasks:** 3
- **Files:** 23 (11 new, 12 changed)

## Accomplishments

- The migration `20270102110435_Resumes` holds four `CreateTable`, three `CreateIndex` and four `DropTable`, as
  scaffolded, and nothing else.
- `ResumeRevision` counts the changes of one resume. The three writers give their own `Scope`, `ScopeIdOf` and
  `IsDeleted`, and only the one of the resume can say that a row is deleted.
- Every list of the tests that names the tables knows the four new ones. None was loosened.
- The README of the data access describes the tables, their keys and indexes, the two places of the order of the
  sections, the scope 2, and what a way down loses.

## Task Commits

1. **Task 1: a resume with one ticked item is stored, recorded and counted** - `5abf4dc1` (feat)
2. **Task 2: owner, keys, deletion and the lists** - `3558052b` (test)
3. **Task 3: the way up, down and up again, and the README** - `60db5d1b` (test)

## Checks

| Check | Result |
|-------|--------|
| Build of the solution, Release | 0 warnings, 0 errors |
| The nine test classes that the three tasks name, after the last edit | 148 of 148 passed |
| ArchitectureTests, after the last edit | 36 of 36 passed |
| `dotnet ef migrations has-pending-model-changes` | no changes |
| Lock files and project files | unchanged |

**Seen failing first**

- The two walks over the kinds in `ChangeLogTests` failed while they expected every kind.
- `OwnedModelTests` (the recorded tables), eight cases of `AccountStoreTests` and two of `MigrationChainTests` (through
  `StoredLibraryRows`) failed before their lists were extended.
- The list of the time columns is silent. With `resume.deleted_at` taken out of the model in a try, its test failed.
- The mappings were there before the tests of task 2, so each new test was tried against a broken one: without the unique
  indexes, without the keys to the resume and the item, without the cascade of `resume_section`, and with an open filter
  of deleted resumes. All four failed. The migration was put back each time.
- The older test of the sections failed at the newest migration and passes at its own. The two new ones failed against a
  migration that also changed an old table and deleted changes of scope 2.

## Decisions Made

- `ResumeFiller` stores two fixed sections with a place, as the plan says, and not all seven. A real order names every
  section, so a test of a whole order makes it with `UserResume`.
- The refusals by the database go through a context with the mapping alone. In the context of the product the capture of
  the change would answer first for a foreign resume, and the key would not be proved.
- The tests at the migration `Resumes` count the rows of a resume and do not read their columns, so a column of a later
  phase does not break them.

## Deviations from Plan

None in scope. Three notes:

- **Where the cases of task 2 stand.** The plan asks for them beside those of the library, which are in `OwnedSaveTests`
  and `OwnedContextTests`. Neither file is in its list, so the keys and the filters are proved in `OwnedModelTests` and
  the deletion in `AccountStoreTests`.
- **One more test than asked for in task 1:** the states before a rename, a tick and a move, and of a deletion, because
  the log is the only place where a wrong `IsDeleted` shows.
- **Commit types.** Task 2 and 3 change tests and a document only, so both are `test` and no `feat` follows them.

No file outside the list was changed, beside the two scaffolded files that the plan announces.

## Issues Encountered

None that stayed.

## Known Stubs

None.

## For the owner

Nothing. The pull request has to say that going back to an earlier migration deletes the resumes of a database. Their
changes stay in the log.

## Next Phase Readiness

- **Plan 16:** make the `ResumeRevision` together with the resume, and read it before the other rows. The stamp is
  `ChangeScope.Resume` with the id of the resume. `resume_item`, `resume_section` and `resume_revision` have no filter of
  deleted ones, so the store reads the resume first and answers that it is not found before it reads them.
- **Plans 16 and 19:** `ResumeFiller.FillAsync` takes the `Filled` of `LibraryFiller` and gives the ids of the resume and
  of the four items it names. `AddAsync` stores a resume with rows of the test, and `SaveAsync` saves a context as one
  change. A second resume with a second call is allowed.
- **Still open, in files outside this plan:** `OwnedContextTests` does not read the four tables in its walks over the
  owned sets. `docs/user-data.md` still says that the list `NotRecorded` holds the counter of a library and the two
  tables of the log. The README of the integration tests does not name `ResumeFiller`.
- **Requirements:** RES-01, RES-02 and RES-11 stay open in the list until the later plans that share them are done.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*

## Self-Check: PASSED

The created files are there, and the three commits are on the branch.
