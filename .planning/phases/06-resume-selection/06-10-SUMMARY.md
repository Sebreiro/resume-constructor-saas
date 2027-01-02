---
phase: 06-resume-selection
plan: 10
subsystem: application
tags: [dotnet, application, use-case, resume, selection, order, bounds]

requires:
  - phase: 06-resume-selection
    provides: UserResume, ResumeLimits, SectionPlace and the port IResumeStore of plan 01
  - phase: 04-library-core
    provides: LibraryOutcome, LibraryResultDto, LibraryFieldPaths and LibraryChangeRunner
provides:
  - IResumeService with eight use cases and its DTOs
  - ResumeService, which checks every value and bound before the store is asked
  - IdListCheck, the check of a list of ids with a bound and a path of its caller
  - InMemoryResumeStore, a store for tests that runs each change twice
affects: [06-16, 06-19, 06-25]

actuals:
  tokens: 25526
  tasks: 2
  commits: 3
plan_head_before: ac894fc45c4768c12ebd0e7869603fd62025fe97
plan_head_after: 320d6d028bf59442d19c7f5d6954535af4a9945c

tech-stack:
  added: []
  patterns:
    - "Every id a change can need is made before the store is asked, one for each entry of the request"
    - "The moment of a creation and of a deletion is the one the store gives to the run"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Resumes/IResumeService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Resumes/ResumeService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Resumes/ResumeMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/IdListCheck.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/InMemoryResumeStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/ResumeUseCaseTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryChangeRunner.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryFieldPaths.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md

key-decisions:
  - "The time of creation of a resume is the moment the store gives to the run, as the port says; only the id is made before"
  - "IdListCheck is generic over the entry, so one check serves ids and places of sections"
  - "A place that is nothing, names none, both or a section that does not exist becomes nothing in the mapping and is refused under sections"

patterns-established:
  - "The clock of the store in memory moves between the two runs of a beaten change, so an id or a moment made inside is found"

requirements-completed: [RES-01, RES-02, RES-11]

coverage:
  - id: D1
    description: "A resume is made with a checked name for the library of the account, and a 201st one is refused"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "ResumeUseCaseTests.cs#Create_ChangeThatRunsTwice_MakesOneEmptyResume"
        status: pass
      - kind: integration
        ref: "ResumeUseCaseTests.cs#Create_NameThatBreaksARule_IsRefusedBeforeTheStore"
        status: pass
      - kind: integration
        ref: "ResumeUseCaseTests.cs#Create_LibraryOfAnotherAccount_IsNotFoundBeforeTheStore"
        status: pass
      - kind: integration
        ref: "ResumeUseCaseTests.cs#Create_After200Resumes_IsListFull"
        status: pass
    human_judgment: false
  - id: D2
    description: "A tick of 1 to 500 items answers the whole resume, and 501 are refused before the store"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "ResumeUseCaseTests.cs#ShowItems_OneItem_AnswersTheWholeResume"
        status: pass
      - kind: integration
        ref: "ResumeUseCaseTests.cs#ShowItems_500And501Items_AreAcceptedAndRefused"
        status: pass
      - kind: integration
        ref: "ResumeUseCaseTests.cs#ShowItems_ChildOfAnItemThatIsNotIn_IsStoredAsItWasSent"
        status: pass
    human_judgment: false
  - id: D3
    description: "An order takes up to 200 items or 207 sections, and a place that does not name exactly one section is refused"
    requirement: RES-02
    verification:
      - kind: integration
        ref: "ResumeUseCaseTests.cs#OrderItems_200And201Items_AreAcceptedAndRefused"
        status: pass
      - kind: integration
        ref: "ResumeUseCaseTests.cs#OrderSections_207And208Places_AreAcceptedAndRefused"
        status: pass
      - kind: integration
        ref: "ResumeUseCaseTests.cs#OrderSections_PlaceThatNamesNotOneSection_IsRefusedBeforeTheStore"
        status: pass
    human_judgment: false
  - id: D4
    description: "A resume is renamed and deleted with the version the user saw"
    requirement: RES-11
    verification:
      - kind: integration
        ref: "ResumeUseCaseTests.cs#Rename_SeenVersionAndAnOlderOne_RaisesAndIsItemChanged"
        status: pass
      - kind: integration
        ref: "ResumeUseCaseTests.cs#Delete_SeenVersion_EndsTheResumeForEveryUseCase"
        status: pass
    human_judgment: false
  - id: D5
    description: "A foreign, a deleted and an unknown resume end alike for every use case"
    verification:
      - kind: integration
        ref: "ResumeUseCaseTests.cs#EveryUseCase_ResumeOfAnotherAccountOrOfNobody_IsNotFound"
        status: pass
    human_judgment: false
  - id: D6
    description: "The library keeps its bound and its path for an order"
    verification:
      - kind: integration
        ref: "LibraryUseCaseTests, FlatKindUseCaseTests, GroupedKindUseCaseTests, WorkUseCaseTests, ProfileAndContactUseCaseTests"
        status: pass
    human_judgment: false

duration: 14 min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 10: The use cases of a resume Summary

**One service with eight use cases stands between the routes and the store of the resumes. It checks every value and
the bounds of 500, 200 and 207 before the store is asked, and makes every id before the change that may run twice.**

## Performance

- **Duration:** 14 min
- **Started:** 2027-01-02T11:01Z
- **Completed:** 2027-01-02T11:16Z
- **Tasks:** 2
- **Files:** 17 (13 created, 4 changed)

## Accomplishments

- A resume is listed, read, made, renamed and deleted, its items are ticked or left out, and its items and sections get
  an order. Every change answers the whole stored resume, but the deletion.
- The check of a list of ids has its bound and its path as arguments. The library calls it with its own two, and its
  tests are unchanged.
- A place of a section with neither member, with both, with a section that does not exist, or named twice is refused
  under `sections` before the store is asked.

## Task Commits

1. **Task 1: a resume is made with a name and one item is ticked** - `c7352fc6` (feat)
2. **Task 2: rename, delete, both orders and the two READMEs** - `e7986395` (test), `320d6d02` (feat)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | no error |
| Task 1: `ResumeUseCaseTests` and the five use case classes of the library | 239 passed |
| Task 2: `ResumeUseCaseTests` and `LibraryUseCaseStoreTests` | 25 passed |
| `ResumeConstructor.Core.ArchitectureTests` | 36 passed |

- **Seen failing first.** Task 2: 11 of 24 tests failed before the use cases were written. The report was accepted as
  `RED_EVIDENCE_OK` for `Rename_SeenVersionAndAnOlderOne_RaisesAndIsItemChanged`, which failed on the assertion that
  the port has the use case.
- **The proof of the ids.** With the ids of a resume and of its rows made inside the change, 6 of the 15 tests of
  Task 1 failed. The code is back.
- The five use case classes of the library ran after Task 1. Task 2 changed no file of the library.

## Decisions Made

- `CreatedAt` is the moment the store gives to the run, because the port names it as the time of the creation. The
  library takes its own from the clock before the store. Only the id is made before.
- The bound is checked before the entries: a list of 208 places with a wrong one is told that it is too long.
- The entries of `places` may be nothing, as the runs of a bullet may, and are refused then.
- `LibraryOutcome` and `LibraryResultDto<T>` serve both. That they speak of a resume here is said at `IResumeService` and
  in the README.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] `ResumeListDto` and `ResumeListItemDto` came with Task 1**
- **Found during:** Task 1
- **Issue:** The plan lists both under Task 2, but `ListAsync` of Task 1 answers them.
- **Fix:** Written with Task 1. Both are files of this plan.
- **Committed in:** `c7352fc6`

**2. [Rule 3 - Blocking] `InMemoryResumeStore` was extended in Task 2**
- **Found during:** Task 2
- **Issue:** The test project does not reference the DTO of a place, so the list of places is made by name there.
- **Fix:** A helper `Places` in the store in memory. The file is one of this plan.
- **Committed in:** `e7986395`

---

**Total deviations:** 2 auto-fixed (2 blocking). **Impact:** none on the scope; no file outside the plan was changed.

## Issues Encountered

- The comments of `LibraryOutcome` and `LibraryResultDto<T>` still speak of the library alone. The plan wants them to
  speak of a change of user data, but lists neither file, so they are unchanged.

## For the owner

Nothing.

## Next Phase Readiness

- **Plan 16:** registers `ResumeService` for `IResumeService` together with the store, and takes the registration out of
  `InMemoryResumeStore.CreateHost`. `ResumeService` needs `IResumeStore` and `TimeProvider` only.
- **Plan 25:** the README of the application layer says that `AddApplication` does not register `ResumeService` yet. That
  sentence goes once plan 16 is in, and `LibraryRegistration` gets its neighbour in the table.
- **Plan 19:** maps each route onto one method and hands a place on as it came. Its enum `FixedSection` is mapped by
  name; a section that is `Unknown` or has no name ends as a field error under `sections`.
- The README of the integration tests has no row for `Resumes/` yet.

## Self-Check: PASSED

Every file named above exists, and the three commits are ancestors of the head of this branch.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
