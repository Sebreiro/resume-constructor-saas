---
phase: 06-resume-selection
plan: 07
subsystem: ui
tags: [react, library, focus, scrolling, forms, shared-module, refactoring]

requires:
  - phase: 05-library-sections
    provides: "The library page with its one open part, the answer in sight, the block of a conflict and the cheap press"
provides:
  - "src/shared/page-parts: the first half of what a page with forms in place does, for more than one feature"
  - "isFocusWith, bringIntoSight, useAnswerInSight, keepInPlace, ConflictBlock"
  - "useOpenPart, OpenPart and OpenPartState with the place as a type parameter"
  - "useNewest, withKnownParts, useKnownParts, WaitingPart and useIsWaiting, which take no type of the library"
affects: [06-13, 06-14, 06-20, 06-22, 06-23]

actuals:
  tokens: 12319
  tasks: 3
  commits: 3
plan_head_before: a87b14317cd220ce5bd06dcbb90b025814a1dc65
plan_head_after: c73a3bd91e1513e61c7bd2e5eb2c99951e0c337b

tech-stack:
  added: []
  patterns:
    - "A feature names the types of a generic shared part once (LibraryOpenPart, LibraryOpenPartState) and uses those names"
    - "A shared part takes an object with the one member it reads, not the whole page (WaitingPage)"

key-files:
  created:
    - src/frontend/user-app/src/shared/page-parts/index.ts
    - src/frontend/user-app/src/shared/page-parts/focus-place.ts
    - src/frontend/user-app/src/shared/page-parts/conflict-block.test.tsx
    - src/frontend/user-app/src/shared/page-parts/use-open-part.test.tsx
    - src/frontend/user-app/src/shared/page-parts/known-parts.test.ts
  modified:
    - src/frontend/user-app/src/shared/page-parts/answer-in-sight.ts
    - src/frontend/user-app/src/shared/page-parts/keep-in-place.ts
    - src/frontend/user-app/src/shared/page-parts/conflict-block.tsx
    - src/frontend/user-app/src/shared/page-parts/use-open-part.ts
    - src/frontend/user-app/src/shared/page-parts/use-newest.ts
    - src/frontend/user-app/src/shared/page-parts/known-parts.ts
    - src/frontend/user-app/src/shared/page-parts/waiting-part.tsx
    - src/frontend/user-app/src/features/library/library-page.ts

key-decisions:
  - "OpenPart<Place> is the place and a spot of add, edit or delete, so a place of another page needs no member of the library"
  - "The library names both of its types in library-page.ts: LibraryOpenPart and LibraryOpenPartState"
  - "WaitingPart and useIsWaiting read a WaitingPage, an object whose openPart has isWaiting"

patterns-established:
  - "A test that opens the library page stays with the library; the moved part has a small test on something no feature has"

requirements-completed: [RES-02, RES-11]

coverage:
  - id: D1
    description: "The library page behaves as before: every older case passes with its texts and numbers unchanged"
    verification:
      - kind: automated_ui
        ref: "pnpm exec vitest run --project component (3802 passed; 3793 before the plan)"
        status: pass
    human_judgment: false
  - id: D2
    description: "A press on the library page still draws only the items that change"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/drawn-items.test.tsx (not changed)"
        status: pass
    human_judgment: false
  - id: D3
    description: "A page with other places has one open part at a time, and a changed form is held"
    requirement: RES-11
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/use-open-part.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "The block of a conflict is named by its line, answers each choice, and waits without losing focus"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/conflict-block.test.tsx"
        status: pass
    human_judgment: false
  - id: D5
    description: "The unchanged parts of any answer stay the same objects"
    requirement: RES-02
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/known-parts.test.ts"
        status: pass
    human_judgment: false

duration: 24min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 07: The shared parts of a page with forms in place Summary

**`src/shared/page-parts` holds the one open part for any kind of place, the answer that comes into sight, the block of a
conflict, the element that keeps its place and the parts that keep a press cheap; the library page works through it
unchanged**

The requirements in the frontmatter are the ones this plan works for. None is finished by it: later plans of the phase
declare both, so neither is ticked.

## Performance

- **Duration:** 24 min
- **Started:** 2027-01-02T10:38:39Z
- **Completed:** 2027-01-02T11:02Z
- **Tasks:** 3
- **Files:** the 46 paths of the plan and no other

## Accomplishments

- The library page uses the new module for focus, sight, conflict, the open part and the cheap press.
- `useOpenPart<Place>()` works with any object as a place. No type assertion was needed.
- Each moved part with a test of its own has a small test on something no feature has: a recipe or a shelf.

## Task Commits

1. **Task 1: focus, sight, conflict** - `909b3e8a` (refactor)
2. **Task 2: one open part, for any kind of place** - `27c3e7e3` (refactor)
3. **Task 3: the parts that keep a press cheap** - `c73a3bd9` (refactor)

## The tests

| Older test | Now in `src/features/library/` | Calls before | Calls after | What its diff holds |
|------------|--------------------------------|--------------|-------------|---------------------|
| `conflict-block.test.tsx` | `library-conflict.test.tsx` | 17 | 17 | nothing |
| `use-open-part.test.tsx` | `library-open-part.test.tsx` | 6 | 6 | the import and the name of one type |
| `known-parts.test.ts` | `library-known-parts.test.ts` | 4 | 4 | one import |

New cases: 4 for the block of a conflict, 3 for the open part, 2 for the known parts.

| Check | Result |
|-------|--------|
| Whole component suite before the plan | 138 files, 3793 passed |
| Whole component suite after the last edit | 141 files, 3802 passed (3793 and the 9 new cases) |
| `drawn-items.test.tsx` | passed, not changed |
| Type check, lint of both folders, Prettier on `src` | passed |
| `pnpm run duplication` | 0 clones |
| `check:file-names`, `check:suppressions`, `check:matrix` | passed |

The browser tests were not run: another plan of the wave owns their ports.

## Decisions Made

- `OpenPart<Place>` adds `spot` (`add`, `edit` or `delete`) to the place. A place of another page says only which item it
  means.
- `LibraryOpenPart` and `LibraryOpenPartState` stand in `library-page.ts`.
- `WaitingPage` is exported, because the props of `WaitingPart` and the argument of `useIsWaiting` have it.
- The comments of `keepInPlace`, `useOpenPart`, `useKnownParts` and `WaitingPart` spoke of the library page or of a form
  only. They speak of any page now.

## Deviations from Plan

None in the code. The plan counted 5 calls in `use-open-part.test.tsx`; there were 6 before the first move, and there are
6 now.

## Issues Encountered

- The first draft of `use-open-part.test.tsx` had two copies of six lines or more. Its steps were shared before the commit.

## For the owner

Nothing.

## Next Phase Readiness

- Import from `@/shared/page-parts`: `isFocusWith`, `bringIntoSight`, `useAnswerInSight`, `keepInPlace`, `ConflictBlock`,
  `useOpenPart`, `useNewest`, `useKnownParts`, `withKnownParts`, `useIsWaiting`, `WaitingPart`, and the types
  `ConflictBlockProps`, `ConflictChoice`, `OpenForm`, `OpenPart`, `OpenPartState`, `WaitingPage`, `WaitingPartProps`.
- Plan 13: the guard can be `useLeavingGuard = <Place extends object>(openPart: OpenPartState<Place>)`. The app's
  `docs/README.md` still names the moved files as files of the library (`known-parts.ts`, `waiting-part.tsx`,
  `use-open-part.ts`, `conflict-block.tsx`, `answer-in-sight.ts`, `keep-form-in-place.ts`), as the plan left it.
- Plan 22: the place has to be an object, such as `{ id: string }`, and the part adds its `spot`. A bare string does not
  compile.
- `ConflictBlock` takes its three texts from the namespace `library`. A page that needs other words has to give the block
  its texts first.
- The buttons of `ConflictBlock` only look unavailable while a request runs. A press still calls the choice, so the page
  has to do nothing then, as the library does.

## Self-Check: PASSED

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
