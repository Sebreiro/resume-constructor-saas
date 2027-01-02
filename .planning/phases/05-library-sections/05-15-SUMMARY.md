---
phase: 05-library-sections
plan: 15
subsystem: api
tags: [dotnet, minimal-api, openapi, contract, library, integration-tests, msw]
status: complete

requires:
  - phase: 05-library-sections
    provides: The ports and the responses of skill groups, skills, custom sections and custom items (plan 13)
  - phase: 05-library-sections
    provides: SectionProofs, LibraryBodies and the walks with the five flat kinds (plan 14)
provides:
  - The sixteen routes of skill groups, skills, custom sections and custom items
  - GroupProofs, the shared proofs of a list whose items hold a list that may be empty
  - SectionProofs compares the list an item holds
  - Sixteen operations in the contract copy, with their generated functions, models and mocks
affects: [05-17, 05-20, 05-21, 05-22, library, resume-editor]

# tokens: chars/4 over the diff of the four commits without the contract copy and the generated client,
# which the tools wrote (with them it is 85582)
actuals:
  tokens: 35759
  tasks: 3
  commits: 4
plan_head_before: 216d97ed2d2acabd5d55d9c359f42450a3fb4153
plan_head_after: 9e510134d0a2e1ad56e67652267fc8334112ad3e

tech-stack:
  added: []
  patterns:
    - A child is added and ordered under its parent and edited and deleted under its own id
    - The proofs of a parent and its children are one helper, which a test class calls with a description of its two lists

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/{SkillGroup,Skill,CustomSection,CustomItem}Endpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/{SkillTests,CustomSectionTests,GroupProofs}.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/LibraryEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/{LibraryLists,LibrarySecretLogTests,SectionProofs}.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/{LibraryCalls,LibraryBodies}.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/{RouteSamples,WrongUserTests}.cs
    - src/backend/docs/testing.md
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/**
    - src/frontend/user-app/src/api/generated-mocks.test.ts

key-decisions:
  - "Two equal names or titles are no conflict at any of the four kinds: there is no new problem code"
  - "SectionProofs compares the children of a parent with the exact stored ones, and does not skip the member"

patterns-established:
  - "A kind under a parent: one RowsOfAList with the parent's id, two deletions under the kind's own address, one StepsOfAnInnerList, one entry in LibraryLists with the empty second parent"

# The plan's requirements, copied. They also need the pages of later plans, so this plan does not tick them.
requirements-completed: [LIB-06, LIB-11]

coverage:
  - id: D1
    description: "A user makes a group, adds, renames, orders and deletes its skills, and deletes the group with all of them"
    requirement: LIB-06
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/SkillTests.cs, IntegrationTests/Library/LibraryOrderTests.cs"
        status: pass
    human_judgment: false
  - id: D2
    description: "A user makes a section with an own title and keeps dated items in it; equal items stay apart, an emptied section stays, a new item stands last"
    requirement: LIB-11
    verification:
      - kind: integration
        ref: "IntegrationTests/Library/CustomSectionTests.cs, IntegrationTests/Library/LibraryOrderTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "A parent of another user, of another kind, deleted or unknown gets one and the same answer, and no edit moves an item"
    verification:
      - kind: integration
        ref: "GroupProofs.ShouldRefuseEveryOtherParentAsync and ShouldStayInTheGroupAsync, called by both classes; IntegrationTests/Protection/WrongUserTests.cs"
        status: pass
    human_judgment: false
  - id: D4
    description: "Each change is recorded with its action, counted by the limit and written to no log"
    verification:
      - kind: integration
        ref: "ChangeLogRouteTests, LibraryChangeLimitTests, LibrarySecretLogTests"
        status: pass
    human_judgment: false
  - id: D5
    description: "The greatest custom item is accepted and read again whole"
    verification:
      - kind: integration
        ref: "CustomSectionTests.AddAndEdit_TheGreatestItem_FitsIntoTheBodyLimitAndIsKeptWhole"
        status: pass
    human_judgment: false
  - id: D6
    description: "The app has typed functions and mocks for the sixteen operations"
    verification:
      - kind: integration
        ref: "IntegrationTests/OpenApi/ApiContractTests.cs, src/api/generated-mocks.test.ts"
        status: pass
    human_judgment: false

duration: 31min
completed: 2027-01-02
---

# Phase 05 Plan 15: The routes of skills and own sections Summary

**Sixteen routes add, edit, delete and order skill groups with their skills and custom sections with their dated items. With them the contract of the library is complete: 54 operations, 36 of them new in this phase.**

## Accomplishments

- Four classes of four typed handlers each, on `KindRoutes`, in the group with the session, the header check, the limit
  and `no-store`. No new problem code.
- `SectionProofs.ShouldKeepAsync` compares the children of a group and of a section: none for a new one, the two stored
  ones for an edited one.
- `GroupProofs` prove for both pairs that equal items stay two, that an emptied parent stays, that a deleted parent
  takes its children along as one change, that every wrong parent answers alike, and that an edit cannot move a child.
- `LibraryLists` has 13 entries, so each theory of `LibraryOrderTests` and `CreationMomentTests` runs for 13 lists.
- The numbers were counted in `contract/api.json`: 54 operations under `/api/library`, and 18 on `main`, so 36 are new.

## Task Commits

1. **Task 1: skills in named groups over HTTP** - `d7add6c` (feat)
2. **Task 2: own sections with dated items over HTTP** - `8122f37` (feat)
3. **Task 3: the contract, the client and the documents** - `d20d687` (feat)
4. **Two paragraphs of a document wrapped to the line length** - `9e51013` (docs)

## What was seen failing first

| Test | State | Result |
|------|-------|--------|
| `SkillTests` and the order cases of its two lists | No route | 32 failed: 19 and 12 cases, and the entry without a route |
| `CustomSectionTests` and the order cases of its two lists | No route | 38 failed: 25 and 12 cases, and the entry without a route |
| `LibraryOrderTests.EveryOrderRoute_…` | Routes without an entry in `LibraryLists` | Failed for both pairs |
| `WrongUserTests.EveryRouteWithASession_…`, `ChangeLogRouteTests.EveryChangingLibraryRoute_…` | Routes without a row | Failed twice, each time with the eight new routes by name |
| `LibrarySecretLogTests`, both flows | Routes without steps | Failed for both pairs |
| `WrongUserTests.EveryIdOfEveryRoute_…` | Rows without a deletion | 12 cases failed for each pair |
| `LibraryChangeLimitTests.EveryChangingLibraryRoute_…` | Fault on purpose: the routes of skills, later those of custom items, outside the group with the limit | `TooManyRequests` expected, `OK` received |
| `WrongUserTests.EveryLibraryRoute_…_NeedsASession` and `EveryApiRoute_…` | Fault on purpose: all four classes outside the group with the session | Failed with all sixteen routes by name |
| `RequestHeaderTests.EveryMappedRoute_…` | Fault on purpose: the header check skips `/api/library/custom-items` | Failed with a custom item route. It walks the mapped routes, so it needs no entry |
| `SkillTests`, three cases of a group | Fault on purpose: a group is answered without its skills | Failed, so the children really are compared |
| `generated-mocks.test.ts` | Eight new factories without a schema | Both tests failed |

Every fault was taken back, and the runs below are on the restored code. The tests read `no-store` on the answers of the
new routes. No fault of its own was made for that header.

The red runs were read by hand. No record of them was written for the evidence tool, because the run did not ask for it.

## Checks

| Check | Result |
|-------|--------|
| `SkillTests`, `CustomSectionTests`, the walks, `CreationMomentTests`, `RequestHeaderTests` | 323 passed |
| The same with the five flat classes of plan 14, which share `SectionProofs` | 399 passed |
| `ApiContractTests`, `ProblemDocumentTests`, `LibraryContractTests`, `UnpublishedRouteTests`, `DocumentTextTests` | 45 passed |
| `ArchitectureTests`, after the last edit | 36 passed |
| Build of the solution | 0 warnings, 0 errors, and no line with "error" |
| Type check of the app | Passed |
| Component suite, port 63426 | 2955 passed in 121 files |
| Duplication, Prettier on `src/api` and `contract`, ESLint on the changed test | Passed, 0 clones |
| A second run of both generators | No change, the same SHA-256 over all generated files |
| The started host | Stopped by its own process id, and its port is free |

## Deviations from Plan

**1. One more helper file, `Library/GroupProofs.cs`.** Skills and custom items need the same five proofs of a parent and
its children, and the two test classes would have repeated them.

**2. `Library/SectionProofs.cs` changed,** as the dispatch of this plan asked. A child's add now sends its values alone,
and the inner list of a parent is compared.

**3. [Rule 2] The body that cannot be read in the log test now breaks `name` too.** Before, a skill body with a broken
`title` would have been refused for its missing name and not for its form.

**4. A fourth commit** wraps two paragraphs that the third one had left longer than the other lines.

**Files outside the plan's list:** `GroupProofs.cs` and `SectionProofs.cs`.

## Issues Encountered

None that is open.

## For the plans that follow

**The pages of skills and own sections:**

- The functions are `addSkillGroup`, `editSkillGroup`, `deleteSkillGroup`, `orderSkillGroups`, and the same four for
  `Skill`, `CustomSection` and `CustomItem`. The orders are `orderSkills`, `orderCustomSections` and `orderCustomItems`.
- The add of a group and of a section sends `libraryId`. The add of a skill and of an item sends its values alone,
  under the id of the parent.
- The add and the edit of a parent answer with its children, so the answer can replace the whole parent in the cache.
- A parent can lose its last child. Only the last role of a job is refused with `LastRole`.
- Two equal names or titles are accepted everywhere. A page that wants to warn about them does so by itself.
- An edit of an item sends every value: one that is left out is removed. An empty list of runs is no text.

**Plan 22:** the `Library/` row of the README of the integration tests names `SkillTests`, `CustomSectionTests` and
`GroupProofs` now. It still does not name `FlatKindUseCaseTests` and `GroupedKindUseCaseTests`.

## For the owner

Nothing.

## Known Stubs

None.

## Self-Check: PASSED

The created files exist, the four commits are on this branch, `LibraryLists` has 13 entries, the document names the
sixteen operations, and no started program is left.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
