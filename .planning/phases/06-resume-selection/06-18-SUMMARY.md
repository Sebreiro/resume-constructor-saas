---
phase: 06-resume-selection
plan: 18
subsystem: ui
tags: [react, tanstack-router, return-address, session-guard, header, playwright]

requires:
  - phase: 06-resume-selection
    provides: "The resume module and its lint ban (03), the texts of the resumes (04), the README of the app (13), the browser ports (14)"
provides:
  - "The routes /resumes and /resumes/$resumeId behind the session guard"
  - "safeReturnTarget and ReturnTarget in src/app/return-path.ts: a return address may name one resume"
  - "The link Resumes as the first account item of the header"
  - "ResumesScreen and ComposerScreen, exported by src/features/resumes/index.ts"
  - "resumes-test-page.tsx and composer-test-page.tsx as names of files for the tests in the lint, both type checks, the coverage and the rule matrix"
affects: [06-17, 06-20, 06-22, 06-23, 06-25, 06-26]

actuals:
  tokens: 11661
  tasks: 2
  commits: 2
plan_head_before: 4af77c4466ce675c880aa982d1c63f61dfa14899
plan_head_after: 62fae049483420d6e161263973034ed674f47e5a

tech-stack:
  added: []
  patterns:
    - "A return address is a route of the router with its parameter, never a free address"
    - "A page with a parameter gives its screen the parameter as the React key"

key-files:
  created:
    - src/frontend/user-app/src/features/resumes/index.ts
    - src/frontend/user-app/src/features/resumes/resumes-screen.tsx
    - src/frontend/user-app/src/features/resumes/composer-screen.tsx
  modified:
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/src/app/return-path.ts
    - src/frontend/user-app/src/app/session-guards.tsx
    - src/frontend/user-app/src/app/account-nav.tsx
    - src/frontend/user-app/src/shared/testing/screen-harness.tsx
    - src/frontend/user-app/eslint.config.ts
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "The page after a sign-in without a return address stays /account here; plan 26 changes it with every test that waits there"
  - "The composer leaves out its sentence about ticks and moves, because the empty page has nothing to tick"
  - "The link to the list on the page of a resume compares the whole path, so it is not marked as the current page"
  - "The two exemptions of the test helpers are FX-42 and FX-43, because FX-41 was taken"

patterns-established:
  - "A new route with a parameter gets a pattern in return-path.ts; the test of the list names its route path as covered"

requirements-completed: [RES-01, RES-11]

coverage:
  - id: D1
    description: "A visitor who opens /resumes or one resume sees nothing of the page, signs in and is on the same address again"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/session-guards.test.tsx#a visitor on $address sees nothing of the page, signs in and is on it again, and 'Back' skips the sign-in page"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#a visitor who opens the address of a resume is brought back to it after signing in"
        status: pass
    human_judgment: false
  - id: D2
    description: "A return address leads only to a page of the app: a path of the list or one resume by a pattern with both ends fixed"
    requirement: RES-11
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/return-path.test.ts"
        status: pass
    human_judgment: false
  - id: D3
    description: "The header starts with Resumes for a signed-in user, marks it on both pages, and wraps at 320 px in both languages"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/account-nav.test.tsx"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/keyboard.spec.ts"
        status: pass
    human_judgment: false
  - id: D4
    description: "A move from one resume to another starts the page anew"
    requirement: RES-11
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/app.test.tsx#a move from one resume to another makes the screen anew, and a move on the page of one does not"
        status: pass
    human_judgment: false
  - id: D5
    description: "The two test helpers of the pages count as files for the tests before they are written"
    verification:
      - kind: other
        ref: "pnpm run check:matrix, and a trial file at each path in ESLint and in both type checks"
        status: pass
    human_judgment: false

duration: 65min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 18: The addresses of the resumes Summary

**Two guarded routes for the list and for one resume, a header link to them, and a return address that brings a visitor back to the same resume by a route with a parameter**

## Performance

- **Duration:** about 65 min, a good part of it repeats of slow browser cases
- **Completed:** 2027-01-02T13:15:00Z
- **Tasks:** 2
- **Files modified:** 24

## Accomplishments

- `/resumes` and `/resumes/{id}` are pages behind the session guard. A visitor signs in and is on the same address again, also after a reload, and "Back" does not return to the sign-in page.
- `safeReturnTarget` gives a route of the router and never a free address. The unit test has 37 refused values, each a named case; all ten forms of the plan are among them.
- The header of a signed-in user starts with "Resumes", in both languages. It is marked on the list and on the page of one resume.
- A move from one resume to another makes the screen anew. Without the `key` the test finds one screen where it wants three.
- The names of the two test helpers stand in all five places.

## Task Commits

1. **Task 1: a visitor opens one resume, signs in and is on it again** - `23855220` (feat)
2. **Task 2: the header in the built app, the names of the test helpers, the README** - `62fae049` (test)

## Checks

| Check | Result |
|-------|--------|
| Type check, ESLint on the files of the plan and on `e2e/`, Prettier | pass |
| Component tests in `src/app` | 272 of 272 |
| Whole component suite, after the last edit | 4078 of 4078 |
| `check:matrix`, `check:translations`, `duplication` (0 clones) | pass |
| Proof `testing-import.test.ts` | 4 of 4 |
| Five browser specs on Chromium and WebKit, four workers | 117 of 120; three WebKit cases ran into 30 s, see below |

**Trial of the five places.** A trial file at each of the two paths imported `@/shared/testing`. Before its name was listed ESLint reported the import (F-41), and the file was in the production type check only. Afterwards ESLint reported nothing, and the file was in the type check of the tests only. Both trial files are removed.

**Two proofs by taking the code away.** Without `key` in `ComposerPage` the test of the move fails. With the route of the composer outside the guard the test of the visitor fails.

**Specs that were not changed** and open a page of a signed-in user (`language`, `google-sign-in`, `google-sign-up`, `google-start`, `google-ways-in`, `password-reset`, `sign-up` and the other `library-*` specs) list no stop of the header; they press a link by its name. They were not run here. `library-keyboard` and `library-keyboard-sections` walk the list in `library-journey.ts` and were run.

## Decisions Made

- The page after a sign-in without a return address is still `/account`, as this plan says. Plan 26 makes it `/resumes` and owns the tests and specs that wait there.
- FX-42 and FX-43 are the exemptions of the helpers, because plan 03 took FX-41.
- The link "Back to your resumes" compares the whole path. Without that the router would mark it as the current page on the page of a resume, whose address begins with the one of the list.

## Deviations from Plan

**1. The composer does not show its sentence yet**
- **Reason:** "Tick what this resume shows. Each tick and each move is saved at once." promises what the empty page does not have, and the assignment of this plan asks that nothing promises more than the page shows. The plan wanted the sentence on both pages.
- **What stands there:** the title and the two links. Plan 23 adds `resumes:composer.sentence` together with the choices.

**2. [Rule 3 - Blocking] Two more tests list the items of the header**
- **Found during:** Task 1. `src/app/sign-out.test.tsx` and `src/app/session-at-opening.test.tsx` are not in the list of the plan, which allows such a file when the summary names it.
- **Fix:** "Resumes" joined both lists, in English and in Spanish. Nothing else changed there.
- **Committed in:** `23855220`

**Total deviations:** 2. **Impact on plan:** none on the routes, the exports or the props that later plans use.

## Issues Encountered

**Three WebKit cases run into the limit of 30 s on this machine.** They are the long walks: "both forms of an education entry" in `library-keyboard-sections.spec.ts`, and "Tab reads every item" and "each form of a stored item" in `library-keyboard.spec.ts`.

- The traces hold 970 to 1260 steps of about 40 to 55 ms each, with no step that hangs. Each case was stopped on its way, at another place.
- The processor was busy to 87 to 100 % with other work during every measurement.
- With a longer limit on the command line, for the measurement only, all three pass. "Tab reads every item" and "each form of a stored item" were measured in turns with and without the new link. In the three later rounds "Tab reads every item" took 38 to 44 s without it and 26 to 34 s with it, and "each form" 30 to 37 s without it and 27 to 50 s with it. In the first rounds it was the other way round (24 and 25 s without, 26 to 38 s with). So the spread comes from the machine, and no cost of the link can be seen in it.
- With the real limit and one worker each case passed at least once in six repeats: the education entry in two, the other two in one each. In the other repeats they ran into the limit again.
- No limit was raised and no test was changed. The three cases have to be run again on a quiet machine, or in the checks of the pull request.

## Known Stubs

- `resumes-screen.tsx` and `composer-screen.tsx` are empty frames on purpose: they ask for no data. Plan 22 fills the list and plan 23 the page of one resume. Until then the page of a resume opens for any id of the address.

## User Setup Required

None - no external service configuration required.

## For the owner

Nothing.

## Next Phase Readiness

- **Plan 22:** `ResumesScreen` is a `section` with the title and `list.sentence`. The sentence has no style of its own yet: the plan listed no stylesheet. Write the helper as `src/features/resumes/resumes-test-page.tsx`; no list needs a change.
- **Plan 23:** `ComposerScreen({ resumeId })` gets its `key` from the route. Add `composer.sentence`. Keep `activeOptions={{ exact: true }}` on the link to the list. `data-resume-id` is read by the test of the move in `app.test.tsx`. The helper is `src/features/resumes/composer-test-page.tsx`. The README has an entry for the two screens; the files of plans 12, 17 and 20 are still missing there.
- **Plan 26:** the default is `accountTarget` in `return-path.ts`, and the table in the root `README.md` does not name the two new addresses yet. `session.spec.ts` has its own check for the way back to a resume, which stays as it is.
- A visitor who opens the address of a resume in upper-case letters or with a slash at its end goes to the default page after the sign-in: the pattern refuses both on purpose.

## Self-Check: PASSED

The three created files exist, both commits are in the history, and the acceptance criteria of both tasks were checked. The one open point is the time of the three WebKit cases above.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
