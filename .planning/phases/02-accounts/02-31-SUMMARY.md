---
phase: 02-accounts
plan: 31
subsystem: ui
tags: [react, tanstack-router, tanstack-query, session, guards, accessibility, vitest, msw, jscpd]

requires:
  - phase: 02-accounts
    provides: "Plans 28, 29 and 30: the six account screens, their helpers and their component tests"
  - phase: 02-accounts
    provides: "Plan 26: sessionQueryOptions, markSessionStale, isSessionLostError, the account calls and applyAccountMock"
  - phase: 02-accounts
    provides: "Plans 03 and 27: PageTitle with focusPageTitle, the title-only routes of the account pages"
provides:
  - "return-path.ts: returnPaths, the type ReturnPath and safeReturnPath(value), which gives /account for everything that is not exactly one of the app's own paths"
  - "session-guards.tsx: RequireSession (a signed-out visitor goes to /sign-in with returnTo) and VisitorOnly (a signed-in user goes to the safe return address)"
  - "The search value returnTo of /sign-in, kept only when it is a string"
  - "The 401 rule of query-client.ts: a query or a call that fails with a lost session marks the session stale, once, and repeats nothing"
  - "focus-after-move.ts: startFocusAfterMove(router), mounted by app.tsx beside the router"
affects: [02-32, 02-33, 02-35]

actuals:
  tokens: 12424
  tasks: 3
  commits: 6
plan_head_before: 527f1a166ed678bad58cac46f228d081c3d7025c
plan_head_after: b56ad7388008faecdcc0a7f066f13946e137d28e

tech-stack:
  added: []
  patterns:
    - "A guard is a component around the screen of a route, placed in router.tsx; the screen itself knows nothing of it"
    - "A guard that sends the visitor away reads the path of the route it renders in, not the latest location, so its own move does not change what it sends"
    - "A return address is compared with a fixed list by equality; nothing is parsed, cut or decoded"
    - "A rule for every request lives in the query cache and the mutation cache of the one query client, and does not wait for what it starts"
    - "A rule that follows the router is started by a component that shows nothing, mounted beside the router, and ended on unmount"

key-files:
  created:
    - src/frontend/user-app/src/app/return-path.ts
    - src/frontend/user-app/src/app/return-path.test.ts
    - src/frontend/user-app/src/app/session-guards.tsx
    - src/frontend/user-app/src/app/session-guards.test.tsx
    - src/frontend/user-app/src/app/query-client.test.tsx
    - src/frontend/user-app/src/app/focus-after-move.ts
    - src/frontend/user-app/src/app/focus-after-move.test.tsx
  modified:
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/src/app/query-client.ts
    - src/frontend/user-app/src/app/app.tsx
    - src/frontend/user-app/src/app/app.test.tsx

key-decisions:
  - "The return address is safe only when it equals one of seven paths of the app: /, /terms, /privacy, /forgot-password, /reset-password, /verify-email and /account. /sign-in and /sign-up are left out, because a signed-in user is sent away from them. Everything else gives /account"
  - "VisitorOnly takes the search value as it is, of unknown type, and runs safeReturnPath itself, so no caller can pass an address that was not checked"
  - "While the session is not known, a guard shows its page: the account page shows its own checking line, the two forms show at once. A failed session request moves nobody"
  - "The 401 rule leaves out an error of the session query itself, so the rule cannot ask the session in a loop"
  - "The 401 rule does not wait for the new session answer, so the request that failed reports its error at once"
  - "Focus goes to the title only after a move whose path changed and only when the user has pressed a key or a pointer since the app was mounted; a first load, also one a guard redirects, moves no focus"
  - "The duplication pass changed no file: the check found 0 clones on the merged tree, so account-form-parts.tsx was not created"

patterns-established:
  - "A new route of the app is added to returnPaths or named in the agreement test of return-path.test.ts, which compares the list with the router"
  - "A shell test opens the app with a history of its own: empty the query cache, give the router a memory history, render, then router.load()"

requirements-completed: [ACCT-03, ACCT-04]

coverage:
  - id: D1
    description: "The duplication check passes on the merged tree of the three screen plans, with no ignore marker and an unchanged .jscpd.json"
    requirement: "ACCT-03, ACCT-04"
    verification:
      - kind: other
        ref: "corepack pnpm run duplication (0 clones), run at the start and on the final tree"
        status: pass
    human_judgment: false
  - id: D2
    description: "The return address rule: an own path is returned as it is, every foreign, changed or unknown value gives /account, and the list agrees with the router"
    requirement: "ACCT-03"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/return-path.test.ts (23 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The guards: a visitor on /account sees the title and the checking line and then the sign-in page with returnTo; sign-in brings the user back; a signed-in user leaves /sign-in and /sign-up for the safe return address; history is replaced; a held or failed session moves nobody; the open pages show for both sessions"
    requirement: "ACCT-03, ACCT-04"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/session-guards.test.tsx (29 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The 401 rule: a call and a query that fail with a 401 and no known code, or with the code 'not signed in', ask the session again once; a known code, a 403, a 500 and a network error ask nothing; the session query's own 401 asks nothing; the last answer stays meanwhile; queries still do not retry"
    requirement: "ACCT-04"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/query-client.test.tsx (10 tests)"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/app/session-guards.test.tsx (the two tests of a lost session on /account)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Focus after a move: the title has focus after a link and after sign-in; a first load, a first load that redirects, a move with no press and a move that keeps the path move no focus; Tab never stops on the title; the rule ends with the app"
    requirement: "ACCT-03"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/focus-after-move.test.tsx (8 tests)"
        status: pass
    human_judgment: false

metrics:
  duration: 34min
  completed: 2026-12-31
status: complete
---

# Phase 2 Plan 31: Session Guards, Return Address, the 401 Rule and Focus After a Move Summary

**The account page and the two visitor pages follow the session through two guards in the router, the return
address is one of seven own paths or `/account`, a lost session is asked again once from the query client, and
focus lands on the title after a move the user started**

## Performance

- **Duration:** 34 min
- **Started:** 2026-12-31T15:42:44Z
- **Completed:** 2026-12-31T16:17:00Z
- **Tasks:** 3
- **Files modified:** 11 (7 created, 4 changed)

## Accomplishments

- The duplication check passes on the merged tree of plans 28, 29 and 30 with no change: 0 clones in 100 files at
  the start, 0 clones in 107 files at the end. No ignore marker exists in `src`, and `.jscpd.json` is unchanged.
- `safeReturnPath` accepts a value only when it equals one of the app's own paths. `//host`, `/\host`, a full
  address, a path with a search or a fragment, a path with dots, another casing, a trailing slash, a number, an
  object and an empty text all give `/account`. A test compares the list with the routes of the router.
- `RequireSession` sends a signed-out visitor from `/account` to `/sign-in?returnTo=/account` with a replacing
  move. `VisitorOnly` sends a signed-in user from `/sign-in` and `/sign-up` to the safe return address, also with a
  replacing move, so 'Back' does not come back to a page that sends the user away again.
- The query client marks the session stale for every query and every call that fails with a lost session. The page
  keeps its address and its content while the session is asked again. When the new answer says signed out, the
  guard shows the sign-in page, with no message.
- `startFocusAfterMove` puts focus on the title of the new screen after a link, a redirect of a guard and the move
  after sign-in. A first load moves no focus. The title is never a Tab stop.

## Task Commits

1. **Task 1: The duplication pass over the account screens**: no commit. The check found 0 clones at once, so no
   file was changed.
2. **Task 2: The guards and the return address**
   - `ed9842d` test: failing tests for the session guards and the return address
   - `a9c5f64` test: the wait helper of the guard tests no longer copies a block of another test file
   - `b825010` feat: the guards, the return address and their place in the router
3. **Task 3: A lost session is asked again, and focus follows a move**
   - `a849cd2` test: failing tests for the 401 rule and for focus after a move
   - `f96f333` test: one test reads the state of the session request from the cache
   - `b56ad73` feat: the 401 rule, the focus rule and its mount in the app

## Test-first record

### Task 2

- **RED** (`ed9842d`): `vitest run --project component src/app/return-path.test.ts
  src/app/session-guards.test.tsx src/app/app.test.tsx --testTimeout=4000` ended with exit 1. All 23 tests of the
  return address failed on their assertions (`expected '' to be '/account'`), 16 of the 27 guard tests failed
  because no redirect happened, and the 11 tests that describe behaviour the app already had passed.
- Evidence check: the target "a visitor on /account sees the title and the checking line, then the sign-in page"
  and the target "everything else gives /account: two slashes" were each run alone with the JUnit reporter; the
  evidence tool gave `RED_EVIDENCE_OK` (`target_test_failed`) for both. Both targets ran and failed on the planned
  assertion; no file failed to load.
- **GREEN** (`b825010`): the same command passed, 3 files and 67 tests. After one more assertion on `returnTo` was
  added, the guard tests passed, 27 of 27.

### Task 3

- **RED** (`a849cd2`): `vitest run --project component src/app/query-client.test.tsx
  src/app/focus-after-move.test.tsx src/app/session-guards.test.tsx --testTimeout=4000` ended with exit 1: 10 tests
  failed and 37 passed. The four tests of a session asked again failed on the count of session answers
  (`expected 1 to be 2`) or on a request that never ran, the two page tests of a lost session failed because the
  session was never asked again, and four focus tests failed because the title never had focus.
- Evidence check, run on the final test files: the target "a call that fails with a 401 and no known code makes
  the app ask the session again, once" failed with `expected 1 to be 2`, and the target "after a press on a link
  to another page, the title of the new page has focus" failed on the wait for focus. The evidence tool gave
  `RED_EVIDENCE_OK` (`target_test_failed`) for both. Both ran and failed on the planned assertion.
- **GREEN** (`b56ad73`): `vitest run --project component src/app` passed, 7 files and 99 tests.

## Checks run

| Check | Result |
|-------|--------|
| The worktree guard of the brief (branch and base) | pass |
| `corepack pnpm install --frozen-lockfile` | exit 0 |
| Task 1: `corepack pnpm run duplication` | pass, 0 clones in 100 files |
| Task 1: `corepack pnpm run typecheck` | pass |
| Task 1: `eslint --max-warnings 0 src/features/account` | pass |
| Task 1: `vitest run --project component src/features/account` | pass, 13 files, 416 tests |
| Task 1: `corepack pnpm run check:file-names` | pass |
| Task 2 RED: the three test files with `--testTimeout=4000` | exit 1 as planned: 39 failed, 11 passed |
| Task 2: `corepack pnpm run typecheck` | pass |
| Task 2: `eslint --max-warnings 0 src/app` | pass |
| Task 2: `vitest run --project component` on `return-path.test.ts`, `session-guards.test.tsx`, `app.test.tsx` | pass, 3 files, 67 tests |
| Task 2: `corepack pnpm run duplication` | pass, 0 clones |
| Task 3 RED: the three test files with `--testTimeout=4000` | exit 1 as planned: 10 failed, 37 passed |
| Task 3: `corepack pnpm run typecheck` | pass |
| Task 3: `eslint --max-warnings 0 src/app` | pass |
| Task 3: `vitest run --project component src/app` | pass, 7 files, 99 tests |
| Task 3: `corepack pnpm run duplication` | pass, 0 clones in 107 files |
| Final tree: `eslint --max-warnings 0 src/features/account src/app` | pass |
| Final tree: `corepack pnpm run check:file-names` | pass, 167 linted files |
| Final tree: `prettier --check src/app` | pass |
| Final tree: no `jscpd:ignore` in `src`, `.jscpd.json` not in the diff | pass |
| `focus-after-move.ts` calls `focusPageTitle` in one place (line 35) | pass |
| `query-client.ts` still sets `retry: false`; a test reads the value | pass |

Not run, by the rules of this run: `pnpm check`, `check:full`, the whole component project, the e2e tests and the
backend tests.

## Files Created/Modified

- `src/app/return-path.ts`: `returnPaths`, `ReturnPath` and `safeReturnPath`.
- `src/app/return-path.test.ts`: 23 tests, with the agreement of the list and the router.
- `src/app/session-guards.tsx`: `RequireSession` and `VisitorOnly`.
- `src/app/session-guards.test.tsx`: 29 tests of the guards on the real app.
- `src/app/router.tsx`: the search value `returnTo` of `/sign-in` and three page components that put a guard around
  the sign-up screen, the sign-in screen and the account screen.
- `src/app/query-client.ts`: the query cache and the mutation cache with the 401 rule.
- `src/app/query-client.test.tsx`: 10 tests of the rule.
- `src/app/focus-after-move.ts`: `startFocusAfterMove`.
- `src/app/focus-after-move.test.tsx`: 8 tests of the rule on the real app.
- `src/app/app.tsx`: a component that shows nothing and runs the focus rule while the app is mounted.
- `src/app/app.test.tsx`: the test of the address `/account` signs the mock session in, because the page now sends
  a visitor away.

All paths are under `src/frontend/user-app/`.

## Decisions Made

- **The list of return addresses.** Seven paths: `/`, `/terms`, `/privacy`, `/forgot-password`, `/reset-password`,
  `/verify-email` and `/account`. `/sign-in` and `/sign-up` are not in the list: a signed-in user is sent away from
  both, so they can never be where a user returns to. This was the safest reading of an open point.
- **Equality only.** `safeReturnPath` compares the value with the list and does nothing else. A value with a search,
  a fragment, a trailing slash or another casing is foreign. No address is parsed, so no parsing rule can be
  tricked.
- **Unknown session.** While the session request runs, and when it fails, a guard shows its page and moves nobody.
  The account page shows its own checking line or its failure block. The forms of the visitor pages show at once,
  because waiting for the session would hold back a visitor who can already type.
- **The 401 rule asks once and does not wait.** The rule marks the session stale and returns. The failed request
  reports its error at once, and the session query asks the server one time.
- **A press is needed for focus.** The rule moves focus only when a key or a pointer was pressed since the app was
  mounted. This is what separates a move the user started from a first load that a guard redirects.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The guard sent the wrong return address during its own move**
- **Found during:** Task 2, by the guard test (`expected { returnTo: '/sign-in' } to deeply equal { returnTo:
  '/account' }`)
- **Issue:** `RequireSession` read the latest location. While its own move to `/sign-in` ran, it rendered again,
  read `/sign-in` and moved once more with that value.
- **Fix:** The guard reads the path of the route it renders in (`useMatch` with `select`). The sign-in test got an
  assertion on `returnTo`.
- **Files modified:** `src/app/session-guards.tsx`, `src/app/session-guards.test.tsx`
- **Commit:** `b825010`

**2. [Rule 2 - Missing critical] The 401 rule leaves out the session query itself**
- **Found during:** Task 3
- **Issue:** A session request that fails with a 401 would mark itself stale and be asked again, without end.
- **Fix:** The query cache compares the hash of the failed query with the hash of the session key and skips the
  rule for it. A test proves that the session answers stay at one.
- **Files modified:** `src/app/query-client.ts`, `src/app/query-client.test.tsx`
- **Commit:** `b56ad73`

**3. [Rule 1 - Bug] A RED commit was made while the duplication check reported one clone**
- **Found during:** Task 2
- **Issue:** The command chain took the exit code of a filter, not of the duplication check, so commit `ed9842d`
  holds a wait helper that copies a block of `sign-in-screen.test.tsx`.
- **Fix:** The helper became `pathAfterWait`, which waits and reads the path. The check is at 0 clones from
  `a9c5f64` on, and its exit code is read directly since then.
- **Files modified:** `src/app/session-guards.test.tsx`
- **Commit:** `a9c5f64`

### Other deviations

- **Task 1 has no commit and changed no file.** The plan allows this: the check passed at once. The private copies
  listed in the notes of wave 12 were not touched, because no task of this plan touched their files.
- **Tests changed between RED and GREEN.** Task 2: the wait helper (above) and one more assertion on `returnTo`.
  Task 3: the test "while the session is asked again, the last answer stays" read `isFetching` from a hook result
  that renders again only for the values it read, so it failed after the rule worked; it now reads the state of the
  request from the query cache (`f96f333`). The expectation is the same.
- **The Task 3 tests were rewritten before their RED commit.** The first form held three blocks that the
  duplication check counted as clones of other test files. The tests of focus now run on the real app only, the
  tests of the rule read the session through a hook, and the two page tests of a lost session went into
  `session-guards.test.tsx`, which already opens the app with a session. The test of a router of its own was
  dropped; "the rule ends with the app" covers the function that ends the rule.
- **The focus rule is mounted by a component, not by an effect inside `App`.** An effect in `App` made the body of
  `App` a clone of the test harness of the account screens. A component that shows nothing and runs the effect
  keeps `App` a plain tree of providers.
- **`VisitorOnly` takes the raw search value.** The plan names a prop with the return address; the guard takes it
  with the type `unknown` and checks it itself.
- **More tests than the behaviour list.** Added: 'Back' after a redirect, the open pages for both sessions, a move
  that keeps the path, and the rule that ends with the app.
- **No test of `app.test.tsx` changed for the old focus rule.** No test of Phase 1 asserted where focus is after a
  move, so only the test of the address `/account` changed.

## Issues Encountered

- Each new test file of the shell needs "open the app at an address". A shared helper file would need entries in
  `tsconfig.app.json` and `tsconfig.test.json`, which are outside this plan's list, so each file holds a short
  helper of its own, written so the duplication check stays at 0. The proposal is under "Notes for later plans".
- A query that fails while it holds data is marked invalid by the library. A test that expects "not asked again"
  counts the session answers (`dataUpdateCount`) and does not read `isInvalidated`.

## Known Stubs

None.

## For the owner

- Nothing needs a person. One doc is out of date and outside this plan's list:
  `src/frontend/user-app/docs/README.md` describes the shell without the guards, the return address, the 401 rule
  and the focus rule. The text to add is in the hand-back of this plan.

## Notes for later plans

- **Plan 32 (header, sign-out, language).**
  - On `/`, `/terms`, `/privacy`, `/forgot-password`, `/reset-password` and `/verify-email` nothing reads the
    session yet. The header will be the first reader there, so with it the app asks the session once on every page.
  - A sign-out on `/account` sets the session to signed out, and `RequireSession` then moves to
    `/sign-in?returnTo=/account`. If the page after sign-out should be another one, move first and sign out after,
    or move with a replacing move from the sign-out handler.
  - The 401 rule covers `useSetLanguage` and `useSignOut`: a call that fails with a lost session marks the session
    stale; the handler of the call still gets the error.
  - A new route is added to `returnPaths` in `return-path.ts`, or the agreement test fails.
  - The focus rule moves focus to the title after every move with a changed path. A header control that moves the
    user, such as a sign-out that ends on another page, gets focus on the title of that page with no code of its
    own. A change of language changes no path and moves no focus.
- **Plans 33 and 35 (browser proofs).**
  - A first load never moves focus, also when a guard redirects it. A proof of focus needs a real key or pointer
    press before the move, such as a click on a link or Enter in the sign-in form.
  - `/sign-in` keeps `returnTo` in the search only when it is a string. A foreign value stays in the address of the
    sign-in page but is never used: after sign-in the user is on `/account`.
  - The redirects are replacing moves: after a redirect from `/account`, 'Back' leaves the app's history entry and
    does not return to `/account`.
  - While the session is asked again after a lost session, the account page keeps its content and shows no checking
    line.
- **Shell tests.** The pattern: `queryClient.clear()`, `router.update` with a memory history, `render(<App />)`,
  then `await router.load()`. `router.navigate` is typed against the app's routes also on another router.
- **Proposed shared helper, not built.** One file `src/app/app-harness.tsx` with `openApp(session, ...entries)` and
  the wait helper, excluded in `tsconfig.app.json` and included in `tsconfig.test.json` like
  `src/features/account/screen-harness.tsx`. It would replace `renderShellAt` of `app.test.tsx` and the helpers of
  `session-guards.test.tsx` and `focus-after-move.test.tsx`.
- **Private copies.** The copies listed in the notes of wave 12 are unchanged.

## Threat Flags

None. The new surface is the search value `returnTo`, which the plan's threat model covers: it is never used as an
address, only compared with the fixed list.

## Next Phase Readiness

Plan 32 can add the header items on top of the guards and the 401 rule. Plans 33 and 35 can write the browser
proofs of the redirects, the return address and focus.

## Self-Check: PASSED

- The 11 files named above exist in the worktree.
- The 6 commits named above are ancestors of the branch head.
