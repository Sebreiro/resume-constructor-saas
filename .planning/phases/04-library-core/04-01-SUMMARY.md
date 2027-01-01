---
phase: 04-library-core
plan: 01
subsystem: domain
tags: [dotnet, domain, formatted-text, link-address, partial-date, validation]

requires:
  - phase: 02-accounts
    provides: the e-mail rule of AccountRules and the sign-up tests that hold it
provides:
  - The project ResumeConstructor.Core.Domain in the solution, the layer documents and the lock files
  - EmailAddress, the one e-mail rule, used by every account request
  - SingleLineText, TextRun, TextProblem and FormattedText, the canonical form of a text with its limits
  - LinkAddress, the one rule for a link address
  - PartialDate, a year with an optional month
affects: [04-05, 04-09, 04-13, 04-14, 04-16, library, resumes, outputs]

actuals:
  tokens: 23000
  tasks: 3
  commits: 5
plan_head_before: c4244be9fc0b1e8c78f16a1ca4843f1839298a87
plan_head_after: 404c4371922b2b2f9ed8bf791b1e0816763e8db9

tech-stack:
  added: []
  patterns:
    - A value rule is a public type of Domain that names what is allowed and refuses the rest
    - A value that exists only in a checked form has a private constructor and a Check method that answers an enum

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Text/EmailAddress.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Text/SingleLineText.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Text/FormattedText.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Text/LinkAddress.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Dates/PartialDate.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRules.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.slnx
    - src/backend/AGENTS.md
    - src/backend/docs/code-architecture.md

key-decisions:
  - "A stretch of white space over two runs takes the marks of its first blank"
  - "Domain opens its internals to DAL, so FormattedText.FromStored stays out of reach of every other layer"
  - "PartialDate and TextRun are sealed records with written constructors, so they compare by value"

patterns-established:
  - "Domain rules are tested directly in IntegrationTests/Domain and once more through their routes"

requirements-completed: [LIB-01, LIB-03, LIB-04]

coverage:
  - id: D1
    description: "A sign-up address is decided by EmailAddress of the Domain project, with the same answers as before"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "dotnet test IntegrationTests --filter-class *SignUpRulesTests *SignUpTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "The Domain project is in the solution and in every document and list that names the projects"
    verification:
      - kind: other
        ref: "dotnet test ArchitectureTests (whole project, 35 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Any list of runs gives one canonical text or one named problem"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/FormattedTextTests.cs"
        status: pass
    human_judgment: false
  - id: D4
    description: "A link address is accepted only as https, http or mailto, in the allowed form"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/LinkAddressTests.cs"
        status: pass
    human_judgment: false
  - id: D5
    description: "A date of a role is YYYY or YYYY-MM from 1900 to 2100, compared by year when a month is missing"
    requirement: LIB-03
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/PartialDateTests.cs"
        status: pass
    human_judgment: false

duration: 11min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 01: Domain project Summary

**A Domain project on the base class library only, with one rule each for an e-mail address, a one-line text,
formatted text as canonical runs, a link address and a year with an optional month**

## Performance

- **Duration:** about 11 min
- **Started:** 2027-01-01T09:46:35Z
- **Completed:** 2027-01-01T09:57Z
- **Tasks:** 3
- **Files modified:** 33

## Accomplishments

- The Domain project exists with no reference and no package, and the sign-up routes already use it.
- `FormattedText` makes one canonical form, compares by value and names every problem. Nothing in a text is read as
  markup.
- `LinkAddress` lists what is allowed, checks the raw text first and the parsed address after it.
- `PartialDate` reads and writes one form and carries no day, time or time zone.

## Task Commits

1. **Task 1: a sign-up is decided by a rule of Domain** - `06f70f7` (feat)
2. **Task 2: one-line text and formatted text** - `cb31d4a` (test), `80f621e` (feat)
3. **Task 3: link address and date** - `0f02d70` (test), `404c437` (feat)

RED evidence: before each implementation the types held only their shape, so the tests compiled and failed on their
assertions: 24 of 44 in Task 2; 43 of 54 (addresses), 29 of 29 (dates) and 3 of 52 (links in a text) in Task 3. The
evidence check answered `RED_EVIDENCE_OK` for all four runs.

## Checks

| Check | Result |
|-------|--------|
| Locked restore and Release build of the solution | Pass, no warning |
| `SignUpRulesTests`, `SignUpTests` | 89 passed |
| ArchitectureTests, namespaces Projects and Documentation (Task 1) | 15 passed |
| `FormattedTextTests`, `LinkAddressTests`, `PartialDateTests` | 136 passed |
| ArchitectureTests, whole project, after the last edit of a test file | 35 passed |
| Lock files | Project entries only, no package version changed |

## Decisions Made

- **A stretch of white space over two runs** takes the marks of its first blank, its link too. The plan left this
  open.
- **`FormattedText.FromStored` is internal**, as the plan says. For DAL to reach it, the project file of Domain names
  DAL in `InternalsVisibleTo`.
- **A link address of more than 1000 characters** is refused by `LinkAddress` itself. `FormattedText` checks the
  length first, so it answers `LinkTooLong` and not `LinkRefused`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A date with a trailing U+0000 was accepted**
- **Found during:** Task 3
- **Issue:** the number parser of the base class library ignores trailing U+0000 characters, so `2021-3` followed by
  U+0000 was read as March 2021
- **Fix:** the digits are read one by one, ASCII only; the case is a row of the theory
- **Files modified:** `PartialDate.cs`, `PartialDateTests.cs`
- **Committed in:** `404c437`

**2. [Rule 2 - Missing critical] Addresses the plan's list did not name**
- **Found during:** Task 3
- **Issue:** `https://@example.test` has an empty user name, which the parsed address does not show, and half of a
  surrogate pair in an address could not be stored later
- **Fix:** the part before the path is checked on the raw text too, and the character rule of the texts applies to
  addresses; both have tests
- **Files modified:** `LinkAddress.cs`, `LinkAddressTests.cs`
- **Committed in:** `404c437`

---

**Total deviations:** 2 auto-fixed (1 bug, 1 missing critical). **Impact on plan:** none on its scope. The link check
of `FormattedText` was added in Task 3 and not in Task 2, because `LinkAddress` is made there.

## Issues Encountered

- The restore tool writes the lock files with Windows line ends; they were set back to LF before the commit.

## Notes for later plans

- **A plain space between two bold words.** The rule of the plan takes bold away from a space beside a sign that is not
  bold. It does not give bold to a plain space between two bold words. So bold `a`, a plain space and bold `b` are three
  runs, while `a b` in bold is one, although both look the same. The app side (plan 04) was written with the same rule,
  so both sides agree. Closing the gap is a change on both sides at once.
- **Outside the file list, not changed:**
  - `Directory.Build.props` has a comment that nothing but the integration tests reaches the internals of a product
    project. Domain now opens its internals to DAL as well.
  - `src/backend/docs/testing.md` lists the test folders, and `Domain/` is missing there.
- **Plan 09:** the converter of a bullet can use `FormattedText.FromStored`, and that of a date `PartialDate.TryParse`
  and `ToString()`.
- **Plan 05:** check the length of a contact link before `IsWebAddress`, which also answers false for a too long one.
- **A null run** in a request has to be caught before `FormattedText.Check`, which expects none.

## User Setup Required

None - no external service configuration required.

## For the owner

Nothing to do.

## Next Phase Readiness

The rules are ready for the items of plan 05 and the tables of plan 09. The three requirements stay open: other plans
of the phase build their routes and screens.

---
*Phase: 04-library-core*
*Completed: 2027-01-01*

## Self-Check: PASSED
