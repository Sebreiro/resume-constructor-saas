---
phase: 01-local-run-and-interface-languages
plan: 14
subsystem: frontend-tooling
tags: [eslint, typescript-eslint, rule-tester, i18n, i18next, rule-matrix, decision-record, tsconfig]

# Dependency graph
requires:
  - phase: 01-local-run-and-interface-languages
    provides: "Plan 12: the start screen and the page header take every text from the translation files; plan 13: the sample screen is gone; plan 05: rule F-37 and the section 'Interface texts' of rules.md; plan 03: the shared i18n module, rule F-38 and frontend record 0003"
provides:
  - "The local lint rule local/no-literal-text: screen text written in a component fails pnpm run lint with a message that points to the translation files"
  - "The ESLint block user-app/literal-text: production .tsx files under src/, test files left out"
  - "Rule text 'Screen text lives in the translation files', matrix row F-36 and exemption row FX-33"
  - "Rule F-21, its matrix row and frontend record 0003 name FX-33 as the one test-only exception"
  - "The samples proofs/literal-text/ and two proofs in tooling/proofs/i18n-rules.test.ts"
  - "Translation keys are type-checked in test files: tsconfig.test.json includes src/**/*.d.ts"
affects: [01-15, frontend-lint, frontend-docs, rule-matrix, every later screen]

# Actuals: chars/4 over the changed lines of the realized diff (36088 characters in 15 paths; four of the
# changed lines are rows of the rule matrix, each several thousand characters long, and 210 of them are the
# item lines of the two body-length samples)
actuals:
  tokens: 9022
  tasks: 2
  commits: 4
plan_head_before: 385c170af2d64ee79b4be764867689e3eac108d9
plan_head_after: 5246b401f83e5c699bcaaef55390fe818ba53009

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A local lint rule that needs no type information reads the syntax tree only and is tested with a rule tester that has no project service"
    - "A rule that leaves test files out does it with the ignores of its own block, and the ignore is an exemption row whose id the scope cells of the rule and of F-21 name"
    - "A clean lint sample that imports a module of the app brings a stand-in for that module in its own tree"

key-files:
  created:
    - src/frontend/user-app/tooling/eslint-rules/no-literal-text.ts
    - src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts
    - src/frontend/user-app/proofs/literal-text/known-bad/src/features/sample/literal-title.tsx
    - src/frontend/user-app/proofs/literal-text/clean/src/features/sample/translated-title.tsx
    - src/frontend/user-app/proofs/literal-text/clean/src/shared/i18n/index.ts
  modified:
    - src/frontend/user-app/tooling/eslint-rules/create-rule.ts
    - src/frontend/user-app/tooling/eslint-rules/index.ts
    - src/frontend/user-app/eslint.config.ts
    - src/frontend/user-app/tooling/proofs/i18n-rules.test.ts
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md
    - src/frontend/user-app/docs/decisions/0003-interface-translations.md
    - src/frontend/user-app/proofs/body-length/clean/src/shared/sample/long-panel.tsx
    - src/frontend/user-app/proofs/body-length/known-bad/src/shared/sample/long-panel.tsx
    - src/frontend/user-app/tsconfig.test.json

key-decisions:
  - "A template literal as the value of a text attribute is reported like a string literal, so backticks are no way around the rule"
  - "The letter test reads the decoded text: an HTML entity in JSX text and an escape sequence in a template literal count as their character, not as the letters of their spelling"
  - "The rule reports a literal only where it is the whole child or the whole attribute value; a literal inside a larger expression such as a conditional is left to review, and the rule text says so"
  - "The exact text of exemption FX-33 is the test-file ignore of the block, \"src/**/*.test.tsx\", which appears nowhere else in eslint.config.ts"
  - "The new rule heading stands before 'Every language has every text' in the section 'Interface texts', so the two rules read in the order of their ids"

patterns-established:
  - "A new local rule: the rule file, its rule tester cases, its entry in the plugin and in the headings map, its block, its samples, its two proofs, its heading, its row and its exemption rows, in one change"
  - "A rule that turns on for .tsx files is checked against every .tsx proof sample, because each lint proof lints its sample with the real config"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "The rule local/no-literal-text reports JSX text with a letter, a string or template literal used directly as a JSX child, and a string or template literal as the value of the nine text attributes, written with or without braces; each report names the kind of place and points to the translation files"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#JSX text that holds a letter is reported"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#a string literal used as a JSX child is reported"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#a template literal used as a JSX child is reported"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#a string literal as the value of a text attribute is reported, with or without braces"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#a template literal as the value of a text attribute is reported"
        status: pass
    human_judgment: false
  - id: D2
    description: "The rule leaves alone a call of the translation function, text with no letter, the other attributes, an identifier or a member expression, and a literal outside JSX"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#a call of the translation function as a child or as an attribute value passes"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#JSX text made of spaces, digits or punctuation only passes"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#a string or template literal child with no letter passes"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#a string value of an attribute that holds no screen text passes"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#an identifier or a member expression as a child or as an attribute value passes"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts#a string literal outside JSX, or inside an expression of a child, is not screen text for the rule"
        status: pass
    human_judgment: false
  - id: D3
    description: "The rule is on for production .tsx files under src/: the known-bad sample fails the lint with local/no-literal-text twice, the clean sample passes, the whole app passes pnpm run lint, and a scratch literal in the start screen fails it"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "src/frontend/user-app/tooling/proofs/i18n-rules.test.ts#a component with a literal title and a literal aria-label fails lint with local/no-literal-text"
        status: pass
      - kind: integration
        ref: "src/frontend/user-app/tooling/proofs/i18n-rules.test.ts#a component that reads its title and its aria-label by their keys passes lint"
        status: pass
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run lint && corepack pnpm run check:matrix"
        status: pass
    human_judgment: false
  - id: D4
    description: "The rule, its limits and its one exemption are written down: the heading in rules.md, matrix row F-36, exemption row FX-33, and rule F-21 with its row and record 0003 naming FX-33 as the one test-only exception"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run check:matrix (passes; with row FX-33 removed it fails for F-21 and F-36)"
        status: pass
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run format:check"
        status: pass
    human_judgment: true
    rationale: "The checks prove that the rows, the links and the proof titles exist. Whether the rule text, the amended sentence of F-21 and the statement in record 0003 say the right thing is a reading by a person"
  - id: D5
    description: "A wrong translation key in a test file fails pnpm run typecheck: tsconfig.test.json includes src/**/*.d.ts, so the key typing of src/shared/i18n/i18next.d.ts is part of the test program"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run typecheck (passes; with a scratch wrong key in src/shared/i18n/instance.test.tsx it fails with TS2345, and without the include the same key passes)"
        status: pass
    human_judgment: false

# Metrics
duration: 18min
completed: 2026-12-30
status: complete
---

# Phase 01 Plan 14: The lint rule for screen text Summary

**A local ESLint rule, `local/no-literal-text`, fails the lint when a production component holds screen text as JSX
text, as a literal child or as the value of a text attribute, with its samples, proofs, rule text, matrix row F-36
and the one test-only exemption FX-33 that rule F-21 and record 0003 now name.**

## Performance

- **Duration:** 18 min
- **Started:** 2026-12-30T18:53:20Z
- **Completed:** 2026-12-30T19:11:00Z
- **Tasks:** 2, and one extra task given by the run
- **Files modified:** 15 (5 created, 10 modified)

## Accomplishments

- Screen text written in a production component fails `pnpm run lint`. The rule reports three places: JSX text
  with a letter; a string literal or a template literal used directly as a JSX child; and a string literal or a
  template literal as the value of `aria-label`, `aria-description`, `aria-placeholder`, `aria-roledescription`,
  `aria-valuetext`, `title`, `alt`, `placeholder` and `label`. Each message names the kind of place and says the text
  belongs in a translation file under `src/shared/i18n/locales/`.
- The app was already clean: `pnpm run lint` passed with the rule on and no text had to move.
- The rule is proven twice: by 11 rule tester tests, and by a known-bad and a clean sample that are linted with the
  real config.
- The rule's doc says what it cannot see: a text that reaches the screen through a constant, a prop, a function
  result or a larger expression is checked in review.
- Test files are outside the rule, as exemption FX-33. Rule F-21 ("Tests follow every production lint rule") names
  it as its one test-only exception in its sentence, in its matrix row and in frontend record 0003, so no rule text
  is false.
- `check:matrix` guards the exemption: with row FX-33 removed it fails with "F-21: names FX-33, which has no
  exemption row" and the same for F-36. This was run once and the row was restored.
- A wrong translation key in a test file now fails the type check.

## Task Commits

Each task was committed atomically:

1. **Task 1: The lint rule `no-literal-text`** - `b9a7112` (test, RED), `d7fa32e` (feat, GREEN)
2. **Task 2: Turn the rule on for production files, with its samples, text and rows, and name its exemption in
   rule F-21** - `b353a6b` (feat)
3. **Extra task of the run: translation keys are type-checked in test files** - `5246b40` (fix)

**Plan metadata:** the commit that adds this file (docs: complete plan)

## TDD: Task 1

- **RED** (`b9a7112`): the rule tester file with 11 tests, and the rule file with its messages and no visitor, so the
  test file loads and the reported cases fail on their assertion. The 5 tests of reported places failed with
  "Should have 1 error but had 0"; the 6 tests of places that are not reported passed. The evidence check
  (`check tdd-red-evidence`) answered `RED_EVIDENCE_OK`, reason `target_test_failed`, for the target
  `tooling/eslint-rules/no-literal-text.test.ts#JSX text that holds a letter is reported` (11 tests, 6 pass, 5 fail).
  Semantic assessment: the target ran and failed on the planned assertion; no load, syntax or fixture failure.
  The TAP reports of the same run were refused as malformed, because the rule tester's assertion message spans
  lines inside the report's YAML block; the accepted record is a rerun of the same target with the JUnit reporter.
- **GREEN** (`d7fa32e`): the three visitors (`JSXText`, `JSXExpressionContainer`, `JSXAttribute`), the registration
  in the plugin and the heading anchor. All 11 tests pass.
- **REFACTOR:** none was needed.

## Files Created/Modified

- `src/frontend/user-app/tooling/eslint-rules/no-literal-text.ts` - the rule: type `problem`, no options, three
  messages (`literalText`, `literalChild`, `literalAttribute`)
- `src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts` - the rule tester cases, 11 tests
- `src/frontend/user-app/tooling/eslint-rules/index.ts` - the rule in the plugin, and the plugin's doc comment
- `src/frontend/user-app/tooling/eslint-rules/create-rule.ts` - the heading anchor of the rule's docs address
- `src/frontend/user-app/eslint.config.ts` - the block `user-app/literal-text`
- `src/frontend/user-app/proofs/literal-text/known-bad/src/features/sample/literal-title.tsx` - a title with a
  literal text and a literal `aria-label`
- `src/frontend/user-app/proofs/literal-text/clean/src/features/sample/translated-title.tsx` - the same title read by
  keys through the translation hook
- `src/frontend/user-app/proofs/literal-text/clean/src/shared/i18n/index.ts` - a stand-in for the hook, so the clean
  sample's import resolves in the lint copy
- `src/frontend/user-app/tooling/proofs/i18n-rules.test.ts` - two proofs: the known-bad sample is reported, the
  clean sample passes
- `src/frontend/user-app/docs/rules.md` - the heading "Screen text lives in the translation files" and the amended
  sentence of F-21
- `src/frontend/user-app/docs/rule-matrix.md` - row F-36 between F-35 and F-37, row FX-33, the amended row F-21 and
  the paragraph under "Exemptions"; no other row was re-padded
- `src/frontend/user-app/docs/decisions/0003-interface-translations.md` - the statement about the one test-only
  exception, in the "Checks" item; the status line is unchanged
- `src/frontend/user-app/proofs/body-length/{clean,known-bad}/src/shared/sample/long-panel.tsx` - the item lines
  hold no literal text (see the deviations)
- `src/frontend/user-app/tsconfig.test.json` - `src/**/*.d.ts` in `include`

## Decisions Made

- **A template literal in a text attribute is reported.** The plan names the string literal value of the nine
  attributes. A template literal with a letter in the same place is screen text too, so the rule reports it with the
  same message, and a rule tester test covers it.
- **The letter test reads the decoded text.** `&nbsp;` in JSX text and a line break escape in a template literal
  hold no letter for the rule. The rule tester has a case for each.
- **A literal inside a larger expression is left to review.** `{isMine ? "My resumes" : "Resumes"}` is not
  reported: the plan limits the rule to a literal used directly as a child. The rule text and the matrix row name
  this limit beside the constant, the prop and the function result.
- **The block ignores the generated folder as well as the test files**, as the plan says. The folder holds no
  `.tsx` file and ESLint does not lint it at all (FX-05), so this ignore changes no result; the scope cell of F-36
  says so.
- **The exact text of FX-33 is `"src/**/*.test.tsx"`.** It fits the column of the exemption table and appears only
  in the new block, so the matrix check fails when the ignore is renamed or removed.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The body-length samples held literal item text and their two proofs turned red**

- **Found during:** Task 2, after the block was added
- **Issue:** `proofs/body-length/clean` and `known-bad` listed their items as `<li>Item 1</li>` and so on. Each lint
  proof lints its sample with the real config, so the new rule reported 52 and 53 extra problems and the proofs
  "a component body of 61 lines with JSX fails lint with local/max-body-lines" and "a component body of 60 lines
  with JSX passes lint" failed. They would have failed in CI.
- **Fix:** each item line reads `<li>{title} 1</li>`: the text after the expression holds no letter. The number of
  lines of each body is unchanged (60 and 61), so the samples still prove their own rule.
- **Files modified:** `proofs/body-length/clean/src/shared/sample/long-panel.tsx`,
  `proofs/body-length/known-bad/src/shared/sample/long-panel.tsx`
- **Verification:** `tooling/proofs/function-rules.test.ts` passes, 4 of 4
- **Committed in:** `b353a6b`

**2. [Rule 3 - Blocking] The clean sample needs a stand-in for the shared i18n module**

- **Found during:** Task 2
- **Issue:** the clean sample imports `useTranslation` from `@/shared/i18n`, and a lint copy holds only the files of
  the sample, so the import would not resolve and the type-aware rules would report it.
- **Fix:** `proofs/literal-text/clean/src/shared/i18n/index.ts`, a stand-in hook, as the boundaries samples bring
  stand-ins of their own. It calls `useCallback`, because a function named `use…` that calls no hook fails
  `@eslint-react/no-unnecessary-use-prefix`.
- **Files modified:** the new file
- **Verification:** the clean proof passes with no diagnostic
- **Committed in:** `b353a6b`

**3. [Rule 2 - Missing check] A template literal as the value of a text attribute**

- **Found during:** Task 1
- **Issue:** with string literals only, `` aria-label={`Your name`} `` would pass the rule.
- **Fix:** the attribute visitor treats a template literal like a string literal; one rule tester test covers it.
- **Files modified:** `tooling/eslint-rules/no-literal-text.ts`, `tooling/eslint-rules/no-literal-text.test.ts`
- **Committed in:** `b9a7112` (test), `d7fa32e` (rule)

### Extra task given by the run

**4. Translation keys are type-checked in test files**

- **Issue:** `tsconfig.test.json` did not include `src/**/*.d.ts`, so `src/shared/i18n/i18next.d.ts` was outside the
  test program and a wrong key in a test file passed the type check.
- **Fix:** `src/**/*.d.ts` is in the `include` of `tsconfig.test.json`.
- **What it revealed:** nothing. `corepack pnpm run typecheck` passes; no test file held a wrong key, and no type
  was loosened.
- **Verification:** a scratch wrong key in `src/shared/i18n/instance.test.tsx` fails `tsc -p tsconfig.test.json` with
  TS2345 with the include and passes without it; the scratch line was removed. `pnpm run lint`, `format:check` and
  the proofs that copy `tsconfig.test.json` (`lint-rules`, `type-rules`, `i18n-rules`) pass.
- **Committed in:** `5246b40`

---

**Total deviations:** 3 auto-fixed (1 bug, 1 blocking, 1 missing check) and 1 extra task given by the run.
**Impact on plan:** the body-length fix was needed to keep two existing proofs green; the other two are small and
inside the plan's own files. No check was weakened.

## Verification Run

- Task 1: `corepack pnpm exec vitest run --project tooling tooling/eslint-rules/no-literal-text.test.ts`: 11 passed.
  `corepack pnpm exec eslint --max-warnings 0 tooling/eslint-rules`: exit 0.
- Task 2: `corepack pnpm run lint && corepack pnpm run check:matrix`: exit 0, "Rule matrix check passed".
  `corepack pnpm run format:check`: exit 0. The six counts of the acceptance criteria hold (each 1).
- The scratch literal: a literal title and a literal `title` attribute added to `src/features/start/start-screen.tsx`
  made `corepack pnpm exec eslint src/features/start` fail with `local/no-literal-text` twice; the file was restored.
- `tooling/proofs/i18n-rules.test.ts`: 4 passed on this machine, the two proofs of F-38 included. The lint proofs
  start here, because they link `node_modules` as a junction.
- `corepack pnpm run typecheck`: exit 0.

## Issues Encountered

- **One proof outside this plan failed in a run of `tooling/proofs` on this machine and was not looked into.**
  After the config change the whole folder `tooling/proofs` was run once, to see which lint proofs the new block
  touches. `tooling/proofs/coverage-gate.test.ts::a source file no test imports drops the component coverage below
  the lines threshold and fails the run` failed: the child run ended with exit code 0. This plan changes no file
  that the proof reads (no source file, no test and no Vitest config), and the proof was not run on the commit
  before this plan, so it is not known whether it fails there too or only on Windows. The second test of that file
  passed. It is left for the full run at the end of the phase and for CI on Linux.
- The other failures of that run are the ones `docs/workflow/verification.md` names for Windows: the three tests of
  `tooling/proofs/lockfile.test.ts` (`spawnSync pnpm ENOENT`) and four `generate:check` tests of
  `tooling/proofs/pipeline-checks.test.ts` (`EPERM` on a symbolic link).
- That run of `tooling/proofs` also ran the component tests twice, through the coverage proof. It started no
  server on ports 5080 or 5173.

## Known Stubs

None. `proofs/literal-text/clean/src/shared/i18n/index.ts` is a stand-in inside a proof sample, by design; ESLint
does not lint `proofs/` in the normal run and no production code imports it.

## For the owner

- The wording of the new rule text, of the amended sentence of F-21 and of the statement in record 0003 is a draft
  to read.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Every later screen is under the rule from its first line: a text goes into both languages' files and is read by
  its key. A text that a test asserts stays a literal in the test.
- A new `.tsx` proof sample must hold no literal screen text unless it is a sample of this rule.
- The scope cell of row F-02 in the rule matrix is the widest of its column (503 characters), so it was not
  changed. It still reads true: the declaration files under `src/` are now in both the app project and the test
  project.

## Self-Check: PASSED

- The five created files exist on disk.
- The commits `b9a7112`, `d7fa32e`, `b353a6b` and `5246b40` are ancestors of HEAD.
- The RED commit (`test(01-14)`) precedes the GREEN commit (`feat(01-14)`).

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
