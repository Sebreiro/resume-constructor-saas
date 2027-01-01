---
phase: 03-google-sign-in
plan: 22
subsystem: ui
tags: [react, vitest, request-errors, trace-id, display-mapper, account-forms]

# Dependency graph
requires:
  - phase: 02-accounts
    provides: RequestDisplayState with the kind problem, toFormProblem, useFormRequest, FormMessage with the trace id line, the account call mocks
  - phase: 03-google-sign-in
    provides: the four new problem codes of plan 02, which have no text on most pages; the texts of plan 05
provides:
  - RequestDisplayState - the kind problem with an optional traceId, set when the server sent one
  - toFormProblem - the failed text with the trace id line for a problem code with no text on the page, a refused request with no field error and a field error of another page
  - A known problem text that never carries a trace id line, pinned by tests
  - The finding that two tests outside this plan's list pin the old rule and are red until they are changed
affects: [03-12, 03-16, 03-18, 03-20]

# Actuals - chars/4 over the realized diff (25,832 characters)
actuals:
  tokens: 6458
  tasks: 2
  commits: 5
plan_head_before: f514e635f0c65049d45b57e5177b4f591d72e22e
plan_head_after: 90febf08066089ef0b9572144d0357c189fe4715

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "One function of the display mapper builds every shared request text and is the one place of the account feature that builds a trace id line"
    - "An optional member of a display state is left out, never set to undefined: the mapper spreads an empty object or the member"

key-files:
  created: []
  modified:
    - src/frontend/user-app/src/api/request-display-state.ts
    - src/frontend/user-app/src/api/request-display-state.test.ts
    - src/frontend/user-app/src/features/account/form-texts.ts
    - src/frontend/user-app/src/features/account/form-texts.test.ts
    - src/frontend/user-app/src/features/account/use-form-request.test.tsx
    - src/frontend/user-app/src/features/account/sign-in-screen.test.tsx

key-decisions:
  - "The test 'a problem kind holds no trace id' is replaced, not kept: it pinned the opposite of the behaviour this plan asks for, so 'every existing case passes unchanged' could not hold for it."
  - "A problem answer without a trace id shows the failed text without the line, as before (the plan's flagged assumption); tests pin it for the three cases."
  - "The sign-in page test uses the code RequestHeaderMissing: it has no text on any page and no later plan gives it one, and the transport treats it like any other refusal."
  - "Two tests outside this plan's file list turn red with the shared mapper and are reported, not changed: the rule of the run is to change only the listed files."

patterns-established:
  - "A test of a refused request that the page has no text for looks for the line 'Trace ID: 00-mock-trace-02' inside the block of the form"
  - "problemOf(code, errors, null) in form-texts.test.ts makes the display state of an answer without a trace id"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The display state of a refused request carries the trace id of the answer, and leaves the member out when the server sent none"
    requirement: ACCT-06
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/request-display-state.test.ts#an HTTP error with a code and a trace id maps to problem with the code, the field errors and that id"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/request-display-state.test.ts#an HTTP error with a code and no trace id maps to problem without the member"
        status: pass
    human_judgment: false
  - id: D2
    description: "toFormProblem gives the failed text with the trace id line for a code with no text on the page, a refused request with no field error and a field error of another page, and no line without a trace id"
    requirement: ACCT-06
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/form-texts.test.ts#on the page $page the code $code shows its text and no trace id line, or the failed text with the line"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/form-texts.test.ts#a field error for a field the page does not have becomes the failed text with the trace id line"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/form-texts.test.ts#a refused request with no field error becomes the failed text with the trace id line"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/form-texts.test.ts#%s shows the failed text without the trace id line when the server sent no trace id"
        status: pass
    human_judgment: false
  - id: D3
    description: "A known problem text never carries a trace id line"
    requirement: ACCT-06
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/form-texts.test.ts#the code %s has a text on the sign-in page: that text shows, with no trace id line"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/use-form-request.test.tsx#a problem the app knows shows its text with no trace id line and no text of the server"
        status: pass
    human_judgment: false
  - id: D4
    description: "A form that goes through useFormRequest, and the sign-in page, show the trace id line under the alert of a refusal the page has no text for"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/use-form-request.test.tsx#a problem code with no text of its own shows the failed text and the trace id line"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/use-form-request.test.tsx#a refused request with $name shows the failed text with the trace id line"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-in-screen.test.tsx#a refusal the page has no text for shows the failed text, and the trace id line under the alert"
        status: pass
    human_judgment: false
  - id: D5
    description: "The screens of Phase 2 gain the line in the same cases: true in the product, but two of their tests outside this plan's list still pin the old rule and are red"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/sign-up-screen.test.tsx#a field error for a field the form does not have shows the failed text in the form message"
        status: fail
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/account/verify-email-screen.test.tsx#a verification the server refuses for the value of accountId shows the failed text and 'Try again'"
        status: fail
    human_judgment: true
    rationale: "Both tests fail on the line 'no Trace ID on the page', which is the old rule this plan changes on purpose. Their files are outside this plan's list, so they were not changed here. The verification view also has one case that still shows no line (a field error named email). Someone has to decide where these are fixed."

# Metrics
duration: 17min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 22: The trace id line under the failed text Summary

**The display state of a refused request now keeps the server's trace id, and the one display mapper of the account
feature puts the trace id line under the `failed` text in every case: a problem code with no text on the page, a
refused request with no field error, and a field error of another page.**

## Performance

- **Duration:** 17 min
- **Started:** 2026-12-31T23:46:04Z
- **Completed:** 2027-01-01T00:02:58Z
- **Tasks:** 2
- **Files modified:** 6
- **Size:** the diff is 25,832 characters (6,458 on the chars/4 scale); the six changed files hold 77,220 characters

## Accomplishments

- `RequestDisplayState`: the kind `problem` has an optional `traceId`. `toRequestDisplayState` sets it when the
  answer has a trace id and leaves the member out otherwise, also for a trace id of `null`.
- `toFormProblem`: every shared request text is built by one function, `requestProblem`, which adds the trace id
  line when the state holds a trace id. `failedProblem(state)` uses it for the three cases of the plan's table.
- A problem code with a text on the page gives that text and never a line; a refused request whose field errors
  all belong to fields of the page gives no problem, as before.
- No screen and no other module changed: every form reaches the mapper through `useFormRequest`.
- The sign-in page has a test of the whole path: a refusal with a code the page has no text for shows the failed
  text in the form's alert and the line `Trace ID: 00-mock-trace-02` under it.

## Task Commits

Each task was built test first, then committed:

1. **Task 1: The display state of a problem carries its trace id**
   - `5ee70b1` (test): the failing test
   - `4ffa5d4` (feat): the optional member and the mapper
2. **Task 2: The failed text shows the trace id line in every case**
   - `3c47734` (test): the failing tests in three files
   - `bf92d00` (feat): the mapper
   - `90febf0` (refactor): the repeated blocks of the new tests removed

**Plan metadata:** the commit that holds this file.

## Test-first record

The reports of the failing runs are kept outside git, so this is the durable record.

| Task | Command (in `src/frontend/user-app`) | Result before the change | Classifier |
|------|--------------------------------------|--------------------------|------------|
| 1 | `vitest run --project component src/api/request-display-state.test.ts --reporter=junit` | exit 1; 16 tests, 1 failed: "an HTTP error with a code and a trace id maps to problem with the code, the field errors and the trace id" | `RED_EVIDENCE_OK`, `target_test_failed` |
| 2 | `vitest run --project component src/features/account/form-texts.test.ts src/features/account/use-form-request.test.tsx src/features/account/sign-in-screen.test.tsx --reporter=junit` | exit 1; 278 tests, 78 failed (72, 5 and 1 by file) | `RED_EVIDENCE_OK` for one target test of each file |

Reading of the failures:

- Task 1: the target failed on its own `toStrictEqual`: the received state had `kind`, `code` and `fieldErrors`
  and no `traceId`. The 15 other tests passed, among them the new case "no trace id, no member".
- Task 2: every one of the 78 failures was a case that expects the line. In `form-texts.test.ts` the result had the
  failed text and no `traceIdLine`; in the hook test and on the sign-in page the alert held the failed text and the
  locator of the line found nothing. The 200 other tests passed, among them every case of a known problem text and
  of an answer without a trace id. No failure came from loading, importing or setting up a test.

After the change: Task 1, 16 of 16 pass; Task 2, 278 of 278 pass.

The first test of Task 1 has a shorter name since the second commit ("... and that id"): the first name was one
character over the line length rule.

## Files Created/Modified

- `src/frontend/user-app/src/api/request-display-state.ts` - the optional `traceId` of the kind `problem`, set by
  the mapper of an HTTP error; the doc comments of the type and of the mapper
- `src/frontend/user-app/src/api/request-display-state.test.ts` - the two new cases; the case that pinned a problem
  without a trace id is gone
- `src/frontend/user-app/src/features/account/form-texts.ts` - `requestProblem`, `failedProblem(state)`, the type
  `ErrorState`; the doc comment of `toFormProblem`
- `src/frontend/user-app/src/features/account/form-texts.test.ts` - the cases of the behaviour list; `problemOf`
  takes the trace id of the answer
- `src/frontend/user-app/src/features/account/use-form-request.test.tsx` - the line in the form message for a code
  with no text and for the three refused requests; no line without a trace id; the line leaves with `clear`
- `src/frontend/user-app/src/features/account/sign-in-screen.test.tsx` - the line under the form's alert

## Decisions Made

- The test "a problem kind holds no trace id" was replaced. The plan says every existing case of that file passes
  unchanged, and the same task asks for the opposite of what this one case pinned. The must-have "the display state
  of a refused request carries the trace id of the answer" wins. The four test names the rule matrix pins (F-14)
  are unchanged.
- A problem answer without a trace id shows the failed text without the line. This is the plan's flagged
  assumption, now pinned by tests in `form-texts.test.ts` and `use-form-request.test.tsx`.
- The sign-in page test refuses the call with `RequestHeaderMissing`. `NotSignedIn` would do more than refuse (the
  session query reads it as a lost session), and three of the four codes of the ways to sign in get a text in plan
  18.
- The two red tests outside the list were not changed (see "Issues Encountered").

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] An existing test case contradicted the task and was replaced**
- **Found during:** Task 1
- **Issue:** `request-display-state.test.ts` held "a problem kind holds no trace id", which expects exactly what
  the task removes. The plan's behaviour list says every existing case passes unchanged.
- **Fix:** The case was replaced by the two new cases. Every other existing case of the file passes unchanged.
- **Files modified:** `src/frontend/user-app/src/api/request-display-state.test.ts`
- **Verification:** 16 of 16 tests pass
- **Committed in:** `5ee70b1`

**2. [Rule 3 - Blocking] The duplication check found two clones in the new tests**
- **Found during:** Task 2 (its verify command is the first that runs the duplication check)
- **Issue:** One clone was in the new test of Task 1, one between two tests of the hook changed in Task 2. The
  check allows none.
- **Fix:** The display state test compares both states in one assertion; the three refused requests of the hook
  test became one table. No case was dropped.
- **Files modified:** `src/frontend/user-app/src/api/request-display-state.test.ts`,
  `src/frontend/user-app/src/features/account/use-form-request.test.tsx`
- **Verification:** the duplication check finds 0 clones; both verify commands pass on the final tree
- **Committed in:** `90febf0`

### Other deviations

**3. One run beyond the plan's verify commands**
- After both tasks, three more test files were run once, because reading them showed assertions of the old rule:
  `sign-up-screen.test.tsx`, `verify-email-screen.test.tsx` and `start-screen.test.tsx`. Result: 100 of 102 pass, 2
  fail. No full suite was run.

---

**Total deviations:** 2 auto-fixed (1 bug, 1 blocking), 1 extra run
**Impact on plan:** No scope creep. Every changed file is in the plan's list.

## Issues Encountered

**Two tests outside this plan's list are red after this plan.** Each pins "no trace id line" for a case in which
the design contract now asks for the line. The product does what the plan asks; the tests still hold the Phase 2
rule. Their files are not in this plan's list, so they were not changed.

| Test | File and line | What it sees now | What it needs |
|------|---------------|------------------|---------------|
| "a field error for a field the form does not have shows the failed text in the form message" | `src/features/account/sign-up-screen.test.tsx:422` | `Trace ID: 00-mock-trace-02` under the failed text | Expect the line instead of `not.toContain("Trace ID")` |
| "a verification the server refuses for the value of accountId shows the failed text and 'Try again'" | `src/features/account/verify-email-screen.test.tsx:464` | `Trace ID: 00-mock-trace-02` under the failed text | Expect the line for the row `accountId`; the row `email` shows no line (see below) |

**One case of the must-have is not met on the verification page, and it needs a screen change.** The page `verify`
lists `email` as its field, for the small form that asks for a new e-mail. The verification request of the same
page has no e-mail field. When the server refuses that request with a field error named `email`, `toFormProblem`
gives no problem (the field belongs to the page), and `verify-email-screen.tsx` shows its own failed text
(`failedProblem`, lines 55 and 136) with no trace id line. So the screen builds a failed text beside the shared
mapper, and the line is missing in a case where "a field error names a field the screen does not have". The plan
says no screen changes, so this was left as it is.

## For the owner

Nothing to do.

## Known Stubs

None.

## Threat Flags

None. The change shows a trace id the server already sent to the person who made the request (T-03-80, accepted).
T-03-81 is mitigated by the tests of Task 2. No package was installed (T-03-SC).

## Notes for later plans

- **Plans 12, 16 and 18 (the new screens):** a problem code with no text on the page now shows the failed text and
  the trace id line. For a refusal of a call mock the line is `Trace ID: 00-mock-trace-02`; the constant
  `refusedProblemTraceId` is not exported from `@/api`, so the tests write the value. A known problem text has no
  line. When plan 18 gives three codes a text, `ownProblemKeys` and the test of `signInMethodCases` in
  `form-texts.test.ts` change with it: those codes then show their text and no line.
- **The start screen** reads the trace id of any kind, so a status request refused with a problem code now shows
  the line under its failed text too. This follows the rule of the design contract; no test covers it, and its
  tests pass.
- **Lagging docs (plan 20):** `src/frontend/user-app/docs/rules.md`, lines 307 to 311, still says that four kinds
  carry the trace id and that `problem` carries none. The row F-14 of the rule matrix describes the kinds in the
  same words. Neither file is in this plan's list.
- **Where the two red tests and the verification page are fixed** is open: the plan of the phase that owns
  `sign-up-screen.test.tsx`, `verify-email-screen.test.tsx` and `verify-email-screen.tsx`, or a fix after this
  wave.

## Verification run

| Check | Result |
|-------|--------|
| `pnpm run typecheck` | pass |
| `eslint --max-warnings 0 src/api/request-display-state.ts src/api/request-display-state.test.ts` | pass |
| `vitest run --project component src/api/request-display-state.test.ts` | 16 of 16 pass |
| `eslint --max-warnings 0 src/features/account` | pass |
| `vitest run --project component` on `form-texts.test.ts`, `use-form-request.test.tsx`, `sign-in-screen.test.tsx` | 278 of 278 pass |
| `pnpm run duplication` | 0 clones |
| Acceptance: only `form-texts.ts` builds a trace id line in `src/features/account` | pass: the one place is `requestProblem`; `use-form-request.ts` only reads the text of the line it is given |
| Extra: `sign-up-screen.test.tsx`, `verify-email-screen.test.tsx`, `start-screen.test.tsx` | 100 of 102 pass, 2 fail (see "Issues Encountered") |

## Next Phase Readiness

- The mapper is ready for the screens of plans 12, 16 and 18.
- Open: the two red tests and the one case of the verification page named above.

## Self-Check: PASSED

- The six changed files exist, and all are in the plan's list.
- The five commits `5ee70b1`, `4ffa5d4`, `3c47734`, `bf92d00` and `90febf0` are ancestors of HEAD.
- The commit count is measured from the recorded base: 5.

---
*Phase: 03-google-sign-in*
*Completed: 2027-01-01*
