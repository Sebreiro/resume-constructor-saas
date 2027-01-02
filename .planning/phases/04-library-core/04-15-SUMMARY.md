---
phase: 04-library-core
plan: 15
subsystem: ui
tags: [react, tanstack-query, tanstack-router, library, account-isolation, component-tests]

requires:
  - phase: 04-library-core
    provides: the generated client of GET /api/library (04-13), the formatted text field (04-07), the shared form parts and the library texts (04-11)
provides:
  - The route /library behind the guard for a session, with its link in the header and in the return addresses
  - libraryQueryOptions, the query of the whole library
  - userDataKey and dropUserData, the prefix of every query with user data and the function that drops them
  - userDataRule and usePageOfAccount, the two halves of the isolation of accounts in the browser
  - LibraryScreen and LibraryLoad, the page with its loading, failed and empty states
  - applyLibraryMock, libraryReads, releaseHeldLibraryRequests and the second account signed-in-as-another for component tests
  - waitForArrival in the shared test helpers
affects: [04-16, 04-17, 04-18, 04-19]

actuals:
  tokens: 29539
  tasks: 3
  commits: 5
plan_head_before: 7b7244c143d8f8e342ad22797727444fcf82971e
plan_head_after: 6ecb3a0c005dfff68c013c947b3358b5611d99c9

tech-stack:
  added: []
  patterns:
    - "The key of a query with data of a user starts with userDataKey"
    - "The screen of a page of a signed-in user gets usePageOfAccount as its key in the router"
    - "Several requests of one page count as one load: one failure, one block, and Try again asks only what failed"

key-files:
  created:
    - src/frontend/user-app/src/api/library-query.ts
    - src/frontend/user-app/src/api/library-query.test.ts
    - src/frontend/user-app/src/api/library-mock-scenarios.ts
    - src/frontend/user-app/src/api/library-mock-scenarios.test.ts
    - src/frontend/user-app/src/api/user-data.ts
    - src/frontend/user-app/src/api/user-data.test.ts
    - src/frontend/user-app/src/app/user-data-rule.ts
    - src/frontend/user-app/src/app/user-data-rule.test.tsx
    - src/frontend/user-app/src/features/library/index.ts
    - src/frontend/user-app/src/features/library/library-screen.tsx
    - src/frontend/user-app/src/features/library/library-screen.module.css
    - src/frontend/user-app/src/features/library/library-screen.test.tsx
    - src/frontend/user-app/src/features/library/library-load.tsx
    - src/frontend/user-app/src/features/library/library-load.test.tsx
  modified:
    - src/frontend/user-app/src/api/account-mock-scenarios.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/api/mock-worker.ts
    - src/frontend/user-app/src/api/sign-in-methods-query.ts
    - src/frontend/user-app/src/api/sign-in-methods-query.test.ts
    - src/frontend/user-app/src/app/account-nav.tsx
    - src/frontend/user-app/src/app/account-nav.test.tsx
    - src/frontend/user-app/src/app/query-client.ts
    - src/frontend/user-app/src/app/return-path.ts
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/src/app/sign-out.test.tsx
    - src/frontend/user-app/src/shared/testing/index.ts
    - src/frontend/user-app/src/shared/testing/screen-harness.tsx
    - src/frontend/user-app/e2e/keyboard.spec.ts
    - src/frontend/user-app/e2e/google-keyboard.spec.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The rule compares each session answer with the last known account; a failed or missing session answer is no answer and drops nothing"
  - "The page key grows only when a known account is replaced by another one, so a retry of the session does not replace the page and lose focus"
  - "After a change of the account on an open page, focus goes to the page title, as the UI specification says"
  - "The code of the editor is a query of its own; when it cannot be loaded, the page shows a failed load and Try again loads it alone"
  - "A library whose last read failed is not shown, because its rows may be old"

patterns-established:
  - "A test over the query options of the api module names every query without the prefix, so a new query of user data cannot be forgotten"

requirements-completed: [LIB-01, ACCT-07]

coverage:
  - id: D1
    description: "A signed-in user reaches an empty library by the header, with the keyboard too"
    requirement: LIB-01
    verification:
      - kind: e2e
        ref: "e2e/keyboard.spec.ts#a signed-in user opens the library from the header with the keyboard, and it is empty"
        status: pass
      - kind: unit
        ref: "src/features/library/library-screen.test.tsx#shows the title, the sentence and the three headings with their empty texts"
        status: pass
    human_judgment: false
  - id: D2
    description: "No answer of one account is shown to or stored for the next person on the same browser, a late one included"
    requirement: ACCT-07
    verification:
      - kind: unit
        ref: "src/app/user-data-rule.test.tsx#the late answer to the first user does not reach the one who signed in after the sign-out"
        status: pass
      - kind: unit
        ref: "src/app/user-data-rule.test.tsx#shows nothing of the first library after another account is named, and then the second one"
        status: pass
    human_judgment: false
  - id: D3
    description: "A visitor triggers no request for a library, signs in and comes back to it"
    requirement: ACCT-07
    verification:
      - kind: unit
        ref: "src/app/user-data-rule.test.tsx#a visitor who opens the library signs in and comes back to it, and no library is asked before"
        status: pass
    human_judgment: false
  - id: D4
    description: "A failed load never looks like an empty library"
    requirement: LIB-01
    verification:
      - kind: unit
        ref: "src/features/library/library-load.test.tsx#a library request of the kind $kind never looks like an empty library"
        status: pass
    human_judgment: false

duration: 61min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 15: The library in the app Summary

**The page `/library` with one load block for the session, the library and the editor, and a cache rule plus a page key
that keep every answer of one account from the next person on the same browser**

## Performance

- **Duration:** about 61 min, with a pause of the wider test runs until 14:45 that the coordinator asked for
- **Tasks:** 3 of 3
- **Files:** 14 created, 16 modified

## Accomplishments

- A signed-in user sees "Library" before "Account" in the header. The page asks for the library each time it opens and
  shows three headings with their empty texts. A visitor is sent to the sign-in page and comes back.
- When the session ends or names another account, every cached answer with user data is removed in the step in which
  the session answer is stored. An open page is replaced with the page of the next account.
- One block stands for every wait and every failure, and "Try again" asks only what failed.

## Task Commits

1. **Task 1: The library from the header (tracer)** - `8a77b72` (feat)
2. **Task 2: The rule for the data of the last user** - `3cb2490` (test), `a6f2961` (feat)
3. **Task 3: The load block, and the documents** - `bc20276` (test), `6ecb3a0` (feat)

## Checks

| Check | Result |
|-------|--------|
| Task 1: type check, translations, lint | pass |
| Task 1: component tests of `src/api`, `src/app`, the library | 761 passed |
| Task 1: both keyboard specs, chromium and webkit | first run 51 of 52, second run 52 passed; see Issues |
| Task 2: type check, translations, lint, component tests of `src/api`, `src/app`, the account feature | pass, 1512 tests |
| Task 3: type check, translations, lint, component tests of the library and `src/app`, format of `docs` | pass, 496 tests |
| Once before the summary: whole component suite | 88 files, 2195 tests passed |
| Once before the summary: type check, duplication | pass |
| `e2e/keyboard.spec.ts` again after Task 3 | first run 17 of 18, second run 18 passed; see Issues |

The contract and the generated client are unchanged. The tests of Tasks 2 and 3 failed for the right reason before the
code was there: the red-evidence check answered `RED_EVIDENCE_OK` for both.

## Breaks

Each part was taken away alone, the tests were run, and the part was put back.

| Taken away | Tests that turned red |
|------------|-----------------------|
| The call of `userDataRule` | 8 of `user-data-rule.test.tsx`: the four ways a session ends or changes, the ways to sign in, the open page, and both tests of a late answer |
| The key of the library page | "shows nothing of the first library after another account is named, and then the second one" and "a page the browser kept is the page of the second user ..." |
| The key of the account page | "the page of the ways to sign in shows nothing of the first account after another one is named" |
| The removal, with the cancel kept | 8, two of them in `user-data.test.ts` |
| The cancel, with the removal kept | **None.** Removing a query also cancels its request in the present version of TanStack Query, so the cancel is a second safeguard that no test can tell apart |
| The prefix of the library | 9 |
| The prefix of the ways to sign in | 2 |
| The focus move after a change of the account | 1 |
| The key of the loaded part by `libraryId` | "another library gets parts of its own, and the same one keeps its parts" |
| The check that the last read went well | "a library that could not be read again is not shown any more" |
| The focus move after "Try again" | 3 |
| The condition "signed in" of the library query | 2, among them "... no library is asked" |

Without the rule, the late answer of the first user really was on the page of the second one. In the flow with a
sign-out and a sign-in, the page of the second user joined the request of the first that was still open.

## Decisions Made

The key decisions are in the head of this file. The editor as a query of its own follows from the plan's choice that the
library is shown when both are there: otherwise a file that did not arrive would leave the page waiting for ever.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The account mocks know a second account**
- **Found during:** Task 1
- **Issue:** The tests need a second person in one browser, and the library mock needs the session and the problem
  answers of the account mocks.
- **Fix:** `src/api/account-mock-scenarios.ts`, which is **outside the plan's list**, got the session answer
  `signed-in-as-another` and exports the parts the library mock shares.
- **Commit:** `8a77b72`

**2. [Rule 3 - Blocking] One shared wait for the tests**
- **Found during:** Task 3
- **Issue:** The duplication check refused the same wait in three test files.
- **Fix:** `waitForArrival` in `screen-harness.tsx`. Its export is one word in `src/shared/testing/index.ts`, which is
  **outside the plan's list**.
- **Commit:** `6ecb3a0`

**3. [Rule 2 - Missing] Focus after a change of the account**
- **Issue:** The UI specification puts focus on the title then; the plan's behaviour list does not name it.
- **Fix:** `usePageOfAccount` moves it, with a test.
- **Commit:** `a6f2961`

`query-client.test.tsx` is on the plan's list and needed no change: the rule is tested through the whole app.

## Issues Encountered

- **Two browser runs had one failed test each, and both passed when repeated.** In the first, a source file was edited
  while the dev server ran, within a tenth of a second of the failure; that this reloaded the page is concluded from
  the times. In the second, the trace shows the sign-up page loaded twice with a new hash of the prepared packages: the
  package cache in `node_modules/.vite` was older than the first page that loads the editor, so the server prepared the
  packages again during the run. From an empty cache the server finds every package at its start, and all 18 tests
  passed. A developer with an old cache can see this once.
- The transport repeats a read that got a `500`, so one failed load is more than one request in a test.

## Known Stubs

- `library-screen.tsx`: a library with items shows its headings only, as the plan says. Plans 17 to 19 add the items and
  the add buttons. The entry was not written to `.planning/WINDOWS.md`, because that file is shared with the plan that
  runs beside this one.

## For the owner

Nothing to do.

## Notes for later plans

- **A new query with user data** starts its key with `userDataKey`. The first test of `user-data.test.ts` fails until the
  new query is named there.
- **A new page for a signed-in user** gets `key={usePageOfAccount()}` on its screen in `router.tsx`. No tool checks that.
- **Plan 17:** `dropUserData(queryClient)` is ready for an answer that names another `libraryId`. The text
  `load.savedNotShown` and the announcement region are not there yet. `useLibraryLoad` inside `library-screen.tsx` already
  hides a library whose last read failed.
- **Plan 17:** put calls that change the library into `LibraryMock` beside `library`.
- **The status block** now exists three times in nearly the same form: in the account page, in its section "Ways to sign
  in" and in `library-load.tsx`. One shared block in `src/shared/forms/` would replace them; that needs account files
  that were not on this plan's list.
- A test that reads a block with `page.elementLocator` gets a locator by its present text. Wait for the redraw first.

## Next Phase Readiness

The frame is ready for the profile, the contacts and the work experience.

## Self-Check: PASSED

Every created file exists, and the five commits are in the history of the branch.
