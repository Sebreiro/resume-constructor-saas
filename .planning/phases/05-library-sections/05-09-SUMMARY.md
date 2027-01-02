---
phase: 05-library-sections
plan: 09
subsystem: application
tags: [dotnet, application, library, use-cases, mapping]

requires:
  - phase: 05-library-sections
    provides: The general add, edit, deletion and order of LibraryChangeRunner (plan 04)
  - phase: 05-library-sections
    provides: The kinds of the domain with one Check each (plan 06)
provides:
  - ISummaryService, IEducationService, ISpokenLanguageService, IProjectService and ICertificationService with their DTOs
  - LanguageLevel of the application layer and its mapping by name in both directions
  - FlatItemMapping, and TextRunMapping for the runs of a request and of an answer
  - The moment an item was made in the DTOs of the five kinds
affects: [05-11, 05-13, 05-14, 05-22, library]

actuals:
  tokens: 31000
  tasks: 3
  commits: 4
plan_head_before: 5bf6462d8ac6bc6e9ac01aa9688a2e92c9b04dd8
plan_head_after: c2b904698f2d6de82cc9a9be6067d1cdb957b273

tech-stack:
  added: []
  patterns:
    - A service of a kind is four calls of the runner and one check; it holds no step of an add or an edit

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/LanguageLevel.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/I{Summary,Education,SpokenLanguage,Project,Certification}Service.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/{Summary,Education,SpokenLanguage,Project,Certification}Dto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/{Summary,Education,SpokenLanguage,Project,Certification}ValuesDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/{Summary,Education,SpokenLanguage,Project,Certification}Service.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/FlatItemMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LanguageLevelMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/FlatKindUseCaseTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/TextRunMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md

key-decisions:
  - "The level of SpokenLanguageValuesDto may be nothing, so a missing level reaches the domain as a missing one"
  - "The DTOs of the five kinds carry CreatedAt after Version; those of a contact, a job, a role and a bullet do not yet"

patterns-established:
  - "FlatKindUseCaseTests runs each rule once per kind on a table of kinds; a new kind without a parent is one more entry"

requirements-completed: [LIB-05, LIB-07, LIB-08, LIB-09, LIB-10]

coverage:
  - id: D1
    description: "Each of the five kinds is added, edited, deleted and put into another order, each with its own action"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/FlatKindUseCaseTests.cs#AddItem_TheSameValuesTwice_AnswersTwoStoredItems, EditItem_OtherValues_KeepsTheIdAndRaisesTheVersionOnce, DeleteItem_OneOfTwo_LeavesTheOther, ReorderItems_WholeListOrPart_TakesOnlyTheWholeOne"
        status: pass
    human_judgment: false
  - id: D2
    description: "Every wrong value is told by its path before the library, the item or its version is looked at"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/FlatKindUseCaseTests.cs#ChangeItem_EveryValueWrong_NamesEachByItsPathForEveryId, AddItem_NoValueAtAll_NamesTheNeededOnes, AddItem_TextWithMarks_KeepsThemAndNamesAWrongOne, AddItem_SecondDateBeforeTheFirst_NamesTheSecond"
        status: pass
    human_judgment: false
  - id: D3
    description: "An add for another library stores nothing, and an id of another account, of another kind, of a deleted item and of nobody are one outcome"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/FlatKindUseCaseTests.cs#AddItem_LibraryOfAnotherAccount_AnswersNotFoundAndStoresNothing, ChangeItem_IdOfNoItemOfTheKind_AnswersNotFound"
        status: pass
    human_judgment: false
  - id: D4
    description: "A level goes in and comes out by its name; a missing one is refused and a stored one without a name stops the answer"
    requirement: LIB-08
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/FlatKindUseCaseTests.cs#AddSpokenLanguage_EachLevel_IsStoredAndAnsweredByItsName, AddSpokenLanguage_NoLevel_IsInvalidAtLevel, AddSpokenLanguage_StoredLevelWithoutAName_StopsTheAnswer"
        status: pass
    human_judgment: false
  - id: D5
    description: "A value that is left out comes back as nothing, and no value reaches a log"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/FlatKindUseCaseTests.cs#AddItem_OnlyTheNeededValues_AnswersTheOthersAsNothing, EditItem_ValueLeftOut_RemovesItAndRaisesTheVersion, ChangeItem_EveryLevelWritten_LogsNoValue"
        status: pass
    human_judgment: false

duration: 16min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 09: Use Cases of the Five Flat Kinds Summary

**Summaries, education entries, spoken languages, projects and certifications each have an add, an edit, a deletion and
an order on the one runner, with a level that is mapped by its name and never replaced by another one**

## Accomplishments

- Five ports and five services. A service is four calls of `LibraryChangeRunner` and one check. None makes an id,
  compares a library id or takes a logger.
- `LanguageLevelMapping` maps by name in both directions. Nothing, `Unknown` and a number of no level go to the domain
  as nothing, which refuses it with `Invalid` at `level`. A stored level without a name throws.
- `TextRunMapping` holds the runs of an answer too, and a bullet takes them from there.
- The DTOs of the five kinds carry `CreatedAt`, the moment the item was made.
- The document of the application layer names all services and mapping classes, and says that the steps of an add, an
  edit, a deletion and an order are written once in the runner. It was behind since plan 04.

## Task Commits

1. **Task 1: a spoken language by its use case** - `ea31fb6` (feat)
2. **Task 2: summaries, education, projects and certifications** - `dea9088` (feat), `0464e7c` (test, see below)
3. **Task 3: the documents of both layers** - `c2b9046` (docs)

## Tests before the code

The tests reach the ports by name, so they compile without them. They were run before the code each time, and every new
case failed because its type did not exist: 25 of 25 in task 1, 71 of 96 in task 2. That shows that the tests reach the
new code and not that each of them can see a fault. So after task 2 eight faults were put in at once: a default level for
a missing one, `B2` answered as `B1`, a default for a stored level without a name, a wrong action of an edit and of an
order, an end read from the start, an expiry read from the issue, and an empty list in place of a missing text. 26 cases
failed, each fault in at least one, and the files were put back.

## Outcomes and their tests

Each of these runs for all five kinds in `FlatKindUseCaseTests`:

| Outcome | Test |
|---------|------|
| `NotFound`, library of another account or of nobody | `AddItem_LibraryOfAnotherAccount_AnswersNotFoundAndStoresNothing` |
| `NotFound`, id of nobody, of another account, of another kind, deleted | `ChangeItem_IdOfNoItemOfTheKind_AnswersNotFound` |
| `ItemChanged` | `ChangeItem_AnotherVersion_AnswersItemChanged` |
| `OrderChanged` | `ReorderItems_WholeListOrPart_TakesOnlyTheWholeOne` |
| `ListFull` | `AddItem_FullList_AnswersListFull` |
| `Invalid` | `ChangeItem_EveryValueWrong_NamesEachByItsPathForEveryId`, `AddItem_NoValueAtAll_NamesTheNeededOnes` |
| `AccountGone` | `ChangeItem_AccountIsGone_AnswersAccountGone` |

`LibraryFull` is a rule of the library and not of a kind; `ProfileAndContactUseCaseTests` proves it on a contact.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution after the last edit, output read for "error" | 0 warnings, 0 errors |
| Task 1: `FlatKindUseCaseTests` | 25 passed |
| Task 2: `FlatKindUseCaseTests`, `WorkUseCaseTests`, `ProfileAndContactUseCaseTests`, `LibraryUseCaseTests` | 178 passed |
| `FlatKindUseCaseTests` after the last edit | 96 passed |
| ArchitectureTests, whole project, after the last edit | 36 passed |
| Lock files against the base of the plan | No difference |

## Decisions Made

- **A level that may be nothing.** The plan gives `SpokenLanguageValuesDto` a level with `Unknown` for a missing one. It
  takes `LanguageLevel?`, so that a missing level stays missing on the whole way. `Unknown` is still taken and refused.
- **`CreatedAt`** stands after `Version`, where plan 13 puts it in the contract.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A test that the name check of the tests cannot read**
- **Found during:** Task 3, in the run of the architecture tests
- **Issue:** `TestNameTests` reads a test attribute only when it stands on one line. Two rows of
  `ChangeItem_EveryValueWrong_NamesEachByItsPathForEveryId` were wrapped over several lines, so the commit of task 2
  (`dea9088`) fails that architecture test on its own.
- **Fix:** each row names its paths in one text. What the test expects is the same.
- **Files modified:** FlatKindUseCaseTests.cs
- **Commit:** `0464e7c`

No file outside the plan's list was changed.

## Known Stubs

None.

## For the owner

Nothing.

## Next Phase Readiness

- Plan 13: the DTOs of a contact, a job, a role and a bullet have no `CreatedAt`. Its third task answers the moment for
  all 13 kinds, but its list of files names no file of `Application.Abstractions` or `Application`. It needs
  `ContactDto`, `JobDto`, `RoleDto`, `BulletDto` and `LibraryMapping` too, and the sentence on `CreatedAt` in the
  document of the abstractions. `LibraryItem.CreatedAt` of the domain is there for all kinds.
- Plan 11: give `SkillGroupDto`, `SkillDto`, `CustomSectionDto` and `CustomItemDto` a `createdAt` after the version as
  well. `TextRunMapping.RunsOf(text:)` takes a text that exists, so a kind with an optional text asks for it first, as
  `FlatItemMapping.EducationOf` does. The lists of `LibraryDto` come from the methods of `FlatItemMapping`, each of which
  takes only the item. The count of ten ports in the document of the abstractions grows.
- Plans 11 and 14: `InMemoryLibraryStore.Dto` turns a text into an enum only when the parameter is not nullable. For a
  level use what `FlatKindUseCaseTests.ArgumentOf` does, or let plan 11 teach `Dto` to look through a nullable type; the
  helper was not in the list of this plan.
- Plans 13 and 14: a missing level of a request is passed on as nothing to `SpokenLanguageValuesDto`.
- Every plan with tests: an `[InlineData]` stands on one line, or `TestNameTests` fails.
- Plan 22: the row of `Library/` in the document of the integration tests does not name `FlatKindUseCaseTests`.

## Self-Check: PASSED

The created files exist, and the four commits are on the branch.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
