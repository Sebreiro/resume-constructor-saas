---
phase: 02-accounts
plan: 29
subsystem: ui
tags: [react, tanstack-query, tanstack-router, vitest-browser, msw, i18n, forms, session]

requires:
  - phase: 02-accounts
    provides: "Plan 27: the six pages with their titles, the field checks, the form texts, useFormRequest, EmailField, account-pages.module.css, and the test helpers screen-harness.tsx and screen-cases.tsx"
  - phase: 02-accounts
    provides: "Plan 26: useSignIn, useResendVerification, sessionQueryOptions, toRequestDisplayState, applyAccountMock and sentAccountRequests of the api module"
  - phase: 02-accounts
    provides: "Plans 03, 04 and 06: PasswordField, FormMessage, PageTitle with focusPageTitle, Button, RichText, textLinkClassName and the texts of the account namespace"
provides:
  - "SignInScreen: the complete sign-in page at /sign-in"
  - "SignInResend: the tonal button 'Send the e-mail again' of the answer 'address not verified'"
  - "AccountScreen: the complete account page at /account in its three states"
  - "Component tests of both pages against the mocked API"
affects: [02-31, 02-32, guards, header, e2e]

actuals:
  tokens: 14920
  tasks: 2
  commits: 6
plan_head_before: 0cc88e14d16f612d41bb7edf22f416203ff0773e
plan_head_after: f1720aff64c83918934d3c8a3019a998a352a6c7

tech-stack:
  added: []
  patterns:
    - "A form with more than one field keeps the error of each field as codes in its own state, sets every line anew on a submit, and moves focus to the first field with an error"
    - "A page that needs the field errors of a refused request at the moment of the answer keeps the rejection of the call beside the outcome of useFormRequest's send"
    - "A page that shows a failed query with 'Try again' keeps the query's error while the query asks again, so the button with keyboard focus stays on the page"
    - "A component test puts an error into a query after the render: a query in the error state with no data is asked again when a page mounts"

key-files:
  created:
    - src/frontend/user-app/src/features/account/sign-in-resend.tsx
    - src/frontend/user-app/src/features/account/sign-in-screen.test.tsx
    - src/frontend/user-app/src/features/account/account-screen.module.css
    - src/frontend/user-app/src/features/account/account-screen.test.tsx
  modified:
    - src/frontend/user-app/src/features/account/sign-in-screen.tsx
    - src/frontend/user-app/src/features/account/account-screen.tsx

key-decisions:
  - "The sign-in page calls no navigation function and reads no session: the sign-in call ends after the session was asked again, and the guards of plan 31 move the user"
  - "The remembered 'not verified' address leaves on every submit the form accepts (a submit that fails the browser's check included) and on a change of the e-mail field; a change of the password field keeps it"
  - "A field error of the server for the request of 'Send the e-mail again' is shown on the fields of the form, as one of the sign-in request is: both go through the same send of the page"
  - "While 'Try again' runs on the account page, the status line holds 'Checking your session…', the old problem is gone, and the button stays with aria-disabled"
  - "An aborted session request is shown as a failed one on the account page, so the page never waits without a way on"
  - "The account page shows the title only for a signed-out answer and for a signed-in answer without an address"

patterns-established:
  - "Field lines of a multi-field form: `useFieldLines(inputs)` gives `lines`, `show(errors)` and `hide(field)`; the line of the first failed field is an alert when focus was already in that field"
  - "The send-again part takes the page's `send` (`FormRequest[\"send\"]`), so its result is written into the page's one form message"

requirements-completed: [ACCT-02, ACCT-03]

coverage:
  - id: D1
    description: "The sign-in form: first paint, the checks of the browser, one request with the trimmed address and the password as typed, the running request, the four request kinds, field errors of the server, and the links"
    requirement: ACCT-03
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#a good form sends one request with the trimmed address and the password as typed"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#while a signIn request runs the page shows it, and a second submit sends nothing"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#field errors of the server show on their fields, and focus moves to the first of them"
        status: pass
    human_judgment: false
  - id: D2
    description: "The answers of a sign-in: signed in in the session data with no success text, one text for a wrong address or password with the session untouched, one text for too many attempts"
    requirement: ACCT-03
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#after a successful sign-in the session data is signed in and the page shows no success text"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#'wrong address or password' shows its one text, with no trace id line, and leaves the session"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#after a successful sign-in and the leave of the page, no call of the page keeps the password"
        status: pass
    human_judgment: false
  - id: D3
    description: "The button 'Send the e-mail again' after the answer 'address not verified': its place, the address it sends, its result in the same status element, its running request, and when it leaves"
    requirement: ACCT-02
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#'address not verified' shows its text and the button, under the form message and above the links"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#the result of the button is written into the same status element, and the button keeps focus"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#while the button's request runs it has aria-disabled, and a second press sends nothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "The account page: checking, the failed session request in the four kinds with 'Try again', the address as one pair of a description list, a long address, the signed-out answer, Spanish"
    requirement: ACCT-03
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/account-screen.test.tsx#signed in: the title and one pair, the label and the address in a description list, nothing else"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/account-screen.test.tsx#when 'Try again' succeeds, the pair is shown and the title has focus"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/account-screen.test.tsx#a long address breaks inside 560 px and the page does not scroll sideways at 320 px"
        status: pass
    human_judgment: false
  - id: D5
    description: "The look of the two pages in a real window, in both languages"
    verification: []
    human_judgment: true
    rationale: "The tests measure gaps, font sizes and widths; nobody has looked at the pages"

duration: 34min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 29: The sign-in page with its send-again part, and the account page Summary

**The sign-in form with field lines, one text per problem code and the tonal button "Send the e-mail again" after
"address not verified"; the account page that shows checking, a failed session request with "Try again", or the
address as one pair of a description list.**

## Performance

- **Duration:** 34 min
- **Started:** 2026-12-31T14:52:48Z
- **Completed:** 2026-12-31T15:27:00Z
- **Tasks:** 2 of 2
- **Files modified:** 6 (4 created, 2 changed)

## Accomplishments

- **The sign-in page.** A native form with `noValidate`: `EmailField` with `autoComplete="username"`, the password
  field with `autoComplete="current-password"`, "Show password", no hint and no `maxLength`, the primary button,
  the form message, then the link to the forgot-password page and the line with the link to the sign-up page. A
  submit checks the address by the server's rule and the password only for being there. A failed check sends
  nothing, marks each failed field and moves focus to the first of them; when focus is already there, that line is
  a new alert on every submit. A good form sends the trimmed address and the password as typed. The page shows no
  success text and moves nowhere.
- **The answers.** "Wrong address or password" and "too many attempts" are one text each, with no trace id line;
  the first leaves the session data as it was. Field errors of the server show on their fields, with focus on the
  first. The four request kinds come from the shared tests.
- **The send-again part.** After "address not verified" the page remembers the address it sent, and `SignInResend`
  shows the tonal button under the form message and above the links, 16 px from each. A press sends that address
  through the page's `send`, so "Sending…" and the result are written into the same status element. The button
  keeps keyboard focus through its request and its result, and leaves on the next submit and on a change of the
  e-mail field.
- **The account page.** It reads the one session query and shows its title in every state. No answer yet: one
  status line "Checking your session…". A failed request with no answer: the shared text of the kind as an alert,
  the trace id line, and "Try again". While "Try again" runs the block is busy, the status line says "Checking
  your session…" and the button waits with `aria-disabled`; when it gives an answer, focus goes to the title; when
  it fails again, the alert is a new element. A signed-in answer shows the label and the address as one `dt` and
  one `dd`; a signed-out answer shows the title only. A refetch with an answer on the page keeps the pair.

## Task Commits

1. **Task 1: The sign-in page**
   - `678e520` test: the failing tests of the page
   - `9e3d1bf` test: one expectation laid out as the formatter writes it
   - `3d10403` feat: `sign-in-screen.tsx`, `sign-in-resend.tsx`
2. **Task 2: The account page**
   - `9e4265d` test: the failing tests of the page
   - `9123e6a` test: the Spanish failed text the test expects, as the whole sentence
   - `f1720af` feat: `account-screen.tsx`, `account-screen.module.css`

## Test-first record

**Task 1, RED.** Command: `corepack pnpm exec vitest run --project component
src/features/account/sign-in-screen.test.tsx --testTimeout=6000 --reporter=tap-flat`, exit 1, 32 tests, 32
failed, none passed. The target "first paint: two empty fields, no hint, no message, the two links, and focus not
moved" was run alone with the JUnit reporter; that unchanged report gave `RED_EVIDENCE_OK`
(`target_test_failed`). Semantic assessment: the target ran and failed on the planned expectation (the e-mail field
is not on the page, which held the title only), with no load, fixture or syntax fault. Before this run one test
named a constant that a later line of the same test shadowed; the type check found it and the name was changed
before the RED commit.

**Task 1, GREEN.** 32 tests of `sign-in-screen.test.tsx` and 9 of `account-pages.test.tsx` pass.

**Task 2, RED.** Command: the same with `account-screen.test.tsx`, exit 1, 15 tests, 15 failed, none passed. The
target "signed in: the title and one pair, the label and the address in a description list, nothing else" was run
alone and gave `RED_EVIDENCE_OK` (`target_test_failed`). Semantic assessment: the target ran and failed on the
planned expectation (the address is not on the page, which read no session).

**Task 2, GREEN.** 15 tests of `account-screen.test.tsx` pass. One expectation of the RED commit was wrong and was
corrected in a tests-only commit before the implementation: the text matcher compares the whole text, and the test
held the first sentence of the Spanish failed text only. Two changes were made to the page by hand and reverted, to
see what the tests catch: without the focus move the test "when 'Try again' succeeds…" fails; without the guard in
"Try again" the test of the second press still passes, because the query library does not start a second request
for a query that has no data. The guard stays, so the page does not depend on that.

**REFACTOR.** No commit.

## Checks run

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm exec eslint --max-warnings 0 src/features/account` | pass |
| `vitest run --project component` on `sign-in-screen.test.tsx` and `account-pages.test.tsx` (Task 1) | 41 of 41 pass |
| `vitest run --project component` on `account-screen.test.tsx` and `sign-in-screen.test.tsx` (Task 2) | 47 of 47 pass |
| `vitest run --project component` on `account-pages.test.tsx` after Task 2 | 9 of 9 pass |
| `corepack pnpm run duplication` | pass, no clone |
| `corepack pnpm run check:translations` | pass |
| `prettier --check` on the six files | pass |

Not run, by the rules of the run: `pnpm check`, `check:full`, the whole component project with its coverage
thresholds, the browser tests and the backend tests.

## Files Created/Modified

- `sign-in-screen.tsx` - the page, `useSignInForm`, `useFieldLines`, the two links.
- `sign-in-resend.tsx` - `SignInResend`: `address`, `send`, `isSending`.
- `sign-in-screen.test.tsx` - 32 tests.
- `account-screen.tsx` - the page, the status block, the pair.
- `account-screen.module.css` - the pair, and the two spacing rules of the status block.
- `account-screen.test.tsx` - 15 tests.

All six are in `src/frontend/user-app/src/features/account/`. No file outside the plan's list was changed.

## Decisions Made

- **No navigation and no session read on the sign-in page.** The page has links only. The test of a successful
  sign-in reads the session data from the query client of the harness.
- **When the remembered address leaves.** On every submit the form accepts, also one that fails the browser's
  check, and on a change of the e-mail field. A submit while a request runs is ignored and changes nothing.
- **Which field has the error, at the moment of the answer.** The outcome of `send` says that the server refused a
  field of the page, not which one, and the hook's `fieldErrors` arrive with the next render. The page needs the
  first refused field at once, to move focus and to decide whether its line is an alert. So `sendKeepingRefusal`
  keeps what the call rejected with beside the outcome, and the page reads the fields from it with
  `fieldErrorsOfPage`, the function the hook uses.
- **"Try again" on the account page.** The old problem leaves while the request runs, as the UI contract says for
  every running request, and the status line holds "Checking your session…". The page keeps the query's error for
  that time, so the button stays on the page with focus on it.
- **A signed-in answer without an address** shows the title only. The server always sends the address; the
  contract allows it to be missing.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The CSS module holds two spacing rules beside the pair**
- **Found during:** Task 2
- **Issue:** The plan says the module holds the pair only and the status block is `FormMessage`. The form message
  brings 16 px above itself, the UI contract asks for 24 px under the title and for "Try again" 16 px under the
  message, as on the start screen. No class of `account-pages.module.css` gives either: the 8 px of its `text`
  class collapses with the 16 px of the message inside it.
- **Fix:** `account-screen.module.css` has `status` (a 560 px column, 8 px above, which does not collapse) and
  `retry` (16 px above the button).
- **Verification:** the tests measure 24 px between the title and the status line and between the title and the
  pair.
- **Committed in:** `f1720af`

**2. [Rule 1 - Bug] How a test puts a failed session request on the page**
- **Found during:** Task 2
- **Issue:** The plan says a query error is seeded in the cache. The harness makes its query client inside
  `renderScreen`, and a query in the error state with no data is asked again when the page mounts, so an error
  seeded before the render never reaches the page.
- **Fix:** `failSession` waits until the session query rests after the render and then sets its state to the error
  of the row, with no data. One more test uses the `failed` session mock, so a real failed request is shown too.
- **Committed in:** `9e4265d`

### Additions the plan does not name

- Tests beyond the behaviour list: the alert line after Enter in the empty e-mail field, a malformed address, an
  empty password, a long password sent whole and shown nowhere, the mutation cache empty after the page leaves, a
  problem of the button's request, the button staying on a change of the password field, a field error on the
  field that has focus, an address with markup shown as text, and a real failed session request with its trace id
  and none of the server's text.
- `TryAgainButton` is a small component of `account-screen.tsx`. The duplication check took the button inside the
  status block as a copy of the start screen's; see the notes below.
- The tests-only commits `9e3d1bf` and `9123e6a`.

---

**Total deviations:** 2 auto-fixed (1 missing critical, 1 bug in the plan's test approach).
**Impact on plan:** No change of scope. Both keep the look and the proofs the plan asks for.

## Issues Encountered

- **The browser port was taken twice** by another builder ("Port 63315 is already in use"; the TAP report then
  reads `1..0`). Each run was repeated after a wait.
- **`toHaveTextContent("…")` with a string compares the whole text.** A part of a sentence does not match.
- **The duplication check found two copies**, both fixed in this plan's files: the typed `submit` handler of the
  form (now `SubmitEventHandler<HTMLFormElement>`), and the JSX of the "Try again" button (now a component of its
  own).

## Known Stubs

None. The two pages of this plan are complete; `sign-in-screen.tsx` and `account-screen.tsx` no longer show the
title only. Nothing was added to `.planning/WINDOWS.md`, which the caller owns in this run.

## For the owner

- The look of the two pages was not judged by a person: the tests measure gaps, sizes and widths only.

## Notes for later plans

- **Wanted in shared files, not done here** (each is outside this plan's list):
  1. `use-form-request.ts`: the outcome `fieldErrors` could carry the errors by field
     (`{ kind: "fieldErrors", errors }`). Then `sendKeepingRefusal` and `refusedErrors` of `sign-in-screen.tsx`
     leave, and a form with several fields needs no copy of them. The sign-up form of plan 28 has the same need, so
     the duplication check on the merged tree may find its field lines close to `useFieldLines` of this plan.
  2. `use-form-request.ts` or `form-texts.ts`: one exported function from a `FormProblem` and an alert key to the
     `problem` prop of `FormMessage`. `useSessionMessage` of `account-screen.tsx` writes that mapping a second
     time, in other words, because the hook's is private.
  3. `shared/ui`: a "Try again" button, or the whole status block of a failed request. The start screen and the
     account page each hold their own, and the verification page of plan 30 needs the same block.
- **For the guards of plan 31.** The sign-in page moves nowhere after a sign-in: when `useSignIn` resolves, the
  session data already reads signed in. The account page shows the title only for a signed-out answer. Both pages
  move no focus on a first load. After "Try again" gives an answer, the account page has already put focus on the
  title.
- **`SignInResend`** takes `address` (`string | undefined`), `send` and `isSending`, and renders nothing without
  an address.
- **Tests.** A query in the error state with no data is asked again when a page mounts: put the error into the
  query after the render (`failSession` in `account-screen.test.tsx`). The query library reuses a running request
  of a query that has no data, so a second `refetch` sends nothing there; with data it ends the running request
  and starts a new one. Session requests are counted with a spy on `fetch`. `setQueryData` on the session key
  puts any address on the account page.

## Threat Flags

None. No new route, request, storage or trust boundary. T-02-98 is covered by the one text of
`InvalidCredentials` and its test, which also sees that no field is marked; T-02-99 by the test "an address with
markup is shown as text"; T-02-100 by the test of the empty mutation cache after the page leaves; T-02-SC: no
package was installed.

## Next Phase Readiness

Ready for plan 31 (the guards, the header and the duplication check on the merged tree). No blocker.

## Self-Check: PASSED

- The six files of the plan exist in `src/frontend/user-app/src/features/account/`.
- The six commits `678e520`, `9e3d1bf`, `3d10403`, `9e4265d`, `9123e6a` and `f1720af` are on this branch.
- The acceptance criteria of both tasks were run again after the last change: the tests pass, the sign-in screen
  calls no navigation function and sets no attribute of an e-mail input, the sign-in test file declares no table of
  request kinds, the address is text inside a `dd`, and the feature imports nothing of `@/features/start`.
