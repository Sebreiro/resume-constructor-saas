---
phase: 06-resume-selection
plan: 11
subsystem: ui
tags: [typescript, resolver, pure-module, generated-tests, vitest]

requires:
  - phase: 06-resume-selection
    provides: "Plan 03: the types of the module, indexOfLibrary, isShown, inOrder, resolveResume and the table of the rules"
provides:
  - "choicesOf(library, resume): every item of the library as a choice, with ticked, shown, new, its moves and why it is not shown"
  - "changesOf(library, resume, press): the changes of a tick, of leave out all, of a move and of a move of a section"
  - "applyChange(resume, change): a stored resume with a change on top of it, generic over the resume of the caller"
  - "The rules R-29 to R-59 in docs/resume-resolver.md with a test each"
  - "generatedCase(seed), libraryItems, libraryOf, resumeOf and ticked in @/shared/testing"
affects: [06-resume-selection, 08, 09, 16]

actuals:
  tokens: 25200
  tasks: 3
  commits: 4
plan_head_before: 3e4010ff258440a63fcff0bfa0b4361dbefb4f0b
plan_head_after: 9f4587ef72d5afa3e1a449ad7d5567105e537b50

tech-stack:
  added: []
  patterns:
    - "Properties over cases from fixed seeds: every assertion carries the seed in its message"
    - "Small libraries of a test are built with one function per kind, libraryItems()"

key-files:
  created:
    - src/frontend/user-app/src/shared/resume/choices-of.ts
    - src/frontend/user-app/src/shared/resume/choices-of.test.ts
    - src/frontend/user-app/src/shared/resume/changes-of.ts
    - src/frontend/user-app/src/shared/resume/changes-of.test.ts
    - src/frontend/user-app/src/shared/resume/apply-change.ts
    - src/frontend/user-app/src/shared/resume/apply-change.test.ts
    - src/frontend/user-app/src/shared/resume/generated-resumes.test.ts
    - src/frontend/user-app/src/shared/testing/resume-generator.ts
  modified:
    - src/frontend/user-app/src/shared/resume/index.ts
    - src/frontend/user-app/src/shared/resume/library-index.ts
    - src/frontend/user-app/src/shared/resume/resolve-resume.ts
    - src/frontend/user-app/src/shared/testing/index.ts
    - src/frontend/user-app/docs/resume-resolver.md

key-decisions:
  - "The choice of the tick of an own section never has moves; the moves stand at its section"
  - "A move pressed on an own section as an item gives no change"
  - "Leave out all is cut at 500 ids like a tick"
  - "A press on an item that the library does not hold gives no change"
  - "A job without a role in the library says empty, as a group and an own section do"

patterns-established:
  - "What a resume says is read once by wordsOf, and the place of a section once by placeOfSection"

requirements-completed: [RES-01, RES-02, RES-12]

coverage:
  - id: D1
    description: "The composer gets every item of the library as a choice in the order of the resume, with the reason when a ticked one is not shown"
    requirement: "RES-01"
    verification:
      - kind: unit
        ref: "src/shared/resume/choices-of.test.ts#R-29 to R-36"
        status: pass
    human_judgment: false
  - id: D2
    description: "A tick takes everything under the item the first time, names every item above it, and is cut at 500 ids"
    requirement: "RES-01"
    verification:
      - kind: unit
        ref: "src/shared/resume/changes-of.test.ts#R-37 to R-42"
        status: pass
    human_judgment: false
  - id: D3
    description: "Items and sections move past the next shown one, with no change at the ends"
    requirement: "RES-02"
    verification:
      - kind: unit
        ref: "src/shared/resume/changes-of.test.ts#R-51 to R-57"
        status: pass
    human_judgment: false
  - id: D4
    description: "An item made after the resume is marked as new until it is ticked or left out"
    requirement: "RES-12"
    verification:
      - kind: unit
        ref: "src/shared/resume/choices-of.test.ts#R-45 to R-48"
        status: pass
      - kind: unit
        ref: "src/shared/resume/changes-of.test.ts#R-49 and R-50"
        status: pass
    human_judgment: false
  - id: D5
    description: "A change is applied to a stored resume without losing a row, a place or a member of the caller"
    verification:
      - kind: unit
        ref: "src/shared/resume/apply-change.test.ts"
        status: pass
    human_judgment: false
  - id: D6
    description: "For 300 generated resumes the choices, the changes and the result agree"
    verification:
      - kind: unit
        ref: "src/shared/resume/generated-resumes.test.ts"
        status: pass
    human_judgment: false

duration: 28min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 11: Choices, changes and generated resumes Summary

**`choicesOf`, `changesOf` and `applyChange` complete the resolver: what the composer offers, what a press changes and
what the page shows before the answer come from the code that builds the result, held by 31 more rules and by 300
generated resumes.**

## Performance

- **Duration:** 28 min
- **Started:** 2027-01-02T11:27:50Z
- **Completed:** 2027-01-02T11:55:46Z
- **Tasks:** 3
- **Files:** 13

## Accomplishments

- `choicesOf` gives every item of the library once, in the order of the resume, with all eight reasons for "not shown".
- `changesOf` holds every rule of a press: the first tick, the items above, leave out all, and the moves.
- `applyChange` writes a change as the server does, and keeps the rows of items that the library does not hold.
- "Is shown" and "the order of a list" are still written once, in `library-index.ts`. The place of a section moved there
  from `resolve-resume.ts`, so the result and the choices share it.

## Task Commits

1. **Task 1: a tick of a job puts it in with everything under it** - `1b46090c` (feat)
2. **Task 2: new items and moves** - `64d7e152` (test), `d7d329c9` (feat)
3. **Task 3: three hundred generated resumes** - `9f4587ef` (test)

**RED of task 1:** with three functions that give nothing, 25 tests failed, each on its comparison. **RED of task 2:** 18 of
89 tests failed on their comparison, because nothing was new and no press moved anything. The evidence check accepted the
JUnit report with R-51 as its target. Tests that passed before the code was there (R-42, R-53, R-56) were seen failing by
a change of the code, see below. **Task 3** adds no production code: its properties held at the first run, and each but the
one on repeated calls and shuffled rows was seen failing by a change of the code.

## Checks

| Check | Result |
|-------|--------|
| Module tests, port 63441 | 5 files, 97 tests pass |
| Whole component suite, port 63441 | 150 files, 3,952 tests pass; 158 s beside other builds |
| `tooling/resume-cases.test.ts` and the proof of F-42 | 5 tests pass |
| Type check, ESLint over the two folders | pass |
| Duplication | 0 clones |
| `check:matrix`, `check:suppressions`, `check:file-names`, Prettier over `docs` and `src` | pass |

**21 changes of the code, one by one, each undone; every one made a test fail.** Among them: a job, a group or an own
section is shown without an item (the generated cases fail too and list their seeds); an item of the same moment is new; a
place counts as a word; "left out" counts as none; the items above are not named; each tick is a first tick; a removal
takes what is under it; 501 ids; a move stops at an item that is not shown; an own section goes into an order of items; an
unknown row is dropped; places from 0; the input is changed.

## Decisions Made

- **The choice of an own section has no moves of its own.** `hasMoves` and the two others are false in `own` and stand at the
  section. So a row that draws any choice never offers a press that gives no change.
- **Leave out all is cut at 500 ids.** The plan asks for one change; the server takes at most 500 ids, so more new items
  than that give more changes.
- **The new items are in the order of the page**, which is the order of the resume: contacts, then section by section, an
  item before what is under it.
- **A move and a move back** give the old result. What is not shown between the two may stand on the other side of the
  item afterwards, because a move passes it.

## Deviations from Plan

**1. Builders for small libraries in `resume-generator.ts` from task 1 on.** The plan names the file for task 3. The three
new test files need small libraries with readable ids, and the duplication check counts tests, so `libraryItems`,
`libraryOf`, `resumeOf` and `ticked` are written once there. The generator uses them too.

**2. `resume-types.ts` was not changed.** All types were there already.

**Files outside the list of the plan:** none. **Impact:** none on later plans.

## Issues Encountered

One run of the checks of task 2 took more than two minutes on the loaded machine and then passed. The tests themselves took
3 seconds in it; no limit of a test was hit.

## Notes for later plans

- **Plan 17:** draw the moves of an own section from the section and not from `section.own`. `section.items` and
  `section.own.children` are the same list. The choices hold plain values (`kind`, `item`, `id`, …), so they can be compared.
  `everyChoice(choices)` in `choices-of.ts` gives all items in the order of the page; it is not exported from `index.ts`.
  If `pressTexts` needs it, export it instead of writing the walk again.
- **Plans 17, 20 and 23:** apply a press with `changesOf(library, resume, press).reduce(applyChange, resume)`. An empty list
  means that there is nothing to send and nothing to announce.
- **Plan 21:** `applyChange` keeps every member of the answer and adds a row as `{ itemId, isShown }` or
  `{ itemId, position }` without null. `SectionPlace` has the seven names of the contract.
- **Plan 23:** `choicesOf` and `resolveResume` make new objects at each call. `replaceEqualDeep` has to keep the old ones.
- **Tests of later plans:** `libraryItems("…")` takes the moment at which its items were made; without one they are older
  than the resume of `resumeOf`.
- **Requirements:** other plans of the phase name RES-01, RES-02 and RES-12 too, so they are not marked in
  `REQUIREMENTS.md` here.

## For the owner

Nothing to do now. Two defaults of `.planning/QUESTIONS.md` are built here: the first tick takes everything under the
item, and a new item is marked until it is ticked or left out.

## User Setup Required

None.

## Next Phase Readiness

The composer can offer every press of the phase without knowing a rule.

## Self-Check: PASSED

- All files of `key-files` exist.
- `1b46090c`, `64d7e152`, `d7d329c9` and `9f4587ef` are in the history of this branch.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
