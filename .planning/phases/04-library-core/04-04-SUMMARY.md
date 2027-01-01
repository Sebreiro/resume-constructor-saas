---
phase: 04-library-core
plan: 04
subsystem: ui
tags: [tiptap, prosemirror, formatted-text, paste, eslint, raw-html, vitest, webkit]

requires:
  - phase: 01-foundation
    provides: the shared i18n module, the lint blocks, the rule matrix and the proof runner
provides:
  - Eight editor packages pinned to 3.35.1, proved on Chromium and WebKit
  - The core of shared/formatted-text (runs, link check, schema, paste rule, canonical form, bare editor)
  - Lint rules F-39 (one module imports the editor) and F-40 (no raw HTML)
  - COMPONENT_BROWSER, which runs the component tests on another browser
affects: [04-07, 04-11, 04-19, 04-20, 04-24, phase-05, phase-07, phase-08]

actuals:
  tokens: 27278
  tasks: 3
  commits: 5
plan_head_before: c4244be9fc0b1e8c78f16a1ca4843f1839298a87
plan_head_after: 49991b6ff719260a6dc423d7e5b563db570bbbb3

tech-stack:
  added:
    - "@tiptap/core 3.35.1"
    - "@tiptap/pm 3.35.1"
    - "@tiptap/react 3.35.1"
    - "@tiptap/extension-document 3.35.1"
    - "@tiptap/extension-paragraph 3.35.1"
    - "@tiptap/extension-text 3.35.1"
    - "@tiptap/extension-bold 3.35.1"
    - "@tiptap/extensions 3.35.1"
  patterns:
    - "A formatted text is a list of runs; the document of the editor never leaves shared/formatted-text"
    - "Lint bans are constants, and banRules builds the lists of each block from them"

key-files:
  created:
    - src/frontend/user-app/src/shared/formatted-text/index.ts
    - src/frontend/user-app/src/shared/formatted-text/text-run.ts
    - src/frontend/user-app/src/shared/formatted-text/safe-link.ts
    - src/frontend/user-app/src/shared/formatted-text/editor-schema.ts
    - src/frontend/user-app/src/shared/formatted-text/run-document.ts
    - src/frontend/user-app/src/shared/formatted-text/join-blocks.ts
    - src/frontend/user-app/src/shared/formatted-text/canonical-runs.ts
    - src/frontend/user-app/src/shared/formatted-text/bare-editor.tsx
    - src/frontend/user-app/tooling/proofs/formatted-text-rules.test.ts
  modified:
    - src/frontend/user-app/package.json
    - src/frontend/user-app/pnpm-lock.yaml
    - src/frontend/user-app/vitest.config.ts
    - src/frontend/user-app/eslint.config.ts
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "The editor package is taken; the fallback to ProseMirror alone or to a plain field was not needed"
  - "A stored address that fails the link check is no link in the editor either: toDocument drops it and keeps the text"
  - "A stretch of white space keeps the marks of its first sign, as in the case table of the server"
  - "The index exports no editor part, so importing the module does not load the editor"

patterns-established:
  - "A file of src/ is in exactly one of the three ban blocks; a module with an exception repeats every other ban"

requirements-completed: [LIB-04]

coverage:
  - id: D1
    description: "The eight packages are pinned, install frozen, and pass the type check with skipLibCheck off"
    requirement: LIB-04
    verification:
      - kind: other
        ref: "pnpm install --frozen-lockfile; pnpm run check:toolchain; pnpm run typecheck"
        status: pass
    human_judgment: false
  - id: D2
    description: "The bare editor takes typed text, bold by key and undo, and adds no style element, on Chromium and WebKit"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/formatted-text/bare-editor.test.tsx#adds no style element and no style attribute to the page"
        status: pass
      - kind: automated_ui
        ref: "src/shared/formatted-text/bare-editor.test.tsx#brings a cleared text back with undo"
        status: pass
    human_judgment: false
  - id: D3
    description: "A paste gives one line with text, bold and allowed links only, and runs nothing"
    requirement: LIB-04
    verification:
      - kind: automated_ui
        ref: "src/shared/formatted-text/join-blocks.test.tsx#drops an image, a script and a handler, and runs nothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "Runs survive a document and back, and have one canonical form in the app"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "src/shared/formatted-text/canonical-runs.test.ts#gives the canonical form: neighbours with the same marks are joined"
        status: pass
      - kind: unit
        ref: "src/shared/formatted-text/run-document.test.ts#gives no empty run"
        status: pass
    human_judgment: false
  - id: D5
    description: "The case table of canonical-runs.test.ts equals the one of the server's FormattedTextTests"
    requirement: LIB-04
    verification: []
    human_judgment: true
    rationale: "The server tests were not committed when this plan was built, so the two tables have to be compared on the merged tree"
  - id: D6
    description: "Lint refuses the editor packages outside their module and raw HTML in all of src/"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "tooling/proofs/formatted-text-rules.test.ts#every spelling of raw HTML fails lint with no-restricted-syntax"
        status: pass
    human_judgment: false

duration: 18min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 04: The editor package and the core of formatted text Summary

**A closed Tiptap 3.35.1 editor of one paragraph with bold and safe links, proved on Chromium and WebKit, with its
paste rule, the canonical form of runs, and two lint rules that keep the editor in one module and raw HTML out**

## Performance

- **Duration:** 18 min
- **Started:** 2027-01-01T09:46:34Z
- **Completed:** 2027-01-01T10:05:00Z
- **Tasks:** 3
- **Files modified:** 29

## Accomplishments

- The package is proved and taken; the fallback was not needed. Its types pass with `skipLibCheck` off, it adds no
  style element and no style attribute, and the 132 tests of the module pass on Chromium and on WebKit.
- A paste becomes one line with text, bold and allowed links. A `javascript:` link, an image, a script and a handler
  leave nothing, and nothing runs.
- `toCanonicalRuns` and `haveSameText` give the app the form the server stores.
- F-39 and F-40 each have a text, a matrix row and proofs, also inside the two folders with an exception.

## Task Commits

1. **Task 1: the proof of the package with a bare editor** - `1f571c5` (feat)
2. **Task 2: the paste rule and the canonical form** - `55df8c1` (test), `a7987d5` (feat), `49991b6` (refactor)
3. **Task 3: the rules F-39 and F-40** - `4ca0988` (feat)

**RED of Task 2:** 17 of 50 tests failed, each on its planned assertion, because the canonical form was a stub and the
paste rule was not connected. The evidence check answered `RED_EVIDENCE_OK` for the target of each test file.

## Checks

| Check | Result |
|-------|--------|
| `pnpm install --frozen-lockfile`, `check:toolchain` | pass |
| `pnpm run typecheck` | pass |
| ESLint over `src`, `eslint.config.ts`, `vitest.config.ts` and the new proof | pass |
| Tests of the module | 132 of 132 on Chromium, 132 of 132 on WebKit |
| `formatted-text-rules.test.ts` and `i18n-rules.test.ts` | 12 of 12; the i18n proof has no changed line |
| `check:matrix`, `check:suppressions`, `check:file-names`, Prettier over `docs` | pass |
| Whole component suite, Chromium | 1604 of 1604 |
| `pnpm run duplication` | 0 clones |

With the package's style injection and its input rules switched on by hand, the style test and the markup test failed
as they should; both settings were put back.

## Files Created/Modified

- `src/shared/formatted-text/text-run.ts` - `TextRun`, `plainRun`, `boldRun`
- `src/shared/formatted-text/safe-link.ts` - `isSafeLink`, `isSafeWebLink`, `withScheme`
- `src/shared/formatted-text/editor-schema.ts` - the closed schema with the link mark
- `src/shared/formatted-text/run-document.ts` - `toDocument`, `toRuns`
- `src/shared/formatted-text/join-blocks.ts` - the paste rule
- `src/shared/formatted-text/canonical-runs.ts` - `toCanonicalRuns`, `haveSameText`
- `src/shared/formatted-text/bare-editor.tsx` and its CSS - the inner part of the later field
- `vitest.config.ts` - the editor packages in `optimizeDeps`, and `COMPONENT_BROWSER`
- `eslint.config.ts`, `docs/rules.md`, `docs/rule-matrix.md`, `tooling/proofs/`, `proofs/` - F-39 and F-40

## Decisions Made

- A stored address that fails the link check is dropped by `toDocument`, because the schema checks addresses only when
  it parses pasted HTML.
- `withScheme` reads `example.test:8443` as a host with a port and puts `https://` in front of it.
- The index exports no editor part. Plan 07 exports the field, loaded on demand.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] A stored unsafe address could become a link in the editor**
- **Found during:** Task 1
- **Issue:** Start content comes as JSON and skips the check of the pasted links
- **Fix:** `toDocument` checks each address with `isSafeLink`
- **Files modified:** `run-document.ts`, `run-document.test.ts`
- **Verification:** "shows a run whose address fails the check as text without a link"
- **Committed in:** `1f571c5`

**2. [Rule 3 - Blocking] The duplication check found two copies in the new tests**
- **Found during:** the checks before this summary
- **Issue:** Two test files had the same start, with the same helpers for a run
- **Fix:** `plainRun` and `boldRun` are exports of `text-run.ts`, and the tests use them. So far only tests call them
- **Files modified:** `text-run.ts`, `index.ts` and four test files of the module
- **Verification:** 0 clones, 132 of 132 tests on both engines
- **Committed in:** `49991b6`

---

**Total deviations:** 2 auto-fixed (1 missing critical, 1 blocking)
**Impact on plan:** None on the scope. No file outside the plan's list changed. `rules.md` also has one sentence about
`COMPONENT_BROWSER` under the coverage rule.

## Issues Encountered

- The shared browser port was taken a few times; each run passed after a wait.

## Known limits

- Firefox is not tested here, because it does not start on this machine. Plan 20 has that proof.
- F-40 reads names. It does not see a name built at run time, or other ways to parse HTML such as `setHTMLUnsafe`. The
  rule text says so and leaves them to review.

## For the owner

Nothing to do.

## Next Phase Readiness

- Plan 07 builds the field on `BareEditor`. Its props are `initialRuns`, `onChange`, `labelId` and `lineIds` (ids
  separated by blanks, or undefined). It gives no editor instance out yet; the buttons need one. `initialRuns` is read
  once, so "take the saved text" needs a new `key`.
- `onChange` gives the text as typed. Compare with `haveSameText`; do not compare runs directly.
- On the merged tree, compare the cases of `canonical-runs.test.ts` with `FormattedTextTests`, and those of
  `safe-link.test.ts` with `LinkAddressTests`. The canonical cases were taken from a draft of the server tests that was
  not committed yet. The link cases follow the list in plan 01, with a few more.
- LIB-04 stays open in `REQUIREMENTS.md` until the other plans that name it are done.

## Self-Check: PASSED

The created files exist, and the five commits are on this branch.

---
*Phase: 04-library-core*
*Completed: 2027-01-01*
