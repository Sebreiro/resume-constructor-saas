---
phase: 06-resume-selection
plan: 01
subsystem: domain
tags: [dotnet, domain, resume, selection, order, port]

requires:
  - phase: 04-library-core
    provides: ValueReader, Checked, ItemSeed, LibraryItemKind, ChangeAction and the form of UserLibrary
  - phase: 05-library-sections
    provides: every kind of library item, the own sections among them
provides:
  - UserResume with Create, ShowItems, OrderItems, OrderSections, Rename and Delete
  - The stored rows Resume, ResumeItem and ResumeSection, and the numbers of FixedSection
  - Seven numbers of ChangeAction for resumes
  - The port IResumeStore with StoredResume and ResumeStoreResult
affects: [06-09, 06-10, 06-16, 06-19, phase-08, phase-09, phase-13, phase-16]

actuals:
  tokens: 26076
  tasks: 3
  commits: 4
plan_head_before: a87b14317cd220ce5bd06dcbb90b025814a1dc65
plan_head_after: bf12d85d9f91957b758c1b2344838b26be17fc3c

tech-stack:
  added: []
  patterns:
    - "A change that can make rows takes one new id for each entry of the request and makes none itself"
    - "A whole list is asked of the outline of the library and not of the rows of the resume"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Resumes/UserResume.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Resumes/ResumePlaces.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Resumes/FixedSection.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Resumes/IResumeStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/ResumeRuleTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ChangeAction.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/UserLibraryTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md

key-decisions:
  - "ResumePlaces holds the rows and the outline, and finds or makes a row; UserResume only decides and answers"
  - "The type Resume keeps its name with a recorded exemption of CA1716, because Resume is a keyword of Visual Basic"
  - "An order with no id answers OrderChanged, because no list is named"
  - "A change of a resume that was deleted in the same object answers NotFound, and the first moment of the deletion stays"
  - "A wrong number of row ids is a fault of the caller and throws before a row changes"

patterns-established:
  - "Each refusal of a resume is one row in one test that compares the whole state before and after"

requirements-completed: [RES-01, RES-02, RES-11]

coverage:
  - id: D1
    description: "A resume is made with a checked name, and a 201st one is refused"
    requirement: RES-01
    verification:
      - kind: unit
        ref: "ResumeRuleTests.cs#Create_RoomForOne_SaysNothingAboutAnyItem"
        status: pass
      - kind: unit
        ref: "ResumeRuleTests.cs#Create_200Resumes_AnswersListFull"
        status: pass
      - kind: unit
        ref: "ResumeRuleTests.cs#CheckName_201Signs_IsTooLong"
        status: pass
    human_judgment: false
  - id: D2
    description: "Items are ticked and left out in one row each, with every id checked first"
    requirement: RES-01
    verification:
      - kind: unit
        ref: "ResumeRuleTests.cs#ShowItems_ASecondTime_KeepsTheOneRow"
        status: pass
      - kind: unit
        ref: "ResumeRuleTests.cs#ShowItems_ChildUnderAParentWithoutAWord_StoresOnlyTheChild"
        status: pass
    human_judgment: false
  - id: D3
    description: "The items of a list and the sections get an order of their own in one resume"
    requirement: RES-02
    verification:
      - kind: unit
        ref: "ResumeRuleTests.cs#OrderItems_RolesOfAJob_GetPlacesAndKeepTheirWords"
        status: pass
      - kind: unit
        ref: "ResumeRuleTests.cs#OrderSections_207Sections_NamesEachOnce"
        status: pass
      - kind: unit
        ref: "ResumeRuleTests.cs#Changes_EveryRefusal_LeavesTheResumeAsItWas"
        status: pass
    human_judgment: false
  - id: D4
    description: "A rename and a deletion carry the version the user saw"
    requirement: RES-11
    verification:
      - kind: unit
        ref: "ResumeRuleTests.cs#RenameAndDelete_AnotherVersion_AnswerVersionChanged"
        status: pass
      - kind: unit
        ref: "ResumeRuleTests.cs#Delete_StoredVersion_MarksTheResumeOnce"
        status: pass
    human_judgment: false
  - id: D5
    description: "The stored numbers of the sections and of the actions are pinned"
    verification:
      - kind: unit
        ref: "ResumeRuleTests.cs#FixedSection_StoredNumbers_AreThePinnedOnes"
        status: pass
      - kind: unit
        ref: "UserLibraryTests.cs#KindAndActions_All_AreThePinnedOnes"
        status: pass
    human_judgment: false
  - id: D6
    description: "The port of the store, which the store and the use cases are built against"
    verification:
      - kind: other
        ref: "dotnet build ResumeConstructor.Core.slnx -c Release"
        status: pass
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release"
        status: pass
    human_judgment: false

duration: about 16 min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 01: The resume in the domain Summary

**One class decides every change of a resume: three-state ticks, orders of items and sections from 1 on, and a rename
and a deletion with a version. The port of its store stands beside it.**

## Performance

- **Duration:** about 16 min (the start was not noted to the second)
- **Completed:** 2027-01-02T10:52Z
- **Tasks:** 3
- **Files:** 19 (15 created, 4 changed)

## Accomplishments

- A resume is made with a checked name. Its items are put in or left out, and every id is looked up in the outline of
  the library before the first row changes.
- Both orders take whole lists only. The places of the fixed and the own sections count in one sequence.
- The numbers of the seven sections and of the seven actions are pinned by tests.
- `IResumeStore` names what the store (plan 16) and the use cases (plan 10) meet at.

## Task Commits

1. **Task 1: a resume is made with a name, an item is ticked** - `2350802e` (feat)
2. **Task 2: both orders, rename, delete, action numbers** - `2dd0b688` (test), `43f86a00` (feat)
3. **Task 3: the port and the documents** - `bf12d85d` (feat)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| `ResumeRuleTests` and `UserLibraryTests` | 117 passed |
| `ResumeConstructor.Core.ArchitectureTests` | 36 passed |

- **Seen failing first.** Task 1: 10 of 21 tests failed while the changes were stubs. Task 2: 34 of 117 failed. The
  report of that run was accepted as `RED_EVIDENCE_OK` for `OrderItems_RolesOfAJob_GetPlacesAndKeepTheirWords`, which
  failed on its first assertion about the outcome, because the change was a stub.
- **The pin of the actions.** With the row of `ResumeItemsLeftOut` taken out, `KindAndActions_All_AreThePinnedOnes`
  failed. The row is back.
- **The size of `UserResume`.** 220 lines and 9 methods: `Create`, `ShowItems`, `OrderItems`, `OrderSections`, `Rename`,
  `Delete`, `CheckVersion`, `Done` and `Refuse`. The bound of the plan is 12.
- No project reference and no package was added.

## Decisions Made

- `ResumePlaces` holds the rows and the outline too, as `LibraryList` holds the items beside `UserLibrary`. A later
  change that needs a row asks it with `RowsOf`.
- The constructor of `UserResume` also refuses a deleted resume, and two rows about one item or one section.
- An order of items without an id answers `OrderChanged`. The use case refuses it before that.
- The row of an item that was deleted in the library keeps its word and its place, also when its list gets a new order.
  Its place can then be the one of another item, which the resolver has to bear when the item comes back.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The name `Resume` breaks the naming rule CA1716**
- **Found during:** Task 1
- **Issue:** `Resume` is a keyword of Visual Basic, so the build refused the type.
- **Fix:** An exemption with its reason on the type, in the form the code style names. The plans after this one use the
  name, and the table is called so too.
- **Files modified:** `ResumeConstructor.Core.Domain/Resumes/Resume.cs`
- **Committed in:** `2350802e`

**2. [Rule 3 - Blocking] `ResumeSection` and `ResumePlaces` came with Task 1**
- **Found during:** Task 1
- **Issue:** The plan lists both under Task 2, but the constructor of Task 1 takes the section rows.
- **Fix:** Both files were written in Task 1 without the orders, and Task 2 added those. Both are in the list of the
  plan.
- **Committed in:** `2350802e`, `43f86a00`

**Total deviations:** 2 auto-fixed (2 blocking). **Impact:** none on the scope. No file outside the list was changed.

## Issues Encountered

None that stayed.

## Next Phase Readiness

- **Plan 09:** `ResumeItem.IsShown`, `ResumeItem.Position` and `ResumeSection.Position` may be empty. `Resume` has no
  slot for a language.
- **Plan 10:** every change takes exactly as many `rowIds` as it has entries, or it throws. `SectionPlace` is made by
  `OfFixed`, which throws for `Unknown` and for a number that is no section, and by `OfOwn`. A refused creation has no
  `Resume` in its result. The sizes 500, 200 and 207 are constants only; the use case has to check them.
- **Plan 16:** new rows are in `UserResume.AddedItems` and `UserResume.AddedSections`. A resume fresh from `Create` has an
  empty outline. `ChangeAsync` answers `NotFound` without a run for a missing resume, and nothing for a missing account.
- **The documents:** the README of the integration tests (row `Domain/`) does not name `ResumeRuleTests` yet, and
  `docs/user-data.md` does not name resumes. Neither file is in the list of this plan.

## For the owner

Nothing to do now. Three defaults of this plan are in `.planning/QUESTIONS.md`: a tick has three states, 200 resumes in
an account as a technical bound, and the resume as the only owner of its section order.

## Self-Check: PASSED

The created files are there, and the four commits are on the branch.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
