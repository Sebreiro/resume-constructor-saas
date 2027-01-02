---
phase: 05-library-sections
plan: 19
subsystem: ui
tags: [react, library, education, projects, formatted-text, component-tests]
status: complete

requires:
  - phase: 05-library-sections
    provides: "Plan 10: dated-text.tsx, web-link.tsx and the tables of error texts; plan 16: the hooks and mocks; plan 17: the places of the kinds and kindCases"
provides:
  - "Education on the library page: add, edit, move and delete, with dates and a formatted text"
  - "Projects on the library page: the same, with a link"
  - "EducationDetails, EducationText, ProjectDetails and ProjectText, which know nothing of the page"
affects: [05-21, 05-22, 06-composer]

# tokens: chars/4 over the diff of the two commits
actuals:
  tokens: 14884
  tasks: 2
  commits: 2
plan_head_before: b16836aef186625dba9453a864315342f055f59a
plan_head_after: 73586a25c0fff098dfebe037c664eed667754d3b

tech-stack:
  added: []
  patterns:
    - "A kind with dates and a text is five files: values, fields, form, view and section"
    - "The table of the error texts stands beside the fields, because both name the words of the same box"

key-files:
  created:
    - src/frontend/user-app/src/features/library/education-fields.tsx
    - src/frontend/user-app/src/features/library/education-values.ts
    - src/frontend/user-app/src/features/library/education-view.tsx
    - src/frontend/user-app/src/features/library/education-section.test.tsx
    - src/frontend/user-app/src/features/library/project-fields.tsx
    - src/frontend/user-app/src/features/library/project-values.ts
    - src/frontend/user-app/src/features/library/project-view.tsx
    - src/frontend/user-app/src/features/library/projects-section.test.tsx
  modified:
    - src/frontend/user-app/src/features/library/education-form.tsx
    - src/frontend/user-app/src/features/library/education-section.tsx
    - src/frontend/user-app/src/features/library/project-form.tsx
    - src/frontend/user-app/src/features/library/projects-section.tsx

key-decisions:
  - "The values and the fields of each kind have files of their own, as contacts and roles have them, so the two forms repeat nothing"

patterns-established:
  - "The request a form compares also says whether an address is typed, and a test types one while the save runs"

# The plan's requirements, copied. They are ticked at the end of the phase.
requirements-completed: [LIB-07, LIB-09]

coverage:
  - id: D1
    description: "A user adds, edits, moves and deletes education entries with qualification, institution, location, dates and details"
    requirement: LIB-07
    verification:
      - kind: integration
        ref: "src/features/library/education-section.test.tsx"
        status: pass
    human_judgment: false
  - id: D2
    description: "A user adds, edits, moves and deletes projects with a description, a link and dates"
    requirement: LIB-09
    verification:
      - kind: integration
        ref: "src/features/library/projects-section.test.tsx"
        status: pass
    human_judgment: false
  - id: D3
    description: "A start without an end is not saved without the box, nor the box without a start, and the error names the box of the kind"
    verification:
      - kind: integration
        ref: "education-section.test.tsx#the dates refuse $fault; projects-section.test.tsx#a start without an end and the box without a start are refused with the words of the box"
        status: pass
    human_judgment: false
  - id: D4
    description: "An address typed in the text is set or refused by Save, and is kept when it is typed while a save runs"
    verification:
      - kind: integration
        ref: "education-section.test.tsx and projects-section.test.tsx, the cases 'a typed address in the …' and 'an address typed in the …'"
        status: pass
    human_judgment: false
  - id: D5
    description: "An address of another scheme is plain text, as the link of a project and in both texts"
    verification:
      - kind: integration
        ref: "projects-section.test.tsx#a stored address of another scheme is plain text …; education-section.test.tsx#a stored address of another scheme in the details is no link"
        status: pass
    human_judgment: false

duration: 32min
completed: 2027-01-02
---

# Phase 5 Plan 19: Education and projects Summary

**The library page keeps education entries and projects, each with optional dates, a box for "still going on" and a
formatted text, and projects with a checked link, all built from the general form and list.**

## Performance

- **Duration:** about 32 min
- **Tasks:** 2
- **Files:** 12 (8 new)

## Task Commits

1. **Task 1: education** - `e4ef5a1` (feat)
2. **Task 2: projects** - `73586a2` (feat)

## What stands where

| File | Holds |
|------|-------|
| `<kind>-values.ts` | The fields, what they hold, the request, the comparison and the check |
| `<kind>-fields.tsx` | The fields as they are drawn, and the table of their error texts |
| `<kind>-form.tsx` | The `ItemKind`, as one constant, and the form |
| `<kind>-view.tsx` | `…Details` for under the heading, `…Text` with the name for the choice after a conflict |
| `<kind>-section.tsx` | The `ListKind`, as one constant, and the section |

`textOf` of both lists draws from the item alone. Neither has a `listOf`. So the rows that draw only what changes need
nothing more from these two kinds.

## What was seen failing first

| Test | State | Result |
|------|-------|--------|
| `education-section.test.tsx` | The empty files of plan 17 | all 67 failed |
| `projects-section.test.tsx` | The empty files of plan 17 | all 63 failed |
| A typed address in the text, both kinds | Fault on purpose: `settle` is not handed on | its case failed in each file |
| The words of the box of a project | Fault on purpose: the key of another box | 2 cases failed |
| An address typed while a save runs, both kinds | Fault on purpose: no `isLinkTyped` in `requestOf` | its case failed in each file |

The last row was found by the fault: the first version of the tests did not notice it, and the two cases were added
then, after the code. Every fault was taken back. The red runs used a time limit of 1.5 s for each test, so that they
end soon. They were read by hand; no record was written for the evidence tool.

## Checks, after the last edit

| Check | Result |
|-------|--------|
| Whole component suite, port 63430, 4 workers | 3212 passed in 127 files, `large-library.test.tsx` with them |
| Type check, lint of the whole app, format | pass |
| Duplication | 0 clones |
| Suppressions, file names, translations, no backend calls, rule matrix | pass |
| The two new files in WebKit | 126 passed, 6 failed, see below |

**WebKit.** The plan asks for a passing run, and it is not one. Three shared cases fail for each of the two kinds:
"not found, the session answers signed-in", the same with "failed", and "a delete that fails keeps the question". They
expect focus on a button that was pressed with the pointer, which Safari does not give. The same three fail for the
contacts, so they are not of this plan. They stand in `item-form-cases.tsx` and `section-cases.tsx`, which this plan may
not change. CI runs the component tests in Chromium.

## Deviations from Plan

**1. Four more files, `education-values.ts`, `education-fields.tsx`, `project-values.ts`, `project-fields.tsx`.** With
everything in the form files the duplication check found the import blocks of the two forms twice. Contacts and roles
have their values and fields apart in the same way.

**2. Two more files, `education-view.tsx` and `project-view.tsx`,** as the added section of the plan asks.

**Files outside the plan's list:** the six above. No shared file was changed.

## For the plans that follow

- **Plan 21:** both kinds need their rows in `drawn-items.test.tsx`.
- **After the merge with plans 18 and 20:** the import block from `library-test-page.tsx` is the likeliest copy between
  the test files. The names in `projects-section.test.tsx` stand in another order than in `education-section.test.tsx`
  for that reason alone. An item of an own section has the same shape as a project without a link, so its form is the
  second likely place.
- **Shared helpers that are missing:** selecting the last words of a formatted text and opening its link field, and
  measuring the right edge of everything in a card, are written anew in several test files.
- **Phase 6:** the two views take `DatedTextLines` from `dated-text.tsx`, which also holds the form fields and so loads
  the field of the formatted text. The lines need a file of their own before the composer uses the views. The views also
  take three classes from `work-part.module.css`.
- **Code review:** `optionalMember` in `item-values.ts` is private, so the request of an education entry leaves an empty
  location out by itself.

## Known Stubs

None.

## For the owner

Nothing.

## Self-Check: PASSED

The eight new files exist, the commits `e4ef5a1` and `73586a2` are on this branch, and no started program is left.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
