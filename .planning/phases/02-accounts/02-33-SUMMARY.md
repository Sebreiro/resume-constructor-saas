---
phase: 02-accounts
plan: 33
subsystem: testing
tags: [playwright, e2e, sign-up, e-mail-verification, keyboard, focus, accessibility, mail-catcher, webkit]

requires:
  - phase: 02-accounts
    provides: "Plan 19: the browser test harness (the run's mail folder, waitForMail, linkOf, the guarded test and its second context)"
  - phase: 02-accounts
    provides: "Plans 28 to 32: the sign-up, sign-in, verification, forgot-password and account pages, the guards, the focus rule and the header's account items"
  - phase: 02-accounts
    provides: "Plans 16, 18, 21, 23: sign-up on the server, the mail worker with its texts in two languages, and the verification routes"
provides:
  - "e2e/account.ts: the account steps of the browser tests (newAddress, testPassword, mailSubjects, fillSignUpForm, signUp, openMailLink, sendSignInForm, signIn, makeVerifiedAccount)"
  - "e2e/account.ts: the keyboard helpers (FocusStop, focusedStop, tabReachesLinks) and requestsTo"
  - "e2e/sign-up.spec.ts: seven browser proofs of success criteria 1 and 2 on the real backend"
  - "e2e/keyboard.spec.ts: five browser proofs of the keyboard rules of the UI contract"
affects: [02-34, 02-35]

actuals:
  tokens: 7821
  tasks: 2
  commits: 5
plan_head_before: 67659bf3968094818ba5bd443a80299447df2b16
plan_head_after: 3ea5d9afd33925df014825503427b7877e01fedd

tech-stack:
  added: []
  patterns:
    - "A browser test takes a token only from the caught e-mail file: openMailLink reads the link, checks that its origin is the app's and loads its path, query and fragment"
    - "A keyboard test names the focused element (landmark, role, accessible name) and compares it with the stop it expects, so a wrong element shows in the failure"
    - "A keyboard test asks the browser whether Tab stops on links and leaves the links out of the expected stops where it does not; the answer is an annotation of the test in the report"
    - "A proof that nothing was sent lists the requests of the page to one route and then shows the same list catching the real request"

key-files:
  created:
    - src/frontend/user-app/e2e/account.ts
    - src/frontend/user-app/e2e/sign-up.spec.ts
    - src/frontend/user-app/e2e/keyboard.spec.ts
  modified:
    - src/frontend/user-app/e2e/language.spec.ts

key-decisions:
  - "openMailLink returns the e-mail it opened and takes an optional newerThan, so a test can step past an e-mail it has already seen"
  - "openMailLink ends when the address bar holds the path of the link with no fragment, and refuses a page that already shows that path, because such a link would load nothing"
  - "Two form steps without a final assertion are exported beside the steps of the plan: fillSignUpForm and sendSignInForm, for tests that end somewhere else than the happy path"
  - "The focused element is named from its accessibility snapshot; a password input counts as a textbox"
  - "Where the browser's Tab key does not stop on links, the keyboard tests walk the other stops in order and do not fail; the links are proved in the browsers that reach them"
  - "The keyboard test of e2e/language.spec.ts, outside the plan's list, follows the same rule, because the plan's verify command cannot pass on WebKit without it"

patterns-established:
  - "An account of its own per test: const address = newAddress(); or const address = await makeVerifiedAccount(page)"
  - "A link of an e-mail opened a second time is opened in another page of the same context: const tab = await page.context().newPage(); await openMailLink(tab, address, subject)"
  - "Walking the keyboard: const stops = await openForKeyboard(page, path, everyStop); await tabThrough(page, stopsThrough(stops, lastStop))"

requirements-completed: [ACCT-01, ACCT-02, ACCT-08]

coverage:
  - id: D1
    description: "Success criterion 1 in a browser on the real backend: a filled form without the tick shows the consent error and sends no request to the sign-up route; both documents open from the form in a new tab with title, draft note and version line while the form keeps what was typed; a sign-up shows the inbox view with the address, and the caught e-mail for the address has the verification subject"
    requirement: "ACCT-01"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#a visitor cannot sign up without accepting the documents (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#both documents open from the sign-up form in a new tab (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#a visitor signs up and is told to open the e-mail (Chromium, WebKit)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Success criterion 2 in a browser on the real backend: the link of the caught verification e-mail shows 'verified' with no fragment left in the address bar, sign-in then shows the account page with the address; before the verification sign-in says the address is not verified, its button sends a second e-mail whose link verifies; a used link opened again still says verified"
    requirement: "ACCT-02"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#the link of the verification e-mail verifies the address (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#before the verification, sign-in says the address is not verified and can send the e-mail again (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#a used verification link opened again still says verified (Chromium, WebKit)"
        status: pass
    human_judgment: false
  - id: D3
    description: "A sign-up in the Spanish interface is answered by the Spanish e-mail: language es, the Spanish subject and the Spanish first line"
    requirement: "ACCT-08"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#a sign-up in Spanish gets the Spanish e-mail (Chromium, WebKit)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The keyboard rules of the UI contract in a browser: a sign-up with the keyboard alone ending in the caught e-mail, the tab order of the sign-up page, focus on the first field with an error after a failed submit, focus on the title of the inbox view, a new alert element on each Enter in the empty forgot-password field with no request sent, and no Tab stop on a title. On Chromium every stop is walked; on the WebKit build of the developer machine the link stops are left out, because its Tab key does not stop on links"
    requirement: "ACCT-01"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/keyboard.spec.ts (5 tests; Chromium with every stop, WebKit without the link stops)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/language.spec.ts (3 tests; Chromium, WebKit)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The link stops of the tab order in WebKit and every proof of this plan in Firefox: not run on the developer machine"
    verification: []
    human_judgment: true
    rationale: "Firefox does not start on the developer machine, and its WebKit build skips links on Tab. CI runs the three engines on Linux; the annotation 'Tab stops on links' of each keyboard test in the CI report says whether the links were walked there."

duration: 21min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 33: The Browser Proofs of Sign-up, Verification and the Keyboard Rules Summary

**Twelve browser tests on the real backend prove success criteria 1 and 2 through the caught e-mail file and the
keyboard rules of the UI contract, built on shared account steps in `e2e/account.ts` that later browser proofs
reuse**

## Performance

- **Duration:** 21 min
- **Started:** 2026-12-31T17:08:14Z
- **Completed:** 2026-12-31T17:28:57Z
- **Tasks:** 2 of 2
- **Files:** 3 created, 1 changed (the changed one is outside the plan's list, see Deviations)

## Accomplishments

- `e2e/account.ts` holds the steps every browser test of the phase can share. Each step acts through labels and
  roles as a user does. `newAddress()` gives `visitor-<guid>@example.test`; `signUp` ends on the inbox view;
  `openMailLink` waits for the newest e-mail with a subject, steps past other subjects, checks that the link's
  origin is the app's (T-02-113) and loads the link; `signIn` ends on the account page with the address;
  `makeVerifiedAccount` signs up and verifies.
- `e2e/sign-up.spec.ts` (7 tests) runs the whole chain for the first time: the app, the dev server's forward, the
  API, the database, the queue, the worker and the mail catcher. Every test makes its own account.
- The test of the missing tick lists the requests of the page to `/api/account/sign-up`: the list is empty after
  the refused submit and holds one `POST` after the tick and a second submit, so the empty list is not empty by
  accident (T-02-114).
- The sign-up of each test succeeds with the version names of the app's constant, so the server's
  `Documents:TermsVersion` and `Documents:PrivacyVersion` agree with the app.
- `e2e/keyboard.spec.ts` (5 tests) uses no pointer. After each key it names the focused element by landmark, role
  and accessible name and compares it with the expected stop.
- Every test uses the guarded `test` of `e2e/fixtures.ts`: no request left the app's origin (T-02-115). No test
  starts a mock worker or routes an API call. No package was installed (T-02-SC).

## Task Commits

| Task | Step | Commit | Subject |
| ---- | ---- | ------ | ------- |
| 1 | RED | `0751551` | test(02-33): add failing browser tests for sign-up and e-mail verification |
| 1 | GREEN | `f5e7999` | feat(02-33): the shared account steps of the browser tests |
| 2 | RED | `92098b5` | test(02-33): add failing browser tests for the keyboard rules |
| 2 | GREEN | `fc40572` | feat(02-33): name the focused element in the keyboard tests |
| 2 | test repair | `3ea5d9a` | test(02-33): the keyboard test of the language select holds in a browser whose Tab skips links |

No refactor commit was needed.

## Test-first record

The product was already built, so each RED run used the helpers of `e2e/account.ts` as signatures that do nothing.
The records are in `.gsd/tdd-evidence/02-33/` (ignored, not tracked); `check tdd-red-evidence` gave
`RED_EVIDENCE_OK` (`target_test_failed`) for both.

### Task 1

- RED: `playwright test e2e/sign-up.spec.ts --project=chromium --reporter=junit`, exit 1: 7 tests, 6 failed,
  1 passed.
- Target: "a visitor signs up and is told to open the e-mail". It failed on the planned assertion: the title
  "Check your inbox" was not found, because the sign-up step opened no page.
- Semantic assessment: valid RED. The backend and the dev server started. Three tests failed on an expected text,
  two ran into the test time-out while waiting for a form that was never opened, one failed because no e-mail was
  caught. "a sign-up in Spanish gets the Spanish e-mail" passed at once: it uses no shared step, and the product
  already does what it asserts.
- GREEN: 14 of 14 pass (7 on Chromium, 7 on WebKit).

### Task 2

- RED: `playwright test e2e/keyboard.spec.ts --project=chromium --reporter=junit`, exit 1: 5 tests, 5 failed.
- Target: "the tab order of the sign-up page". It failed on the planned assertion: expected
  `{"landmark": "banner", "name": "Resume Constructor", "role": "link"}`, received `undefined`, because the helper
  named nothing yet.
- Semantic assessment: valid RED. All five tests ran and failed on the focus assertion, none on a load fault.
- GREEN: 16 of 16 pass (`keyboard.spec.ts` and `language.spec.ts` on Chromium and WebKit).
- Check that the proof can fail on a wrong element: with the e-mail field and the password field swapped in the
  expected order, "the tab order of the sign-up page" failed on both engines with `focus on the textbox "Password"`
  and the received element in the diff. The swap was not committed.

## Checks run

Every command ran in `src/frontend/user-app/`, one at a time. Ports 5081 and 5174 were free before each browser
run and after the last one.

| Check | Result |
| ----- | ------ |
| Worktree guard: branch and base `67659bf` | pass |
| `pnpm install --frozen-lockfile` | pass |
| `pnpm run typecheck` (after each task and on the final tree) | pass |
| `pnpm exec eslint --max-warnings 0 e2e` (after each task and on the final tree) | pass |
| `pnpm exec prettier --check e2e` | pass |
| `pnpm run duplication` | pass, 0 clones |
| `pnpm run check:suppressions`, `check:file-names`, `check:no-backend-calls`, `check:matrix` | pass |
| Task 1 RED: `playwright test e2e/sign-up.spec.ts --project=chromium` | fails as planned, 6 failed, 1 passed |
| Task 1 verify: `playwright test e2e/sign-up.spec.ts --project=chromium --project=webkit` | Chromium 7 of 7, WebKit 7 of 7 |
| `playwright test e2e/language.spec.ts --project=chromium --project=webkit`, before any change of the file | Chromium 3 of 3; WebKit 2 of 3, see Deviations |
| Task 2 RED: `playwright test e2e/keyboard.spec.ts --project=chromium` | fails as planned, 5 failed |
| Task 2 verify: `playwright test e2e/keyboard.spec.ts e2e/language.spec.ts --project=chromium --project=webkit` | Chromium 8 of 8, WebKit 8 of 8 |
| Final tree: `playwright test e2e/sign-up.spec.ts e2e/keyboard.spec.ts e2e/language.spec.ts --project=chromium --project=webkit` | Chromium 15 of 15, WebKit 15 of 15 |

Not run, by the rules of this run: `pnpm check`, `pnpm check:full`, the component project, the backend tests, the
other two specs of `e2e/`, and Firefox, which does not start on this machine.

## Files Created/Modified

All under `src/frontend/user-app/e2e/`.

- `account.ts` (new): the account steps, the keyboard helpers and `requestsTo`.
- `sign-up.spec.ts` (new): 7 tests.
- `keyboard.spec.ts` (new): 5 tests, with the stops of the sign-up page and of the forgot-password page as
  constants.
- `language.spec.ts`: two lines, outside the plan's list, see Deviations.

## Decisions Made

- **`openMailLink(page, address, subject, options?)` returns the e-mail.** The plan gives three arguments. The test
  of the second e-mail has to say "newer than the first", so the step takes `{ newerThan }` and gives back the
  e-mail it opened, with its file name.
- **How `openMailLink` ends.** The pages of both account links remove the fragment after their first render, so the
  step ends when the address bar holds the path of the link with no fragment. That is also the proof that no token
  stays in the address bar.
- **A link is loaded, never followed inside the open app.** A link that differs from the open address only by its
  fragment loads nothing, and the page then ignores it. The step refuses such a call with a text that says to open
  the link in another page, as a mail program does.
- **Two more exported steps.** `fillSignUpForm` (opens the page, enters address and password, ticks and sends
  nothing) and `sendSignInForm` (enters and presses "Sign in", asserts nothing about the answer) serve the tests
  that do not end on the happy path. `signUp` and `signIn` are built on them.
- **The focused element is named, not looked for.** `focusedStop(page)` reads the role and the accessible name from
  the accessibility snapshot of the focused element and finds its landmark. The plan asks for a helper that names
  the focused element; a failure then shows the element that has focus instead of "not focused".
- **The first line of the snapshot is read by a pattern.** It is `- role "name"` in the pinned version of the test
  runner. A line of another form becomes the role, so the test fails with that line in its output and never passes
  by accident.
- **"Tab never stops on a title"** is proved on the inbox view of the forgot-password page, where the title has
  focus from code: Tab goes to "Send the e-mail again", Shift+Tab from there goes to the language select and not to
  the title, and Tab comes back to the button.
- **"After a failed submit"** starts from the "Create account" button, so the focus move to the e-mail field is a
  real move; with an address typed, Enter moves focus to the password field.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The keyboard test of `e2e/language.spec.ts` fails on WebKit on this machine**

- **Found during:** Task 2, before any change, with the second half of the plan's verify command.
- **Issue:** `e2e/language.spec.ts` is outside the plan's list. Its test "the keyboard reaches the language select
  after the header's links and an arrow key changes the language" presses Tab and expects the product name link to
  have focus. On WebKit it failed: `expect(locator).toBeFocused() failed`, locator
  `getByRole('banner').getByRole('link', { name: 'Resume Constructor', exact: true })`, expected `focused`, received
  `inactive`. The WebKit build of this machine does not stop on links with Tab, as Safari does not by default; a
  page with one link and nothing of the app shows the same. Plan 32 changed the test and ran Chromium only. The
  plan's verify command cannot pass without a change.
- **Fix:** The smallest change, in the test only: the test asks `tabReachesLinks(page)` and walks the three header
  links only where the answer is yes. No assertion was removed; on Chromium the test is what it was.
- **Files modified:** `src/frontend/user-app/e2e/language.spec.ts`
- **Verification:** the spec passes on Chromium and WebKit, 3 of 3 each.
- **Commit:** `3ea5d9a`

**2. [Rule 3 - Blocking] The tab order of the plan cannot be walked in a browser whose Tab skips links**

- **Found during:** Task 2.
- **Issue:** The plan's behaviour list gives one tab order with seven links in it. On the WebKit build of this
  machine no link is a stop, so the list as written fails there for a reason that is a setting of the browser and
  not of the app.
- **Fix:** `tabReachesLinks(page)` in `e2e/account.ts` reads the answer from an empty page with one link, which asks
  no server for anything. The keyboard tests leave the links out of the expected stops where the answer is no, and
  still walk every other stop in order. The answer is added to each test as the annotation "Tab stops on links"
  (`yes` on Chromium, `no` on WebKit here), so a report shows which runs walked the links.
- **Files modified:** `src/frontend/user-app/e2e/account.ts`, `src/frontend/user-app/e2e/keyboard.spec.ts`
- **Commit:** `92098b5`, `fc40572`

### Other deviations

- **More in `e2e/account.ts` than the plan names for Task 2.** Beside the helper that names the focused element it
  got `tabReachesLinks` (above) and `requestsTo(page, path)`, which both specs use for "no request was sent".
- **`e2e/sign-up.spec.ts` changed in Task 2 too.** Its own request list became `requestsTo`; no assertion changed.
- **More assertions than the behaviour list.** The test of the missing tick also sees one `POST` after the tick; the
  forgot-password test also sees one `POST` after an address is typed; the Spanish test also reads the first line of
  the body.

**Total deviations:** 2 auto-fixed (2 blocking). **Impact:** one file outside the plan's list, test code only. No
product file, no setting, no rule and no package changed.

The deviations were not added to `.planning/WINDOWS.md`: that file is shared, and the caller owns shared files in a
wave.

## Product defects found

None. Every test passed against the product as it is, with no change of the product, of `playwright.config.ts` or
of the harness.

## Issues Encountered

- `locator.elementHandle()` is typed as never empty, so the lint refused an optional call on it; the call is plain.
- The aria role of a password input is `textbox` for the test runner, so the password field is one stop like the
  e-mail field and needs no special case.

## What the tests of this plan do not prove

- **The link stops in WebKit.** On this machine the seven links of the sign-up page are proved as Tab stops on
  Chromium only. Whether the WebKit build of CI stops on links is read at run time there.
- **Firefox.** Not started here. The helpers use nothing of one engine, but two things were never seen in Firefox:
  that the page of the test still gets the keys after the probe page of `tabReachesLinks` was opened and closed,
  and the tab order itself. If a keyboard test fails in Firefox in CI on its first key, `page.bringToFront()` after
  the probe is the first thing to try.
- **That the footer links are the last two stops.** The walk ends on them; nothing proves that no stop follows.
- **A sign-up whose version names differ from the server's.** The tests prove the agreement, not the refusal; the
  refusal is an integration test of plan 16.
- **The e-mail leaves within 15 s** was true in every run (the caught e-mail was there in under a second), on this
  machine only.

## Known Stubs

None.

## For the owner

- A user of Safari with its default settings does not reach a link with Tab; Option+Tab does, and so does the
  setting "Press Tab to highlight each item on a webpage". This is the browser's rule and the same for every site.
  The app's links are native links, so nothing in the app stands in the way.
- Firefox runs only in CI.

## Notes for later plans

For plan 35 (the browser proofs of criteria 3 to 5):

- **Accounts.** `const address = await makeVerifiedAccount(page)` leaves a verified account and nobody signed in;
  then `await signIn(page, address, testPassword)` ends on `/account`. The password of every test account is
  `testPassword`.
- **E-mails.** `mailSubjects.resetPassword` is the English subject of the reset e-mail.
  `openMailLink(page, address, mailSubjects.resetPassword)` loads the reset link and ends when the address bar holds
  `/reset-password` with no fragment. When the same address already got another e-mail, the step steps past it by
  subject. To get the second of two e-mails with one subject, pass `{ newerThan: first.fileName }`.
  The account-exists e-mail has two links, so `openMailLink` throws for it: read its body with `waitForMail`.
- **The same link twice, or a link while the page shows its path:** open it in `await page.context().newPage()`.
  Pages of the test's context are guarded; a context of its own comes from `openGuardedContext`.
- **A sign-in that should fail:** `sendSignInForm(page, address, password)`, then assert on
  `page.getByRole("main").getByRole("alert")`.
- **Seen in the browser on the real backend:** a used verification link opened again says "verified"; "Send the
  e-mail again" on the sign-in page sends at once (the run sets `Account__MailInterval` to zero); a new address
  gets its e-mail in well under a second.
- **Scoping.** `page.getByRole("main").getByRole("status")` is the one status of the verification page.
  `expect(page).toHaveURL("/account")` works with a path: it is joined with the `baseURL`.
- **Keyboard proofs** ("a signed-in user reaches a footer link by Tab, and Enter opens the document in the same
  tab"): describe each stop as a `FocusStop`, compare with `expect.poll(() => focusedStop(page)).toEqual(stop)`,
  and filter the links out when `tabReachesLinks(page)` is false. In a browser whose Tab skips links a footer link
  cannot be reached by Tab at all: such a test needs the answer `yes` to prove anything and should say so in its
  report. `openForKeyboard`, `tabThrough` and `stopsThrough` are local to `e2e/keyboard.spec.ts`; move them to
  `e2e/account.ts` when a second spec needs them.
- **`requestsTo(page, path)`** lists the methods of the requests to one path from the call on.

For plan 34 (docs):

- `src/frontend/user-app/docs/README.md`, the item `e2e/` of "Structure", does not name `e2e/account.ts`,
  `e2e/sign-up.spec.ts` or `e2e/keyboard.spec.ts`, nor the rule that a keyboard test leaves the links out where the
  browser's Tab skips them.
- The verification doc could say that the WebKit build on Windows does not stop on links with Tab, beside the other
  facts of the developer machine.

## Threat Flags

None. The plan adds test code only. T-02-113 is covered by the origin check in `openMailLink`, T-02-114 by "a
visitor cannot sign up without accepting the documents", T-02-115 by the guarded `test`, T-02-SC by installing
nothing.

## Next Phase Readiness

- The shared steps are ready for plan 35.
- No blocker.

## Self-Check: PASSED

- The three created files, the changed file and this summary exist; `git diff --name-status 67659bf..3ea5d9a` lists
  `e2e/account.ts`, `e2e/keyboard.spec.ts`, `e2e/sign-up.spec.ts` (added) and `e2e/language.spec.ts` (changed) and
  no other file.
- The commits `0751551`, `f5e7999`, `92098b5`, `fc40572` and `3ea5d9a` are ancestors of the branch head; the count
  from the recorded base is 5.
- The acceptance criteria of both tasks were run again on the final tree: 15 of 15 on Chromium and 15 of 15 on
  WebKit; no test of `e2e/keyboard.spec.ts` uses the pointer; no test of the two new specs routes an API call or
  starts a mock; every address comes from `newAddress()`; ports 5081 and 5174 are free.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
