---
phase: 03-google-sign-in
plan: 14
subsystem: ui
tags: [react, tanstack-router, vitest, playwright, css-modules, google-sign-in]
status: complete

# Dependency graph
requires:
  - phase: 03-google-sign-in
    provides: "plan 11 - the callback of the server, which sends the browser to /sign-in with the search value google and one of the result codes, the return address first"
  - phase: 03-google-sign-in
    provides: "plan 12 - GoogleBlock on /sign-in, SignInScreen with the prop returnTo, the browser step passStandIn and the constants standInPage and continueWithGoogle in e2e/account.ts"
  - phase: 03-google-sign-in
    provides: "plan 05 - the texts googleResult.* of the account translation files, in both languages"
provides:
  - google-result.ts - the six result codes (googleResultCodes, GoogleResultCode), the codes of each page (readGoogleResult) and the text key and look of each code (googleResultLook)
  - GoogleNotice, the page notice of the sign-in page, with the props value and onRead
  - SignInScreen with the optional props google and onGoogleRead
  - The route /sign-in keeps the search value google beside returnTo and removes it with a replacing move after the notice has read it
  - The browser step continueWithGoogleAs and the constant googleResultTexts in e2e/account.ts
  - e2e/google-sign-in.spec.ts, the browser proof of success criterion 5 of the phase, on Chromium and WebKit
affects: [03-16, 03-18, 03-19, 03-24]

# Actuals - chars/4 over the realized diff (67,650 characters)
actuals:
  tokens: 16900
  tasks: 3
  commits: 7
plan_head_before: 3c7345f166f8120bbf8fd56a63148ec717bc47b3
plan_head_after: 4d6c5ff7d97a4be27dd5bc2fb289e30b73265d39

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A text that must not be part of the first paint is written by an effect that waits two animation frames and gives the wait up in its cleanup; the lint rules refuse a state change made directly in an effect"
    - "A search value that is a one-time message is read by the page and removed by the route with a replacing move that names every search value it keeps"
    - "A part that adds a status element to a page is mounted only from the first value on, so a page that never had a value keeps the status elements it had"

key-files:
  created:
    - src/frontend/user-app/src/features/account/google-result.ts
    - src/frontend/user-app/src/features/account/google-result.test.ts
    - src/frontend/user-app/src/features/account/google-notice.tsx
    - src/frontend/user-app/src/features/account/google-notice.module.css
    - src/frontend/user-app/src/features/account/google-notice.test.tsx
    - src/frontend/user-app/src/app/google-result-search.test.tsx
    - src/frontend/user-app/e2e/google-sign-in.spec.ts
  modified:
    - src/frontend/user-app/src/features/account/sign-in-screen.tsx
    - src/frontend/user-app/src/features/account/sign-in-screen.test.tsx
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/e2e/account.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The notice writes its text two animation frames after its effect ran, because the lint rules of the app refuse a state change made directly in an effect. The first frame comes before the paint of the first render and the second one after it."
  - "The sign-in screen mounts the notice only from the first google value on. A page that never held a value keeps exactly two status elements, which the guard test of plan 12 expects and which this plan must leave unchanged."
  - "The step of a whole trip to Google is named continueWithGoogleAs, because continueWithGoogle is already the constant with the name of the button and two specs outside this plan import it."
  - "A google value that is no text, such as a number, is kept by the route as an empty text, so the page reads it and removes it like every unknown value."
  - "The notice does not wait for the answer of the session request. A signed-in user who opens /sign-in with a result may see the text for a moment while the session request runs, as that user sees the sign-in form for that moment; the guard then moves on and no text is left."

patterns-established:
  - "An address test opens the app with a history of its own (earlier entries, then the address) and reads router.history.location.href, so a replacing move is proved with Back and Forward"
  - "A browser test that expects no late text waits for three animation frames of the page instead of a fixed time"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The app's six result codes are the six names the contract project pins; each page reads its own four codes and nothing else"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-result.test.ts#the codes of the app are exactly the six names the contract project pins"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-result.test.ts#the sign-in page reads its code %s"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-result.test.ts#the sign-in page does not read %s, a code of the account page"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-result.test.ts#the account page reads its code %s"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-result.test.ts#the account page does not read %s, a code of the sign-in page"
        status: pass
    human_judgment: false
  - id: D2
    description: "One of four texts: a cancel with the muted dot in the status element that was in the first render, three problems as an alert added after the first render, with no trace id line"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-notice.test.tsx#a cancel is written after the first render into the status element that was there"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-notice.test.tsx#%s is an alert added after the first render, with no trace id line"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-notice.test.tsx#mounted twice, as the development build mounts a part, the notice writes its text once"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-notice.test.tsx#the text of %s follows a change of the language"
        status: pass
    human_judgment: true
    rationale: "The tones and the order are measured by the tests, but nobody has looked at the page with a notice on it, and the wording of the four texts is a draft."
  - id: D3
    description: "No text and no room taken without a value, with an unknown one or with one of another page; such a value is removed from the address; a value is never rendered"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-notice.test.tsx#without a value the notice is one empty status element, takes no room and reads nothing"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#$name shows nothing and is removed from the address"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#an unknown value beside a return address leaves the return address alone"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/sign-in-screen.test.tsx#without a result of a trip the page holds no notice: the form is 24 px under the title"
        status: pass
    human_judgment: false
  - id: D4
    description: "The route shows the text and removes the value with a replacing move; returnTo stays and is followed after a sign-in; Back and Forward show no result again"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#a refusal in the address is an alert above the first field, and the value leaves the address"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#a cancel keeps the return address, is no alert, and a sign-in then moves to the page to return to"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#the value is removed with a replacing move: Back leaves the page, and no entry holds the value"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-sign-in.spec.ts#a reload does not show the result again"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-sign-in.spec.ts#the return address survives a refused trip"
        status: pass
    human_judgment: false
  - id: D5
    description: "The notice stands 16 px under the title and 24 px above the form, wraps inside 560 px, stays until the page is left and moves no focus"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/sign-in-screen.test.tsx#a refused trip is an alert outside the form, 16 px under the title and 24 px above the form"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/sign-in-screen.test.tsx#the notice stays while the visitor types and is refused, and the form's message is in the form"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-notice.test.tsx#in a wide window the notice is 560 px wide, and its longest text wraps inside it"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-notice.test.tsx#at 320 px in Spanish the longest text wraps, nothing is cut and nothing forces a sideways scroll"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#a result that arrives while the page is open is shown too, and focus stays in the field"
        status: pass
    human_judgment: true
    rationale: "The distances and the widths are measured, but the look of the notice above the form was judged by nobody."
  - id: D6
    description: "A signed-in user on /sign-in with a result is moved on by the guard and no text is left; a visitor sent from /account to /sign-in loses the value; the guards are unchanged"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#a signed-in user with a result in the address is moved on $name, and no text is shown"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#a visitor who opens /account with a result is on the sign-in page with no value and no text"
        status: pass
      - kind: automated_ui
        ref: "src/app/session-guards.test.tsx (the whole file, unchanged)"
        status: pass
    human_judgment: false
  - id: D7
    description: "Success criterion 5 in a browser on the real backend: a Google sign-in with the address of an existing account does not open it, the password still does, an address Google does not verify makes no account, and a cancel shows its notice"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "e2e/google-sign-in.spec.ts#a Google sign-in with the address of an existing account does not open it"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-sign-in.spec.ts#after that refusal the password still opens the account"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-sign-in.spec.ts#a Google account whose address Google does not verify makes no account"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-sign-in.spec.ts#a cancel at the provider shows the cancelled notice"
        status: pass
    human_judgment: false

# Metrics
duration: 30min
completed: 2027-01-01
---

# Phase 3 Plan 14: The result of a trip to Google on the sign-in page Summary

**The sign-in page shows how a trip to Google ended with one of four fixed texts, written after the first paint by a
page notice above the form, and the route removes the `google` value from the address with a replacing move that
keeps `returnTo`; six browser tests prove on the real backend that a refused trip opens no account.**

## Performance

- **Duration:** 30 min
- **Started:** 2027-01-01T01:52:57Z
- **Completed:** 2027-01-01T02:23:00Z
- **Tasks:** 3 of 3
- **Files:** 7 created, 5 modified

## Accomplishments

- `google-result.ts` holds the six result codes as plain data, with `satisfies` tables for the codes of each page
  and for the text key and the look of each code, so a new code fails the type check until it has both.
  `readGoogleResult` only compares the value with the fixed names.
- `GoogleNotice` is built on the shared `FormMessage`. Its first render is one empty status element. A cancel is
  written into that element with the muted dot; a failed sign-in, an address that is not verified and an account
  that exists are each an alert. The value of the address is never rendered (threat T-03-54).
- The route `/sign-in` keeps the `google` value, hands it to the screen, and after the notice has read it moves
  to `/sign-in` with its `returnTo`, without the value, with `replace`. No guard was changed.
- `e2e/google-sign-in.spec.ts` presses the page of the stand-in to its end for the first time in the phase: six
  tests, green on Chromium and WebKit, two runs.

## Task Commits

1. **Task 1: The result codes and the page notice** - `08a7f2c` (test, RED), `47045f2` (feat, GREEN)
2. **Task 2: The sign-in route reads the value, shows the notice and removes the value** - `e0c5a00` (test, RED),
   `93041cf` (feat, GREEN), `a23982b` (refactor)
3. **Task 3: Success criterion 5 in a browser** - `6236e06` (test), `4d6c5ff` (docs, one comment of the spec)

## RED evidence

Each RED run wrote a JUnit report, and the evidence check of the planning tool answered `RED_EVIDENCE_OK` with the
reason `target_test_failed` for each of the five records. The reports are kept outside the history, in a folder
that ignores itself (`.gsd/tdd-evidence/03-14/`).

| Task | Run | Result | Target test | Why it failed |
|------|-----|--------|-------------|---------------|
| 1 | two test files, 53 tests | 16 passed, 37 failed | "the codes of the app are exactly the six names the contract project pins" | the list was empty |
| 1 | same run | same | "a cancel is written after the first render into the status element that was there, with the muted tone" | the notice rendered nothing, so the first render held no status element |
| 2 | two test files, 57 tests | 38 passed, 19 failed | "a refusal in the address is an alert above the first field, and the value leaves the address" | no alert on the page |
| 2 | same run | same | "an unknown value shows nothing and is removed from the address" | the address was still `/sign-in?google=nonsense` |
| 2 | same run | same | "a refused trip is an alert outside the form, 16 px under the title and 24 px above the form" | no alert on the page |

What the RED runs do not prove:

- In Task 1 the two new modules existed in the RED commit as parts that do nothing, so that the test files load;
  an import of a file that does not exist is no valid RED. Most tests of the notice failed at the same first step,
  the missing status element of the first render, so each later expectation is proved by the GREEN run only.
- In Task 2 three tests of the new address file passed in the RED run already: the two rows of "a signed-in user
  with a result in the address is moved on" and "a visitor who opens /account with a result". The guards dropped
  the value before this plan, because their moves carry no `google` value. These tests pin that and did not go
  from red to green.

Changes of a test file after its RED commit, none of which weakens a check:

- The GREEN commit of Task 1 shortened one test name (it lost ", with the muted tone"; the tone is still
  expected in the test) and joined one Spanish text from two parts, both for the line length rule.
- The refactor commit of Task 2 removed six repeated blocks the duplication check found. In the address tests the
  texts are split at other places, the title is found by a helper of the file, the sign-in is sent with a press on
  the button instead of the Enter key, and the "no status text" check reads `[role='status']:not(:empty)`. The two
  language tests of the notice share one step.

## Files Created/Modified

- `src/frontend/user-app/src/features/account/google-result.ts` - the codes, the codes of each page, the looks
- `src/frontend/user-app/src/features/account/google-result.test.ts` - 26 tests
- `src/frontend/user-app/src/features/account/google-notice.tsx` - the page notice
- `src/frontend/user-app/src/features/account/google-notice.module.css` - the width limit of 560 px
- `src/frontend/user-app/src/features/account/google-notice.test.tsx` - 27 tests
- `src/frontend/user-app/src/features/account/sign-in-screen.tsx` - the props `google` and `onGoogleRead`, the
  notice between the title and the form
- `src/frontend/user-app/src/features/account/sign-in-screen.test.tsx` - six new tests of the notice on the screen
- `src/frontend/user-app/src/app/router.tsx` - the search value `google` and the move that removes it
- `src/frontend/user-app/src/app/google-result-search.test.tsx` - 17 tests of the address
- `src/frontend/user-app/e2e/account.ts` - `googleResultTexts` and `continueWithGoogleAs`
- `src/frontend/user-app/e2e/google-sign-in.spec.ts` - six browser tests
- `src/frontend/user-app/docs/README.md` - the result codes, the notice, the new step and the new spec

`src/features/account/index.ts` is in the plan's list and was not changed: the router needed no new name of the
feature.

## Decisions Made

See `key-decisions` in the frontmatter. Two more small ones:

- The alert key of a problem is the place of its code in the list of codes, so another problem is a new alert
  element.
- The 16 px under the title is the top distance the shared `FormMessage` gives a filled message, and the 24 px
  above the first field is the top distance of the form. The module CSS of the notice sets only the width limit,
  so an empty notice takes no room. The value 560 px is written as a number, as the other width limits of the
  feature are.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The lint rules refuse a state change made directly in an effect**
- **Found during:** Task 1, GREEN
- **Issue:** The plan says the state of the notice is "set in an effect that runs after the first paint". Two lint
  rules of the app (`react-hooks/set-state-in-effect` and `@eslint-react/set-state-in-effect`) fail on that, also
  through an effect event.
- **Fix:** The effect starts a wait of two animation frames and writes the state in the second one; its cleanup
  gives the wait up. No rule was switched off. The text is written after a paint that did not hold it, which is
  what the plan asks for. A page in a hidden tab writes its text, and removes the value, when the tab is shown.
- **Files modified:** `src/features/account/google-notice.tsx`
- **Commit:** `47045f2`

**2. [Rule 1 - Bug] The duplication check found six repeated blocks in the new tests**
- **Found during:** Task 2, the verify command
- **Issue:** `pnpm run duplication` failed: five blocks of the new address test file repeated blocks of other test
  files, and the notice test file of Task 1 repeated one block of its own.
- **Fix:** The tests were rewritten so nothing repeats; every expectation is kept. The check then found no clone.
- **Files modified:** `src/app/google-result-search.test.tsx`, `src/features/account/google-notice.test.tsx`
- **Commit:** `a23982b`. The commit before it, `93041cf`, does not pass the duplication check on its own.

### Other differences

- **The name of the browser step.** The plan names the step `continueWithGoogle(page, options)`. That name is
  already the constant with the name of the button in `e2e/account.ts`, and `google-start.spec.ts` and
  `keyboard.spec.ts`, which are outside this plan's list, import it. The step is `continueWithGoogleAs(page,
  answer)`; the constant is unchanged.
- **Where the notice is mounted.** The plan says the screen renders `GoogleNotice` between the title and the form.
  It does, but only from the first `google` value on. An always mounted notice adds a third empty status element
  to `/sign-in`, and the last test of `session-guards.test.tsx`, which must pass unchanged, expects exactly two.
  With a value in the address the notice is in the first render with its status element empty, as the UI
  contract asks.
- **The first browser test has no `signOut` step.** The plan lists `makeVerifiedAccount`, then `signOut`. Nobody
  is signed in after `makeVerifiedAccount`, so the header has no "Sign out" button. The test asserts that the
  session is signed out instead.
- **The docs name the criterion in words.** The repository docs are tool-neutral, so the app docs say what the
  spec proves and do not cite the number of a success criterion of a phase.
- **One more commit.** `4d6c5ff` adds one sentence to a comment of the spec, which names `passStandIn`. The verify
  command of Task 3 was run again after it.
- **The cross-phase defect ledger was not written.** `.planning/WINDOWS.md` is a shared file outside this plan's
  list, and another plan of the wave runs at the same time. This plan leaves no stub, no skipped test and no
  verify command that was not run.

## Checks run, on the final tree

| Check | Result |
|-------|--------|
| `pnpm run typecheck` (three projects) | pass |
| `eslint --max-warnings 0 src/features/account src/app` | pass |
| `eslint --max-warnings 0 e2e` | pass |
| `vitest run --project component` on `google-result.test.ts` and `google-notice.test.tsx` | 53 of 53 pass |
| `vitest run --project component` on `sign-in-screen.test.tsx`, `google-result-search.test.tsx` and `session-guards.test.tsx` | 86 of 86 pass |
| `pnpm run check:translations` | pass |
| `pnpm run duplication` | pass, no clone |
| `prettier --check docs`, and of every changed file | pass |
| `playwright test e2e/google-sign-in.spec.ts e2e/google-start.spec.ts --project=chromium --project=webkit` | 16 of 16 pass, in two runs |

Not run, as the rules of the run say: the whole component suite, `pnpm check`, `pnpm check:full`, the whole e2e
suite, Firefox, and every backend check.

`session-guards.tsx`, `return-path.ts`, `session-guards.test.tsx` and `e2e/fixtures.ts` are unchanged. The ports
5081 and 5174 were free before and after each browser run; the test runner stopped the backend and the dev
server it started.

## The first trip through the stand-in's page in a browser

`passStandIn` was written by plan 12 and first pressed here. It worked as written on Chromium and on WebKit: the
title, the address field, the box of the verified address, "Continue" and "Cancel". The callback of plan 11
answered as its notes say: a refusal leads to `/sign-in?google=<code>`, with `returnTo` first when the trip began
with one. No test made a request to another origin.

## Issues Encountered

None beside the two fixed above.

## Known limits

- A signed-in user who opens `/sign-in?google=<code>` may see the text for a moment while the session request
  runs, as that user sees the sign-in form for that moment. The guard then moves on and no text is left; the tests
  prove the end, not the moment.
- The notice writes on an animation frame, so a page in a hidden tab writes its text when the tab is shown.

## For the owner

Nothing to do. The wording of the four texts is a draft (`.planning/QUESTIONS.md`, entry 71). Nobody has looked at
the sign-in page with a notice on it: the look is measured by tests only.

## User Setup Required

None.

## Known Stubs

None.

## Notes for later plans

- The step of a whole trip is `continueWithGoogleAs(page, answer)` in `e2e/account.ts`. `continueWithGoogle` is
  still the name of the button. Plans that name `continueWithGoogle` as a step (16, 18, 19, 24) use
  `continueWithGoogleAs`.
- `googleResultTexts` in `e2e/account.ts` holds the four English texts of the sign-in page. The two texts of the
  account page (`google-in-use`, `connected`) are not in it yet.
- `readGoogleResult(value, "account")` and the looks of `google-in-use` and `connected` are built and tested, and
  nothing uses them yet. `GoogleNotice` reads the codes of the sign-in page only; the account page needs its own
  use of `readGoogleResult`, and its own removal of the value: the route `/account` has no search values yet.
- `SignInScreen` takes `google` and `onGoogleRead`. A test that renders the screen with a value finds three status
  elements on the page, and two without one.
- A part that writes a text after the first paint cannot set its state directly in an effect: the lint rules fail.
  `google-notice.tsx` shows the accepted form, a wait of two animation frames with a cleanup.
- The duplication check counts test files. The helper `openApp` of the app tests, the pair of lines that fills the
  sign-in form and sends it, and a copied table of texts are each enough for a clone of six lines.

## Next Phase Readiness

The sign-in half of the results is done. The account page still shows nothing for `google-in-use` and `connected`:
the plans of the connect flow build that on `google-result.ts`.

## Self-Check: PASSED

- The seven created files exist.
- The seven commits `08a7f2c`, `47045f2`, `e0c5a00`, `93041cf`, `a23982b`, `6236e06` and `4d6c5ff` are in the
  history of the branch.
- `git rev-list --count 3c7345f..HEAD` answered 7 before this summary was committed.
