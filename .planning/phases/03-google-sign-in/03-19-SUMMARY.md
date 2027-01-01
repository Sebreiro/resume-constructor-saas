---
phase: 03-google-sign-in
plan: 19
subsystem: ui
tags: [react, tanstack-query, tanstack-router, vitest, playwright, msw, google-sign-in, account-page]
status: complete

# Dependency graph
requires:
  - phase: 03-google-sign-in
    provides: "plan 17 - the route POST /api/account/google/unlink with the code LastSignInMethod, the purpose Connect of the Google start, and the result codes connected and google-in-use of the callback"
  - phase: 03-google-sign-in
    provides: "plan 18 - the section 'Ways to sign in' with the Password row, useWaysIn, useWayChange, WayInRow, the ways-in mock and the browser steps of the section"
  - phase: 03-google-sign-in
    provides: "plan 14 - google-result.ts with the codes of the account page, the page notice of the sign-in page and the address tests of the google value"
  - phase: 03-google-sign-in
    provides: "plan 12 - the Google block, useGoogleStart and useLeaveForProvider"
  - phase: 03-google-sign-in
    provides: "plan 05 - the texts of the Google row and of the results of a connect, in both languages"
provides:
  - useGoogleUnlink, the thirteenth account call, never sent twice while it runs
  - The account mock call googleUnlink; an accepted call turns the ways in 'both' into 'password-only'
  - GoogleRow (google-row.tsx), the Google row with 'Connect Google' and 'Disconnect Google' and its message
  - WayInButton (password-row.tsx), the one button of a row, with the unavailable look and the sentence of the last way in
  - useGoogleTrip (google-block.tsx), the one trip to the provider, used by the Google block and by the Google row
  - The google search value of the route /account, read by the section once its rows show and removed with a replacing move
  - The props google and onGoogleRead of AccountScreen, and the prop googleResult of WaysInSection
  - The browser step connectGoogle and the texts connectResultTexts in e2e/account.ts
  - Six browser tests of e2e/google-ways-in.spec.ts, the proof of success criteria 3 (first half) and 4, on Chromium and WebKit
affects: [03-20, 03-24]

# Actuals - chars/4 over the realized diff (145,570 characters of git diff base..HEAD)
actuals:
  tokens: 36392
  tasks: 3
  commits: 6
plan_head_before: 8ca6787badf14fb49e4d695f7ec95f2b93b0574f
plan_head_after: 09190080dff890dd208c78555ce39c38ac7ff037

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A row has one request for each action and one message: the action that starts removes what the other action and the result of a trip left"
    - "A trip to the provider runs inside the request of its row and asks nothing after it; only a refusal that says the page is old reads the ways in again"
    - "A result that comes back in the address is held until the part that shows it is on the page, is written after the next paint, and is reported once so the route removes it"
    - "A text that claims a state (connected) is written only when the answer of the server about that state agrees"
    - "A component test notes with a MutationObserver what an element held over time, to prove that a text was written after the element was on the page"

key-files:
  created:
    - src/frontend/user-app/src/features/account/google-row.tsx
    - src/frontend/user-app/src/features/account/google-row.test.tsx
  modified:
    - src/frontend/user-app/src/api/account-calls.ts
    - src/frontend/user-app/src/api/account-calls.test.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.test.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/features/account/use-ways-in.ts
    - src/frontend/user-app/src/features/account/ways-in-section.tsx
    - src/frontend/user-app/src/features/account/ways-in-section.test.tsx
    - src/frontend/user-app/src/features/account/account-screen.tsx
    - src/frontend/user-app/src/features/account/account-screen.test.tsx
    - src/frontend/user-app/src/features/account/google-block.tsx
    - src/frontend/user-app/src/features/account/google-notice.tsx
    - src/frontend/user-app/src/features/account/password-row.tsx
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/src/app/google-result-search.test.tsx
    - src/frontend/user-app/src/app/session-guards.test.tsx
    - src/frontend/user-app/e2e/account.ts
    - src/frontend/user-app/e2e/google-ways-in.spec.ts
    - src/frontend/user-app/e2e/keyboard.spec.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The Google row has two requests, one for the connect with the text 'Opening Google…' and one for the disconnect with 'Sending…', and one message. The action that starts removes the message of the other one and the text of a trip result."
  - "A connect runs through the shared mark of the one running change, so no second request of the section starts while the browser leaves. It reads the ways in again only after a refusal that says the page is old (GoogleAlreadyConnected, which joined the list)."
  - "After GoogleAlreadyConnected focus stays on the button while the row keeps its control, and goes to the heading when the re-read changed the control, which is the rule of the Password row."
  - "When the browser shows the page again from its history after a press on Connect Google, the row is at rest: nothing is asked and focus is not moved."
  - "The result of a trip is read when the rows are on the page, for every value: a code, a code of the other page or no code. Until then the value stays in the address. The text is written after the next paint, and the callback is called once."
  - "The code connected is written only when the ways in on the page hold a Google account (threat T-03-72). With no Google nothing is written and the value is removed."
  - "The text of a trip result stays when the Password row starts a request and leaves when the Google row starts one. It follows the language, because it is kept as a code."
  - "AccountScreen takes google and onGoogleRead, as SignInScreen does, and hands the section one prop, googleResult, so the two props are written once in the feature."
  - "The route /account keeps a string google value with the same reader as /sign-in (readGoogleSearch), and its page removes the value with a replacing move to /account with empty search values."
  - "An accepted googleUnlink of the mock turns 'both' into 'password-only' and changes no other state; the mock refuses no call by itself."

patterns-established:
  - "A row of the section gets its button from WayInButton: the label, the sentence of the only way in when it applies, whether the section is busy, and the action"
  - "A part that starts a trip to the provider calls the function of useGoogleTrip with the body of the start request and the function of useLeaveForProvider"
  - "A browser test connects Google with connectGoogle(page, answer) and then waits for the account page with expectAccountPage"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "useGoogleUnlink: one request with no body and the request header, a second call while the first runs is not sent, the refusal LastSignInMethod, a 401 that reaches the rule of the lost session; the mock follows an accepted call"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/account-calls.test.ts#a second Google unlink while the first runs is not sent and ends as the first does"
        status: pass
      - kind: automated_ui
        ref: "src/api/account-mock-scenarios.test.ts#an accepted $operation changes the $start ways in, as the server does"
        status: pass
    human_judgment: false
  - id: D2
    description: "The Google row: 'Connected' with 'Disconnect Google', 'Not connected' with 'Connect Google', one tonal button whose label stays on one line, and the unavailable button with its sentence when Google is the last way in"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-row.test.tsx#with $name the row shows its state and one tonal button that keeps its label on one line"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-row.test.tsx#Google as the only way in: the button is a tab stop with its sentence, and no key or press sends"
        status: pass
    human_judgment: false
  - id: D3
    description: "E7 'Disconnect Google': one press with no confirmation, 'Sending…' while every button of the section waits, the result text and focus on the heading, the refusal of the last way in with the rows read again, the four request kinds"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#one press disconnects Google: then 'Not connected', 'Connect Google', the result, the heading"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#the last way in cannot be removed ($operation): the text of the code, the rows read again, focus on the button"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#while a $operation runs, 'Sending…' is in the message of its row and every button of the section waits"
        status: pass
    human_judgment: false
  - id: D4
    description: "E8 'Connect Google': the start with the purpose Connect and no return address, 'Opening Google…' while every button waits, one move to the answered address, the refusals, 'already connected' with the rows read again, the four request kinds with the retry, a long problem inside 560 px"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#'Connect Google' sends the start with the purpose Connect and no return path, and the rows wait"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#the app leaves for the answered address once and the row keeps waiting; shown again, it is at rest"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/ways-in-section.test.tsx#in a wide window a long problem of the Google row wraps inside the 560 px of the section"
        status: pass
    human_judgment: false
  - id: D5
    description: "The result of a connect on the account page: 'connected' with the green dot only when the ways in hold Google, 'cancelled' with the muted dot, 'failed' and 'google-in-use' as alerts, nothing for another value, written after the row was on the page, read once"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/account-screen.test.tsx#a connect that went well: the text is written into the Google row after the row was on the page"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/account-screen.test.tsx#'connected' with ways in that hold no Google writes nothing, and the value is read once"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/account-screen.test.tsx#the value '%s' is no result of the account page: nothing is written, and the value is read once"
        status: pass
    human_judgment: false
  - id: D6
    description: "The route /account reads the google value and removes it with a replacing move; the value is kept while the ways in are checked; a visitor ends on the sign-in page with no value and no text"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#back from a connect the Google row holds the connected text, and the value left the address"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#while the ways in are checked the value stays in the address and nothing is written"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-result-search.test.tsx#a visitor who opens /account with a result is on the sign-in page with no value and no text"
        status: pass
    human_judgment: false
  - id: D7
    description: "Success criterion 3, first half, on the real backend: a user with a password connects Google through the stand-in, signs out, and signs in with Google into the same account"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#a password account connects Google and signs in with it"
        status: pass
    human_judgment: false
  - id: D8
    description: "Success criterion 4 on the real backend, in both directions: with both ways a user removes one, the row changes, the remove action of the last way in is unavailable with its sentence and sends nothing, and a reload shows the same"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#with both ways, removing the password leaves Google as the last way in"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#with both ways, disconnecting Google leaves the password as the last way in"
        status: pass
    human_judgment: false
  - id: D9
    description: "On the real backend: a Google account of another account is refused with its text and connects nothing, a cancel shows the cancelled notice, and another browser of the account is signed out after a change"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#a Google account of another account cannot be connected"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#a cancelled connect shows the cancelled notice"
        status: pass
      - kind: automated_ui
        ref: "e2e/google-ways-in.spec.ts#the other browser is signed out after a change"
        status: pass
    human_judgment: false

# Metrics
duration: 48min
completed: 2027-01-01
---

# Phase 3 Plan 19: The Google row and the result of a connect Summary

**The Google row of "Ways to sign in" connects and disconnects a Google account, the account page shows once how a
connect ended, and six browser tests on the real backend prove that a user can hold a password, Google or both
and can never remove the last one.**

## Performance

- **Duration:** 48 min
- **Started:** 2027-01-01T04:25:48Z
- **Completed:** 2027-01-01T05:14:24Z
- **Tasks:** 3 of 3
- **Files:** 2 created, 20 modified

## Accomplishments

- The api module has the thirteenth account call, `useGoogleUnlink`. It sends no body, is never sent twice while
  it runs, and touches neither the session nor the ways in: the section reads the ways in again itself.
- `GoogleRow` shows "Connected" with "Disconnect Google", or "Not connected" with "Connect Google". Google that is
  the only way in has an unavailable button with its sentence; it stays a tab stop and a press sends nothing.
- "Connect Google" starts the same trip as "Continue with Google", with the purpose `Connect` and no return
  address. The trip is written once (`useGoogleTrip`) and used by the Google block and by the row.
- "Disconnect Google" takes one press. The row waits until the ways in were read again, then shows "Not
  connected", the result text, and focus is on the heading of the section.
- The section sends one request at a time for both rows: while any request runs, every button of it waits.
- The account page reads the `google` value of its address once the rows are on the page and writes the text
  into the message of the Google row in a later render. "connected" is written only when the ways in hold a
  Google account. The route removes the value with a replacing move, whatever it holds.
- Six new browser tests run on the real backend with the stand-in, on Chromium and WebKit, none skipped. With the
  five of plan 18 the spec holds eleven tests.
- The app document describes the section with both rows, the two routes that read `google`, the thirteen calls,
  the ways-in mock and the spec.

## Task Commits

1. **Task 1: The Google row with "Connect Google" and "Disconnect Google"** - `142f058` (test, RED), `7cf069e`
   (feat, GREEN)
2. **Task 2: The account page shows the result of a connect** - `994d364` (test, RED), `7a82f54` (feat, GREEN)
3. **Task 3: Success criteria 3 and 4 in a browser on the real backend** - `e119ec6` (test), `0919008` (docs, one
   paragraph of the app document rewrapped to 120 columns)

## RED evidence

Each RED run wrote a JUnit report into `.gsd/tdd-evidence/03-19/`, which is kept out of the history, and the
evidence check of the planning tool answered `RED_EVIDENCE_OK` with the reason `target_test_failed` for each
target. Each RED commit holds the tests and stand-ins that do nothing, so the test files load, type-check and fail
on what they assert.

| Task | Run | Result | Target the check accepted |
| ---- | --- | ------ | ------------------------- |
| 1 | four test files: the calls, the mock, the row, the section | exit 1: 235 tests, 185 passed, 50 failed | "one press on 'Disconnect Google' disconnects, with no confirmation" (`google-row.test.tsx`): the stand-in row has no button |
| 2 | two test files: the account screen, the address tests | exit 1: 61 tests, 35 passed, 26 failed | "'connected' in the address of an account with no Google shows nothing, and the value leaves" (`google-result-search.test.tsx`): the value stayed in the address |

In the RED run of Task 1 the failures were tests of the new behaviour, tests of the section whose helper now
expects the button of the Google row, and a few tests of the section that ran after a test that timed out and
met a mock worker that did not answer. All of them pass with the implementation. In the RED run of Task 2 the
26 failures were the new tests, and 35 tests passed: the earlier ones, the visitor case of plan 14 among them, and
the new test that the value is kept while the ways in are checked.

After each RED run the test files changed in form only, and the GREEN commits hold those changes: five test titles
were shortened to fit 120 columns, one retry test checks the same three things in another order, and two helpers
of the account screen test were rewritten, all to pass the lint and the duplication check. No assertion was
removed.

## Files Created/Modified

Created:

- `src/features/account/google-row.tsx` - the Google row: the state, the one button, the row's message.
- `src/features/account/google-row.test.tsx` - the row alone, with stand-in actions: 11 tests.

Modified, in the list of the plan:

- `src/api/account-calls.ts`, `account-calls.test.ts`, `index.ts` - `useGoogleUnlink` and its tests.
- `src/api/account-mock-scenarios.ts`, `account-mock-scenarios.test.ts` - the call `googleUnlink`, thirteen calls,
  and the change of the ways in after an accepted call.
- `src/features/account/use-ways-in.ts` - `GoogleWayIn`, `GoogleTripResult`, the request of a row with `change`
  and `leave`, the Google row's two actions and one message, and the reader of the trip result.
- `src/features/account/ways-in-section.tsx`, `ways-in-section.test.tsx` - the section renders `GoogleRow` and
  takes `googleResult`; 59 tests of the section with both rows.
- `src/features/account/account-screen.tsx`, `account-screen.test.tsx` - the props `google` and `onGoogleRead`;
  32 tests, 15 of them new.
- `src/app/router.tsx`, `src/app/google-result-search.test.tsx` - the search value of `/account`, its page, and
  29 address tests, 12 of them new.
- `e2e/account.ts`, `e2e/google-ways-in.spec.ts`, `e2e/keyboard.spec.ts` - the step `connectGoogle`, the texts,
  six tests, and the Google button among the tab stops of the account page.
- `docs/README.md` - the app document.

Modified, outside the list of the plan: four files, named under "Deviations from Plan".

## Decisions Made

See `key-decisions` above. The ones a later plan may want to change:

- **A value of the address is read only when the rows show.** While the section shows its failed state the value
  stays in the address, also a value that is no code. It is removed as soon as "Try again" succeeds. The plan asks
  for this for a code; for a value that is no code it is the same rule, so there is one path.
- **The text of a trip result stays when the rows leave and come back.** It is removed by a request of the Google
  row and by leaving the page. The rule "no result is written after 'Try again'" of the design contract is about
  the result of a change, and it still holds for a change.
- **After a connect that the server refused with a request kind, the button is the retry.** Focus stays on it, and
  Enter sends the start again.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The trip to the provider is written once, in `google-block.tsx`**

- **Found during:** Task 1
- **Issue:** The acceptance criterion says the trip is written once and used by the block and the row, and the
  duplication check fails on a copy. The trip was private to `GoogleBlock`, and `google-block.tsx` is not in the
  list of the plan.
- **Fix:** `google-block.tsx` exports `useGoogleTrip`, which holds the three steps the block had (the start
  request, the move, the wait until the page is shown again). The block calls it; its behaviour did not change,
  and its 40 tests pass unchanged.
- **Files modified:** `src/features/account/google-block.tsx`
- **Commit:** `7cf069e`

**2. [Rule 3 - Blocking] The button of a row is written once, in `password-row.tsx`**

- **Found during:** Task 1
- **Issue:** "Remove password" and the button of the Google row are the same button: tonal, unavailable through
  `aria-disabled`, described by its sentence. A second copy in `google-row.tsx` is a clone the duplication check
  reports. The button was private to `password-row.tsx`, which is not in the list.
- **Fix:** The private `RemovePassword` became the exported `WayInButton`, which takes the label, the sentence of
  the only way in, whether the section is busy, and the action. The Password row passes its own texts; its 17
  tests pass unchanged.
- **Files modified:** `src/features/account/password-row.tsx`
- **Commit:** `7cf069e`

**3. [Rule 3 - Blocking] Two helpers of the page notice are exported from `google-notice.tsx`**

- **Found during:** Task 2
- **Issue:** The Google row writes the text of a result code exactly as the page notice does: after the next
  paint, with the look of the code. Both helpers were private to `google-notice.tsx`, which is not in the list.
- **Fix:** `afterNextPaint` and `useNoticeMessage` are exported, and one doc comment names the second user.
  Nothing else in the file changed; its tests pass unchanged.
- **Files modified:** `src/features/account/google-notice.tsx`
- **Commit:** `7a82f54`

**4. [Rule 1 - Bug] One expectation of `session-guards.test.tsx` counted the status elements of the account page**

- **Found during:** Task 2, in the run of the plan's verify command
- **Issue:** The test "while a lost session is asked again, the account page keeps the address and shows no
  checking line" expected one empty status element. The Google row now has a message of its own, so the page
  holds two.
- **Fix:** One line: the expectation is two empty status elements. Nothing else in the file changed.
- **Files modified:** `src/app/session-guards.test.tsx`
- **Commit:** `7a82f54`

### Files changed outside the list of the plan

`src/features/account/google-block.tsx`, `src/features/account/password-row.tsx`,
`src/features/account/google-notice.tsx` and `src/app/session-guards.test.tsx`, each for the reason above. Plan 23,
the other plan of the wave, touches only the backend, so no file is shared.

### Other differences

- **The prop of the section.** The plan hands the value and the callback to the section as two props. The section
  takes one prop, `googleResult`, with both inside: three interfaces with the same two props were a clone.
  `AccountScreen` has the two props the plan names.
- **The request kinds of the connect.** The shared `requestTests` of `screen-cases.tsx` checks a running request
  by the text "Sending…", and a connect shows "Opening Google…". So the section test uses `requestTests` for the
  unlink call and writes the four kinds of the start call with the shared cases and a running test of its own.
  `screen-cases.tsx` is outside the list and did not change.
- **Two earlier expectations of `account-screen.test.tsx`** counted one status element on the loaded page. They
  expect two since the RED commit of Task 2. Between the GREEN commit of Task 1 and that commit the two tests
  failed; the file is in the list of Task 2, not of Task 1.
- **More in the app document than the task names.** It also says thirteen calls in place of ten and names the
  ways in of the account mock, which the notes listed as lagging, because the same paragraphs name the new call.
- **More browser proof than the plan lists.** The tests also prove that a reload shows no result text, that the
  browser that made a change stays signed in, that the Google account of a disconnected account starts a new
  sign-up and opens nothing, and that the password still signs in afterwards.
- **No entry in the defect register.** Nothing of this plan is a stub, so `.planning/WINDOWS.md` was not touched.
- **The requirement was not marked in `REQUIREMENTS.md`.** The caller owns the tracking files of the phase.

## Checks run, on the final tree

| Check | Result |
| ----- | ------ |
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm run lint` (the whole app, `eslint --max-warnings 0 .`) | pass |
| `corepack pnpm run format:check` (the whole app, the docs among it) | pass |
| `corepack pnpm run duplication`, after each task and at the end | 0 clones |
| `corepack pnpm run check:file-names` | pass |
| `corepack pnpm run check:translations`, `check:suppressions`, `check:matrix`, `check:no-backend-calls` | pass |
| Task 1: the five component test files of the plan and `google-block.test.tsx` | 292 passed |
| Task 2: the four component test files of the plan and `google-notice.test.tsx` | 176 passed, 1 failed; after the one-line change below, all pass in the next row |
| Every component test file under `src/features/account`, `src/app` and `src/api` (46 files), once, after the last change of `src` | 1274 passed, 0 failed, 0 skipped |
| Task 3: `playwright test e2e/google-ways-in.spec.ts e2e/keyboard.spec.ts --project=chromium --project=webkit` | 38 passed, 0 skipped |
| The ports 5081 and 5174 after the browser run | no listener: the runner stopped what it started |
| `google-row.tsx` holds no literal text and no `disabled` attribute | pass |

The one failure of the Task 2 run was the expectation of `session-guards.test.tsx` named under the deviations.

Not run, by the rule of the run: `pnpm check`, the whole component suite with coverage, the whole e2e suite,
Firefox, and any backend test.

## Issues Encountered

- The RED run of Task 1 took about six minutes, because most of its failing tests each waited for a part the
  stand-ins never show. A few of its failures showed the failed state of the section: the page's request reached
  the dev server and not the mock worker, after a neighbour test had timed out. They pass with the implementation.
- The duplication check found five clones during the work, one after Task 1 and four after Task 2. Each was
  removed by sharing the code or by writing the test another way; the check was not changed.

## Known limits

- A user who presses "Connect Google" within the two animation frames before a trip result is written sees the
  result replaced by the new request. Nothing is lost: the value is still removed from the address.
- While the section shows its failed state a `google` value stays in the address, so a reload in that state reads
  it again. It is read and removed once the rows show.
- The result text of a disconnect is the finished text of the moment of the press and does not follow a later
  change of the language, which is the rule of `useFormRequest`. The text of a trip result does follow it.
- The open point of the notes still holds: a session that a change of the ways in should end lives until its next
  stamp check. The browser test waits for that check, which the run sets to one second.

## For the owner

Nothing to do. Disconnecting Google asks no confirmation, and the wording of the row is a draft
(`.planning/QUESTIONS.md`, entries 69 and 71).

## User Setup Required

None.

## Known Stubs

None. The stand-ins of the two RED commits were replaced in `7cf069e` and `7a82f54`.

## Notes for later plans

- **The section is complete.** Both rows have their control and their message. Every page that shows the loaded
  account page holds two status elements, one per row; a test finds a message inside the group of its row.
- **Component tests.** `applyAccountMock({ calls: { googleUnlink } })` names the answer of the unlink call; an
  accepted one turns `both` into `password-only`. A connect changes nothing in the mock: a test of its result
  sets the ways in and renders `AccountScreen` with `google` and `onGoogleRead`, or opens the app at
  `/account?google=<value>`.
- **Browser tests.** `connectGoogle(page, answer)` presses "Connect Google" and answers the stand-in;
  `connectResultTexts` holds the four texts of the Google row; `waysInSection` has the texts of both rows.
- **Docs that lag, outside the list (plan 20).** The comment of `sessionSettings` in `playwright.config.ts` says
  the one second exists for one test; "the other browser is signed out after a change" of
  `e2e/google-ways-in.spec.ts` needs it too. The doc comments of `src/api/mock-worker.ts` do not name the ways in,
  and the one of `try-again-button.tsx` names two of its four users. The app document is up to date for the
  section, the calls, the mock and the spec.
- **For the code review.** `use-ways-in.ts` now holds the state of the section, the two shared status hooks and the
  reader of the trip result; it wants to be split. `afterNextPaint` and `useNoticeMessage` fit `google-result.ts`
  or a file of their own better than `google-notice.tsx`. `requestTests` of `screen-cases.tsx` could take the
  running text, so a connect can use it.

## Threat Flags

None. The plan adds no route and no request beyond the unlink call and the start call the threat model names. The
`google` value of `/account` is compared with four fixed codes and never rendered (T-03-72), and "connected" needs
the agreement of the ways-in answer; the unavailable button of the last way in sends nothing, and the server
refuses anyway (T-03-73). No package was installed (T-03-SC).

## Next Phase Readiness

The screens of the phase are complete: a user can hold a password, a Google link or both, and move between them on
the account page. What is left for the phase is the docs pass of plan 20 and the review plans.

## Self-Check: PASSED

- The two created files and this summary exist.
- The six commits `142f058`, `7cf069e`, `994d364`, `7a82f54`, `e119ec6` and `0919008` are in the history of the
  branch.
