---
phase: 05-library-sections
plan: 14
subsystem: api
tags: [dotnet, minimal-api, openapi, contract, library, integration-tests, msw]
status: complete

requires:
  - phase: 05-library-sections
    provides: GET /api/library with every kind, createdAt, FlatItemResponses and LanguageLevelNames (plan 13)
  - phase: 05-library-sections
    provides: KindRoutes, LibraryLists and RouteSamples.RowsOfAList (plan 23)
provides:
  - The twenty routes of summaries, education entries, spoken languages, projects and certifications
  - SectionProofs, the shared steps of the tests of a kind, and LibraryBodies, the bodies of the new kinds
  - A test that fails while the order of a list has no entry in LibraryLists
  - Twenty operations in the contract copy, with their generated functions, models and mocks
affects: [05-15, 05-16, 05-18, 05-19, 05-22, library, resume-editor]

# tokens: chars/4 over the diff of the four commits without the contract copy and the generated client,
# which the tools wrote (with them it is 103336)
actuals:
  tokens: 40466
  tasks: 3
  commits: 4
plan_head_before: 17496fef21a4231924bbc331171289d5c61ae9a2
plan_head_after: 3867129dff3c58046cafe92aa4439a5f5be2d5b7

tech-stack:
  added: []
  patterns:
    - The tests of a kind are tables of values; SectionProofs adds and edits with each of them and reads the library
    - A body is the values of an item plus what the add or the edit sends beside them

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/{Summary,Education,SpokenLanguage,Project,Certification}Endpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/{Summary,Education,SpokenLanguage,Project,Certification}Tests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/SectionProofs.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LibraryBodies.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/{LibraryLists,LibraryOrderTests,LibrarySecretLogTests}.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/{RouteSamples,WrongUserTests}.cs
    - src/backend/docs/user-data.md
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/**
    - src/frontend/user-app/src/api/generated-mocks.test.ts

key-decisions:
  - "The level Unknown is refused as every other word that is no level: 400 without a code. Only a missing or null level gets the field error"
  - "The tests of the five kinds share their steps in one helper, so each class holds only the values of its kind"

patterns-established:
  - "A new kind: its endpoint class, one line in MapChanges, one entry in LibraryLists, one RowsOfAList, two deletions, one StepsOfAList, one table of kept and one of wrong values"

# The plan's requirements, copied. They are shared with later plans of the phase and are not finished by this one.
requirements-completed: [LIB-05, LIB-07, LIB-08, LIB-09, LIB-10]

coverage:
  - id: D1
    description: "Each of the five kinds keeps its values by an add and by an edit, and tells every refused value at its field"
    requirement: LIB-05
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/{Summary,Education,SpokenLanguage,Project,Certification}Tests.cs"
        status: pass
    human_judgment: false
  - id: D2
    description: "Another user gets the common 404 for every id of every route, and nothing changes"
    verification:
      - kind: integration
        ref: "IntegrationTests/Protection/WrongUserTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "Each change is recorded with its action and counted by the limit"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/ChangeLogRouteTests.cs, IntegrationTests/Protection/LibraryChangeLimitTests.cs"
        status: pass
    human_judgment: false
  - id: D4
    description: "No text of the five kinds stands in a log entry of any level, also when a save fails"
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/LibrarySecretLogTests.cs"
        status: pass
    human_judgment: false
  - id: D5
    description: "The greatest item of each kind is accepted and read again whole"
    verification:
      - kind: integration
        ref: "AddAndEdit_TheGreatestProject_FitsIntoTheBodyLimitAndIsKeptWhole and its siblings in the five classes"
        status: pass
    human_judgment: false
  - id: D6
    description: "The app has typed functions and mocks for the twenty operations"
    verification:
      - kind: integration
        ref: "IntegrationTests/OpenApi/ApiContractTests.cs, src/api/generated-mocks.test.ts"
        status: pass
    human_judgment: false

duration: 21min
completed: 2027-01-02
---

# Phase 05 Plan 14: The routes of the five flat kinds Summary

**Twenty routes add, edit, delete and order summaries, education entries, spoken languages, projects and certifications. They stand in every walk over the library routes and in the generated client of the app.**

## Accomplishments

- Five classes of four typed handlers each, on `KindRoutes`, in the group with the session, the header check, the limit
  and `no-store`.
- A new test, `LibraryOrderTests.EveryOrderRoute_OfTheHost_HasAnEntryInTheTable`, fails for a list without an entry in
  `LibraryLists`, and for an entry without a route. `user-data.md` no longer says that nothing notices this.
- The greatest item of each of the five kinds is sent by an add and by an edit, and read again whole. The greatest
  project is over 16,384 and under 24,576 bytes, and its test says so.
- The contract copy and the client hold the twenty operations of the plan's table.

## Task Commits

1. **The test of the missing entry, decided in the notes of the run** - `5ac48bf` (test)
2. **Task 1: a spoken language over HTTP** - `5f613b9` (feat)
3. **Task 2: summaries, education, projects and certifications** - `c51a481` (feat)
4. **Task 3: the contract, the client and the documents** - `3867129` (feat)

## What was seen failing first

| Test | State | Message |
|------|-------|---------|
| `SpokenLanguageTests`, 19 cases | No route | `added.IsNoStore should be True but was False` in the cases that were read one by one: the address was unknown |
| The four other classes, 57 cases | No route | All 57 failed; their messages were not read one by one |
| `LibraryOrderTests.EveryOrderRoute_…` | Entry without a route, then route without an entry | "Every list whose order a user can change has one entry in LibraryLists.", with the address |
| `WrongUserTests.EveryRouteWithASession_…` | Route without a row | "Each route named here needs a session and has no row.", with the four, later sixteen routes |
| `WrongUserTests.EveryIdOfEveryRoute_…`, 5 cases | Row without a deletion | "Each name here is an item that a row of RouteSamples names. Add the address …" |
| `ChangeLogRouteTests.EveryChangingLibraryRoute_…` | Route without a row | "Each route named here changes the library, and its row in RouteSamples names no action." |
| `LibrarySecretLogTests`, both flows | Route without steps | "Every route that changes the library has its steps in this flow." |
| `LibraryChangeLimitTests.EveryChangingLibraryRoute_…` | The languages mapped outside the group with the limit, taken back afterwards | `should be TooManyRequests but was OK` |

The limit test does not notice a route without a row: it calls the rows of `RouteSamples`, and `WrongUserTests` and
`ChangeLogRouteTests` report the missing row. So it was seen failing on a route without the limit.

The red runs were read by hand. No record of them was written for the evidence tool, because the run did not ask for it.

## Checks

| Check | Result |
|-------|--------|
| The five new classes, the walks, `CreationMomentTests`, `RequestHeaderTests` | 285 passed |
| `ApiContractTests`, `ProblemDocumentTests`, `LibraryContractTests`, `UnpublishedRouteTests` | 43 passed |
| `ArchitectureTests`, after the last edit | 36 passed |
| Build of the solution | 0 warnings, 0 errors |
| Type check of the app | Passed |
| Component suite, port 63426 | 2838 passed in 116 files |
| `generated-mocks.test.ts` | 2 passed |
| Duplication, Prettier on `src/api` and `contract`, ESLint on the changed test, file names, backend calls | Passed, 0 clones |
| A second run of both generators | No change, the same SHA-256 over all generated files |
| The started host | Stopped by its own process id, and its port is free |

## Deviations from Plan

**1. [The code of plan 03 wins over the plan's text] The level `Unknown` has no field error.** The plan says that a
missing level and `Unknown` both answer `Invalid` at `level`. The JSON contract refuses the word `Unknown` before any
rule runs, as it does for the type of a contact, so the answer is 400 without a code. A missing or `null` level answers
`Invalid` at `level`. Both are tested.

**2. [Rule 2] The greatest summary, language and certification are tested too.** The plan asked for the project and the
education entry only.

**3. One more helper file, `Library/SectionProofs.cs`.** The five classes would have repeated the same steps.

**4. A fourth commit** for the test of the missing entry, which the notes of the run asked for.

`LibraryResponses.cs` and `LibraryCalls.cs` are in the plan's list and needed no change.

**Files outside the plan's list:** `src/backend/docs/user-data.md` and `LibraryOrderTests.cs` (both asked for by the
notes), and `SectionProofs.cs`.

## Issues Encountered

None that is open.

## For the plans that follow

**Plan 15:**

- `LibraryBodies.Add(libraryId, values)` and `Edit(version, values)` take the values of a kind. Add one method per new
  kind. A child's add sends its values alone.
- `SectionProofs` works for a root list as it is. For a child list its add sends `libraryId` too, which the JSON contract
  skips as a member it does not know (`UnmappedMemberHandling` in `JsonContract`). It expects two stored items in the list, which the filler has for skills and custom items.
- A skill group and a custom section also answer `skills` and `items`, an empty list for a new one and the stored ones
  for the first. `ShouldKeepAsync` compares all members, so it needs to know that member.
- `LibrarySecretLogTests.StepsOfAList` makes the add and the edit of a root list: the first values are stored, the
  second ones are refused for the library or the version, the others for themselves.
- The further-sections table in the README of the contract now holds only skill groups, skills, custom sections and
  custom items.

**Plans 16, 18 and 19:** the functions are `addSummary`, `editSummary`, `deleteSummary`, `orderSummaries`, and so on as
in the plan's table; the orders are `orderEducation`, `orderSpokenLanguages`, `orderProjects` and
`orderCertifications`. An edit sends every value: one that is left out is removed. An empty list of runs is no text for
a project and an education entry, and `Required` on `runs` for a summary.

**Plan 22:** the `Library/` row of the README of the integration tests now names `LibraryContractTests`,
`CreationMomentTests` and `LibraryLists`. It does not name `FlatKindUseCaseTests` and `GroupedKindUseCaseTests` yet.

## For the owner

Nothing.

## Known Stubs

None.

## Self-Check: PASSED

The created files exist, the four commits are on this branch, `LibraryLists` has nine entries, the document names the
twenty operations, and no started program is left.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
