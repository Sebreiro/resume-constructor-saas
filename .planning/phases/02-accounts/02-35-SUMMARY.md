---
phase: 02-accounts
plan: 35
subsystem: testing
tags: [playwright, e2e, session, cookie, sign-out, password-reset, keyboard, mail-catcher, webkit]

requires:
  - phase: 02-accounts
    provides: "Plan 33: the shared account steps of e2e/account.ts (makeVerifiedAccount, signIn, openMailLink, focusedStop, tabReachesLinks, requestsTo) and the keyboard spec"
  - phase: 02-accounts
    provides: "Plan 19: the browser test harness (the run's mail folder, waitForMail, the guarded test, openGuardedContext)"
  - phase: 02-accounts
    provides: "Plans 20, 22, 24, 25: sign-in with the session cookie, the session and sign-out routes, the stamp check, forgot-password and reset-password"
  - phase: 02-accounts
    provides: "Plans 28 to 32: the account pages, the guards, the focus rule and the header's account items"
provides:
  - "e2e/session.spec.ts: eight browser proofs of success criteria 3 and 4 on the real backend"
  - "e2e/password-reset.spec.ts: seven browser proofs of success criterion 5 on the real backend"
  - "e2e/keyboard.spec.ts: two more proofs (the header items in their order for a visitor and a signed-in user; a footer link by Tab and Enter)"
  - "e2e/account.ts: the steps signOut, submitSignInForm, askForReset and sessionStateOf"
  - "playwright.config.ts: Session__StampCheckInterval of one second for the backend of a run"
affects: [02-34, phase-02-verification]

actuals:
  tokens: 9322
  tasks: 2
  commits: 6
plan_head_before: 0fc378f01b82a2b361ed1a4fd2b57f254ee02d5e
plan_head_after: 0d46e6d782fae9ad2e8e62f64b09ffd55ba7cd15

tech-stack:
  added: []
  patterns:
    - "A browser that was closed and opened again: the storage state of the context is kept in memory, the context is closed, and openGuardedContext starts a new one from the state"
    - "A property of the browser that a proof depends on is asked from the browser at run time and written into the report as an annotation: 'Tab stops on links' and 'The cookie list keeps SameSite'"
    - "A proof of 'at once' reads the page once, with no retry: expect(await locator.count()).toBe(n)"
    - "A proof that another browser is signed out polls the session answer of that browser with a time-out and has no fixed wait"
    - "A comment of a test lives in the documentation of a helper above it: the lint refuses a comment inside a function body"

key-files:
  created:
    - src/frontend/user-app/e2e/session.spec.ts
    - src/frontend/user-app/e2e/password-reset.spec.ts
  modified:
    - src/frontend/user-app/e2e/account.ts
    - src/frontend/user-app/e2e/keyboard.spec.ts
    - src/frontend/user-app/playwright.config.ts

key-decisions:
  - "The SameSite value of the session cookie is read from the Set-Cookie header of the sign-in answer in every browser, and from the browser's cookie list only where that list gives back the value a cookie was stored with"
  - "submitSignInForm is a fourth new step: it sends the sign-in form of the open page, so the return address of a visitor sent from /account stays in the address bar"
  - "The sign-out from a public page also goes 'Back' to the account page, the one place where the history holds a real entry of that page after a sign-out"
  - "Where the browser's Tab key skips links, the footer link is given focus from code, so Enter on it is still proved; the arrival by Tab is proved where the annotation says yes"
  - "The test 'the second context is guarded' asserts that the reopened browser recorded no request to another origin; the abort of such a request in a context from a saved state is proved by e2e/foreign-origin-guard.spec.ts"

patterns-established:
  - "Signed in as a new user: const address = await makeVerifiedAccount(page); await signIn(page, address, testPassword)"
  - "A reset through the e-mail: await askForReset(page, address); await openMailLink(page, address, mailSubjects.resetPassword); then the form"
  - "The session as the backend sees it: expect(await sessionStateOf(page)).toBe('SignedOut')"

requirements-completed: [ACCT-03, ACCT-04, ACCT-05]

coverage:
  - id: D1
    description: "Success criterion 3 in a browser on the real backend: a user verifies through the caught e-mail and signs in; the browser context is closed; a new guarded context from the saved state opens /account and shows the address and the items 'Account' and 'Sign out', and sends no sign-in request. The session cookie is the only cookie, HttpOnly, on the path /, for localhost, and expires 30 days after the sign-in; the answer of the sign-in sets it with SameSite=Lax. Local storage holds only the saved language and session storage is empty"
    requirement: "ACCT-03"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#a user is still signed in after the browser was closed and opened again (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#the second context is guarded (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#the session cookie is HttpOnly, SameSite=Lax, on the path / and lives about 30 days (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#the browser's storage holds no token (Chromium, WebKit)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Success criterion 4 in a browser on the real backend: a sign-out on the account page lands on the sign-in page and leaves no cookie; /account opened again ends on the sign-in page, also after 'Back'. A sign-out on /terms keeps the page, shows the visitor's links, puts focus on the title and leaves no cookie; 'Back' to the account page ends on the sign-in page. A visitor who opens /account is sent to sign-in and brought back after signing in; a signed-in user who opens /sign-in is sent to /account"
    requirement: "ACCT-04"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#a user signs out on the account page and can no longer open it (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#a user signs out from a public page and stays there (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#a visitor who opens /account is sent to sign-in and brought back after signing in (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#a signed-in user who opens the sign-in page is sent to the account page (Chromium, WebKit)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Success criterion 5 in a browser on the real backend: forgot-password, the inbox view, the link of the caught reset e-mail, the form with no fragment in the address bar, the new password and the done view; the new password signs in and the old one is refused; the link works once; a password that is too short is refused on the page with no request sent, and the link still works; an address with no account sees the same inbox view and gets no e-mail"
    requirement: "ACCT-05"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/password-reset.spec.ts#a user who forgot the password sets a new one with the link of the e-mail (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/password-reset.spec.ts#the old password no longer signs in (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/password-reset.spec.ts#the reset link works once (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/password-reset.spec.ts#a new password that is too short is refused on the page and the link still works afterwards (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/password-reset.spec.ts#forgot-password shows the same result for an address with no account, and no e-mail is caught for it (Chromium, WebKit)"
        status: pass
    human_judgment: false
  - id: D4
    description: "A reset ends every session: the browser that did the reset shows the visitor's links and holds no cookie as soon as the done view shows, and 'Go to sign in' opens the sign-in page and stays there; another browser that was signed in and stayed idle reads as signed out within ten seconds, and its move to /account ends on the sign-in page with no cookie left"
    requirement: "ACCT-05"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/password-reset.spec.ts#after a reset by a signed-in user the header shows the visitor's links and 'Go to sign in' opens the sign-in page (Chromium, WebKit)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/password-reset.spec.ts#a reset ends the session of another browser (Chromium, WebKit)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The remaining keyboard rules: Tab reaches the header items in their order for a visitor and for a signed-in user; a signed-in user reaches the footer link 'Terms of Service' by Tab, and Enter opens the document in the same tab with focus on its title. On Chromium every stop is walked; on the WebKit build of the developer machine the link stops are left out"
    requirement: "ACCT-04"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/keyboard.spec.ts#Tab reaches the header items in their order (Chromium with every stop, WebKit without the link stops)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/keyboard.spec.ts#a signed-in user reaches a footer link by Tab, and Enter opens the document in the same tab (Chromium by Tab, WebKit with focus put on the link from code)"
        status: pass
    human_judgment: false
  - id: D6
    description: "The whole browser suite of the phase on two engines: 39 tests on Chromium and 39 on WebKit in one run"
    verification:
      - kind: e2e
        ref: "pnpm exec playwright test --project=chromium --project=webkit (78 passed)"
        status: pass
    human_judgment: false
  - id: D7
    description: "Not run on the developer machine: every proof of this plan in Firefox, the link stops of the tab order in WebKit, and the SameSite value as WebKit stores it"
    verification: []
    human_judgment: true
    rationale: "Firefox does not start on the developer machine. Its WebKit build skips links on Tab and lists every cookie with SameSite None, also a cookie the test itself stores as Lax. CI runs the three engines on Linux; the annotations 'Tab stops on links' and 'The cookie list keeps SameSite' of the tests in the CI report say what was read from the browser there."

duration: 27min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 35: The Browser Proofs of the Session, Sign-out and the Password Reset Summary

**Seventeen new browser tests on the real backend prove success criteria 3, 4 and 5 (still signed in after the
browser was closed, signed out from any page, a new password through the caught e-mail that ends every session) and
the last two keyboard rules; with plan 33 all five success criteria of the phase have their browser proof, and the
whole suite passes on Chromium and WebKit, 39 tests each**

## Performance

- **Duration:** 27 min
- **Started:** 2026-12-31T17:33:42Z
- **Completed:** 2026-12-31T18:01:18Z
- **Tasks:** 2 of 2
- **Files:** 2 created, 3 changed, all in the plan's list

## Accomplishments

- `e2e/session.spec.ts` (8 tests) closes the browser and opens it again: the storage state of the signed-in context
  is kept in memory, the context is closed, and `openGuardedContext` starts a new one from the state. The new
  context shows the address on `/account` and sends no request to the sign-in route. No state is written to a file
  (T-02-118).
- The cookie test reads the context's cookie list: `rc_session` is the only cookie, `HttpOnly`, on the path `/`, for
  `localhost`, and its expiry lies 30 days after the sign-in, within five seconds. `Secure` is not asserted, as the
  plan says.
- The sign-out tests end with an empty cookie list. After a sign-out no path shows the account page: `/account`
  opened again, 'Back' after that, and 'Back' from `/terms` to the history entry of the account page all end on the
  sign-in page (T-02-119).
- `e2e/password-reset.spec.ts` (7 tests) takes the token of every reset link from the caught e-mail through
  `openMailLink`. The used link opened again shows the form, and its submit shows "This link does not work"; the
  password of that second submit is refused at sign-in and the password of the first use signs in (T-02-120).
- A reset by a signed-in user is checked by single reads of the page, with no retry: when the done view shows, the
  header already holds the visitor's links and the context holds no cookie.
- The other browser stays idle while the first resets; its session answer is then polled until it reads signed
  out. The run's backend checks the stamp every second for this one test.
- Two more keyboard tests name the focused element after each key, as the tests of plan 33 do.
- Every test uses the guarded `test`; no test starts a mock or routes an API call. No package was installed
  (T-02-SC).

## Task Commits

| Task | Step | Commit | Subject |
| ---- | ---- | ------ | ------- |
| 1 | RED | `d944542` | test(02-35): add failing browser tests for the session and sign-out |
| 1 | GREEN | `6c88dbe` | feat(02-35): the sign-out step and the sign-in form step of the browser tests |
| 1 | test repair | `4421f54` | test(02-35): the cookie test holds in a browser whose cookie list keeps no SameSite value |
| 2 | RED | `e9c9aee` | test(02-35): add failing browser tests for the password reset |
| 2 | GREEN | `e7251f0` | feat(02-35): the reset steps of the browser tests and a one-second stamp check for the run |
| 1 | test repair | `0d46e6d` | test(02-35): the session tests read the address of the page when the page has settled |

No refactor commit was needed.

## Test-first record

The product was already built, so each RED run used the new steps of `e2e/account.ts` as signatures that do
nothing, as plan 33 did. The records are in `.gsd/tdd-evidence/02-35/` (ignored, not tracked);
`check tdd-red-evidence` gave `RED_EVIDENCE_OK` (`target_test_failed`) for both.

### Task 1

- RED: `playwright test e2e/session.spec.ts --project=chromium --reporter=junit`, exit 1: 8 tests, 3 failed,
  5 passed.
- Target: "a user signs out on the account page and can no longer open it". It failed on the planned assertion:
  expected the address `/sign-in?returnTo=%2Faccount`, received `/account`, because the sign-out step did nothing.
- Semantic assessment: valid RED. The backend and the dev server started and all eight tests ran. Two more tests
  failed on planned assertions: the visitor brought back after signing in (the form step did nothing) and the
  sign-out from a public page (the visitor's links never showed). Five tests passed at once: they use no new step,
  and the product already does what they assert.
- The two keyboard tests were not part of the RED run. They use no new step, so they could only pass at once.
- GREEN: `session.spec.ts` and `keyboard.spec.ts` on both engines: 29 of 30. The one failure was the cookie test on
  WebKit, a limit of the browser and not of the product; see Deviations. After the repair: 30 of 30.

### Task 2

- RED: `playwright test e2e/password-reset.spec.ts --project=chromium --reporter=junit`, exit 1: 7 tests, 7 failed.
- Target: "a user who forgot the password sets a new one with the link of the e-mail". It failed on the planned
  assertion: expected the title "Check your inbox", received "E-mail verification", because the step that asks for
  the link opened no page.
- Semantic assessment: valid RED. All seven tests ran and failed on the assertion of the inbox view, none on a load
  fault. The run had no stamp check interval of its own yet.
- GREEN: 14 of 14 (7 on Chromium, 7 on WebKit).

### The proofs can fail

Three causes were removed one at a time in the working tree, run on Chromium and put back; nothing of it was
committed.

| Removed | Test | Result |
| ------- | ---- | ------ |
| `Session__StampCheckInterval` from the backend's environment | "a reset ends the session of another browser" | failed: the session of the other browser, expected `SignedOut`, received `SignedIn` |
| The storage state of the reopened context | "a user is still signed in after the browser was closed and opened again", "the second context is guarded" | failed: title expected "Your account", received "Sign in" |
| The order of "Account" and "Sign out" in the expected stops | "Tab reaches the header items in their order" | failed: focus on the button "Sign out", with the received element in the diff |

## Checks run

Every command ran in `src/frontend/user-app/`, one at a time. No process listened on the ports 5081 and 5174
before each browser run and after the last one.

| Check | Result |
| ----- | ------ |
| Worktree guard: branch and base `0fc378f` | pass |
| `pnpm install --frozen-lockfile` | pass |
| `pnpm run typecheck` (after each task and on the final tree) | pass |
| `pnpm exec eslint --max-warnings 0 e2e playwright.config.ts` (after each task and on the final tree) | pass |
| `pnpm exec prettier --check e2e playwright.config.ts` | pass |
| `pnpm run duplication` | pass, 0 clones |
| `pnpm run check:suppressions`, `check:file-names`, `check:no-backend-calls`, `check:matrix` | pass |
| Task 1 RED: `playwright test e2e/session.spec.ts --project=chromium` | fails as planned, 3 failed, 5 passed |
| Task 1 verify: `playwright test e2e/session.spec.ts e2e/keyboard.spec.ts --project=chromium --project=webkit` | Chromium 15 of 15, WebKit 15 of 15 |
| Task 2 RED: `playwright test e2e/password-reset.spec.ts --project=chromium` | fails as planned, 7 failed |
| `playwright test e2e/password-reset.spec.ts --project=chromium --project=webkit` | Chromium 7 of 7, WebKit 7 of 7 |
| The same with `--repeat-each=2` | Chromium 14 of 14, WebKit 14 of 14 |
| Task 2 verify, final tree `0d46e6d`: `playwright test --project=chromium --project=webkit` (every spec of `e2e/`) | Chromium 39 of 39, WebKit 39 of 39 |

The final run per spec, the same on both engines: `app` 3, `foreign-origin-guard` 4, `keyboard` 7, `language` 3,
`sign-up` 7, `session` 8, `password-reset` 7.

Not run, by the rules of this run: `pnpm check`, `pnpm check:full`, the component project, the backend tests, and
Firefox, which does not start on this machine.

## Files Created/Modified

All under `src/frontend/user-app/`.

- `e2e/session.spec.ts` (new): 8 tests, with the helpers that close and reopen the browser, read the attributes
  of a `Set-Cookie` header and ask whether the cookie list keeps SameSite.
- `e2e/password-reset.spec.ts` (new): 7 tests, with the helpers of the reset flow.
- `e2e/account.ts`: the steps `signOut`, `submitSignInForm`, `askForReset`, `sessionStateOf`; `sendSignInForm` is
  now built on `submitSignInForm`.
- `e2e/keyboard.spec.ts`: 2 more tests; `openForKeyboard` is split into `openSettled` (waits for every header stop
  the test expects, so it also serves a signed-in header) and `reachableStops`; `focusWhereTabSkipsLinks`.
- `playwright.config.ts`: `sessionSettings` with `Session__StampCheckInterval` `00:00:01`, and its comment.

## Decisions Made

- **Where the SameSite value is read.** In every browser from the `Set-Cookie` header of the sign-in answer, which
  is the server's word: `path=/`, `samesite=lax`, `httponly`. From the browser's cookie list only where that list
  keeps the value; the test asks by storing a cookie of its own as `Lax` and reading it back. The header is read
  from the answer the test observed, never through a script of the page.
- **`submitSignInForm(page, address, password)`.** The plan names three new steps. A visitor who was sent from
  `/account` has to sign in on the page that is open, with `returnTo` in its address; `sendSignInForm` opens
  `/sign-in` anew and would drop it. The step fills and sends the open form.
- **`sessionStateOf` returns the `state`, or `HTTP <status>`** for an answer with no state, so a failed poll shows
  what the backend said. The request is sent with `cache: "no-store"`.
- **"Brought back after signing in"** is proved by the address `/sign-in?returnTo=%2Faccount` and the account page
  after the submit. `/account` is the only page that needs a session, so no other return address exists yet.
- **'Back' after a sign-out.** A sign-out on the account page replaces its history entry, so 'Back' there cannot
  reach an entry of the account page. The test of the public page has such an entry (it came to `/terms` from
  `/account` by the footer link), so it also goes 'Back' and expects the sign-in page.
- **The address of a page is read last.** A visitor who opens `/account` is on that address for a moment before
  the guard moves on, so a helper that sees the account page checks the title and the account's address first.
- **"At once" after a reset** is read once per item, with no retry, right after the done title shows.
- **The fixed wait** is the three-second time-out of `waitForMail` in `expectNoMailFor`, used by one test.
- **Comments.** The lint refuses a comment inside a function body, so the comments the plan asks for (the fixed
  wait, the idle browser, the poll) are the documentation of helpers and of one test.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug in the test] The cookie list of WebKit on this machine holds no SameSite value**

- **Found during:** Task 1, the first run of the task's verify command.
- **Issue:** "the session cookie is HttpOnly, SameSite=Lax, on the path / and lives about 30 days" failed on WebKit:
  `expect(received).toMatchObject(expected)`, expected `"sameSite": "Lax"`, received `"sameSite": "None"`. It passed
  on Chromium. The product is right: in both browsers the sign-in answered 204 with
  `Set-Cookie: rc_session=<value>; expires=Sat, 30 Jan 2027 17:43:17 GMT; path=/; samesite=lax; httponly`. The
  WebKit build for Windows lists every cookie with `None`: two cookies the test runner itself stored as `Lax` and
  as `Strict` both came back as `None`, while Chromium gave back `Lax` and `Strict`.
- **Fix:** In the test only. The test now asserts the attributes of the `Set-Cookie` header of the sign-in answer
  in every browser. It asks the cookie list for `Lax` where the list gives back the value a cookie was stored
  with, and writes the answer into the report as the annotation "The cookie list keeps SameSite" (`yes` on
  Chromium, `no` on WebKit here). Every other attribute is read from the cookie list in both browsers.
- **Files modified:** `src/frontend/user-app/e2e/session.spec.ts`
- **Verification:** the spec passes on both engines, 8 of 8 each.
- **Commit:** `4421f54`

**2. [Rule 3 - Blocking] A footer link cannot be reached by Tab in a browser whose Tab key skips links**

- **Found during:** Task 1. Known from plan 33.
- **Issue:** On the WebKit build of this machine no link is a Tab stop, so "a signed-in user reaches a footer link
  by Tab" cannot arrive there.
- **Fix:** The test asks `tabReachesLinks(page)`, walks the stops the browser reaches, and where the answer is no
  puts focus on the link from code before Enter. So Enter on the footer link, the same tab and focus on the title
  are proved in both browsers, and the arrival by Tab where the annotation "Tab stops on links" says yes. On
  Chromium the walk arrives by Tab and the helper does nothing.
- **Files modified:** `src/frontend/user-app/e2e/keyboard.spec.ts`
- **Commit:** `d944542`

### Other deviations

- **A fourth new step, `submitSignInForm`,** beside the three the plan names; see Decisions.
- **`openForKeyboard` changed.** It waited for two links in the header's navigation, which a signed-in header does
  not have. It now waits for every header stop the test expects. The five tests of plan 33 pass unchanged.
- **More assertions than the behaviour list.** No sign-in request in the reopened browser; the cookie is the only
  cookie; 'Back' from the public page; the second password of a used link is refused; no request to the reset
  route for a short password and one `POST` for the valid one; the backend's own session answer after the refused
  old password and after "Go to sign in"; no cookie in the other browser at the end.
- **The setup of the two new keyboard tests uses the pointer** (`makeVerifiedAccount`, `signIn`). The walk itself
  starts on a page loaded anew and uses keys only.

**Total deviations:** 2 auto-fixed (1 bug in a new test, 1 blocking). **Impact:** test code only, inside the plan's
list. No product file, no rule and no package changed.

The deviations were not added to `.planning/WINDOWS.md`: that file is shared, and the caller owns shared files in a
wave.

## Product defects found

None. Every test passed against the product as it is. The one failure of the plan (the SameSite value on WebKit)
is a limit of that browser build, shown by the header the server sent and by the cookies the test stored itself.

## Issues Encountered

- **One slow run.** In the first run of `password-reset.spec.ts` on both engines, the first two WebKit tests took
  22.5 s and 22.0 s and two Chromium tests about 9 s; all passed. The default time-out of a test is 30 s. The same
  steps were then timed one by one (each under 1.4 s, about 4 s a test), and three later runs of the spec (once,
  twice with `--repeat-each=2`, and in the full suite) took 2.5 s to 8.2 s a test. The cause was not found; another
  plan was built on the machine at the same time. If a test of this spec runs into its time-out in a later run,
  this is the place to start.
- Processes named `dotnet.exe` were on the machine after the last run. None listens on 5081 or 5174, and none was
  stopped: they may be build servers or belong to another worktree.

## What the tests of this plan do not prove

- **Firefox.** Not started here.
- **The link stops in WebKit,** as in plan 33: the header links and the footer link are proved as Tab stops on
  Chromium only.
- **The SameSite value as WebKit stores it.** On this machine it is proved by the header of the answer in both
  browsers and by the cookie list on Chromium only.
- **`Secure`.** Not asserted in a browser, by the plan: the run is the Development host on plain HTTP. The
  integration tests of plans 20 and 24 prove it.
- **A browser that was really closed.** A closed context stands for it, as the plan assumes. A browser set to
  delete cookies on exit signs the user out.
- **The five minutes of a real host.** The other browser is signed out within the run's one-second interval; that a
  real host does it within `Session:StampCheckInterval` is an integration test of plan 24.
- **That no e-mail is ever written for an address with no account.** The test watches the folder for three
  seconds; an e-mail for an account arrives in under a second.
- **A reset link that is too old,** and a locked account: integration tests of the backend.

## Known Stubs

None.

## For the owner

- Firefox runs only in CI, and so do the WebKit proofs of the link stops and of the stored SameSite value. The
  first CI run of this branch is the first time these are seen.

## Notes for later plans

- **Docs that lag** (none is in this plan's list): `src/frontend/user-app/docs/README.md`, the item `e2e/` of
  "Structure", does not name `e2e/session.spec.ts`, `e2e/password-reset.spec.ts`, the four new steps of
  `e2e/account.ts`, the run's `Session__StampCheckInterval`, or the rule that a property of the browser is asked at
  run time and written as an annotation ("Tab stops on links", "The cookie list keeps SameSite"). The verification
  doc could say that the WebKit build on Windows lists every cookie with SameSite `None`.
- **A comment inside a test body fails the lint** (`local/no-body-comments`): put the text in the documentation of
  a helper or above the `test(` call.
- **A test title over about 110 characters** breaks the line length rule; keep it in a constant, as
  `signedInResetTitle` in `e2e/password-reset.spec.ts`.
- **`expect(page).toHaveURL("/account")` can pass for a moment** on a page that is about to be sent on: assert on
  what the page shows first.
- **A test that needs a browser to stay signed in for more than a second** meets the stamp check of the run on its
  next request. The check writes the cookie anew when the stamp is current, so nothing is lost.

## Threat Flags

None. The plan adds test code and one setting of the test run. T-02-118 is covered by keeping the storage state in
memory, T-02-119 by the sign-out tests and the two reset tests of the session, T-02-120 by "the reset link works
once", T-02-121 is accepted by the plan, T-02-SC by installing nothing.

## Next Phase Readiness

- With plan 33, all five success criteria of the phase have a browser proof on the real backend that reads the
  caught e-mail file.
- No blocker. The full test suite of the phase is the caller's to run.

## Self-Check: PASSED

- The two created files, the three changed files and this summary exist; `git diff --stat 0fc378f..0d46e6d` lists
  `e2e/account.ts`, `e2e/keyboard.spec.ts`, `e2e/password-reset.spec.ts`, `e2e/session.spec.ts` and
  `playwright.config.ts` and no other file.
- The commits `d944542`, `6c88dbe`, `4421f54`, `e9c9aee`, `e7251f0` and `0d46e6d` are ancestors of the branch
  head; the count from the recorded base is 6.
- The acceptance criteria of both tasks were checked on the final tree: 39 of 39 on Chromium and 39 of 39 on
  WebKit; `session.spec.ts` holds 8 tests, `password-reset.spec.ts` 7 and `keyboard.spec.ts` 7; the two new specs
  call `newContext` nowhere and give `storageState` no path; no spec calls `waitForTimeout`; the comment of
  `Session__StampCheckInterval` names the test; no process listens on 5081 or 5174.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
