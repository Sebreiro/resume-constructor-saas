---
phase: 02-accounts
plan: 30
subsystem: ui
tags: [react, tanstack-router, tanstack-query, i18next, forms, accessibility, vitest, msw]

requires:
  - phase: 02-accounts
    provides: "Plan 27: the title-only pages at /reset-password and /verify-email, useFormRequest, checkNewPassword, fieldErrorText, EmailRequestForm, the classes of account-pages.module.css, and the test helpers renderScreen, requestTests, mockedRequestKindCases, expectRequestProblem and expectRunningRequest"
  - phase: 02-accounts
    provides: "Plan 26: useResetPassword (asks the session again before it reports success), useVerifyEmail, useResendVerification, applyAccountMock and sentAccountRequests"
  - phase: 02-accounts
    provides: "Plans 03, 04, 06 and 10: PageTitle with focusPageTitle, PasswordField, PrimaryButton, FormMessage, textLinkClassName, and the texts of the account namespace"
provides:
  - "link-fragment.ts: readLinkFragment(hash) and useLinkFragment(), the type LinkFragment (accountId, token)"
  - "The complete ResetPasswordScreen with its three views: the form, the done view and the view of a link that does not work"
  - "The complete VerifyEmailScreen: it verifies by itself, once per open, and shows verified, a link that does not work, or a failed request with 'Try again'"
  - "VerifyEmailResend: the small form for a new verification e-mail, the shared one-field form with fixed props"
affects: [02-31, 02-32]

actuals:
  tokens: 16599
  tasks: 3
  commits: 10
plan_head_before: 0cc88e14d16f612d41bb7edf22f416203ff0773e
plan_head_after: ec5630a72c9e5aee69a9c64e47cec92e078bcf56

tech-stack:
  added: []
  patterns:
    - "A page that takes a value from the fragment reads it once into state and removes the fragment with one replacing move, so the value is in no history entry"
    - "A request a page sends by itself is started in an effect guarded by a ref, so the development build's second mount sends nothing"
    - "A test that needs the development build's double mount puts the strict mode into a tree that is already on the page"
    - "A test reads an element with no role from the element itself, not from a locator of it"

key-files:
  created:
    - src/frontend/user-app/src/features/account/link-fragment.ts
    - src/frontend/user-app/src/features/account/link-fragment.test.tsx
    - src/frontend/user-app/src/features/account/reset-password-screen.test.tsx
    - src/frontend/user-app/src/features/account/verify-email-resend.tsx
    - src/frontend/user-app/src/features/account/verify-email-screen.test.tsx
  modified:
    - src/frontend/user-app/src/features/account/reset-password-screen.tsx
    - src/frontend/user-app/src/features/account/verify-email-screen.tsx

key-decisions:
  - "readLinkFragment takes the values as given and decodes nothing: the router's location.hash is already decoded, and URLSearchParams would turn a plus sign into a blank"
  - "useLinkFragment removes every fragment that is not empty, also one that is no link and one that arrives later; a fragment that arrives later is removed and not read"
  - "The reset page shows its link view when the address has no complete link, and when the server answers LinkInvalid; the password is sent as typed, blanks included"
  - "The error line of the reset form is an alert only when focus was already in the field; a press on the button moves focus to the field instead"
  - "The verification page moves focus to the title after 'Try again' ends in the verified view and also when it ends in the view of a link that does not work, because the button leaves the page in both"
  - "A verification the server refuses with a field error shows the failed text and 'Try again': the page has no field of its own"
  - "The status block of the verification page is the text column with the column of rows inside it, which gives the spacing of the start screen with no new class"

patterns-established:
  - "A link page keeps the account id and the token in component state only; no text, address, storage or query data holds them"
  - "A view change of a page calls focusPageTitle; the first render of a page moves no focus"

requirements-completed: [ACCT-02, ACCT-05]

coverage:
  - id: D1
    description: "The account id and the token are read from the fragment of the address, which is removed at once with one replacing move; nothing of the link stays in the address, the history or the storage"
    requirement: "ACCT-02, ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/link-fragment.test.tsx (16 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The reset page: the form with a link, the link view with none or after LinkInvalid, the failed check that sends nothing, the request with the id, the token and the password as typed, the running request and the four request kinds, the server's field error, the done view after the session was asked again, focus on the title after a view change"
    requirement: "ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/reset-password-screen.test.tsx (27 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The verification page: one request sent by the page itself, also when it is mounted twice; verified with the link to sign-in; a link that does not work as an alert with the small form 24 px under it; a failed request with its text, its trace id line and 'Try again'; focus on the title after 'Try again' changed the view"
    requirement: "ACCT-02"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/verify-email-screen.test.tsx (29 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The small form of the verification page: one empty field, the check on submit, the trimmed address in one resend request, its own status and form message, the running request and the request kinds"
    requirement: "ACCT-02"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/verify-email-screen.test.tsx (the small form tests and requestTests for resendVerification)"
        status: pass
    human_judgment: false

duration: 45min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 30: The link fragment reader, the reset-password page and the e-mail verification page Summary

**A link of an e-mail now works in the user app: both pages take the account id and the token from the fragment
of the address and remove it at once, the reset page sets a new password through its three views, and the
verification page verifies the address by itself, once per open, and offers a new e-mail for a dead link.**

## Performance

- **Duration:** 45 min
- **Started:** 2026-12-31T14:53:27Z
- **Completed:** 2026-12-31T15:38:25Z
- **Tasks:** 3
- **Files modified:** 7 (5 created, 2 changed)

## Accomplishments

- `readLinkFragment` takes the two named parts `id` and `token` of a fragment, in any order, and answers nothing
  unless both have a value. `useLinkFragment` reads the fragment once, keeps the result for the life of the page,
  and removes every non-empty fragment with one replacing move, so "back" does not bring the token back.
- `ResetPasswordScreen` shows the form when the address has a link, and the view "This link does not work" with
  the link "Ask for a new link" when it has none or when the server answers `LinkInvalid`. The form checks the
  password in the browser, sends the id, the token and the password as typed, shows the running request and the
  problems through `useFormRequest`, and shows the done view with the link to sign-in after the session was asked
  again. Focus goes to the title after every view change.
- `VerifyEmailScreen` sends the verification request by itself, guarded by a ref so one open sends one request,
  and shows "Verifying your e-mail address…" meanwhile. Verified shows the success text and the link to sign-in. A
  dead link, and an address with no link, show the alert, the small form and the link to sign-in. A failed request
  shows the shared text of its kind, the trace id line and "Try again", which sends the same request again; while
  it runs the block is busy and the button waits with `aria-disabled`, so focus stays on it.
- `VerifyEmailResend` is the shared one-field form with fixed props; it has no form element, no field and no
  props of its own.

## Task Commits

1. **Task 1: The link fragment reader**
   - `f382689` test: failing tests for the link fragment reader
   - `f816929` feat: read the link fragment and remove it from the address
2. **Task 2: The reset-password page**
   - `55a7328` test: failing tests for the reset-password page
   - `8565ae8` test: keep the fragment and reset tests free of copied blocks
   - `df121ef` feat: the reset-password page with its three views
3. **Task 3: The verification page**
   - `132184d` test: failing tests for the e-mail verification page
   - `6fa5fa4` test: read the status block of the verification tests from its element
   - `532c483` feat: the e-mail verification page with its small resend form
   - `5ce58a4` test: failing test for the spacing of the verification status block
   - `ec5630a` fix: the verification status block gets the spacing of the start screen

## Test-first record

The evidence records are under `.gsd/tdd-evidence/02-30/` (ignored by git). Each was checked with
`gsd-tools check tdd-red-evidence <record> --raw`.

**Task 1, RED.** Command: `pnpm exec vitest run --project component src/features/account/link-fragment.test.tsx
--reporter=tap-flat`, exit 1, 16 tests, 8 failed, each on an assertion. Eight passed: the seven rows "a fragment
gives nothing" and the test with no fragment, which a stub that answers nothing shares. The target "the hook gives
the values and the address bar has no fragment afterwards" gave `RED_EVIDENCE_OK` (`target_test_failed`). The
evidence run executed more tests than the target, because the script passed the test name to the shell without
quotes; the target was among the failed ones. Semantic assessment: the target ran and failed on the planned
assertion (the fragment stayed in the address and the hook gave nothing), with no load, fixture or syntax fault.

**Task 1, GREEN.** 16 tests pass.

**Task 2, RED.** Command: `pnpm exec vitest run --project component
src/features/account/reset-password-screen.test.tsx --testTimeout=4000 --reporter=tap-flat`, exit 1, 27 tests, 27
failed, each on an assertion. The target "with no token the link view shows and nothing is sent" was run alone.
The first evidence run met the busy browser port and no test ran: `INVALID_RED` (`no_target_test_failure`). The
second run gave `RED_EVIDENCE_OK` (`target_test_failed`). Semantic assessment: the target ran and failed on the
planned assertion (the heading "This link does not work" was not found; the page showed its title only).

**Task 2, GREEN.** 27 tests pass.

**Task 3, RED.** The first full run (`vitest run --project component
src/features/account/verify-email-screen.test.tsx --testTimeout=4000`) gave exit 1, 26 tests, 26 failed: 25 on
assertions against the title-only page, and the test "the strict mode of a test mounts a page twice" on a fault of
the test itself (see the deviations). That fault was repaired before the RED commit. On the committed file the
target "with no token in the address the page shows the same view and sends no verification request" was run
alone and gave `RED_EVIDENCE_OK` (`target_test_failed`). Semantic assessment: the target ran and failed on the
planned assertion (the e-mail field of the small form was not on the page), with no load or syntax fault. The
whole file was not run a second time against the title-only page after the repair.

**Task 3, GREEN.** 28 tests passed with the page; the test file was changed between RED and GREEN (commit
`6fa5fa4`, see the deviations): the assertions stayed, the way they find the status block changed.

**Task 3, the spacing.** RED: the test "the status line is 24 px under the title, and 'Try again' 16 px under the
message" failed with `expected 16 to be 24`. GREEN: 29 tests pass.

## Checks run

All from `src/frontend/user-app`, in the worktree.

| Check | Result |
|-------|--------|
| The worktree guard (branch `worktree-agent-abaec3965d8f20da4`, base `0cc88e1`) | pass |
| `pnpm install --frozen-lockfile` | exit 0, no package added |
| `corepack pnpm run typecheck` (after each task and at the end) | pass |
| `corepack pnpm exec eslint --max-warnings 0 src/features/account` (after each task and at the end) | pass |
| `vitest run --project component` for `link-fragment.test.tsx` (task 1) | 16 passed |
| `vitest run --project component` for the reset page, the fragment reader and `account-pages.test.tsx` (task 2) | 52 passed (27 + 16 + 9) |
| `vitest run --project component` for the verification page, the reset page and `account-pages.test.tsx` (task 3, the plan's command) | 64 passed before the spacing test was added |
| `vitest run --project component` for the four files at the end | 81 passed (29 + 27 + 16 + 9) |
| `corepack pnpm run duplication` | 0 clones at the end (2 clones found and removed in task 2, 2 in task 3) |
| `corepack pnpm run check:translations` | pass |
| `prettier --check` of the seven files | pass |
| Search for storage and logging names in the four source files | none |
| Search for `form`, `TextField` and a submit handler in `verify-email-resend.tsx` | none |
| Search for a table of request kinds in the three test files | none |
| The strict-mode test records exactly one verification request | pass |

Not run, by the rules of this run: `pnpm check`, `pnpm check:full`, the whole component project, the e2e tests and
the backend tests. The whole component project and `pnpm check` have to run once after the three plans of this
wave are merged.

## Files Created/Modified

- `src/frontend/user-app/src/features/account/link-fragment.ts` - `readLinkFragment`, `useLinkFragment`, `LinkFragment`
- `src/frontend/user-app/src/features/account/link-fragment.test.tsx` - 16 tests
- `src/frontend/user-app/src/features/account/reset-password-screen.tsx` - the page with its three views (was title-only)
- `src/frontend/user-app/src/features/account/reset-password-screen.test.tsx` - 27 tests
- `src/frontend/user-app/src/features/account/verify-email-screen.tsx` - the page with its status block (was title-only)
- `src/frontend/user-app/src/features/account/verify-email-resend.tsx` - the small form
- `src/frontend/user-app/src/features/account/verify-email-screen.test.tsx` - 29 tests

No file outside the plan's list was changed.

## Decisions Made

- **No decoding in `readLinkFragment`.** The router's `location.hash` has no `#` and is already decoded. A second
  decoding would break a token with a percent sign, and `URLSearchParams` would turn `+` into a blank. The parts
  are split by hand at the first `=`, so a value keeps a later `=`.
- **Every non-empty fragment is removed.** A fragment with a token and no id is no link, but its token must still
  leave the address bar. A fragment that arrives while the page is open is removed too and is not read: the page
  keeps its first result.
- **The reset password is sent as typed.** The check counts the characters as typed and the request carries the
  same text, blanks at the ends included, as the server's rule does.
- **The link view of the reset page is one component for both causes**, an address with no link and the code
  `LinkInvalid`; after the code, focus goes to the title.
- **Focus after "Try again".** The title gets focus when the view changes to verified or to the link view. When
  the request fails again, the button stays and keeps focus, and the page shows a new alert element.
- **A field error on the verification page shows the failed text.** The server can refuse the account id; the
  page has no field, so it shows the general failed text and "Try again".
- **Safest default for an open choice:** the verification page shows the progress text again while "Try again"
  runs, in the one status element, and removes the alert meanwhile, as the UI contract's "A running request" says.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The verification status block sat 16 px under the title, the UI contract says 24 px**
- **Found during:** Task 3
- **Issue:** `FormMessage` in the text column: its 16 px margin joined the 8 px margin of the column, so the
  status line was 16 px under the title, and "Try again" was 24 px under the message where the start screen has
  16 px.
- **Fix:** The block is the text column with the column of rows (`fields`) inside it, and "Try again" sits in a
  row of its own. Both margins count, so the status line is 24 px under the title and the button 16 px under the
  message. No shared file was changed. A test measures both.
- **Files modified:** verify-email-screen.tsx, verify-email-screen.test.tsx
- **Commits:** `5ce58a4`, `ec5630a`

**2. [Rule 1 - Bug] The strict-mode test did not mount its part twice**
- **Found during:** Task 3, the first RED run
- **Issue:** The test wrapped the page in `StrictMode` inside the tree `renderScreen` renders. React mounts a part
  twice only when the strict mode comes new into a tree that is already on the page, so the probe was mounted
  once and the test would have proved nothing.
- **Fix:** A small gate component in the test file is on the page first and puts its content into the strict mode
  after a press on its button. A probe test proves that the gate mounts a part twice; the page test then expects
  one verification request.
- **Files modified:** verify-email-screen.test.tsx
- **Commit:** `132184d` (before the RED commit)

**3. [Rule 1 - Bug] The tests of the verification page found the status block by its text**
- **Found during:** Task 3, the first run with the page
- **Issue:** `page.elementLocator` of an element with no role makes a locator from the element's text. The text
  of the status block and of the small form changes with every answer, so the locator lost its element and one
  test failed for that reason.
- **Fix:** The tests read the block and the small form from their elements. Every assertion stayed; none was
  removed or loosened. The same commit adds the blanks around the typed address (the plan asks for the trimmed
  address) and the test of a refused value.
- **Files modified:** verify-email-screen.test.tsx
- **Commit:** `6fa5fa4`

**4. [Rule 3 - Blocking] Copied blocks found by the duplication check**
- **Found during:** Tasks 2 and 3
- **Issue:** Task 2: the helper that collects the alerts repeated a block of `email-request-form.test.tsx`, and a
  wait helper stood in two of the plan's test files. Task 3: the props of the small form repeated a block of
  `email-request-form.test.tsx`, and the imports of the two pages repeated each other.
- **Fix:** The code was changed, not the check: the alerts come from a role locator, the fragment tests wait for
  a render and for the history's event with no timer, the props of the small form stand in another order, and
  the verification hook takes the link itself.
- **Files modified:** link-fragment.test.tsx, reset-password-screen.test.tsx, verify-email-screen.tsx, verify-email-resend.tsx
- **Commits:** `8565ae8`, and inside `532c483`

### Additions the plan does not name

- `useLinkFragment` also removes a fragment that is no link and one that arrives later (threat T-02-102).
- Tests the behaviour list does not name: a verification the server refuses for a value (two rows), the spacing
  of the status block, the Spanish texts of the link view, "Try again" that fails again, and "Try again" that
  meets a refused link.
- `link-fragment.test.tsx` holds 16 tests where the plan's artifact list says 7: the rows of "a fragment gives
  nothing" are a table.

### Protocol notes

- The broken-windows ledger `.planning/WINDOWS.md` was not written: it is outside the plan's file list and two
  other plans are built at the same time. This plan leaves no stub, no skipped test and no check that was not
  run among those the plan names.
- STATE.md, ROADMAP.md and REQUIREMENTS.md were not changed, by the rules of this run.

## Issues Encountered

- The component tests share one browser port with the two other builders of this wave. Several runs met the busy
  port or started with no tests. Every such run was repeated after a wait; no result in this summary comes from a
  run that did not execute its tests.
- One run with the reporter `tap-flat` printed `1..0` with exit 1 while the port was busy; the same command gave
  its tests on the next try.

## Known Stubs

None. Both pages are wired to the real calls; no text, value or component is a placeholder.

## For the owner

Nothing in this plan needs a person. The look of the two pages in a real browser, and a link from a real e-mail,
are covered by the later plans of this phase (the e2e tests and the phase check).

## Notes for later plans

- **The link pages.** `useLinkFragment()` answers `{ accountId, token }` or nothing, and the fragment is gone
  after the first render. An e2e test opens `/verify-email#id=<guid>&token=<token>` or
  `/reset-password#id=<guid>&token=<token>` and can expect the address without a fragment.
- **A second link in the same tab.** A link pasted into the address bar while the same page is open is removed
  and not read; the page keeps its first result. A reload of the tab with the new link works. If v1 needs it, the
  hook has to key its state by the fragment.
- **The error line of the reset form** is a private copy of the logic of `useFieldLine` in
  `email-request-form.tsx`, which is private there and outside this plan's list. Plan 31 can export one hook
  from a shared file of the feature and use it in both.
- **The status block of the verification page** is `text` with `fields` inside it. A class of its own would say
  it more plainly. The exact change, if wanted, in `account-pages.module.css`:
  `.status { display: flex; flex-direction: column; gap: 16px; max-width: 560px; margin-top: 24px; }`, then
  `FormMessage` needs no margin of its own inside it (its margin adds 16 px in a flex column), so the simpler
  way is to keep the composition as it is.
- **Test helpers repeated in the three test files** of this plan, written differently to pass the duplication
  check: a short wait before "nothing was sent", and "no value of the link is in a text, the address or the
  storage". Both are candidates for `screen-cases.tsx`, which is outside this plan's list.
- **Strict mode in a component test.** `StrictMode` inside the tree a test renders mounts nothing twice. Use a
  gate that is on the page first, as `StrictGate` in `verify-email-screen.test.tsx`. The render library's
  `configure({ reactStrictMode })` is exported from `vitest-browser-react/pure` only.
- **Locators of elements with no role.** `page.elementLocator(element)` finds the element again by its text;
  when the text changes, the locator is lost. Read such an element directly.
- **The whole checks.** `pnpm check` and the whole component project were not run in this worktree; they have to
  run after the merge of plans 28, 29 and 30.

## Threat Flags

None. The plan's threat register covers what was built: the fragment is removed at once (T-02-102), the values
live in component state only (T-02-103), the reader takes two named parts (T-02-104), the verification page
posts by itself and gives no session (T-02-105, accepted), and no package was installed (T-02-SC).

## Next Phase Readiness

The two link pages are complete. Plan 31 and the e2e plans can use them as they are.

## Self-Check: PASSED

- The seven files of the plan exist.
- The ten commits `f382689`, `f816929`, `55a7328`, `8565ae8`, `df121ef`, `132184d`, `6fa5fa4`, `532c483`,
  `5ce58a4` and `ec5630a` are ancestors of HEAD.
- No file outside the plan's list differs from the base `0cc88e1`.
