---
phase: 04-library-core
plan: 23
subsystem: testing
tags: [integration-tests, isolation, change-log, rate-limit, route-walk]

requires:
  - phase: 04-library-core
    provides: the first library routes with LibraryAnswer, LibraryCalls and StoredLibraryRows (04-13), the change log (04-12), the limit (04-22)
provides:
  - MappedRoutes, the one reading of the mapped routes of a host
  - RouteSamples with RouteSample, one row for each route that needs a session
  - WrongUserTests as a walk over every mapped route and every id
  - ChangeLogRouteTests, one change set for each changing library route
  - LibraryChangeLimitTests over every changing library route
  - LibraryFiller.SignInWithALibraryAsync, and the library id in LibraryFiller.Filled
affects: [04-14, 04-16, 04-21]

actuals:
  tokens: 19094
  tasks: 2
  commits: 2
plan_head_before: 7b7244c143d8f8e342ad22797727444fcf82971e
plan_head_after: 870fbe76b28e2a4d556507e54a184c554e5c1d0e

tech-stack:
  added: []
  patterns:
    - "A new route gets one row in RouteSamples; the walks for the wrong user, the record and the limit then call it"
    - "A parameter of a route pattern has the name of its id, so the address of a sample call is made from the pattern"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/MappedRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RouteSample.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RouteSamples.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/ChangeLogRouteTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RequestHeaderTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryFiller.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/docs/testing.md
    - src/backend/docs/user-data.md

key-decisions:
  - "A row names every id its call carries, each item of a list too, and a test compares the names with the call"
  - "A route with several ids has one more case in which all of them are foreign"
  - "The address of a sample call is made from the route pattern, so a row cannot call another route than it names"
  - "A route without a session is found by its metadata; every route with one is also called without a session and answers 401"

patterns-established:
  - "MappedRoutes.AddTo maps routes on a test host only, to prove that a walk finds them"

requirements-completed: [ACCT-07]

coverage:
  - id: D1
    description: "Every route under /api/ needs a session or is on the list of public routes with its reason; every library route needs one"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs#EveryApiRoute_OfTheHost_NeedsASessionOrIsAListedPublicRoute"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs#EveryLibraryRoute_OfTheHost_NeedsASession"
        status: pass
    human_judgment: false
  - id: D2
    description: "A route with a session and without a row fails a test that says what to add"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs#EveryRouteWithASession_OfTheHost_HasARowInTheTable"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs#Table_RouteThatNobodyListed_IsFound"
        status: pass
    human_judgment: false
  - id: D3
    description: "Each id of another user gets the answer for an id that does not exist, and no row of either user changes"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs#EveryIdOfEveryRoute_OfAnotherUser_Answers404AndChangesNothingOfBoth"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every changing library route writes exactly one change set with its action, and answers 429 over the limit"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ChangeLogRouteTests.cs#EveryChangingLibraryRoute_CalledByItsOwner_WritesExactlyOneChangeSet"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs#EveryChangingLibraryRoute_AccountIsOverItsLimit_Answers429AndChangesNothing"
        status: pass
    human_judgment: false

duration: 13min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 23: The walk over every mapped route Summary

**Every mapped route is now called as the wrong user, as its owner and over the limit from one row in `RouteSamples`, and a route without a row fails a test that says what to add.**

## Performance

- **Duration:** about 13 min (2027-01-01T12:53Z to 13:06Z)
- **Tasks:** 2
- **Files changed:** 11, all tests and documents; no production code

## Accomplishments

- `WrongUserTests` walk over the routes of the host. 13 public routes are on a list with their reasons, and 7 routes with
  a session have a row. Each of those 7 also answers a call without a session with 401.
- For each id of a row the whole answer for the id of another user equals the one for an id that nobody has, apart from
  the trace id, and all rows of both users stay as they were. Today one route takes an id, `PUT /api/library/profile`.
- `ChangeLogRouteTests` expect exactly one change set, with the action of the row and the next revision.
- `LibraryChangeLimitTests` use up the limit with one change and then expect 429 from every changing route.
- `RequestHeaderTests` read the routes through `MappedRoutes` too, and a Guid parameter gets a Guid.

## Task Commits

1. **Task 1: every mapped route is called as the wrong user, or the test fails** - `bfbacca` (test)
2. **Task 2: every changing route has its record and its limit, and the documents** - `870fbe7` (test)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| Red run of Task 1, with an empty list of public routes | 2 of 37 failed and named the 13 routes |
| Task 1: `WrongUserTests`, `RequestHeaderTests`, `LibraryReadTests` | 37 passed |
| Task 2: `ChangeLogRouteTests`, `LibraryChangeLimitTests`, `WrongUserTests` | 39 passed |
| `ResumeConstructor.Core.ArchitectureTests`, after the last edit | 36 passed |

The whole backend suite was not run, as the brief says.

## Breaks

Each was a scratch edit, run and undone. The product already behaves as the tests ask, so these runs stand in for the red
run of Task 2.

| Break | What turned red |
|-------|-----------------|
| A scratch route `DELETE /api/library/contacts/{contactId:guid}` without a row | `EveryRouteWithASession_OfTheHost_HasARowInTheTable` named it and said what to add |
| The save of the profile does not compare the library id | `EveryIdOfEveryRoute_…(PUT /api/library/profile, libraryId)`: 200 in place of 404 |
| A scratch route for the order of roles answers 409 for an unknown id | The same test, for `jobId`, `roleId`, `secondRoleId` and all three together |
| A scratch route for the deletion of a contact outside the group with the limit | `EveryChangingLibraryRoute_AccountIsOverItsLimit_Answers429AndChangesNothing` |
| The row of the profile names another action | `EveryChangingLibraryRoute_CalledByItsOwner_WritesExactlyOneChangeSet` |

With correct scratch versions of the two routes and their rows all 56 tests passed, so the table can already express an id
in the address, a version in the query and an order list.

## Deviations from Plan

**1. [Rule 2 - Missing proof] A row names every id of an order list, not one for the whole list**
- The new test `EveryRowOfTheTable_ItsCall_CarriesExactlyTheNamedIds` compares the names with the ids in the call, so an id
  that a row forgets is found. That leaves no room for a list that counts as one. The walk now tries each place of a list.

**2. [Rule 2 - Missing proof] One more case for a route with several ids**
- All ids are foreign at once. A foreign parent beside items of the caller can be refused only for not belonging together,
  which would hide a missing check of the owner.

**3. [Rule 3 - Blocking] Seven test names differ from the plan**
- The plan gives them in two parts, and `TestNameTests` ask for three. They got a middle part such as `OfTheHost`. The
  first commit still has the short names of six, so the architecture tests are red on that commit alone.

**4. [Rule 2 - Missing proof] More tests than the plan names**
- `Table_ChangingRouteWithoutAnAction_IsFound` and `MappedRoute_ParameterThatWantsAGuid_GetsOne`.

**Files outside the plan's list:** none. No check was weakened.

## Issues Encountered

None.

## Known Limits

- The walk for a route without an id compares the library rows and the account row of the first user, not the other account
  tables. The routes of the ways to sign in answer 409 or change nothing for the caller of the walk, who has a password
  and no Google link; their own tests prove what they change.

## Known Stubs

None.

## For the owner

Nothing to do.

## Notes for later plans

- **Plans 14 and 16:** add one row per route in `RouteSamples`. Name the parameters of the address `contactId`, `jobId`,
  `roleId` and `bulletId`. An order list names both items, such as `Ids = [ContactId, SecondContactId]`, and its body sends
  them in the other order. A deletion sets `Query = "version=1"`. The address is made from the pattern.
- The call of a row has to succeed and change something in a library of `LibraryFiller`, where every version is 1. The
  first job has two roles, and the first role has two bullets.
- **Plan 21:** the document of the test project names the new classes. The lagging lines named by earlier plans were left.
- `STATE.md` and `ROADMAP.md` are untouched. `REQUIREMENTS.md` is unchanged, because later plans of the phase also declare
  `ACCT-07`.

## Next Phase Readiness

Plan 14 can add the first routes that take the id of an item.

## Self-Check: PASSED

- The four created files exist in the worktree.
- The commits `bfbacca` and `870fbe7` are ancestors of HEAD.
