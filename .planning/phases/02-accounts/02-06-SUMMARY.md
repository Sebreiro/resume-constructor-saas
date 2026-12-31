---
phase: 02-accounts
plan: 06
subsystem: ui
tags: [react, shared-ui, forms, accessibility, live-regions, focus, css-modules, vitest]

# Dependency graph
requires:
  - phase: 01-foundation
    provides: the shared/ui module (Button, PrimaryButton, PageTitle), the design tokens and the global focus rule of global.css, and the status line of the start screen that the form message follows
  - phase: 02-accounts
    provides: plan 03, which last changed the index of shared/ui (TextField, PasswordField, CheckboxField)
provides:
  - FormMessage, the status element and the alert of a form, with the trace id line
  - TextLink, a native link with the link look, and textLinkClassName(size) for router links
  - the disabled look of Button for aria-disabled="true"
  - a PageTitle with tabIndex -1 and focusPageTitle(), which moves focus to the title on the page
  - the prop types FormMessageProps and TextLinkProps
affects: [02-28, 02-29, 02-30, 02-31, 02-32, sign-up, sign-in, forgot-password, reset-password, verify-email, footer, focus]

# Actuals
actuals:
  tokens: 5921
  tasks: 2
  commits: 4
plan_head_before: 818e78510261d04033a5ffbc05238158189ba8f2
plan_head_after: 1a243d132fdda3d013645970f0fa050c777a030c

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A live region that must announce a later text is one element for the whole life of the screen; a problem is a keyed alert beside it, so a new key is a new element"
    - "The dot of a message is the ::before of the element that holds the text, chosen by data-tone, so the part has no extra markup and nothing for a screen reader to skip"
    - "A part that needs no room at rest puts its margin on the block only when it is filled (data-filled), never on the screen"
    - "A look that a router link needs too is given as a function that returns class names, beside the component that uses the same function"
    - "The page title holds a module-level slot from a layout effect and frees it on unmount only when it still holds this title"

key-files:
  created:
    - src/frontend/user-app/src/shared/ui/form-message.tsx
    - src/frontend/user-app/src/shared/ui/form-message.module.css
    - src/frontend/user-app/src/shared/ui/form-message.test.tsx
    - src/frontend/user-app/src/shared/ui/text-link.tsx
    - src/frontend/user-app/src/shared/ui/text-link.module.css
    - src/frontend/user-app/src/shared/ui/text-link.test.tsx
  modified:
    - src/frontend/user-app/src/shared/ui/button.module.css
    - src/frontend/user-app/src/shared/ui/button.test.tsx
    - src/frontend/user-app/src/shared/ui/page-title.tsx
    - src/frontend/user-app/src/shared/ui/page-title.test.tsx
    - src/frontend/user-app/src/shared/ui/index.ts

key-decisions:
  - "The dot of the form message is the ::before of the status element and of the alert, not an element of its own: the element holds the dot and the text, and the markup differs from the start screen's, so the duplication check finds no copy"
  - "The trace id line is under the alert and outside it, so a screen reader announces the problem text only"
  - "With a problem the status element is empty even when a status is passed: the problem wins"
  - "The 16 px above a message is the block's own margin, set only when the block is filled; a screen sets no gap"
  - "A body text link sets no font size and takes the size of the text around it (15 px in the page content), as the UI contract says; a small link sets 13 px"
  - "newTab is spread after the native attributes, so a passed target or rel never removes noopener noreferrer"
  - "The slot of the page title is filled in a layout effect, so it holds the title before any later effect or router event asks for it"
  - "The slot is emptied on unmount only when it still holds this title, so a title that mounted before the old one left keeps it"

patterns-established:
  - "shared/ui parts hold no text: FormMessage takes finished texts (the trace id line included) and formats nothing"
  - "A screen raises alertKey for every new answer; the same problem twice in a row is then announced twice"
  - "A waiting button gets aria-disabled=\"true\", never disabled; the look comes from button.module.css"
  - "A test of an element that is empty at rest finds it in the DOM by its role attribute, because a locator waits for a visible element"

requirements-completed: [ACCT-01, ACCT-03, ACCT-04, ACCT-05, ACCT-08]

coverage:
  - id: D1
    description: "FormMessage has one status element for the whole life of a screen; the waiting text and the good result are written into the same element, with the muted dot and then the green dot"
    requirement: "ACCT-01"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/form-message.test.tsx#the form message always has one status element"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/form-message.test.tsx#a waiting text and a good result are written into the same status element"
        status: pass
    human_judgment: false
  - id: D2
    description: "A problem is an alert beside the status element, with the red dot; the status element is empty then; a new alertKey makes a new alert element"
    requirement: "ACCT-01"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/form-message.test.tsx#a problem is an alert beside the status element"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/form-message.test.tsx#a new alertKey makes a new alert element"
        status: pass
    human_judgment: false
  - id: D3
    description: "The trace id line shows only when it is passed: label style, 4 px under the alert and outside it"
    requirement: "ACCT-01"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/form-message.test.tsx#the trace id line shows only when it is passed"
        status: pass
    human_judgment: false
  - id: D4
    description: "At rest the form message takes no room and adds no gap; with a message it sits 16 px under what is above it"
    requirement: "ACCT-01"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/form-message.test.tsx#at rest the form message takes no room"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/form-message.test.tsx#with a message the form message sits 16 px under what is above it"
        status: pass
    human_judgment: false
  - id: D5
    description: "TextLink stays in the tab by default; newTab always sets target=\"_blank\" and rel=\"noopener noreferrer\", whatever target and rel are passed"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/text-link.test.tsx#a text link opens in the same tab by default"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/text-link.test.tsx#newTab sets target and rel"
        status: pass
    human_judgment: false
  - id: D6
    description: "textLinkClassName(size) gives a router link the same look; small is 13 px, body is 15 px in the page content; the link is --blue and underlined and takes --blue-hover under the pointer"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/text-link.test.tsx#textLinkClassName gives the class of the size"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/text-link.test.tsx#a text link is blue and underlined, and takes the hover color under the pointer"
        status: pass
    human_judgment: false
  - id: D7
    description: "A text link has no other color after a visit"
    requirement: "ACCT-08"
    verification: []
    human_judgment: true
    rationale: "A browser hides the style of a visited link from scripts, so no test can read it; the rule .link:visited sets --blue and a person confirms it by eye"
  - id: D8
    description: "A button with aria-disabled=\"true\" has the disabled look in each variant, also under the pointer, keeps keyboard focus and never gets the disabled attribute from the part"
    requirement: "ACCT-01"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/button.test.tsx#a button with aria-disabled has the disabled look"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/button.test.tsx#a button with aria-disabled keeps focus"
        status: pass
    human_judgment: false
  - id: D9
    description: "The page title has tabIndex -1 and Tab goes past it; focusPageTitle() moves focus to the title on the page and answers whether there was one; a new title takes the slot of the one before it"
    requirement: "ACCT-03"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/page-title.test.tsx#the title is not a tab stop"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/page-title.test.tsx#focusPageTitle moves focus to the title on the page"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/page-title.test.tsx#focusPageTitle answers false when no title is on the page"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/page-title.test.tsx#a new title takes the slot of the one before it"
        status: pass
    human_judgment: false
  - id: D10
    description: "No spinner, skeleton, transition or animation is added"
    verification: []
    human_judgment: true
    rationale: "A prohibition the plan marks as a judgment: the three style files of this plan hold no animation, transition or keyframes rule, which a reader of the diff confirms"

# Metrics
duration: 18min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 06: The form message, the text link, the waiting button and focus on the page title Summary

**`shared/ui` gains `FormMessage` (one lasting status element with a keyed alert beside it) and `TextLink` with
`textLinkClassName`, the disabled look of `Button` now also holds for `aria-disabled="true"`, and `PageTitle`
takes focus from code through `focusPageTitle()`.**

## Performance

- **Duration:** 18 min
- **Started:** 2026-12-31T01:43:45Z
- **Completed:** 2026-12-31T02:01:50Z
- **Tasks:** 2
- **Files modified:** 11 (6 created, 5 modified)

## Accomplishments

- `FormMessage` reports a request the way the UI contract fixes: the waiting text and the good result go into one
  status element that is on the page from the first render, and a problem is an alert that is a new element for
  every `alertKey`.
- At rest the form message has no height and no margin; with a message it sits 16 px under what is above it, so
  a screen sets no gap and nothing above it moves.
- `TextLink` and `textLinkClassName(size)` give a native link and a router link one look; `newTab` always carries
  `rel="noopener noreferrer"`.
- A waiting button keeps keyboard focus: `aria-disabled="true"` now has the disabled look of each variant.
- Any screen, and the app shell, can move focus to the title now on the page with `focusPageTitle()`; Tab never
  stops on the title.

## Task Commits

Each task was built test first and has two commits:

1. **Task 1: The form message and the text link**
   - `7bb40b7` (test): the failing tests, with the prop types and parts that render nothing yet
   - `d591380` (feat): `FormMessage`, `TextLink`, `textLinkClassName`, their styles and the index exports
2. **Task 2: The disabled look for aria-disabled, and a title that takes focus from code**
   - `be62ea1` (test): the failing tests, with a `focusPageTitle` that answers `false`
   - `1a243d1` (feat): the selector of the disabled rule, `tabIndex={-1}`, the slot and `focusPageTitle`

## Files Created/Modified

- `src/frontend/user-app/src/shared/ui/form-message.tsx` - `FormMessage` and its prop types
- `src/frontend/user-app/src/shared/ui/form-message.module.css` - the block, the line with its dot, the trace id line
- `src/frontend/user-app/src/shared/ui/form-message.test.tsx` - 7 tests
- `src/frontend/user-app/src/shared/ui/text-link.tsx` - `TextLink`, `textLinkClassName`, `TextLinkProps`
- `src/frontend/user-app/src/shared/ui/text-link.module.css` - the link look and the small size
- `src/frontend/user-app/src/shared/ui/text-link.test.tsx` - 4 tests
- `src/frontend/user-app/src/shared/ui/button.module.css` - the disabled rule also matches `aria-disabled="true"`
- `src/frontend/user-app/src/shared/ui/button.test.tsx` - 2 new tests; the 6 earlier tests are unchanged
- `src/frontend/user-app/src/shared/ui/page-title.tsx` - `tabIndex={-1}`, the slot, `focusPageTitle`
- `src/frontend/user-app/src/shared/ui/page-title.test.tsx` - 4 new tests; the 2 earlier tests are unchanged
- `src/frontend/user-app/src/shared/ui/index.ts` - exports `FormMessage`, `FormMessageProps`, `TextLink`,
  `TextLinkProps`, `textLinkClassName` and `focusPageTitle`

## How a screen uses the parts

- `<FormMessage status={{ tone: "progress", text }} />` while a request runs; `tone: "success"` for a good result;
  `<FormMessage problem={{ text, alertKey, traceIdLine }} />` for a problem. The screen keeps `FormMessage`
  mounted from its first render and raises `alertKey` for every new answer. The types of the two objects are
  `FormMessageProps["status"]` and `FormMessageProps["problem"]`.
- `<TextLink href="…" newTab>` for a document link of the consent label; `className={textLinkClassName("small")}`
  on a router link of the footer, `textLinkClassName()` on a router link under a form.
- `aria-disabled="true"` on the button that started a request; the screen ignores a second press itself.
- `focusPageTitle()` after one view took the place of another, and after a move inside the app. It answers `false`
  when no title is on the page.

## Decisions Made

- **The dot is a `::before`.** The plan says the status element and the alert hold the dot and the text. The dot is
  the `::before` of that element, chosen by `data-tone` (`progress`, `success`, `problem`), with the tokens of the
  start screen's dot: `--muted`, `--green`, `--red`. An empty status element has no `data-tone` and so no dot.
- **The trace id line is outside the alert**, 4 px under it, as on the start screen: the alert announces the problem
  text only.
- **A problem wins over a status.** When both are passed, the status element is empty.
- **The `body` size sets no font size.** The plan's table says `body` is 15 px; the UI contract says the link takes
  the font size of the text around it. A `body` link inherits, which is 15 px in the page content and in a body
  style label, and `small` sets 13 px. The test proves both sizes on the page.
- **A layout effect fills the slot.** The plan says "set in an effect". A layout effect runs when the title is put
  on the page, so the slot holds the title before a screen's own effect or a router event calls `focusPageTitle()`.
- **Only the five names of the plan are exported from the index for Task 1.** `FormMessageStatus`,
  `FormMessageProblem` and `TextLinkSize` are exported from their files and are reachable through the props types.

## Test-first record

- **Task 1, failing first.** The first commit holds the tests and two parts that render nothing, so every test
  loads, runs and fails on its own expectation and not on a missing module. All 11 tests failed: 7 of
  `form-message.test.tsx` and 4 of `text-link.test.tsx`. The evidence check accepted the target tests "a problem
  is an alert beside the status element" (expected one status element, got none) and "textLinkClassName gives the
  class of the size" (expected two different class names, got two empty ones).
- **Task 1, passing.** After the second commit all 11 pass.
- **Task 2, failing first.** With a `focusPageTitle` that answers `false`, the 4 new title tests failed and "a button
  with aria-disabled has the disabled look" failed (the cursor was `pointer`). The evidence check accepted the
  targets "a button with aria-disabled has the disabled look" and "focusPageTitle moves focus to the title on the
  page".
- **One test passed before the change, on purpose.** "a button with aria-disabled keeps focus" passed before the
  style change, because `Button` already passes `aria-disabled` through and the plan leaves the component as it
  is. It guards the prohibition that a waiting button never gets the `disabled` attribute.
- **Task 2, passing.** After the second commit all 46 tests of `src/shared/ui` pass.
- **The reports.** A run of a whole test file gave a report the evidence check could not read, because the error
  of a locator that finds nothing spans several lines. Each target test was run again alone, and those four
  reports were accepted unchanged.

## Checks run

| Check | Result |
|-------|--------|
| `pnpm run typecheck` | pass (after each task) |
| `pnpm exec eslint --max-warnings 0 src/shared/ui` | pass, no finding (after each task) |
| `pnpm run duplication` | pass, 0 clones (after each task) |
| `pnpm exec vitest run --project component src/shared/ui/form-message.test.tsx src/shared/ui/text-link.test.tsx` | pass, 11 of 11 |
| `pnpm exec vitest run --project component src/shared/ui` | pass, 7 files, 46 of 46 |
| `pnpm exec vitest run --project component src/features/start src/app` | pass, 3 files, 47 of 47 (the screens that render `PageTitle`) |
| `pnpm exec prettier --check src/shared/ui` | pass |

The whole test suite, `pnpm check` and the e2e tests were not run: they run once, at the end of the phase.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The duplication check reported two copies in the new tests**
- **Found during:** Task 1, the first run of the verify command
- **Issue:** `form-message.test.tsx` had a `gapBetween` helper that equals the one of
  `features/start/start-screen.test.tsx`, and the first two tests of `text-link.test.tsx` repeated one render block.
- **Fix:** The copy was removed on this side, as the plan asks for the start screen: the form message test
  measures with `topOf` and `bottomOf`, and the text link tests share a `renderLink` helper. No file of
  `features/start` was touched.
- **Files modified:** `form-message.test.tsx`, `text-link.test.tsx`
- **Verification:** `pnpm run duplication` reports 0 clones; the 11 tests pass
- **Committed in:** `d591380`

**2. [Rule 1 - Bug] The ref of the title did not follow the naming rule**
- **Found during:** Task 2, the lint of the verify command
- **Issue:** The lint asks that a ref is named `ref` or ends in `Ref`; the ref was named `heading`.
- **Fix:** Renamed to `headingRef` before the commit.
- **Files modified:** `page-title.tsx`
- **Verification:** the lint of `src/shared/ui` passes with no finding
- **Committed in:** `1a243d1`

### Additions beyond the behaviour lists

- Two tests more than the plan lists: "with a message the form message sits 16 px under what is above it" and "a
  text link is blue and underlined, and takes the hover color under the pointer". Both prove a truth of the plan
  that the nine listed tests leave to the eye.
- The test "a new title takes the slot of the one before it" also proves the case where the new title mounts
  before the old one leaves: the slot keeps the new title.

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 bug), both inside the plan's files.
**Impact on plan:** None on scope. No check was weakened, no file outside the plan's list changed.

## Issues Encountered

- A test of an empty status element cannot use a locator, which waits for a visible element; the tests find the
  element in the DOM by its role attribute.

## Threat model

| Threat | Mitigation in the code | Proof |
|--------|------------------------|-------|
| T-02-23, a new tab that can reach the opener page | `newTab` spreads `target="_blank"` and `rel="noopener noreferrer"` after the native attributes | "newTab sets target and rel", which also passes `rel="author"` and `target="_self"` |
| T-02-24, a problem text rendered as markup | `FormMessage` renders each text as a text node; it has no `dangerouslySetInnerHTML` | the code; the tests read the texts back with `textContent` |
| T-02-SC, npm installs | No package was installed; the lockfile is unchanged | `git diff --stat` holds no lockfile |

No new surface beyond the threat model: the parts make no request and read no storage.

## Known Stubs

None. The parts that rendered nothing in the two test commits were replaced in the commits that follow them.

## For the owner

- **The look, by eye.** The dot of the form message in its three colors, the link in `--blue` with its underline
  and its hover color, and the disabled look of a waiting button are proved by computed styles; whether they look
  right on a real screen is a judgement of a person.
- **The color of a visited link.** A browser hides it from tests. The rule sets `--blue` for a visited link; open
  a document link, come back, and confirm the color did not change.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- The screens of this phase (plans 28 to 32) can use `FormMessage`, `TextLink`, `textLinkClassName`,
  `aria-disabled` on a waiting button, and `focusPageTitle()`.
- The start screen still renders its own status block; the plan left it as it is.
- `focusPageTitle` relies on one level-1 title per view, as the UI contract fixes.

## Self-Check: PASSED

- The 11 files of the plan's list exist, and `git diff --stat` between the plan's first and last commit names
  exactly these 11 files.
- The commits `7bb40b7`, `d591380`, `be62ea1` and `1a243d1` are on this branch.
- Every acceptance criterion of both tasks was run again at the last commit and passes.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
