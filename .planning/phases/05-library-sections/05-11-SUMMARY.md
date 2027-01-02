---
phase: 05-library-sections
plan: 11
subsystem: application
tags: [dotnet, application, library, use-cases, mapping]

requires:
  - phase: 05-library-sections
    provides: The nine kinds in the database and in the change log, and a full library for tests (plan 08)
  - phase: 05-library-sections
    provides: The use cases of the five flat kinds, FlatItemMapping and TextRunMapping (plan 09)
provides:
  - ISkillGroupService, ISkillService, ICustomSectionService and ICustomItemService with their DTOs
  - LibraryDto with a list for every kind, each in the order of the user
  - GroupedItemMapping
  - The moment an item was made in the DTO of every kind
  - A run of all use cases of every kind on the database and in memory
affects: [05-13, 05-14, 05-15, 05-22, library]

actuals:
  tokens: 34383
  tasks: 3
  commits: 4
plan_head_before: f7ba1adf81a6ca56ff07622c15210b48da6bae35
plan_head_after: d914da8ec2080e7c1bdce1f51903e3b3afb34605

tech-stack:
  added: []
  patterns:
    - A test of a kind with a parent works on a place, which is the library for a parent and a parent for a child

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/I{SkillGroup,Skill,CustomSection,CustomItem}Service.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/{SkillGroup,Skill,CustomSection,CustomItem}Dto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/CustomItemValuesDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/{SkillGroup,Skill,CustomSection,CustomItem}Service.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/GroupedItemMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/GroupedKindUseCaseTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/LibraryDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/{Contact,Job,Role,Bullet}Dto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryUseCaseStoreTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryUseCaseTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/WorkUseCaseTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/InMemoryLibraryStore.cs

key-decisions:
  - "The list of custom sections came into LibraryDto with task 2 and not as an empty list in task 1"
  - "The run on both stores walks a table of the nine kinds, so a further kind is one row and its values"

patterns-established:
  - "GroupedKindUseCaseTests runs each rule for both parents, for both children or for all four kinds"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "A skill group and a custom section are added, edited, moved and deleted, and each may be empty"
    requirement: LIB-06
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/GroupedKindUseCaseTests.cs#AddChild_UnderOneOfTwoParents_LeavesTheOtherEmpty, DeleteChild_TheLastOne_KeepsTheEmptyParent, EditParent_OtherName_AnswersItWithItsChildren, ReorderItems_ThenAddOne_KeepsTheOrderAndPutsItLast"
        status: pass
    human_judgment: false
  - id: D2
    description: "Skills and custom items are added, edited, moved and deleted in their own list; a new one stands last and no other one moves"
    requirement: LIB-11
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/GroupedKindUseCaseTests.cs#ReorderItems_ThenAddOne_KeepsTheOrderAndPutsItLast, ReorderChildren_OfOneParent_LeavesThoseOfTheOther, EditCustomItem_ValuesLeftOut_RemovesThem, AddCustomItem_OnlyATitle_AnswersTheOthersAsNothing, AddCustomItem_WrongValues_NamesEachByItsPath"
        status: pass
    human_judgment: false
  - id: D3
    description: "A child under an item of any other kind, a deleted parent, a parent of another account or an id of nobody is not found"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/GroupedKindUseCaseTests.cs#ChangeChildren_UnderWhatIsNoParentOfTheKind_AnswersNotFound, ChangeItem_IdOfNoItemOfTheKind_AnswersNotFound, AddParent_LibraryOfAnotherAccount_AnswersNotFoundAndStoresNothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "A parent is deleted with its children in one change, and everything under it is not found afterwards"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/GroupedKindUseCaseTests.cs#DeleteParent_WithTwoChildren_TakesThemAlongInOneChange"
        status: pass
    human_judgment: false
  - id: D5
    description: "The read gives all thirteen lists in the order they were turned to, an empty parent with an empty list"
    requirement: LIB-11
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/LibraryUseCaseTests.cs#Read_Library_ListsEveryKindInItsOrder"
        status: pass
    human_judgment: false
  - id: D6
    description: "All use cases of every kind answer the same on the database and in memory, and the library of the other account stays as it was"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/LibraryUseCaseStoreTests.cs#EveryUseCase_OnTheStoredLibrary_AnswersAsInMemory"
        status: pass
    human_judgment: false
  - id: D7
    description: "The DTO of every item carries the moment it was made, which an edit keeps"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/LibraryUseCaseTests.cs#EditItem_OfTheFirstKindsOnALaterDay_KeepsTheMomentItWasMade; GroupedKindUseCaseTests.cs#EditItem_OtherName_KeepsTheIdAndRaisesTheVersionOnce"
        status: pass
    human_judgment: false

duration: 16min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 11: Use Cases of Groups and Own Sections Summary

**Skill groups with skills and own sections with items behind four ports, the whole library read with all thirteen lists
in the user's order, and every use case of every kind proved on the real store**

## Performance

- **Duration:** about 16 min
- **Started:** 2027-01-02T01:25Z
- **Completed:** 2027-01-02T01:41Z
- **Tasks:** 3, and one addition
- **Files changed:** 28

## Accomplishments

- Four ports and four services, each of four calls of `LibraryChangeRunner`. A parent is answered with its children.
- `LibraryDto` has seven new lists. None is ever missing: an empty list, an empty group and an empty section are read as
  empty lists.
- The run on both stores asks the four use cases of each of the nine new ports.
- The DTO of a contact, a job, a role and a bullet carries `CreatedAt` too, so every item has it behind the ports.

`REQUIREMENTS.md`, `STATE.md` and `ROADMAP.md` were not changed. `requirements-completed` copies the plan: routes and
the app are still missing. The published contract, its file and the generated client did not change.

## Task Commits

1. **Task 1: a group with a skill, and the read shows it** - `3ffba25` (feat)
2. **Task 2: own sections with their items** - `c1b104c` (feat)
3. **Task 3: the walks over every kind, and the documents** - `db0af35` (test)
4. **Addition: the moment the first four kinds were made** - `d914da8` (feat)

## Tests before the code

Tests and code of a task are in one commit. The tests reach the ports by name, so they ran before the code: 21 of 21
failed in task 1 and 24 of 45 in task 2, each because its type did not exist, and the test of the addition failed because
`CreatedAt` was not there. The evidence classifier of the planning tool was not run.

That does not show that each test sees a fault. So seven faults were put in after task 2: an end read from the start, a
reversed list of skills, an empty list in place of a missing text, three wrong actions, and a lost moment of creation.
The empty list was not noticed, and neither would a wrong action of a child's edit have been. Both tests were made
stricter, and all eight faults then failed. All faults were put back.

## The silent places

| Place | Result |
|-------|--------|
| BT 25 | The comment in `WorkUseCaseTests` names the classes that prove the other orders. The skills of a group and the items of a section are ordered in `GroupedKindUseCaseTests.ReorderItems_ThenAddOne_KeepsTheOrderAndPutsItLast` and `ReorderChildren_OfOneParent_LeavesThoseOfTheOther` |
| BT 26 | `ChangesOfTheRun` is 67: the old 22, and for each of nine kinds two adds, an edit, an order and a deletion (45). The number was worked out first, and the run with the old number then counted 67. The other account has 19 |
| BT 27 | See the next table |
| BT 28 | Each of the 13 lists holds at least two items and is expected in its turned order, in `LibraryUseCaseTests.Read_Library_ListsEveryKindInItsOrder` |

The ports in the run of `LibraryUseCaseStoreTests`. Every step runs for every kind of the table `_sections`:

| Ports | Steps |
|-------|-------|
| `ISummaryService`, `IEducationService`, `ISpokenLanguageService`, `IProjectService`, `ICertificationService` | `FillSectionsAsync` (two adds), `ChangeSectionsAsync` (an edit, the same again, an order), `RefuseSectionsAsync` (a missing name, an old version, a part of an order, ids of the other account), `DeleteSectionsAsync` (a deletion, the same again), and a deletion for an account that is gone |
| `ISkillService`, `ICustomItemService` | The same under a parent. `RefuseSectionsAsync` also adds under a job and under the parent of the other account. After the deletion of its parent, the last child is not found |
| `ISkillGroupService`, `ICustomSectionService` | The same, but `DeleteSectionsAsync` deletes each with the child it still has |

The library of the other account holds two items of each of the nine kinds, and is the same text before the changes and
at the end.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution after the last edit, output read for "error" | 0 warnings, 0 errors |
| Task 1: `GroupedKindUseCaseTests`, `LibraryUseCaseTests`, `LibraryReadTests` | 42 passed |
| Task 2: `GroupedKindUseCaseTests`, `FlatKindUseCaseTests` | 141 passed |
| Task 3: the five classes of the use cases | 185 passed |
| After the last edit: these five, `ProfileAndContactUseCaseTests`, `LibraryReadTests`, the route tests of contacts, jobs, roles and bullets, and the tests of the published contract | 428 passed |
| ArchitectureTests, whole project, after the last edit | 36 passed |
| Lock files, contract file and web app against the base of the plan | No difference |

## Decisions Made

- **The list of sections came with task 2.** The plan adds all seven lists in task 1. The type of the seventh belongs to
  task 2, so it came there, and no commit answers an empty list for what is stored.
- **One table for the run.** The nine kinds are rows of a table and not methods per group of kinds, so each kind gets
  every step.

## Deviations from Plan

**1. [Rule 3 - Blocking] The test helper could not make a level of a language**
- **Found during:** Task 3
- **Issue:** `InMemoryLibraryStore.Dto` turned a name into an enum only for a parameter that is not nullable. The run
  needs the level of a spoken language.
- **Fix:** it looks through a nullable type.
- **Files modified:** InMemoryLibraryStore.cs (outside the plan's list)
- **Commit:** `db0af35`

**2. The addition the orchestrator asked for.** `ContactDto`, `JobDto`, `RoleDto` and `BulletDto` are outside the plan's
list. Commit `d914da8`.

## Known Stubs

None.

## For the owner

Nothing.

## Next Phase Readiness

- Plan 13: `LibraryDto` has `Summaries`, `Education`, `SkillGroups` (`Skills`), `SpokenLanguages`, `Projects`,
  `Certifications` and `CustomSections` (`Items`). Every item DTO has `CreatedAt`; only the contract and its mapping in
  `LibraryResponses` are left.
- Plans 14 and 15: a skill group and a skill take `string? name`, a custom section `string? title`, and only a custom item
  has a `CustomItemValuesDto`. Add and order of a child take the id of the parent, edit and deletion its own id.
- Plans 14 and 15: `InMemoryLibraryStore.Dto` takes the name of a level. `FlatKindUseCaseTests.ArgumentOf` still has its
  own way for it, which can go.
- Plan 22: the `Library/` row in the document of the integration tests does not name `GroupedKindUseCaseTests`.

## Self-Check: PASSED

The created files exist, and the four commits are on the branch.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
