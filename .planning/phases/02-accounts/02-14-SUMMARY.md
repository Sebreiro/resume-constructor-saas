---
phase: 02-accounts
plan: 14
subsystem: ui
tags: [problem-details, error-codes, display-state, ky, request-header, rule-matrix, vitest]

requires:
  - phase: 02-accounts
    provides: "Plan 09: the generated ProblemCode and FieldErrorCode, the problem schema with code and errors, the fallback of readProblem that drops a code the app does not know, and repository-wide record 0004"
provides:
  - "ApiHttpError.code (a value of the generated ProblemCode, or undefined) and ApiHttpError.fieldErrors (a read-only list, empty when the problem has none)"
  - "The type ApiFieldError: field, code (a value of the generated FieldErrorCode) and the optional limit, left out when the server sent none"
  - "The fifth kind of RequestDisplayState: { kind: 'problem', code, fieldErrors }, with no trace id and no text"
  - "Exports of the api module: ProblemCode, FieldErrorCode (each the generated schema and its type) and ApiFieldError"
  - "The header X-RC-Request: 1 on every request of the one transport, a GET included"
  - "Rule F-14 and matrix row F-14 with the new mapper output, the link to record 0004 and two new proofs"
affects: [02-16, 02-17, 02-18, 02-21, 02-22, 02-26, 02-31]

actuals:
  tokens: 14559
  tasks: 2
  commits: 6
plan_head_before: 4207e9f185390028566fb0112b5f675a34b92ea1
plan_head_after: fa006773b211e5faaab79e752dea727332fb0d44

tech-stack:
  added: []
  patterns:
    - "A screen tells problems apart by state.kind === 'problem' and state.code; it maps a code to its own translated text"
    - "A map Record<ProblemCode, translation key> fails the type check when a code has no text"
    - "A default header of the app goes into the one ky.create call of transport.ts, never into a call"

key-files:
  created:
    - src/frontend/user-app/src/api/errors.test.ts
    - src/frontend/user-app/src/api/transport.test.ts
  modified:
    - src/frontend/user-app/src/api/errors.ts
    - src/frontend/user-app/src/api/request-display-state.ts
    - src/frontend/user-app/src/api/request-display-state.test.ts
    - src/frontend/user-app/src/api/transport.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/features/start/start-screen.tsx
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "The codes of ApiHttpError and of the kind problem are typed by the generated ProblemCode and FieldErrorCode, never by a hand-written union"
  - "The kind problem holds no trace id: the UI contract shows none under the text of a known problem"
  - "The api module exports the generated ProblemCode and FieldErrorCode as they are: Zod enum schemas with a type of the same name, not const objects"
  - "The two header constants of transport.ts are not exported: no other module needs them, and the tests pin the literal name and value the backend checks"

patterns-established:
  - "Display state of a refused request: kind problem with codes only; every other failure keeps its kind and its trace id"
  - "A transport test stubs fetch and reads the body of the request when it arrives, as the network does"

requirements-completed: [ACCT-01, ACCT-03, ACCT-04, ACCT-05]

coverage:
  - id: D1
    description: "ApiHttpError carries the problem code and the field errors of its problem, with the limit when the server sent one"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/errors.test.ts#an HTTP error takes the code of its problem"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/errors.test.ts#an HTTP error takes the field errors of its problem, with the limit when the server sent one"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/errors.test.ts#an HTTP error without a problem has no code and no field errors"
        status: pass
    human_judgment: false
  - id: D2
    description: "The one display mapper returns the kind problem with the code and the field errors, with no trace id and no text of the server; an error without a code still maps to failed with its trace id"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/request-display-state.test.ts#an HTTP error with a known code maps to problem with the code and the field errors"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/request-display-state.test.ts#a problem kind holds no trace id"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/request-display-state.test.ts#an HTTP error without a code maps to failed with its trace id"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/request-display-state.test.ts#the mapper output never holds the title or the detail of a problem"
        status: pass
    human_judgment: false
  - id: D3
    description: "The start screen shows the kind problem as its failed text; its tests pass unchanged"
    verification:
      - kind: unit
        ref: "corepack pnpm exec vitest run --project component src/features/start (35 tests of the start screen and its hook)"
        status: pass
      - kind: other
        ref: "corepack pnpm run typecheck (the text map is a Record over every kind, so a kind without a text does not compile)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every request of the transport carries X-RC-Request: 1, a POST keeps its JSON content type and body, and a request keeps same-origin credentials"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/transport.test.ts#a GET through the transport carries the request header"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/transport.test.ts#a POST through the transport carries the request header and its JSON content type"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/transport.test.ts#a request keeps same-origin credentials"
        status: pass
    human_judgment: false
  - id: D5
    description: "Rule F-14 and its matrix row state the new mapper output, link record 0004 and name two new proofs that the matrix check finds"
    verification:
      - kind: other
        ref: "corepack pnpm run check:matrix"
        status: pass
      - kind: other
        ref: "corepack pnpm exec prettier --check docs"
        status: pass
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class \"*MarkdownLinkTests\" (2 tests)"
        status: pass
    human_judgment: false

duration: 12min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 14: Rule F-14 carries the problem code and the field errors Summary

**The typed HTTP error and the one display mapper now carry the server's problem code and field errors as codes (a fifth kind, `problem`, with no trace id and no text), and the one transport sends `X-RC-Request: 1` on every request.**

## Performance

- **Duration:** 12 min
- **Started:** 2026-12-31T02:41:13Z
- **Completed:** 2026-12-31T02:53:00Z
- **Tasks:** 2
- **Files modified:** 10 (2 created, 8 changed)

## Accomplishments

- `ApiHttpError` has `code` and `fieldErrors`, filled in the constructor from the parsed problem; the constructor's
  parameters did not change. `ApiFieldError` leaves `limit` out when the server sent none or `null`.
- `toRequestDisplayState` returns `{ kind: "problem", code, fieldErrors }` for an HTTP error whose `code` is
  defined. Every other branch is as before: an error without a code, which a code the app does not know is too, maps
  to `failed` with its trace id.
- The api module exports `ProblemCode`, `FieldErrorCode` and `ApiFieldError`, so a feature never imports the
  generated client.
- The start screen maps the kind `problem` to the text of `failed`.
- `transport.ts` holds two constants for the header and sets it as a default header of the one `ky.create` call.
  The retry rule (GET only), the time-outs and the credentials are unchanged.
- Rule F-14 names the five kinds, says what `problem` carries, and links the repository-wide record 0004. Matrix row
  F-14 states the new output in its mechanism and scope cells and names two new proofs.

## Task Commits

1. **Task 1: Rule F-14 changes: the error and the mapper carry the problem code and the field errors**
   - `b677f7e` test: failing tests for the problem code and the field errors
   - `29534df` feat: the error, the mapper, the exports, the start screen, the rule text and the matrix row
2. **Task 2: The transport sends the request header on every request**
   - `b6078c3` test: failing tests for the request header
   - `eb74ec0` test: the fetch stand-in reads the body when the request arrives
   - `4f7461e` feat: the header as a default header of the one `ky` instance
   - `fa00677` refactor: the clean-up of the transport tests moved above their helper

## Test-first record

**Task 1, RED.** Command: `corepack pnpm exec vitest run --project component src/api/errors.test.ts
src/api/request-display-state.test.ts --reporter=tap-flat`, exit 1, 18 tests, 6 failed, each on its planned
assertion (`error.code` and `error.fieldErrors` were `undefined`; the mapper returned `failed` where `problem` was
expected). The seventh planned test, "an HTTP error without a code maps to failed with its trace id", passed: it
pins behaviour that is kept, as the plan says. The report of that run holds multi-line values that the evidence
classifier's reader refuses (`invalid_record`), so the target "an HTTP error takes the code of its problem" was run
again alone; that unchanged report gave `RED_EVIDENCE_OK` (`target_test_failed`). Semantic assessment: the target
ran and failed on the planned assertion, with no load or fixture fault.

**Task 1, GREEN.** The seven tests pass, with every earlier test of both files and of the start screen unchanged.

**Task 2, RED.** Command: `corepack pnpm exec vitest run --project component src/api/transport.test.ts
--reporter=tap-flat`, exit 1, 3 tests, 2 failed on the planned assertion (the header was `null`, expected `1`).
"a request keeps same-origin credentials" passed: it pins behaviour the transport has and must keep. The classifier
gave `RED_EVIDENCE_OK`. Semantic assessment: the target "a GET through the transport carries the request header"
ran and failed on the planned assertion.

**Task 2, GREEN.** The three tests pass, with all 64 tests of `src/api`.

**REFACTOR.** One commit, tests only (see deviation 2).

## Checks run

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm exec eslint --max-warnings 0 src/api src/features/start` | pass |
| `corepack pnpm exec vitest run --project component src/api src/features/start` | pass, 8 files, 99 tests |
| `corepack pnpm run check:matrix` | pass |
| `corepack pnpm exec prettier --check docs` (and `src/api`) | pass |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*MarkdownLinkTests"` | pass, 2 tests |
| `corepack pnpm run duplication` (not named by the plan, see deviation 2) | pass, 0 clones |

The whole backend test suite, `pnpm check`, `pnpm check:full` and the e2e tests were not run: the run's rules leave
them to the end of the phase.

## Files Created/Modified

- `src/frontend/user-app/src/api/errors.ts` - `ApiFieldError`; `code` and `fieldErrors` of `ApiHttpError`
- `src/frontend/user-app/src/api/errors.test.ts` - three tests of the new members
- `src/frontend/user-app/src/api/request-display-state.ts` - the kind `problem`; the TSDoc of the type and the mapper
- `src/frontend/user-app/src/api/request-display-state.test.ts` - four new tests; the earlier tests are unchanged
- `src/frontend/user-app/src/api/index.ts` - exports `ApiFieldError`, `ProblemCode`, `FieldErrorCode`
- `src/frontend/user-app/src/api/transport.ts` - the header constants and the default header
- `src/frontend/user-app/src/api/transport.test.ts` - three tests over a stubbed `fetch`
- `src/frontend/user-app/src/features/start/start-screen.tsx` - `problem` in the text map, and one TSDoc sentence
- `src/frontend/user-app/docs/rules.md` - the text of rule F-14, with the link to record 0004
- `src/frontend/user-app/docs/rule-matrix.md` - row F-14: mechanism cell, scope cell, two new proofs

## Decisions Made

- **The exported codes are Zod enum schemas.** The plan calls the generated `ProblemCode` and `FieldErrorCode`
  "const objects". What plan 09 generated is a Zod enum schema and a type of the same name for each. The api module
  exports them as they are. A feature reads a value as `ProblemCode.enum.RateLimited` or writes the string, which
  the type checks; `Record<ProblemCode, …>` works as the research describes.
- **The matrix row changed in two cells.** The plan names the scope cell; the sentence that describes the mapper's
  output is in the mechanism cell. Both now state the new output, so the row does not contradict itself.
- **The header constants stay private to `transport.ts`.** The tests pin the literal `X-RC-Request` and `1`, the
  values the backend's `ApiHeaders.Request` check expects, so a renamed constant cannot make a wrong header pass.
- **The rule text is three paragraphs.** The errors, the mapper and the decision link each got one, to keep the
  added sentences readable.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A test read the body of a sent request too late**
- **Found during:** Task 2, at GREEN
- **Issue:** The first version of the POST test read the body of the request after the call had ended. The header
  assertions passed, and the body read failed with "body stream already read": the transport releases the body of a
  finished request. The fault was in the test, not in the transport.
- **Fix:** The fetch stand-in reads the body when the request arrives, as the network does, and the test asserts on
  that text.
- **Files modified:** `src/frontend/user-app/src/api/transport.test.ts`
- **Verification:** the three transport tests and all 64 tests of `src/api` pass
- **Committed in:** `eb74ec0`

**2. [Rule 1 - Bug] The new test file repeated eight lines of another test file**
- **Found during:** after Task 2, by `pnpm run duplication`, a check the plan does not name and `pnpm check` runs
- **Issue:** The end of the helper followed by the `afterEach` clean-up in `transport.test.ts` was token-equal to
  lines 187-194 of `http-client.test.ts` (8 lines, 20 tokens; the threshold is zero).
- **Fix:** The clean-up moved above the helper. No check was changed.
- **Files modified:** `src/frontend/user-app/src/api/transport.test.ts`
- **Verification:** `pnpm run duplication` reports 0 clones; the tests pass
- **Committed in:** `fa00677`. The commit `4f7461e` before it holds the clone; the tree at the end of the plan does
  not.

---

**Total deviations:** 2 auto-fixed (both Rule 1, both in the plan's own new test file)
**Impact on plan:** None on the product code. No file outside the plan's list was changed.

## Issues Encountered

- The evidence classifier refuses a Vitest TAP report in which a failed assertion prints a multi-line value. The
  run of task 1's two files was therefore kept beside a second run of one target test; nothing in a report was
  edited.
- The plan asks for one commit per task. Each task has a failing-tests commit before its implementation commit,
  as the test-first flow requires; task 2 has two more commits for the two deviations above.

## Known Stubs

None.

## For the owner

Nothing in this plan needs a person.

## Notes for later plans

- A form reads a request error as `const state = toRequestDisplayState(mutation.error)`. `state.kind === "problem"`
  gives `state.code` and `state.fieldErrors`; each field error has `field` (the JSON name of the request member),
  `code` and, for `TooShort` and `TooLong`, `limit`. A `problem` has no `traceId`; the four other failure kinds keep
  theirs.
- Import `ProblemCode`, `FieldErrorCode`, `ApiFieldError` and `RequestDisplayState` from `@/api`.
- A screen whose text map is `Record<kind, text>` over every kind of `RequestDisplayState` must add `problem`, or it
  does not compile; the start screen is the example.
- The TSDoc of `StartScreen` still says "the shared mapper's four kinds". That stays true for what the screen
  shows, and the plan allowed no other change there.
- Record 0004's section "Request protection" is still to be written by the plan that builds the backend's header
  check. The app side it describes is done: the header name is `X-RC-Request`, the value `1`.
- The header is a custom header on same-origin calls, so it adds no preflight request. A browser test that calls
  the backend outside the app's transport has to set the header itself.
- The deviations were not added to `.planning/WINDOWS.md`: that file is shared, and the caller owns shared files in
  this run.

## Next Phase Readiness

Ready for the plans that build the forms (the sign-up, sign-in and reset screens): they can show a text per problem
code and per field code through the one mapper, and every request they send passes the header check. No blocker.

## Self-Check: PASSED

- The ten files of the plan exist.
- The six commits `b677f7e`, `29534df`, `b6078c3`, `eb74ec0`, `4f7461e` and `fa00677` are ancestors of HEAD.
- Every acceptance criterion was run again at the end of the plan and passed.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
