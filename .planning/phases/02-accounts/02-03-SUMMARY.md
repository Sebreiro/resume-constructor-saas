---
phase: 02-accounts
plan: 03
subsystem: ui
tags: [react, shared-ui, forms, accessibility, css-modules, vitest]

# Dependency graph
requires:
  - phase: 01-foundation
    provides: the shared/ui module (Button, PrimaryButton, PageTitle), the design tokens and the global focus rule of global.css
provides:
  - TextField, a label bound to a native input with an error line and a hint line
  - PasswordField, the variant of TextField with a "Show password" checkbox
  - CheckboxField, a native checkbox with a label that may hold links and an error line
  - the prop types TextFieldProps, PasswordFieldProps and CheckboxFieldProps
affects: [02-06, sign-up, sign-in, forgot-password, reset-password, verify-email, forms]

# Actuals
actuals:
  tokens: 5743
  tasks: 2
  commits: 4
plan_head_before: 468c308d5231c3137d3a6ed65015d244fe934398
plan_head_after: 4cef0b2f634c65abe766140c2ab810f7e3847f38

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A field part takes ComponentProps<\"input\"> plus its own readonly members, so the ref and every native attribute pass through without counting as props of its own"
    - "The ids of the lines under a field derive from the input's id: <id>-error and <id>-hint"
    - "errorAlertKey is the React key and the switch of role=alert of the error line"

key-files:
  created:
    - src/frontend/user-app/src/shared/ui/text-field.tsx
    - src/frontend/user-app/src/shared/ui/text-field.module.css
    - src/frontend/user-app/src/shared/ui/text-field.test.tsx
    - src/frontend/user-app/src/shared/ui/password-field.tsx
    - src/frontend/user-app/src/shared/ui/password-field.module.css
    - src/frontend/user-app/src/shared/ui/password-field.test.tsx
    - src/frontend/user-app/src/shared/ui/checkbox-field.tsx
    - src/frontend/user-app/src/shared/ui/checkbox-field.module.css
    - src/frontend/user-app/src/shared/ui/checkbox-field.test.tsx
  modified:
    - src/frontend/user-app/src/shared/ui/index.ts

key-decisions:
  - "The duplication check reported no copy, so field-error-line.tsx and field-error-line.module.css were not created and the two files of Task 1 stayed as Task 1 left them"
  - "PasswordField renders CheckboxField for \"Show password\" instead of an input of its own, so the checkbox markup and its style rules exist once"
  - "The props types are built on ComponentProps<\"input\">, which brings the ref from the library's types, so rule F-33 counts only error, hint and errorAlertKey"
  - "A passed className goes to the native input after the part's own class, as Button does"
  - "The part's own aria-invalid and aria-describedby win over values passed as native attributes"

patterns-established:
  - "Field parts hold no text: label, error, hint and showLabel are props, and the checkbox label is children"
  - "A test finds a label that holds a link by its whole text; the text locator does not match a part of a text that is split by a child element"

requirements-completed: [ACCT-01, ACCT-03, ACCT-05, ACCT-08]

coverage:
  - id: D1
    description: "TextField: label bound to a native input, no placeholder, error and hint wiring (aria-invalid, aria-describedby with the error line first), the hint stays with an error, native attributes and the ref reach the input"
    requirement: "ACCT-01"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/text-field.test.tsx (10 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The error line is a new alert element for each errorAlertKey and no live region without it"
    requirement: "ACCT-01"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/text-field.test.tsx#a new errorAlertKey makes a new alert element"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/text-field.test.tsx#without errorAlertKey the error line is no live region"
        status: pass
    human_judgment: false
  - id: D3
    description: "PasswordField: hidden at first, \"Show password\" switches the input between password and text and keeps the value, no maxLength, the error and the hint of its base"
    requirement: "ACCT-03"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/password-field.test.tsx (5 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "CheckboxField: a click on the label text ticks the box, a click on a link inside the label follows the link and does not tick it, Space ticks the focused box, the error marks and describes the box"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/checkbox-field.test.tsx (6 tests)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The look of the three parts on a real screen: sizes, gaps, the place of the box beside the first line of a long label, the wrapping of long texts inside the 400 px form column"
    verification: []
    human_judgment: true
    rationale: "The tests assert computed colors, the 16 px box and overflow-wrap only. The app ships no font file, so no test asserts a width or a pixel position, and no screen uses the parts yet."

# Metrics
duration: 22min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 03: Shared field parts Summary

**Three form parts in `shared/ui`: a text field with error and hint lines wired for assistive technology, a password
field with "Show password" that wraps it, and a checkbox field whose label may hold links.**

## Performance

- **Duration:** 22 min
- **Started:** 2026-12-31T01:13:49Z
- **Completed:** 2026-12-31T01:35:30Z
- **Tasks:** 2
- **Files modified:** 10 (9 created, 1 changed)

## Accomplishments

- `TextField` renders a label above a native input with no placeholder text, bound by `htmlFor`. With an error
  the input has `aria-invalid="true"` and a red border that stays red under the pointer; `aria-describedby` names
  the error line first and the hint line second, and the error line is above the hint line.
- `errorAlertKey` makes the error line an `alert` that is a new element for each number, so a screen can have the
  line announced on each failed submit. Without it the line has no role.
- `PasswordField` wraps `TextField`, holds one state, and switches the input between `type="password"` and
  `type="text"`. It sets no `maxLength`; a 460-character value is kept whole in its test.
- `CheckboxField` is a native checkbox with a `label` bound by `htmlFor`. A link inside the label is followed
  without ticking the box, with no event stopped by hand.
- Every text comes in as a prop or as children. The parts import nothing from `shared/i18n`.

## Task Commits

Each task was built test first: a commit of failing tests, then a commit of the part.

1. **Task 1: The text field with its error line and hint line**
   - `8e79640` (test) failing tests and a stub that renders nothing
   - `c9a5d2c` (feat) the part, its styles and the export
2. **Task 2: The password field and the checkbox field**
   - `2b088ac` (test) failing tests and two stubs that render nothing
   - `4cef0b2` (feat) the two parts, their styles and the exports

## Files Created/Modified

- `src/frontend/user-app/src/shared/ui/text-field.tsx` - `TextField` and `TextFieldProps`
- `src/frontend/user-app/src/shared/ui/text-field.module.css` - label, input, error line and hint line
- `src/frontend/user-app/src/shared/ui/text-field.test.tsx` - 10 component tests
- `src/frontend/user-app/src/shared/ui/password-field.tsx` - `PasswordField` and `PasswordFieldProps`
- `src/frontend/user-app/src/shared/ui/password-field.module.css` - the 8 px between the field and the checkbox
- `src/frontend/user-app/src/shared/ui/password-field.test.tsx` - 5 component tests
- `src/frontend/user-app/src/shared/ui/checkbox-field.tsx` - `CheckboxField` and `CheckboxFieldProps`
- `src/frontend/user-app/src/shared/ui/checkbox-field.module.css` - the row, the box, the label and the error line
- `src/frontend/user-app/src/shared/ui/checkbox-field.test.tsx` - 6 component tests
- `src/frontend/user-app/src/shared/ui/index.ts` - exports the three parts and their prop types

## The error line: which case held

The duplication check reported no copy between the error line of the checkbox field and the one of the text
field. So `field-error-line.tsx` and `field-error-line.module.css` were not created, `text-field.tsx` and
`text-field.module.css` were not changed by Task 2, and the index exports no error-line part.

## Decisions Made

- **"Show password" is a `CheckboxField`.** The plan describes a native checkbox with a label under the field.
  `PasswordField` renders `CheckboxField` for it, which is that native checkbox with the same look the contract
  gives both (16 px, `--blue` fill, 8 px to a body-style label). The markup and the rules exist once.
  `password-field.tsx` holds no `input` element of its own.
- **Props are built on `ComponentProps<"input">`.** It carries `ref` from the library's types, so the parts pass a
  `ref` to their native input with no own optional prop for it. The optional props of their own are `error`,
  `hint` and `errorAlertKey` for the text field and the password field, and `error` for the checkbox field.
- **`CheckboxFieldProps` leaves out `type`.** The part is a checkbox; a screen cannot turn it into another input.
- **`className` goes to the native input**, after the part's own class, as `Button` does.
- **The part's own `aria-invalid` and `aria-describedby` win** over the same attributes passed as native ones.
- **The box has 4 px above it**, so it sits beside the first line of a label of 15 px with line height 1.55.

## Test-first record

| Task | Failing run | Result | Classifier verdict |
|------|-------------|--------|--------------------|
| 1 | `vitest run --project component src/shared/ui/text-field.test.tsx --reporter=junit` | 10 tests, 10 failures, 0 errors | `RED_EVIDENCE_OK` |
| 2 | `vitest run --project component src/shared/ui/password-field.test.tsx src/shared/ui/checkbox-field.test.tsx --reporter=junit` | 11 tests, 11 failures, 0 errors | `RED_EVIDENCE_OK`, once per file |

Assessment of the failing runs: every test was collected and failed inside its body at the first step that needs
the rendered part (element not found, or a click or fill that timed out on a missing element). There was no load,
import, syntax or fixture fault, because each failing commit holds a stub that exports the part with its full
props type and renders nothing. The failures are for the planned reason: the parts did not exist yet.

The first failing run of Task 1 used the `tap-flat` reporter. The classifier refused that report as malformed TAP,
because the error messages hold a multi-line HTML dump. The run was repeated with the JUnit reporter and gave the
same 10 failures.

## Checks run

| Check | Result |
|-------|--------|
| `pnpm run typecheck` | pass, after each task |
| `pnpm exec eslint --max-warnings 0 src/shared/ui` | pass, after each task |
| `pnpm run duplication` | pass: 0 clones in 47 files |
| `pnpm exec vitest run --project component src/shared/ui` | pass: 5 files, 29 tests (button and page title included) |
| `pnpm exec prettier --check src/shared/ui` | pass (not named by the plan; run on this folder only) |

`pnpm run check:static`, `pnpm check` and the e2e suite were not run, as the plan says.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The label locator of two checkbox tests matched nothing**
- **Found during:** Task 2, the first run of the tests against the finished part
- **Issue:** Two tests found the label by the start of its text ("I accept the"). The text locator matches the
  whole text of an element that has a child element, so it found nothing, though the label was rendered.
- **Fix:** Both tests find the label by its whole text. The click still lands on the plain text at the label's
  left edge.
- **Files modified:** `src/frontend/user-app/src/shared/ui/checkbox-field.test.tsx`
- **Verification:** the 6 tests of the file pass
- **Committed in:** `4cef0b2`

**2. [Rule 1 - Bug] A test title was longer than the line limit**
- **Found during:** Task 1, the lint after the part was written
- **Issue:** The title of the look test made a line of 123 characters; the limit is 120.
- **Fix:** A shorter title. No assertion changed.
- **Files modified:** `src/frontend/user-app/src/shared/ui/text-field.test.tsx`
- **Committed in:** `c9a5d2c`

### Additions to the plan's test lists

- Task 1 has a tenth test beside the nine of the behaviour list: the border colors (calm, under the pointer, with
  an error, with an error under the pointer), the red of the error line and `overflow-wrap: anywhere` on the label
  and the two lines.
- Task 2 has three tests beside the eight of the behaviour list: the native attributes and the `ref` of the
  password field, the same for the checkbox field, and the look of the checkbox field.
- Each failing-test commit holds a stub of its part beside the tests. A test that cannot import its subject fails
  at load, which is no proof that the test itself fails.

---

**Total deviations:** 2 auto-fixed (2 test defects). **Impact on plan:** none on the parts; no scope added beyond
four extra tests.

## Issues Encountered

- The browser test runner twice found its port taken by a test run of another plan of the wave. The run was
  repeated after a wait and passed. No program of another plan was stopped.

## Threat model

- **T-02-08 (a pasted password cut silently):** mitigated. `PasswordField` and `TextField` set no `maxLength`; the
  test "a password field has no maxLength" types 460 characters and reads them back whole.
- **T-02-SC (npm installs):** this plan installed no package. `package.json` and the lock file are unchanged.
- No new network call, route, storage or trust boundary.

## For the owner

- **The look of the fields.** No person has looked at the three parts. The tests assert colors, the 16 px box and
  the wrapping rule, and nothing about widths or positions. The first screen that uses them (sign-up) is the place
  to judge the look, the gaps and a long label beside the checkbox.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Screens import `TextField`, `PasswordField` and `CheckboxField` from `@/shared/ui` and pass translated texts.
- A screen that wants the error line announced on each failed submit raises a number and passes it as
  `errorAlertKey`.
- Plan 06 is the next plan to change `src/shared/ui/index.ts`.

## Self-Check: PASSED

- The 10 files of the list above exist on disk.
- The commits `8e79640`, `c9a5d2c`, `2b088ac` and `4cef0b2` are ancestors of HEAD.
- The acceptance criteria of both tasks were run again after the last commit and pass.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
