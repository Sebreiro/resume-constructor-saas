---
phase: 06-resume-selection
plan: 19
subsystem: api
tags: [dotnet, minimal-api, openapi, resume, isolation, rate-limit, orval, msw]

requires:
  - phase: 06-resume-selection
    provides: the contract types and route templates of plan 08, ResumeService of plan 10, the one limit of content changes of plan 15, ResumeStore and ResumeFiller of plan 16
  - phase: 04-library-core
    provides: LibraryAnswers, LibraryAnswer, RouteSamples and the walks over every route
provides:
  - The eight routes under /api/resumes, with the tag resumes
  - NoStoreAnswers, the filter that keeps an answer out of every cache, for the library and the resumes
  - ResumeCalls, the calls of these routes for tests, and eight rows of RouteSamples
  - ContractIds.FindUnnamed, the rule for an id that an element of a list may leave out
  - The published contract, the client, the mocks and the worker with the resumes
affects: [06-25, phase-08, phase-09]

actuals:
  tokens: 65304
  tasks: 3
  commits: 4
plan_head_before: 3a5776e4a203b4630840b62707bf74e4e0f00b72
plan_head_after: 5b5862ce9e25d1e98f254fc21d040006fa7d5897

tech-stack:
  added: []
  patterns:
    - "A walk over the record compares the counter of every scope, so a change that moves a second counter fails"
    - "An id that the elements of a list may leave out has to be carried by one element of that list"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Resumes/ResumesEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Resumes/ResumeEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Resumes/ResumeOrderEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Resumes/ResumeResponses.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/NoStoreAnswers.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeCalls.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/ResumeTests.cs
    - src/frontend/user-app/src/api/generated/endpoints/resumes/resumes.ts
    - src/frontend/user-app/src/api/generated/mocks/resumes/
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RouteSamples.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RouteSample.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/ContractIds.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/ContentChangeLimitTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/ChangeLogRouteTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/
    - src/frontend/user-app/src/api/generated-mocks.test.ts

key-decisions:
  - "LibraryAnswers answers for the resumes too, so a resume is refused in the same words as an item of the library"
  - "A place of an order that is null or names nothing goes to the use case, which refuses it; the route drops nothing"

patterns-established:
  - "RouteSamples.IsOfUserData names the addresses of user data once, for every walk that looks for a forgotten route"

requirements-completed: [RES-01, RES-02, RES-11, RES-12]

coverage:
  - id: D1
    description: "A resume is made, listed and read over HTTP, and the library stays as it is"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "ResumeTests.cs#PostResume_LibraryAndName_AnswersTheWholeResumeAndLeavesTheLibrary"
        status: pass
      - kind: integration
        ref: "ResumeTests.cs#PostResume_WrongName_Answers400WithTheField"
        status: pass
      - kind: integration
        ref: "ResumeTests.cs#GetResumes_TwoOfOneMomentAndANewerOne_HasTheNewestFirstAndThenTheGreaterId"
        status: pass
    human_judgment: false
  - id: D2
    description: "Ticks and both orders answer the whole resume, and an order is stored as it was sent"
    requirement: RES-02
    verification:
      - kind: integration
        ref: "ResumeTests.cs#TicksAndOrders_OneAfterAnother_AnswerTheWholeResumeAndRaiseNoVersion"
        status: pass
      - kind: integration
        ref: "ResumeTests.cs#OrderSections_FixedAndOwnSections_KeepsTheOrderAsItWasSent"
        status: pass
      - kind: integration
        ref: "ResumeTests.cs#OrderSections_WrongPlace_Answers400WithTheField"
        status: pass
    human_judgment: false
  - id: D3
    description: "A resume is renamed and deleted, an older version is refused, and the library stays as it is"
    requirement: RES-11
    verification:
      - kind: integration
        ref: "ResumeTests.cs#PutResume_NewNameAndThenTheSame_RaisesTheVersionOnce"
        status: pass
      - kind: integration
        ref: "ResumeTests.cs#ChangeOfAResume_OlderVersion_Answers409AndChangesNothing"
        status: pass
      - kind: integration
        ref: "ResumeTests.cs#DeleteResume_SeenVersion_EndsTheResumeAndLeavesTheLibrary"
        status: pass
    human_judgment: false
  - id: D4
    description: "No route tells a resume or an item of another account from one that never existed, and every route needs a session and answers with no-store"
    requirement: RES-12
    verification:
      - kind: integration
        ref: "WrongUserTests.cs#EveryIdOfEveryRoute_OfAnotherUser_Answers404AndChangesNothingOfBoth"
        status: pass
      - kind: integration
        ref: "WrongUserTests.cs#EveryRouteOfUserData_OfTheHost_NeedsASession"
        status: pass
      - kind: integration
        ref: "WrongUserTests.cs#ContractIds_IdInAList_IsThereWhenTheListCarriesIt"
        status: pass
    human_judgment: false
  - id: D5
    description: "Each change leaves one change set in the scope of its resume and moves no other counter, and the limit counts the library and the resumes together"
    requirement: RES-12
    verification:
      - kind: integration
        ref: "ChangeLogRouteTests.cs#EveryChangingRoute_CalledByItsOwner_WritesExactlyOneChangeSet"
        status: pass
      - kind: integration
        ref: "ContentChangeLimitTests.cs#LimitedRoutes_ChangesOfTheLibraryAndOfAResume_ShareOneCount"
        status: pass
      - kind: integration
        ref: "ContentChangeLimitTests.cs#EveryChangingRoute_AccountIsOverItsLimit_Answers429AndChangesNothing"
        status: pass
    human_judgment: false
  - id: D6
    description: "No name of a resume reaches a log at any level"
    verification:
      - kind: integration
        ref: "ResumeTests.cs#ResumeFlow_EveryLevel_LogsNoName"
        status: pass
    human_judgment: false
  - id: D7
    description: "The contract holds the eight operations, and the client, the mocks and the worker are generated from it"
    verification:
      - kind: integration
        ref: "ApiContractTests.cs#GetOpenApiDocument_Development_DescribesEachOperationOfTheResumes"
        status: pass
      - kind: integration
        ref: "ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/generated-mocks.test.ts"
        status: pass
    human_judgment: false

duration: 35min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 19: The Routes of the Resumes Summary

**Eight routes make, list, read, rename, tick, order and delete a resume for its owner only, share one limit with the library, and are in the published contract, the client and the mocks.**

## Accomplishments

- The group of the resumes has the form of the group of the library: a session, `no-store`, and a group of changes
  inside it with the limit. `LibraryAnswers` turns every outcome into its answer.
- Each route has its row in `RouteSamples`, so the existing walks prove its isolation, its record and its limit.
- The walk over the record reads the counter of every scope. A change of a resume moves its own counter only, and the
  change sets of the library stay as they were.
- The order of the sections goes to the use case as it came, with its `null` and its wrong places.
- The app has typed calls and mocks for the resumes.

## Task Commits

1. **Task 1: a resume is made, listed, read and deleted over HTTP** - `21b32691` (feat)
2. **Task 2, tests first** - `90dd0f1a` (test)
3. **Task 2: rename, ticks and both orders** - `30f2602c` (feat)
4. **Task 3: the contract, the client, the mocks and the worker** - `5b5862ce` (feat)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | no warning, no error |
| Task 1: `ResumeTests`, `WrongUserTests`, `ChangeLogRouteTests`, `ContentChangeLimitTests`, `LibraryReadTests` | 209 passed, before the commit |
| Task 2: the same without `LibraryReadTests` | 233 passed |
| `ApiContractTests` and `ProblemDocumentTests`, after the contract was written | 27 passed |
| `ResumeConstructor.Core.ArchitectureTests`, after the last backend edit | 36 passed |
| `vitest run --project component src/api` | 425 passed |
| `vitest run --project component`, the whole suite | 3887 passed in 146 files |
| `typecheck`, `duplication`, `prettier --check contract src` | no error, no clone, no file with a warning |
| Both generators a second time, and once more on the committed tree | nothing changed |

The full backend suite, `pnpm check` and the browser tests were not run.

## Tries That Had To Fail

Each try is undone.

- **The action taken out of the row of the deletion:** `EveryChangingRoute_OfTheHost_IsARowWithAnAction` names
  `DELETE /api/resumes/{resumeId:guid}`.
- **The need of a session taken out of the group:** `EveryRouteOfUserData_OfTheHost_NeedsASession` names all four routes
  of task 1.
- **Both own sections taken out of the order of the sections:** `EveryRowOfTheTable_ItsCall_CarriesExactlyTheNamedIds`
  fails. At first it failed at its earlier check, that the call carries the ids its row names. With the two ids taken
  out of the row too, it names the place `body.sections[].itemId`.

## TDD Evidence

- **RED** (`90dd0f1a`): 21 of 45 tests failed. The routes answered 404 or 405, the document lacked the four
  operations, and the old filter of the walk failed three cases of the rule.
- The other cases of the rule pass with the old filter, because it refuses every missing id. Against a stand-in that
  finds nothing they failed: six of seven at that time. The case of an id outside a list was added after that run and
  was not seen failing.
- **GREEN** (`30f2602c`): all 45 passed at the first run that built.
- Task 1 was written routes first, so its tests were not seen failing, apart from the two tries above.

## Decisions Made

- The rule for an id in a list looks at the nearest list. An id counts as one that may be left out when a member on the
  way from the element to it is not required.
- Three tests have new names, because they cover both addresses now: `EveryRouteOfUserData_OfTheHost_NeedsASession`,
  `EveryChangingRoute_CalledByItsOwner_WritesExactlyOneChangeSet` and
  `EveryChangingRoute_AccountIsOverItsLimit_Answers429AndChangesNothing`, with
  `EveryChangingRoute_OfTheHost_IsARowWithAnAction` beside them.

## Deviations from Plan

**1. [Process] The check of task 1 was not run again between its commit and task 2**
- It passed on the same files right before the commit. Four of its five classes passed again in task 2.
  `LibraryReadTests` ran in task 1 only.

**2. [Rule 2 - Missing proof] Cases beside the plan**
- A wrong place in an order of the sections, a blank name in a rename, and no name of a resume in a log of any level.

**Total deviations:** 2. **Impact:** none on the scope; no file outside the plan was changed.

## Issues Encountered

These files are outside this plan and are now out of date:

- `GetLibraryEndpoint.cs` has a comment on "the limit of library changes", which counts the resumes too.
- `src/backend/docs/code-architecture.md`, "Request protection": the limit stands on the group of the library only, and
  `ChangeLogRouteTests` fail for a route of the library only.
- `src/backend/docs/user-data.md`: the group of the library routes sets `no-store`. It is `NoStoreAnswers` now, on both
  groups, and the part on a row of `RouteSamples` does not name `Scope`.
- `src/backend/docs/testing.md` and the README of the integration tests do not name `ResumeCalls`, `ResumeTests` and
  the routes of the resumes.

## Notes for Later Plans

- A later route of a resume goes into the group of changes in `ResumesEndpoints`, and its row names
  `Scope = ChangeScope.Resume`.
- A mock factory of a new operation needs its line in `generated-mocks.test.ts`.

## For the Owner

Nothing.

## Known Stubs

None.

## Self-Check: PASSED

The created files exist, the four commits are in the branch, and `git status` was empty before this summary.
