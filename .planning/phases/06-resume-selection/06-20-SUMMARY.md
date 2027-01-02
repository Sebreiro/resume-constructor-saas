---
phase: 06-resume-selection
plan: 20
subsystem: ui
tags: [react, sticky, scroll, focus, accessibility, i18n, css-modules]

requires:
  - phase: 06-resume-selection
    provides: "`ChoicesPart` and `pressTexts` (plan 17), `ContentArea` (plan 12), the region, the section links and the helpers of a page (plan 13), the queue of the changes (plan 06)"
provides:
  - "`ComposerFrame`: the page of one resume from given values, or a node in the place of the resume"
  - "`SaveBar`: what is saved, in each phase of the queue, with the links to the choices and the content"
  - "`useBarInPlace` and `usePressInPlace`: nothing jumps and nothing with focus is covered"
  - "`useJoinedAnnouncements` and `usePressAnnouncements`: what quick presses did, said in one go"
  - "`composerSections`: the addresses and headings of the sections in the order of the resume"
affects: [06-22, 06-23, 06-24]

actuals:
  tokens: 21622
  tasks: 3
  commits: 5
plan_head_before: ef3dd9b99525dedb95ed2d750a0008ea4b0dc345
plan_head_after: c47ea84cfb3b109926f51fbc7de1df2d85558e3d

tech-stack:
  added: []
  patterns:
    - "A small class component measures the page right before React changes it (`getSnapshotBeforeUpdate`)"
    - "The room of a sticky bar is read back from `scroll-padding-top`, so the code and the browser use one number"

key-files:
  created:
    - src/frontend/user-app/src/features/resumes/composer-frame.tsx
    - src/frontend/user-app/src/features/resumes/composer-frame.module.css
    - src/frontend/user-app/src/features/resumes/composer-frame.test.tsx
    - src/frontend/user-app/src/features/resumes/composer-sections.ts
    - src/frontend/user-app/src/features/resumes/save-bar.tsx
    - src/frontend/user-app/src/features/resumes/save-bar.module.css
    - src/frontend/user-app/src/features/resumes/save-bar.test.tsx
    - src/frontend/user-app/src/features/resumes/use-bar-in-place.ts
    - src/frontend/user-app/src/features/resumes/use-bar-in-place.test.tsx
    - src/frontend/user-app/src/features/resumes/use-press-in-place.ts
    - src/frontend/user-app/src/features/resumes/use-joined-announcements.ts
    - src/frontend/user-app/src/features/resumes/use-joined-announcements.test.tsx
  modified: []

key-decisions:
  - "The page is measured right before React changes it and not at the press, so a value from elsewhere is handled too"
  - "The place of a pressed control is remembered from press to press, because the page scrolls by whole pixels"
  - "The texts of a press are taken when the choices change, so a press that changes nothing leaves the region alone"
  - "`SaveBar` describes the part of the queue state it reads by itself, because `@/api` does not export that type yet"

patterns-established:
  - "A text of the page goes into the same queue as the texts of the presses, through `announceRef`"

requirements-completed: [RES-01, RES-02, RES-12]

coverage:
  - id: D1
    description: "A press changes the choices, the content and the bar of one page; the title keeps its element and focus"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "src/features/resumes/composer-frame.test.tsx"
        status: pass
      - kind: integration
        ref: "src/features/resumes/save-bar.test.tsx"
        status: pass
    human_judgment: false
  - id: D2
    description: "A pressed button stays in its place with focus, also past 200 items; no row moves with the bar"
    requirement: RES-02
    verification:
      - kind: integration
        ref: "src/features/resumes/composer-frame.test.tsx"
        status: pass
      - kind: integration
        ref: "src/features/resumes/use-bar-in-place.test.tsx"
        status: pass
    human_judgment: false
  - id: D3
    description: "Quick presses are said half a second after the last one, at most three texts, and none that is untrue"
    requirement: RES-12
    verification:
      - kind: integration
        ref: "src/features/resumes/use-joined-announcements.test.tsx"
        status: pass
      - kind: integration
        ref: "src/features/resumes/composer-frame.test.tsx"
        status: pass
    human_judgment: false

duration: 70min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 20: The frame of the composer Summary

**Choices, content and a sticky bar with the saving line in one page that never jumps under the pointer, never covers
what has focus, and says what quick presses did in one text**

## Accomplishments

- The title, the region, the sentence and both links are the same elements while the page waits, fails and is loaded.
- The bar has a look for each phase of the queue. A new phase without one does not compile.
- When the bar gets higher or lower, the rows stay where they are, unless the control with focus would be covered.
- A pressed button stays in its place to one pixel, also after twenty presses at one point and past 200 items.
- A control with focus that is gone gives focus to its checkbox, else its section, else "Choose items".
- Texts wait half a second, are joined, and leave when a later press or a failure makes them untrue.

## Task Commits

1. **Task 1: frame, bar, grid, links** - `7f0cd606` (feat)
2. **Task 2: nothing jumps, nothing is covered** - `22fb891c` (test), `2a1c6ffc` (feat)
3. **Task 3: what is said after quick presses** - `b13ef96d` (test), `c47ea84c` (feat)

## Checks

| Check | Result |
|-------|--------|
| Whole component suite, Chromium, after the last edit | 168 files, 4254 tests pass |
| The four test files of this plan in WebKit | 96 pass, 1 fails: it walks through links with Tab, and WebKit leaves links out there. One test helper was changed after this run |
| Typecheck, ESLint on `features/resumes`, Prettier on `src`, translations | pass |
| Duplication | 0 clones |
| Look at 320, 360 and 1200 px | seen on pictures; the pictures are not committed |

Firefox was not run here.

## How the tests were proved

- Task 1: the code was written before the first run, and all its tests passed at once. They are proved by 15 mutants.
  One survived at first (a line of the bar that is too wide at 320 px); the test now measures the inside of the bar too.
- Task 2: 14 tests of the frame were seen failing before the code was connected. `use-bar-in-place.test.tsx` was written
  after its hook, so mutants prove it.
- Task 2, place in the window: with `overflow-anchor` taken out, both tests of the growing bar fail. With the scroll after
  a press taken out, seven tests fail, among them all four moves.
- Task 3: 19 tests were seen failing against an empty hook. 18 mutants were killed.
- Of 27 mutants for Task 2, five survived at first. Four got a test. The fifth was a condition that nothing needs, and the
  code is simpler now.

## What is announced, and its tests

| Event | Case |
|-------|------|
| A tick of a single item | `press-texts.test.ts`, "a tick of a single item"; `composer-frame.test.tsx`, "a tick of a single item says nothing …" |
| The first tick of a parent | `press-texts.test.ts`, "the first tick of a parent" |
| A tick that ticks its parents | `press-texts.test.ts`, "a tick that ticks its parents" |
| A ticked item that is not shown | `press-texts.test.ts`, "a ticked item that is not shown" |
| A parent taken out | `press-texts.test.ts`, "a parent that is taken out"; `composer-frame.test.tsx`, "what quick presses did is said together …" |
| The last shown child taken out | `press-texts.test.ts`, "the last shown child that is taken out" |
| "Leave out" | `press-texts.test.ts`, "a new item that is left out" |
| "Leave out all new items" | `press-texts.test.ts`, "all new items that are left out" |
| A move | `press-texts.test.ts`, the cases of moves; `composer-frame.test.tsx`, "a move is said half a second …" |
| "Saving…" and "All changes are saved." | `save-bar.test.tsx`, "in the phase …" (no live region); `composer-frame.test.tsx`, "the rest after a press is not said" |
| A failure, `404`, `409`, `429` | `save-bar.test.tsx`, "a second failure is a new alert …", "too many changes …"; `composer-frame.test.tsx`, "the phase … drops what waits" |
| "Try again" went well | `composer-frame.test.tsx`, "when Try again …" |
| Failed changes are sent again with a press | `composer-frame.test.tsx`, "a text of the page waits with the ones of the presses …"; the page of plan 23 gives the text |
| Something came from elsewhere | `composer-frame.test.tsx`, "a change elsewhere says nothing by itself" and the case above; the page of plan 23 gives the text |
| The resume does not exist; opening the composer | Focus on the title, which plan 23 gives; here "the title keeps its element and its focus …" |

## Decisions Made

- "Try again" and "Got it" empty the region as well, because they do something. "Try again" that waits does not.
- A press takes a waiting "All changes are saved." away, because it is not true any more.
- The list of waiting texts is dropped when a node takes the place of the resume.

## Deviations from Plan

**1. [Rule 3 - Blocking] The type of the queue state is not imported.** `src/api/index.ts` does not export
`ResumeChangeState` yet, and the file is not in the list of this plan. `SaveState` and `SaveOutcome` name the members that
the page reads. That a `ResumeChangeState` fits is checked by the compiler once plan 23 hands it over.

**2. [Rule 1 - Bug] `keepInPlace` is not used for the presses.** The page scrolls by whole pixels, and `keepInPlace`
measures anew at each press. So the halves added up: 1.4 px after three presses, and a button would have left the pointer.
`usePressInPlace` does the same step itself and remembers the first place.

**3. `save-bar.module.css` needed no change in Task 2.** The half window was in it from Task 1.

No file outside the list of the plan was changed.

## Issues Encountered

None open.

## For the owner

Nothing.

## Notes for later plans

- **Plan 23:** give `choices` as the same object as long as it is equal. Another object counts as a change of the page: it
  is measured, and the place of the first choice is kept.
- **Plan 23:** `useSectionAddress` holds the section with focus in place by its own observer. It can work against
  `usePressInPlace` when rows come in above it. Test both together on the real page.
- **Plan 23:** say `announce.sentAgain` and `announce.elsewhere` through `announceRef`. The same text twice within half a
  second is said once. The frame says everything else by itself.
- **Plan 23:** sections for the address are `composerSections(...)` and the two regions `choices` and `content`.
- **Plan 23:** the title and the two links come from the frame, so those of `ComposerScreen` go. The docs entry also comes
  with that plan.
- **Plan 23:** measure the speed again. The page now reads the place of each checkbox once per change of the choices; this
  was not measured with 2,000 items.
- **Plans 22 and 23:** a test that opens `/resumes/one` with `renderScreen` and draws links to it logs a warning about two
  routes. The path `/resumes/$resumeId` with the id `$resumeId` has one route and no warning.
- **Plan 22:** nothing here is for the list of the resumes.

## Self-Check: PASSED

The twelve created files exist, and the five commits are in the history of the branch.
