---
phase: 05-library-sections
plan: 04
subsystem: domain
tags: [dotnet, domain, application, library, generics, change-log, refactoring]

requires:
  - phase: 05-library-sections
    provides: ValueReader.ReadRequiredText, which refuses a missing run (plan 01)
provides:
  - ItemValues, RootValues and ChildValues, the base classes of the checked values of every kind
  - UserLibrary with one add per level and one edit, for every kind
  - LibraryChangeRunner.AddAsync, AddUnderAsync and EditAsync
  - BulletValues in place of BulletRules
  - TextRunMapping.RunsOf for every kind with a formatted text
  - LibraryItemKind 5 to 13 and ChangeAction 50 to 133
affects: [05-06, 05-07, 05-08, 05-09, 05-11, 05-22, library]

actuals:
  tokens: 25950
  tasks: 3
  commits: 3
plan_head_before: 543d2091208f01c8f4ae4999b7265866df62a8d8
plan_head_after: 58e82f9104aee3d53ce31cc8cf4e0425603d7b4d

tech-stack:
  added: []
  patterns:
    - The type of the checked values says where an item can stand, so UserLibrary gets no method for a new kind
    - An add and an edit of a service are one call of the runner each

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ItemValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/RootValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ChildValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/BulletValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/TextRunMapping.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/UserLibrary.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/LibraryItemKind.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ChangeAction.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryChangeRunner.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/ContactService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/RoleService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/BulletService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/JobService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/UserLibraryTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md
    - src/backend/docs/user-data.md

key-decisions:
  - "The calls of the runner name their type arguments, because C# does not find the kind of the item from the values"
  - "The constructor and the edit of a bullet take BulletValues, as those of every other kind take their values"
  - "The pinned numbers are rows of a TheoryData property, because the check of test names reads attributes of one line only"

patterns-established:
  - "A kind costs its item, its values and their check; the steps of an add and of an edit are written once"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "Contacts, roles and bullets are added and edited, and jobs edited, by one add and one edit, with the same answers, versions and records as before"
    verification:
      - kind: integration
        ref: "the library classes of IntegrationTests, 595 tests, with no changed expectation"
        status: pass
    human_judgment: false
  - id: D2
    description: "A parent of another kind, or none, is not found, also in a full library"
    requirement: LIB-06
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/UserLibraryTests.cs#AddBullet_WrongParentInAFullLibrary_AnswersNotFound, AddBullet_UnderAJob_AnswersNotFound, AddRole_UnderARole_AnswersNotFound"
        status: pass
      - kind: integration
        ref: "IntegrationTests/Protection/WrongUserTests.cs (a parent of another account)"
        status: pass
    human_judgment: false
  - id: D3
    description: "200 items in a list and 2,000 in a library are counted for an item under a parent too"
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/UserLibraryTests.cs#AddRole_JobWith200Roles_AnswersListFull, AddRole_LibraryWith2000Items_AnswersLibraryFull"
        status: pass
    human_judgment: false
  - id: D4
    description: "The nine new kinds and their 36 actions have pinned numbers, and the old numbers stay"
    requirement: LIB-11
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/UserLibraryTests.cs#KindAndActions_StoredNumber_NamesTheSame, KindAndActions_All_AreThePinnedOnes"
        status: pass
    human_judgment: false

duration: 11min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 04: One add and one edit for every kind Summary

**The checked values of a kind make and change their own item, so `UserLibrary` and the runner have one add per level
and one edit, and the nine new kinds have their stored numbers**

## Performance

- **Duration:** about 11 min
- **Completed:** 2027-01-02T00:45Z
- **Tasks:** 3
- **Files changed:** 31

## Accomplishments

- `UserLibrary` has 11 methods and a constructor, where it had 17. Only `AddJob` and `SaveProfile` name a kind.
- The kind of the parent is part of the type of the values. The parent is looked up before the room is counted.
- The add and the edit of a contact, a role and a bullet, and the edit of a job, are one call of the runner each.
- The check of a missing run in `BulletService` is gone together with `BulletRules`: the rule of the domain refuses it
  with the same answer, `runs` and `Invalid`.
- Kinds 5 to 13 and actions 50 to 133 are pinned by name and number. A second test says that there are no others.

The requirements LIB-05 to LIB-11 are only prepared here, so `REQUIREMENTS.md` was not changed.

## Task Commits

1. **Task 1: a contact through the general add and edit** - `6d66c5e` (feat)
2. **Task 2: roles, bullets and the edit of a job** - `89b182d` (feat)
3. **Task 3: the pinned numbers and the documents** - `58e82f9` (feat)

Each test stands in the commit of its code, because the test project compiles as one. RED evidence, read in the output
of each run; the evidence classifier was not run:

- Task 2: with a general add that counted the room first, the three rows of
  `AddBullet_WrongParentInAFullLibrary_AnswersNotFound` failed with `LibraryFull` in place of `NotFound`. The other new
  tests of task 2 describe behaviour that stays, and passed from the start: a full list of roles, a full library, the
  roles of an edited job, a missing run.
- Task 3: before the members were written, 10 of 61 tests failed: the nine new kinds and the list of all of them. The
  four old kinds passed.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution after each task | Pass, 0 warnings, 0 errors |
| Task 1: the eight classes of the plan | 223 passed |
| Task 2: the thirteen classes of the plan | 441 passed |
| Task 3: `UserLibraryTests` | 61 passed |
| After the last edit: every library class that the plan touches, `WrongUserTests`, `ChangeLogRouteTests`, `ProfileTests`, `TextRuleTests` | 595 passed |
| ArchitectureTests, whole project, after the last edit | 36 passed |
| The old names in Domain and Application; `BulletRules` in `src/backend` | No match |
| Compile trial, not kept: `JobValues` given to both general adds | Two errors `CS0411`, so it does not compile |

In the moved tests only calls changed. Where a bullet took a `FormattedText`, it takes `BulletValues` now, and two
expectations read the same text through `.Text`.

No test watches the clock to prove that a refused add makes no id. The tests prove that the store is not asked and that
wrong values are told first; that the id is made after both checks is read in `LibraryChangeRunner.AddAsync`.

## Decisions Made

- **Type arguments at the runner.** `Checked<T>` is a class, so the compiler cannot find the kind of the item from it. A
  service writes `_runner.AddAsync<Contact, ContactValues, ContactDto>(…)`, and for a child
  `AddUnderAsync<Bullet, Role, BulletValues, BulletDto>(…)`.
- **The add of a job** keeps its own steps in `JobService`, as the plan says: it checks two sets of values, makes two
  ids and puts `role.` before the fields of the role.

## Deviations from Plan

**1. [Rule 3 - Blocking] The rows of the numbers are a property and no `InlineData`**

- **Found during:** Task 3
- **Issue:** `TestNameTests` reads a test attribute of one line only, and some rows are longer than a line may be.
- **Fix:** `KindsWithTheirActions`, a `TheoryData` property, holds the same rows.
- **Commit:** `58e82f9`

No file outside the plan's list was changed.

## Issues Encountered

None.

## Known Stubs

None.

## For the owner

Nothing.

## Next Phase Readiness

- A root kind derives its values from `RootValues<X>`, a child from `ChildValues<X, Parent>`. Each overrides `Make` and
  `ApplyTo`, as `ContactValues` and `RoleValues` do.
- A service with a text calls `TextRunMapping.RunsOf` and gives the result to the check. It never looks for a missing
  run itself.
- `ChangedItemKind` in DAL still has the old kinds. `ChangeLogTests` walk it, so it grows together with the state
  writers.
- `KindAndActions_All_AreThePinnedOnes` fails for a number that is added later without its row.
- The README of the Application project lags, and it is not in this plan's list. Its row of `Library/` does not name
  `TextRunMapping`. Its section on the use cases says that a use case makes the id with `NewSeed` before it calls the
  runner, and that only the deletion and the order are written once there. Now the runner also does the steps of an add
  and of an edit, and only the add of a job calls `NewSeed` itself. Plans 09, 11 and 22 open that file.

## Self-Check: PASSED

The created files exist, `BulletRules.cs` is gone as planned, and the three commits are on the branch.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
