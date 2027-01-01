---
phase: 04-library-core
plan: 14
subsystem: api
tags: [minimal-api, library, contacts, jobs, reorder, openapi, generated-client, integration-tests]

requires:
  - phase: 04-library-core
    provides: the use cases of contacts and jobs (04-10), the first library routes with LibraryAnswers (04-13), the walk over every route with RouteSamples (04-23)
provides:
  - POST, PUT and DELETE of a contact and of a job, and PUT of the order of each list
  - OrderRequestDto, the one request of every order
  - RoleRequestDto and LibraryResponses.RoleValuesOf, which the routes of roles reuse
  - LibraryAnswers.AnswerWithItemAsync and AnswerWithoutItemAsync, which hold the check of the session for every endpoint
  - LibraryOrderTests, which proves the order of each list it is given
  - The contract copy and the generated client, schemas and mocks with the eight operations
affects: [04-15, 04-16, 04-17, 04-21]

actuals:
  tokens: 54433
  tasks: 3
  commits: 6
plan_head_before: afe4618016defd6b87961ddda1587f7a5eda51c9
plan_head_after: dbd4e8beff7c88967aa6098a85fb6f896fe06704

tech-stack:
  added: []
  patterns:
    - "The four routes of one kind of item share a class, which maps them in a group that declares 400, 404 and 409"
    - "An endpoint hands its use case as a function to LibraryAnswers.AnswerWithItemAsync or AnswerWithoutItemAsync"
    - "A deletion names the version the user saw in the query of its address"
    - "A test of an order is a theory over the lists, so a new list is one InlineData and two switch arms"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/AddContactRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/EditContactRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/OrderRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/AddJobRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/EditJobRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/RoleRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/ContactEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/JobEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/ContactTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/JobTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryAnswers.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryResponses.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryAnswer.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryCalls.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RouteSamples.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated-mocks.test.ts

key-decisions:
  - "A text that a rule requires is optional in the contract, so a body without it gets a field error; libraryId, type, version, role and ids are required, and a body without one of them answers 400 without a code"
  - "A new job without a role is no body of the route, because a job always has a first role"
  - "The check that the session names an account stands once, in LibraryAnswers, and not in each of the eight handlers"

patterns-established:
  - "A new kind of item gets one endpoint class, a line in LibraryEndpoints.MapChanges, and a row for each route in RouteSamples"

requirements-completed: [LIB-01, LIB-03, ACCT-07]

coverage:
  - id: D1
    description: "A user adds, edits and deletes contacts, and only web addresses are stored as links"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ContactTests.cs#PostContact_EachType_AnswersTheStoredContact"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ContactTests.cs#AddAndEdit_AddressThatIsNoWebAddress_Answers400AndStoresNothing"
        status: pass
    human_judgment: false
  - id: D2
    description: "A user adds a job with its first role, edits it, and deletes it with everything under it"
    requirement: LIB-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/JobTests.cs#PostJob_WithItsFirstRole_AnswersBothWithTheirIds"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/JobTests.cs#PutJob_SeenVersion_KeepsTheRolesAndTheId"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/JobTests.cs#DeleteJob_WithRolesAndBullets_TakesAllOutOfTheLibrary"
        status: pass
    human_judgment: false
  - id: D3
    description: "Contacts and jobs are put into another order, and a list that does not fit moves nothing"
    requirement: LIB-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs#PutOrder_NewOrder_Answers204AndMovesTheItemsOnly"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs#PutOrder_OneLeftOut_Answers409AndMovesNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs#PutOrder_IdThatIsNotInTheList_Answers404AndMovesNothing"
        status: pass
    human_judgment: false
  - id: D4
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
  - id: D5
    description: "The web app has the contract and a generated client with the eight operations"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/generated-mocks.test.ts#every generated mock passes its own Zod schema"
        status: pass
    human_judgment: false

duration: 23min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 14: The routes of contacts and jobs Summary

**A signed-in user adds, edits, deletes and reorders contacts and jobs over eight HTTP routes. A job is made together with its first role, and every refusal is one of the common answers of the library.**

## Performance

- **Duration:** about 23 min, from the start mark to the last code commit
- **Tasks:** 3
- **Files changed:** 49, of which 26 are generated

## Accomplishments

- The eight routes stand in the group of changing routes, so each needs a session, takes a permit of the limit and
  answers with `no-store`. Each has its row in `RouteSamples`, so the walks over every route cover it.
- An item of another user, a deleted one and an unknown one get the same 404. An order that leaves out an item answers
  409 `OrderChanged`.
- A wrong value of the first role is named by its path, such as `role.title`, and neither the job nor the role is
  stored.
- Script addresses and other addresses that are no web address were sent through the real add and edit routes of a
  contact. All were refused and nothing was stored.
- The contract copy, the client, the schemas and the mocks hold the eight operations.

## Task Commits

1. **Task 1: contacts** - `8d3dda8` (feat)
2. **Task 2: jobs with their first role** - `3e34ad6` (test, red), `d1b6b63` (feat, green)
3. **Task 3: the contract, the client and the documents** - `61022aa` (feat), `4a7782d` (docs)
4. **A gap that a break showed** - `dbd4e8b` (test)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release`, after the last edit | 0 warnings, 0 errors |
| Task 1: its six test classes | 125 passed |
| Red run of Task 2: `JobTests`, `LibraryOrderTests`, `WrongUserTests`, `ChangeLogRouteTests` | 45 of 78 failed, because the routes of jobs were not mapped |
| Task 2: its six test classes, with `ContactTests` | 169 passed |
| Task 3: `ApiContractTests`, `ProblemDocumentTests`, with `ContactTests` | 79 passed |
| `ResumeConstructor.Core.ArchitectureTests`, after the last edit | 36 passed |
| The whole `Library/` and `Protection/` folders, before `dbd4e8b` | 374 passed |
| The same two folders, after `dbd4e8b` | 374 passed |
| `user-app`: type check, `prettier --check`, ESLint on the changed test | clean |
| `user-app`: the whole component suite | 2134 passed in 82 files |
| `user-app`: duplication | 0 clones |
| A second run of both generators | changes nothing |

The full backend suite, `pnpm check` and the end-to-end suite were not run, as the brief says.

## Breaks

Each break was a scratch edit and was undone. The first five were made in one build and run against `ContactTests`,
`JobTests` and `LibraryChangeLimitTests`.

| Break | Test that names it |
|-------|--------------------|
| A link may be any address that a text may link to, such as `mailto:` | `AddAndEdit_AddressThatIsNoWebAddress_Answers400AndStoresNothing` |
| The routes of jobs stand outside the limited group | `EveryChangingLibraryRoute_AccountIsOverItsLimit_Answers429AndChangesNothing` |
| The location of a role is taken from its title | `PostJob_WithItsFirstRole_AnswersBothWithTheirIds` |
| The type GitHub is stored as LinkedIn | `PostContact_EachType_AnswersTheStoredContact` |
| The deletion of a contact always sends the version 1 | None at first. After `dbd4e8b`, the same break in both kinds: `DeleteContact_OlderVersion_Answers409` and `DeleteJob_OlderVersion_Answers409` |

## Decisions Made

See `key-decisions`.

## Deviations from Plan

**1. [Rule 2 - One place] Two entry points in `LibraryAnswers`**
- **Issue:** Each of the eight handlers needs the same check that the session names an account, and a deletion and an
  order give no item back.
- **Fix:** `AnswerWithItemAsync` and `AnswerWithoutItemAsync` take the use case as a function and hold the check.
- **Commit:** `8d3dda8`

**2. [Plan text] The type `Unknown` is refused without a code**
- **Issue:** The plan lists it among the wrong values with field errors. The JSON contract refuses it when the body is
  read, so the answer is 400 without a code.
- **Fix:** `PostContact_BodyDoesNotBind_Answers400WithoutACode` proves it.
- **Commit:** `8d3dda8`

**3. [Process] Task 1 has no red run**
- Its tests and its code were written together. The breaks above show that its tests can fail.

**4. [Rule 2 - Missing proof] The version of a deletion was not proved**
- **Fix:** After the refused deletion, both tests delete the item with its stored version 2.
- **Commit:** `dbd4e8b`

**Files outside the plan's list:** `LibraryAnswers.cs`, and the test helpers `LibraryAnswer.cs` and `LibraryCalls.cs`.

**Total deviations:** 4. No check was weakened.

## Issues Encountered

The first run of `generated-mocks.test.ts` ended with an error before any test ran. The same command passed on the next
try; the cause was not looked into.

## Known Stubs

None.

## For the owner

Nothing to do.

## Notes for later plans

- **Plan 16:** make one endpoint class for each kind, answer through `AnswerWithItemAsync` and `AnswerWithoutItemAsync`,
  and map it in `LibraryEndpoints.MapChanges`. `RoleRequestDto`, `LibraryResponses.RoleValuesOf` and `OrderRequestDto`
  are ready. `RoleOf` in `LibraryResponses` is still private.
- **Plan 16:** `LibraryOrderTests` takes a new list as one more `InlineData` on each theory and one arm in `IdsOf` and
  `NewItemOf`. Its item of another list is a role, so the list of roles needs another one.
- **Plan 16:** `LibraryCalls` has `RoleBody`, `OrderBody`, `AddressOf`, `SendAsync` and `DeleteAsync`. Add each operation
  that answers an item to `schemaOfMock`.
- **The web app:** a deletion is `deleteContact(contactId, { version })`, and the same for a job. An edit sends every
  value: a `label` or a `description` that is left out is removed.
- `GetLibraryEndpoint` and `SaveProfileEndpoint` still hold their own check of the session and use `ToAnswerAsync`.
- `REQUIREMENTS.md`, `STATE.md` and `ROADMAP.md` are untouched.

## Next Phase Readiness

The routes of roles and bullets can be added in the same way.

## Self-Check: PASSED

- Every file under `key-files` exists in the worktree.
- The commits `8d3dda8`, `3e34ad6`, `d1b6b63`, `61022aa`, `4a7782d` and `dbd4e8b` are ancestors of HEAD.
