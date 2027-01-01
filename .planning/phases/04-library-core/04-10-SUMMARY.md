---
phase: 04-library-core
plan: 10
subsystem: application
tags: [dotnet, application, library, use-cases, ownership, ordering, field-errors]

requires:
  - phase: 04-library-core
    provides: UserLibrary, the checks of the values and the port ILibraryStore of plan 05
provides:
  - The ports ILibraryService, IContactService, IJobService, IRoleService and IBulletService with their DTOs
  - LibraryResultDto with LibraryOutcome, and LibraryFieldErrorDto with the path of a field in the request
  - LibraryChangeRunner, the one way of a change to the store
  - LibraryRegistration.AddLibrary, which plan 13 turns on
  - InMemoryLibraryStore, the library port of a test host
affects: [04-12, 04-13, 04-14, 04-16, library, resumes]

actuals:
  tokens: 46000
  tasks: 3
  commits: 5
plan_head_before: 32b1081cd52827d3807fd7f580fed757b57a48d3
plan_head_after: 7e4c6314b3c039cee2a89a0cea06da75090d0d89

tech-stack:
  added: []
  patterns:
    - A use case checks the rules of its values, then the library id, and only then asks the store
    - The deletion and the order of a list are written once in the runner, for every kind of item
    - The seed of a new item is made before the runner is called, so every try of a save makes the same item

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/ILibraryService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/IContactService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/IJobService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/IRoleService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/IBulletService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Library/LibraryOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryChangeRunner.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryFieldPaths.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/InMemoryLibraryStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryUseCaseTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/ProfileAndContactUseCaseTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/WorkUseCaseTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md

key-decisions:
  - "A deletion and an order answer no item; an addition and an edit answer the stored item"
  - "A wrong link of a bullet is named runs.link, apart from the text, which is runs"
  - "The tests reach the use cases by their names, because the test project does not reference the application layer"

patterns-established:
  - "A test of a library use case takes its host from InMemoryLibraryStore.CreateHost and reads each answer as JSON"

requirements-completed: [LIB-01, LIB-03, LIB-04, ACCT-07]

coverage:
  - id: D1
    description: "A job with its first role is added and read again; its ids come from the clock once for all tries"
    requirement: LIB-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryUseCaseTests.cs#LibraryUseCaseTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "The profile is saved and contacts are added, edited, deleted and ordered, with an outcome for each refusal"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ProfileAndContactUseCaseTests.cs#ProfileAndContactUseCaseTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "Jobs, roles and bullets are added, edited, deleted and ordered; a missing, empty or null run is a field error"
    requirement: LIB-04
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/WorkUseCaseTests.cs#WorkUseCaseTests"
        status: pass
    human_judgment: false
  - id: D4
    description: "A correct form of another account answers not found without a call of the store, and a wrong one is refused alike"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryUseCaseTests.cs#AddJob_LibraryOfAnotherAccount_AnswersNotFoundAndAsksNoStore"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ProfileAndContactUseCaseTests.cs#SaveProfile_LibraryOfAnotherAccount_AnswersNotFoundAndAsksNoStore"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ProfileAndContactUseCaseTests.cs#AddContact_LibraryOfAnotherAccount_AnswersNotFoundAndAsksNoStore"
        status: pass
    human_judgment: false
  - id: D5
    description: "No name, contact or text of a library reaches a log at any level"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/WorkUseCaseTests.cs#ChangeLibrary_EveryLevelWritten_LogsNoContent"
        status: pass
    human_judgment: false
  - id: D6
    description: "The documents of both projects state the order of the checks, the runner, the ports and the outcomes"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release"
        status: pass
    human_judgment: false

duration: 20min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 10: The use cases of the library Summary

**Eighteen use cases behind five ports read and change the library of a named account, with one order of checks, one
runner to the store and one result type, so a route only translates between HTTP and them**

## Performance

- **Duration:** about 20 min
- **Started:** 2027-01-01T10:58:19Z
- **Completed:** 2027-01-01T11:18Z
- **Tasks:** 3
- **Files:** 35 (33 new, 2 changed)

## Accomplishments

- Every use case takes the account id first. The rules of the values come first, then the library id, then the
  account, the item or its parent, and last the version or the list.
- A form that names the library of another account answers `NotFound` and never reaches the store. Wrong values get
  the same answer for every id.
- A new id is a version 7 Guid of the injected clock, made once before the store runs the change. A test store that
  runs each change twice proves it.
- The deletion and the order exist once, for all four kinds. An order without an id, with one id twice or with more
  than 200 ids is refused before the store is asked.
- A missing list of runs, an empty one and a null run are field errors and no exception.

## Task Commits

1. **Task 1: a job with its first role, added and read** - `4779140` (feat)
2. **Task 2: the profile and the contacts** - `862701a` (test), `d42c644` (feat)
3. **Task 3: jobs, roles, bullets and the documents** - `6229c98` (test), `7e4c631` (feat)

RED evidence: in both test commits the new use cases had their shape only and answered `Unknown`. All 39 tests of
Task 2 and all 34 of Task 3 failed on their own assertions, and the evidence check answered `RED_EVIDENCE_OK` for one
target in each class. Two proofs of Task 2 and one of Task 3 were corrected in the commit that made them pass; see
Issues Encountered.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution | Pass, no warning |
| `LibraryUseCaseTests`, `ProfileAndContactUseCaseTests`, `WorkUseCaseTests`, after the last edit | 82 passed |
| ArchitectureTests, whole project, after the last edit | 35 passed |
| `ApplicationRegistration.cs`, project files and lock files | Unchanged |
| A logger in `Library/` of Application, a Domain type in Application.Abstractions | None |

Not run: every other test of the solution. No production code that existed before was changed, and nothing calls
`AddLibrary` outside the tests.

The use cases were proved on a store in memory. That the store of the product behaves the same is for plan 12.

## Decisions Made

- **A deletion and an order answer no item.** Their result has the type of the kind, so each port has one result type.
- **`runs` and `runs.link`.** A broken link is told apart from a broken text, as the domain does.
- **A contact type that is none** becomes the unknown type of the domain and is refused as `type Invalid`.
- **A version that no item can have**, zero or below, answers `ItemChanged` like any other wrong one.
- **The tests use names instead of types.** `docs/testing.md` keeps the application layer out of the references of the
  test project, and a new reference would have changed files outside the plan's list. So `InMemoryLibraryStore` finds
  a port and a DTO by its name and reads an answer as JSON. A renamed port fails its test with the missing name.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] A test that no content reaches a log**
- **Found during:** Task 3
- **Issue:** the plan asks for a test of that prohibition and names none in its behaviour lists
- **Fix:** `ChangeLibrary_EveryLevelWritten_LogsNoContent` searches the log of a host at every level
- **Files modified:** `WorkUseCaseTests.cs`
- **Committed in:** `6229c98`, `7e4c631`

---

**Total deviations:** 1 auto-fixed (missing critical). **Impact on plan:** one more test; no file outside the list.

## Issues Encountered

- The two proofs of a full list and a full library added one item only at first, because `Select(...).Last()` on an
  array runs the function for the last element alone. They failed when the use cases were done. They now run every
  addition, and the expected outcomes did not change.
- The first form of the log test lowered the level of every log of the host, also of the Windows event log, and failed
  on a logger that was disposed. Now only the capture of the test gets every level. The values it searches for did not
  change, and it also expects an entry below `Information`, so a capture that sees too little fails.

## Notes for later plans

- **Plan 13:** call `LibraryRegistration.AddLibrary` from `ApplicationRegistration` once DAL registers
  `ILibraryStore`. Without that port the host does not start. Then `InMemoryLibraryStore.CreateHost` can stop calling
  it; the store of a test is registered last, so it still wins. Change the paragraph of the Application document that
  says `AddApplication` does not call it.
- **Plans 13 and 14:** the outcomes are `Done`, `AccountGone`, `Invalid`, `NotFound`, `ItemChanged`, `OrderChanged`,
  `LastRole`, `ListFull` and `LibraryFull`. A result holds an item only for `Done` of a read, an addition or an edit.
- **Plans 13 and 14:** the paths of the field errors expect these names in a request: `fullName`, `location`, `type`,
  `value`, `label`, `company`, `description`, `title`, `start`, `end`, `runs`, `ids`, and `role` for the first role of
  a new job.
- **Plan 14:** a run may be null in the list, but the text of a run may not. The JSON contract refuses a null text
  when the request type declares it as not nullable; the use case does not check it again.
- **Plan 12:** `ILibraryStore` may run a change several times. No use case keeps anything between two tries.
- **Outside the file list, not changed:** `src/backend/docs/testing.md` and the document of the integration tests do
  not name the new test folder `Library/`.

## For the owner

Nothing to do.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Plans 13, 14 and 16 can build their routes on these ports. The four requirements stay open in `REQUIREMENTS.md`: the
check of the ready requirements answers that other plans of the phase still share them.

---
*Phase: 04-library-core*
*Completed: 2027-01-01*

## Self-Check: PASSED
