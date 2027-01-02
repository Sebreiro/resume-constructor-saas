---
phase: 04-library-core
plan: 07
subsystem: ui
tags: [formatted-text, tiptap, react, lazy-loading, accessibility, link, vitest, webkit]

requires:
  - phase: 04-library-core
    provides: the core of shared/formatted-text (04-04), shared/forms and the new parts of shared/ui (04-03), the library texts (04-02)
provides:
  - FormattedText, which shows runs as text, strong and safe links
  - FormattedTextField, the bullet field with Bold, Link, the link part, the error line and the hint line
  - loadFormattedTextEditor, which loads the code of the editor before a form opens
  - Record 0004 of the app, the structure lines of the new shared parts, and a corrected row F-14
affects: [04-11, 04-15, 04-17, 04-19, 04-20, phase-05, phase-08]

actuals:
  tokens: 109674
  tasks: 3
  commits: 4
plan_head_before: 9e47b3bef6e6aae55ab8b4effbdaa76d3edf31a7
plan_head_after: 497c54fb14669534030c5ccb7df7909791b6eb2f

tech-stack:
  added: []
  patterns:
    - "A heavy part is a file of its own behind React.lazy, with a load function a page calls first"
    - "A field gives its form a handle (focus, settleLink) and no editor object"

key-files:
  created:
    - src/frontend/user-app/src/shared/formatted-text/formatted-text.tsx
    - src/frontend/user-app/src/shared/formatted-text/formatted-text-field.tsx
    - src/frontend/user-app/src/shared/formatted-text/formatted-text-editor.tsx
    - src/frontend/user-app/src/shared/formatted-text/link-part.tsx
    - src/frontend/user-app/docs/decisions/0004-formatted-text.md
  modified:
    - src/frontend/user-app/src/shared/formatted-text/bare-editor.tsx
    - src/frontend/user-app/src/shared/formatted-text/index.ts
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "Link works on the whole link when the cursor or the selection is inside one, else on the selected words without the blanks around them"
  - "The field tells its form about a typed link address that is not set (onLinkTyped), so the form counts as changed"
  - "The field has its own label, error line and hint line, because the frame of shared/ui stays inside that module"

patterns-established:
  - "A form calls settleLink() of each formatted text field before it checks its fields for a save"

requirements-completed: [LIB-04]

coverage:
  - id: D1
    description: "Runs are shown as text, strong and links in a new tab; an address that fails the check is plain text"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/formatted-text/formatted-text.test.tsx#opens a link in a new tab without giving the page to it"
        status: pass
    human_judgment: false
  - id: D2
    description: "The bullet field: names, lines, height, Bold, Enter, Tab and focus, on Chromium and WebKit"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/formatted-text/formatted-text-field.test.tsx#keeps the selection after a press on Bold"
        status: pass
      - kind: automated_ui
        ref: "src/shared/formatted-text/formatted-text-field.test.tsx#has an area of at least 96 px that grows with its text"
        status: pass
    human_judgment: false
  - id: D3
    description: "The link part sets, changes and removes a link, shows its errors, and settles before a save"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/formatted-text/link-part.test.tsx#sets a typed address when the form is saved"
        status: pass
    human_judgment: false
  - id: D4
    description: "The editor is a file of its own, and the start of the app and the display load none of it"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/formatted-text/formatted-text.test.tsx#loads no editor code"
        status: pass
      - kind: other
        ref: "pnpm run build with a temporary import in the app shell, then a search of dist/assets"
        status: pass
    human_judgment: false
  - id: D5
    description: "The app documents say where formatted text lives and why"
    verification:
      - kind: other
        ref: "pnpm run check:matrix; prettier --check docs; ArchitectureTests.Documentation"
        status: pass
    human_judgment: false

duration: 40min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 07: Showing and writing a bullet Summary

**A bullet is shown as text, bold words and safe links, and written in a field with Bold, Link and a link part, whose
editor is a 323 kB file the start of the app does not load**

## Performance

- **Duration:** 40 min
- **Started:** 2027-01-01T10:11:32Z
- **Completed:** 2027-01-01T10:51:15Z
- **Tasks:** 3
- **Files modified:** 14

## Accomplishments

- `FormattedText` shows runs as React elements and checks each address again before it makes a link.
- `FormattedTextField` has the label, the two buttons, the area, the link part, the error line and the hint line.
- The link part follows its words while the user types elsewhere, and a form can settle it before a save.
- Record 0004 is written and linked, and row F-14 names the shared request hooks.

## Task Commits

1. **Task 1: show a formatted text** - `d6960bb` (feat)
2. **Task 2: the bullet field and the link part** - `4774ecd` (test), `2115a21` (feat)
3. **Task 3: the record, the structure section and row F-14** - `497c54f` (docs)

## Checks

| Check | Result |
|---|---|
| `vitest run --project component src/shared/formatted-text`, Chromium | 215 of 215 passed |
| The same with `COMPONENT_BROWSER=webkit` | 215 of 215 passed |
| `vitest run --project component`, once before this summary | 1712 of 1712 passed, 75 files |
| `pnpm run typecheck`, ESLint on the module, `pnpm run check:translations` | passed |
| `pnpm run duplication` | 0 clones |
| `pnpm run build` | passed |
| `pnpm run check:matrix`, `prettier --check docs` | passed |
| `ArchitectureTests.Documentation` | 7 of 7 passed |

After the last full run on both browsers, only the place of two mock declarations in `formatted-text-field.test.tsx`
changed. That file passed again on Chromium, also in the whole run, and was not run again on WebKit.

**The separate file.** No page uses the field yet, so the normal build leaves the module out and proves nothing. For
the proof an import was put into `src/app/main.tsx` for one build and taken out again. That build gave
`formatted-text-editor-*.js` (323 kB, 100 kB with gzip), which holds the ProseMirror code. The start file and the file
it shares with the editor hold none. Plan 20 or the first page with the field can repeat it on a normal build.

## RED and GREEN of Task 2

- RED: 50 of 57 tests failed against stand-ins. The evidence check first answered `INVALID_RED` because it could not
  read the test report. The RED commit was already made then, and the implementation was copied in. The stand-ins were
  put back, and both target tests gave `RED_EVIDENCE_OK` before the work went on.
- GREEN: some tests changed after the RED commit, and none asks for less of the field:
  - They select words from the end of the text. For 200 ms after it took focus, ProseMirror undoes a move of the
    cursor to the start of the text, and a test types faster than that.
  - The test of the growing area fills the text in one step, and the test of the long paste compares the length of
    the text. WebKit was too slow for 1,500 single keys.
  - One expected text moved ("See now" in place of "Now: See"), and repeated steps became one helper.

## Files Created/Modified

All in `src/frontend/user-app/src/shared/formatted-text/`, beside the three documents:

- `formatted-text.tsx`, `.module.css`, `.test.tsx` - the display
- `formatted-text-field.tsx`, `.module.css`, `.test.tsx` - the field, and the loading of the editor
- `formatted-text-editor.tsx` - the buttons around the area, and the handle
- `link-part.tsx`, `.test.tsx` - the address field of a link
- `bare-editor.tsx` - Enter, the invalid state, and a place for parts that need the editor
- `index.ts` - exports the display, the field and the load function

`bare-editor.test.tsx` is in the plan's list and needed no change: the field tests cover the new props.

## Decisions Made

- A selection inside one link means the whole link, so a link is never cut in two by accident.
- A press on "Link" while the part is open starts it again for the words selected now.
- The error line of the link stands under its address field.
- `settleLink()` moves no focus when it closes the part, because the form decides what comes next.
- The limit of 1,000 characters of an address stands in `link-part.tsx` and is not exported.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The field broke when it loaded the editor itself**
- **Found during:** Task 2
- **Issue:** Without `loadFormattedTextEditor` before, the package destroyed the editor of the first render before it
  was on the page, and then gave no editor for a moment. Reading the area failed.
- **Fix:** `BareEditor` shows its parts only with an editor, and the area is empty for a destroyed one.
- **Files modified:** `bare-editor.tsx`, `formatted-text-editor.tsx`
- **Commit:** `2115a21`

**2. [Rule 2 - Missing] Two props beyond the plan's list**
- **Found during:** Task 2
- **Issue:** The UI contract counts a typed link address as a changed form, and `useErrorLines` needs the element of
  the area.
- **Fix:** `onLinkTyped` and `areaRef`
- **Files modified:** `formatted-text-editor.tsx`, `formatted-text-field.tsx`
- **Commit:** `2115a21`

**Total:** 2. No file outside the plan's list was committed.

## Issues Encountered

- One test run of this plan hung on default time-outs and held the shared browser port for some minutes. It was ended
  by its own process id.
- Row F-14 grew, so the formatter aligned the whole table of `rule-matrix.md` again. Only that row has other words. A
  branch that changes another row will conflict there.
- `actuals.tokens` is the whole diff. Without the aligned table it is about 19,000.

## Known limits

- Firefox was not tested, because it does not start on this machine. Record 0004 says the browser tests in CI prove
  it; that holds once plan 20 has added them.
- Bold was tested with the pointer and the keyboard, not with touch events.

## For the owner

Nothing to do.

## Next Phase Readiness

- **Plans 15, 17 and 19 (pages and forms):** call `loadFormattedTextEditor()` before a form can open. Call
  `settleLink()` before the checks of a save, and stop the save when it answers `false`. `initialRuns` is read once, so
  other runs need a new `key`. Compare with `haveSameText`, not run by run.
- **Plan 11:** it needs its own limit of 1,000 characters for the address of a contact link.
- **Plan 20 (browser tests):** a test that moves the cursor to the start of the text in the first 200 ms after a click
  loses that move. Start from the end of the text.
- LIB-04 stays open in `REQUIREMENTS.md`: the ready check lists it as blocked by other plans.

## Self-Check: PASSED

The created files exist, and the four commits are on this branch.

---
*Phase: 04-library-core*
*Completed: 2027-01-01*
