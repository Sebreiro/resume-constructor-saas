---
phase: 02-accounts
plan: 27
subsystem: ui
tags: [react, tanstack-router, i18next, forms, accessibility, vitest, msw]

requires:
  - phase: 02-accounts
    provides: "Plans 03, 04, 06 and 10: the shared UI parts (TextField, Button, FormMessage, PageTitle), the texts of the account namespace and the shared request texts"
  - phase: 02-accounts
    provides: "Plan 26: the eight account call hooks, toRequestDisplayState, applyAccountMock and sentAccountRequests"
provides:
  - "The account feature with six screens at /sign-up, /sign-in, /forgot-password, /reset-password, /verify-email and /account, each with its title as the one h1; nine routes in the app's router"
  - "field-checks.ts: checkEmail, checkNewPassword, checkSignInPassword, checkConsent, passwordMinLength (12), passwordMaxLength (128), the type FieldError"
  - "form-texts.ts: fieldErrorText, problemTextKey, toFormProblem, fieldErrorsOfPage, the types AccountField and AccountPage"
  - "use-form-request.ts: useFormRequest(page) with send, isSending, message, fieldErrors and clear; the types FormRequest and FormRequestOutcome"
  - "EmailField and EmailRequestForm, the shared e-mail field and the one-field form"
  - "account-pages.module.css: the classes form, fields, submit, text, buttons and links"
  - "For component tests only: renderScreen (screen-harness.tsx), and requestKindCases, mockedRequestKindCases, expectRequestProblem, expectRunningRequest and requestTests (screen-cases.tsx)"
affects: [02-28, 02-29, 02-30, 02-31, 02-32]

actuals:
  tokens: 37399
  tasks: 3
  commits: 9
plan_head_before: b5dc8061e4925b5104afd666d8a9cca9ceb1fb17
plan_head_after: a60a740b5eaa06d8d217b7759b08fea46129071b

tech-stack:
  added: []
  patterns:
    - "A form helper returns translation keys and values; only a component or a hook turns them into text, at render, so a message follows a language change"
    - "A map from a contract code to a text is a record over the generated code type, so a new code fails the type check until it has an entry"
    - "A form passes its call to useFormRequest as a function; the hook keeps codes and never a field value"
    - "A test-only file under src that imports the test runner is named in tsconfig.test.json and excluded in tsconfig.app.json"
    - "A screen test registers the request kinds and the running request with requestTests, once per form"

key-files:
  created:
    - src/frontend/user-app/src/features/account/index.ts
    - src/frontend/user-app/src/features/account/sign-up-screen.tsx
    - src/frontend/user-app/src/features/account/sign-in-screen.tsx
    - src/frontend/user-app/src/features/account/forgot-password-screen.tsx
    - src/frontend/user-app/src/features/account/reset-password-screen.tsx
    - src/frontend/user-app/src/features/account/verify-email-screen.tsx
    - src/frontend/user-app/src/features/account/account-screen.tsx
    - src/frontend/user-app/src/features/account/account-pages.module.css
    - src/frontend/user-app/src/features/account/account-pages.test.tsx
    - src/frontend/user-app/src/features/account/screen-harness.tsx
    - src/frontend/user-app/src/features/account/screen-cases.tsx
    - src/frontend/user-app/src/features/account/field-checks.ts
    - src/frontend/user-app/src/features/account/field-checks.test.ts
    - src/frontend/user-app/src/features/account/form-texts.ts
    - src/frontend/user-app/src/features/account/form-texts.test.ts
    - src/frontend/user-app/src/features/account/use-form-request.ts
    - src/frontend/user-app/src/features/account/use-form-request.test.tsx
    - src/frontend/user-app/src/features/account/email-field.tsx
    - src/frontend/user-app/src/features/account/email-request-form.tsx
    - src/frontend/user-app/src/features/account/email-request-form.test.tsx
  modified:
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/src/app/app.test.tsx
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/rule-matrix.md
    - src/frontend/user-app/tsconfig.app.json
    - src/frontend/user-app/tsconfig.test.json

key-decisions:
  - "The two test-only files of the feature import the test runner, whose typings need the Node typings; the test TypeScript project checks them with the same strict options, and the app project excludes them"
  - "useFormRequest's send is generic: the outcome ok carries what the call answered, and a send while one runs answers undefined"
  - "A refused request with a field error of the page gives the outcome fieldErrors; with no field of the page it is the outcome failed with the failed text"
  - "EmailRequestForm takes the page forgot or verify only: the pages whose one field is the address"
  - "The error line of the one-field form is an alert only when focus was already in the field; a press on the button moves focus to the field instead"
  - "A failed check of the one-field form removes the old form message"
  - "expectRunningRequest takes an optional text, for a block whose running text is not 'Sending…'"
  - "The failed row of requestKindCases carries the trace id of the mock worker's failed answer, so one row serves a mocked request and an error a test passes"

patterns-established:
  - "The fields of each page are one map in form-texts.ts; a field error for another field shows the failed text"
  - "A text a page must not show is looked for in the whole text of the page, not with a text locator"

requirements-completed: [ACCT-01, ACCT-02, ACCT-03, ACCT-05]

coverage:
  - id: D1
    description: "The six account pages exist at their addresses and each shows its title as the one h1, in English and in Spanish; an address with no page still shows the not-found screen"
    requirement: "ACCT-01, ACCT-02, ACCT-03, ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/account-pages.test.tsx (9 tests); src/frontend/user-app/src/app/app.test.tsx (17 tests, 7 new)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The browser's checks: an e-mail address by the server's rule after trimming, a new password of 12 to 128 characters, a sign-in password that is not empty, a ticked consent"
    requirement: "ACCT-01, ACCT-02, ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/field-checks.test.ts (31 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "A field code and a failed check give the same text; a length is the server's number when it sent one; an unknown field code shows the general text; a known problem code shows its text with no trace id line; only the four request kinds and an unknown code get the trace id line; the title and the detail of a problem are never given"
    requirement: "ACCT-01, ACCT-02, ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/form-texts.test.ts (138 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "A form's request: one status element with the sending text and then the success text, a new alert for every failure, a new send removes the old problem, a send while one runs starts nothing, the server's field errors by field, clear"
    requirement: "ACCT-01, ACCT-02, ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/use-form-request.test.tsx (22 tests)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The shared e-mail field and the one-field form: the attributes of the UI contract, the check on submit, the alert on every failed Enter, the trimmed address, the running request, the four request kinds, the server's field error on the field; the shared cases of the screen tests against the real forgot-password call"
    requirement: "ACCT-02, ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/account/email-request-form.test.tsx (39 tests)"
        status: pass
    human_judgment: false

duration: 68min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 27: The account feature: its pages, its form helpers, the shared e-mail form and the test helpers Summary

**The app now has the six account pages at their addresses, each with its title, and everything the three plans of
the next wave share: the browser's field checks, the maps from the server's codes to texts, one hook for a running
request and its message, the e-mail field, the one-field e-mail form, and one table of request kinds with one
check of a running request for the screen tests.**

## Performance

- **Duration:** 68 min
- **Started:** 2026-12-31T13:42:52Z
- **Completed:** 2026-12-31T14:51:00Z
- **Tasks:** 3
- **Files modified:** 26 (20 created, 6 changed)

## Accomplishments

- **Pages and routes.** Six screens, one per file, each a section with `PageTitle` and its title from the
  `account` texts. The router has nine routes, with no guard and no search parameter. The feature exports the six
  screens and nothing else.
- **Field checks.** `checkEmail` follows the server's rule of plan 16 after trimming (not empty, at most 254
  characters, no white space, one `@` with text on both sides, a dot in the part after it that is neither first
  nor last). `checkNewPassword` answers `TooShort` with the limit 12 and `TooLong` with the limit 128.
  `checkSignInPassword` and `checkConsent` answer `Required`. Each result is a field code of the contract.
- **Form texts.** `fieldErrorText(field, error)` gives the key and the values of a field text, for a check of the
  browser and a field error of the server alike. `problemTextKey(code, page)` gives the key of a known problem
  code; `LinkInvalid` has one text on the reset page and another on the verification page. `toFormProblem(state,
  page)` gives what the form message shows, as keys. The maps are records over the contract's code types.
- **The request hook.** `useFormRequest(page)` runs a call the screen passes as a function, holds the sending
  text, the success text or the problem, gives every failure a new alert key, and returns one of four outcomes.
- **The shared form parts.** `EmailField` fixes the attributes of an e-mail input. `EmailRequestForm` is the whole
  one-field form of the forgot-password page and of the verification page.
- **The test helpers.** `renderScreen` puts a screen into a memory router with every other app path as a marker,
  inside a fresh query client. `screen-cases.tsx` holds the one table of the four request kinds and registers the
  shared tests of a form for one operation.

## Task Commits

1. **Task 1: The six pages, their routes and the test harness**
   - `447c2b5` test: failing tests of the pages and the routes, with stub screens and a first harness
   - `20bc26b` test: two copied blocks removed from the new tests
   - `1397ea8` feat: the six screens, the routes, the layout classes, the harness, the app's document
2. **Task 2: The form helpers: checks, texts and the running request**
   - `db618a5` test: failing tests of the three modules, with signature stubs
   - `e2ae389` test: the probe of the hook's tests holds its own held call
   - `1b1bf7b` feat: `field-checks.ts`, `form-texts.ts`, `use-form-request.ts`
3. **Task 3: The shared e-mail form part and the shared cases of the screen tests**
   - `c3d220c` test: `screen-cases.tsx`, the failing tests of the field and the form, with stubs
   - `1e59240` test: the shared expectations corrected, copied blocks removed
   - `a60a740` feat: `email-field.tsx`, `email-request-form.tsx`

## Test-first record

**Task 1, RED.** Command: `pnpm exec vitest run --project component src/features/account/account-pages.test.tsx
src/app/app.test.tsx --reporter=tap-flat`, exit 1, 26 tests, 13 failed, each on an assertion. Thirteen passed: the
ten tests the shell already had, the not-found test (the shell already shows that screen), the export test and
the harness address test (both parts were complete in the RED commit). The target "the page at /sign-up shows its
title as the one h1, in English and in Spanish" was run alone with the JUnit reporter; that unchanged report gave
`RED_EVIDENCE_OK` (`target_test_failed`). Semantic assessment: the target ran and failed on the planned assertion
(the h1 with the title is not found), with no load, fixture or syntax fault.

**Task 1, GREEN.** 9 tests of `account-pages.test.tsx` and 17 of `app.test.tsx` pass.

**Task 2, RED.** Command: `pnpm exec vitest run --project component src/features/account/field-checks.test.ts
src/features/account/form-texts.test.ts src/features/account/use-form-request.test.tsx --reporter=tap-flat`, exit
1, 190 tests, 137 failed, each on an assertion. Fifty-three passed: the rows whose expected answer is "nothing" or
the general text, which a stub that answers nothing shares, and the hook's test of its state at rest. The target
"the lengths of a new password are 12 and 128" was run alone and gave `RED_EVIDENCE_OK` (`target_test_failed`).
Semantic assessment: the target ran and failed on the planned assertion (both constants were 0).

**Task 2, GREEN.** 31 tests of the checks, 138 of the texts and the tests of the hook pass. One entry was removed
by hand from the problem map and then from the field map; the type check failed both times with `TS2741`
(`Property 'RateLimited' is missing`, `Property 'TooLong' is missing`), and each entry was put back.

**Task 3, RED.** Command: `pnpm exec vitest run --project component
src/features/account/email-request-form.test.tsx --testTimeout=6000 --reporter=tap-flat`, exit 1, 39 tests, 34
failed. Five passed: the tests of the table in `screen-cases.tsx`, which the plan has written first and whole.
The target "the e-mail field carries the attributes of the UI contract, with autoComplete username" was run alone
and gave `RED_EVIDENCE_OK` (`target_test_failed`). Semantic assessment: the target ran and failed on the planned
assertion (the input has no type `email`).

**Task 3, GREEN.** 39 tests of the form file pass, and the 22 tests of the hook pass with their request kinds
taken from `requestKindCases`.

**REFACTOR.** No commit: the clean-up of each task went into its tests-only commit before the implementation.

## Checks run

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm exec eslint --max-warnings 0 src/features/account src/app` | pass |
| `corepack pnpm exec vitest run --project component src/features/account/account-pages.test.tsx src/app/app.test.tsx` | pass, 26 tests |
| `corepack pnpm exec vitest run --project component src/features/account` | pass, 5 files, 239 tests |
| `corepack pnpm exec vitest run --project component src/features/account src/app/app.test.tsx` (final state) | pass, 6 files, 256 tests |
| `corepack pnpm run duplication` | pass, 0 clones |
| `corepack pnpm run check:file-names` | pass |
| `corepack pnpm exec prettier --check docs/README.md` (and the feature, `src/app`, `docs/rule-matrix.md`, the two TypeScript project files) | pass |
| `pnpm exec vitest run --project tooling tooling/proofs/type-rules.test.ts tooling/proofs/naming-rules.test.ts tooling/proofs/lint-rules.test.ts` (not named by the plan; run because two TypeScript project files changed) | pass, 38 tests |
| `corepack pnpm run check:matrix` (not named by the plan; run because a matrix row changed) | pass |
| `corepack pnpm run build`, `check:dist`, `check:suppressions`, `check:no-backend-calls` (not named by the plan) | pass: `dist/` holds no mock code and no test code |

The component tests ran one command at a time. `pnpm check`, `pnpm check:full`, the whole component project, the
e2e tests and the backend tests were not run: the run's rules leave them to the end of the phase.

## Files Created/Modified

Created, all under `src/frontend/user-app/src/features/account/`:

- `index.ts`: the six screens.
- `sign-up-screen.tsx`, `sign-in-screen.tsx`, `forgot-password-screen.tsx`, `reset-password-screen.tsx`,
  `verify-email-screen.tsx`, `account-screen.tsx`: a section with the title.
- `account-pages.module.css`: the form column, the stack of fields, the submit button's place, the text column,
  the row of buttons, the stack of links.
- `field-checks.ts`, `form-texts.ts`, `use-form-request.ts`: the form helpers.
- `email-field.tsx`, `email-request-form.tsx`: the shared form parts.
- `screen-harness.tsx`, `screen-cases.tsx`: for component tests only.
- `account-pages.test.tsx`, `field-checks.test.ts`, `form-texts.test.ts`, `use-form-request.test.tsx`,
  `email-request-form.test.tsx`.

Changed:

- `src/frontend/user-app/src/app/router.tsx`: six routes more.
- `src/frontend/user-app/src/app/app.test.tsx`: seven tests more, and the helper `renderShellAt` opens a later
  address (deviation 1).
- `src/frontend/user-app/docs/README.md`: the account feature in "Structure".
- `src/frontend/user-app/tsconfig.app.json`, `src/frontend/user-app/tsconfig.test.json`,
  `src/frontend/user-app/docs/rule-matrix.md`: outside the plan's list (deviation 2).

## Decisions Made

- **Where a text is made.** `field-checks.ts` and `form-texts.ts` import no React and hold no sentence. The hook
  and the form read every text at render from the keys, so the sending text, a problem and a field error follow a
  language change. The success text is the screen's finished text and stays as it was passed.
- **`toFormProblem` returns** `{ text: { namespace, key }, traceIdLine?: { traceId } }`. The namespace is
  `account` for a problem code and `common` for a request kind. `traceIdLine` holds the values of the text
  `request.traceId`.
- **A refused request (`ValidationFailed`).** `fieldErrorsOfPage(state, page)` gives the first error of each
  field of the page and whether the server named another field. `toFormProblem` gives nothing when every error
  belongs to a field of the page, and the failed text when the server named another field or no field at all.
- **Outcomes of `send`.** `ok` with `data`; `fieldErrors` when a field of the page has an error; `problem` with
  the code for every other refusal, whether or not the page has a text for it; `failed` otherwise. A rejection is
  always shown: an abort and a rejection with no error are a failed request.
- **A problem code with no text on a page** (for example `NotSignedIn`, or `LinkInvalid` on the sign-in page)
  shows the failed text, with no trace id line, because the display state of a known code holds no trace id.
- **White space of an address.** The check counts what a regular expression calls white space and the next-line
  character, which the server counts too.
- **`EmailRequestForm`** uses `Button` with the variant of its `buttonKind`; `filled` is what `PrimaryButton`
  fixes.
- **`renderScreen` returns** `{ screen, router, queryClient }`, so a test can read the location and seed a query.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The shell test's helper did not open a later address**
- **Found during:** Task 1
- **Issue:** `renderShellAt(address)` of `app.test.tsx` set the browser address and rendered the app. The app has
  one router, which reads the address only on its first mount in a test file, so every later call kept the page of
  the call before it. The test that existed never looked at the page content, so nothing showed it; the six new
  address tests did.
- **Fix:** After the render, the helper loads the router when its location is not the address.
- **Files modified:** `src/frontend/user-app/src/app/app.test.tsx`
- **Commit:** `447c2b5`

**2. [Rule 3 - Blocking] The app's TypeScript project could not check the two test-only files**
- **Found during:** Task 1 (the harness) and Task 3 (the shared cases)
- **Issue:** `screen-harness.tsx` and `screen-cases.tsx` are not named `*.test.tsx`, so `tsconfig.app.json`
  checked them. They import the test runner, whose browser typings use `BufferEncoding` of the Node typings, which
  the app project does not load on purpose. `pnpm run typecheck` failed with `TS2304`.
- **Fix:** `tsconfig.app.json` excludes the two files and `tsconfig.test.json` includes them. The test project
  extends the app project, so the files are checked with the same strict options, plus the Node typings. No option
  and no rule changed, and the lint still covers both files. The scope sentence of row F-02 in
  `docs/rule-matrix.md` now names "the test-only files `tsconfig.test.json` names".
- **Why not another way:** adding the Node typings to the app project would put Node globals into the typing of
  production code; renaming the files to `*.test.tsx` would make the test runner run them as test files, and the
  plans of the next wave import them by the names of this plan.
- **Files modified (outside the plan's list):** `src/frontend/user-app/tsconfig.app.json`,
  `src/frontend/user-app/tsconfig.test.json`, `src/frontend/user-app/docs/rule-matrix.md`
- **Checks:** the three tooling proofs that copy the TypeScript project files pass; `check:matrix` passes.
- **Commits:** `1397ea8`, `c3d220c`

**3. [Rule 2 - Missing critical] The focus rule of a failed check, in full**
- **Found during:** Task 3
- **Issue:** The plan says a failed check raises the field's alert key, "because focus is already in the one
  field". After a press on the button focus is on the button. The UI contract asks for a focus move to the first
  field with an error, and for an alert only when focus is already there.
- **Fix:** `EmailRequestForm` moves focus to the field on every error it shows, and renders the line as an alert
  only when focus was already in the field. The same holds for a field error of the server.
- **Files modified:** `src/frontend/user-app/src/features/account/email-request-form.tsx` and its test
- **Commit:** `a60a740`

**4. [Rule 2 - Missing critical] The page of `EmailRequestForm` is `forgot` or `verify`**
- **Found during:** Task 3
- **Issue:** With any page, a field error of the server for a field the form does not have (a password on the
  sign-in page) would give the outcome `fieldErrors` and show nothing.
- **Fix:** The prop's type is the two pages whose one field is the address. Plans 28 and 30 pass exactly these.
- **Commit:** `a60a740`

### Additions the plan does not name

- `fieldErrorsOfPage` is exported from `form-texts.ts`; the hook needs it.
- `account-pages.module.css` has `fields` and `submit` beside the four classes of the plan: the form message
  carries its own 16 px only when it is filled, so it must not sit inside a container with a gap.
- `expectRunningRequest` also expects that the button has no `disabled` attribute.
- The tests-only commits `20bc26b`, `e2ae389` and `1e59240`: each removes copied blocks the duplication check
  found, or corrects an expectation of the shared helpers, before the implementation commit of its task.

## Issues Encountered

- **A text locator with a string takes the whole text of an element.** `getByText("Trace ID:")` finds nothing
  beside "Trace ID: 00-…", so an expectation that such a locator is not in the document passes for the wrong
  reason. The shared helper looks the label up as a pattern, and the tests look for a text a page must not show
  in the whole text of the page.
- **The browser driver does not click a button with `aria-disabled="true"`.** It waits for the button to be
  enabled. The form test presses it with `click({ force: true })`.
- **An input of the type `email` drops the blanks around a typed value.** The trimming of the form is tested
  with `initialAddress`.
- **The acceptance criterion "the tests of Tasks 1 and 2 pass unchanged".** They pass. `use-form-request.test.tsx`
  changed in Task 3 as the plan asks (its request kinds come from `requestKindCases`), and its expectations of
  hidden texts were made stricter.
- The plan asks for one commit per task. Each task has a failing-tests commit and a tests-only commit before its
  implementation commit, as the test-first flow requires.

## Known Stubs

| File | What | Why |
|------|------|-----|
| `sign-up-screen.tsx`, `forgot-password-screen.tsx` | The page shows its title only | By this plan; plan 28 builds both pages |
| `sign-in-screen.tsx`, `account-screen.tsx` | The page shows its title only | By this plan; plan 29 builds both pages |
| `reset-password-screen.tsx`, `verify-email-screen.tsx` | The page shows its title only | By this plan; plan 30 builds both pages |

The stubs of the three RED commits are replaced in `1397ea8`, `1b1bf7b` and `a60a740`; a scan of the plan's files
finds no placeholder text. The six pages were not added to `.planning/WINDOWS.md`: that file is shared and owned
by the caller in this run, and the next wave replaces all six.

## For the owner

Nothing in this plan needs a person. Deviation 2 changes two TypeScript project files and one sentence of the
rule matrix; it is worth a look in review.

## Notes for later plans

- **Imports.** Inside the feature: `./field-checks`, `./form-texts`, `./use-form-request`, `./email-field`,
  `./email-request-form`, and the classes of `./account-pages.module.css`. Test files only: `./screen-harness`
  and `./screen-cases`.
- **A field text.** `const { t } = useTranslation("account"); const { key, values } = fieldErrorText("password",
  error); t(key, values)`. The fields are `email`, `password`, `newPassword` and `acceptsDocuments`. An error is
  `{ code, limit? }`, from a check or from `fieldErrors` of the hook.
- **The hook.** `const { send, isSending, message, fieldErrors, clear } = useFormRequest("signIn");` then
  `const outcome = await send(() => signIn.mutateAsync({ data }), successText);` and `<FormMessage {...message} />`.
  `outcome` is `undefined` when a call already runs; else `{ kind: "ok", data }`, `{ kind: "fieldErrors" }`,
  `{ kind: "problem", code }` or `{ kind: "failed" }`. The type of `send` is `FormRequest["send"]`, for a part that
  takes the page's `send` as a prop.
- **The fields of a page**, which decide whether a field error is shown on a field or as the failed text: signUp
  `email`, `password`, `acceptsDocuments`; signIn `email`, `password`; forgot `email`; reset `newPassword`; verify
  `email`; account none. The inbox view uses the page `verify` for its kind `verify` and `forgot` for `reset`.
- **`fieldErrors` of the hook stays** until the next `send` or `clear()`. A form that removes a server's line when
  its field changes keeps its own flag, as `EmailRequestForm` does; `clear()` also removes the form message.
- **`EmailNotVerified` on sign-in:** the message shows its text, and the outcome is `{ kind: "problem", code:
  "EmailNotVerified" }`.
- **`EmailRequestForm`:** `page` (`forgot` or `verify`), `submitLabel`, `buttonKind`, `request`, and the optional
  `initialAddress`, `successText`, `onSent`. `request` and `onSent` get the address without blanks around it.
- **Layout.** `form` is the column (400 px, 24 px above); put the fields into `fields` (16 px apart), give the
  submit button `submit`, and put `FormMessage` after it, outside `fields`. `text` is the 560 px column, `buttons`
  the row of tonal buttons, `links` the stack of links.
- **`renderScreen(<Screen />, { path })`** returns `{ screen, router, queryClient }`. Another app path renders a
  paragraph with that path, so a move shows as `screen.getByText("/sign-in", { exact: true })` and as
  `router.state.location.pathname`. The path may carry a fragment.
- **`requestTests({ operation, start })`** registers "a `<operation>` request of the kind `<kind>` shows its
  text" for failed, offline and invalid-response, and "while a `<operation>` request runs the page shows it, and a
  second submit sends nothing". `start` renders, fills and submits, and returns `{ block, button, submitAgain }`.
  It must not wait for the answer. The busy block of a form has no role: `page.elementLocator(formElement)`.
- **`expectRequestProblem(screen, row)`** takes a render result or `page`. `expectRunningRequest({ block, button,
  text? })` looks for the text in a `status` element of the whole page.
- **Rows.** `requestKindCases` holds `kind`, `error`, `answer`, `text` and `traceId`. Only the failed row has a
  trace id, `00-mock-trace-01`. A table test names its rows with `$kind`.
- **Tests.** Use a pattern for a part of a text (`getByText(/Trace ID/)`). Press a button that has `aria-disabled`
  with `click({ force: true })` or with the keyboard. A failed `expect.element` waits 15 seconds.
- **The duplication check** takes the block `afterEach(() => { window.localStorage.clear(); })` with its
  neighbours as a copy. A single test that changes the language can use `onTestFinished` instead.
- **A new test-only file under `src` that imports the test runner** needs its name in the `exclude` of
  `tsconfig.app.json` and in the `include` of `tsconfig.test.json`. The plans of the next wave need none: the two
  files of this plan hold what they share.
- **`renderShellAt` of `app.test.tsx`** now opens any address, also after an earlier one in the same file.

## Threat Flags

None. The plan adds six client routes with no guard, no request, no storage and no new trust boundary. T-02-91
(no server text on a page) is covered by the tests of `toFormProblem` and of the hook, T-02-92 (no password in a
message or in the hook's state) by the hook's signature and its tests; no package was installed (T-02-SC).

## Next Phase Readiness

Ready for plans 28, 29 and 30, which fill the six pages in parallel, each in its own files, and for plans 31 and
32. No blocker.

## Self-Check: PASSED
