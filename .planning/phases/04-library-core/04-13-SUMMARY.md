---
phase: 04-library-core
plan: 13
subsystem: api
tags: [minimal-api, library, rate-limit, openapi, generated-client, integration-tests]

requires:
  - phase: 04-library-core
    provides: the use cases of the library (04-10), the stored library with its change log (04-12), the limit LibraryChangeLimit (04-22)
provides:
  - GET /api/library (getLibrary) and PUT /api/library/profile (saveProfile)
  - LibraryEndpoints with one group for all library routes and an inner group with the change limit
  - LibraryAnswers, the one mapping from the outcome of a library use case to its answer
  - LibraryResponses and the nine contract types of the library, with the enum ContactType
  - The contract copy and the generated client, schemas and mocks with the tag library
  - The test helpers LibraryCalls, LibraryAnswer, StoredLibraryRows and SessionWithoutAccount
  - The published rule that a field error names a nested member by its path with dots
affects: [04-14, 04-15, 04-16, 04-17, 04-21, 04-23]

actuals:
  tokens: 55508
  tasks: 3
  commits: 5
plan_head_before: 924ed0951fa597b9548f5add8b3d59985ae5ce2c
plan_head_after: 033be4b1e473f0a0e79201b46bbd3e4e0d35c44b

tech-stack:
  added: []
  patterns:
    - "A changing library route is mapped in LibraryEndpoints.MapChanges and gets the limit from the group"
    - "An endpoint hands the result of its use case and a mapping to LibraryAnswers.ToAnswerAsync"
    - "A test that nothing changed compares StoredLibraryRows before and after the call"
    - "Two refusals are compared whole with LibraryAnswer.WithoutTheTraceId, not by their status"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/LibraryResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/ProfileResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/ContactResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/ContactType.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/JobResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/RoleResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/BulletResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/TextRunResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/SaveProfileRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/GetLibraryEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/SaveProfileEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryAnswers.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryResponses.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryReadTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/ProfileTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryAnswer.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryCalls.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/StoredLibraryRows.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/SessionWithoutAccount.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/FieldErrorMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ApplicationRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/InMemoryLibraryStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated-mocks.test.ts
    - src/backend/docs/code-architecture.md
    - src/backend/docs/testing.md
    - src/backend/docs/user-data.md

key-decisions:
  - "fullName is optional in the contract of the save, so a missing name gets a field error as a blank one does; libraryId is the only required member"
  - "An outcome that LibraryAnswers does not know throws and answers 500; only an account that is gone ends a session"
  - "The no-store header is set by a filter of the group, so it covers every answer from the limit on; earlier refusals hold no user data"
  - "A field path through a list names the list and no position, such as runs.link, as the use cases already send it"
  - "Two limit cases stay on a route of the tests: one count over two routes, and an id in the path that is no id"

patterns-established:
  - "A new library route is added to MapChanges when it changes something, and refuses only through LibraryAnswers"

requirements-completed: [LIB-01, ACCT-07]

coverage:
  - id: D1
    description: "A user saves the profile and reads it again with the whole library in its order"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ProfileTests.cs#PutProfile_FirstSave_AnswersItWithVersionOneAndTheReadShowsIt"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryReadTests.cs#GetLibrary_FullLibrary_AnswersEveryKindInItsOrder"
        status: pass
    human_judgment: false
  - id: D2
    description: "Wrong values, another version and another library are refused and store nothing"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ProfileTests.cs#PutProfile_WrongValues_Answers400WithTheFields"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/ProfileTests.cs#PutProfile_AnotherVersion_Answers409AndStoresNothing"
        status: pass
    human_judgment: false
  - id: D3
    description: "A second user gets nothing, and cannot tell a library of another user from one that does not exist"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs#PutProfile_LibraryOfAnotherUser_Answers404AndChangesNothingOfBoth"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs#GetLibrary_AnotherUser_ShowsItsOwnLibraryOnly"
        status: pass
    human_judgment: false
  - id: D4
    description: "Changes are limited by account, a refused change stores nothing, and the read has no limit"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs#PutProfile_OverTheLimit_StoresAndRecordsNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs#GetLibrary_ManyCallsOverTheLimit_IsNeverLimited"
        status: pass
    human_judgment: false
  - id: D5
    description: "The web app has the contract and a generated client with the library"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/generated-mocks.test.ts#every generated mock passes its own Zod schema"
        status: pass
    human_judgment: false

duration: 17min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 13: The first library routes Summary

**A signed-in user reads the whole library with `GET /api/library` and saves the profile with `PUT /api/library/profile`. Changes are limited by account, and a second user gets the same answer as for a library that does not exist.**

## Performance

- **Duration:** about 17 min, from the start mark to the last code commit
- **Tasks:** 3
- **Files changed:** 60, of which 22 are generated

## Accomplishments

- The two routes stand in one group with the tag `library`, the need of a session and `Cache-Control: no-store`. The
  changing route stands in an inner group with the limit, and no endpoint class names the limit.
- `LibraryAnswers` maps every outcome of a library use case, also those that only later routes give.
- The 404 for the library of another user equals the 404 for one that nobody has in its status, headers and body, apart
  from the trace id. A test compares them whole.
- A session that names no account passes the limit, gets 401 and is ended, each time.
- The contract copy, the client, the schemas and the mocks hold both operations.

## Task Commits

1. **Task 1: a user saves a profile and reads it again over HTTP** - `6017a16` (feat)
2. **Task 2: the limit and the second user** - `635128a` (test, red), `b5916bd` (feat, green)
3. **Task 3: the contract, the client and the documents** - `64edc7a` (feat), `033be4b` (docs)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| Task 1: `LibraryReadTests`, `ProfileTests`, `LibraryUseCaseTests`, `LanguageTests` | 62 passed |
| Task 1: `ContractTypeTests` | 4 passed |
| After the commit of Task 1: all classes on `InMemoryLibraryStore`, with `LibraryReadTests` and `ProfileTests` | 124 passed |
| Red run of Task 2: `LibraryChangeLimitTests`, `WrongUserTests`, `ProfileTests` | 16 of 52 failed, all in `LibraryChangeLimitTests` and for a missing 429 |
| Task 2: the same with `RequestHeaderTests` and `RateLimitTests` | 74 passed |
| Task 3: `ApiContractTests`, `ProblemDocumentTests`, `UnpublishedRouteTests` | 23 passed |
| `ResumeConstructor.Core.ArchitectureTests`, after the last edit | 35 passed |
| `user-app`: type check, `prettier --check`, ESLint on the changed test | clean |
| `user-app`: the whole component suite | 2109 passed in 82 files |
| `user-app`: duplication | 0 clones |
| A second run of both generators | changes nothing |

The full backend suite, `pnpm check` and the end-to-end suite were not run, as the plan says. `generate:check` was not
run; the second run of the generators shows the same for the generated files.

## Breaks

Both breaks were made in one scratch edit, run against `LibraryReadTests`, `ProfileTests` and `WrongUserTests` (44
tests, 5 red), and undone.

| Break | Tests that name it |
|-------|--------------------|
| The group does not set `no-store` | `GetLibrary_AnyAnswer_IsNotStored`, `PutProfile_FirstSave_AnswersItWithVersionOneAndTheReadShowsIt` (both cases) |
| The save does not compare the library id | `PutProfile_LibraryOfAnotherUser_Answers404AndChangesNothingOfBoth`, `PutProfile_LibraryOfAnotherAccount_Answers404AndStoresNothing` |

The red run of Task 2 is the break for the missing limit.

`WrongUserTests`, `PutProfile_Saved_WritesOneChangeSet` and the case of a session without an account were green in the
red run: they prove what the use cases and Task 1 already gave.

## Decisions Made

See `key-decisions`. The tests of the limit on routes of the tests moved to the real route where it proves the same.
The case "the endpoint itself refuses" moved too: a blank name, another library and another version show it.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The test host of the use cases no longer registers them itself**
- **Issue:** `InMemoryLibraryStore` called `AddLibrary` by reflection, because `AddApplication` did not. Now it does.
- **Fix:** The call is taken out. The summary of `LibraryRegistration` and a paragraph of the Application document said
  the same and are corrected.
- **Commit:** `6017a16`

**2. [Rule 2 - One mapping] `FieldErrorMapping.CodeOf` is internal in place of private**
- **Issue:** The library needs the same mapping from a broken rule to its code.
- **Fix:** It is shared and not written twice.
- **Commit:** `6017a16`

**3. [Rule 2 - Missing proof] More tests than the plan names**
- `GetLibrary_EachTypeOfContact_IsAnsweredByItsName`, `GetLibrary_SessionNamesNoAccount_Answers401AndEndsTheSession`,
  `PutProfile_AccountIsGone_Answers401AndEndsTheSession`, `PutProfile_RefusedAfterTheLimit_TakesThePermit` and
  `PutProfile_SessionNamesNoAccount_Answers401AndEndsTheSessionEveryTime`.
- Four helpers in `Infrastructure/` carry them.

**Files outside the plan's list:** `LibraryRegistration.cs`, `ResumeConstructor.Core.Application/docs/README.md`,
`FieldErrorMapping.cs`, `InMemoryLibraryStore.cs`, and the new helpers `LibraryAnswer.cs`, `LibraryCalls.cs`,
`StoredLibraryRows.cs` and `SessionWithoutAccount.cs`.

**Total deviations:** 3. No check was weakened.

## Issues Encountered

None.

## Known Stubs

None.

## For the owner

Nothing to do.

## Notes for later plans

- **Plans 14 to 16:** map a changing route in `LibraryEndpoints.MapChanges`, declare 400, 404 and 409 on the route, and
  answer with `LibraryAnswers.ToAnswerAsync`. A use case that gives no item back needs a second entry point beside it;
  `RefuseAsync` holds the refusals. Add the operation to the contract copy and to `schemaOfMock`.
- **Plans 14 to 16:** the mapping of a contact type exists from the store to the contract only. A request needs the other
  direction.
- **Plan 21:** the context of record 0008 still says that the library routes "come with the library in Phase 4". It was
  left as it is.
- **Plan 23:** `WrongUserTests` holds the two cases the walk starts from. `StoredLibraryRows` fails when the model gets
  an owned table that it does not read.
- **The web app:** `saveProfile` needs `libraryId` of the read, and `version` only when a profile was shown. A missing
  `profile`, `location`, `end`, `label`, `description` or `link` is left out of an answer, not sent as null.
- `requirements.ready-ids` answers that `LIB-01` and `ACCT-07` are blocked by later plans, so `REQUIREMENTS.md` is
  unchanged. `STATE.md` and `ROADMAP.md` are untouched.

## Next Phase Readiness

The routes of contacts, jobs, roles and bullets can be added to the same group.

## Self-Check: PASSED

- Every file under `key-files` exists in the worktree.
- The commits `6017a16`, `635128a`, `b5916bd`, `64edc7a` and `033be4b` are ancestors of HEAD.
