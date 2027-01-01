---
phase: 03-google-sign-in
plan: 12
subsystem: ui
tags: [react, tanstack-query, vitest, playwright, css-modules, google-sign-in]
status: complete

# Dependency graph
requires:
  - phase: 03-google-sign-in
    provides: "plan 05 - leaveForProvider with useLeaveForProvider and LeaveForProviderContext, useFormRequest(page, progressKey), the texts google.or, google.continue and google.opening, the dev server forward of /dev/google-stand-in/"
  - phase: 03-google-sign-in
    provides: "plans 09 and 22 - the start route of the backend, the contract and the generated client and mock of googleStart"
  - phase: 03-google-sign-in
    provides: "plan 01 - the page of the local stand-in for Google sign-in, which the browser tests open"
provides:
  - useGoogleStart, the ninth account call of the api module, with the types GoogleStartRequestDto and GoogleStartResponseDto
  - The account mock of the Google start, with the fixed address mockProviderAddress
  - GoogleBlock, the word "or", the tonal button "Continue with Google" and its own message, on /sign-in and on /sign-up
  - SignInScreen with the optional prop returnTo, passed on from the route's search as it is
  - The browser step passStandIn, the constants standInPage and continueWithGoogle, and the exported appOrigin, in e2e/account.ts
  - e2e/google-start.spec.ts, the first browser proof of the phase on the real backend
affects: [03-14, 03-16, 03-18, 03-19]

# Actuals - chars/4 over the realized diff (93,751 characters)
actuals:
  tokens: 23400
  tasks: 3
  commits: 5
plan_head_before: f244f44b62048a18f604bcb5afc39e010be29303
plan_head_after: a4476114202188e869d0ab8e2eb46e278580c4cb

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A page with two requests holds one flag per request: each part of the page gets whether the other request runs, marks its button with aria-disabled and starts nothing meanwhile"
    - "A request that ends in leaving the app stays open on purpose: its promise waits for a pageshow event with persisted true, so the waiting look stays until the page is gone and ends when the browser shows the page again from its history"
    - "A second group of controls with its own status element sits outside the form element, so a test finds the status of the form inside the form"

key-files:
  created:
    - src/frontend/user-app/src/features/account/google-block.tsx
    - src/frontend/user-app/src/features/account/google-block.module.css
    - src/frontend/user-app/src/features/account/google-block.test.tsx
    - src/frontend/user-app/e2e/google-start.spec.ts
  modified:
    - src/frontend/user-app/src/api/account-calls.ts
    - src/frontend/user-app/src/api/account-calls.test.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.test.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/features/account/sign-in-screen.tsx
    - src/frontend/user-app/src/features/account/sign-in-screen.test.tsx
    - src/frontend/user-app/src/features/account/sign-up-form.tsx
    - src/frontend/user-app/src/features/account/sign-up-screen.test.tsx
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/e2e/account.ts
    - src/frontend/user-app/e2e/sign-up.spec.ts
    - src/frontend/user-app/e2e/keyboard.spec.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The block sits outside the form element on both pages, so each form keeps exactly one status element. On /sign-up the block is wrapped in the links container and the line with the link to sign-in moved out of the form, after the block."
  - "The request of the block stays open after the app handed the address to the leave function: it waits for a pageshow event with persisted true. So nothing flashes back to rest while the browser leaves, and a page restored from the history is at rest again with no success text."
  - "The double-press guard is the form request of the block, not the hook: useGoogleStart is sent once per call and never retried, in the manner of the other account calls."
  - "The sign-in screen passes returnTo on as the route holds it and never follows it; the server decides whether a return address is accepted, and the guard of the page decides where a signed-in user goes."
  - "The browser tests stop at the page of the stand-in, as the plan says. They prove the texts and fields passStandIn relies on without pressing a button of that page, because the callback route belongs to plan 11 of the same wave."

patterns-established:
  - "A component test that presses the Google button wraps the screen in LeaveForProviderContext with a stand-in: after the reset of the mocks a held start answers the fixed address, and a real move would unload the test page"
  - "After a language switch a test reads an element it captured before the switch; a locator built from an English name or text no longer finds it"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "Both pages show, under the password form, the word 'or' and one tonal button 'Continue with Google' with text only, 16 px apart, and the links of the page come after it; the inbox view of /sign-up shows neither"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in at rest: the word, then the tonal text button, with no message"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up at rest: the word, then the tonal text button, with no message"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: the block sits 16 px under the submit button and 16 px above the links"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: the block sits 16 px under the submit button and 16 px above the links"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#the inbox view of /sign-up has neither the word nor the button"
        status: pass
    human_judgment: true
    rationale: "Sizes, colours, gaps and order are measured by the tests, but nobody has looked at the two pages with the block on them."
  - id: D2
    description: "A press sends the start request with the purpose 'sign in' and, on /sign-in, the return address the page holds, as it is; on /sign-up none, and the consent box is not needed"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: a press sends the purpose and what the page holds to return to"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: a press sends the purpose and what the page holds to return to"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#no return path sends the purpose alone"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#a return path of another site is sent as it is"
        status: pass
      - kind: automated_ui
        ref: "src/api/account-calls.test.ts#the Google start sends %s, with the request header of the transport"
        status: pass
      - kind: e2e
        ref: "e2e/google-start.spec.ts#on the sign-in page, the button opens the page of the stand-in under the app's own origin"
        status: pass
    human_judgment: false
  - id: D3
    description: "When the answer holds an address the app moves the browser to it through the one helper of the api module, once, and to no other address"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: the app leaves for the answered address once, and the waiting look stays"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: the app leaves for the answered address once, and the waiting look stays"
        status: pass
      - kind: automated_ui
        ref: "src/api/account-calls.test.ts#a Google start whose answer holds no address rejects with the validation error"
        status: pass
    human_judgment: false
  - id: D4
    description: "E1 loading: 'Opening Google...' in the block's mounted status element, aria-busy on the block, the button waits with aria-disabled, keeps focus and ignores a second press; the submit button and 'Send the e-mail again' wait too"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: while the start runs the block shows it, and a second press sends nothing"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: while the start runs the block shows it, and a second press sends nothing"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: while the start runs a submit of the password form sends nothing"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: while the start runs a submit of the password form sends nothing"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: while the start runs 'Send the e-mail again' waits too, and a press sends nothing"
        status: pass
    human_judgment: false
  - id: D5
    description: "E1 error: 'too many attempts', the request kinds and a code with no text show under the button as an alert, with the trace id line when the server sent one; the button works again and is the retry"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: a start of the kind $kind shows its text under the button, which is the retry"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: a start of the kind $kind shows its text under the button, which is the retry"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: $name shows its text under the button"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: $name shows its text under the button"
        status: pass
      - kind: automated_ui
        ref: "src/api/account-mock-scenarios.test.ts#the Google start mock answers the problem code %s with the status %i"
        status: pass
    human_judgment: false
  - id: D6
    description: "E1 long text: the label stays on one line, the message wraps inside 400 px, and nothing forces a sideways scroll at 320 px in either language"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: the label stays on one line and the message wraps inside 400 px"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: the label stays on one line and the message wraps inside 400 px"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in at 320 px, in both languages, nothing forces a sideways scroll"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up at 320 px, in both languages, nothing forces a sideways scroll"
        status: pass
    human_judgment: false
  - id: D7
    description: "E1: the block is at rest again when the browser shows the page again from its history"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: shown again from the history, the block is at rest and the button works"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: shown again from the history, the block is at rest and the button works"
        status: pass
    human_judgment: true
    rationale: "The tests send the pageshow event themselves. No test goes to a provider page and back in a real browser, and the browsers of the test runner do not keep a page in the history cache."
  - id: D8
    description: "While the password form's request runs the Google button waits, Enter in a field never presses it, and each message stays with its own button"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: while the password form's request runs the Google button waits, and Enter in a field never presses it"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-up: while the password form's request runs the Google button waits, and Enter in a field never presses it"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: the message of the block stays while the password form sends"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-block.test.tsx#/sign-in: the message of the password form stays while the start runs"
        status: pass
      - kind: e2e
        ref: "e2e/keyboard.spec.ts#the tab order of the sign-in page"
        status: pass
      - kind: e2e
        ref: "e2e/keyboard.spec.ts#the tab order of the sign-up page"
        status: pass
    human_judgment: false
  - id: D9
    description: "In a browser on the real backend, 'Continue with Google' opens the stand-in's page on the app's own origin, from /sign-in and from /sign-up with the consent box not ticked, with no request to another origin"
    requirement: ACCT-06
    verification:
      - kind: e2e
        ref: "e2e/google-start.spec.ts#on the sign-in page, the button opens the page of the stand-in under the app's own origin"
        status: pass
      - kind: e2e
        ref: "e2e/google-start.spec.ts#on the sign-up page, the button opens the page of the stand-in with the consent box not ticked"
        status: pass
    human_judgment: false
  - id: D10
    description: "The start call of the api module is sent once, is not retried, leaves the session as it was, and the account mock can answer it in every way the other calls can"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/account-calls.test.ts#Google start that fails is not retried, rejects with the error of the api module and leaves the session as it was"
        status: pass
      - kind: automated_ui
        ref: "src/api/account-mock-scenarios.test.ts#the mock names nine calls, and the Google start is one of them"
        status: pass
      - kind: automated_ui
        ref: "src/api/account-mock-scenarios.test.ts#a held googleStart is released by the reset and then answers as an accepted call does"
        status: pass
    human_judgment: false

# Metrics
duration: 41min
completed: 2027-01-01
---

# Phase 3 Plan 12: The Google block on the sign-in page and the sign-up page Summary

**"Continue with Google" on `/sign-in` and `/sign-up`: the start call of the api module, a block with its own
message that leaves for the answered address and for nothing else, and the first browser proof of the phase on the
real backend with the stand-in.**

## Performance

- **Duration:** 41 min
- **Started:** 2027-01-01T01:04:39Z
- **Completed:** 2027-01-01T01:45:00Z
- **Tasks:** 3
- **Files changed:** 18 (4 created, 14 modified), all of them in the plan's list

## Accomplishments

- `useGoogleStart` is the ninth account call: sent once, never retried, and it leaves the session as it was. Its
  answer is checked against the contract, so an answer with no address is an error and never a move.
- The account mock answers the Google start in every way it answers the other calls, and on success with the fixed
  address `mockProviderAddress`, which no test opens.
- `GoogleBlock` shows the word "or", the tonal button with text only and a message of its own. It holds no literal
  text, no image and no value outside the tokens in the component file.
- A press hands the answered address to the function of `useLeaveForProvider`; that is the only call of the leave
  function in the feature. The waiting look stays until the page is gone.
- A page sends one request at a time: the password form, "Send the e-mail again" and the Google button wait for
  each other, each with `aria-disabled`, and each keeps focus.
- In Chromium and in WebKit, on the real backend, a press opens the page of the stand-in under the app's own
  origin, from both pages, with no request to another origin.

## Task Commits

1. **Task 1: The start call of the api module and its mock**
   - `f056467` test: failing tests for the Google start call and its mock
   - `f769b1d` feat: the Google start call of the api module and its mock
2. **Task 2: The Google block on the sign-in page and the sign-up page**
   - `3e3a6d7` test: failing tests for the Google block of the sign-in and the sign-up page
   - `ae47648` feat: the Google block on the sign-in page and the sign-up page
3. **Task 3: In a browser on the real backend, the button opens the stand-in's page**
   - `a447611` test: the browser proof, the shared step, the re-scoped specs and the app's document

## RED evidence

Each RED run wrote a JUnit report, and the evidence check of the planning tool answered `RED_EVIDENCE_OK` with the
reason `target_test_failed` for each record. The reports are kept outside the history, in a folder that ignores
itself.

| Task | Run | Result | Target test | Why it failed |
|------|-----|--------|-------------|---------------|
| 1 | two api test files, 86 tests | 71 passed, 15 failed | "the mock names nine calls, and the Google start is one of them" | the list held 8 names |
| 1 | same run | same | "Google start that fails is not retried, rejects with the error of the api module and leaves the session as it was" | the hook did not exist, so the call was rejected with a TypeError and not with the error of the api module |
| 2 | three screen test files, 105 tests | 64 passed, 41 failed | "/sign-in at rest: the word, then the tonal text button, with no message" | no button "Continue with Google" on the page |
| 2 | same run | same | "'address not verified' shows its text and the button, under the form message and above the word 'or'" | no word "or" on the page |

What the RED runs do not prove: in Task 2 all 40 tests of the new file failed at the same first step, the missing
button. So the RED run proves that the block was missing, and each later expectation is proved by the GREEN run
only.

Two differences between a RED test file and its GREEN form:

- In the RED commit of Task 1 the mock test read `mockProviderAddress` through a namespace import, because a named
  import of a name that did not exist yet made the whole file fail to load, which is no valid RED. The GREEN commit
  uses the named import.
- The GREEN commit of Task 2 changed tests, and each change is a fault of the test, not a weaker check: the Spanish
  text of the "no connection" problem was wrong in the test and is now the text of the translation file; one
  expectation looked for an element through a locator built from the English text after the switch to Spanish, and
  now reads the element it captured before; one test name lost its quote marks to fit the line length rule, so its
  name is now "... above the word or"; and repeated test code was shared (see the deviations).

## Files Created/Modified

- `src/api/account-calls.ts`, `src/api/index.ts` - `useGoogleStart` and the two types of the start call
- `src/api/account-mock-scenarios.ts` - the ninth call of the account mock and `mockProviderAddress`
- `src/api/account-calls.test.ts`, `src/api/account-mock-scenarios.test.ts` - the tests of both
- `src/features/account/google-block.tsx`, `google-block.module.css` - the block
- `src/features/account/google-block.test.tsx` - 40 tests of the block on both pages
- `src/features/account/sign-in-screen.tsx` - the block between the send-again part and the links, the prop
  `returnTo`, and the flag of the other request
- `src/features/account/sign-up-form.tsx` - the block after the form, and the flag of the other request; the hook
  `useSignUpForm` holds what the component held, so each function stays within the length rule
- `src/features/account/sign-in-screen.test.tsx`, `sign-up-screen.test.tsx` - the status of the form is found
  inside the form
- `src/app/router.tsx` - the page component of `/sign-in` passes the return address to the screen
- `e2e/account.ts` - `passStandIn`, `standInPage`, `continueWithGoogle`, and `appOrigin` is exported
- `e2e/google-start.spec.ts` - the two browser tests
- `e2e/sign-up.spec.ts`, `e2e/keyboard.spec.ts` - re-scoped
- `docs/README.md` - the block, the ninth call, the mock's address, the stand-in step and the new spec

## Decisions Made

See `key-decisions` in the frontmatter. In short: the block is outside the form element; its request stays open
until the page is shown again from the history; the double-press guard is the block's form request; the return
address is passed on as it is; the browser tests stop at the page of the stand-in.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Repeated test code failed the duplication check**
- **Found during:** Task 2, the duplication check of its verify
- **Issue:** 8 clones: 3 inside the mock test of Task 1 (whose verify does not run the duplication check) and 5 in
  the new block test, 3 of them against the two screen test files.
- **Fix:** In the mock test the invalid-response test and the held-call test now run for two calls, sign-in and the
  Google start, in place of a copy for the Google start. In the block test the helpers are written in another form,
  and the two width tests share one setup step. The check now finds 0 clones.
- **Files modified:** `src/api/account-mock-scenarios.test.ts`, `src/features/account/google-block.test.tsx`
- **Commit:** `ae47648`

**2. [Rule 1 - Bug] Two faults in the new block test**
- **Found during:** Task 2, the first GREEN run (103 of 105 passed)
- **Issue:** A wrong Spanish text in the test, and a locator that no longer found its element after the language
  switch.
- **Fix:** The text of the translation file, and the element captured before the switch.
- **Files modified:** `src/features/account/google-block.test.tsx`
- **Commit:** `ae47648`

### Other differences

- **"A second call while the first runs is not sent twice" is proved at the block, not at the hook.** The hook is
  sent once per call and never retried, as the other account calls are; two calls of the hook are two requests.
  The block's form request refuses the second press, and the block tests prove that nothing is sent.
- **Three request kinds at the block, not four.** The block tests use the kinds the account mock can make
  (failed, no connection, an answer that does not fit the contract). The timed-out kind is mapped by the same
  shared hook and is proved by the existing tests of that hook, which this plan did not change.
- **One more browser test than the plan names.** `keyboard.spec.ts` listed no stops of the sign-in page, so "the
  sign-in stops likewise" had no list to change. The spec now holds the list and the test "the tab order of the
  sign-in page".
- **The sign-in browser test also proves the route's wiring.** It opens `/sign-in?returnTo=%2Faccount` and reads
  the body of the start request, so the step from the route's search to the screen is proved in a browser.
- **`appOrigin` of `e2e/account.ts` is exported**, so the new spec compares the origin of the stand-in's page with
  it and does not repeat the function.
- **The shared defect register was not written.** There is no stub, no skipped test and no verify that was not run,
  and the register is a shared file the caller owns in this run.

## Checks run, on the final tree

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | pass |
| `eslint --max-warnings 0` on `src/api`, `src/features/account`, `src/app` and `e2e` | pass |
| `prettier --check docs` | pass |
| Component tests: `account-calls`, `account-mock-scenarios`, `generated-mocks` (after Task 1) | 88 of 88 passed |
| Component tests: `google-block`, `sign-in-screen`, `sign-up-screen`, `account-mock-scenarios` (after Task 2) | 162 of 162 passed |
| `corepack pnpm run duplication` | 0 clones |
| `corepack pnpm run check:file-names` | pass |
| Browser tests: `google-start`, `sign-up`, `keyboard` on Chromium and WebKit | 34 of 34 passed, none skipped |
| Browser tests: `password-reset`, `session` on Chromium and WebKit | 30 of 30 passed, none skipped |

Not run, by the rules of the run: the whole component suite, the whole browser suite, `pnpm check`, the backend
tests. Firefox does not start on this machine and is proved by CI only.

After the browser runs nothing listened on ports 5081 and 5174: the test runner stopped the backend and the dev
server it had started, and nothing else was stopped.

## The first browser run of the phase

The existing specs that earlier waves changed without a browser pass as they are on Chromium and WebKit: the
changed verified text of `e2e/account.ts` and of `sign-up.spec.ts` matches the page, in `sign-up.spec.ts`,
`keyboard.spec.ts`, `password-reset.spec.ts` and `session.spec.ts`. The only change a spec needed came from this
plan's block: the sign-in page now has two status elements, so `sign-up.spec.ts` finds the sent-again text by its
text. Nothing is broken in a file outside this plan's list.

## Issues Encountered

- The RED run of Task 2 took 10 minutes: each of the 40 failing tests waited 15 seconds for the button.
- One comment outside this plan's list lags: `src/api/mock-worker.ts` line 97 says "any of the eight account
  calls", and there are nine now. It was not changed.

## For the owner

- Look at `/sign-in` and `/sign-up` with the block on them. The tests measure sizes, colours, gaps and order; the
  look as a whole is a person's call.
- Go to the provider's page and come back with "Back" in a real browser. The block must be at rest again. The
  tests send the browser's event themselves; no test does the round trip.

## User Setup Required

None.

## Known Stubs

None.

## Notes for later plans

- **Every component test that renders `SignInScreen` or the form view of `SignUpScreen` and presses the Google
  button wraps the screen in `LeaveForProviderContext`** with a stand-in function. After the mocks are reset at the
  end of a test, a held start answers the fixed address, and a real move would unload the test page.
- `SignInScreen` and `SignUpForm` now hold two status elements on the page. A test finds the status of the form
  inside the form (`form [role='status']`) and the status of the block inside the block.
- The button waits through `aria-disabled`, so a test driver does not click it: use a forced click or the keyboard.
- `passStandIn(page, { email, verified, subject, action })` waits for the stand-in's page itself; `verified`,
  `subject` and `action` may be left out (the page has the verified box ticked, and the default button is
  "Continue"). This plan proved the page's texts and fields, and did not press a button of that page: plan 14 is
  the first to run the step to its end.
- Plan 18 uses `useGoogleStart` with another purpose: the body type of the generated client decides which purposes
  exist, and `GoogleBlock` always sends "SignIn".
- `mockProviderAddress` is exported from the api module for tests that compare the address the app left for.

## Next Phase Readiness

The visitor's entry to the Google trip is in place on both pages and proved in a browser up to the page of the
stand-in. The return from the provider (plan 11) and the tests that go on from the stand-in's page (plan 14) can
build on the shared step.

## Self-Check: PASSED

- The four created files and this summary exist.
- The five task commits (`f056467`, `f769b1d`, `3e3a6d7`, `ae47648`, `a447611`) are ancestors of the branch head;
  `commits: 5` is the measured count from the recorded base to the last task commit.
- Every test named in the coverage block exists under that name in its file.
- Every changed file is in the plan's list; nothing listens on ports 5081, 5174 or the component-test port.
