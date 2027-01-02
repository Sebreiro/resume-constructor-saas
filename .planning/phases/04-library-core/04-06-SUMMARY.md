---
phase: 04-library-core
plan: 06
subsystem: api
tags: [dotnet, ef-core, analyzers, openapi, react, isolation]
status: complete

# Dependency graph
requires:
  - phase: 04-library-core
    provides: "plan 01: the Domain project; plan 02: the shared form parts that the account texts are bound to"
provides:
  - "ProblemCode 13 to 18: NotFound (404), ItemChanged, OrderChanged, LastRole, ListFull and LibraryFull (409), in the contract copy, the generated client and the two typed maps of the app"
  - "Six EF Core entries in BannedSymbols.Layers.txt: both forms of IgnoreQueryFilters and the four bulk writes"
  - "LayerBanTests, the proof of the entries, and BannedEntries, the shared reader of a banned list"
  - "Backend record 0008: user data belongs to one account"
affects: [04-09, 04-13, 04-14, 04-15, 04-16, library routes, library pages, row-level security]

# Actuals - chars/4 over the realized diff (56,491 characters of git diff base..HEAD)
actuals:
  tokens: 14123
  tasks: 3
  commits: 4
plan_head_before: 9e47b3bef6e6aae55ab8b4effbdaa76d3edf31a7
plan_head_after: 02d4bc9c2d09fd841a06d57458e2155b7e04edd7

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A ban on an EF Core method has an entry in a list and a test that proves the entry names a method and that no overload is left out"
    - "An exempted bulk write names the one table it writes and says that it holds no data of a library"

key-files:
  created:
    - src/backend/docs/decisions/0008-user-data-belongs-to-one-account.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/LayerBanTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/BannedEntries.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Problems/ProblemCode.cs
    - src/backend/resume-constructor-core/build/BannedSymbols.Layers.txt
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Outbox/OutboxStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountMailQueue.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountRestartStore.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/features/account/form-texts.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.ts

key-decisions:
  - "The six entries sit in the list of the layers, as planned; that list does not apply to CompositionRoot, and the docs say so"
  - "BannedEntries also holds DocumentationId, because both ban classes compare ids"
  - "Record 0008 says in its Decision which parts exist today and which come with the library"

patterns-established:
  - "A ban with its proof: list entry, exemptions on the smallest member, a test over the real list"

# The plan's requirements, copied. They are shared with later plans of the phase and are not finished by this one.
requirements-completed: [ACCT-07, LIB-01, LIB-03, LIB-04]

coverage:
  - id: D1
    description: "The served document, its copy, the client and the two typed maps of the app know the six new problem codes"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ProblemDocumentTests, ApiContractTests and ProblemCodeTests (27 tests)"
        status: pass
      - kind: other
        ref: "pnpm run typecheck"
        status: pass
    human_judgment: false
  - id: D2
    description: "An account page that gets one of the new codes shows the common text with the trace id line"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/form-texts.test.ts#the page $page gives no text of its own for a code of the library: $code"
        status: pass
    human_judgment: false
  - id: D3
    description: "Lifting a query filter and a bulk write do not compile in the layers; the eight existing bulk writes carry a recorded exemption"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "LayerBanTests and RawSqlBanTests"
        status: pass
      - kind: other
        ref: "the Release build: exactly the eight known uses failed before the exemptions, and it is clean with them"
        status: pass
    human_judgment: false
  - id: D4
    description: "Record 0008 states how a row belongs to an account and what keeps one user's data from another"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.ArchitectureTests (35 tests): DecisionRecordTests, MarkdownLinkTests, AgentIndexTests"
        status: pass
    human_judgment: false
  - id: D5
    description: "CompositionRoot is outside the bans, which is narrower than the plan's words 'in every production project'"
    requirement: ACCT-07
    verification: []
    human_judgment: true
    rationale: "A scratch call of IgnoreQueryFilters compiled in CompositionRoot. Whether to close it with a change of Directory.Build.targets is a decision outside this plan's files."

# Metrics
duration: 17min
completed: 2027-01-01
---

# Phase 4 Plan 06: Bans on the ways around the isolation, and the library's problem codes Summary

**Lifting an EF Core query filter and writing in bulk no longer compile in the backend layers, with a test that proves the six entries; six library problem codes run from the enum through the contract copy to the app's typed maps; record 0008 states how user data belongs to one account.**

## Performance

- **Duration:** about 17 min
- **Completed:** 2027-01-01
- **Tasks:** 3
- **Files changed:** 25

## Accomplishments

- `ProblemCode` has the values 13 to 18. The contract copy was written from the served document, and the client and the mocks from the copy. The account pages have no text of their own for the new codes.
- `BannedSymbols.Layers.txt` has six EF Core entries. No existing entry of any list changed.
- The eight bulk writes of the e-mail queue and the account stores carry an exemption each. Each names its table. No query changed.
- `LayerBanTests` scans every EF Core assembly that DAL references. It finds exactly the six overloads.
- Record 0008, linked from the backend index, with the rules in the code style, the code architecture and the build policy document.

## Task Commits

1. **Task 1: the six problem codes** - `a2ad4ab` (feat)
2. **Task 2: the six bans and the eight suppressions** - `1655469` (test), `5d21871` (feat)
3. **Task 3: record 0008 and the rules** - `02d4bc9` (docs)

### RED and GREEN

- **Task 1:** the changed `ProblemDocumentTests` failed because the six names were missing, and passed with the enum values. The new test of `form-texts.test.ts` passed before the change too: the code is only a type at run time, so the type check is what guards the maps.
- **Task 2 RED:** both tests of `LayerBanTests` failed on their own assertions: 0 entries in place of 6, and six unlisted overloads. The evidence check answered `RED_EVIDENCE_OK`. The target ran and failed for the planned reason.
- **Task 2 GREEN:** the six entries and the eight exemptions; both tests pass.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution | 0 warnings, 0 errors |
| `ProblemDocumentTests`, `ApiContractTests`, `ProblemCodeTests` | 27 of 27 |
| `LayerBanTests`, `RawSqlBanTests`, `OutboxStoreTests`, `AccountRestartStoreTests` | 31 of 31 |
| ArchitectureTests, after the last edit | 35 of 35 |
| ESLint over `src/features/account` and `src/api` | 0 warnings |
| Second run of both generators | changes nothing |
| All component tests, once | 1775 of 1775 |
| Type check | pass |
| Duplication | 0 clones |
| Scratch calls in DAL (removed) | `RS0030` for both forms of `IgnoreQueryFilters`, `ExecuteDelete` and `ExecuteUpdate` |

Acceptance: 6 EF Core entries in the layer list, 5 exemptions in `OutboxStore.cs`, `BannedSymbols.txt` unchanged, and the host started for the contract was stopped.

## Decisions Made

- The word "last" in two texts about the codes of the ways to sign in was corrected, because those codes are no longer the last ones.
- The link from the build policy document to record 0008 came with Task 3, so each commit passes the link test.

## Deviations from Plan

### Not met in full

**1. The bans do not reach CompositionRoot**
- **Found during:** Task 2
- **Issue:** the plan says "in every production project". The list of the layers never applied to CompositionRoot, which sees EF Core through DAL. A scratch call of `IgnoreQueryFilters` compiled there.
- **Effect today:** small. CompositionRoot holds no query, and `ResumeDbContext` is internal to DAL, so it cannot name the context.
- **Done:** record 0008, the code architecture, the code style and the build policy document state the limit, and the review checklist has it.
- **Not done:** the fix needs `Directory.Build.targets`, which is not among this plan's files. A list of its own for the six entries, attached to every project that is not a test project, would close it; `LayerBanTests` would then read that list.

**Total deviations:** 1, reported and not fixed. No auto-fix was needed.

## Issues Encountered

- The shared browser port was taken by other runs; the component suite ran on the sixteenth try.
- The first command of Task 1 hung on a `cat` without input. Only that process was ended.

## Known Stubs

None. The six codes are sent by no route yet: the routes of plans 13 to 16 send them.

## For the owner

Nothing to do.

## Next Phase Readiness

- Plan 09 can make the owned tables. A bulk write or a lifted filter on them does not compile in DAL.
- A route answers a missing, deleted or foreign item with `ProblemCode.NotFound` and `404`.
- The library feature needs its own texts for the six codes in its `problemText`; without one the common text shows.
- Record 0008 describes the tables, the filter, the check on save and the model test as coming with the library. The plans that build them check that it still holds.

---
*Phase: 04-library-core*
*Completed: 2027-01-01*

## Self-Check: PASSED

The created files exist and the four task commits are on this branch.
