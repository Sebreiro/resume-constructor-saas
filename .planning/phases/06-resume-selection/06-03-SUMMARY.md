---
phase: 06-resume-selection
plan: 03
subsystem: ui
tags: [typescript, resolver, pure-module, eslint, fixtures, vitest]

requires:
  - phase: 05-library-sections
    provides: "The library answer with all thirteen kinds and createdAt, and the lint blocks with their bans"
provides:
  - "resolveResume(library, resume): what a resume shows and in which order, as plain JSON with format 1"
  - "All types of the module, also those of the choices, the presses and the changes"
  - "indexOfLibrary, isShown and inOrder in library-index.ts, for the functions of the module only"
  - "resumeLibrary, fullResume and fullResolvedResume in src/shared/testing/resume-fixture.ts"
  - "The table of the rules R-01 to R-28 in docs/resume-resolver.md, compared with the tests by tooling/resume-cases.test.ts"
  - "Rule F-42: the module imports only its neighbours and uses no clock, no chance and no object of the browser"
affects: [06-resume-selection, 07, 08, 09, 14, 15, 18]

actuals:
  tokens: 50700
  tasks: 3
  commits: 4
plan_head_before: a87b14317cd220ce5bd06dcbb90b025814a1dc65
plan_head_after: 994c68d9182e6d8632e3d07ace7998c6bbade3a8

tech-stack:
  added: []
  patterns:
    - "A rule of the resolver is a row with an id in the docs and a test whose name starts with that id"
    - "Each block of bans names the bans that hold in production files only"

key-files:
  created:
    - src/frontend/user-app/src/shared/resume/index.ts
    - src/frontend/user-app/src/shared/resume/resume-types.ts
    - src/frontend/user-app/src/shared/resume/library-index.ts
    - src/frontend/user-app/src/shared/resume/resolve-resume.ts
    - src/frontend/user-app/src/shared/resume/resolve-resume.test.ts
    - src/frontend/user-app/src/shared/testing/resume-fixture.ts
    - src/frontend/user-app/docs/resume-resolver.md
    - src/frontend/user-app/tooling/resume-cases.test.ts
    - src/frontend/user-app/tooling/proofs/resume-module-imports.test.ts
    - src/frontend/user-app/proofs/resume-module-imports/
  modified:
    - src/frontend/user-app/src/shared/testing/index.ts
    - src/frontend/user-app/eslint.config.ts
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "The members of the result have the names of the library answer, so a contact has type, value and label"
  - "The full library has the type of the server answer, so the type check already proves that it fits the input of the resolver"
  - "index.ts passes on all types of resume-types.ts with one line"
  - "The ban also covers a path that climbs out after ./ and a type written as import()"
  - "The tests of the module are outside F-42 by the exemption FX-41"

patterns-established:
  - "Is shown and in order are written once, in library-index.ts"

requirements-completed: [RES-01, RES-02, RES-12]

coverage:
  - id: D1
    description: "A library and a stored resume give what the resume shows, in its order, by the rules R-01 to R-28"
    requirement: "RES-01"
    verification:
      - kind: unit
        ref: "src/shared/resume/resolve-resume.test.ts"
        status: pass
    human_judgment: false
  - id: D2
    description: "Lists and sections follow the resume where it has places, and the library where it has none"
    requirement: "RES-02"
    verification:
      - kind: unit
        ref: "src/shared/resume/resolve-resume.test.ts#R-10 to R-17"
        status: pass
    human_judgment: false
  - id: D3
    description: "An item without a word on its tick is not shown, whenever it was made"
    requirement: "RES-12"
    verification:
      - kind: unit
        ref: "src/shared/resume/resolve-resume.test.ts#R-08 an item without a word on its tick is not shown, whenever it was made"
        status: pass
    human_judgment: false
  - id: D4
    description: "A full library with a full resume resolves to the result that was written out by hand"
    verification:
      - kind: unit
        ref: "src/shared/resume/resolve-resume.test.ts#R-22 the full resume shows every field that a page can print, with the id of its item"
        status: pass
    human_judgment: false
  - id: D5
    description: "Every rule stands in one table, and its id names its test"
    verification:
      - kind: unit
        ref: "tooling/resume-cases.test.ts#every rule of the resolver has a row in its table and a test that names it"
        status: pass
    human_judgment: false
  - id: D6
    description: "The lint refuses everything from outside the folder of the module"
    verification:
      - kind: integration
        ref: "tooling/proofs/resume-module-imports.test.ts"
        status: pass
    human_judgment: false

duration: 34min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 03: The resolver of a resume Summary

**`resolveResume` turns a library and a stored resume into plain JSON with what the resume shows, by 28 numbered rules
that each have a test, in a module that the lint keeps free of every import and of the browser.**

## Performance

- **Duration:** 34 min
- **Started:** 2027-01-02T10:38:55Z
- **Completed:** 2027-01-02T11:12:18Z
- **Tasks:** 3
- **Files:** 21

## Accomplishments

- One function knows what a resume shows: the head, the seven fixed sections, the own sections, and the order of each.
- A full library, a full resume and the result written out by hand are there for plans 11, 12, 17 and 20 and for Phase 7.
- The types of the choices, the presses and the changes are written, so later plans can name them.
- Rule F-42 refuses every import from outside the folder, the clock, chance and the browser.

## Task Commits

1. **Task 1: a ticked bullet of a ticked job is in the resolved resume** - `220e3dfc` (feat)
2. **Task 2: every kind, every order and the full library** - `7532b5f4` (test), `1fefb04c` (feat)
3. **Task 3: rule F-42** - `994c68d9` (feat)

**RED of task 2:** 17 of 32 tests failed, each on its comparison, because only the work experience was resolved. The
JUnit report of the run was accepted by the evidence check with R-22 as its target. The tests that passed before the code
was written were each seen failing by a change of the code, see below.

## Checks

| Check | Result |
|-------|--------|
| Whole component suite, port 63433 | 139 files, 3,825 tests pass |
| `tooling/resume-cases.test.ts` | passes |
| Proofs of the bans (the new one and the three older ones) | 20 tests pass, the older ones unchanged |
| Type check, ESLint over `src`, `tooling` and `eslint.config.ts` | pass |
| Duplication | 0 clones |
| `check:matrix`, `check:suppressions`, `check:file-names`, Prettier | pass |
| Backend build and ArchitectureTests | 0 warnings, 36 tests pass |

**Rules switched off one by one, each undone.** The parents are not looked at: R-03 fails. No word counts as a tick: R-08
and 18 others. A place counts as a tick: R-08 and the full fixture. No heading needs a child: R-04 and R-06. A role needs a
bullet: R-05. No order: R-10, R-12, R-13, R-15, R-16, R-19. Items without a place first: R-12 and R-16. Null stays: R-23.
The private label is passed on: R-24. Empty sections stay: R-17 and others. A row taken out of the table: the comparison
names its id. For F-42 each form was taken out of the ban (package, `@/`, `../`, a path that climbs later, `import()`, the
type `import()`, `Date`, `window`, `Math.random`), and the proof failed each time. `import type` and `export … from` have
no line of their own in the ban: they are reported by the same expression, and the proof names each of them.

## Decisions Made

- **Names in the result.** They are those of the library answer. A contact has `type`, `value` and `label`. The items carry
  no name of their kind: the section and the member they stand in say it.
- **`level` and `type` are texts** in the input and in the result. The parts of `@/shared/library-view` take texts too.
- **Two rows with the same place** keep the order of the library, so the result does not depend on the order of the rows.
- **The title of an own section and the texts of the user** are passed on as they are. Links are text here; the page that
  draws them checks the scheme (plan 12).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] Two holes in the ban**
- **Found during:** Task 3
- **Issue:** `./../ui` starts with a dot and a slash and would pass, and `type X = import("…").Y` is no import for the rule
- **Fix:** The expression also refuses a path that climbs later, and `TSImportType` is refused like `import()`
- **Files modified:** `eslint.config.ts`, the proof and its sample
- **Committed in:** `994c68d9`

**2. [Rule 2 - Missing critical] The exemption FX-41**
- **Found during:** Task 3
- **Issue:** The plan says that no exemption is needed. The docs count the test-only exceptions to F-21 ("but two"), and the
  tests of the module are a third one
- **Fix:** Row FX-41, and the count in `rules.md`, F-21 and the introduction of the exemptions says three
- **Files modified:** `docs/rules.md`, `docs/rule-matrix.md`
- **Committed in:** `994c68d9`

**3. [Rule 3 - Blocking] Clones between types and between the library and its written result**
- **Found during:** Task 2
- **Issue:** The duplication check found 11 clones
- **Fix:** `LibraryDetails` and `ResolvedDetails` hold start, end and text once; the library of the fixture uses three small
  helpers, and the result stays written out; `index.ts` passes the types on in one line
- **Committed in:** `1fefb04c`

**4. The table of the kinds** has one function for each kind that names its member, not only the name of the member. With
names alone the compiler could not follow the type of an item without an assertion.

**Files outside the list of the plan**, all samples of the new proof under `proofs/resume-module-imports/`:
`clean/…/neighbour.ts` (the neighbour that is imported), `known-bad/…/other-bans.ts` and `other-bans.test.ts` (the older
bans hold in the folder too), and `known-bad/src/shared/ui/index.ts` (so the path `../ui` leads somewhere).

**Total deviations:** 3 auto-fixed (2 missing critical, 1 blocking), 1 choice of form. **Impact:** none on later plans.

## Issues Encountered

None.

## Notes for later plans

- **Plan 11:** `isShown(rows, indexed)` and `inOrder(entries, placeOf)` are in `library-index.ts` already. `rows` is a map of
  the rows by item id. Each entry of the index has `kind`, `item`, `parent`, `list` and `children`; the index itself goes in
  the order of the page. `itemsUnder` is the table of the kinds. `SectionChoice` of an own section has its choice in the
  member `own`; `notShown` is a member that may be undefined. The next free id is R-29. `resume-types.ts` has 472 lines and
  `resolve-resume.test.ts` too, so a new type or a new test goes into a file of its own. An own section that is ticked with
  nothing shown under it is not shown by `isShown`; no test asks `isShown` itself for that yet.
- **Plans 12 and 17:** the fixture has nine sections for the eight kinds, because two own sections are shown. A skill that is
  ticked in a group that is not, a job and an own section with nothing shown under them, a contact with a place only and a
  bullet that was made after the resume are in `fullResume` and not in the result.
- **Plan 21:** `resumeLibrary` has the type `LibraryResponseDto`, and `fullResume` has every member of the answer of a resume.
  One of its rows names an item that is not in the library, on purpose.
- **Plan 23:** the type check of the fixture proves that the library answer fits. The answer of a resume is not proved yet.
- **Plan 05 or the next owner of `docs/README.md` of the app:** the folder `src/shared/resume/` has no entry there yet.
  `docs/resume-resolver.md` is linked from `docs/rules.md`.
- **Requirements:** other plans of the phase name RES-01, RES-02 and RES-12 too, so they are not marked as complete here.

## For the owner

Nothing to do now. The defaults of this plan that are in `.planning/QUESTIONS.md`: a child needs its parents, several
summaries may be shown, a resume follows the order of the library until the first move, and a new resume is empty.

## User Setup Required

None.

## Next Phase Readiness

Plan 11 can build the choices and the changes on the index, and plan 12 can draw the written result.

## Self-Check: PASSED

- All files of `key-files` exist.
- `220e3dfc`, `7532b5f4`, `1fefb04c` and `994c68d9` are in the history of this branch.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
