---
phase: 05-library-sections
plan: 08
subsystem: database
tags: [dotnet, ef-core, sqlite, migration, change-log, library]

requires:
  - phase: 05-library-sections
    provides: The nine new kinds of the domain with their checked values (plan 06)
  - phase: 05-library-sections
    provides: The general add, edit, order and deletion, the pinned numbers of the kinds and actions (plan 04)
provides:
  - The columns of the nine kinds in `library_item`, by one migration `LibrarySections` that only adds
  - A record in the change log for each add, edit, order and deletion of the nine kinds
  - StateText, the written form of an optional text in a state
  - A full library of 27 items in the tests, with one list of ids per list of the library
affects: [05-09, 05-11, 05-13, 05-14, 05-15, library, change-log]

actuals:
  tokens: 43100
  tasks: 3
  commits: 3
plan_head_before: 5bf6462d8ac6bc6e9ac01aa9688a2e92c9b04dd8
plan_head_after: db5655128b0a566fe91e12a8287a1569a0446533

tech-stack:
  added: []
  patterns:
    - A kind has a mapping of its columns, a state writer and a number in ChangedItemKind, and no query of its own
    - A test of stored data captures every log entry of its host and looks for the typed texts in them

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Library/FlatKindMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Library/GroupedKindMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/StateText.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/SummaryStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/EducationStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/SpokenLanguageStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ProjectStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/CertificationStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/SkillGroupStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/SkillStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/CustomSectionStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/CustomItemStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20270102010609_LibrarySections.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20270102010609_LibrarySections.Designer.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Library/LibraryItemMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ChangedItemKind.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/StateWriters.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/BulletStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/ResumeDbContextModelSnapshot.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryFiller.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/ChangeLogTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedContextTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedSaveTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs
    - src/backend/docs/user-data.md

key-decisions:
  - "The first item of each list in LibraryFiller has a value in every field and the second as few as its kind allows, so missing values are always tested"
  - "AddSections of LibraryFiller can be called on any loaded library, so OwnedContextTests fills the same 18 items beside its own rows"
  - "Logged values are looked for in the store test and in the migration test, not only in the later tests of the routes"

patterns-established:
  - "StateText.Write writes each formatted text of a state, also the one that is never missing"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "An item of each kind is stored with every value and read again the same by a second host; a missing text is null in the database; all seven levels come back"
    requirement: LIB-08
    verification:
      - kind: integration
        ref: "IntegrationTests/Persistence/OwnedContextTests.cs#Save_EveryKindOfTheSections_ComesBackToANewHostAsItWasStored, Save_EveryLevelOfALanguage_ComesBack"
        status: pass
    human_judgment: false
  - id: D2
    description: "An add, an edit, an order and a deletion of each kind are recorded with every stored column before and after; children are recorded in the change of their parent"
    requirement: LIB-06
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/ChangeLogTests.cs#State_EveryKind_HoldsEveryStoredField, State_BeforeAnEditOfEveryKind_IsTheRowAsItWasStored, State_BeforeADeletionInTheSections_IsTheRowAsItWasStored, State_BeforeADeletionOfAGroupAndASection_HoldsWhatStandsUnderThem, Change_TurnEachListOfTheSections_IsRecordedAndReadAgain"
        status: pass
    human_judgment: false
  - id: D3
    description: "A filled database of Phase 4 goes up, down and up with every row, key, foreign key and index unchanged"
    verification:
      - kind: integration
        ref: "IntegrationTests/Persistence/MigrationChainTests.cs#Migrate_LibraryStoredBeforeTheSections_KeepsEveryRowAndKey"
        status: pass
    human_judgment: false
  - id: D4
    description: "The order of every list is its stored position and is the same after the library is read again"
    requirement: LIB-11
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/ChangeLogTests.cs#Change_TurnEachListOfTheSections_IsRecordedAndReadAgain"
        status: pass
    human_judgment: false
  - id: D5
    description: "Rows of the nine kinds belong to one account: another account does not read them, a parent of another account is refused, and the deletion of an account deletes its own only"
    verification:
      - kind: integration
        ref: "IntegrationTests/Persistence/OwnedContextTests.cs#Read_TwoOwnersInTurn_EachSeesOnlyItsOwnRows, DeleteAccount_WithAFullLibrary_LeavesNoRow; OwnedSaveTests.cs#SaveChanges_GroupOrSectionOfAnotherAccount_IsRefusedByTheDatabase"
        status: pass
    human_judgment: false
  - id: D6
    description: "No log entry of any level holds a typed text when the store saves and reads, or when the migration runs"
    verification:
      - kind: integration
        ref: "IntegrationTests/Persistence/OwnedContextTests.cs#Save_EveryKindOfTheSections_ComesBackToANewHostAsItWasStored; MigrationChainTests.cs#Migrate_LibraryStoredBeforeTheSections_KeepsEveryRowAndKey"
        status: pass
    human_judgment: false

duration: 22min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 08: The nine kinds in the database and in the change log Summary

**28 nullable columns for nine kinds in one migration that only adds, a change log entry with every stored field for
each change of them, and a filled Phase 4 database that goes up, down and up unchanged**

## Performance

- **Duration:** about 22 min
- **Started:** 2027-01-02T01:01Z
- **Completed:** 2027-01-02T01:23Z
- **Tasks:** 3
- **Files changed:** 28

## Accomplishments

- EF Core fills each of the nine kinds and reads back equal values, missing dates, links and texts included.
- The migration `20270102010609_LibrarySections` has 28 `AddColumn` on `library_item`, all nullable, and nothing else.
  The one scaffolded in task 1 was removed with the EF tool. No second one exists.
- Each kind has a state writer. `StateText` writes an optional text, and the writer of a bullet uses it too.
- `LibraryFiller` makes 27 items, two in each list, and `Filled` has one list of ids for each list.

`REQUIREMENTS.md`, `STATE.md` and `ROADMAP.md` were not changed. `requirements-completed` above copies the plan: the
requirements have their storage only, and still need use cases, routes and the app.

## Task Commits

1. **Task 1: a spoken language from the store to the change log** - `eaf2153` (feat)
2. **Task 2: the columns of all nine kinds, in one migration** - `4f5b242` (feat)
3. **Task 3: the state of every kind, the full library, the walks** - `db56551` (feat)

### Red before green

- **Task 1:** the new test failed on its assertion, no change was recorded. It passed with the writer.
- **Task 2:** the migration test was proved by faults put into the migration, each restored afterwards. It failed for a
  dropped index, for a column that is not nullable with a default, for lost values, and for a foreign key missing from
  the migration and its model. A foreign key dropped only in `Up` does not fail it: SQLite's rebuild writes the key again
  from the model, so the database is right.
- **Task 3:** before the eight writers, 8 of 86 tests were red: one of `OwnedModelTests`, three of `OwnedContextTests` and
  four of `ChangeLogTests`. The new tests of reading back and of the keys were green at once, because task 2 had mapped
  the kinds. The faults below prove them.

The tests and the code of a task are in one commit. The evidence classifier of the planning tool was not run.

## The pinned places

| Place | Result |
|-------|--------|
| BT 1, 2, 3 | Done: `ItemsOfAFullLibrary` is 27 and the fill asserts it, two items in each list, `BulletIds = ids[7..9]` |
| BT 4, 35 | Done: both places of `WrongUserTests` use `LibraryFiller.ItemsOfAFullLibrary` |
| BT 5 | Unchanged, it holds by the fill. The walk also checks now that the number of a recorded kind is that of the item |
| BT 6 | Done: one edit for each new kind, which changes every column |
| BT 7 | Done, see below |
| BT 8 | Done: `CountedEntities` is 24 |
| BT 9 | Done, see below |
| BT 10 | Done, see below |
| BT 11 | Done: its rows grew by 18, so it is 26 entries, as a named constant |
| BT 12 | Done, see below |

The silent places, and the test that covers each of the nine kinds there:

| Place | Kinds | Test | The fault that made it fail |
|-------|-------|------|-----------------------------|
| BT 7 | Summary, Education, SpokenLanguage, Project, Certification, a single Skill, a single CustomItem | `ChangeLogTests.State_BeforeADeletionInTheSections_IsTheRowAsItWasStored` | The writer of a skill taken out |
| BT 7 | SkillGroup with two skills, CustomSection with two items: three entries in one change each | `ChangeLogTests.State_BeforeADeletionOfAGroupAndASection_HoldsWhatStandsUnderThem` | The writer of a skill taken out |
| BT 9 | All nine, one count each | The tests of `AccountStoreTests` that call `CountRowsAsync` | The count of custom items taken out |
| BT 10 | All nine, one line each in `ReadOwnersAsync` | `OwnedContextTests`: `Read_TwoOwnersInTurn_…`, `Read_ContextWithoutAnOwner_…`, `DeleteAccount_WithAFullLibrary_…` | The line of custom items taken out |
| BT 12 | Skill and CustomItem. The other seven have no parent, so no key to a parent exists for them | `OwnedSaveTests.SaveChanges_GroupOrSectionOfAnotherAccount_IsRefusedByTheDatabase` | Foreign keys switched off in the connection |

More faults that failed as they should: a missing text written as an empty list, the end of a custom item written from
its start, and logging of values switched on (both log checks failed). Every fault was restored.

## Checks

| Check | Result |
|-------|--------|
| Build of the solution, Release | 0 warnings, 0 errors |
| The ten classes of task 3 | 182 of 182 passed |
| Other users of the filler: bullets, contacts, jobs, roles, order, change log route, limits, secrets in logs | 237 of 237 passed |
| `ResumeConstructor.Core.ArchitectureTests`, after the last edit | 36 of 36 passed |
| Migration searched for `AlterColumn`, `CreateTable`, `CreateIndex`, `DropForeignKey`, `AddForeignKey` | nothing found |
| Lock files and project files | unchanged |

The whole backend suite was not run, as the plan says.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] A check that the store and the migration log no typed text**
- **Found during:** Task 3
- **Issue:** The plan prohibits a typed text in the log, and leaves the search to plans 14 and 15, which search what the
  routes log. They do not run this migration on a filled database.
- **Fix:** Two tests capture every log entry of their host at the lowest level and look for the stored texts.
- **Files modified:** `OwnedContextTests.cs`, `MigrationChainTests.cs`
- **Commit:** `db56551`

**2. The test of the older deletions has another name**
- `State_BeforeADeletionOfEveryKind_…` is now `State_BeforeADeletionInTheWorkHistory_…`, because it covers the four older
  kinds only. Its helper also checks the action of the change now. No assertion was removed.

### Files outside the list of the plan

- `ResumeConstructor.Core.DAL/ChangeLog/BulletStateWriter.cs`: the action of task 3 asks for it (it uses `StateText`).

## Known Stubs

None.

## For the owner

- An older build cannot read a local database that holds the new kinds. Delete the local database file when you go back
  to an older build.

## Notes for later plans

- A mapped kind without a state writer is stored with no record and no error. Only `OwnedModelTests` and `ChangeLogTests`
  notice it.
- `LibraryFiller.Filled` has `SummaryIds`, `SkillGroupIds`, `SkillIds`, `EducationIds`, `SpokenLanguageIds`, `ProjectIds`,
  `CertificationIds`, `CustomSectionIds` and `CustomItemIds`. The skills and the custom items stand under the first group
  and the first section. No two texts of the filler are the same, so a later test can look for each.
- `WrongUserTests` compares the JSON of the library without the new lists. The plan that adds them to the contract has to
  extend it.
- The comment of `LibraryItem.ParentId` in the domain names only the older kinds. The file is outside this plan, so it was
  left.
- On the way down EF Core logs the warning 20410, because SQLite rebuilds the table with foreign keys off. The
  application only migrates up, so it does not show there.

## Self-Check: PASSED

- The created files of `key-files` exist, and the three commits are ancestors of `HEAD`.
- `commits: 3` is measured with `git rev-list --count` from the recorded base.
