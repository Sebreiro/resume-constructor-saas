---
phase: 04-library-core
plan: 12
subsystem: database
tags: [ef-core, sqlite, change-log, concurrency, library, integration-tests]

requires:
  - phase: 04-library-core
    provides: the library classes of the domain (04-01, 04-05), the owned tables with their filter and check (04-09), the port ILibraryStore (04-08), the use cases on a store in memory (04-10)
provides:
  - LibraryStore, the implementation of ILibraryStore that reads and changes the library of one account
  - ChangeCapture, which writes one change and its entries inside the save of ResumeDbContext
  - ResumeDbContext.BeginChange with a ChangeStamp, the only way to name the action of a save
  - Five writers of states, with one list that finds them (StateWriters)
  - LibraryFiller, which stores a full library through the port, and FailingLogInterceptor
  - Decision record 0009, and the rule how a new kind is recorded (user-data.md)
affects: [04-13, 04-14, 04-15, 04-16, 04-23, phase-05, phase-06, phase-16, phase-20]

actuals:
  tokens: 42510
  tasks: 3
  commits: 5
plan_head_before: 4c6f8735fe0b530a54546a03fc089b21ad762a06
plan_head_after: c7d51c7dae3a5f52b48af9be17582959c88a0f94

tech-stack:
  added: []
  patterns:
    - "A record is made by the save itself: detect changes, check the owner, refuse rows of the log, capture, save"
    - "The counter is tracked before the rows it guards, so a save between the two reads is noticed"
    - "A beaten change runs again in a new context; a context whose save failed is never saved again"
    - "A test places the other save by hand, in front of a transaction or between two reads"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ChangeCapture.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ChangeStamp.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/IStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/StateWriters.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ContactStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/JobStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/RoleStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/BulletStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ProfileStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Library/LibraryStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/ChangeLogTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryUseCaseStoreTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryFiller.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/FailingLogInterceptor.cs
    - src/backend/docs/decisions/0009-library-items-and-the-change-log.md
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DalLog.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedContextTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedSaveTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedModelTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedModelCheck.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/docs/testing.md
    - src/backend/docs/user-data.md
    - src/backend/AGENTS.md

key-decisions:
  - "The capture is a step of the save of ResumeDbContext, after the owner check, and not an interceptor"
  - "A row of the log that is in the save before the capture runs is refused, so a row made by hand and a second save of a failed context meet the same guard"
  - "The capture never reads the counter of the library itself; a context that does not hold it cannot save a library"
  - "A change is tried five times, each time in a new context with a new look for the account and a new moment"
  - "The names in a state are the names of the columns, and a test compares both for every kind"
  - "The line of a beaten try has the event id 2001 and the level Information, and holds the number of the try only"

patterns-established:
  - "A new kind of item gets a writer in StateWriters and a place in LibraryFiller; a table that is not recorded gets a reason in OwnedModelCheck.NotRecorded"

requirements-completed: [ACCT-07, LIB-01, LIB-03, LIB-04]

coverage:
  - id: D1
    description: "A change of a library and its record are stored together or not at all"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ChangeLogTests.cs#Change_AddAJob_WritesOneSetWithTwoEntries"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs#Change_LogCannotBeWritten_StoresNothingAtAll"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs#SaveChanges_LibraryRowWithoutAnAction_Throws"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs#SaveChanges_LogRowThatTheCaptureDidNotMake_Throws"
        status: pass
    human_judgment: false
  - id: D2
    description: "A state holds every stored field of every kind"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ChangeLogTests.cs#State_EveryKind_HoldsEveryStoredField"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/OwnedModelTests.cs#Model_OwnedTable_IsRecordedOrOnTheSecondList"
        status: pass
    human_judgment: false
  - id: D3
    description: "Saves at one moment all hold, one after the other, and none writes over what it did not see"
    requirement: LIB-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs#Change_FiveAtOnce_AllHoldWithoutAGap"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs#Change_AnotherSaveBetweenTheReads_AnswersVersionChanged"
        status: pass
    human_judgment: false
  - id: D4
    description: "A change that changes nothing is a success without a record"
    requirement: LIB-04
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ChangeLogTests.cs#Change_TheSameValues_WritesNothingAndAnswersDone"
        status: pass
    human_judgment: false
  - id: D5
    description: "The use cases answer the same on the stored library as on the one in memory"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryUseCaseStoreTests.cs#EveryUseCase_OnTheStoredLibrary_AnswersAsInMemory"
        status: pass
    human_judgment: false

duration: 27min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 12: The library store and its change log Summary

**The library is stored through one port. The save of the context writes the record of each change itself, in the same transaction, and a beaten save is made again on fresh rows, five times at most.**

## Performance

- **Duration:** 27 min
- **Tasks:** 3
- **Files changed:** 28

## Accomplishments

- `ResumeDbContext` captures one change and one entry for each touched item inside its save. A save without an action,
  a hand-made row of the log, a changed or deleted row of the log and a second save of a failed context all throw.
- `LibraryStore` reads and changes a library. It reads the counter before the items, so a save between the two reads is
  noticed too.
- The use cases of wave 3 behave the same on the stored library. A permanent test makes the same calls on both stores.
- Record 0009 says how an item is stored, ordered, deleted and recorded.

## Task Commits

1. **Task 1: a job is added through the store and the log says so** - `247dec2` (feat)
2. **Task 2: the saves that fail, lose and forget** - `f918fc8` (test, red), `19f6e38` (feat, green)
3. **The use cases on the stored library** (beyond the plan's tasks) - `55783ba` (test)
4. **Task 3: record 0009 and the documents** - `c7d51c7` (docs)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| `ChangeLogTests`, `OwnedContextTests`, `OwnedSaveTests` (Task 1) | 40 passed |
| The red run of Task 2: `LibrarySaveTests`, `OwnedModelTests` | 22 of 36 failed; evidence check `RED_EVIDENCE_OK` |
| All classes of Tasks 1 and 2 with `AccountStoreTests`, the three use case classes and `LibraryUseCaseStoreTests`, at the end | 185 passed |
| `ResumeConstructor.Core.ArchitectureTests` | 35 passed |

The full suite was not run, as the plan says.

## Breaks

Each break was a scratch edit of production code, run against `LibrarySaveTests`, `ChangeLogTests`, `OwnedModelTests`,
`OwnedContextTests`, `OwnedSaveTests` and `LibraryUseCaseStoreTests` (77 tests), and then undone.

| Break | Red | Tests that name it |
|-------|-----|--------------------|
| The capture is taken away | 42 | `Change_AddAJob_WritesOneSetWithTwoEntries`, `Change_EditAJob_HoldsBothStates`, `Change_DeleteAJob_RecordsEverythingUnderIt`, `SaveChanges_LibraryRowWithoutAnAction_Throws`, `EveryUseCase_OnTheStoredLibrary_AnswersAsInMemory` |
| The record is written by a second save, and its write fails | 20 | `Change_LogCannotBeWritten_StoresNothingAtAll`. The others are red because this break also takes the guards out of the save |
| A row of the log may be added, changed or deleted by hand | 13 | `SaveChanges_LogRowThatTheCaptureDidNotMake_Throws` (4 of 4), `SaveChanges_ChangedOrDeletedLogRow_Throws` (8 of 8), `SaveChanges_AfterAFailedSave_Throws` |
| The same, but only when an action is named | 7 | The cases with an action of the same three tests |
| A save without an action stays silent | 2 | `SaveChanges_LibraryRowWithoutAnAction_Throws` (both forms of saving) |
| One try in place of five | 7 | `Change_AnotherSaveBetweenTheReadAndTheWrite_KeepsBoth`, `Change_FiveAtOnce_AllHoldWithoutAGap`, `Change_FirstChangeOfALibraryTwiceAtOnce_KeepsBoth`, `Change_BeatenFiveTimes_Throws` |
| The counter is read after the items | 1 | `Change_AnotherSaveBetweenTheReads_AnswersVersionChanged` |
| The store does not look for the account | 1 | `Change_AccountDeletedMeanwhile_AnswersNothingAndStoresNothing` |
| A writer forgets one field | 2 | `State_EveryKind_HoldsEveryStoredField`, `Change_AddAJob_WritesOneSetWithTwoEntries` |
| A kind has no writer | 10 | `Model_OwnedTable_IsRecordedOrOnTheSecondList` |

**The use cases on the real store.** For one scratch run `InMemoryLibraryStore` passed every call on to the real store.
All 82 tests of `LibraryUseCaseTests`, `ProfileAndContactUseCaseTests` and `WorkUseCaseTests` passed, with their
assertions unchanged. With a fault in the read of the real store 33 of them were red, so the run did use it. In that
run a beaten try was a throw-away run on a library that was read before; real beaten saves are proved by
`LibrarySaveTests`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing proof] The use cases on the real store have a permanent test**
- **Found during:** after Task 2
- **Issue:** The plan has no lasting test that the two stores behave alike, and the use case tests run in memory only.
- **Fix:** `LibraryUseCaseStoreTests` makes one run of calls on both stores and compares every answer. The refusals
  `ListFull` and `LibraryFull` are not in that run; the scratch run covered them.
- **Files:** `ResumeConstructor.Core.IntegrationTests/Library/LibraryUseCaseStoreTests.cs`, outside the plan's list
- **Commit:** `55783ba`

**2. [Rule 2 - Missing proof] More tests than the plan names**
- `Change_AnotherSaveBetweenTheReads_AnswersVersionChanged`, `SaveChanges_AfterAFailedSave_Throws` (the prohibition of
  LIB-03), `SaveChanges_WithoutTheCounter_Throws`, `BeginChange_BeforeTheSaveOfTheLast_Throws`,
  `SaveChanges_DeletedItem_ComesBackWithARecordAndChangesOnlySo` and `Change_NothingInAnEmptyLibrary_MakesNoCounter`.

**3. [Rule 3 - Blocking] Three expected numbers in `OwnedContextTests` changed**
- **Issue:** Its library had an invented change with 2 entries. Such a row is refused now, and the real change of the
  same library has 8 entries, one for each item.
- **Fix:** The library is stored through the port, and the number of entries is 8 in the two lists of row counts and in
  one assertion. What the tests prove is the same. The deleted bullet is marked by a bulk write, so there is still one
  change.
- **Commit:** `247dec2`

**4. [Rule 3 - Blocking] `OwnedSaveTests` adds its two entries without the guards**
- **Issue:** The test proves that the key of the database refuses an entry under the change of another account. The save
  of the product now refuses every hand-made entry before the database sees it.
- **Fix:** The two entries are saved by a small context of the test with the same mapping and no guards. The role under
  the job of another account still goes through the guarded context.
- **Commit:** `247dec2`

**5. [Rule 1 - Bug in a new test] Two red cases were red for another reason**
- **Issue:** In the red run, the two cases that delete a change failed inside EF Core at the removal, because its
  entries were loaded, and not at the missing guard.
- **Fix:** The test loads the change without its entries, so the guard is reached. The break with hand-made rows turns
  these cases red for the right reason.
- **Commit:** `19f6e38`

**Total deviations:** 5. No check was weakened, and one file is outside the plan's list.

## Known Stubs

None.

## For the owner

How long history is kept is open until the history phase (`.planning/QUESTIONS.md`). Until then every earlier and
deleted wording stays until the account is deleted.

## Notes for later plans

- **Plan 13:** `ILibraryStore` is registered in `AddDal` as a singleton. `AddLibrary` still has to be called in
  `ApplicationRegistration`, and the Application docs are untouched.
- **Plans 13 to 16 and 23:** `LibraryFiller.FillAsync(factory, accountId)` stores every kind in one change and gives the
  ids. `AddJobAsync` and `ChangeAsync` make further changes.
- **Plan 16:** EF Core itself writes an Error line with the exception (event id 10000) for a beaten save, also when the
  next try holds. The constraint errors seen here named columns and no values. Whether these lines should be quieter is
  a question of the log settings, which this plan does not touch.
- **Phase 5:** a new kind needs a writer, a place in `LibraryFiller` and its calls in `LibraryUseCaseStoreTests`.
- `.planning/WINDOWS.md` was not written, because it is shared and nothing was left open.

## Next Phase Readiness

The routes of the library can be built on the use cases and the store.

## Self-Check: PASSED

- Every file under `key-files` exists in the worktree.
- The commits `247dec2`, `f918fc8`, `19f6e38`, `55783ba` and `c7d51c7` are ancestors of HEAD.
