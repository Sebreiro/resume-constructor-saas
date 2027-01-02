---
phase: 06-resume-selection
plan: 08
subsystem: api
tags: [contract, dto, routes, json, resumes]

requires:
  - phase: 05-library-sections
    provides: The form of the contract types, `JsonContract` and the way a request holds an enum that may be missing
provides:
  - Twelve contract types in `API.Abstractions/Resumes/`
  - Five route constants in `ApiRoutes` for the eight routes of the resumes
  - "`ResumeContractTests`: the members, the required members, the enum names and the addresses as written lists"
affects: [06-10, 06-16, 06-19, 06-21, 06-25, 06-27]

actuals:
  tokens: 9020
  tasks: 2
  commits: 2
plan_head_before: a87b14317cd220ce5bd06dcbb90b025814a1dc65
plan_head_after: b3c50e442e8c3e4b38deff0c46bf8f61e7ff9e93

tech-stack:
  added: []
  patterns:
    - The required members of a request are compared through its JSON schema, which also proves that the schema can be made

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Resumes/ (twelve types)
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Resumes/ResumeContractTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md

key-decisions:
  - "The position of a section row may be missing, as the one of an item row, because the stored column may be empty"
  - "A missing name gets a field error; missing isShown, itemIds, sections, version or libraryId get a 400 without a code"
  - "The list of resumes stands in the member resumes"

patterns-established:
  - "A request member that is one of two choices is nullable with the default null; the use case checks that exactly one is there"

requirements-completed: [RES-01, RES-02, RES-11, RES-12]

coverage:
  - id: D1
    description: "A stored resume is written with its item rows and section rows, an empty value is left out, and shown, left out and only placed can be told apart"
    requirement: "RES-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeContractTests.cs#ResumeAnswer_ItemRowsOfEachForm_AreToldApart"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeContractTests.cs#ResumeAnswer_EveryValueSet_HasExactlyTheMembersOfTheContract"
        status: pass
    human_judgment: false
  - id: D2
    description: "The list of resumes carries the id of the library and of each resume the id, the name, the version and the moment of creation"
    requirement: "RES-11"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeContractTests.cs#ResumesAnswer_EveryValueSet_HasExactlyTheMembersOfTheContract"
        status: pass
    human_judgment: false
  - id: D3
    description: "The five requests are read, and a place in the order of the sections names a fixed section by its name or an own section by its id"
    requirement: "RES-02"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeContractTests.cs#OrderSectionsRequest_EachFormOfAPlace_IsRead"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeContractTests.cs#ResumeRequests_EachType_HasExactlyTheMembersOfTheContract"
        status: pass
    human_judgment: false
  - id: D4
    description: "The eight routes have their five addresses, and the README names the operations and the types"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Resumes/ResumeContractTests.cs#ResumeAddresses_AllConstants_AreTheOnesOfTheContract"
        status: pass
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release"
        status: pass
    human_judgment: false

duration: 8min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 08: Contract Types and Addresses of the Resumes Summary

**Twelve contract types for a stored resume, the list of resumes and the five requests, with five route constants and a test that compares every member, required member and enum name with a written list**

## Performance

- **Duration:** about 8 min
- **Started:** 2027-01-02T10:51:00Z
- **Completed:** 2027-01-02T10:58:11Z
- **Tasks:** 2
- **Files:** 15 (13 created, 2 changed)

## Accomplishments

- An answer about a resume holds what is stored: its own values, the item rows and the section rows. A member that is
  added later fails a test.
- Each request holds what the plan names and nothing that sets an owner, a time, a position or a revision.
- The README of the contract project has the table of the eight routes and says what an answer never holds.

## The contract, for the later plans

A star marks a member that must be in the body of a request, or that is always in an answer.

| Type | Members |
|------|---------|
| `ResumesResponseDto` | `libraryId`\*, `resumes`\* |
| `ResumeListItemResponseDto` | `id`\*, `name`\*, `version`\*, `createdAt`\* |
| `ResumeResponseDto` | `id`\*, `name`\*, `version`\*, `createdAt`\*, `revision`\*, `items`\*, `sections`\* |
| `ResumeItemResponseDto` | `itemId`\*, `isShown`, `position` |
| `ResumeSectionResponseDto` | `section`\*, `position` |
| `CreateResumeRequestDto` | `libraryId`\*, `name` |
| `RenameResumeRequestDto` | `version`\*, `name` |
| `ShowItemsRequestDto` | `isShown`\*, `itemIds`\* |
| `OrderResumeItemsRequestDto` | `itemIds`\* |
| `OrderSectionsRequestDto` | `sections`\* |
| `SectionPlaceRequestDto` | `section`, `itemId` |

`FixedSection`: `Unknown` = 0, `Summaries` = 1, `WorkExperience` = 2, `Education` = 3, `Skills` = 4, `Languages` = 5,
`Projects` = 6, `Certifications` = 7.

## Task Commits

1. **Task 1: a stored resume is written as the JSON the app reads** - `2393157f` (feat)
2. **Task 2: the five requests, the addresses and the README** - `b3c50e44` (feat)

## Checks

| Check | Result |
|-------|--------|
| Build of the solution in Release | 0 warnings, 0 errors |
| `ResumeContractTests` after task 1 | 4 passed |
| `ResumeContractTests` and `ApiContractTests` after task 2 | 26 passed; `ApiContractTests` is unchanged |
| The ArchitectureTests project, after the last edit | 36 passed |
| A member `Title` added to `ResumeResponseDto` for a moment | the test of the members failed, as it should; taken back |
| The README names the eight operations and the twelve types | yes, each was searched for |

## Decisions Made

- The `position` of a section row may be missing. The plan lists `section` and `position` without a word on it. The
  stored column may be empty and a later phase empties it, so the contract does not have to change then. In this phase
  every row that is written has one.
- `name` may be missing in both requests, so a body without it gets a field error, as every name of the library does.
  The other members of the requests are required, as `ids` of `OrderRequestDto` is.
- The resumes of the list stand in the member `resumes`, which the plan does not name.

## Deviations from Plan

None - plan executed exactly as written. Beside the tests the plan names, `ResumeContractTests` also pins the required
members of each request, that a word which is no section is refused, and the five addresses.

## Issues Encountered

None.

## Notes for later plans

- Plan 10: a place with neither member or with both is read and reaches the use case. A word that is no section, another
  casing, a number and `Unknown` are refused by the JSON contract with a 400 without a code, so they never do.
- Plan 19: the id in the addresses is `resumeId`, for `RouteSamples`.
- Plan 19: the comments and the README say that the list has the newest resume first, as plan 01 orders it.
- The README of the integration tests has no row for the folder `Resumes/` yet; it is not among the files of this plan.
  Plans 15, 16, 25 and 27 list it.

## For the owner

Nothing.

## Next Phase Readiness

Plan 19 can map the routes onto these types. No address is served until then, and `contract/api.json` is unchanged.

## Self-Check: PASSED

The twelve types, the test file and both commits are there.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
