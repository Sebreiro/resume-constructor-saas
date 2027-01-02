---
phase: 06-resume-selection
plan: 05
subsystem: ui
tags: [react, shared-module, library, refactor]

requires:
  - phase: 05-library-sections
    provides: the library page with its views, its date texts, its contact kinds and its language levels
provides:
  - "src/shared/library-view: how an item of the library reads, for more than one feature"
  - "item-lines.tsx: what stands under the name of a job, a role, an education entry, a language, a project, a certification and an own item"
affects: [06-12, 06-17, composer, resume content]

actuals:
  tokens: 21154
  tasks: 3
  commits: 3
plan_head_before: a87b14317cd220ce5bd06dcbb90b025814a1dc65
plan_head_after: 4491dd111424cd35aab59a0a9b07bc52d63c4401

tech-stack:
  added: []
  patterns:
    - "A part that draws an item asks only for the members it reads, so an item of any source fits without a cast"

key-files:
  created:
    - src/frontend/user-app/src/shared/library-view/index.ts
    - src/frontend/user-app/src/shared/library-view/text-runs.ts
    - src/frontend/user-app/src/shared/library-view/stored-lines.tsx
    - src/frontend/user-app/src/shared/library-view/stored-lines.module.css
    - src/frontend/user-app/src/shared/library-view/stored-lines.test.tsx
    - src/frontend/user-app/src/shared/library-view/stored-link.tsx
    - src/frontend/user-app/src/shared/library-view/item-lines.tsx
  modified:
    - src/frontend/user-app/src/features/library/item-values.ts
    - src/frontend/user-app/src/features/library/dated-text.tsx
    - src/frontend/user-app/src/features/library/date-fields.tsx
    - src/frontend/user-app/src/features/library/web-link.tsx
    - src/frontend/user-app/src/features/library/library-limits.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The comment of library-limits.ts no longer names PartialDate: the two years and the words about their copy in the backend stand at firstYear and lastYear"
  - "The props of CertificationLines stay four required members that may be undefined, as they were; a caller passes each one by its name"

patterns-established:
  - "src/shared/library-view is reached by its index only"

requirements-completed: [RES-01, RES-12]

coverage:
  - id: D1
    description: "The library page reads, looks and behaves as before"
    verification:
      - kind: automated_ui
        ref: "pnpm exec vitest run --project component (3793 passed, as before the plan)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The shared module shows dates, contacts, levels, texts and links, and what stands under the name of seven kinds of item"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/shared/library-view/stored-lines.test.tsx, date-texts.test.tsx, contact-kinds.test.ts, partial-date.test.ts"
        status: pass
      - kind: other
        ref: "pnpm run typecheck"
        status: pass
    human_judgment: false
  - id: D3
    description: "A stored address that is not one of a web page is plain text, also outside the library page"
    requirement: RES-12
    verification:
      - kind: automated_ui
        ref: "src/shared/library-view/stored-lines.test.tsx#a stored javascript:alert(1) is plain text and never a link"
        status: pass
    human_judgment: false

duration: 24 min
completed: 2027-01-02
status: complete
---

# Phase 06 Plan 05: The shared module of how a library item reads Summary

**Dates, contacts, levels, texts, links and the lines under the name of seven kinds of item moved from the library page to `src/shared/library-view`, with no change of behaviour**

## Performance

- **Duration:** 24 min
- **Started:** 2027-01-02T10:38:38Z
- **Completed:** 2027-01-02T11:02:04Z
- **Tasks:** 3
- **Files:** 66 paths, exactly those of the plan's list

## Accomplishments

- `src/shared/library-view/` has one index, which is the only way in, and no old file stays behind.
- `item-lines.tsx` draws what stands under the name of a job, a role, an education entry, a language, a project, a
  certification and an own item. It names no type of the contract: an object without an id or a version fits.
- The check of the scheme moved with `StoredLink` and `contactLookOf`, and its cases moved along (T-06-12).
- No package was installed and the lock file is as it was (T-06-SC).

## Task Commits

1. **Task 1: the dates, end to end** - `fdc0e0cc` (refactor)
2. **Task 2: contacts, runs, levels, the stored lines and the safe link** - `ecc8b241` (refactor)
3. **Task 3: what stands under the name of an item, and the README** - `4491dd11` (refactor)

## Checks

| Check | Result |
|-------|--------|
| Whole component suite before the plan | 138 files, 3793 tests passed |
| Whole component suite after the last edit | 139 files, 3793 tests passed |
| Type check, lint of the two folders, rule matrix, file names | pass |
| Duplication | 0 clones |
| `prettier --check docs src` | pass |

One file more, because the cases of the stored lines and of the link stand in a file of their own.
`drawn-items.test.tsx` is unchanged and passes. The tests that stayed changed only in their import lines and by the
cases that moved out of `dated-text.test.tsx` and `web-link.test.tsx`. The moved case about the 8 px over the text
measures the gap itself, with the same number.

The browser tests were not run: another plan of the wave owns their ports.

## Decisions Made

- `library-limits.ts` no longer names `PartialDate` in its comment, because the years left it.
- `CertificationLines` keeps its four props as they were.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The import blocks of two files became a clone**
- **Found during:** Task 3
- **Issue:** The import of `own-item-view` had stood between lines that `own-item-values.ts` and `education-values.ts`
  share. Without it the duplication check counted the two blocks as copied code.
- **Fix:** `own-item-values.ts` imports `field-rules` last.
- **Verification:** `pnpm run duplication` finds 0 clones
- **Committed in:** `4491dd11`

**Total deviations:** 1 auto-fixed (1 blocking). **Impact on plan:** none.

## Issues Encountered

- **Task 1 was committed before its red run was seen.** The first run of the two folders had one failed test of 1734,
  and the output was piped, which hid the exit code. The same code passed in a second run of the same two folders
  (1734 of 1734), and every later run read the exit code.
- **The failed test has a race of its own, which is older than this plan.** It is "neither a text nor the press that
  empties it draws the rest of the page again" in `announcement-region.test.tsx`. Its second press empties the region
  and, 100 ms later, announces "Saved." again (`waitForArrival` in the button of the test page). The test polls for the
  empty text only after `press.click()` has come back. When that takes longer than the 100 ms, the empty text is over
  and never returns, so the poll runs into its limit. The race follows from the code; the slow click itself was not
  measured. The file ran five times alone without a failure. The plan changed neither this test nor the part it tests,
  so it is not fixed here. A fix is to read the list `texts` that `renderRegion` already collects, as the test
  "is emptied by the next press" does.

## For the owner

Nothing.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plans 12 and 17 import from `@/shared/library-view`. The name of an item, its heading and its buttons are not in the
  module: the feature puts them over the lines.
- `SummaryText`, `SkillView` and `ContactText` stay in the library. A summary or a bullet is `FormattedText` with
  `toTextRuns`, and a contact is `contactLookOf`, `useContactName` and `StoredLink`.
- RES-01 and RES-12 are shared with other plans of the phase, so this plan alone does not complete them.

## Self-Check: PASSED

- The files of `key-files` exist, and the three commits are on the branch.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
