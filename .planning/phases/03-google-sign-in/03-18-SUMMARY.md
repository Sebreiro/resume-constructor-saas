---
phase: 03-google-sign-in
plan: 18
subsystem: ui
tags: [react, tanstack-query, vitest, playwright, msw, google-sign-in, account-page]
status: complete

# Dependency graph
requires:
  - phase: 03-google-sign-in
    provides: "plan 15 - the routes GET /api/account/sign-in-methods, POST /api/account/set-password and POST /api/account/remove-password, with the codes LastSignInMethod and PasswordAlreadySet"
  - phase: 03-google-sign-in
    provides: "plan 16 - the browser steps signUpWithGoogle and expectAccountPage, and the pattern of a query a page asks once"
  - phase: 03-google-sign-in
    provides: "plan 22 - the generated client of the three routes"
  - phase: 03-google-sign-in
    provides: "plan 05 - the texts waysIn.* and the three problem texts of the account translation files, in both languages"
provides:
  - signInMethodsQueryOptions and askSignInMethodsAgain, the query of the ways in and its re-read, and the type SignInMethodsResponseDto
  - useSetPassword and useRemovePassword, the eleventh and twelfth account call, each never sent twice while it runs
  - The account mock member waysIn with seven kinds and the calls setPassword and removePassword; an accepted call changes the ways in
  - WaysInSection, the section "Ways to sign in" of the account page, with its checking and failed states and its two rows
  - PasswordRow and WayInRow, the Password row and the frame every row of the section uses
  - useWaysIn, the state of the section, and useKeptFailure and useAskedMessage, which the status blocks of the page and of the section share
  - The page waysIn in form-texts.ts with its one field newPassword, and the text keys of LastSignInMethod, PasswordAlreadySet and GoogleAlreadyConnected
  - The browser texts waysInSection, the locators wayInGroup and waysInHeading and the step addPassword in e2e/account.ts
  - e2e/google-ways-in.spec.ts, the browser proof of the end of success criterion 1 and of the password half of criterion 3, on Chromium and WebKit
affects: [03-19, 03-20, 03-24]

# Actuals - chars/4 over the realized diff (157,694 characters of git diff base..HEAD)
actuals:
  tokens: 39424
  tasks: 3
  commits: 7
plan_head_before: 71e4c54778a6a5372b9e5a0b3b8d472e00e8dff8
plan_head_after: ed1422341cf8416cb89a2e26297d32356b244f18

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A change of a row runs inside the request of the row together with the re-read of the ways in, so the row waits until the new state is known"
    - "A re-read that fails leaves its failure in the query and is no error of the change: the section reads the query and shows its failed state"
    - "A section that takes focus after a change keeps a ref of its heading, which is on the page in every state, so focus moves before the new rows are drawn"
    - "A retry of a query that holds an older answer joins a request that runs (cancelRefetch false), so two presses in one tick send one request"
    - "A test that must see that nothing was sent waits with vi.waitUntil for the arrival time, counted from the press"

key-files:
  created:
    - src/frontend/user-app/src/api/sign-in-methods-query.ts
    - src/frontend/user-app/src/api/sign-in-methods-query.test.ts
    - src/frontend/user-app/src/features/account/use-ways-in.ts
    - src/frontend/user-app/src/features/account/ways-in-section.tsx
    - src/frontend/user-app/src/features/account/ways-in-section.module.css
    - src/frontend/user-app/src/features/account/ways-in-section.test.tsx
    - src/frontend/user-app/src/features/account/password-row.tsx
    - src/frontend/user-app/src/features/account/password-row.test.tsx
    - src/frontend/user-app/e2e/google-ways-in.spec.ts
  modified:
    - src/frontend/user-app/src/api/account-calls.ts
    - src/frontend/user-app/src/api/account-calls.test.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.test.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/features/account/account-screen.tsx
    - src/frontend/user-app/src/features/account/account-screen.test.tsx
    - src/frontend/user-app/src/features/account/form-texts.ts
    - src/frontend/user-app/src/features/account/form-texts.test.ts
    - src/frontend/user-app/src/features/account/google-sign-up-screen.test.tsx
    - src/frontend/user-app/src/app/session-guards.test.tsx
    - src/frontend/user-app/e2e/account.ts
    - src/frontend/user-app/e2e/keyboard.spec.ts

key-decisions:
  - "A change and the re-read of the ways in run inside one request of the row. The row shows 'Sending…' and its waiting button until the new state is known, and the result text and the new rows come together."
  - "After a refusal with LastSignInMethod or PasswordAlreadySet the ways in are read again before the problem is shown, so the alert and the present rows come together."
  - "When the ways in cannot be read after a call, the row's message is removed, also the problem of a refusal: the failed block takes the place of the rows, and nothing is written after 'Try again'."
  - "Focus goes to the heading after a change that went well, when the section fell to its failed state, and when the answer took the control of the row away. After any other problem it stays where it was."
  - "A 401 of a request of the section gets no message of its own. The app's rule for a lost session asks the session again and moves a signed-out user to the sign-in page."
  - "The two hooks the status blocks of the page and of the section share (useKeptFailure, useAskedMessage) sit in use-ways-in.ts, because no file of their own is in the list of the plan."
  - "Each of the two password calls joins a call of its own hook that runs, with a promise kept in a ref, so a second call is never sent."
  - "The query of the ways in does not take the abort signal, does not retry and is dropped when nothing reads it, as the query of the pending Google sign-up does."
  - "The section marks itself busy also while the ways in are asked, not only while a change runs."
  - "The Google row shows its name and its state value and nothing else; plan 19 adds its control and its message."

patterns-established:
  - "A test of the section finds a message inside the group of its row, and the section by its name; the page has one status element per row"
  - "A browser test finds a row with wayInGroup(page, 'password' | 'google') and adds a password with addPassword(page, password)"
  - "A component test holds the re-read of the ways in with applyAccountMock({ waysIn: 'loading' }) after the page loaded, and releases it with resetMockScenarios()"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The query of the ways in: asked once, never again on focus, on reconnect or after a failure, dropped when nothing reads it; askSignInMethodsAgain sends one new request and leaves a failure in the query"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/sign-in-methods-query.test.ts#askSignInMethodsAgain asks when the cache holds no answer yet"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#a section the development build mounts twice asks once, and not again when the window gets focus"
        status: pass
    human_judgment: false
  - id: D2
    description: "useSetPassword and useRemovePassword: the body and the request header, a second call while the first runs is not sent, the two refusal codes, and a 401 that reaches the rule of the lost session"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/account-calls.test.ts#a second set-password while the first runs is not sent and ends as the first does"
        status: pass
    human_judgment: false
  - id: D3
    description: "The account mock answers the ways in with three states and the failure kinds, and an accepted call changes them as the server does"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/account-mock-scenarios.test.ts#with no mock applied the ways-in route answers a password and no Google, which passes the schema"
        status: pass
    human_judgment: false
  - id: D4
    description: "The section (E5): the checking line, the failed block with 'Try again', the three states of the ways in as two groups, 560 px, and no sideways scroll at 320 px in Spanish"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#while the ways in are not known: the heading, one checking line under it, and no row"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#the ways-in request failed with the kind $kind: its text as an alert, the trace id line when there is one, 'Try again', and no row"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#the ways in $waysIn: Password then Google, each a group with its state value"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#the section of the ways in %s does not scroll sideways at 320 px in Spanish, each button on one line"
        status: pass
    human_judgment: false
  - id: D5
    description: "The add-password form (E6): the checks of the browser, the hidden account input, the field error of the server, the running request, and the password gone with the form (threat T-03-69)"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/password-row.test.tsx#the form names the account for a password manager in an input nobody sees or reaches"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/password-row.test.tsx#$name password shows its line, sends nothing and puts focus in the field"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/password-row.test.tsx#the typed password stays after a failure and is gone once the form left"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#adding a password sends it once; then 'Set', the result with the green dot, focus on the heading"
        status: pass
    human_judgment: false
  - id: D6
    description: "'Remove password' (E7): one press, unavailable with its sentence for the only way in, and the refusal of the server with the rows read again (threat T-03-70)"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/password-row.test.tsx#a password that is the only way in: the button is unavailable with its sentence and sends nothing"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#the last way in cannot be removed: the text of the code, the rows read again, focus on the button"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#a password account cannot remove its only way in"
        status: pass
    human_judgment: false
  - id: D7
    description: "The section never shows rows that are known to be old (threat T-03-71)"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#when the ways in cannot be read after a change, the failed block takes the place of the rows"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#after an accepted change the row keeps its look and its waiting button until the ways in are read"
        status: pass
    human_judgment: false
  - id: D8
    description: "The account page shows the section in its loaded state only, under the e-mail line, and a 401 of a change ends on the sign-in page"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/account-screen.test.tsx#signed in: the title, one pair of the label and the address in a description list, the ways in"
        status: pass
      - kind: automated_ui
        ref: "src/app/session-guards.test.tsx#a change of the ways in that is answered with a 401 ends on the sign-in page, with no message"
        status: pass
    human_judgment: false
  - id: D9
    description: "Success criterion 3, second half, and the end of criterion 1, in a browser on the real backend"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#a Google account adds a password and signs in with it"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#after a Google sign-up the account has Google and no password"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#an added password can be removed again while Google is connected"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#this browser stays signed in after a change"
        status: pass
    human_judgment: false

# Metrics
duration: 62min
completed: 2027-01-01
---

# Phase 3 Plan 18: The ways to sign in and the Password row Summary

**The account page shows a section "Ways to sign in" that reads the ways in with a query of its own, and its
Password row adds a password to a Google account or removes one, never the last way in.**

## Performance

- **Duration:** 62 min
- **Started:** 2027-01-01T03:19:19Z
- **Completed:** 2027-01-01T04:21:00Z
- **Tasks:** 3 of 3
- **Files:** 9 created, 13 modified

## Accomplishments

- The api module has the query of the ways in, its re-read `askSignInMethodsAgain`, and the two password calls.
  Neither call asks for the ways in itself: the section does, so it can show its failed state.
- The account mock answers the route of the ways in with seven kinds (three states, a held request and three
  failure kinds). An accepted `setPassword` or `removePassword` changes the answer as the server does.
- `WaysInSection` is a section named by its heading of level 2, 32 px under the e-mail line, in the loaded state
  of the account page only. It shows one checking line, or the failed block with "Try again", or two rows.
- `PasswordRow` shows "Set" with "Remove password", or "Not set" with the add-password form. A password that is
  the only way in has an unavailable button with its sentence; it stays a tab stop and a press sends nothing.
- A change asks for the ways in again. The row waits until that answer is there, then shows the new state and the
  result text, and focus goes to the heading. When the ways in cannot be read, the failed block takes the place of
  the rows.
- Five browser tests run on the real backend with the stand-in, on Chromium and WebKit, none skipped: a Google
  account adds a password, signs out and signs in with it.

## Task Commits

1. **Task 1: The ways-in query and the two password calls** - `909814b` (test, RED), `cf8b93e` (feat, GREEN),
   `23348c7` (style)
2. **Task 2: The section "Ways to sign in" with the Password row** - `43e2947` (test, RED), `a4bf754` (feat,
   GREEN)
3. **Task 3: The password half of success criterion 3 in a browser** - `35a9e10` (test)
4. **A test outside the list, after the run of the neighbours** - `ed14223` (test)

## RED evidence

Each RED run wrote a JUnit report into `.gsd/tdd-evidence/03-18/`, which is kept out of the history, and the
evidence check of the planning tool answered `RED_EVIDENCE_OK` with the reason `target_test_failed` for each target.
Each RED commit holds the tests and stand-ins that do nothing, so the test files load and fail on what they assert.

| Task | Run | Result | Targets the check accepted |
| ---- | --- | ------ | -------------------------- |
| 1 | three test files of the api module | exit 1: 171 tests, 118 passed, 53 failed | "askSignInMethodsAgain asks when the cache holds no answer yet"; "a second set-password while the first runs is not sent and ends as the first does"; "with no mock applied the ways-in route answers a password and no Google, which passes the schema" |
| 2 | five test files of the section, the row, the page, the texts and the guards | exit 1: 350 tests, 266 passed, 84 failed | "while the ways in are not known: the heading, one checking line under it, and no row"; "with a password and Google the row shows 'Set' and a 'Remove password' that works"; "the section of the ways in has one field, the new password" |

In both runs every failure was a test of the new behaviour. The RED commit of Task 2 type-checks: it adds the
page name `waysIn` to `form-texts.ts` with no field, and stand-ins for the section and the row.

After the RED run of Task 2 and before its commit, three helpers of the two new test files were rewritten to
remove three clones the duplication check found. The first target uses one of them, so that target was run again
alone on the rewritten file (exit 1, one failure) and the check accepted it again.

## Files Created/Modified

Created:

- `src/api/sign-in-methods-query.ts` and its test - the query of the ways in and `askSignInMethodsAgain`
- `src/features/account/use-ways-in.ts` - `useWaysIn`, the change of a row, and the two hooks of a status block
- `src/features/account/ways-in-section.tsx`, `.module.css` and its test - the section, its status block and the
  Google row
- `src/features/account/password-row.tsx` and its test - `WayInRow`, the remove button, the add-password form
- `e2e/google-ways-in.spec.ts` - five browser tests

Modified:

- `src/api/account-calls.ts` and its test - `useSetPassword`, `useRemovePassword`
- `src/api/account-mock-scenarios.ts` and its test - the ways in of the account mock and the two calls
- `src/api/index.ts` - the new exports
- `src/features/account/account-screen.tsx` and its test - the section in the loaded state; the status block uses
  the shared hooks
- `src/features/account/form-texts.ts` and its test - the page `waysIn` and three text keys
- `src/app/session-guards.test.tsx` - two cases find the messages of the page by their texts; one new case
- `e2e/account.ts`, `e2e/keyboard.spec.ts` - the texts and locators of the section; the tab stop of the row
- `src/features/account/google-sign-up-screen.test.tsx` - one row, outside the list, see "Deviations from Plan"

All paths are under `src/frontend/user-app/`.

## Decisions Made

- **One request per change, with the re-read inside it.** `useWaysIn` runs the call and then
  `askSignInMethodsAgain` inside the request of the row. So "the row keeps its look and its waiting button until
  that answer is there" needs no second state.
- **A refusal that says the page is old reads first and shows after.** For `LastSignInMethod` and
  `PasswordAlreadySet` the ways in are read again before the request ends, so the alert and the present rows are
  drawn together. The row's message keeps the problem.
- **A failed re-read removes the row's message.** The design contract says that no result text is shown after
  "Try again" succeeds. The same is done for the problem of a refusal whose re-read failed: the rows the problem
  spoke of are not on the page, and the rows that come back show the state.
- **Focus.** It goes to the heading after a change that went well, when the section fell to its failed state, and
  when the re-read took the control of the row away (after `PasswordAlreadySet` the form leaves). After
  `LastSignInMethod` the button stays, and focus stays on it, as "after a problem in a message, focus stays where
  it was" says.
- **A 401 has no message.** The section shows the ordinary text of a failed request for a moment at most; the
  rule of the app asks the session again, and a signed-out answer moves the user to the sign-in page. A test of
  the guards proves the way to the sign-in page with the code `NotSignedIn`.
- **`aria-busy` also while the ways in are asked.** The contract names it for a change; the section sets it for
  its own request too, as the status block of the page does for the session.
- **The calls join a running call.** The plan's text names the shape of `useSignUp`; its behaviour list says a
  second call while the first runs is not sent. Each hook keeps the promise of its running call in a ref.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Two presses on "Try again" in one tick sent two requests after a change**

- **Found during:** Task 2, by a test written for it
- **Issue:** After a change whose re-read failed, the query still holds the older answer. A second `refetch`
  before the page had drawn the waiting button then cancelled the first request and started another.
- **Fix:** The retry joins a request that runs (`refetch({ cancelRefetch: false })`). The test "two presses on
  'Try again' in one tick, after a change left old ways in, ask for the ways in once" failed before and passes now.
- **Files modified:** `use-ways-in.ts`, `ways-in-section.test.tsx`
- **Commit:** `a4bf754`

**2. [Rule 1 - Bug] Three assertions of the new tests were wrong about the test tools**

- **Found during:** Task 2, GREEN
- **Issue:** The locators count a password input as a `textbox`, so "no textbox in the group" was wrong;
  `toHaveTextContent` with a text compares the whole content; and one test read the list of sent calls before
  the second call had arrived.
- **Fix:** The tests expect the one textbox to be the password field, find a state value by its text, and wait
  for the second call.
- **Files modified:** `password-row.test.tsx`, `account-screen.test.tsx`, `ways-in-section.test.tsx`
- **Commit:** `a4bf754`

**3. [Rule 1 - Bug] Clones in test code**

- **Found during:** Task 1 and Task 2, by `pnpm run duplication`
- **Issue:** Nine clones after Task 1 and three before the RED commit of Task 2, between the new test files and
  older ones.
- **Fix:** Shared helpers and table tests inside the new files; the test of a twice-mounted reader moved from the
  query test to the section test; the wait for the arrival time uses `vi.waitUntil`.
- **Commits:** `cf8b93e`, `43e2947`

**4. [Rule 3 - Blocking] A formatting fault noticed after the GREEN commit of Task 1**

- **Fix:** `prettier --write` on `account-mock-scenarios.ts`, as a commit of its own.
- **Commit:** `23348c7`

### A file outside the list of the plan

`src/features/account/google-sign-up-screen.test.tsx`, one line. Its row "a code the page has no text for" used
`GoogleAlreadyConnected` as the example. The plan gives that code a text, so the row failed in the run of the
neighbours. The row now uses `RequestHeaderMissing`, which has no text. Nothing else in the file changed.
Commit `ed14223`.

### Other differences

- **Where the shared hooks sit.** `useKeptFailure` and the message of a status block moved out of
  `account-screen.tsx` into `use-ways-in.ts`, so the page and the section share them. A file of their own would
  be the better home; none is in the list.
- **The props of the password field.** The add-password form and the reset form write the same new-password
  field. The duplication check reported the copy, and the reset screen is outside the list, so the row writes the
  props in another order, as the sign-up form already does. A shared variant of the field for the three forms is
  the real fix; see "Notes for later plans".
- **More browser proof than the plan lists.** The tests also prove Enter in the field, focus on the heading after
  a change, and that the earlier password signs in no more after it was removed.
- **No entry in the defect register.** Nothing of this plan is a stub, so `.planning/WINDOWS.md` was not touched.
- **The requirement was not marked in `REQUIREMENTS.md`.** The caller owns the tracking files of the phase.

## Checks run, on the final tree

| Check | Result |
| ----- | ------ |
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm exec eslint --max-warnings 0 src/api src/features/account src/app e2e` | pass |
| `corepack pnpm exec prettier --check src e2e` | pass |
| `corepack pnpm run duplication`, after each task and at the end | 0 clones |
| `corepack pnpm run check:file-names` | pass |
| `corepack pnpm run check:translations` | pass |
| Task 1: `vitest run --project component src/api` (13 files) | 268 passed |
| Task 2: the five component test files of the plan | 353 passed |
| Every component test file under `src/features/account` and `src/app` (32 files) | 934 passed |
| Task 3: `playwright test e2e/google-ways-in.spec.ts e2e/keyboard.spec.ts e2e/session.spec.ts --project=chromium --project=webkit` | 42 passed, 0 skipped |
| No generated file changed; no file outside `src/api` imports from `src/api/generated` | pass |
| The ports 5081 and 5174 after the browser run | no listener: the runner stopped what it started |

The first run of the 32 files had one failure, the row of the consent page test named above; after the one-line
change all 934 passed.

Not run, by the rule of the run: `pnpm check`, the whole component suite, the whole e2e suite, Firefox.

## Issues Encountered

None that stopped the work. The RED run of Task 2 took thirteen minutes, because about eighty tests each waited
for a part the stand-ins never show.

## Known limits

- The result text of a change is the finished text of the moment of the press; it does not follow a later change
  of the language. That is the rule of `useFormRequest` for every form.
- The transport repeats a GET the server failed, so a failed ask for the ways in is three requests before the
  section shows its failed state.
- A row changes its control in place after a change, so a second fast press with the pointer can land on the new
  control. The design contract records this limit; focus never goes to the new control.
- After a refusal whose re-read failed, the user does not see the text of the refusal: the failed block of the
  section is shown, and the rows that come back show the state.

## For the owner

Nothing in this plan needs a person. Removing a password asks no confirmation, as `.planning/QUESTIONS.md`, entry
69, records; it can be added again on the same page or by the reset link.

## User Setup Required

None.

## Known Stubs

None. The stand-ins of the two RED commits were replaced in `cf8b93e` and `a4bf754`. The Google row shows its name
and its state value only, as the plan says; its control and its message are the work of plan 19.

## Notes for later plans

- **Plan 19, the Google row.** `GoogleRow` sits in `ways-in-section.tsx` and uses `WayInRow` of `password-row.tsx`,
  which takes the control and the message as children. In `use-ways-in.ts`, `useWayChange("hasGoogle", section)`
  gives a row its request and `change(send, successText)`; the section already passes one mark of the running
  change (`isChangingRef`) to every row, so a second row cannot start a change while the first runs. Add
  `GoogleAlreadyConnected` to `oldWaysInCodes` if a refusal with it should read the ways in again; its text key
  exists. `isBusy` of `useWaysIn` must also count the request of the new row. The test of the three states of the
  section expects one status element and one button; both numbers grow with the Google row.
- **Component tests.** `applyAccountMock({ waysIn })` takes `password-only`, `google-only`, `both`, `loading`,
  `failed`, `offline` and `invalid-response`; with no mock the route answers `password-only`. A held request
  answers `password-only` after `resetMockScenarios()`. The mock never refuses a call by itself: a test names the
  refusal in `calls`.
- **Browser tests.** `wayInGroup(page, "google")` finds the Google row; `addPassword(page, password)` ends when the
  row shows "Set"; `waysInSection` holds the English texts.
- **Every page that shows the account page now holds one status element more**, the message of the Password row.
  A test finds a message inside its block or by its text.
- **Docs that lag, outside the list.** `src/frontend/user-app/docs/README.md` says the account calls are ten hooks
  and names neither the ways in of the account mock, nor the section, nor `google-ways-in.spec.ts`. The doc
  comments of `src/api/mock-worker.ts` do not name the ways in. The doc comment of `try-again-button.tsx` names
  two pages that use the button; the consent page and the section use it too.
- **A shared new-password field.** The sign-up form, the reset form and the add-password form write the same
  field with the same hint. One variant of `PasswordField` for them would remove three near copies.
- **A home for the shared hooks.** `useKeptFailure` and `useAskedMessage` fit a file of their own better than
  `use-ways-in.ts`.

## Threat Flags

None. The section calls the three routes of plan 15 and no other, and it renders the address of the session as
the value of an input that is never sent.

## Next Phase Readiness

The password half of the ways in works from the page to the database. The Google row waits for its control
(plan 19), and the docs of the app for their update.

## Self-Check: PASSED

- The nine created files and this summary exist.
- The seven commits `909814b`, `cf8b93e`, `23348c7`, `43e2947`, `a4bf754`, `35a9e10` and `ed14223` are in the
  history of the branch.
