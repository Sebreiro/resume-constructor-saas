---
phase: 04-library-core
plan: 02
subsystem: ui
tags: [react, typescript, forms, i18n, vitest]
status: complete

# Dependency graph
requires:
  - phase: 02-accounts
    provides: "the request hook, the error lines and the texts of the account forms, and the helpers of the screen tests"
  - phase: 03-google-sign-in
    provides: "the status of an asked request, the button Try again and the check whether a part is still on the page"
provides:
  - "src/shared/forms: useFormRequest, useProblemProps, useErrorLines, useAskedMessage, useKeptFailure, TryAgainButton, useIsOnPage, checkEmail, checkRequired, requiredError, fieldErrorsOfPage, toFormProblem and their types"
  - "src/shared/testing: renderScreen, renderScreenOfTrip, expectRetryStaysInPlace, requestTests, expectRequestProblem, expectRunningRequest, requestKindCases, mockedRequestKindCases and their types"
  - "Error lines that move focus to any element: an input, a select or an editing area"
affects: [04-07, 04-11, 04-15, library forms, library pages]

# Actuals - chars/4 over the realized diff (113,326 characters of git diff base..HEAD)
actuals:
  tokens: 28330
  tasks: 3
  commits: 4
plan_head_before: c4244be9fc0b1e8c78f16a1ca4843f1839298a87
plan_head_after: 3c806d02a11badf724a9eba219c78f426fb6628e

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A shared form part takes its fields and texts as arguments and keeps codes only; the page gives finished texts at every render"
    - "A feature binds a shared hook in a file of the same name, which holds its maps from codes to text keys"
    - "A test helper of a screen is imported from @/shared/testing, by tests only"

key-files:
  created:
    - src/frontend/user-app/src/shared/forms/index.ts
    - src/frontend/user-app/src/shared/forms/field-error.ts
    - src/frontend/user-app/src/shared/forms/request-problem.ts
    - src/frontend/user-app/src/shared/forms/use-form-request.ts
    - src/frontend/user-app/src/shared/forms/use-form-request.test.tsx
    - src/frontend/user-app/src/shared/forms/use-error-lines.ts
    - src/frontend/user-app/src/shared/forms/use-error-lines.test.tsx
    - src/frontend/user-app/src/shared/forms/use-asked-request.ts
    - src/frontend/user-app/src/shared/forms/try-again-button.tsx
    - src/frontend/user-app/src/shared/forms/use-is-on-page.ts
    - src/frontend/user-app/src/shared/testing/index.ts
    - src/frontend/user-app/src/shared/testing/screen-harness.tsx
    - src/frontend/user-app/src/shared/testing/screen-cases.tsx
  modified:
    - src/frontend/user-app/src/features/account/use-form-request.ts
    - src/frontend/user-app/src/features/account/form-texts.ts
    - src/frontend/user-app/src/features/account/field-checks.ts
    - src/frontend/user-app/src/features/account/use-error-lines.ts
    - src/frontend/user-app/src/features/account/use-asked-request.ts
    - src/frontend/user-app/tsconfig.app.json
    - src/frontend/user-app/tsconfig.test.json
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "A page gives its problem texts as a function from a code to a finished text; the general mapper also accepts keys in place of texts, so the account maps and their tests stay as they were"
  - "useKeptFailure and AskedRequest are imported from @/shared/forms by their callers; use-asked-request.ts of the account feature holds only the binding to the account texts"
  - "Both tsconfig files name src/shared/testing/**/*, because an include pattern may not end in **"

patterns-established:
  - "Shared form parts: fields and texts in, codes kept, no feature named"

# The plan's requirements, copied. They are shared with later plans of the phase and are not finished by this one.
requirements-completed: [LIB-01, LIB-03, LIB-04]

coverage:
  - id: D1
    description: "A form of any feature runs a request with the shared hook: its own texts for the codes it names, the common text with the trace id line for the others, field errors in the outcome, and a message that follows the language"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/forms/use-form-request.test.tsx (5 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The error lines move focus to a select and to an editing area, follow the one alert rule, and show a field error of the server on its field"
    requirement: LIB-03
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/forms/use-error-lines.test.tsx (5 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every account page behaves as before on the shared parts; its tests changed import lines only"
    requirement: LIB-01
    verification:
      - kind: unit
        ref: "pnpm exec vitest run --project component src/shared/forms src/features/account (855 tests)"
        status: pass
      - kind: other
        ref: "pnpm run duplication (0 clones)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The helpers of a screen test are imported from @/shared/testing, and the production type check leaves the folder out"
    verification:
      - kind: other
        ref: "pnpm run typecheck; a trial production import of the folder failed it"
        status: pass
    human_judgment: false

# Metrics
duration: 15min
completed: 2027-01-01
---

# Phase 4 Plan 02: Shared form parts and test helpers Summary

**The request hook, the error lines, the status of an asked request, "Try again" and the e-mail check moved from the account feature into `src/shared/forms`, with each page's fields and texts as arguments, and the screen test helpers into `src/shared/testing`.**

## Performance

- **Duration:** about 15 min
- **Started:** 2027-01-01T09:46:40Z
- **Completed:** 2027-01-01T10:01:01Z
- **Tasks:** 3
- **Files changed:** 41

## Accomplishments

- `src/shared/forms` holds every general part of the account forms. It names no feature and no key of one: a page passes its fields, its texts for problem codes, its progress text and its success texts.
- The account files `use-form-request.ts`, `form-texts.ts`, `field-checks.ts`, `use-error-lines.ts` and `use-asked-request.ts` are thin bindings to the account texts. `account.json` is unchanged in both languages.
- The error lines take any element, so a select and the editing area of the formatted text can take focus.
- `src/shared/testing` holds the harness and the cases of a screen test.
- The structure section of the app document describes both modules.

## Task Commits

1. **Task 1: The sign-in form runs on the shared request hook** - `236e7c6` (refactor)
2. **Task 2: The error lines, the asked request, "Try again", the on-page check** - `eeb21e2` (test), `f60d9c3` (feat)
3. **Task 3: The test helpers of a screen, and the structure section** - `3c806d0` (refactor)

### RED and GREEN of Task 2

- **RED:** the five tests of `use-error-lines.test.tsx` ran against a hook that had its types and did nothing. All five failed on their own assertions (for example `expected false to be true` for "moves focus to a select that is the first field with an error"). The evidence check answered `RED_EVIDENCE_OK`. The inert hook of that one commit does not pass lint; the next commit replaces it.
- **GREEN:** the moved hook with the text function as an argument; 5 of 5 pass.

## Checks

| Check | Result |
|-------|--------|
| Type check (app, node, test) | pass |
| Translations | pass |
| ESLint over `src/shared` and `src/features/account` | pass, 0 warnings |
| Component tests, `src/shared/forms` and `src/features/account` | 855 of 855 |
| Component tests, the whole suite, once before this summary | 1482 of 1482 |
| Duplication | 0 clones |
| Prettier over the changed files and `docs` | pass |
| Suppressions, file names, rule matrix | pass |
| Architecture tests, namespace Documentation | 7 of 7 |
| `features/account/screen-` in both tsconfig files | 0 and 0 |

## Decisions Made

- The mapper `toFormProblem` is generic in what a page gives for a text. The shared hooks use finished texts. The account map uses keys, which keeps `form-texts.test.ts` unchanged.
- `fieldErrorsOfPage` and `toFormProblem` of `form-texts.ts` are now read by `form-texts.test.ts` only: the account hooks give the shared hook finished texts. They stay because the plan keeps every exported name of the account files.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The tsconfig pattern of the plan is not valid in `include`**
- **Found during:** Task 3
- **Issue:** `src/shared/testing/**` fails with TS5010: an include pattern may not end in `**`
- **Fix:** both files name `src/shared/testing/**/*`, which covers the same files
- **Files modified:** `tsconfig.app.json`, `tsconfig.test.json`
- **Committed in:** `3c806d0`

**2. [Rule 1 - Bug] Three copied blocks after the move**
- **Found during:** Task 3, by the duplication check
- **Issue:** the long import lists of three test files, and the signature of `useProblemProps` in the shared and in the account file
- **Fix:** the longest import lists stay two lines, as before the move; the signature is the one exported type `ToProblemProps`
- **Files modified:** three account test files, both `use-form-request.ts` files, `src/shared/forms/index.ts`
- **Committed in:** `3c806d0`

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 bug)
**Impact on plan:** none on behaviour or scope. No file outside the plan's list changed.

## Issues Encountered

- One component run found the shared browser port taken and ended with "no tests". The repeated run passed.

## Threat model

- T-04-04: the shared mapper reads codes only. The tests of Task 1 compare the whole message of a refused request that carried a server title and a server detail.
- T-04-05: the rule of one request at a time moved unchanged; the shared test and the account test both cover it.
- T-04-SC: no package was installed.

## Known Stubs

None.

## For the owner

Nothing to do.

## Notes for later plans

- **A form:** `useFormRequest({ fields, problemText, progressText, successText })`. `problemText(code)` returns a finished text or `undefined`; `successText(key)` gets the key that `send(run, key)` was given.
- **Error lines:** `useErrorLines(order, inputs, errorText)`, where `errorText(field, error)` returns a finished text and `inputs` holds refs to any `HTMLElement`.
- **A load block:** `useAskedMessage(asked, { fields: [], problemText: () => undefined }, checkingText)` with `useKeptFailure` and `TryAgainButton`.
- **Required fields:** `checkRequired(value)` counts blanks as a value, as the password check needs. Trim the value first where blanks do not count.
- **Plan 15** adds the library paths to the list `appPaths` in `src/shared/testing/screen-harness.tsx`.
- **Rule matrix, row F-14:** it names the account files as the place where a request error is shown. That is still true, but the shared code is now in `src/shared/forms`. The plan that next changes `docs/rule-matrix.md` can add that path.

## Next Phase Readiness

The library can build its forms and its load block from `@/shared/forms`, and its screen tests from `@/shared/testing`. No blocker.

## Self-Check: PASSED

---
*Phase: 04-library-core*
*Completed: 2027-01-01*
