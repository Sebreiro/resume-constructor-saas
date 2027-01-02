---
phase: 05-library-sections
plan: 03
subsystem: api
tags: [dotnet, contract, openapi, library]
status: complete

# Dependency graph
requires:
  - phase: 04-library-core
    provides: "the contract types of contacts, jobs, roles and bullets, whose form the new types follow"
provides:
  - "LanguageLevel with A1 1, A2 2, B1 3, B2 4, C1 5, C2 6, Native 7 and Unknown 0"
  - "The answer, the add and the edit type of Summary, Education, SpokenLanguage, Project, Certification, SkillGroup, Skill, CustomSection and CustomItem"
  - "27 address constants in ApiRoutes, each id with a name of its own"
  - "LibraryContractTests: the levels, how a level is read, the schema of every request, the members of a skill, the names of the ids"
affects: [05-06, 05-09, 05-13, 05-14, 05-15, 05-22, library routes, generated client]

# Actuals - chars/4 over the realized diff of the two task commits
actuals:
  tokens: 22785
  tasks: 2
  commits: 2
plan_head_before: cf4706c9b38a942ed256e6c3758d0df35b84f8c3
plan_head_after: 70b630fc8091fefa56cdbe9984bdeebfadd3cde4

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A required enum of a request is nullable with the default null, never with the default Unknown"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/LanguageLevel.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Library/ (27 types of the nine kinds)
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Library/LibraryContractTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md

key-decisions:
  - "The level of a request is `LanguageLevel? level = null`, not `LanguageLevel level = LanguageLevel.Unknown`: the contract never writes Unknown, so a default of it stops the making of the published document"
  - "The numbers and names of the levels, the members of a skill and the names of the ids are pinned by a test class of their own"

patterns-established:
  - "LibraryContractTests reads the contract by reflection, so a new level, skill type or address that no test names fails"

# The plan's requirements, copied. They are shared with later plans of the phase and are not finished by this one.
requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "The level of a spoken language is one of seven pinned names and numbers; a free word is refused"
    requirement: LIB-08
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryContractTests.cs#LanguageLevel_AllValues_AreThePinnedNumbersAndNames"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryContractTests.cs#SpokenLanguageBody_LevelThatIsNoStep_IsRefused"
        status: pass
    human_judgment: false
  - id: D2
    description: "No contract type of a skill or of its group has a level, a rating or a number of years"
    requirement: LIB-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryContractTests.cs#SkillTypes_AllMembers_HoldNoRating"
        status: pass
    human_judgment: false
  - id: D3
    description: "27 addresses, each id with the name of its kind"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Library/LibraryContractTests.cs#LibraryAddresses_EachId_HasTheNameOfItsKind"
        status: pass
    human_judgment: false
  - id: D4
    description: "An answer, an add and an edit type for each of the nine kinds, in the form of the contract rules; the published document is unchanged"
    verification:
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests/Types/ContractTypeTests.cs"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs"
        status: pass
    human_judgment: false

# Metrics
duration: 7 min
completed: 2027-01-02
---

# Phase 5 Plan 03: Contract types and addresses of the new kinds Summary

**The public names of nine new kinds of library items: 27 request and answer types, the enum of seven language levels
with pinned numbers, and 27 addresses, with a test class that pins what no route can show yet.**

## Performance

- **Duration:** 7 min
- **Started:** 2027-01-02T00:15:27Z
- **Completed:** 2027-01-02T00:22:11Z
- **Tasks:** 2
- **Files:** 31 (29 new, 2 changed)

## Accomplishments

- `LanguageLevel`, and for each of the nine kinds `<Kind>ResponseDto`, `Add<Kind>RequestDto` and
  `Edit<Kind>RequestDto`. Each property says its bound in its comment.
- An add of the seven kinds that stand directly in the library starts with `libraryId`, and its comment says that the id
  is only compared. An add of a skill or of a custom item has none. No edit has one.
- The answer of a skill group carries `skills`, the one of a custom section `items`. Both may be empty.
- 27 constants in `ApiRoutes`. No route is mapped, and the published contract file is unchanged.
- The project document lists the types, the enum and the addresses, and says that the operations come with the routes.

## Task Commits

1. **Task 1: The contract of the five flat kinds** - `d85a217` (feat)
2. **Task 2: The contract of groups, skills, custom sections and custom items, and the document** - `70b630f` (feat)

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| `LibraryContractTests` and `ApiContractTests` | 23 passed |
| ArchitectureTests after the last edit | 36 passed |
| Each `Add…` of the seven root kinds has `libraryId`, no `Edit…` has one | Passed |
| No address is used twice, 27 new constants | Passed |
| `level`, `rating`, `years` in the types of a skill | No match |

The new tests were seen failing first. With `Unknown` as the default of the level, two numbers of the levels swapped
and no addresses, five of nine cases failed, each for its own reason. Before the types and the addresses of task 2
existed, the two tests about them failed.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A level with the default `Unknown` would stop the published document**
- **Found during:** Task 1
- **Issue:** The plan asks for `LanguageLevel level = LanguageLevel.Unknown`. The schema of a request holds the default
  values of its parameters, and the converter of the contract never writes `Unknown`. The making of the schema ends with
  a `JsonException`. Nothing shows it before plan 14 maps the route. The plan also says that the type of a contact is read
  this way today. It is not: it has no default, and a body without it gets a `400` without a code.
- **Fix:** `LanguageLevel? level = null` in both requests. A missing level and a `null` are read and hold no level, so the
  rule of the domain can answer `Invalid` at `level`, as `05-CONTEXT.md` asks. `LibraryRequests_EachType_HasASchema`
  makes the schema of every request of the library.
- **Files modified:** `AddSpokenLanguageRequestDto.cs`, `EditSpokenLanguageRequestDto.cs`, `LibraryContractTests.cs`
- **Committed in:** `d85a217`

**2. [Rule 2 - Missing critical] A test that pins the levels, the skill types and the ids**
- **Found during:** Task 1
- **Issue:** The plan lists no test file, but the levels are stored numbers, and the order of this plan asks for a test
  that pins them. `ContractTypeTests` checks only that a name is pinned, not which one and not the number.
- **Fix:** The new file `ResumeConstructor.Core.IntegrationTests/Library/LibraryContractTests.cs`.
- **Committed in:** `d85a217`, `70b630f`

### Points of the plan that do not hold

- The count of lines with `skillGroupId` or `customSectionId` in `ApiRoutes.cs` is 6. The plan expects at least 8, but its
  own table of addresses gives 6: three addresses with each of the two ids. All addresses of the table exist.
- `ContractTypeTests` is a class of the ArchitectureTests project, not of the integration tests that the verify command
  names. It ran with the architecture tests.

**Total deviations:** 2 auto-fixed (1 bug, 1 missing critical). **Files outside the plan's list:** one new file,
`LibraryContractTests.cs`.

## Issues Encountered

None.

## Known Stubs

None. The types and addresses have no user yet, as the plan says; plans 13 to 15 use them.

## For the owner

Nothing.

## Notes for later plans

- **Plans 09 and 13 (levels):** the level of a request is nullable. The mapping from the contract hands `null` on as a
  missing level. `Unknown` never arrives from a body.
- **Plan 14 (routes of the flat kinds):** a level that is missing or `null` can get the field error `Invalid` at `level`.
  A level that is no name of the contract, such as `"fluent"` or `"Unknown"`, is refused by the JSON contract with a
  `400` without a code, as an unknown type of a contact is. `05-CONTEXT.md` says that a level "not in the list" also gets
  `Invalid`; that holds for the domain rule, not for a body.
- **Plans 14 and 15 (walks):** the ids in the addresses are `summaryId`, `educationId`, `spokenLanguageId`, `projectId`,
  `certificationId`, `skillGroupId`, `skillId`, `customSectionId`, `customItemId`. Name the rows of `RouteSamples` so.
- **Plans 14 and 15 (contract document):** the table of further sections in the document of the contract project is
  replaced by the rows of the operations.
- **Plan 14 or 22 (test document):** the row `Library/` in the document of the integration tests does not name
  `LibraryContractTests` yet.
- **Plan 13:** the comment of `ApiRoutes.Library` names the profile, the contacts and the jobs only; it changes when the
  answer gets the new lists.

## Next Phase Readiness

Every later plan of the backend finds its contract types and its addresses ready.

## Self-Check: PASSED

- The 31 files exist, and the commits `d85a217` and `70b630f` are on this branch.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
