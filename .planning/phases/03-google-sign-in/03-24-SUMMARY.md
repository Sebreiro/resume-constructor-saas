---
phase: 03-google-sign-in
plan: 24
subsystem: testing
tags: [playwright, keyboard, focus, accessibility, google-sign-in, narrow-window]
status: complete

# Dependency graph
requires:
  - phase: 03-google-sign-in
    provides: "plan 16 - the consent page /sign-up/google and the steps signUpWithGoogle and expectAccountPage"
  - phase: 03-google-sign-in
    provides: "plan 19 - both rows of the section 'Ways to sign in', connectGoogle and connectResultTexts"
provides:
  - e2e/google-keyboard.spec.ts, 17 browser tests of the keyboard, of focus and of the narrow window on the pages of this phase
  - The shared keyboard steps expectFocusOn, tabThrough, reachableStops and stopsThrough in e2e/account.ts
affects: [03-20]

# Actuals - chars/4 over the realized diff (25,946 bytes of git diff base..HEAD)
actuals:
  tokens: 6486
  tasks: 2
  commits: 2
plan_head_before: 2e45245738c332e4ec8cdd6caa654c7bc7027cc9
plan_head_after: 7d41ce3ea82bcc9d3c0c6d54ea86310084e29a81

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A page reached by a redirect is checked for a moved focus in two ways: the focused element is the body, and the first Tab stops on the first stop of the page"
    - "A press that must send nothing is followed by a request of the test itself (sessionStateOf), and then the list of requests is read: no fixed wait"

key-files:
  created:
    - src/frontend/user-app/e2e/google-keyboard.spec.ts
  modified:
    - src/frontend/user-app/e2e/account.ts

key-decisions:
  - "The steps of a keyboard walk are exported from e2e/account.ts. keyboard.spec.ts keeps its own copies, because the plan leaves that file unchanged."
  - "The narrow-window tests measure each page in English and in Spanish, because the plan's truth names either language."
  - "The account page is measured at 320 px in three states: Google only, password only, and both ways with the text of a connect."

patterns-established:
  - "A keyboard test walks with tabThrough over the stops that reachableStops leaves for the browser"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "Tab reaches 'Continue with Google' right after the submit button on the sign-in page and on the sign-up page, and Enter opens the page of the stand-in on the app's own origin; Enter in a field of the sign-in form starts no trip"
    requirement: ACCT-06
    verification:
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#on the sign-in page Tab reaches Continue with Google after the submit button, and Enter starts the trip"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#on the sign-up page Tab reaches Continue with Google after the submit button, and Enter starts the trip"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#Enter in a field of the sign-in form never starts a Google trip"
        status: pass
    human_judgment: false
  - id: D2
    description: "A Google sign-up with the keyboard alone, the tab order of the consent page, and Enter on the box without the tick: nothing sent, focus stays, a new alert each time"
    requirement: ACCT-06
    verification:
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#a Google sign-up with the keyboard alone"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the tab order of the consent page follows the reading order"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#Enter on the consent box without the tick sends nothing and shows a new alert each time"
        status: pass
    human_judgment: false
  - id: D3
    description: "The app moves no focus on a page reached by a redirect from the provider: the consent page, the sign-in page with a result, the account page after a connect"
    requirement: ACCT-06
    verification:
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#a Google sign-up with the keyboard alone"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the page after a refused trip moved no focus"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the page after a connect moved no focus"
        status: pass
    human_judgment: false
  - id: D4
    description: "The account page with the keyboard: Enter adds the password, focus goes to the heading after a change and a second Enter undoes nothing, the unavailable button is a tab stop that sends nothing, and the tab order follows the rows"
    requirement: ACCT-06
    verification:
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#Enter in the password field adds the password, and focus goes to the heading of the section"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#focus goes to the heading after Google is disconnected"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the unavailable button takes focus by Tab, and Enter on it sends nothing"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the tab order of the account page follows the rows"
        status: pass
    human_judgment: false
  - id: D5
    description: "No page of the phase scrolls sideways in a window 320 px wide, in English and in Spanish"
    requirement: ACCT-06
    verification:
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the sign-in page with a result does not scroll sideways at 320 px, in English and in Spanish"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the sign-up page does not scroll sideways at 320 px, in English and in Spanish"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the consent page does not scroll sideways at 320 px, in English and in Spanish"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the account page does not scroll sideways at 320 px, in English and in Spanish"
        status: pass
      - kind: e2e
        ref: "e2e/google-keyboard.spec.ts#the account page of a password account does not scroll sideways at 320 px, before and after a connect"
        status: pass
    human_judgment: false

# Metrics
duration: 7min
completed: 2027-01-01
---

# Phase 03 Plan 24: Keyboard, focus and narrow window Summary

**17 browser tests on the real backend with the stand-in provider prove the five keyboard rules of the design contract, that no redirect from the provider moves focus, and that no page of the phase scrolls sideways at 320 px**

## Performance

- **Duration:** 7 min
- **Started:** 2027-01-01T05:18:29Z
- **Completed:** 2027-01-01T05:25Z
- **Tasks:** 2
- **Files modified:** 2

## Accomplishments

- The Google sign-in and the Google sign-up are walked with Tab, Space and Enter, through the provider's page and
  back. The stand-in's own page is answered with the pointer, as the plan chose.
- On the account page, a password is added and Google is disconnected with the keyboard alone. Focus goes to the
  heading of the section, and a second Enter sends nothing (threat T-03-89).
- The consent page, the sign-in page with a result and the account page after a connect moved no focus.
- Four pages fit a window 320 px wide in both languages, the account page in three states.
- No fault of a screen was found, so no product file changed.

## Task Commits

1. **Task 1: The keyboard on the sign-in page, the sign-up page and the consent page** - `c15ec4e` (test)
2. **Task 2: The keyboard on the account page, and the narrow window** - `7d41ce3` (test)

## Files Created/Modified

- `src/frontend/user-app/e2e/google-keyboard.spec.ts` - the 17 tests and their stop lists
- `src/frontend/user-app/e2e/account.ts` - `expectFocusOn`, `tabThrough`, `reachableStops`, `stopsThrough`

## Checks

| Check | Result |
|-------|--------|
| `pnpm run typecheck` | passed, after each task |
| `pnpm exec eslint --max-warnings 0 e2e` | passed, after each task |
| `google-keyboard.spec.ts` on Chromium and WebKit, after task 1 | 14 of 14 |
| `google-keyboard.spec.ts` and the unchanged `keyboard.spec.ts` on Chromium and WebKit, after task 2 | 50 of 50, none skipped |

**The tests can fail.** One more run, on Chromium only, had three temporary faults in the product: buttons at least
330 px wide, a consent box that takes focus on open, and no focus on the heading after a change. Ten tests failed:
the five of the narrow window, the three of the consent page and the two of the heading. The three files were then
restored and nothing of it is committed. That run put no fault in the other seven tests' way, so it says nothing
about them.

## Decisions Made

See `key-decisions` above.

## Deviations from Plan

No automatic fix was needed. Three tests do more than the plan asks:

- The narrow-window tests also measure English, and the titles say so.
- One test more measures the account page of a password account, before and after a connect.
- The disconnect test also presses Enter a second time and sees no second request.

## Issues Encountered

None.

## Known limits

- WebKit on this machine does not stop on links with Tab, so the stops on links were walked in Chromium only. The
  reports carry the annotation "Tab stops on links".
- Firefox was not run: it does not launch on this machine. CI runs it.

## Follow-ups

- `e2e/keyboard.spec.ts` still has its own copies of `expectFocusOn`, `tabThrough`, `reachableStops` and
  `stopsThrough`. They can now be imported from `e2e/account.ts`. The plan asked for that file to pass unchanged.
- Plan 20 names `google-keyboard.spec.ts` and the four shared steps in the app's document.

## For the owner

Nothing to do.

## Next Phase Readiness

Ready for plan 03-20.

## Self-Check: PASSED

Both files exist, and both task commits are on this branch.

---
*Phase: 03-google-sign-in*
*Completed: 2027-01-01*
