---
phase: 02-accounts
plan: 28
subsystem: ui
tags: [react, tanstack-router, i18next, forms, accessibility, vitest, msw]

requires:
  - phase: 02-accounts
    provides: "Plan 27: the account feature with its six title-only pages, field-checks.ts, form-texts.ts, useFormRequest, EmailField, EmailRequestForm, account-pages.module.css, renderScreen and the shared screen cases"
  - phase: 02-accounts
    provides: "Plan 26: useSignUp, useResendVerification, useForgotPassword, toRequestDisplayState, applyAccountMock and sentAccountRequests"
  - phase: 02-accounts
    provides: "Plans 03, 04, 06 and 10: the shared UI parts, RichText, the account texts and the version names of the documents"
provides:
  - "InboxView (inbox-view.tsx): the view that takes a form's place after a request that went well, of the kind verify or reset, with 'Send the e-mail again' and 'Use another address'"
  - "useInboxSwitch (inbox-view.tsx): which of its two views a page shows, the address of the last request that went well, and the focus move to the title after each change of view"
  - "SignUpForm (sign-up-form.tsx) and the sign-up page at /sign-up: the three fields, the browser's checks, the request, the server's field errors and problems"
  - "The forgot-password page at /forgot-password: the sentence, the one-field form, the link back, and the inbox view of the reset kind"
  - "sign-up-screen.module.css: the classes help, consent and line"
affects: [02-29, 02-30, 02-31, 02-32]

actuals:
  tokens: 15689
  tasks: 3
  commits: 8
plan_head_before: 0cc88e14d16f612d41bb7edf22f416203ff0773e
plan_head_after: 942575a882c07e4ac14de677b5ec9a3836b9724a

tech-stack:
  added: []
  patterns:
    - "A page with a form and an inbox view keeps its view in useInboxSwitch; the hook keeps the address only, so no page gets a password back"
    - "A form with several fields keeps the shown errors in one state with a count; the line of the first failed field is an alert only when focus was already on that field"
    - "The server's field errors of a form are read from the rejected call with fieldErrorsOfPage and shown through the same line as the browser's checks"
    - "A test reads the status element and the alerts through role locators, never through copied reader functions"

key-files:
  created:
    - src/frontend/user-app/src/features/account/inbox-view.tsx
    - src/frontend/user-app/src/features/account/inbox-view.test.tsx
    - src/frontend/user-app/src/features/account/sign-up-form.tsx
    - src/frontend/user-app/src/features/account/sign-up-screen.module.css
    - src/frontend/user-app/src/features/account/sign-up-screen.test.tsx
    - src/frontend/user-app/src/features/account/forgot-password-screen.test.tsx
  modified:
    - src/frontend/user-app/src/features/account/sign-up-screen.tsx
    - src/frontend/user-app/src/features/account/forgot-password-screen.tsx

key-decisions:
  - "After 'Use another address' the sign-up form comes back with the address kept, the consent still ticked and the password empty: the documents were accepted, not an address"
  - "The reset kind of the inbox view reads the problem texts of the forgot-password page, whose request it repeats"
  - "The help text of the inbox view sits 16 px under the text through a class of the plan's own CSS module, because the shared CSS module has no such class and is not this plan's file"
  - "A failed check of the sign-up form removes the old form message, as the one-field form does"
  - "A field error of the server for a field the sign-up form lacks shows the failed text in the form message"
  - "The sign-up page and the forgot-password page share one hook for the change of view, so the focus rule is written once"

patterns-established:
  - "A screen test has one function that renders the page, fills the form with good values and submits it; requestTests takes it and the other tests start from it"
  - "A result that must not depend on the address is tested with two addresses and one expected page"

requirements-completed: [ACCT-01, ACCT-02, ACCT-05, ACCT-08]

coverage:
  - id: D1
    description: "The inbox view: its title, the text of its kind with the address shown as text, the help text, two tonal buttons, the link to sign-in; send again with its running state, its sent text and its problems; another address; a long address at 320 px in both languages"
    requirement: "ACCT-01, ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/inbox-view.test.tsx (16 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The sign-up page: first paint, the browser's checks with focus on the first failed field and a new alert on a repeated failed submit, no request without the tick, the request body, the language, the running request, the request kinds, the server's field errors and problems, the kept values, the consent links, the inbox view with send again and another address, the link to sign-in, 320 px in both languages"
    requirement: "ACCT-01, ACCT-02, ACCT-08"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/sign-up-screen.test.tsx (30 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The forgot-password page: first paint, Enter in the empty field, one request with the address without blanks, the running request, the request kinds, the inbox view of the reset kind for every address, send again, another address, too many attempts"
    requirement: "ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/forgot-password-screen.test.tsx (12 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The title of each of the six account pages is still its one h1 in English and in Spanish"
    requirement: "ACCT-01, ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/account-pages.test.tsx (9 tests, of plan 27)"
        status: pass
    human_judgment: false

duration: 45min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 28: The sign-up page, the forgot-password page and the inbox view Summary

**The sign-up page and the forgot-password page now work against the mocked API in every state the UI contract
names: the sign-up form checks its three fields in the browser, sends nothing without the consent, shows the
server's field errors on their fields, and both pages end in one inbox view that reads the same for every
address.**

## Performance

- **Duration:** 45 min
- **Started:** 2026-12-31T14:52:40Z
- **Completed:** 2026-12-31T15:38:00Z
- **Tasks:** 3
- **Files modified:** 8 (6 created, 2 changed)

## Accomplishments

- **The inbox view.** `InboxView` shows the title, the text of its kind with the address, the help text, the two
  tonal buttons, the form message and the link to the sign-in page. "Send the e-mail again" runs the call the page
  passes through `useFormRequest`: the block is busy, the button keeps focus, a second press starts nothing, and
  the one status element holds "Sending…" and then the sent text. The address is a value of a translated text, so
  markup in it is shown as text.
- **The sign-up page.** `SignUpForm` is a native form with `noValidate`. A submit runs `checkEmail`,
  `checkNewPassword` and `checkConsent`; a failed check sends nothing, marks each failed field and moves focus to
  the first, and the line of that field is a new alert when focus was already on it. A good form sends the address
  without the blanks around it, the password as typed, the acceptance, both version names of the documents and
  the interface language. The password input has no greatest length. The server's field errors show on their
  fields with the server's limit; every other problem shows in the form message. The page keeps no password.
- **The forgot-password page.** The page holds the sentence, `EmailRequestForm` with the forgot-password call, and
  the link back. It has no form element, no text field and no submit handler of its own.
- **One switch for both pages.** `useInboxSwitch` keeps which view shows and the last address, and moves focus to
  the title after each change of view and never on the first load.

## Task Commits

| Task | Step | Commit | What |
|------|------|--------|------|
| 1 | RED | `6e9e6f8` | Failing tests for the inbox view, with a title-only stub |
| 1 | GREEN | `ed7a6e1` | The inbox view and the `help` class |
| 1 | test repair | `5b06c2f` | The inbox view tests read the status element and the alerts by role |
| 2 | RED | `0c578ff` | Failing tests for the sign-up page, with an empty form stub |
| 2 | GREEN | `435023e` | The sign-up form, the sign-up page, the switch of views, the `consent` and `line` classes |
| 2 | test repair | `40d0ea4` | The sign-up tests take the request kinds from the shared rows |
| 3 | RED | `7636c9b` | Failing tests for the forgot-password page |
| 3 | GREEN | `942575a` | The forgot-password page |

## Test-first record

Each RED run used the stub of the page, so every test loaded and failed on an expectation. Each record under
`.gsd/tdd-evidence/02-28/` (ignored by git) was checked with `gsd-tools check tdd-red-evidence`.

| Task | RED run of the whole file | Target test run alone | Verdict | GREEN |
|------|---------------------------|-----------------------|---------|-------|
| 1 | 16 tests, 16 failed, exit 1 | "the verify view shows its title, the text with the address, the help text, two buttons and the link to sign-in": failed, the text with the address was not found | `RED_EVIDENCE_OK`, `target_test_failed` | 16 of 16 pass |
| 2 | 30 tests, 30 failed, exit 1 | "first paint: empty fields, the box not ticked, no error line, an empty message, focus not moved": failed, the e-mail field was not found | `RED_EVIDENCE_OK`, `target_test_failed` | 30 of 30 pass |
| 3 | 12 tests, 12 failed, exit 1 | "first paint: the title, the sentence, one empty field, the button, the link back, focus not moved": failed, the sentence was not found | `RED_EVIDENCE_OK`, `target_test_failed` | 12 of 12 pass |

In each target run the test ran and failed on the planned expectation, because the stub renders the title only (or
an empty form). No run failed on loading, on a fixture or on syntax. Two target runs first hit the shared browser
port; those runs were thrown away and repeated, and only the repeated run is the evidence.

## Checks run

All from `src/frontend/user-app`, on the final tree unless a row says otherwise.

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm exec eslint --max-warnings 0 src/features/account` | pass |
| `corepack pnpm exec prettier --check src/features/account` | pass |
| `corepack pnpm run duplication` | pass, 0 clones |
| `corepack pnpm run check:translations` | pass |
| `vitest run --project component` on `forgot-password-screen.test.tsx`, `sign-up-screen.test.tsx`, `inbox-view.test.tsx`, `account-pages.test.tsx` | pass, 4 files, 67 tests |
| Task 2 verify (typecheck, eslint, the sign-up, inbox view and account pages tests, duplication) | pass, 3 files, 55 tests |
| Task 3 verify (typecheck, eslint, the forgot-password and sign-up tests, duplication, translations) | pass, 2 files, 42 tests |
| The password input has no `maxLength` (`grep` over the two sign-up files, and a test) | pass |
| `forgot-password-screen.tsx` has no `<form`, `TextField`, `onSubmit` | pass |
| No test file of the plan declares a table of request kinds | pass, after `40d0ea4` |
| No request is recorded in a test in which the box is not ticked | pass: those tests expect an empty list of requests after a wait |

Not run, by the rules of this run: `pnpm check`, `pnpm check:full`, the whole component project, the e2e tests and
the backend tests.

## Files Created/Modified

- `src/frontend/user-app/src/features/account/inbox-view.tsx` - `InboxView`, `useInboxSwitch`
- `src/frontend/user-app/src/features/account/inbox-view.test.tsx` - 16 tests
- `src/frontend/user-app/src/features/account/sign-up-form.tsx` - `SignUpForm` and its fields
- `src/frontend/user-app/src/features/account/sign-up-screen.tsx` - the page: the form or the inbox view
- `src/frontend/user-app/src/features/account/sign-up-screen.module.css` - the classes `help`, `consent`, `line`
- `src/frontend/user-app/src/features/account/sign-up-screen.test.tsx` - 30 tests
- `src/frontend/user-app/src/features/account/forgot-password-screen.tsx` - the page
- `src/frontend/user-app/src/features/account/forgot-password-screen.test.tsx` - 12 tests

No file outside the plan's list was changed.

## Decisions Made

- **The consent keeps its tick after "Use another address".** The plan flags this as its assumption; the form comes
  back with the address, the tick and an empty password.
- **The reset kind reads the problem texts of the forgot-password page**, because it repeats that page's request.
- **A failed check of the sign-up form removes the old form message**, so a page never shows an old problem beside
  new error lines.
- **The alert rule of the sign-up form.** Showing errors moves focus to the first failed field. When focus is
  already there, the line of that field gets a new alert key, so a screen reader hears a repeated failed submit.
  The consent box has no alert key of its own in the shared checkbox, so its line is read as its description after
  the focus move.
- **The trimmed address is tested through the form's first value.** An e-mail input drops the blanks around a typed
  address, so one test renders `SignUpForm` with an address with blanks around it and reads the request body.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The help text needed a class the shared CSS module does not have**
- **Found during:** Task 1
- **Issue:** The UI contract puts the help text 16 px under the text. `account-pages.module.css` has only `text`
  (8 px), and it is a file of plan 27 that this wave must not change.
- **Fix:** The class `help` is in `sign-up-screen.module.css`, a file of this plan, and `inbox-view.tsx` imports it.
  The file is listed under Task 2 and was created in Task 1's GREEN commit.
- **Files modified:** `sign-up-screen.module.css`, `inbox-view.tsx`
- **Commit:** `ed7a6e1`

**2. [Rule 1 - Bug] A copied block in the inbox view tests failed the duplication check after the GREEN commit**
- **Found during:** Task 1
- **Issue:** The duplication check ran after the commit instead of before it, and found one clone of 14 lines
  between `email-request-form.test.tsx` and `inbox-view.test.tsx`: the functions that read the status element and
  the alerts.
- **Fix:** The tests read both through role locators. The check passes with 0 clones. Every later commit ran the
  check first.
- **Files modified:** `inbox-view.test.tsx`
- **Commit:** `5b06c2f`

**3. [Rule 1 - Bug] The sign-up tests declared a list of request kinds**
- **Found during:** Task 3, on reading its acceptance criteria
- **Issue:** The test of the kept values ran over a list of three kinds written in the file; no test file of the
  plan may declare a table of request kinds.
- **Fix:** The test runs over `mockedRequestKindCases` of the shared cases.
- **Files modified:** `sign-up-screen.test.tsx`
- **Commit:** `40d0ea4`

### Additions the plan does not name

- **`useInboxSwitch`** in `inbox-view.tsx`. The two pages would otherwise each hold the same state and the same
  focus effect, which the duplication check refuses. The hook is exported from a file of the plan.
- **Private parts of `sign-up-form.tsx`:** `useShownErrors`, `useSignUpRequest`, `SignUpFields`, `ConsentLabel`,
  `SignInLine`. They keep each function body within 60 lines.
- **Tests beyond the plan's list:** an address with markup is shown as text (T-02-94); the result of a sign-up is
  the same for every address (T-02-95); a field error of the server on the field that has focus is an alert; the
  forgot-password form sends again after "Use another address".

## Issues Encountered

- **The shared browser port.** Other builders held port 63315 during many runs. A run then ends with "Port 63315 is
  already in use", or with a report of zero tests and exit code 1. Each such run was repeated after a wait of 40
  to 45 seconds; no run needed more than four attempts.
- **Lint rules met on the way:** a ref passed in an object counts as a ref read during render, and a ref variable
  must end in `Ref`; the form passes three separate ref props. A destructuring pattern in the first place of
  `useState` is refused.
- **A copied submit handler.** The submit handler of the sign-up form matched the one of `EmailRequestForm` over 9
  lines; the form now prevents the default in its `onSubmit` and calls a handler without arguments.

## Known Stubs

None. The two title-only pages of plan 27 that this plan owns are built, and the empty form stub of the RED commit
`0c578ff` is replaced in `435023e`. A scan of the plan's files finds no placeholder text.

## For the owner

Nothing in this plan needs a person. One point is worth a look in review: the consent stays ticked when the
sign-up form comes back after "Use another address", as the plan assumes.

## Notes for later plans

- **A page with a form and an inbox view** uses `useInboxSwitch()` from `inbox-view.tsx`: `inboxAddress` (show the
  inbox view when defined), `lastAddress`, `showInbox(address)`, `showForm()`. It calls `focusPageTitle()` itself.
- **Suggested change in a shared file, not made here:** move
  `.help { max-width: 560px; margin: 16px 0 0; overflow-wrap: anywhere; }` from `sign-up-screen.module.css` into
  `account-pages.module.css`, and read it in `inbox-view.tsx` as `styles["help"]`. Nothing breaks without it.
- **`SignUpForm` props:** `initialAddress`, `initialConsent`, `onSent(email)`; `onSent` gets the address without
  blanks around it.
- **Duplication check and tests:** a helper pair that reads `[role='status']` and `[role='alert']` with
  `querySelector` in two test files is a clone. Use `screen.getByRole("status")` and `screen.getByRole("alert")`,
  with `.element().textContent` and `.elements()`.
- **A vitest run that reports zero tests with exit code 1** is a run that did not start because the port was busy.
  Repeat it; do not read it as a result.

## Threat Flags

None. The plan adds no endpoint, no storage and no new trust boundary. T-02-94 is covered by the markup test of
the inbox view, T-02-95 by the tests with two addresses on both pages and by the one sent text of "Send the e-mail
again", T-02-96 by the test of the two consent links (`target` and `rel`), T-02-97 by the tests that expect no
request without the tick. No package was installed.

## Next Phase Readiness

Ready for plans 31 and 32. No blocker.

## Self-Check: PASSED

The eight files of the plan exist, and the eight commits of the table are ancestors of the branch head.
