---
phase: 02-accounts
plan: 26
subsystem: api
tags: [tanstack-query, session, mutations, msw, mocks, vitest, orval]

requires:
  - phase: 02-accounts
    provides: "Plan 14: ApiHttpError with code and fieldErrors, and the header on every request of the transport"
  - phase: 02-accounts
    provides: "Plan 25: the contract and the generated client with all nine account operations; a reset answer that deletes the session cookie of this browser"
provides:
  - "sessionQueryOptions(): the app's one query for GET session, asked once, never on window focus or reconnect, never stale by time"
  - "markSessionStale(queryClient) and isSessionLostError(error)"
  - "Eight hooks: useSignUp, useVerifyEmail, useResendVerification, useSignIn, useSignOut, useForgotPassword, useResetPassword, useSetLanguage"
  - "Types of the api module: SessionResponseDto, SessionState and the seven request types of the calls"
  - "For component tests only: applyAccountMock, sentAccountRequests and the types AccountMock, AccountCallAnswer, AccountSessionMock, AccountOperationName, SentAccountRequest"
  - "A mock worker that starts with the session signed out and every account call answering success"
affects: [02-27, 02-28, 02-29, 02-30, 02-31, 02-32]

actuals:
  tokens: 15878
  tasks: 2
  commits: 5
plan_head_before: 1a67696b2b4c6d36b103c7fa7d4ffcd3bde7b13e
plan_head_after: 5d3f4d9430684b2a831de808171418f63d1c4954

tech-stack:
  added: []
  patterns:
    - "A call hook is useMutation over the generated mutation options plus { retry: false, gcTime: 0 }; a session effect is its onSuccess"
    - "Asking the session again: end a running session request, mark the answer stale, then queryClient.query(sessionQueryOptions())"
    - "An account mock is data ({ session, calls }); one function turns it into MSW handlers on the generated handlers' paths"
    - "A RED commit holds signature stubs of a new module, so the tests load and fail on their assertions"

key-files:
  created:
    - src/frontend/user-app/src/api/session-query.ts
    - src/frontend/user-app/src/api/session-query.test.ts
    - src/frontend/user-app/src/api/account-calls.ts
    - src/frontend/user-app/src/api/account-calls.test.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.ts
    - src/frontend/user-app/src/api/account-mock-scenarios.test.ts
  modified:
    - src/frontend/user-app/src/api/mock-worker.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "A sign-in whose session request fails still reports success: the server did sign the user in; the session query holds the error and stays stale, so the next reader asks again"
  - "A session request that still runs is ended before the session is asked again or set to signed out, so an older answer cannot overwrite the new state"
  - "isSessionLostError accepts the code NotSignedIn at any status, and a 401 with no code the app knows"
  - "sentAccountRequests lists the eight calls only; the session request is not a call and is not in the list"
  - "The variables of a call are the generated shape { data }; the sign-out takes none"
  - "The new exports of index.ts come from session-query.ts and account-calls.ts, which re-export the generated types; index.ts names no new generated path"
  - "A problem a call mock answers for a code carries the trace id 00-mock-trace-02; the failed answer carries 00-mock-trace-01 and no code"

patterns-established:
  - "Session effects live in the api module's hooks; a screen never touches the session cache after a call"
  - "A test that needs one failed session request answers it with a body outside the contract: the transport repeats a GET after a 500"

requirements-completed: [ACCT-01, ACCT-02, ACCT-03, ACCT-04, ACCT-05]

coverage:
  - id: D1
    description: "The session query asks GET session, gives the validated answer, is asked once and stays fresh until it is marked stale; markSessionStale keeps the last answer while the new request runs"
    requirement: "ACCT-03"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/session-query.test.ts (19 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "isSessionLostError is true for a 401 without a known code and for NotSignedIn, and false for every other error"
    requirement: "ACCT-03"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/session-query.test.ts#isSessionLostError for %s is %s (11 rows)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Eight account calls as hooks: each is sent once, rejects with the api module's error with its code and field errors, and sign-up, verify, resend, forgot and language leave the session alone"
    requirement: "ACCT-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/account-calls.test.ts (23 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Sign-in asks the session again before it reports success; sign-out sets the session to signed out with no request; reset asks the session again and sets signed out when that request fails"
    requirement: "ACCT-04"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/account-calls.test.ts#sign-in asks the session again before it reports success"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/account-calls.test.ts#sign-out sets the session to signed out and sends no session request"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/account-calls.test.ts#reset %s (2 rows)"
        status: pass
    human_judgment: false
  - id: D5
    description: "A settled call leaves nothing of its request in the mutation cache or the query cache once no screen reads it"
    requirement: "ACCT-03"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/account-calls.test.ts#a settled call leaves nothing of its request in a cache once no screen reads it"
        status: pass
    human_judgment: false
  - id: D6
    description: "The account mocks: four session states, every call answer (ok, loading, failed, offline, invalid-response, a problem code with an optional retry time, field errors), the sent bodies read back, and a signed-out default with every call answering success"
    requirement: "ACCT-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/account-mock-scenarios.test.ts (30 tests)"
        status: pass
      - kind: unit
        ref: "corepack pnpm exec vitest run --project component src/app src/features/start (57 tests, unchanged)"
        status: pass
    human_judgment: false
  - id: D7
    description: "No mock code reaches the production bundle"
    verification:
      - kind: other
        ref: "corepack pnpm run build && corepack pnpm run check:dist"
        status: pass
    human_judgment: false

duration: 35min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 26: The app's API module for the account operations and the mocks Summary

**The api module now has the one session query (asked once, re-asked only when marked stale or after a call that
changes it), eight account call hooks that keep the cached session right after sign-in, sign-out and reset, and
account mocks that let a component test set the session and the answer of every call and read what the app sent.**

## Performance

- **Duration:** 35 min
- **Started:** 2026-12-31T13:05:12Z
- **Completed:** 2026-12-31T13:40:00Z
- **Tasks:** 2
- **Files modified:** 9 (6 created, 3 changed)

## Accomplishments

- `sessionQueryOptions()` is the generated options and key of `getSession` with both refetch settings off and a
  stale time without end. `markSessionStale(queryClient)` invalidates that one query, so the last answer stays
  while the new request runs. `isSessionLostError(error)` tells a lost session from every other error.
- `account-calls.ts` holds eight hooks over the generated mutation options. None retries and none keeps its
  request in a cache after it settled. Sign-in and reset ask the session again and wait for it; sign-out sets the
  cached answer to signed out; the other five do nothing to the session.
- `account-mock-scenarios.ts` turns `{ session, calls }` into MSW handlers built on the generated handlers. The
  status of a problem code comes from one table. A handler writes down the operation and the JSON body before it
  answers.
- The mock worker starts with the status scenario `ready`, the session signed out and every account call
  answering 204. `resetMockScenarios` also drops the account mocks, empties the list of sent calls and answers
  held account requests; `stopMockWorker` answers them too.
- `index.ts` exports the session functions, the eight hooks, the request and session types, and for component
  tests `applyAccountMock`, `sentAccountRequests` and the mock's types.
- The app's document names the session query, the account calls and the account mocks in one sentence each.

## Task Commits

1. **Task 1: The session query and the eight account calls**
   - `3ea5028` test: failing tests of both files, with signature stubs of the two new modules
   - `3a448ad` test: the session failure of the tests is an answer outside the contract; two reset tests are one table
   - `c4489de` feat: `session-query.ts`, `account-calls.ts`, the exports of `index.ts`
2. **Task 2: The account mocks for component tests**
   - `60275d8` test: failing tests of the mocks, with the types, the fixed bodies and signature stubs
   - `5d3f4d9` feat: the handlers, the mock worker, the exports, the app's document

## Test-first record

**Task 1, RED.** Command: `pnpm exec vitest run --project component src/api/session-query.test.ts
src/api/account-calls.test.ts --reporter=tap-flat`, exit 1, 42 tests, 33 failed. The failures are assertions or the
stubs' own "not built yet" rejections. Nine passed: the eight `false` rows of the `isSessionLostError` table, which
a stub that always answers `false` shares, and the type test. The target "isSessionLostError for the code
NotSignedIn is true" was run alone; that unchanged report gave `RED_EVIDENCE_OK` (`target_test_failed`). Semantic
assessment: the target ran and failed on the planned assertion (`expected false to be true`), with no load or
fixture fault.

**Task 1, GREEN.** 19 tests of `session-query.test.ts` and 23 of `account-calls.test.ts` pass, with the five
tests of the status query unchanged.

**Task 2, RED.** Command: `pnpm exec vitest run --project component src/api/account-mock-scenarios.test.ts
--reporter=tap-flat`, exit 1, 30 tests, 30 failed, each on an assertion (without handlers the worker answers no
account request as the mocks must). The target "the loading session mock holds the request until the reset" was
run alone and gave `RED_EVIDENCE_OK` (`target_test_failed`). Semantic assessment: the target ran and failed on the
planned assertion (`expected false to be true`: the request was answered at once).

**Task 2, GREEN.** The 30 tests pass, with all 136 tests of `src/api`.

**REFACTOR.** No commit: nothing was left to clean up.

## Checks run

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm exec eslint --max-warnings 0 src/api` | pass |
| `corepack pnpm exec vitest run --project component src/api/session-query.test.ts src/api/account-calls.test.ts src/api/service-status-query.test.ts` | pass, 47 tests |
| `corepack pnpm exec vitest run --project component src/api` | pass, 10 files, 136 tests |
| `corepack pnpm exec vitest run --project component src/app src/features/start` | pass, 4 files, 57 tests, no test changed |
| `corepack pnpm run duplication` | pass, 0 clones |
| `corepack pnpm exec prettier --check docs/README.md` (and `src/api`) | pass |
| `corepack pnpm run build` | pass |
| `corepack pnpm run check:dist` | pass: `dist/` holds no mock code |
| `pnpm run check:file-names`, `check:suppressions`, `check:no-backend-calls`, `check:matrix` (not named by the plan) | pass |

The component tests ran one command at a time. `pnpm check`, `pnpm check:full`, the whole component project, the
e2e tests and the backend tests were not run: the run's rules leave them to the end of the phase. No generator was
run, because no generated file and no contract file changed.

## Files Created/Modified

- `src/frontend/user-app/src/api/session-query.ts` - the session query options, `markSessionStale`,
  `isSessionLostError`, and the re-exported `SessionResponseDto` and `SessionState`
- `src/frontend/user-app/src/api/session-query.test.ts` - 19 tests
- `src/frontend/user-app/src/api/account-calls.ts` - the eight hooks, the two session helpers, the seven request
  types
- `src/frontend/user-app/src/api/account-calls.test.ts` - 23 tests over a stand-in for `fetch`
- `src/frontend/user-app/src/api/account-mock-scenarios.ts` - the mock types, the fixed bodies, the table of
  statuses, the handlers, the list of sent calls and the held requests
- `src/frontend/user-app/src/api/account-mock-scenarios.test.ts` - 30 tests against the running mock worker
- `src/frontend/user-app/src/api/mock-worker.ts` - the account defaults at the start, `applyAccountMock`,
  `sentAccountRequests`, the wider reset and stop
- `src/frontend/user-app/src/api/index.ts` - the new exports
- `src/frontend/user-app/docs/README.md` - three sentences in the part on `src/api`

`src/frontend/user-app/src/api/generated-mocks.test.ts` is in the plan's list and was not changed: it already
holds the account module and the entry `getGetSessionResponseMock: SessionResponseDto`.

## Decisions Made

- **A sign-in whose session request fails reports success.** The plan fixes the failed case only for the reset.
  For sign-in the safest default is to keep the truth of the server: the user is signed in. The session query
  then holds the error of its request and stays marked stale, so the next reader asks again. Throwing instead
  would show "sign-in failed" for a sign-in that worked.
- **A running session request is ended first.** Before the session is asked again, and before it is set to
  signed out, a session request that still runs is cancelled. Its answer may be older than the call. A test proves
  that a late signed-in answer does not undo a sign-out.
- **`isSessionLostError` reads the code `NotSignedIn` at any status.** The plan's table says "an `ApiHttpError`
  with the status 401 and no problem code the app knows, or the code `NotSignedIn`". The server sends that code
  only with 401, so both readings answer the same for every real answer.
- **`sentAccountRequests` lists the eight calls only.** The plan says "every account request" and also "the bodies
  the app sent". A session request has no body, and a screen that sits under a guard or a header would add
  entries no form test expects. A test that counts session requests spies on `fetch`, as
  `session-query.test.ts` does.
- **A plain problem code has no `Retry-After`.** `{ code, retryAfterSeconds }` adds the header; the bare code
  does not, so a test chooses.
- **The exported type names are the generated ones** (`SessionResponseDto`, `SessionState`, `SignInRequestDto` and
  so on). `SessionState` is a Zod enum schema with a type of the same name, as `ProblemCode` is.
- **Five mock types are exported, not one.** The plan names "the mock's type". A test table that holds a call
  answer or an operation name needs `AccountCallAnswer` and `AccountOperationName`, so they are exported too.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The RED commits hold signature stubs of the new modules**
- **Found during:** Task 1 and Task 2, before the first run
- **Issue:** A test of a module that does not exist fails to load. A load failure is no valid failing test.
- **Fix:** `3ea5028` holds `session-query.ts` and `account-calls.ts` as stubs that reject or answer `false`;
  `60275d8` holds the types and the fixed bodies of `account-mock-scenarios.ts`, a handler function that builds
  nothing, and two stubs in `mock-worker.ts`. The tests load and fail on their assertions. Plan 09 did the same.
- **Files modified:** the four source files named above
- **Verification:** both evidence records gave `RED_EVIDENCE_OK`; the stubs are gone in `c4489de` and `5d3f4d9`
- **Committed in:** `3ea5028`, `60275d8`

**2. [Rule 1 - Bug] Two tests expected one session request after a 500**
- **Found during:** Task 1, at GREEN
- **Issue:** The tests failed the session request with a 500 and expected one `GET`. The transport repeats a `GET`
  after a 500 (three attempts), so three were sent. The fault was in the tests, not in the calls.
- **Fix:** The failed session request of the tests is a 200 with a state outside the contract, which the
  transport does not repeat.
- **Files modified:** `src/frontend/user-app/src/api/account-calls.test.ts`
- **Verification:** the 23 tests pass
- **Committed in:** `3a448ad`

**3. [Rule 1 - Bug] The new test file held two copies**
- **Found during:** Task 1, by `pnpm run duplication`
- **Issue:** The import list of the eight hooks was token-equal to the export list of `index.ts` (10 lines), and
  the two reset tests were token-equal but for one answer (10 lines). The threshold is zero.
- **Fix:** The test reads the hooks through one namespace import, and the two reset tests are one table whose
  first row also proves that the answer came from the server. No check was changed.
- **Files modified:** `src/frontend/user-app/src/api/account-calls.test.ts`
- **Verification:** `pnpm run duplication` reports 0 clones
- **Committed in:** `3a448ad`

**4. [Rule 3 - Blocking] `fetchQuery` is deprecated in the installed query library**
- **Found during:** Task 1, by the lint rule against deprecated members
- **Issue:** The first tests and the plan's wording used `fetchQuery`; the lint run refuses it.
- **Fix:** Tests and `account-calls.ts` use `queryClient.query(options)`, the library's replacement with the same
  behaviour.
- **Files modified:** the two test files and `account-calls.ts`
- **Verification:** the lint run passes
- **Committed in:** `3ea5028`, `c4489de`

---

**Total deviations:** 4 auto-fixed (2 Rule 1, both in this plan's own new test file; 2 Rule 3)
**Impact on plan:** None on scope. No check, rule or test of another plan was changed.

## Issues Encountered

- **One acceptance criterion holds for production files only.** "`account-calls.ts` and `session-query.ts` are
  the only hand-written files that import `./generated/endpoints/account/`" is true of the production files. The
  test `http-client.test.ts` (plan 09, not in this plan's list) imports the generated `signUp` for its test of a
  call with an empty answer. It was left as it is. The new tests of this plan import no generated endpoint.
- The plan asks for one commit per task. Each task has a failing-tests commit before its implementation commit, as
  the test-first flow requires; task 1 has one more tests-only commit for deviations 2 and 3.
- A comment of `session-query.test.ts` (a file of task 1) was corrected in the commit of task 2: it said the mock
  worker has no session answer, which task 2 changed.

## Known Stubs

None. The stubs of the two RED commits are replaced in `c4489de` and `5d3f4d9`; a scan of the plan's files finds
no placeholder text.

## For the owner

Nothing in this plan needs a person.

## Notes for later plans

- **Calls.** `const signIn = useSignIn(); await signIn.mutateAsync({ data: { email, password } });` The variables
  are always `{ data }` with the generated request type; `useSignOut().mutateAsync()` takes none. The error is
  `signIn.error`, for `toRequestDisplayState`. When `mutateAsync` of sign-in or reset resolves, the session cache
  already holds the new answer.
- **Session.** `useQuery(sessionQueryOptions())`; the data is `SessionResponseDto` (`state`, and for a signed-in
  user `email` and `language`; a signed-out answer holds the state alone, so read `email` as possibly missing).
- **The 401 rule (plan 31).** `markSessionStale` asks again only while a screen reads the session. Do not call it
  for an error of the session query itself: a session route that answered 401 would be asked again without end.
  The server never does that today (it answers 200 with `SignedOut`), but the cache callback should skip the
  session query's own key.
- **A failed session takes about a second.** The transport repeats a `GET` twice after a 500, so the `failed`
  session mock makes the query fail only after three requests, as the status scenario `failed` does.
- **`gcTime: 0`.** A settled call is dropped from the mutation cache once no screen reads it. While the form is on
  the page, `mutation.variables` still holds the last request; a form that must forget it calls
  `mutation.reset()`.
- **Mocks.** `await applyAccountMock({ session: "signed-in", calls: { signIn: "InvalidCredentials" } })`. Call
  answers: `ok`, `loading`, `failed`, `offline`, `invalid-response`, a problem code, `{ code, retryAfterSeconds }`,
  or a list of `{ field, code, limit? }`. A later mock replaces what it names and keeps the rest. The setup file's
  reset drops every mock.
- **Fixed values of the mocks.** Signed in: `ada@example.test`, language `en`. The failed answer: status 500,
  trace id `00-mock-trace-01`, no code. A problem with a code or field errors: trace id `00-mock-trace-02`, which
  a screen must not show. These constants are not exported from `index.ts`; a screen test writes the literal, as
  the start screen's test does for `00-mock-trace-00`.
- **`sentAccountRequests()`** returns `{ operation, body }` for the eight calls in the order they arrived, the
  sign-out with `body: undefined`. A held call is in the list while it is still open. The session request is not
  in the list.
- **Not available:** the api module's error does not carry the `Retry-After` value, so a screen cannot show a
  wait time. The UI contract's text "Wait a few minutes" needs none.
- **No change was needed** in `mock-scenarios.ts`: the account mocks keep their own held requests.
- The deviations were not added to `.planning/WINDOWS.md`: the plan leaves no stub, no skipped test and no verify
  command that did not run, and that file is shared and owned by the caller in this run.

## Threat Flags

None. The plan adds no route, no storage and no new trust boundary. T-02-88 (nothing of a request in a cache),
T-02-89 (`isSessionLostError` and `markSessionStale`) and T-02-90 (mocks by dynamic import only, `check:dist`) are
each covered by a test or a check above; no package was installed (T-02-SC).

## Next Phase Readiness

Ready for plans 27 to 32: the screens and the shell can ask who is signed in, make every account call and test
every state through `@/api`. No blocker.

## Self-Check: PASSED

- The six created files and the three changed files exist.
- The five commits `3ea5028`, `3a448ad`, `c4489de`, `60275d8` and `5d3f4d9` are ancestors of HEAD.
- Every acceptance criterion and every verify command of both tasks was run again on the final tree and passed,
  with the one note under "Issues Encountered".

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
