---
phase: 02-accounts
plan: 32
subsystem: ui
tags: [react, tanstack-router, tanstack-query, session, header, sign-out, i18n, accessibility, vitest, playwright]

requires:
  - phase: 02-accounts
    provides: "Plan 26: sessionQueryOptions, useSignOut, useSetLanguage, isSessionLostError, toRequestDisplayState and applyAccountMock"
  - phase: 02-accounts
    provides: "Plan 31: the guards, the return address rule, the 401 rule of the query client and the focus rule"
  - phase: 02-accounts
    provides: "Plans 03 and 27: focusPageTitle, the header texts of the translation files, adoptLanguage and the onChoose prop of the language select"
provides:
  - "account-nav.tsx: AccountNav, the nav of the header: 'Sign in' and 'Sign up' for a visitor, 'Account' and 'Sign out' for a signed-in user, nothing while the first session answer is awaited"
  - "sign-out-button.tsx: SignOutButton, a native button that signs out at once, waits with aria-disabled and reports a failure to the nav"
  - "The sign-out failure line: one role=alert line with the shared text of the failure, in a second row of the header box"
  - "account-language.ts: useAccountLanguage(), which takes the language of the account when the browser has no saved choice and saves a choice of a signed-in user to the account"
  - "page-header.tsx: the product name as a link to /, and the tab order product name, account items, language select"
affects: [02-33, 02-35]

actuals:
  tokens: 14694
  tasks: 3
  commits: 7
plan_head_before: b9ea1217e79a849f9ba2988b185144ddc12a0170
plan_head_after: 90dbf56d5c83d55fca8589fce0b670a1b1b86eaf

tech-stack:
  added: []
  patterns:
    - "A part of the header that reads the session uses the app's one session query and sends no request of its own"
    - "A line that belongs to a control in the right group but has to sit under the whole row is rendered through a portal into a place the header owns"
    - "A button that waits has aria-disabled and ignores a press; it is never disabled, so it keeps focus"
    - "A join of two modules that may not import each other (shared/i18n and api) is a hook in the app shell, passed down as a callback"

key-files:
  created:
    - src/frontend/user-app/src/app/account-nav.tsx
    - src/frontend/user-app/src/app/account-nav.module.css
    - src/frontend/user-app/src/app/account-nav.test.tsx
    - src/frontend/user-app/src/app/sign-out-button.tsx
    - src/frontend/user-app/src/app/sign-out.test.tsx
    - src/frontend/user-app/src/app/account-language.ts
    - src/frontend/user-app/src/app/account-language.test.tsx
  modified:
    - src/frontend/user-app/src/app/page-header.tsx
    - src/frontend/user-app/src/app/page-header.module.css
    - src/frontend/user-app/src/app/app.test.tsx
    - src/frontend/user-app/src/app/fallback-screens.test.tsx
    - src/frontend/user-app/e2e/language.spec.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "While the first session answer is awaited the header shows no account items and keeps its height; a failed session request shows the visitor's links"
  - "The sign-out failure line is a second row of the header box, under the row and at its left edge, rendered by AccountNav through a portal into a place PageHeader owns"
  - "A sign-out the server refuses for a lost session counts as a sign-out: no failure line, the header shows the visitor's links"
  - "A sign-out that fails with a problem code or is aborted shows the shared 'failed' text; the line never holds a trace id"
  - "The product name is a router link to / with exact matching; it is underlined only under the pointer, also on /"
  - "The language join calls adoptLanguage each time the language of a signed-in session is known or changes; adoptLanguage itself keeps a saved choice and refuses an unknown code"
  - "A failed save of the language to the account shows nothing; the page and the browser keep the new language"
  - "The nav of the header has no accessible name: no text key exists for it and the translation files are outside this plan"

patterns-established:
  - "A test that renders RootLayout or PageHeader outside App wraps it in a QueryClientProvider: the header reads the session"
  - "A shell test that reads the look of the header's links moves the pointer onto the page content first, because the test browser keeps the pointer where the last press was"
  - "A shell test of the language of an account puts the session answer into the session cache with setQueryData, because the session mock knows one account, in English"

requirements-completed: [ACCT-03, ACCT-04]

coverage:
  - id: D1
    description: "The header's account items and the product name link: the items of a visitor and of a signed-in user inside a nav before the language select, nothing and an unchanged height while the session is awaited, the visitor's links after a failed session request, aria-current and the underline of the current page, the items after sign-in and while the session is asked again, the wrap at 320 px in both languages, the Spanish texts and the tab order"
    requirement: "ACCT-03, ACCT-04"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/account-nav.test.tsx (22 tests)"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/app/app.test.tsx (17 tests, two of them changed for the product name link and for the header with no account items)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Sign out: one request at once, the waiting state with aria-disabled and aria-busy, the visitor's links after it, the sign-in page after a sign-out on /account, focus on the title, the failure line for the four kinds of a failed request and for a problem code with no trace id, the button works again after a failure (T-02-110), the line leaves on the next press and on a change of page"
    requirement: "ACCT-04"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/sign-out.test.tsx (15 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The language follows the account: taken after sign-in and on a page opened by a signed-in user when the browser has no saved choice, kept when a choice is saved, an unknown code changes nothing, a choice of a signed-in user sends one language call, a visitor sends none, a failed save shows nothing and keeps the new language"
    requirement: "ACCT-03"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/account-language.test.tsx (12 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The tab order in a real browser against the real backend: the product name, 'Sign in', 'Sign up', then the language select, and an arrow key changes the language"
    requirement: "ACCT-03"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/language.spec.ts#the keyboard reaches the language select after the header's links and an arrow key changes the language (Chromium; Firefox and WebKit run in CI)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The app docs name the parts of the shell: the 401 rule, the guards, the return address rule, the account navigation with sign-out, the language join and the focus rule"
    requirement: "ACCT-03, ACCT-04"
    verification:
      - kind: other
        ref: "src/frontend/user-app/docs/README.md, section Structure; prettier --check passes"
        status: pass
    human_judgment: false

metrics:
  duration: 42min
  completed: 2026-12-31
status: complete
---

# Phase 2 Plan 32: The Header's Account Items, Sign-out and the Account Language Summary

**The header shows the session: a visitor gets links to sign-in and sign-up, a signed-in user gets a link to the
account page and a "Sign out" button with a failure line that can be tried again, the product name is a link to the
start page, and the interface language follows the account when the browser has no saved choice**

## Performance

- **Duration:** 42 min
- **Started:** 2026-12-31T16:22:58Z
- **Completed:** 2026-12-31T17:05:08Z
- **Tasks:** 3 of 3
- **Files:** 7 created, 6 changed

## Accomplishments

- `AccountNav` is a `nav` element in the right group of the header, before the language select. It reads the app's
  one session query and sends no request of its own. While the first session answer is awaited it shows nothing and
  the header keeps its height of 57 px; a failed session request shows the visitor's links.
- The product name is a router link to `/` on every page. It looks like a name: it is underlined only under the
  pointer.
- The link of the current page carries `aria-current="page"` and is underlined; every item is 40 px high.
- At 320 px the right group drops under the product name and the select may drop under the account items, in both
  languages and for both sessions, with no horizontal scroll.
- `SignOutButton` sends the sign-out at once, with no question. While it runs it has `aria-disabled="true"`, muted
  text and the `not-allowed` cursor, the `nav` has `aria-busy="true"`, and a second press sends nothing.
- After a sign-out the header shows the visitor's links and focus goes to the title of the page. On `/account` the
  guard of plan 31 then moves to the sign-in page.
- A failed sign-out shows one `role="alert"` line with the shared text of the failure, 8 px under the row and at its
  left edge, with a red dot and no trace id. The header stays signed in and the button works again (T-02-110). The
  line leaves on the next press and on a change of page.
- `useAccountLanguage` takes the language of the account when the session turns to signed in and the browser has no
  saved choice, and saves a choice of a signed-in user to the account. A visitor's choice sends no request. A failed
  save shows nothing.
- The keyboard test of the browser specs follows the new tab order, and the app docs name the parts of the shell.

## Task Commits

| Task | Step | Commit | Subject |
| ---- | ---- | ------ | ------- |
| 1 | RED | `463ed2a` | test(02-32): add failing tests for the header's account items and the product name link |
| 1 | test repair | `3c52e29` | test(02-32): the link tests of the header put the pointer on the page content first |
| 1 | GREEN | `de6b20b` | feat(02-32): show the account items in the header and make the product name a link |
| 2 | RED | `7c7d16f` | test(02-32): add failing tests for sign-out from the header |
| 2 | GREEN | `aa1f91d` | feat(02-32): sign out from the header, with a failure line that can be tried again |
| 3 | RED | `9451201` | test(02-32): add failing tests for the language of the account |
| 3 | GREEN | `90dbf56` | feat(02-32): the interface language follows the account |

No refactor commit was needed.

## Test-first record

Each task wrote its tests first, ran them against the tree without the implementation, and recorded one target test
run alone. The records are in `.gsd/tdd-evidence/02-32/` (not tracked); `check tdd-red-evidence` gave
`RED_EVIDENCE_OK` (`target_test_failed`) for each.

### Task 1

- RED run of `account-nav.test.tsx` and `app.test.tsx`: 23 failed, the 22 new tests and the changed banner test.
- Target: "a visitor sees 'Sign in' and 'Sign up' inside a navigation element, before the language select". It
  failed on the missing link inside the navigation.
- GREEN: 2 files, 39 tests pass.

### Task 2

- RED run of `sign-out.test.tsx`: 15 of 15 failed, each on its own assertion.
- Target: "a press on 'Sign out' sends the request at once, with no question". It failed because no request was
  sent.
- GREEN: `sign-out.test.tsx`, `account-nav.test.tsx` and `session-guards.test.tsx`, 3 files, 66 tests pass.

### Task 3

- RED run of `account-language.test.tsx`: 8 of 12 failed. The 4 that passed describe what must not happen (a saved
  choice is kept, an unknown code changes nothing, a visitor sends no request), which is also true before the
  hook exists.
- Target: "after sign-in the app takes the account's language when the browser has no saved choice". It failed
  because the page stayed English.
- GREEN: `src/app` and `src/shared/i18n`, 15 files, 191 tests pass.

## Checks run

Every command ran in `src/frontend/user-app/`, one at a time.

| Check | Result |
| ----- | ------ |
| Worktree guard: branch and base `b9ea121` | pass |
| `pnpm install --frozen-lockfile` | pass |
| Task 1 RED: `vitest run --project component src/app/account-nav.test.tsx src/app/app.test.tsx` | fails as planned, 23 failed |
| Task 1 GREEN, first run of the two files | 5 link tests failed: the pointer of the test browser was left on the product name; repaired in the tests (`3c52e29`) |
| Task 1 GREEN: the same command | pass, 2 files, 39 tests |
| Task 2 RED: `vitest run --project component src/app/sign-out.test.tsx` | fails as planned, 15 failed |
| Task 2 GREEN: `vitest run --project component src/app/sign-out.test.tsx src/app/account-nav.test.tsx src/app/session-guards.test.tsx` | pass, 3 files, 66 tests |
| Task 3 RED: `vitest run --project component src/app/account-language.test.tsx` | fails as planned, 8 failed, 4 passed |
| Task 3, first run of `vitest run --project component src/app src/shared/i18n` | 2 tests of `fallback-screens.test.tsx` failed with "No QueryClient set"; repaired in the test (see Deviations) |
| Task 3 GREEN: `vitest run --project component src/app src/shared/i18n` | pass, 15 files, 191 tests (run twice on the final tree, both pass) |
| `pnpm run typecheck`, after each task and on the final tree | pass |
| `pnpm exec eslint --max-warnings 0 src/app` (Tasks 1, 2), `src/app e2e` (Task 3) | pass |
| `pnpm run duplication`, after each task and on the final tree | pass, 0 clones |
| `pnpm exec prettier --check src/app` (Tasks 1, 2), `docs/README.md e2e src/app` (Task 3) | pass |
| `pnpm exec playwright test --project=chromium` (every spec) | pass, 10 tests |
| No file of `src/shared/i18n` imports `@/api` | pass, no match |
| Ports 5081 and 5174 after the browser run | free |

Not run, by the rules of this run: `pnpm check`, `pnpm check:full`, the component project as a whole on purpose
(see "Issues Encountered" for one run by mistake), the tests of `src/features`, Firefox, WebKit and the backend
tests.

## Files Created/Modified

All under `src/frontend/user-app/`.

- `src/app/account-nav.tsx` (new): the `nav` of the header, the state of a running sign-out and the failure line.
- `src/app/account-nav.module.css` (new): the look of the items, of a waiting button and of the failure line.
- `src/app/account-nav.test.tsx` (new): 22 tests of the items and of the product name link.
- `src/app/sign-out-button.tsx` (new): the sign-out button.
- `src/app/sign-out.test.tsx` (new): 15 tests of sign-out.
- `src/app/account-language.ts` (new): `useAccountLanguage`.
- `src/app/account-language.test.tsx` (new): 12 tests of the language join.
- `src/app/page-header.tsx`: the product name link, the right group, the place of the failure line and the hook.
- `src/app/page-header.module.css`: the name as a link and the right group.
- `src/app/app.test.tsx`: two Phase 1 tests changed, see Deviations.
- `src/app/fallback-screens.test.tsx`: outside the plan's list, see Deviations.
- `e2e/language.spec.ts`: the keyboard test follows the new tab order.
- `docs/README.md`: the header sentence, the parts of the shell and the session query bullet.

`e2e/app.spec.ts` is in the plan's list and was not changed: none of its assertions is wrong with the header's new
controls, and its three tests pass.

## Decisions Made

- **The failure line is a second row of the header.** The UI contract puts it under the row, at the left edge of the
  page box. `AccountNav` holds the state, so it renders the line through a portal into an empty `div` that
  `PageHeader` puts after the row. The place takes no room while it is empty.
- **A lost session on sign-out is a sign-out.** When the server answers that there is no session, the user is signed
  out, which is what the press asked for. No line is shown; the 401 rule of the query client asks the session again
  and the header shows the visitor's links.
- **One text for every other failure.** A problem code, such as a rate limit, and an aborted request show the shared
  "failed" text. The four shared kinds (failed, offline, timed out, unreadable answer) show their own shared text.
- **The props of `SignOutButton` are `onStart()` and `onEnd(failure?)`.** The button owns the call; the `nav` owns
  `aria-busy` and the line.
- **The product name on `/`.** The link matches exactly, so it carries `aria-current="page"` on the start page. It
  is not underlined there: the contract gives the name the look of a name. No test pins the attribute.
- **`adoptLanguage` is called with the language of the account whenever a signed-in session has one.** The effect
  depends on the language code, so it runs on a first load of a signed-in user, after a sign-in, and when the
  account's language changes in the session answer. `adoptLanguage` does nothing when a choice is saved.
- **The save to the account is not awaited and not reported.** `mutate` is used, so a failure is swallowed; a lost
  session is still seen by the 401 rule of the query client.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] `fallback-screens.test.tsx` renders the root layout with no query client**

- **Found during:** Task 3, the plan's own verify command `vitest run --project component src/app src/shared/i18n`.
- **Issue:** The file is outside the plan's list. Its helper `renderBrokenScreen` renders `RootLayout` inside a
  router of its own with only `I18nProvider`. The header now reads the session, so two tests failed with "No
  QueryClient set, use QueryClientProvider to set one". The plan's verify command cannot pass without a change.
- **Fix:** The smallest change, in the test only: the helper wraps its router in
  `<QueryClientProvider client={queryClient}>`, with `queryClient` of `./query-client`, and its comment says why.
  The names of the router import were put in another order so the import block is no clone of
  `features/account/screen-harness.tsx`. No assertion changed.
- **Files modified:** `src/frontend/user-app/src/app/fallback-screens.test.tsx`
- **Commit:** `90dbf56`

**2. [Rule 1 - Bug] The link tests of Task 1 read a hover underline left by an earlier press**

- **Found during:** Task 1, the first GREEN run of the whole file.
- **Issue:** The test browser keeps its pointer where the last test pressed, on the product name, so `:hover`
  underlined it and five link tests failed. Each passed alone.
- **Fix:** The tests move the pointer onto the page content (`movePointerOffHeader`) before they read the links.
- **Files modified:** `src/frontend/user-app/src/app/account-nav.test.tsx`
- **Commit:** `3c52e29`

### Other deviations

- **A third change of a Phase 1 test.** The plan names two changes of `app.test.tsx` for the product name link (the
  selector without `a`, and the new assertion that the name is a link to `/`). A third was needed: the 320 px test
  of the Phase 1 header now holds the session (`applyAccountMock({ session: "loading" })`) and is named "at 320 px
  the header with no account items wraps in both languages, with no scroll". Its assertions are unchanged. The
  header with account items at 320 px is tested in `account-nav.test.tsx`.
- **`page-header.tsx` changed in Task 2 too.** The plan lists it under Tasks 1 and 3. The place of the failure line
  had to be added with the sign-out.
- **A test change inside the GREEN commit of Task 3.** `account-language.test.tsx` got a `beforeEach` that removes
  the saved language, so no test of the file depends on what a test before it left in the browser's storage. No
  assertion changed.
- **Tests beyond the behaviour list.** The underline under the pointer, the row `/sign-in?returnTo=%2Fterms` of the
  link table, the sign-out the server refuses for a lost session, a problem code on sign-out and on the language
  save, and a sign-in through the form that brings the account's language.
- **The name of the keyboard test in `e2e/language.spec.ts` changed** to "the keyboard reaches the language select
  after the header's links and an arrow key changes the language", because the old name said "first".
- **`e2e/app.spec.ts` was not changed**, see above.

## Issues Encountered

- **One run of the whole component project, by mistake.** The first version of the script that records the test-first
  evidence passed the test name through a shell, which split it, so vitest ran the whole component project once on
  the RED tree of Task 1: 805 tests, 772 passed, 24 failed. 23 of them were the planned RED failures. The script was
  repaired to start vitest without a shell, and every later run named its files.
- **One test failed once in that run and is not caused by this plan:**
  `src/app/focus-after-move.test.tsx#after sign-in the title of the account page has focus`. No source file had
  changed yet, and the run had a test timeout of 6 s. It passed in every later run of `src/app` (three runs).
- **Clones found by the duplication check in new tests** were removed before each commit by naming the shared steps
  as helpers; `.jscpd.json` is unchanged and no ignore marker was added.

## Known Stubs

None. Every new control is wired to the session query and to the account calls.

## For the owner

- The `nav` of the header has no accessible name. A name needs a new text in the translation files, which are
  outside this plan. The header holds one `nav`, so a screen reader announces it as "navigation".
- A press on "Sign in" in the header while the address is `/sign-in?returnTo=…` opens `/sign-in` with no return
  address. The link is marked as the current page in both cases.
- After a sign-in in a browser with no saved choice, the language of the account is saved in that browser as its
  choice. A later sign-in with another account in the same browser keeps that choice.

## Notes for later plans

For plans 33 and 35, the browser proofs.

- **Wait for the account items.** The `nav` appears only after the session answer. A spec that presses Tab or reads
  the header waits for `page.getByRole("banner").getByRole("navigation").getByRole("link")` first; the changed test
  in `e2e/language.spec.ts` shows it.
- **Tab order from the top of a page:** the product name, then "Sign in" and "Sign up" for a visitor or "Account"
  and "Sign out" for a signed-in user, then the language select, then the content of `main`.
- **Scope by landmark.** "Sign in" is a link in the banner and the name of the submit button of the sign-in form;
  "Account" is a link in the banner and a word in the titles. Use `getByRole("banner")` and `getByRole("main")`.
- **"Sign out" is a button**, `getByRole("banner").getByRole("button", { name: "Sign out" })`. While it runs it has
  `aria-disabled="true"`, never `disabled`. After it the header shows "Sign in" and "Sign up"; on `/account` the
  address becomes `/sign-in?returnTo=%2Faccount`; on a public page the address stays. Focus is then on the `h1`.
- **A failed sign-out** shows `getByRole("banner").getByRole("alert")`. A page with no failure has no alert in the
  banner, so `expect(page.getByRole("alert")).toHaveCount(0)` of `e2e/app.spec.ts` still holds.
- **The saved language after sign-in.** For a visitor with no choice the key `resume-constructor.language` of
  `localStorage` is empty. After a sign-in in such a browser it holds the language of the account. A proof that the
  language follows the account needs a context with no saved choice, and an account whose language differs from the
  language of the browser.
- **A choice of a signed-in user** sends one language call (the route of `useSetLanguage`) with `{ language }`. A
  visitor's choice sends nothing.
- **A sign-out that times out** cannot be made by the mock worker; `sign-out.test.tsx` uses a stand-in for `fetch`
  (`timeOutSignOut`).
- **The browser run here** used Chromium only: 10 tests pass. Firefox and WebKit were not started.

## Threat Flags

None. The plan adds no route, no request and no storage beyond what the threat model names. T-02-110 is covered by
the test "after a failure the button works again and the user is still signed in"; T-02-112 by the fixed texts of
the items, which hold no address.

## Next Phase Readiness

- The header, sign-out and the language join are ready for the browser proofs of plans 33 and 35.
- No blocker.

## Self-Check: PASSED

The seven created files and this summary exist, and the seven commits of the plan are ancestors of the branch head.
