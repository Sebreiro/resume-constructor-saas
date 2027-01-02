---
phase: 04-library-core
plan: 03
subsystem: ui
tags: [react, i18n, vitest, css-modules, shared-ui, library]

# Dependency graph
requires:
  - phase: 02-accounts
    provides: TextField, FieldErrorLine, Button, PageTitle, the translation files and the tests of their keys
  - phase: 03-google-sign-in
    provides: a button whose label stays on one line, the clipped text of the account page
provides:
  - The namespace library with the 130 texts of rows 115 to 244, and common:header.library, in English and Spanish
  - SelectField and SelectFieldProps, exported from @/shared/ui
  - ScreenReaderText, exported from @/shared/ui
  - The Button variant danger, and the outlined look with 13 px text on the surface color
  - A page title that breaks a long word inside its box
  - FieldFrame, the inner frame of the labelled fields (not exported from the index)
affects: [04-07, 04-11, 04-15, 04-17, 04-18, 04-19]

# Actuals - chars/4 over the realized diff (49,179 characters)
actuals:
  tokens: 12300
  tasks: 3
  commits: 5
plan_head_before: c4244be9fc0b1e8c78f16a1ca4843f1839298a87
plan_head_after: e60be0e75b6f2471ae189f4b5af849da4de40042

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A labelled field passes its props and its control class to FieldFrame and only names its native element"
    - "A part that has the look of another part takes it with `composes` from that part's CSS module"

key-files:
  created:
    - src/frontend/user-app/src/shared/i18n/locales/en/library.json
    - src/frontend/user-app/src/shared/i18n/locales/es/library.json
    - src/frontend/user-app/src/shared/ui/field-frame.tsx
    - src/frontend/user-app/src/shared/ui/select-field.tsx
    - src/frontend/user-app/src/shared/ui/select-field.module.css
    - src/frontend/user-app/src/shared/ui/select-field.test.tsx
    - src/frontend/user-app/src/shared/ui/screen-reader-text.tsx
    - src/frontend/user-app/src/shared/ui/screen-reader-text.module.css
    - src/frontend/user-app/src/shared/ui/screen-reader-text.test.tsx
  modified:
    - src/frontend/user-app/src/shared/i18n/locales/en/common.json
    - src/frontend/user-app/src/shared/i18n/locales/es/common.json
    - src/frontend/user-app/src/shared/i18n/resources.ts
    - src/frontend/user-app/src/shared/i18n/locales.test.ts
    - src/frontend/user-app/src/shared/ui/text-field.tsx
    - src/frontend/user-app/src/shared/ui/index.ts
    - src/frontend/user-app/src/shared/ui/button.tsx
    - src/frontend/user-app/src/shared/ui/button.module.css
    - src/frontend/user-app/src/shared/ui/button.test.tsx
    - src/frontend/user-app/src/shared/ui/page-title.module.css
    - src/frontend/user-app/src/shared/ui/page-title.test.tsx

key-decisions:
  - "FieldFrame takes the whole props object of a field, splits the texts from the native attributes and hands the bound attributes to a function that renders the control. Two smaller forms of it left a block that the duplication check named."
  - "The select takes the look of the text field with `composes`, so the border, the height and the error color are written once; the select adds only the pointer cursor."
  - "The test of a waiting button no longer asks that an outlined one is paler than at rest: at rest it is white now, so the rule for every variant is another background, and the rule of a paler background holds for filled, tonal and danger."

patterns-established:
  - "A RED step for a new part: a plain element under the final name, so the tests compile and fail on their assertions"

requirements-completed: [LIB-01, LIB-03, LIB-04]

coverage:
  - id: D1
    description: "The 131 new texts of the phase are in the translation files in English and Spanish, word for word as in the design contract"
    requirement: LIB-01
    verification:
      - kind: automated_ui
        ref: "src/shared/i18n/locales.test.ts#the library namespace holds the keys of the design contract"
        status: pass
      - kind: automated_ui
        ref: "src/shared/i18n/locales.test.ts#the header texts are in the common namespace"
        status: pass
      - kind: other
        ref: "corepack pnpm run check:translations"
        status: pass
    human_judgment: true
    rationale: "A script outside the repository compared every text with the contract and found no difference, but no committed test does so, and the wording is a draft that waits for the owner."
  - id: D2
    description: "No text of the library holds a tag or asks for another text, so a typed name inside it stays plain text"
    requirement: LIB-03
    verification:
      - kind: automated_ui
        ref: "src/shared/i18n/locales.test.ts#no library text holds a tag or asks for another text, so a typed name inside it stays plain text"
        status: pass
      - kind: automated_ui
        ref: "src/shared/i18n/locales.test.ts#every language has the same link marks in every text"
        status: pass
    human_judgment: false
  - id: D3
    description: "A select field with the look, the label, the error line and the hint line of the text field"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/ui/select-field.test.tsx#a select field is described by its error line first and its hint line second"
        status: pass
      - kind: automated_ui
        ref: "src/shared/ui/select-field.test.tsx#a select field is as wide as its column and 40 px high, in the look of the text field"
        status: pass
      - kind: automated_ui
        ref: "src/shared/ui/text-field.test.tsx (unchanged file)"
        status: pass
    human_judgment: false
  - id: D4
    description: "A text for screen readers that is clipped and stays in the accessibility tree"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/ui/screen-reader-text.test.tsx#a screen-reader text is in the accessibility tree and takes no room"
        status: pass
      - kind: automated_ui
        ref: "src/shared/ui/screen-reader-text.test.tsx#a screen-reader text keeps the role it is given"
        status: pass
    human_judgment: false
  - id: D5
    description: "A red button for the confirmation of a delete, with the common look while it waits"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/ui/button.test.tsx#the danger variant is red, with the text color for red, and a darker red under the pointer"
        status: pass
      - kind: automated_ui
        ref: "src/shared/ui/button.test.tsx#a danger button that waits has the unavailable look and no red"
        status: pass
    human_judgment: false
  - id: D6
    description: "An outlined compact button is 36 px high with 13 px text on the surface color, and an unavailable one looks different"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/ui/button.test.tsx#an outlined compact button is 36 px high with 13 px text on the surface color"
        status: pass
      - kind: automated_ui
        ref: "src/shared/ui/button.test.tsx#a button that waits does not look like the same button at rest, in every variant"
        status: pass
    human_judgment: false
  - id: D7
    description: "A page title of 200 characters with no space breaks inside its box"
    requirement: LIB-01
    verification:
      - kind: automated_ui
        ref: "src/shared/ui/page-title.test.tsx#a title of 200 characters with no space breaks inside its box"
        status: pass
    human_judgment: false

# Metrics
duration: 13min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 03: Library texts and shared parts Summary

**All 131 texts of the library in English and Spanish behind typed keys, a select field on the frame of the text field,
a red button for a delete, and a clipped text for screen readers**

## Performance

- **Duration:** 13 min
- **Started:** 2027-01-01T09:46:37Z
- **Completed:** 2027-01-01T09:59:30Z
- **Tasks:** 3
- **Files modified:** 20

## Accomplishments

- The namespace `library` holds 130 texts per language, and `common:header.library` is "Library" and "Biblioteca".
  A script wrote the files from the table of the design contract and compared them with it: no text differs.
- `SelectField` has the label, the lines, the ids and the look of the text field, with none of it copied.
- `ScreenReaderText` is a paragraph that takes a role, so the page can use it as its announcement region.
- `Button` has the variant `danger`; an outlined button is white at rest and grey when it is unavailable.
- A long title with no space breaks inside its box.

## Task Commits

1. **Task 1: a text of the library in the language of the user** - `07432cc` (feat)
2. **Task 2: the select field and the text for screen readers** - `59098c3` (test), `5015b50` (feat)
3. **Task 3: the red button, the outlined look and long titles** - `9d8f424` (test), `e60be0e` (feat)

RED evidence:

| Task | What failed before the change |
|------|-------------------------------|
| 1 | The two key tests: no `library` namespace, no `header.library` |
| 2 | All 9 tests, on assertions, against plain elements under the final names |
| 3 | 5 of 20 tests, on computed styles: the red look, the outlined look (two tests), the waiting look, the title |

Two tests passed before their change. The test for tags in the library texts had no text to read yet. The test of a
waiting red button passed because the rule for an unavailable button covers every variant; it guards that rule.

## Checks

| Check | Result |
|-------|--------|
| Verify command of each task | pass |
| Whole component suite, once | 65 files, 1487 tests pass |
| Type check, duplication, translations, lint and format of the changed folders | pass, 0 clones |
| Production build | pass |
| `text-field.test.tsx`, `global.css` | unchanged |

## Decisions Made

See `key-decisions` above: the form of `FieldFrame`, the look of the select through `composes`, and the changed rule of
the test of a waiting button.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] A test for the prohibition of LIB-03**
- **Found during:** Task 1
- **Issue:** The test of the link marks finds named tags only. It does not see a text that asks the translation library
  for another text or switches escaping off.
- **Fix:** One more test: no library text holds `<`, `>`, `$t(` or `{{-`.
- **Files modified:** src/frontend/user-app/src/shared/i18n/locales.test.ts
- **Committed in:** `07432cc`

**2. [Rule 1 - Outdated assertion] The test of a waiting button**
- **Found during:** Task 3
- **Issue:** The test asked that every waiting button is at least as light as at rest. The design contract makes an
  outlined button white at rest, so this cannot hold for it. The label contrast rule cannot hold for the red button: both
  looks have a contrast of about 5.6.
- **Fix:** Every variant must have another background than at rest. The lightness rule stays for filled and tonal and
  now covers danger; the label contrast rule stays for filled, tonal and outlined.
- **Files modified:** src/frontend/user-app/src/shared/ui/button.test.tsx
- **Committed in:** `9d8f424`

**Total deviations:** 2 auto-fixed (1 missing critical, 1 outdated assertion). **Impact:** none on the scope.

No file outside the plan's list was changed.

## Issues Encountered

The shared browser port was taken once by another run; the test run was repeated and passed its start.

## Known Stubs

None.

## For the owner

The wording of all new texts is a draft in both languages (`.planning/QUESTIONS.md`, entry 100).

## User Setup Required

None.

## Next Phase Readiness

- A component reads the texts with `useTranslation("library")`. `count.roles` and `count.bullets` are called without
  their ending and with `count`; the finished texts go into `delete.*` as `roles` and `bullets`.
- `SelectField` takes `<option>` children: `<SelectField label={…} error={…} value={…} onChange={…}>`.
- The announcement region is `<ScreenReaderText role="status">`. Keep it mounted and change its text.
- An action of an item is `<Button variant="outlined" size="compact">`. Without `size="compact"` it is 40 px high.
- The red button is `<Button variant="danger">`.
- The account page has its own clipped text (`.account` in `ways-in-section.module.css`) with the same rules as
  `ScreenReaderText`; it was left as it is, because the file is not in this plan.
- Plan 07 writes the lines of the app document about these parts.

---
*Phase: 04-library-core*
*Completed: 2027-01-01*

## Self-Check: PASSED
