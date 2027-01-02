---
phase: 06-resume-selection
plan: 27
subsystem: testing
tags: [dotnet, xunit, integration-tests, resume, ticks, order, logging]

requires:
  - phase: 06-resume-selection
    provides: the eight routes and ResumeCalls of plan 19, ResumeStore and ResumeFiller of plan 16, the use cases of plan 10
  - phase: 04-library-core
    provides: LibrarySecretLogTests with the steps of a flow over the log, MappedRoutes, StoredLibraryRows
provides:
  - ResumeItemTests, the ticks over HTTP with their bounds and refusals
  - ResumeOrderTests, both orders over HTTP, with a table of the order routes that a later one cannot miss
  - ResumeSecretLogTests, no name of a resume and no id of a body in any line of the log
  - SecretLogFlow, the steps of a flow over the log for the library and the resumes
affects: [06-25, phase-08, phase-09]

actuals:
  tokens: 26213
  tasks: 2
  commits: 2
plan_head_before: 8e40eb7e5a5ddb57280fe665773ee9eea8915638
plan_head_after: 6eefc3f49176918a64cb37956c5a0fd867efb5ad

tech-stack:
  added: []
  patterns:
    - "What holds for every order of a resume is a theory over the table of the order routes, and a test compares the table with the mapped routes"
    - "Two tabs of one session are two clients with one CookieContainer"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/ResumeItemTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/ResumeOrderTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/ResumeSecretLogTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/SecretLogFlow.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeCalls.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibrarySecretLogTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md

key-decisions:
  - "Rows of a resume are compared in any order: an answer to a change and the next read can give them in different orders"
  - "The id of a created resume is held to the same rule as the one in the address: only in a path, never in a line of the product"

patterns-established:
  - "A later changing route of a resume needs a Step in ResumeSecretLogTests, and an order route also an OrderRoute in ResumeOrderTests"

requirements-completed: [RES-01, RES-02, RES-12]

coverage:
  - id: D1
    description: "A tick is stored as it was sent, 500 items in one request; 501, none and one twice are refused with the field; the same tick again writes nothing"
    requirement: "RES-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeItemTests.cs"
        status: pass
    human_judgment: false
  - id: D2
    description: "An order of a list and one of 207 sections are stored and read back; every wrong order is refused and stores nothing, also from a second tab"
    requirement: "RES-02"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeOrderTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "A later library item has no row in any resume and a later moment of creation; a deleted one keeps its row"
    requirement: "RES-12"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeItemTests.cs#AddLibraryItem_AfterTheResumes_HasNoRowAndALaterMoment"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeItemTests.cs#DeleteLibraryItem_TickedItem_KeepsItsRowInTheResume"
        status: pass
    human_judgment: false
  - id: D4
    description: "No name of a resume and no id of a body stands in the log, and a changing route that is missing in the flow or in the table fails a test"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeSecretLogTests.cs#ResumeFlow_EveryChangingRoute_LogsNoContentOfABody"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeOrderTests.cs#EveryOrderRoute_OfAResume_HasAnEntryInTheTable"
        status: pass
    human_judgment: false

duration: 24min
completed: 2027-01-02
status: complete
---

# Phase 06 Plan 27: Ticks, Orders and the Log of the Resumes Summary

**Ticks of 500 items and orders of 207 sections are proved over HTTP with every refusal, and a flow over every changing
route of a resume proves a log without its names and ids.**

## Performance

- **Duration:** about 24 min, from 2027-01-02T12:28Z to 12:52Z
- **Tasks:** 2
- **Files:** 7

## Accomplishments

- `ResumeItemTests` (14 cases): 500 items in one request; 501, none and one twice refused; the same tick again with the
  same revision and no new stored row; a child under an item that is not in; in, out and in again; a deleted item among
  three; the row that stays after a deletion; an item that comes later.
- `ResumeOrderTests` (22 cases): both orders by a table of their routes (the same again, an item added and one deleted
  in another tab of the session), the cases of a list, 200 and 201 items, and the cases of the sections up to 207 and
  208 places.
- `ResumeSecretLogTests`: six changing routes, each with its refused calls and a stored one. Every name and every id of
  a body is looked for. The ids of the resumes stand only in a path and in no line of the product.
- `SecretLogFlow` has what the secrecy tests of the library and of the resumes share. The three tests of the library
  keep their names and their proofs.

No fault was found in the code of plans 10, 16 and 19, so no production code changed.

## Task Commits

1. **Task 1: ticks are stored as they were sent** - `36f2f0b7` (test)
2. **Task 2: orders, the log, and two walks that are no longer silent** - `6eefc3f4` (test)

## Checks

| Check | Result |
|-------|--------|
| Build of the solution, Release | 0 warnings, 0 errors |
| `ResumeItemTests`, before the commit of task 1 and again after it | 14 of 14, twice |
| The five classes of task 2 | 119 of 119 in 97 s |
| ArchitectureTests, after the last edit | 36 of 36 |

## Seen Failing

Each try is undone.

- **A step taken out of the flow:** the test on the log names `PUT /api/resumes/{resumeId:guid}/items/shown`.
- **An entry taken out of the table of the orders:** `EveryOrderRoute_OfAResume_HasAnEntryInTheTable` names
  `PUT /api/resumes/{resumeId:guid}/sections/order`.
- **A line of the product with an id of a body:** three entries found, one for each call that reached the handler.
- **A line of the product with the id of the resume:** found in the same way.
- **The bounds moved by one (499, 201, 208) and the check of a whole list taken out:** nine cases fail, those of the
  bounds, of the sections and items that are left out, of two lists and of the second tab.

## Decisions Made

- Rows are compared in any order, see below.
- The steps run through a shared `SecretLogFlow.RunAsync`, so the loop over refused and stored calls stands once.

## Deviations from Plan

**1. [Beside the plan] `SecretLogFlow.RunAsync` and `Step.Bodies`**
- The plan names the helpers that move. The loop over the steps would have been a second copy, so it is shared too.

**2. [Beside the plan] More cases**
- 200 items and 208 places beside 201 and 207, a deleted own section in an order, and the id of a created resume.

**Total deviations:** 2. **Impact:** none on the scope; no file outside the plan was changed.

## Issues Encountered

- An id in a body that was made in code is given by `JsonValue.ToString()` with its quotes. The first form of the test on
  the log looked for the quoted text, which no line would ever hold. The check that counts the ids found it; the test
  reads the text with `Deserialize<string>()` now.
- The answer to a change that makes rows gives them in the order of the request, and the next read gives them in the
  order of the database. The contract promises no order, so this is no fault. A test that compares the two texts can
  fail by chance.

## Notes for Later Plans

- **Plans 21 and 23:** the rows `items` and `sections` of an answer can change their order from one answer to the next.
  Nothing may read a meaning in it, and sharing equal parts by their index in the list can fail for equal rows.
- **Phases 8 and 9:** a new changing route of a resume needs a `Step` in `ResumeSecretLogTests`. One that ends in
  `/order` needs an `OrderRoute` in `ResumeOrderTests` too.
- **Plan 25:** `src/backend/docs/testing.md` does not name `SecretLogFlow`, `ResumeItemTests`, `ResumeOrderTests` and
  `ResumeSecretLogTests`, and describes the steps of the log for the library only. The README of the integration tests
  names them, `ResumeTests` and `ResumeCalls`.
- `ResumeCalls` has more helpers: `AddAsync`, `SignInWithAnEmptyResumeAsync`, `AddItemsAsync`, `Row`, `ShouldHoldRows`.

## For the Owner

Nothing.

## Known Stubs

None.

## Self-Check: PASSED

The created files exist, both commits are in the branch, and `git status` was empty before this summary.
