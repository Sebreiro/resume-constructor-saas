---
phase: 01-local-run-and-interface-languages
plan: 03
subsystem: ui
tags: [i18n, eslint, no-restricted-imports, no-restricted-syntax, rule-matrix, decision-record]

# Dependency graph
requires:
  - phase: 01-02
    provides: "The shared/i18n module and the two pinned packages i18next and react-i18next"
provides:
  - "The ESLint block user-app/i18n-imports: the translation library is banned under src/ outside src/shared/i18n/"
  - "Rule F-38: its heading in rules.md, its matrix row and its proof with a known-bad and a clean sample"
  - "Frontend decision record 0003, how interface texts are translated, linked from the app's docs index"
affects: [01-05, 01-12, 01-13, 01-14, i18n, lint-rules, rule-matrix, eslint-config]

# Actuals: chars/4 over the realized diff (git diff plan_head_before..plan_head_after)
actuals:
  tokens: 7881
  tasks: 2
  commits: 5
plan_head_before: 4c0b67f1fa0a534239107c6da0c0c442920e7bbc
plan_head_after: 70ca965538e9065742959b3b6a901232cd70c1be

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A package that one module owns is banned for the other files with a block that names the module in ignores, never with an override that turns a rule off"
    - "no-restricted-imports reads import and export declarations only; an import() call needs no-restricted-syntax beside it"
    - "A core-rule proof lists every expected problem of the known-bad sample, and the clean sample holds the same lines inside the allowed folder"

key-files:
  created:
    - src/frontend/user-app/proofs/i18n-import/known-bad/src/features/sample/translated-title.ts
    - src/frontend/user-app/proofs/i18n-import/clean/src/shared/i18n/translate.ts
    - src/frontend/user-app/tooling/proofs/i18n-rules.test.ts
    - src/frontend/user-app/docs/decisions/0003-interface-translations.md
  modified:
    - src/frontend/user-app/eslint.config.ts
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The block bans an import() call of the library too, with no-restricted-syntax: no-restricted-imports does not look at import() calls, so the plan's one rule left that form open"
  - "The known-bad sample holds three imports in one feature file (by name, by sub-path, on demand), and the clean sample holds the same three inside shared/i18n"
  - "The hand probe ran on scratch samples outside the repository through the proof runner, because the lint of a file that is not on disk stops at the type-aware parser"
  - "Record 0003 links only the import rule; it names the two text checks of later plans by what they check"

patterns-established:
  - "A later block that sets no-restricted-imports or no-restricted-syntax for files under src/ replaces the options of user-app/i18n-imports: it must carry these options too, and the proof of F-38 turns red when it does not"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "A file under src/ outside src/shared/i18n/ that imports i18next or react-i18next by name or by sub-path fails lint with no-restricted-imports; a file of src/shared/i18n/ passes; the real app passes"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "src/frontend/user-app/tooling/proofs/i18n-rules.test.ts#a file outside shared/i18n importing the translation library fails with no-restricted-imports"
        status: pass
      - kind: integration
        ref: "src/frontend/user-app/tooling/proofs/i18n-rules.test.ts#shared/i18n importing the translation library passes"
        status: pass
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm exec eslint --max-warnings 0 src eslint.config.ts tooling/proofs/i18n-rules.test.ts"
        status: pass
    human_judgment: false
  - id: D2
    description: "An import() call of the library outside src/shared/i18n/ fails lint with no-restricted-syntax, and passes inside the module"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "src/frontend/user-app/tooling/proofs/i18n-rules.test.ts#a file outside shared/i18n importing the translation library fails with no-restricted-imports"
        status: pass
      - kind: integration
        ref: "src/frontend/user-app/tooling/proofs/i18n-rules.test.ts#shared/i18n importing the translation library passes"
        status: pass
    human_judgment: false
  - id: D3
    description: "Rule F-38 has its heading in rules.md and its row in the rule matrix, and the row names the two proof titles"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run check:matrix && corepack pnpm exec prettier --check docs"
        status: pass
    human_judgment: false
  - id: D4
    description: "Record 0003 of the frontend app states how interface texts are translated, and the app's docs index links it"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run check:matrix (Status line, the three headings, the link from docs/README.md)"
        status: pass
      - kind: integration
        ref: "dotnet test ResumeConstructor.Core.ArchitectureTests --filter FullyQualifiedName~ArchitectureTests.Documentation (7 tests)"
        status: pass
    human_judgment: true
    rationale: "The checks prove the record's form and its links. No test asserts what the record says: its text was compared by hand with the code of the module, and it states decisions that the run took by default."

# Metrics
duration: 15min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 03: The import ban of the translation library Summary

**The ESLint block `user-app/i18n-imports` bans `i18next` and `react-i18next` under `src/` outside
`src/shared/i18n/`, in every import form, as rule F-38 with its proof, and record 0003 states how interface
texts are translated.**

## Performance

- **Duration:** 15 min
- **Started:** 2026-12-30T15:17:19Z
- **Completed:** 2026-12-30T15:32:00Z
- **Tasks:** 2
- **Files modified:** 8 (4 created, 4 modified)

## Accomplishments

- `eslint.config.ts` has the block `user-app/i18n-imports` after `user-app/boundaries`: files
  `src/**/*.{ts,tsx}`, `ignores` for `src/shared/i18n/**`, `no-restricted-imports` at `error` for the two
  packages by name (`paths`) and by sub-path (`patterns`), and `no-restricted-syntax` at `error` for an
  `import()` call of the same packages and sub-paths. The message points to `@/shared/i18n`.
- The real app passes the new block: only `instance.ts`, `i18n-provider.tsx` and `i18next.d.ts` import the
  library, and all three are inside the module.
- The proof `tooling/proofs/i18n-rules.test.ts` has the two tests with the titles of the plan. The known-bad
  sample is a feature file with three imports of the library, and the proof expects exactly three problems. The
  clean sample holds the same three imports in a file of `shared/i18n` and reports nothing.
- `docs/rules.md` has the heading "Only the shared i18n module imports the translation library" under "Modules
  and layers", and `docs/rule-matrix.md` has row F-38 after row F-35. Only that one line of the matrix changed.
- `docs/decisions/0003-interface-translations.md` is written and linked from the decision records list of
  `docs/README.md`, whose Structure list now names `src/shared/i18n/`.

## Task Commits

1. **Task 1: The import ban and its proof**
   - `7857ede` test: failing proof for the import ban (samples and the proof test)
   - `58933a7` feat: the block `user-app/i18n-imports` with `no-restricted-imports`
   - `2be5cbc` test: failing proof for an on-demand import of the library
   - `df7b56b` feat: `no-restricted-syntax` for an `import()` call of the library
2. **Task 2: The rule text, row F-38 and record 0003**
   - `70ca965` docs: the rule heading, the matrix row, the record and the two changes of `docs/README.md`

## The failing-test evidence

Each record was checked with `check tdd-red-evidence` and returned `RED_EVIDENCE_OK` before the implementation
of that step was written. The records are in the ignored folder `.gsd/tdd-evidence/01-03/`, which leaves with
the worktree, so this section is the lasting record.

| Step | Target test | Result of the run | Assessment |
|------|-------------|-------------------|------------|
| 1 | `i18n-rules.test.ts > a file outside shared/i18n importing the translation library fails with no-restricted-imports` | exit 1, 1 of 2 failed, `expected +0 not to be +0` | The target ran and failed on its first assertion: lint reported nothing for a feature file that imports the library. The clean control ran and passed, so the samples meet every other rule. No load or syntax fault |
| 2 | the same test, after the `import()` call was added to both samples | exit 1, 1 of 2 failed, two problems where three are expected | The target ran and failed on the planned assertion: the entry `no-restricted-syntax` for the `import()` call was missing. The clean control ran and passed |

For step 2 the TAP report is not valid TAP: the assertion prints the two lists over several lines. The check
returned `INVALID_RED` (`invalid_record`) for it. The record that passed is a second, real run of the same file
with the JUnit reporter, written fresh by that run.

## Files Created/Modified

Paths are under `src/frontend/user-app/`.

- `eslint.config.ts` - the block `user-app/i18n-imports`, the list of the two packages, the message and the
  selector of the `import()` call
- `proofs/i18n-import/known-bad/src/features/sample/translated-title.ts` - a feature file that imports the
  library by name, by sub-path and on demand
- `proofs/i18n-import/clean/src/shared/i18n/translate.ts` - the same three imports inside the module
- `tooling/proofs/i18n-rules.test.ts` - the two proofs of F-38
- `docs/rules.md` - the rule heading with its `Enforcement:` line and two sentences
- `docs/rule-matrix.md` - row F-38
- `docs/decisions/0003-interface-translations.md` - the record
- `docs/README.md` - `src/shared/i18n/` in Structure, record 0003 in the decision records list

## Decisions Made

- **An `import()` call is banned too.** See the deviation below.
- **One sample, three imports.** The known-bad file imports `i18next` by name, `react-i18next/initReactI18next`
  by sub-path and `i18next` through `import()`. The proof therefore fails when any of the three parts of the
  block is removed. The test titles stay as the plan wrote them.
- **What the record links.** Record 0003 links the heading of the import rule in `rules.md`. It describes the
  other two checks by what they check and links nothing for them, because their headings and rows do not exist
  yet.
- **The scope cell of row F-38** says that the tests under `src/` are in scope and that files outside `src/`
  (the tool configs, `tooling/`, `e2e/`) are not. `tooling/vitest-browser-setup.ts` uses the module's exports
  and does not import the library.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The plan's one rule did not report an on-demand import**
- **Found during:** Task 1, in the hand probe after the first implementation commit
- **Issue:** `no-restricted-imports` reads `import` and `export … from` declarations only. A feature file with
  `await import("i18next")` passed lint, so the prohibition "no file outside `src/shared/i18n/` imports the
  library" did not hold, and the mitigation of threat T-01-31 had a way around it.
- **Fix:** The same block sets `no-restricted-syntax` at `error` with one selector: an `import()` call whose
  path is one of the two packages or a sub-path of one. Both samples gained an `import()` call, and the proof
  expects a third problem. No rule of the config set `no-restricted-syntax` before, so nothing was replaced.
- **Files modified:** `eslint.config.ts`, the two samples, `tooling/proofs/i18n-rules.test.ts`
- **Verification:** the proof (2 of 2 pass), the probes of the table below, lint of the real app (exit 0)
- **Committed in:** `2be5cbc` (failing proof), `df7b56b` (the rule)

**2. [Rule 3 - Blocking] The hand probe of the plan cannot run as written**
- **Found during:** Task 1
- **Issue:** `eslint --stdin --stdin-filename src/features/probe/probe.ts` stops with a parsing error: the
  type-aware parser refuses a file that is not on disk ("was not found by the project service"). It reports no
  rule at all.
- **Fix:** The probes were written as scratch sample folders outside the repository and run through
  `runLintMessages` of `tooling/proof-runner.ts`, which lints them with a byte copy of the real config. Nothing
  was written into the worktree for them.
- **Files modified:** none
- **Verification:** the table below

---

**Total deviations:** 2 auto-fixed (1 missing critical, 1 blocking).
**Impact on plan:** The block has one rule more than the plan names, in the same block and guarded by the same
proof. If the owner wants only the plan's rule, commits `2be5cbc` and `df7b56b` are reverted together and the
words about `import()` leave the rule text and the matrix row.

## Verification Results

Run in `src/frontend/user-app`, after the last commit of the plan:

| Check | Result |
|-------|--------|
| `corepack pnpm exec eslint --max-warnings 0 src eslint.config.ts tooling/proofs/i18n-rules.test.ts` (Task 1) | exit 0 |
| `vitest run --project tooling tooling/proofs/i18n-rules.test.ts` | 2 tests passed, on this Windows machine |
| `corepack pnpm run check:matrix && corepack pnpm exec prettier --check docs` (Task 2) | exit 0 |
| `prettier --check` on `eslint.config.ts`, the proof test and the samples | clean |
| `tsc -p tsconfig.node.json --noEmit` (the config and the proof test) | exit 0 |
| `pnpm run check:suppressions` (rule F-22: no rule off or warn beyond the recorded exemptions) | exit 0 |
| `pnpm run check:file-names` | exit 0 |
| The documentation tests of the backend architecture tests, by filter (links, records, the docs index) | 7 passed |

The hand probes, each one file linted with the real config:

| Probe | File | Reported |
|-------|------|----------|
| `import { t } from "i18next"` | `src/features/probe/probe.ts` | `no-restricted-imports` |
| `import … from "react-i18next/initReactI18next"` | `src/features/probe/probe.ts` | `no-restricted-imports` |
| `import type { TFunction } from "i18next"` | `src/app/probe.ts` | `no-restricted-imports` |
| `export { useTranslation } from "react-i18next"` | `src/shared/ui/probe.ts` | `no-restricted-imports` |
| `import { t } from "i18next"` in a test file | `src/features/probe/probe.test.ts` | `no-restricted-imports` |
| `await import("i18next")` | `src/features/probe/probe.ts` | `no-restricted-syntax` |
| `await import("react-i18next/initReactI18next")` | `src/features/probe/probe.ts` | `no-restricted-syntax` |
| `import { t } from "i18next"` | `src/shared/i18n/probe.ts` | nothing |
| `await import("react-i18next")` | `src/shared/i18n/probe.ts` | nothing |
| `import { z } from "zod"` and `await import("zod")` | `src/features/probe/probe.ts` | nothing |

Acceptance criteria: `user-app/i18n-imports` is in `eslint.config.ts` once; the block uses `ignores` for
`src/shared/i18n/**` and the only `off` of the config is the recorded one for `no-restricted-exports`;
`id="f-38"` is in the matrix once; the heading is in `rules.md` once; `docs/README.md` names the record; the
record has its `Status:` line and the headings Context, Decision and Consequences.

Not run here, by the rules of this run: `pnpm check`, `pnpm check:full`, the whole tooling project, the whole
backend solution's tests and the e2e suite.

## Issues Encountered

- **The proof runs on Windows.** The plan expected that a proof of this kind may not run here. `runLint` links
  `node_modules` as a junction, which needs no Developer Mode, so the two proofs ran and passed locally.
- **What the rule does not see.** An `import()` whose path is not a plain string (a template literal or a
  variable) is not reported; no static rule can read a path that is built at run time. Files outside `src/` are
  outside the block by the plan's choice.
- **Later blocks.** In a flat config the last block that sets a rule for a file wins with its options. A later
  block that sets `no-restricted-imports` or `no-restricted-syntax` for files under `src/` would silently
  replace the options of this block. The proof of F-38 turns red in that case; the plans that add blocks to
  `eslint.config.ts` should know it.
- **Places where other plans of this phase write next to this plan's lines:** the row after F-35 in
  `rule-matrix.md` (rows F-36 and F-37), the decision records list of `docs/README.md` (record 0002), the
  section "Modules and layers" of `rules.md` and the blocks after `user-app/boundaries` in `eslint.config.ts`.
  A merge may ask for the order of these lines.

## Known Stubs

None.

## For the owner

- Record 0003 writes down choices that the run took by default: one neutral Spanish with the informal "tú", and
  the language kept out of the address. Read it once; a later record changes what does not fit.
- Record 0003 names two checks that later plans of this phase build (a text outside the translation files, and
  a text missing in one language). Until those plans are merged the record is ahead of the code on these two
  sentences.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 14 adds its block to `eslint.config.ts` after `user-app/i18n-imports` or beside it; it does not need
  `no-restricted-imports` or `no-restricted-syntax`, and must keep this block's options if it ever sets them.
- Plans 05 and 14 add rows F-37 and F-36 to the matrix between F-35 and F-38, and may then link their headings
  from record 0003's "Checks" paragraph if a link is wanted there.
- Plan 12 imports the module only through `@/shared/i18n`; a direct import of the library in the app shell or
  in the start screen now fails lint.

## Self-Check: PASSED

- The four created files and the four modified files of "key-files" exist on disk and are in the diff from the
  plan's base.
- The five commits `7857ede`, `58933a7`, `2be5cbc`, `df7b56b`, `70ca965` are on this branch, and
  `git rev-list --count` from the plan's base gives 5.
- The working tree was clean after the last task commit. STATE.md, ROADMAP.md and REQUIREMENTS.md were not
  changed.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
