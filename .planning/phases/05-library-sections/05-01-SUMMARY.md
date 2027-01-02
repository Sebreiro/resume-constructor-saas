---
phase: 05-library-sections
plan: 01
subsystem: domain
tags: [dotnet, domain, validation, formatted-text, link-address, partial-date, request-protection]

requires:
  - phase: 04-library-core
    provides: ValueReader, FormattedText, LinkAddress, PartialDate and the checks of contacts, jobs, roles and bullets
provides:
  - LibraryField with 21 general names, and one path for each in LibraryFieldPaths
  - ValueReader.ReadDates, one rule of two dates that is told its fields
  - ValueReader.ReadRequiredWebAddress and ReadOptionalWebAddress
  - ValueReader.ReadRequiredText and ReadOptionalText, with TextRules
  - A bound of 24,576 bytes for a request body
affects: [05-04, 05-06, 05-14, 05-15, 05-22, library]

actuals:
  tokens: 14600
  tasks: 3
  commits: 5
plan_head_before: cf4706c9b38a942ed256e6c3758d0df35b84f8c3
plan_head_after: b90379c3c8973da391cbf96e67480f424c2ea1fd

tech-stack:
  added: []
  patterns:
    - A rule that several kinds need is a method of ValueReader that is told its field
    - A field name is general; the caller knows which kind was checked

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/TextRules.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/TextRuleTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/LibraryField.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ValueReader.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/RoleValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ContactValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/BulletRules.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/LibraryFieldPaths.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Library/BulletService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RequestBodyLimitMiddleware.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/ItemRuleTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RequestBodyLimitTests.cs
    - src/backend/docs/code-architecture.md
    - docs/architecture/decisions/0004-error-codes-and-request-protection.md

key-decisions:
  - "The stand-in of a refused required text is made through FormattedText.Check, because FromStored is for the data access layer only"
  - "The walk over LibraryField also compares each path with the name of the field, not only that no path comes twice"

patterns-established:
  - "A shared rule is tested on two fields, so a rule that names a fixed field fails"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "An end before its start is refused on the end by a rule that is told its two fields, and a missing date is neither compared nor made up"
    requirement: LIB-07
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/ItemRuleTests.cs#ReadDates_EndBeforeItsStart_IsInvalidOnTheEnd, ReadDates_InOrderOrMissing_AreKeptAsGiven"
        status: pass
    human_judgment: false
  - id: D2
    description: "A formatted text is checked by one rule, required or optional; an optional one without a sign is none, and a refused one gives no value"
    requirement: LIB-05
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/TextRuleTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "A web address that may be missing is accepted when blank and otherwise follows the rule of a contact link"
    requirement: LIB-09
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/TextRuleTests.cs"
        status: pass
    human_judgment: false
  - id: D4
    description: "A request body of 24,576 bytes reaches its route and one of 24,577 bytes answers 413, with and without a length"
    verification:
      - kind: integration
        ref: "IntegrationTests/Protection/RequestBodyLimitTests.cs"
        status: pass
    human_judgment: false
  - id: D5
    description: "The routes of contacts, jobs, roles, bullets and the profile answer as before"
    verification:
      - kind: integration
        ref: "dotnet test IntegrationTests --filter-class *RoleTests *JobTests *ContactTests *ProfileTests *UseCaseTests *UserLibraryTests; *BulletTests"
        status: pass
    human_judgment: false

duration: 12min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 01: Shared rules of the library Summary

**One rule each for two dates, a web address and a formatted text, every one told its field, 21 general field names, and
a request body of at most 24,576 bytes**

## Performance

- **Duration:** about 12 min
- **Completed:** 2027-01-02T00:28Z
- **Tasks:** 3
- **Files modified:** 16

## Accomplishments

- A kind with dates, a link or a text calls `ValueReader` and writes no rule of its own.
- A role asks for its start itself. The comparison with its end is the shared rule, and the order of its broken rules is
  the same.
- An optional text is none for no list, an empty list and blanks in one run or two. A list with a missing run is refused,
  never read without it.
- The bound of a body is one number in the code, its test and its three documents.

The requirements LIB-05 to LIB-11 get their shared rules here. None of them is finished by this plan: their kinds, routes
and pages come with the later plans, so `REQUIREMENTS.md` was not changed.

## Task Commits

1. **Task 1: general field names and the rule of two dates** - `a087e41` (feat)
2. **Task 2: a text and a web address that may be missing** - `dec8dbd` (test), `1ae705e` (feat)
3. **Task 3: the bound of a request body** - `18fcfaa` (test), `b90379c` (feat)

RED evidence, read in the output of each run; the evidence classifier was not run:

- Task 1: with a `ReadDates` that compared nothing and no paths for the new names, 4 of 83 tests of `ItemRuleTests`
  failed: the three rows of an end before its start (no broken rule in place of `Invalid` on the end) and the walk over
  the fields (a field without a path). The rows of dates in order or missing passed from the start, because that code
  refused nothing.
- Task 2: with methods that held only their shape and refused every value with a wrong rule, all 37 rows of
  `TextRuleTests` failed on their assertions.
- Task 3: with the old bound, both rows of a body of exactly the limit failed with 413 in place of 401. The two rows of
  one byte more pass with either bound.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution after each task | Pass, 0 warnings, 0 errors |
| Task 1: `ItemRuleTests`, `RoleTests`, `JobTests`, `ContactTests`, `ProfileTests` | 233 passed |
| Task 2: `TextRuleTests`, `ItemRuleTests`, `LinkAddressTests`, `FormattedTextTests`, `BulletTests` | 294 passed |
| Task 3: `RequestBodyLimitTests`, `BulletTests` | 50 passed |
| After the last edit: the classes of task 1, the use cases, `UserLibraryTests`, `TextRuleTests` | 393 passed |
| ArchitectureTests, whole project, after the last edit | 36 passed |
| `RoleStart` or `BulletText` in Domain and Application | No match |
| `16384` in the documents, the API and the protection tests | No match |

In the older tests only names of fields changed, and in `RequestBodyLimitTests` the number.

## Decisions Made

- **The stand-in of a refused required text** is made through `FormattedText.Check`. `FormattedText.FromStored` is
  documented as for the data access layer only.
- **The walk over `LibraryField`** finds the class of the paths by its name, because the tests do not reference the
  application layer. It also compares each path with the field name in camel case, but for the five that the plan names.

## Deviations from Plan

None in behaviour. `JobValues.cs` and `ProfileValues.cs` are in the plan's list and needed no change: the names they use
stayed the same. No file outside the list was changed.

## Issues Encountered

None.

## Known Stubs

None.

## For the owner

Nothing.

## Next Phase Readiness

- Plan 04 removes `BulletRules` with its callers. `ReadRequiredText` already refuses a missing run with `Invalid` on
  `Text`, so the check of a missing run in `BulletService` can go at the same time.
- `ReadRequiredText` and `ReadOptionalText` name `Text` and `TextLink` themselves; the dates and the web address take
  their fields.
- A kind that needs its start refuses a missing one before it calls `ReadDates`, as `RoleValues` does.
- Record 0004 says why the bound was raised and does not name record 0010: plan 22 adds the link.
- The README of the Domain still says "for a contact" beside `IsWebAddress`. The plan that adds the first link of another
  kind corrects it.

## Self-Check: PASSED

The created and changed files exist, and the five commits are on the branch.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
