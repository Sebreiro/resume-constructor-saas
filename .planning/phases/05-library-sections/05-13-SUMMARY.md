---
phase: 05-library-sections
plan: 13
subsystem: api
tags: [dotnet, openapi, contract, library, react, msw]

requires:
  - phase: 05-library-sections
    provides: The contract types of the nine kinds and the enum LanguageLevel (plan 03)
  - phase: 05-library-sections
    provides: LibraryDto with every list, and CreatedAt in the DTO of every item (plan 11)
provides:
  - GET /api/library with every kind of item, each list in the order of its user
  - createdAt in the answer of every item of all 13 kinds
  - FlatItemResponses, GroupedItemResponses and LanguageLevelNames
  - The contract copy and the generated client with the wider library
  - CreationMomentTests, which run for every entry of LibraryLists
affects: [05-07, 05-10, 05-12, 05-14, 05-15, 05-16, 05-17, 05-18, 05-19, 05-20, 05-22, library, resume-editor]

actuals:
  tokens: 27567
  tasks: 3
  commits: 3
plan_head_before: b17613fc9d8b18dc069a7631f80bfccf38f76f15
plan_head_after: d99925fd46a4f95d82affad194d1fa87f409cb19

tech-stack:
  added: []
  patterns:
    - A typed library of a test starts from mockEmptyLibrary, so a further list is added in one place
    - A mocked item names mockCreatedAt as the moment it was made

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/FlatItemResponses.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/GroupedItemResponses.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LanguageLevelNames.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/CreationMomentTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/LibraryResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/*ResponseDto.cs (the 13 items)
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryResponses.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/{LibraryRead,LibraryContract,LibrarySecretLog,Contact,Job,Role,Bullet}Tests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryLists.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/WrongUserTests.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/library-mock-scenarios.ts

key-decisions:
  - "A level in a request that is missing or is none becomes nothing for the use cases, and a stored level without a name stops the answer"
  - "The moment of an item is proved by a table of lists, so a new kind joins the proof by its entry"

patterns-established:
  - "LibraryLists.Entry.EditOfTheNewItem: each list names an edit of its new item"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "The read answers every kind in the user's order, and a missing value is left out"
    requirement: LIB-11
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/LibraryReadTests.cs#GetLibrary_FullLibrary_AnswersEveryKindInItsOrder, GetLibrary_NewUser_AnswersEmptyListsAndNoProfile"
        status: pass
    human_judgment: false
  - id: D2
    description: "A level is answered by its name, and a stored level without a name stops the answer"
    requirement: LIB-08
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/LibraryReadTests.cs#GetLibrary_EachLevelOfALanguage_IsAnsweredByItsName, GetLibrary_StoredLevelWithoutAName_StopsTheAnswer; LibraryContractTests.cs#LevelNames_EachLevel_KeepsItsNameBothWays, LevelNames_NumberThatIsNoLevel_BecomesNoOtherOne"
        status: pass
    human_judgment: false
  - id: D3
    description: "The library of another account is never part of the answer"
    verification:
      - kind: integration
        ref: "IntegrationTests/Protection/WrongUserTests.cs#GetLibrary_AnotherUser_ShowsItsOwnLibraryOnly"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every item is answered with the moment it was made, which an edit keeps and no request names"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/CreationMomentTests.cs#AddThenEdit_ItemOfAList_KeepsTheMomentOfTheAdd; LibraryContractTests.cs#LibraryTypes_MomentOfCreation_IsInEveryItemAndInNoRequest"
        status: pass
    human_judgment: false
  - id: D5
    description: "The app compiles and its component tests pass with the wider answer"
    verification:
      - kind: component
        ref: "the component project, 2818 tests"
        status: pass
      - kind: e2e
        ref: "e2e/library-profile.spec.ts, run by the orchestrator after the merge"
        status: unknown
    human_judgment: false

duration: 29min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 13: The Wider Library Answer Summary

**One read answers all thirteen kinds of items in the order of their user, each with the moment it was made, and the
app has the client for it**

## Performance

- **Duration:** about 29 min
- **Started:** 2027-01-02T01:45Z
- **Completed:** 2027-01-02T02:14Z
- **Tasks:** 3
- **Files changed:** 75, of them 31 generated ones

## Accomplishments

- `GET /api/library` has seven new lists, none of them ever missing. A group has its skills and a custom section its
  items, and a value that is not there is left out.
- `createdAt` stands after `version` in the answer of each of the 13 kinds of items. It is required in the schema, is in
  no request, and the profile has none.
- A level passes by its name in both directions. The direction of a request is ready for plan 14.
- The contract copy and the generated files were written by their commands. Against the base of the plan, the only lines
  the copy lost are the `required` lists, which grew.

`STATE.md`, `ROADMAP.md` and `REQUIREMENTS.md` were not changed. `requirements-completed` copies the plan: the routes
and the screens of the new kinds are still missing.

## Task Commits

1. **Task 1: the read of a full library** - `4a28448` (feat)
2. **Task 2: the contract, the client and the typed libraries** - `152320b` (feat)
3. **Task 3: the moment an item was made** - `d99925f` (feat)

## Tests before the code

Tests and code of a task are in one commit. Before the lists were mapped, 4 of 76 tests failed: the full library, the
empty one, the one of another user, and the levels. Before `createdAt` was added, 18 of 205 failed. The evidence
classifier of the planning tool was not run.

The two tests of a stored level without a name passed from the start, because the mapping of the use cases stops it
already. The mapping of the API has its own test for it.

**BT 21:** each of the 13 lists was left unturned once in `TurnEveryList`: contacts, jobs, roles, bullets, summaries,
education, skill groups, skills, spoken languages, projects, certifications, custom sections, custom items.
`GetLibrary_FullLibrary_AnswersEveryKindInItsOrder` failed 13 times out of 13.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution, output read for "error" | 0 warnings, 0 errors |
| Tests of the library, whole namespace, after the last edit of the code | 564 passed |
| `WrongUserTests`, `ApiContractTests`, `LibraryChangeLimitTests`, `RequestHeaderTests` | 86 passed |
| Tests of the published contract | 25 passed |
| ArchitectureTests, whole project, after the last edit | 36 passed |
| Type check, `eslint` on `src/api`, `src/app` and `src/features/library`, Prettier | No finding |
| Duplication | 0 clones |
| Component suite after task 2 | 2818 passed |
| Component suite after task 3 | 2816 passed, 2 failed in `library-calls.test.tsx`: their exact answers lacked the new member. After the fix that file and the one of the mocks passed (35) |
| Second run of `generate:api` and `generate:worker`, after task 2 and after task 3 | The same checksum of all files before and after |
| The started host | Ran twice, on ports 5347 and 5348, each time stopped by its own id, and the port was free afterwards |
| `e2e/library-profile.spec.ts` | Not run: the orchestrator runs it after the merge |

## Decisions Made

- **A level in a request that is none becomes nothing**, as in the mapping of the use cases, so the rule of a spoken
  language refuses it.
- **Typed libraries start from `mockEmptyLibrary`.** Seven equal lines in four places are a clone for the duplication
  check. Now a further list is added in one place.
- **A job and its first role do not have the same moment.** The service makes each from a time of its own, a few
  ten-millionths of a second apart. The test expects that the role has one, not that the two are equal.

## Deviations from Plan

**1. [Rule 1 - Bug in a test] The log proof took a level of a language for a secret**
- **Found during:** Task 3, caused by task 1
- **Issue:** `LibrarySecretLogTests` looks for every text of the library in every log entry. The library now has the
  level `A2`, and these two signs stand in keys and ids by chance. Both tests of the flow failed for it alone.
- **Fix:** a level that the contract names is left out, as a type of a contact was already. The dates `issued` and
  `expires` are left out as `start` and `end` were: four digits also stand in ids by chance. Every other text of the new
  kinds is looked for. Commit `4a28448` alone has the two red tests.
- **Files modified:** LibrarySecretLogTests.cs
- **Commit:** `d99925f`

**2. Two files outside the plan's list**
- `ApiRoutes.cs`, a comment only: the one of `Library` named only the profile, the contacts and the jobs. Commit
  `4a28448`.
- `src/api/index.ts`, one line: it exports `mockCreatedAt`, because a test reaches the mocks through it only. Commit
  `d99925f`.

**3. The smoke run of task 2 was not made here**, as the orchestrator asked.

**Total deviations:** 1 fixed in a test, 2 small additions, 1 check handed over. **Impact:** none on the product.

## Known Stubs

None. The filled library of the mocks has empty new lists until plan 16 fills them, as the plan says.

## For the owner

Nothing.

## Next Phase Readiness

- **Plans 14 and 15:** the answers of the routes are `FlatItemResponses.SummaryOf`, `EducationOf`, `SpokenLanguageOf`,
  `ProjectOf` and `CertificationOf`, and `GroupedItemResponses.SkillGroupOf`, `SkillOf`, `CustomSectionOf` and
  `CustomItemOf`. Runs of a request still pass through `LibraryResponses.RunsOf`, and a level through
  `LanguageLevelNames.UseCaseLevelOf`. An entry of `LibraryLists` needs `EditOfTheNewItem`, a body with the version 1 and
  other values than `NewItemOf`; `CreationMomentTests` then run for it.
- **Plans 14 and 15, exact answers in a test:** an item of the filler has `LibraryCalls.MomentOfTheFiller`. An added item
  has the moment of its add, which a test takes from the answer.
- **App plans that were built at the same time (07, 10, 12):** a typed item without `createdAt` stops the type check.
  Write `createdAt: mockCreatedAt` (from `@/api`) after `version`, and start a typed library with `...mockEmptyLibrary`.
- **Plan 16:** the mock of an add takes `...newItem()`, and the one of an edit `createdAt: createdAtOf(id)`. `createdAtOf`
  and the check of the version read `rowsNow`, which has to list the new kinds too.
- **Plan 22:** the `Library/` row in the document of the integration tests does not name `CreationMomentTests`, and the
  steps for a new kind in `user-data.md` do not name `EditOfTheNewItem`.
- **Phase 6:** `createdAt` has up to seven digits after the second and the offset `+00:00`. Compare it as a time, not
  as a text.

## Self-Check: PASSED

The created files exist, and the three commits are on the branch.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
