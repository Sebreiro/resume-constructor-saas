---
phase: 06-resume-selection
plan: 16
subsystem: database
tags: [dotnet, ef-core, sqlite, resume, change-log, concurrency, isolation]

requires:
  - phase: 06-resume-selection
    provides: UserResume and the port IResumeStore of plan 01, the scoped capture and BeatenSaves of plan 02, the four tables and ResumeRevision of plan 09, ResumeService and InMemoryResumeStore of plan 10
  - phase: 04-library-core
    provides: LibraryStore as the model, OwnedContexts, WriteSeam, FailingLogInterceptor and LibraryFiller
provides:
  - ResumeStore, the store of the product behind IResumeStore
  - AddResumes, which registers ResumeService, so the host answers the use cases of the resumes
  - The log line 2007 of a beaten save of a resume
  - ResumeFiller.SignInWithAResumeAsync and Filled.Library for the tests of the routes
affects: [06-19, 06-25]

actuals:
  tokens: 28418
  tasks: 2
  commits: 2
plan_head_before: 3e4010ff258440a63fcff0bfa0b4361dbefb4f0b
plan_head_after: 3d46e47ee040b1f40bafa1d2cb209f517cb90094

tech-stack:
  added: []
  patterns:
    - "A store that only looks at the library reads it by a projection, so its context holds no item"
    - "Rows without a filter for deleted rows are read only after the row that has one"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Resumes/ResumeStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Resumes/ResumeRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/ResumeStoreTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/ResumeSaveTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DalLog.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ApplicationRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeFiller.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/InMemoryResumeStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md

key-decisions:
  - "A resume without its counter is a fault that throws; only a creation makes a counter"
  - "A creation goes through BeatenSaves too, for the answer of an account that is deleted meanwhile"

patterns-established:
  - "Saves that have to meet wait at a gate before their transactions, and the count of beaten lines proves that they met"

requirements-completed: [RES-01, RES-02, RES-11]

coverage:
  - id: D1
    description: "A resume, its ticks and both orders are read by another host, each as one change in the scope of the resume"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "ResumeStoreTests.cs#EveryUseCase_OnTheStoredResume_IsOneChangeThatAnotherHostReads"
        status: pass
      - kind: integration
        ref: "ResumeStoreTests.cs#ShowItems_TickThatIsThereAlready_AddsNoChange"
        status: pass
      - kind: integration
        ref: "ResumeStoreTests.cs#Record_TickAndOrder_NamesTheItemsWithoutTheirTexts"
        status: pass
    human_judgment: false
  - id: D2
    description: "The list has the newest resume first, and then the higher id"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "ResumeStoreTests.cs#List_ResumesOfOneMomentAndAnOlderOne_GivesTheNewestFirstAndThenTheHigherId"
        status: pass
    human_judgment: false
  - id: D3
    description: "Nothing of another account and nothing of a deleted resume is read or changed, and the library stays as it is"
    requirement: RES-11
    verification:
      - kind: integration
        ref: "ResumeStoreTests.cs#EveryUseCase_ForeignDeletedOrUnknownResume_IsNotFoundAndChangesNothing"
        status: pass
      - kind: integration
        ref: "ResumeStoreTests.cs#ShowItems_ItemOfAnotherAccount_IsNotFoundAndStoresNothing"
        status: pass
      - kind: integration
        ref: "ResumeStoreTests.cs#EveryUseCase_OfAResume_HoldsNoItemAndLeavesTheLibraryAsItIs"
        status: pass
    human_judgment: false
  - id: D4
    description: "Saves of one resume at one moment all hold, five tries at most, and a failed one stores nothing"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "ResumeSaveTests.cs#ShowItems_FiveAtOnce_AllHoldWithoutAGap"
        status: pass
      - kind: integration
        ref: "ResumeSaveTests.cs#ShowItems_OneItemWithoutARowTwiceAtOnce_MakesOneRowAndTheLaterHolds"
        status: pass
      - kind: integration
        ref: "ResumeSaveTests.cs#ShowItems_BeatenFiveTimes_Throws"
        status: pass
      - kind: integration
        ref: "ResumeSaveTests.cs#EveryChange_LogCannotBeWritten_StoresNothingAtAll"
        status: pass
      - kind: integration
        ref: "ResumeSaveTests.cs#Create_TwoAtOnceWithOnePlaceLeft_StoresBothAndRefusesTheNext"
        status: pass
    human_judgment: false
  - id: D5
    description: "A change raises the counter of its own resume only, and no row moves from one resume to another"
    requirement: RES-11
    verification:
      - kind: integration
        ref: "ResumeSaveTests.cs#SaveChanges_CountersOfTwoResumesAndTheLibrary_RaisesOnlyTheNamedOne"
        status: pass
      - kind: integration
        ref: "ResumeSaveTests.cs#SaveChanges_RowThatMovesToAnotherResume_Throws"
        status: pass
    human_judgment: false

duration: 20min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 16: The Store of the Resumes Summary

**`ResumeStore` keeps the resumes of an account in the database: each press is one change with a number of its own resume, saves at one moment all hold, and the library is only looked at.**

## Accomplishments

- The host registers the store and `ResumeService`, so every use case of a resume runs on the database.
- A try reads the counter first, then the resume, then its rows, then an outline of the library without texts. A
  resume that is deleted, unknown or of another account ends the read before its rows.
- A creation stores the resume and its counter in one save, as change 1.
- The two cases that plan 09 left open are proved: several counters in one context, and a row that moves between two
  resumes.

## Task Commits

1. **Task 1: a created and ticked resume is read by another host** - `10807af8` (feat)
2. **Task 2: saves that meet, saves that fail, and the two READMEs** - `3d46e47e` (test)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | no warning, no error |
| Task 1: `ResumeStoreTests`, `ResumeUseCaseTests`, `LibraryUseCaseStoreTests`, `HostSettingsTests` | 56 passed, and again after the commit |
| Task 2: `ResumeSaveTests`, `ResumeStoreTests`, `LibrarySaveTests`, `OwnedSaveTests`, `OwnedContextTests` | 97 passed |
| `ResumeConstructor.Core.ArchitectureTests`, after the last edit | 36 passed |

- **The scope id taken out of `ChangeCapture.CounterOf`:** only the test of the three counters failed, of 16. The file
  is back as it was.
- **The counter read after the rows:** only `ShowItems_AnotherSaveBetweenTheReads_IsMadeAgain` failed, of 16. The file
  is back as it was.
- **Not seen failing first:** the other new tests passed at their first run, because the store was written before them.
- **Saves that meet:** each waits before its transaction until all have read, and fails after ten seconds alone. The
  tests also count the lines of beaten tries.
- `ResumeStore.cs` has no loop and no `catch`, and no test waits a fixed time.
- The full suite was not run.

## Decisions Made

- A resume without a counter throws, for a read and for a change. The message names no id.
- A creation cannot be beaten, because its counter is new. It goes through `BeatenSaves` for the account that is deleted
  meanwhile, which answers as gone.

## Deviations from Plan

**1. [Plan text] Five beaten tries write four log lines, not five**
- **Found during:** Task 2
- **Issue:** The plan expects five lines. `BeatenSaves` writes one for each try that is made again, so the fifth try
  writes none and its error reaches the caller. Its README says so, and the library works the same way.
- **Resolution:** The test expects five tries and four lines. `BeatenSaves` is unchanged.

**2. [Rule 3 - Blocking] `ResumeSaveTests` has a gate of its own**
- **Found during:** Task 2
- **Issue:** `PairGate` takes two calls, and the gate for five is private in `LibrarySaveTests`. Neither file is in
  this plan.
- **Fix:** A small private gate in `ResumeSaveTests`, which repeats the one of `LibrarySaveTests`.

**3. [Rule 2 - Missing proof] Four cases beside the plan**
- A save between the first two reads, a resume deleted meanwhile, a resume without its counter, and a deletion that
  keeps the rows.

---

**Total deviations:** 3. **Impact:** none on the scope; no file outside the plan was changed.

## Issues Encountered

These files are outside this plan and are now out of date:

- `ResumeConstructor.Core.Application/docs/README.md` still says that `AddApplication` does not register
  `ResumeService`, and its table does not name `ResumeRegistration`.
- `src/backend/docs/user-data.md` does not name the resumes or `ResumeStore`.
- `src/backend/docs/testing.md` does not name the new test classes.
- `OwnedContextTests` does not read the four tables of a resume.
- No decision record says yet that an account can hold 201 resumes. The README of the data access layer says it.

## For the owner

Nothing.

## Next Phase Readiness

- **Plan 19:** `IResumeService` is registered. `ResumeFiller.SignInWithAResumeAsync` gives a signed-in account with a
  filled resume, and `Filled.Library` gives the ids of its library.
- **Plan 25:** the points under Issues Encountered.

## Self-Check: PASSED

Every file named above exists, and both commits are ancestors of the head of this branch.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
