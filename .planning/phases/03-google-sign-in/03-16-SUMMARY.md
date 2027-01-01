---
phase: 03-google-sign-in
plan: 16
subsystem: ui
tags: [react, tanstack-query, tanstack-router, vitest, playwright, msw, google-sign-in]
status: complete

# Dependency graph
requires:
  - phase: 03-google-sign-in
    provides: "plan 13 - the routes GET /api/account/google/pending-sign-up and POST /api/account/google/sign-up, the pending cookie and the two 409 codes DocumentsChanged and GoogleSignUpExpired"
  - phase: 03-google-sign-in
    provides: "plan 12 - GoogleBlock on /sign-up, the browser step passStandIn and the stand-in's page under the app's own origin"
  - phase: 03-google-sign-in
    provides: "plan 14 - the browser step continueWithGoogleAs and the pattern of a test that opens the app with a history of its own"
  - phase: 03-google-sign-in
    provides: "plan 05 - the texts googleSignUp.* of the account translation files, in both languages"
provides:
  - googlePendingSignUpQueryOptions, the query of the pending Google sign-up, and the type GooglePendingSignUpResponseDto
  - useGoogleSignUp, the tenth account call, which asks the session again and never sends an accepted sign-up twice
  - The account mock member pendingSignUp with six kinds, the call googleSignUp, and the address mockPendingSignUpAddress
  - GoogleSignUpScreen, the consent page, and the route /sign-up/google inside the guard for visitors
  - ConsentLabel in a file of its own, used by the sign-up form and the consent form
  - The page googleSignUp in form-texts.ts with its one field acceptsDocuments
  - The browser step signUpWithGoogle, the check expectAccountPage and the constants googleSignUpPage in e2e/account.ts
  - e2e/google-sign-up.spec.ts, the browser proof of success criteria 1 and 2 of the phase, on Chromium and WebKit
affects: [03-18, 03-19, 03-24]

# Actuals - chars/4 over the realized diff (134,679 characters of git diff base..HEAD)
actuals:
  tokens: 33670
  tasks: 3
  commits: 5
plan_head_before: 0748d0913fbf2fc970fbafde353e35a048d4f493
plan_head_after: 85e9182e9ede3480291162bcbac06e31026586f0

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A query that a page asks once has a query function of its own that does not take the abort signal, so a page the development build mounts twice keeps its one request"
    - "A call that must never be sent twice after the server accepted it keeps that fact in a ref of its hook, joins a call that runs, and only repeats the step after the acceptance"
    - "A failed view that must keep its button while the page asks again is derived from the error count of the query, which a new request does not reset"
    - "A test that counts the requests of a retry starts counting at the press, because the transport repeats a GET the server failed"

key-files:
  created:
    - src/frontend/user-app/src/api/google-sign-up-query.ts
    - src/frontend/user-app/src/api/google-sign-up-query.test.ts
    - src/frontend/user-app/src/features/account/consent-label.tsx
    - src/frontend/user-app/src/features/account/google-sign-up-screen.tsx
    - src/frontend/user-app/src/features/account/google-sign-up-screen.module.css
    - src/frontend/user-app/src/features/account/google-sign-up-screen.test.tsx
    - src/frontend/user-app/src/app/google-sign-up-route.test.tsx
    - src/frontend/user-app/e2e/google-sign-up.spec.ts
  modified:
    - src/frontend/user-app/src/api/account-calls.ts
    - src/frontend/user-app/src/api/account-calls.test.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.test.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/features/account/sign-up-form.tsx
    - src/frontend/user-app/src/features/account/form-texts.ts
    - src/frontend/user-app/src/features/account/form-texts.test.ts
    - src/frontend/user-app/src/features/account/screen-harness.tsx
    - src/frontend/user-app/src/features/account/index.ts
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/src/app/return-path.test.ts
    - src/frontend/user-app/e2e/account.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The memory of an accepted sign-up lives in the hook useGoogleSignUp, in a ref, and not in the screen. The plan's threat table names the screen; the hook instance is the one the screen mounts, so the life of the memory is the same, and the rule is tested once in the api module and once on the page."
  - "The query of the pending sign-up has a query function of its own that does not take the abort signal. With the generated query function a page that is mounted twice sends two requests, which the test of the twice-mounted reader shows."
  - "The query does not retry and is dropped when no part reads it (gcTime 0), so every open of the consent page asks the server and no old answer is shown."
  - "The mock of the pending sign-up has six kinds: pending, none, loading, failed, offline and invalid-response. The last two go beyond the kinds of the session mock, so the screen test uses the shared table of the request kinds."
  - "The failed view of the page is derived from the error count of the query, so the button 'Try again' stays on the page and keeps keyboard focus while the page asks again."
  - "The ended text needs no wait for a paint: it comes with the answer of the request, which is always later than the first paint, and it is an alert element that was not on the page before."
  - "A pending answer without an address shows the form with an empty value. The server sends the address with every pending answer; the contract allows it to be absent."
  - "The route test asserts the two links of the visitor in the header and not that neither is marked as the open page: that part of the contract is not met, see 'Not done, and why'."

patterns-established:
  - "A screen test reads the status block from its element (div[aria-busy]) and the form message inside the form, never as the one status of the page"
  - "A browser test of a Google sign-up uses signUpWithGoogle and then expectAccountPage; the stand-in derives the subject from the address, so the same address is the same Google account"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The query of the pending sign-up: asked once, also by a part that is mounted twice, never repeated on focus, on reconnect or after a failure, and dropped when nothing reads it"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/google-sign-up-query.test.ts#the options ask the pending sign-up route once and give the validated answer"
        status: pass
      - kind: automated_ui
        ref: "src/api/google-sign-up-query.test.ts#a reader the development build mounts twice sends one request"
        status: pass
    human_judgment: false
  - id: D2
    description: "useGoogleSignUp: sends what it was given and nothing else, asks the session again before it reports success, is not sent a second time while it runs or after the server accepted it"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/account-calls.test.ts#the Google sign-up sends what it was given and nothing else, with the request header"
        status: pass
      - kind: automated_ui
        ref: "src/api/account-calls.test.ts#an accepted Google sign-up is never sent again: the next call only asks the session again"
        status: pass
      - kind: automated_ui
        ref: "src/api/account-calls.test.ts#a second Google sign-up while the first runs is not sent and ends as the first does"
        status: pass
    human_judgment: false
  - id: D3
    description: "The account mock answers the pending sign-up and the Google sign-up, and follows an accepted sign-up as the server does"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/account-mock-scenarios.test.ts#the mock names ten calls, and the Google start and the Google sign-up are two of them"
        status: pass
    human_judgment: false
  - id: D4
    description: "The status block of the consent page (E4): the checking line, the ended text as an alert that comes after the first paint, the four request kinds with the trace id line and 'Try again', and focus on the title after an answer"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#while the pending sign-up is asked the page shows its title and one checking line, and no more"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#with no pending sign-up the ended text is an alert that comes after the first paint"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#a request for the pending sign-up of the kind $kind shows its text, its trace id line and 'Try again'"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#'Try again' asks again: the block is busy, the button waits, and a second press asks nothing"
        status: pass
    human_judgment: false
  - id: D5
    description: "The consent form (E3): the address from Google, the box never ticked at first, no request without the tick, one request with the acceptance, the two versions and the language and no address, and every problem in its place (threat T-03-61)"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#a pending sign-up shows the sentence, the address, the box not ticked, the button and the link"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#a submit without the tick sends nothing, shows the consent error and moves focus to the box"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#a submit with the tick sends one request: the acceptance, the two versions and the language"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#a sign-up that waited too long shows the ended view in place of the form, with focus on the title"
        status: pass
    human_judgment: false
  - id: D6
    description: "A sign-up the server accepted is never sent a second time: after a failed session request the next press asks only for the session (threat T-03-62)"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#an accepted sign-up whose session request failed is not sent again: a press asks the session"
        status: pass
    human_judgment: false
  - id: D7
    description: "The route /sign-up/google: shown to a visitor before the session answer, a signed-in user sent to /account with a replacing move, the move after the sign-up with focus on the title, and no return address"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/app/google-sign-up-route.test.tsx#a visitor sees the consent page before the session answer is there"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-sign-up-route.test.tsx#a signed-in user who opens the consent page is sent to /account, and Back does not return to it"
        status: pass
      - kind: automated_ui
        ref: "src/app/google-sign-up-route.test.tsx#after the sign-up the app is on /account with focus on its title, and Back does not return"
        status: pass
      - kind: automated_ui
        ref: "src/app/return-path.test.ts#the list and the router agree: the list holds every route but the three visitor pages, and no other path"
        status: pass
    human_judgment: false
  - id: D8
    description: "The header of the consent page shows the visitor's links, and neither is marked as the open page"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/app/google-sign-up-route.test.tsx#the header of the consent page shows the visitor's links"
        status: pass
      - kind: automated_ui
        ref: "not built: the link 'Sign up' is marked as the open page on /sign-up/google; the fix is in src/app/account-nav.tsx, outside the files of this plan"
        status: fail
    human_judgment: false
  - id: D9
    description: "The consent label exists once and both forms use it; the sign-up form of Phase 2 behaves as before"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/sign-up-screen.test.tsx (the whole file, unchanged)"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/google-sign-up-screen.test.tsx#the consent label is the one of the sign-up form: two links that open the documents in a new tab"
        status: pass
    human_judgment: false
  - id: D10
    description: "The page googleSignUp in the form texts: its one field, the texts of the sign-up form, and no text of its own for GoogleSignUpExpired"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/form-texts.test.ts#the consent page of a Google sign-up has one field, the acceptance, and the texts of the sign-up form"
        status: pass
    human_judgment: false
  - id: D11
    description: "Success criteria 1 and 2 in a browser on the real backend with the stand-in provider: a sign-up that needs the acceptance, and the same account on every later sign-in, also with a return address"
    requirement: ACCT-06
    verification:
      - kind: e2e
        ref: "e2e/google-sign-up.spec.ts#a visitor signs up with Google and must accept the documents"
        status: pass
      - kind: e2e
        ref: "e2e/google-sign-up.spec.ts#a Google sign-in reaches the same account every time"
        status: pass
      - kind: e2e
        ref: "e2e/google-sign-up.spec.ts#a Google sign-in with a return address lands there"
        status: pass
    human_judgment: false
  - id: D12
    description: "An unverified account of the address is replaced, the ended page shows the way back, and a signed-in user is sent on, seen from the browser"
    requirement: ACCT-06
    verification:
      - kind: e2e
        ref: "e2e/google-sign-up.spec.ts#a Google sign-up replaces an unverified account of the address"
        status: pass
      - kind: e2e
        ref: "e2e/google-sign-up.spec.ts#the consent page without a pending sign-up shows the way back"
        status: pass
      - kind: e2e
        ref: "e2e/google-sign-up.spec.ts#a signed-in user is sent from the consent page to the account page"
        status: pass
    human_judgment: false
  - id: D13
    description: "The app document names the route, the page and its states, the tenth call, the pending query, the mock and the spec"
    requirement: ACCT-06
    verification:
      - kind: automated_check
        ref: "corepack pnpm exec prettier --check docs"
        status: pass
    human_judgment: false
---

# Phase 3 Plan 16: The consent page of a Google sign-up Summary

**The page `/sign-up/google` that finishes a Google sign-up: it shows the address that came from Google, asks for
the acceptance of the two documents with a box that is never ticked by the app, and sends the sign-up once; success
criteria 1 and 2 of the phase pass in a browser on the real backend with the stand-in provider.**

## Performance

- **Duration:** 46 min
- **Started:** 2027-01-01T02:27:24Z
- **Completed:** 2027-01-01T03:13:00Z
- **Tasks:** 3 of 3
- **Files:** 8 created, 14 modified

## Accomplishments

- The api module has the query of the pending sign-up and the tenth account call. `useGoogleSignUp` asks the
  session again before it reports success, as the sign-in does. A second call while the first runs joins it, and a
  sign-up the server accepted is never sent again by the same page: the next call only asks the session again.
- The account mock answers the route of the pending sign-up with six kinds and the Google sign-up as the tenth
  call. An accepted Google sign-up makes the session route answer signed in and the pending route answer none.
- `GoogleSignUpScreen` has one title and four views: the checking line, the form, the ended view and the failed
  view with "Try again". The form holds no literal text and sends no address.
- The consent label moved to `consent-label.tsx` unchanged, and the sign-up form of Phase 2 uses it from there.
- Six browser tests run the whole way on the real backend: a sign-up with the consent page, two later sign-ins
  that reach the same account, a return address, an unverified account that is replaced, the ended page and a
  signed-in user who is sent on. All pass on Chromium and WebKit; none is skipped.

## Task Commits

1. **Task 1: The pending sign-up query, the Google sign-up call and their mocks** - `fb318b6` (test, RED),
   `9f35e10` (feat, GREEN)
2. **Task 2: The consent page and its route** - `792e530` (test, RED), `121ebab` (feat, GREEN)
3. **Task 3: Success criteria 1 and 2 in a browser on the real backend** - `85e9182` (test)

## RED evidence

Each RED run wrote a JUnit report into `.gsd/tdd-evidence/03-16/`, which is kept out of the history, and the
evidence check of the planning tool answered `RED_EVIDENCE_OK` with the reason `target_test_failed` for each target.
Each RED commit holds the tests and a stub that does nothing, so the test files load and fail on what they assert.

| Task | Run | Result | Targets the check accepted |
| ---- | --- | ------ | -------------------------- |
| 1 | three test files of the api module | exit 1: 124 tests, 87 passed, 37 failed | "the options ask the pending sign-up route once and give the validated answer"; "the Google sign-up sends what it was given and nothing else, with the request header"; "the mock names ten calls, and the Google start and the Google sign-up are two of them" |
| 2 | four test files of the page and the route | exit 1: 313 tests, 265 passed, 48 failed | "a pending sign-up shows the sentence, the address, the box not ticked, the button and the link"; "a visitor sees the consent page before the session answer is there"; "the list and the router agree: the list holds every route but the three visitor pages, and no other path" |

In both runs every test that existed before passed, and every failure was a test of the new behaviour. Two of the
48 failures of Task 2 were a `TypeError` inside `fieldErrorsOfPage`, because the page `googleSignUp` was not known
yet; they were not used as targets. One new row passed at RED, and rightly: `/sign-up/google` was no return address
before the route existed, and it is none after.

## Files Created/Modified

- `src/api/google-sign-up-query.ts` - the query options of the pending sign-up
- `src/api/account-calls.ts` - `useGoogleSignUp` and the type of its request
- `src/api/account-mock-scenarios.ts` - the pending answer, the call `googleSignUp`, the fixed address
- `src/api/index.ts` - the new exports
- `src/features/account/consent-label.tsx` - the label of the consent box, moved from the sign-up form
- `src/features/account/sign-up-form.tsx` - uses the moved label
- `src/features/account/google-sign-up-screen.tsx`, `.module.css` - the consent page
- `src/features/account/form-texts.ts` - the page `googleSignUp` and its one field
- `src/features/account/screen-harness.tsx` - the path `/sign-up/google` among the paths of the app
- `src/features/account/index.ts` - exports `GoogleSignUpScreen`
- `src/app/router.tsx` - the route inside the guard for visitors
- `e2e/account.ts` - `signUpWithGoogle`, `expectAccountPage`, `googleSignUpPage`
- `e2e/google-sign-up.spec.ts` - the six browser tests
- `docs/README.md` - the route, the page and its states, the tenth call, the pending query, the mock, the spec
- Seven test files: three of the api module, `google-sign-up-screen.test.tsx`, `form-texts.test.ts`,
  `google-sign-up-route.test.tsx`, `return-path.test.ts`

## Decisions Made

See `key-decisions` in the frontmatter. Two of them change what the plan wrote:

- The plan's threat table says "the screen remembers 'accepted'". The memory is in the hook the screen mounts. It
  lives as long as the page, which is the same, and the rule then holds for every caller of the hook.
- The plan asks for "the failure kinds the session mock has" in the pending mock. The mock has two more, `offline`
  and `invalid-response`, so the page is tested with the shared table of the four request kinds.

## Not done, and why

Two things need a file that is not in the list of this plan. The rule of the run is to make no change there and to
say so. Both are small, and both should be done before the tests of the whole phase run.

1. **A test outside the list fails now.** `src/features/account/account-pages.test.tsx`, the test "the feature
   exports its six screens and nothing else", fails: the feature exports seven screens since this plan, as the plan
   asks. The fix is in that test file: add `"GoogleSignUpScreen"` to the expected list after `"ForgotPasswordScreen"`,
   name the test for seven screens, and add a page case for `/sign-up/google` with the titles "Sign up with Google"
   and "Crear cuenta con Google".
2. **The header marks "Sign up" as the open page on `/sign-up/google`.** The UI contract and this plan say neither
   link is marked there. The router marks a link as open for every path that starts with the link's path, and the
   link to `/sign-up` in `src/app/account-nav.tsx` has no exact match. The fix is one attribute there,
   `activeOptions={{ exact: true }}` on the link to `/sign-up`, and a row for `/sign-up/google` in the table of
   `src/app/account-nav.test.tsx`. The route test of this plan asserts the two links and their addresses, and not
   the mark.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Four tests of the page expected the wrong thing**

- **Found during:** Task 2, the first GREEN run
- **Issue:** Two tests counted the requests for the pending sign-up from the open of the page. The transport
  repeats a GET the server failed, so one failed ask is three requests. Two tests looked for an English name after
  they had switched the interface to Spanish.
- **Fix:** The two tests count from the press on "Try again", which is what they are about. The two others tick
  the box before the language changes, or press the button by its Spanish name. No assertion was removed.
- **Files modified:** `src/features/account/google-sign-up-screen.test.tsx`
- **Commit:** `121ebab`

**2. [Rule 1 - Bug] Repeated blocks the duplication check found**

- **Found during:** Tasks 1 and 2
- **Issue:** The duplication check found five repeated blocks in the tests of the api module and six in the files
  of the page.
- **Fix:** Shared helpers in the tests (`signUpTwice`, `startReading`, `expectBackToLeaveThePage`, a table for the
  two loading mocks), and another shape for the submit handler and the failed text of the screen. The check finds
  no clone.
- **Commits:** `9f35e10`, `121ebab`

**3. [Rule 1 - Bug] A deprecated call in a new test**

- **Found during:** Task 1
- **Issue:** The lint refuses `fetchQuery`, which the query library has deprecated.
- **Fix:** The test calls `query`, as the api module does.
- **Commit:** `9f35e10`

### Other differences

- The RED commit of Task 1 did not pass the type check: the tests used the mock member `pendingSignUp` before its
  type existed. The type check is part of the GREEN verify and passes from `9f35e10` on.
- Task 3 has one commit of the type `test`: it adds browser tests, their shared step and the document.
- `signIn` of `e2e/account.ts` uses the new `expectAccountPage`; it checks what it checked before.
- The defect register `.planning/WINDOWS.md` is a shared file outside the list of this plan, so the two items of
  "Not done, and why" are recorded here and not there.

## Checks run, on the final tree

| Check | Result |
| ----- | ------ |
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm exec eslint --max-warnings 0 src/api src/features/account src/app e2e` | pass |
| `corepack pnpm exec prettier --check` on the 22 changed files, and on `docs` | pass |
| Task 1: `vitest run --project component` on the three test files of `src/api` | 125 passed (run at `9f35e10`; `src/api` has not changed since) |
| Task 2: `vitest run --project component` on `google-sign-up-screen.test.tsx`, `sign-up-screen.test.tsx`, `form-texts.test.ts`, `google-sign-up-route.test.tsx`, `return-path.test.ts` | 344 passed |
| `corepack pnpm run duplication` after each task | 0 clones |
| `corepack pnpm run check:file-names` | pass |
| Task 3: `playwright test e2e/google-sign-up.spec.ts e2e/google-sign-in.spec.ts --project=chromium --project=webkit` | 24 passed, 0 skipped |
| Neighbours: `mock-worker.test.ts`, `session-query.test.ts` | 31 passed |
| Neighbours: `app.test.tsx`, `account-nav.test.tsx`, `use-form-request.test.tsx`, `account-pages.test.tsx` | 76 passed, 1 failed: the export test of `account-pages.test.tsx`, see "Not done, and why" |
| No generated file changed; no file outside `src/api` imports from `src/api/generated` | pass |
| The ports 5081 and 5174 after the browser run | free: the runner stopped what it started |

The test of the twice-mounted reader was proved to see the fault it guards: with the generated query function,
which takes the abort signal, it fails with two requests; with the query function of the module it passes.

Not run, by the rule of the run: `pnpm check`, the whole component suite, the whole e2e suite, Firefox.

## Issues Encountered

None that stopped the work. The first RED run of Task 2 took eleven minutes, because forty tests each waited for a
part the stub never shows.

## Known limits

- After a sign-up the server accepted whose session request failed, a press still runs the check of the box first.
  A user who took the tick away sees the consent error and has to tick again; nothing is sent twice either way.
- The memory of the acceptance ends with the page. After a reload the server answers that no sign-up is pending,
  the page shows its ended view, and the account exists: the user signs in with Google from the sign-in page.
- A pending answer without an address shows the form with an empty value under "E-mail address". The server always
  sends the address.
- The transport repeats a GET the server failed, so a failed ask for the pending sign-up is three requests before
  the page shows its failed view. That is the rule of the transport for every GET.

## For the owner

Nothing in this plan needs a person. The two items of "Not done, and why" are code changes outside the files of
this plan.

## User Setup Required

None.

## Known Stubs

None. The stub screen of the RED commit was replaced in `121ebab`.

## Notes for later plans

- Fix the two items of "Not done, and why" before the tests of the whole phase run: the export test of
  `account-pages.test.tsx` fails until then.
- Two doc comments outside the list lag: `src/api/mock-worker.ts` says "nine account calls" and does not name the
  pending answer of `applyAccountMock`; `src/features/account/try-again-button.tsx` says the account page and the
  verification page use the button, and the consent page uses it too.
- `docs/README.md` was changed in the paragraphs on the account pages, the account calls, the account mocks, the
  shared browser steps and the spec list. Plan 15 of the same wave may have changed the same paragraphs, so a merge
  may need both texts put together.
- A browser test that needs a Google account calls `signUpWithGoogle(page, address)`: it ends on the account page
  with the browser signed in. The stand-in derives the subject from the address, so the same address is the same
  Google account in a later trip. `expectAccountPage(page, address)` is the shared check of the account page.
- A component test of a page that reads the pending sign-up sets `applyAccountMock({ pendingSignUp: "pending" })`;
  the address is `mockPendingSignUpAddress`, which differs from the address of the signed-in session mock. With no
  mock the route answers none.
- `useGoogleSignUp` rejects with the error of the session request when the server accepted the sign-up and the
  session request failed. A caller shows that error and calls again; the hook then sends no sign-up.
- A component test that counts the requests of a GET must expect the repeats of the transport after a failed
  answer, or count from the press that starts the request it is about.

## Threat Flags

None. The page adds no request beyond the two routes of plan 13, and it renders the address from the server as
text.

## Next Phase Readiness

The sign-up with Google works from the button to the account page. The account page after a Google sign-up is the
work of plan 15; the two small fixes above are open.

## Self-Check: PASSED

- The eight created files and this summary exist.
- The five commits `fb318b6`, `9f35e10`, `792e530`, `121ebab` and `85e9182` are in the history of the branch, and
  `git rev-list --count` from the recorded base gives 5.
- The 22 changed files are the 22 files of the plan's list.
