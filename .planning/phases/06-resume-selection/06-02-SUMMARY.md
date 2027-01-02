---
phase: 06-resume-selection
plan: 02
subsystem: database
tags: [change-log, ef-core, concurrency, scope, library]

requires:
  - phase: 04-library-core
    provides: "The change log with its capture, and the store of the library with its loop for a beaten save"
  - phase: 05-library-sections
    provides: "The writers of every kind of library item"
provides:
  - "IChangeCounter: what a counter of a scope tells the change log"
  - "ChangeStamp.ScopeId, and a capture that finds the counter by owner, scope and scope id"
  - "The refusal of a recorded row that belongs to another scope than the one the change names"
  - "IStateWriter.Scope, ScopeIdOf and IsDeleted, with the answers of a library as defaults"
  - "BeatenSaves: the one loop that repeats a beaten save"
affects: [06-09, 06-16, resume store, change log]

actuals:
  tokens: 12421
  tasks: 2
  commits: 2
plan_head_before: a87b14317cd220ce5bd06dcbb90b025814a1dc65
plan_head_after: 45bc951e2fa0cf7d50b703c334351158c70d4c8f

tech-stack:
  added: []
  patterns:
    - "A scope is a kind of scope with an id, and each scope has a counter row that implements IChangeCounter"
    - "A store hands one try to BeatenSaves and keeps its own log line"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/IChangeCounter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/BeatenSaves.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ChangeCapture.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/ChangeStamp.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/IStateWriter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ChangeLog/StateWriters.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Library/LibraryCounter.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Library/LibraryStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedContextTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/OwnedSaveTests.cs

key-decisions:
  - "The code rules allow default members of an interface, so the 14 writers of the library stay as they are"
  - "BeatenSaves is a static class: it holds no state, so nothing is registered and the constructor of LibraryStore stays"
  - "A row is checked against the scope of its change as it is and as it was read, so a row cannot move between scopes unseen"
  - "Every DbUpdateConcurrencyException still counts as beaten, as before, whatever row it names"

patterns-established:
  - "The counter names its scope by explicit interface members, so the mapping finds no new column"

requirements-completed: [RES-01, RES-02, RES-11]

coverage:
  - id: D1
    description: "A change of the library is recorded as before: the same scope, scope id, numbers and states"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ChangeLogTests.cs, whole class, unchanged"
        status: pass
      - kind: other
        ref: "cmp of the rows of change_set and change_entry, 37 entries, written before and after the change"
        status: pass
    human_judgment: false
  - id: D2
    description: "The capture takes the counter of the scope that the change names and refuses a stamp without one"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs#SaveChanges_StampOfAnotherScope_Throws"
        status: pass
    human_judgment: false
  - id: D3
    description: "A recorded row of another scope than the one the change names is refused, with no record and no raised number"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs#Run_RowOfAnotherScope_Throws"
        status: pass
    human_judgment: false
  - id: D4
    description: "One loop with five tries repeats a beaten save, and the log line of the library is the same"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs, the tests of a beaten save"
        status: pass
    human_judgment: false
  - id: D5
    description: "No migration and no change of the model"
    verification:
      - kind: other
        ref: "dotnet ef migrations has-pending-model-changes"
        status: pass
    human_judgment: false

duration: 12min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 02: The change log knows scopes Summary

**The change log records a change through the counter of the scope it names, the library is one such scope, and one loop repeats a beaten save for every scope.**

## Performance

- **Duration:** 12 min
- **Started:** 2027-01-02T10:38:43Z
- **Completed:** 2027-01-02T10:50:00Z
- **Tasks:** 2
- **Files:** 13 (2 new, 11 changed)

## Accomplishments

- `ChangeCapture` names no class of the library any more. It finds an `IChangeCounter` by the owner, the scope and the
  scope id of the stamp, and asks the writer of a row for its scope and whether it is deleted.
- A save with a row of another scope is refused with "A Job is not part of what its change names. Nothing was saved."
  The text holds the name of the class and no id and no value.
- `BeatenSaves` holds the loop, the five tries and the question whether a save was beaten. `LibraryStore` keeps one
  try, its counter and its reading.
- The README of the data access says what a scope, a counter and the loop are, and how a second scope joins.

## Task Commits

1. **Task 1: stamp, capture, counter, record** - `8e6ff05a` (refactor)
2. **Task 2: one loop for a beaten save, and the document** - `45bc951e` (refactor)

## Checks

| Check | Result |
|-------|--------|
| Build of the solution, Release | 0 warnings, 0 errors |
| The two new tests before the capture was changed | both failed: "should throw but did not" |
| Six classes of task 1 | 151 of 151 passed; `ChangeLogTests` and `ChangeLogRouteTests` are unchanged |
| Four classes of task 2, after the last edit | 84 of 84 passed |
| ArchitectureTests, after the last edit | 36 of 36 passed |
| `dotnet ef migrations has-pending-model-changes` | no changes |
| Rows of the change log before and after | the same |

For the last line a test that was not committed filled a library with every kind of item, added, edited and deleted,
and wrote each entry with its change to a file, once on the base commit and once on `45bc951e`. The ids of items are
made anew in each run, so they were replaced by one word, and the id of the account by another one. The 37 lines are
the same. The id of the change itself is made by chance and was not in the lines. The committed proof is `ChangeLogTests`,
which states the scope, the scope id, the number and the whole state of a row, and passes unchanged.

## Decisions Made

- The code rules allow default members of an interface, so no writer of the library was touched.
- `BeatenSaves` is static and takes functions. Nothing is registered, so `DalRegistration.cs` is unchanged, and the
  store that `MigrationChainTests` makes by hand is as it was.
- The counter is looked for before the rows are checked. So a stamp with a foreign scope id is refused for its missing
  counter, and no revision is raised before both checks have passed.

## Deviations from Plan

- **The scope of a row is checked twice, as it is and as it was read.** The plan asks for the writer's answer about a
  recorded row. Without the second look, a row could be moved from one scope to another under the stamp of the new one.
  For the library it cannot happen, because the owner is part of the key, so no test shows this half yet.
- **The text of the error for a missing counter** is "A Library is changed in a context that did not read its counter
  first. Nothing was saved." The kind of scope comes from the stamp; before, it was "A library is changed …". It is an
  error for developers and reaches no answer.
- **Listed and not changed:** `DalRegistration.cs`, for the reason above.

**Impact on plan:** none on its scope. No file outside the list was changed.

## Issues Encountered

- The threat T-06-05 says that only an error that names a counter or a change set is repeated. That holds for a taken
  key. A `DbUpdateConcurrencyException` is repeated whatever row it names, as the old loop did. A narrower rule would
  be a change of behaviour, so the condition was moved as it was.

## Known Stubs

None.

## For the owner

Nothing.

## Next Phase Readiness

- **Plan 09** adds the number in `ChangeScope`, the counter and the writers of a resume. A writer of a resume has to
  give its own `Scope`, `ScopeIdOf` and `IsDeleted`: one that forgets them answers for the library, and its save is
  refused.
- **Plan 16** hands one try to `BeatenSaves.RepeatAsync` with a log line of its own. The event ids 2000 to 2006 are
  taken in `DalLog`: `LibrarySaveBeaten` is 2001, and 2006, which the patterns name for a resume, is
  `MigrationUnknown`. The next free one is 2007.
- **Plan 16** can also prove what a library cannot: two counters in one context, of which only the named one is raised,
  and a row that moves from one resume to another.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*

## Self-Check: PASSED
