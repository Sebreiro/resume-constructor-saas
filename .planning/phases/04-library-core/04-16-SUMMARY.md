---
phase: 04-library-core
plan: 16
subsystem: api
tags: [minimal-api, library, roles, bullets, formatted-text, logging, openapi, generated-client, integration-tests]

requires:
  - phase: 04-library-core
    provides: the use cases of roles and bullets (04-10), the routes of contacts and jobs with their shapes (04-14), the walk over every route with RouteSamples (04-23), the failing write of a record (04-12)
provides:
  - POST, PUT and DELETE of a role and of a bullet, and PUT of the order of each list
  - TextRunRequestDto, AddBulletRequestDto, EditBulletRequestDto and EditRoleRequestDto
  - LibraryResponses.RunsOf, which hands a run that is null to the use case
  - LibrarySecretLogTests, a flow over every changing route that looks for every text of a library in every log entry
  - The two EF Core events of a failed save and a failed command at Debug, for every context
  - The contract copy and the generated client, schemas and mocks with all eighteen operations of the library
affects: [04-17, 04-18, 04-19, 04-21]

actuals:
  tokens: 68781
  tasks: 3
  commits: 6
plan_head_before: 67d2a098cd309075279865152c14c7340d5c242a
plan_head_after: 8eb8d7c674513e00e2ba3cfccba93ddd098b1136

tech-stack:
  added: []
  patterns:
    - "A test over a rule with many cases reads the cases from the test of the rule, so the list stands once"
    - "A log test collects its secrets from the bodies it sent and the library it read, and fails for a changing route without a step"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/TextRunRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/AddBulletRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/EditBulletRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/EditRoleRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/BulletEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/RoleEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/BulletTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/RoleTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibrarySecretLogTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryResponses.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseProvider.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryCalls.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RouteSamples.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated-mocks.test.ts

key-decisions:
  - "The text and the bold mark of a run are required in the contract, so a run without one answers 400 without a code; the list of runs is optional there, so a body without it gets the field error Required"
  - "A run that is null reaches the use case, which answers the field error Invalid on runs"
  - "EF Core writes its lines of a failed save and a failed command at Debug for every context, because only the code around a save knows whether it is an error"

patterns-established:
  - "A new kind of item gets one Step for each of its routes in LibrarySecretLogTests"

requirements-completed: [LIB-03, LIB-04, ACCT-07]

coverage:
  - id: D1
    description: "A user adds, edits, deletes and reorders roles, and the last role of a job stays"
    requirement: LIB-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/RoleTests.cs#PostRole_UnderAJob_GoesToTheEnd"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/RoleTests.cs#DeleteRole_TheLastOne_Answers409LastRoleAndKeepsIt"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs#PutOrder_NewOrder_Answers204AndMovesTheItemsOnly"
        status: pass
    human_judgment: false
  - id: D2
    description: "A bullet with bold words and links comes back as it was typed, in its one stored form"
    requirement: LIB-04
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/BulletTests.cs#PostBullet_TextThatLooksLikeCode_ComesBackAsTyped"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/BulletTests.cs#PostBullet_RunsThatBelongTogether_AreAnsweredJoined"
        status: pass
    human_judgment: false
  - id: D3
    description: "An address that is not allowed is stored in no spelling, from the add and from the edit"
    requirement: LIB-04
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/BulletTests.cs#PostBullet_LinkAddress_IsStoredOrRefused"
        status: pass
    human_judgment: false
  - id: D4
    description: "No text of a library is in a log entry of any level, for a stored, a refused and a failing change"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySecretLogTests.cs#LibraryFlow_EveryLevel_LogsNoContent"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibrarySecretLogTests.cs#LibraryFlow_SaveFails_LogsNoContent"
        status: pass
    human_judgment: false
  - id: D5
    description: "Each id of the eight routes, taken from another user, answers 404 and changes nothing, and each route is limited"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs#EveryIdOfEveryRoute_OfAnotherUser_Answers404AndChangesNothingOfBoth"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs#EveryChangingLibraryRoute_AccountIsOverItsLimit_Answers429AndChangesNothing"
        status: pass
    human_judgment: false
  - id: D6
    description: "The web app has the contract and a generated client with all eighteen operations of the library"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/generated-mocks.test.ts#every generated mock passes its own Zod schema"
        status: pass
    human_judgment: false

duration: 25min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 16: The routes of roles and bullets Summary

**A signed-in user adds, edits, deletes and reorders roles and bullets over eight HTTP routes. A bullet is stored as typed runs in one form, and a test over every changing route proves that no text of a library reaches a log.**

## Performance

- **Duration:** about 25 min, from the start mark to the last code commit
- **Tasks:** 3
- **Files changed:** 45, of which 22 are generated and 5 are documents

## Accomplishments

- All eighteen operations of the library exist. The eight new ones stand in the group of changing routes, and each has
  its row in `RouteSamples`, so the walks over every route cover it.
- A bullet comes back sign by sign as it was typed: markup, templates, quotes, an emoji of several code points and
  right-to-left text. The answer holds the stored form.
- `{"text":null}`, a run that is null and a list that is null answer 400 from the add and from the edit, never 500.
- Every address of `LinkAddressTests`, allowed and refused, goes through the real routes. The test reads them from that
  class, so the list stands once. The refused ones leave every row of the library as it was.
- The greatest bullet, 2000 three-byte characters in 80 runs with 2000 characters of addresses, fits into the 16384
  bytes of a body.
- A save that another one beat and that is then stored leaves no line at `Error` any more. A save that fails for good
  leaves one: the exception in the log of the exception handler, with the trace id of the answer.

## Task Commits

1. **Task 1: bullets** - `b65f116` (test, red), `675852e` (feat, green)
2. **Task 2: roles and the logs** - `92bfe7c` (test, red), `6780e65` (feat, green)
3. **Task 3: the contract, the client and the documents** - `e2d8f68` (feat), `8eb8d7c` (docs)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release`, after the last edit | 0 warnings, 0 errors |
| Red run of Task 1, with the routes not mapped | 64 of 113 failed |
| Task 1: its six test classes, and the same run again as the gate of the tracer | 144 passed |
| Red run of Task 2: routes not mapped, EF Core lines at `Error` | 52 of 118 failed |
| Task 2: its seven test classes | 149 passed |
| Task 3: `ApiContractTests`, `ProblemDocumentTests` | 19 passed |
| `ResumeConstructor.Core.ArchitectureTests`, after the last edit | 36 passed |
| The whole `Library/`, `Protection/` and `Http/` folders, after the last edit | 506 passed |
| `user-app`: type check, `prettier --check` and ESLint on the changed test | clean |
| `user-app`: the whole component suite | 2134 passed in 82 files |
| `user-app`: duplication | 0 clones |
| A second run of both generators | changes nothing |

The full backend suite, `pnpm check` and the end-to-end suite were not run, as the brief says.

## Breaks

Each break was a scratch edit and was undone.

| Break | Test that names it |
|-------|--------------------|
| The deletion of a role and of a bullet always sends the version 1 | `DeleteRole_OlderVersion_Answers409`, `DeleteRole_TheLastOne_Answers409LastRoleAndKeepsIt` and `DeleteBullet_OlderVersion_Answers409` |
| A run that is null is dropped | `PostBullet_NullRun_Answers400`, both cases |
| The routes of roles stand outside the limited group | `EveryChangingLibraryRoute_AccountIsOverItsLimit_Answers429AndChangesNothing` |
| EF Core writes the values of its commands | `LibraryFlow_EveryLevel_LogsNoContent` |
| The two events of EF Core stay at `Error` | `LibraryFlow_SaveFails_LogsNoContent` and `LibraryFlow_SaveIsBeatenAndThenStored_LogsNoEntryAtErrorOrAbove` |

The last two breaks were made in one build, so the second and third test of that class failed by the lines at `Error`
before they looked for a text.

## Decisions Made

See `key-decisions`.

## Deviations from Plan

**1. [Ordered by the run] Two EF Core events are lowered to `Debug`**
- **Issue:** EF Core writes events 10000 and 20102 at `Error` for a save that is beaten and then stored.
- **Fix:** `DatabaseProvider.Configure` lowers both, for every context of the product.
- **What it costs:** `DatabaseStatusReader` catches an error of the database and answers only "not ready". The line of
  EF Core was the only one with the reason. It is now at `Debug`, and the documents of the layer say so.
- **Commit:** `6780e65`

**2. [Test names] Three names differ from the plan**
- A test name has three parts here, so `PutRole_KeepsItsBulletsAndItsId` is `PutRole_SeenVersion_KeepsItsBulletsAndItsId`
  and the tests of the dates are `PostRole_Dates_ComeBackAsSent` and
  `PostRole_DatesAndTextsThatBreakARule_Answers400WithTheFields`.

**3. [Plan text] The product names no id in its own log lines**
- The one line of the library store holds only the number of the try. The id of an item is in the line of the request,
  through its address, and the flow test checks that.

**4. [Rule 2 - Missing proof] More tests than the plan names**
- A full role of 200 bullets answers 409 `ListFull`, and a run that does not bind answers 400 without a code.

**Files outside the plan's list:** `DatabaseProvider.cs` and the document of the data access layer, for the lowered
events, and the test helper `LibraryCalls.cs`.

**Total deviations:** 4. No check was weakened.

## Issues Encountered

- The log test does not look for the dates of a role and the type of a contact. A date such as `2020` stands in times
  and ids by chance, and a type is a word of the contract. The class says so.
- The component suite uses the fixed port 63315. It did not start while another run on this machine held the port, and
  passed on a later try.
- The first try of the first three breaks did not compile, and its test run used the old build. It was made again.

## Known Stubs

None.

## For the owner

Nothing to do.

## Notes for later plans

- **The web app:** `addRole(jobId, …)`, `editRole(roleId, …)`, `deleteRole(roleId, { version })`, `orderRoles(jobId, …)`,
  and the same for bullets with `addBullet(roleId, …)`. An edit of a role sends every value: an `end` or a `location`
  that is left out is removed.
- **The editor of a bullet:** take the runs of the answer as the new text, because they can differ from what was sent.
  `bold` is required in each run, and `link` is left out when there is none.
- **The form of a bullet:** the error fields are `runs` and `runs.link`. `TooLong` on `runs` carries 2000, 80 or 4000.
- **A later kind of item:** add its steps to `LibrarySecretLogTests`, its rows to `RouteSamples` and its arms to
  `LibraryOrderTests`.
- **`/api/service-status` and the health check:** a database that fails there leaves its reason at `Debug` only. A line
  of the product in `DatabaseStatusReader` would bring it back.
- `REQUIREMENTS.md`, `STATE.md` and `ROADMAP.md` are untouched.

## Next Phase Readiness

Every route of the phase exists.

## Self-Check: PASSED

- Every file under `key-files` exists in the worktree.
- The six commits named under Task Commits are ancestors of HEAD.
