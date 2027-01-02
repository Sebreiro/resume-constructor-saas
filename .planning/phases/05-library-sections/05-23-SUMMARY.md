---
phase: 05-library-sections
plan: 23
subsystem: api
tags: [dotnet, minimal-api, openapi, library, integration-tests]
status: complete

# Dependency graph
requires:
  - phase: 04-library-core
    provides: "the sixteen routes of contacts, jobs, roles and bullets, and the walks over the mapped routes"
  - phase: 05-library-sections
    provides: "plan 01, which changed the README of the API before this plan"
provides:
  - "KindRoutes: the four routes of a kind from one declaration, with their 400, 404 and 409"
  - "LibraryLists: one entry per list, over which the six proofs of an order run"
  - "RouteSamples.RowsOfAList: the four rows of a list from one call"
affects: [05-14, 05-15, library routes, route walks]

# Actuals - chars/4 over the realized diff of the three task commits
actuals:
  tokens: 13129
  tasks: 3
  commits: 3
plan_head_before: 543d2091208f01c8f4ae4999b7265866df62a8d8
plan_head_after: 6ce90f1317809d663a66ec6472129d132602eaf1

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A declaration of many parts of one type is a record with required named members, so two parts cannot be swapped by their place"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/KindRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryLists.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/ContactEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/JobEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/RoleEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Library/BulletEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RouteSamples.cs

key-decisions:
  - "Assumption A3 holds: a handler kept as a Delegate gives the same published document, so KindRoutes maps the routes itself"
  - "An entry of LibraryLists names the address of the list, the address of its items and its path in the answer apart, and its name is only the name of the test case"

patterns-established:
  - "A new kind: one KindRoutes in its Map, one line in MapChanges, one entry in LibraryLists, one RowsOfAList in RouteSamples"

# The plan's requirements, copied. They are shared with later plans of the phase and are not finished by this one.
requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "The sixteen routes of the four kinds answer and are described as before, each kind by one declaration"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: integration
        ref: "dotnet test --filter-class *ProblemDocumentTests *UnpublishedRouteTests *ContactTests *JobTests *RoleTests *BulletTests *WrongUserTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "The six proofs of an order run for every entry of one table of lists"
    requirement: LIB-11
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs (24 cases, six for each of four lists)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The walks over the limit, the change log and the other user call the same rows, which one factory makes per list"
    verification:
      - kind: integration
        ref: "dotnet test --filter-class *WrongUserTests *ChangeLogRouteTests *LibraryChangeLimitTests"
        status: pass
    human_judgment: false

# Metrics
duration: 9min
completed: 2027-01-02
---

# Phase 05 Plan 23: One declaration for the routes of a kind Summary

**`KindRoutes` maps the four routes of a library kind from one declaration, and one table of lists and one factory of rows feed the order tests and the three walks, with the published document unchanged byte for byte**

## Performance

- **Duration:** 9 min
- **Started:** 2027-01-02T00:34:32Z
- **Completed:** 2027-01-02T00:43:34Z
- **Tasks:** 3
- **Files:** 2 created, 7 modified

## Accomplishments

- Contacts, jobs, roles and bullets declare their routes with `KindRoutes`. It alone declares 400, 404 and 409 for a
  kind. The session, the limit, 401, 429, 500 and `no-store` still come from the groups of `LibraryEndpoints`.
- `LibraryOrderTests` has no list of its own and no switch: its six theories run for every entry of `LibraryLists`.
- The sixteen rows of `RouteSamples` come from four calls of `RowsOfAList`.

## Task Commits

1. **Task 1: the four routes of a contact come from one declaration** - `d2b2531` (refactor)
2. **Task 2: the other three kinds on the same declaration** - `32087e9` (refactor)
3. **Task 3: one table of lists and one factory of rows** - `6ce90f1` (test)

## Checks

| Check | Result |
|-------|--------|
| Classes of task 1 | 122 passed, before and after the change |
| Classes of task 2 | 170 passed |
| The four walks at the start of the plan | 106 cases, all passed |
| The four walks after task 3 | 106 cases, all passed; the two lists of case names are equal, the names of the ids included |
| Cases per class, now | `LibraryOrderTests` 24, `WrongUserTests` 42, `ChangeLogRouteTests` 19, `LibraryChangeLimitTests` 21 |
| `ArchitectureTests`, after the last edit of code | 36 passed |
| Build | 0 warnings, 0 errors |
| `ProducesProblem` in the four classes, `InlineData` in `LibraryOrderTests` | no match |
| `contract/api.json` | no change, the same SHA-256 before and after |

The guards were seen failing once, on a change that was taken back:

- Without the rows of the bullets, `WrongUserTests.EveryRouteWithASession_OfTheHost_HasARowInTheTable` and
  `ChangeLogRouteTests.EveryChangingLibraryRoute_OfTheHost_IsARowWithAnAction` failed. The first named the four
  routes of the bullets.
- Without the 409 of `KindRoutes`, `ApiContractTests.OpenApiDocument_CommittedCopy_EqualsTheServedDocument` failed.

No expectation of `LibraryOrderTests` changed. Its helpers now read the table, and one helper adds an item for both
places that did so.

## Decisions Made

- The eleven parts of `KindRoutes` are required named members and not arguments of a constructor.
- An entry of `LibraryLists` has one member more than the plan lists: the address under which one item is deleted. The
  test built it from the name of the list before, which fails for `/custom-items`.
- The ids of another list are ids of the filled library. A kind without an item under a second parent names the address
  of that empty list in `EmptyListOfTheSameKindOf`, and the test adds one there, as it did for the bullets.

## Deviations from Plan

None - plan executed exactly as written. No file outside the plan's list was changed.

## Issues Encountered

None.

## For the plans that follow

**A new kind (plans 14 and 15):**

- `Map` of its class makes a `KindRoutes` and calls `routes.Map(app: app)`, as `ContactEndpoints` does. The class needs
  no `using Microsoft.AspNetCore.Builder`.
- `RouteSamples`: one `.. RowsOfAList(...)`. `parentId` is `null` for a list of the library itself, whose add then
  names `LibraryId`. A list under a parent gives the name of the parent's id. The names of the ids and their values in
  `IdsOf` come first.
- `LibraryLists`: one `Entry`. `PathInAnswer` holds the JSON names, such as `["skillGroups", "skills"]` or
  `["customSections", "items"]`. `AddressOfItems` is the address without the id, such as `/api/library/custom-items`.
  Skills and custom items set `EmptyListOfTheSameKindOf` when `LibraryFiller` puts nothing under the second parent.
- `_deletions` of `WrongUserTests` is a list of its own and still needs its entries.

**Plan 14 expects each of six walks to fail before its entry is written.** `LibraryOrderTests` do not: a list without an
entry is simply not run, as before this plan. `user-data.md` says so too. Plan 14 either writes this down, or adds a
test that every mapped address of an order has an entry and then changes that sentence of `user-data.md`.

**Documents that do not name the new helpers yet:** `testing.md` (plan 15 does it), the row `Library/` of the README of
the integration tests (`LibraryLists`), and the sections "A new route" and the steps of a new kind in `user-data.md`.

## For the owner

Nothing.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Plans 14 and 15 can add their routes with one declaration, one entry and one call per list.

## Self-Check: PASSED

Both created files exist, the three commits are on this branch, and every acceptance criterion was run again after the
last edit.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
