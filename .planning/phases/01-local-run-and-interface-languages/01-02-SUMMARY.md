---
phase: 01-local-run-and-interface-languages
plan: 02
subsystem: ui
tags: [i18n, i18next, react-i18next, react, typescript, vitest, localstorage]

# Dependency graph
requires: []
provides:
  - "The shared/i18n module: initI18n, I18nProvider, useTranslation, languages, setLanguage, LanguageSwitcher"
  - "Bundled and typed English and Spanish texts of the common namespace (nine keys)"
  - "detectLanguage: the saved choice, else the first browser language the app has, else English"
  - "The saved choice in localStorage under resume-constructor.language"
  - "Component test setup that starts the texts in English and puts English back after each test"
affects: [01-03, 01-05, 01-12, 01-14, i18n, start-screen, page-header, lint-rules, translation-check]

# Actuals: chars/4 over the realized diff (git diff plan_head_before..plan_head_after, lockfile included)
actuals:
  tokens: 7758
  tasks: 3
  commits: 7
plan_head_before: ed29e1550ca031fd8b02a4e333563ee2f9355011
plan_head_after: c53393ec4ec8dd1feb42e6672c30088389a52e42

# Tech tracking
tech-stack:
  added: ["i18next 27.2.10", "react-i18next 18.0.3", "html-parse-stringify 4.0.1 (transitive)"]
  patterns:
    - "Only shared/i18n imports the translation library; other modules use the exports of its index.ts"
    - "Texts are JSON files under locales/<language>/<namespace>.json, imported statically and typed from English"
    - "A component test wraps what it renders in I18nProvider; the setup file starts and resets the language"

key-files:
  created:
    - src/frontend/user-app/src/shared/i18n/index.ts
    - src/frontend/user-app/src/shared/i18n/resources.ts
    - src/frontend/user-app/src/shared/i18n/i18next.d.ts
    - src/frontend/user-app/src/shared/i18n/detect-language.ts
    - src/frontend/user-app/src/shared/i18n/instance.ts
    - src/frontend/user-app/src/shared/i18n/i18n-provider.tsx
    - src/frontend/user-app/src/shared/i18n/language-switcher.tsx
    - src/frontend/user-app/src/shared/i18n/language-switcher.module.css
    - src/frontend/user-app/src/shared/i18n/locales/en/common.json
    - src/frontend/user-app/src/shared/i18n/locales/es/common.json
    - src/frontend/user-app/src/shared/i18n/detect-language.test.ts
    - src/frontend/user-app/src/shared/i18n/instance.test.tsx
    - src/frontend/user-app/src/shared/i18n/language-switcher.test.tsx
  modified:
    - src/frontend/user-app/package.json
    - src/frontend/user-app/pnpm-lock.yaml
    - src/frontend/user-app/vitest.config.ts
    - src/frontend/user-app/tooling/vitest-browser-setup.ts

key-decisions:
  - "useTranslation is the module's own hook: it returns the typed t and the active language code, and does not hand out the library instance"
  - "initI18n called again resolves the language again and switches to it without saving; the first call starts the instance"
  - "The storage key and the instance stay inside the module; index.ts exports only the API of the plan's table plus the Language type"
  - "The namespaces passed to the library are read from the English resources, so a later namespace needs no change in instance.ts"

patterns-established:
  - "Storage access goes through one try/catch helper, so a blocked read or write never raises"
  - "The lang attribute follows the instance's languageChanged event, and is also set once after the start"
  - "Language names are data: each option of the select reads language.name from its own language's file"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "i18next 27.2.10 and react-i18next 18.0.3 pinned exactly; English and Spanish common texts bundled and typed, so a key missing in Spanish or a wrong key at a call fails the type check"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run typecheck"
        status: pass
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm install --frozen-lockfile"
        status: pass
      - kind: manual_procedural
        ref: "scratch proofs: a key removed from es/common.json fails tsc in resources.ts (TS2322); t(\"request.missing\") fails tsc at the call (TS2345); both scratch changes removed"
        status: pass
    human_judgment: false
  - id: D2
    description: "The first language of a visit: the saved choice, else the first browser language the app has (a region tag counts as its language), else English"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/detect-language.test.ts (10 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "One translation instance: the start resolves the language, a switch changes rendered texts at once, saves the choice, sets the lang attribute and leaves the address alone; storage that throws is ignored"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "src/frontend/user-app/src/shared/i18n/instance.test.tsx (8 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The language select: one label and one native select, options English and Español in a fixed order with their own lang attributes, shows the active language and switches at once"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "src/frontend/user-app/src/shared/i18n/language-switcher.test.tsx (6 tests)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The look of the language select: label 13 px in --muted to the left, select 40 px high with a 1 px --line-strong border, 6 px radius, --blue border on hover"
    requirement: "I18N-01"
    verification: []
    human_judgment: true
    rationale: "The UI contract says no test asserts the pixels of a native select, and the select is on no page until the page header of plan 12. It was looked at once in a scratch render in Chromium, in both languages."

# Metrics
duration: 21min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 02: The shared i18n module Summary

**A `shared/i18n` module on i18next 27.2.10 and react-i18next 18.0.3: typed, bundled English and Spanish texts,
first-visit detection, a saved choice in localStorage, and a labelled native language select.**

## Performance

- **Duration:** 21 min
- **Started:** 2026-12-30T14:54:12Z
- **Completed:** 2026-12-30T15:15:00Z
- **Tasks:** 3
- **Files modified:** 17 (13 created, 4 modified)

## Accomplishments

- The two packages are pinned exactly. The lockfile gained two importer entries and three packages (the two
  pins and the transitive `html-parse-stringify` 4.0.1), as the research predicted. No loader package and no
  detector package was added.
- `locales/en/common.json` and `locales/es/common.json` hold the same nine keys. `resources.ts` types every
  language against the English shape, and `i18next.d.ts` types the keys at each call.
- `detectLanguage(savedLanguage, browserLanguages)` is a pure function with ten tests.
- `initI18n` starts one instance, `setLanguage` switches and saves, `I18nProvider` and `useTranslation` give
  components the texts, and the `lang` attribute of the page follows every change. The address is never read or
  written.
- `LanguageSwitcher` is a native `select` with a visible label. Each option shows the name from its own
  language's file and carries its code in `lang`.
- Every component test now starts with the English texts: `tooling/vitest-browser-setup.ts` starts the module
  before all tests and puts English back after each test. No render helper file exists.

## Task Commits

Each task ran as a failing-test commit followed by an implementation commit:

1. **Task 1: The pinned packages, the typed texts and the detection function**
   - `c917af8` test: failing tests for the first-language detection
   - `95e77de` feat: pin the library, bundle typed texts, detect the first language
2. **Task 2: The one instance, the saved choice and the provider**
   - `ccbbd0b` test: failing tests for the instance and the saved choice
   - `26956f5` feat: one instance, the saved choice, the provider, the hook, `index.ts`, the test setup
3. **Task 3: The language select**
   - `1beb0de` test: failing tests for the language select
   - `bebf36b` feat: the language select and its export
   - `c53393e` refactor: remove repeated lines from the two component test files

## The failing-test evidence

Each record was checked with `check tdd-red-evidence` and returned `RED_EVIDENCE_OK` before any implementation
of that task was written. The records were kept in the ignored folder `.gsd/tdd-evidence/01-02/`, which leaves
with the worktree, so this section is the lasting record.

| Task | Target test | Result of the run | Assessment |
|------|-------------|-------------------|------------|
| 1 | `detect-language.test.ts > a Spanish region tag before English gives Spanish` | exit 1, 10 of 10 failed, `expected '' to be 'es'` | Every test ran and failed on its own assertion against a signature-only function that returned an empty string. No load or syntax fault |
| 2 | `instance.test.tsx > a saved value that is not an interface language falls back to the browser list` | exit 1, `expected 'en' to be 'es'` | The target ran and failed on the planned assertion: the `lang` attribute stayed `en` |
| 3 | `language-switcher.test.tsx > the switcher is one label and one native select, with no listbox of its own` | exit 1, `expected  to have a length of 1 but got +0` | The target ran and failed on the planned assertion: the signature-only component rendered nothing |

Two things to know about tasks 2 and 3:

- The full run of each file failed in every test (8 of 8 and 6 of 6), but its report is not valid TAP: a failed
  browser locator prints a multi-line message with the page's HTML. The check returned `INVALID_RED`
  (`invalid_record`) for the full report of task 2. The record that passed is a second, real run of the same file
  with `-t "<target test>"`, where the other tests are reported as skipped.
- For task 2 the commit `ccbbd0b` was made in the same command that first ran the check, so it exists from a
  moment before the accepted verdict. The accepted record was produced next, and the implementation was written
  only after it. For task 3 the verdict came first and the commit second.

## Files Created/Modified

- `src/frontend/user-app/package.json`, `pnpm-lock.yaml` - the two exact pins
- `src/frontend/user-app/vitest.config.ts` - both packages pre-bundled for the component tests
- `src/frontend/user-app/tooling/vitest-browser-setup.ts` - starts the texts in English, resets after each test
- `src/shared/i18n/locales/en/common.json`, `locales/es/common.json` - the shared texts
- `src/shared/i18n/resources.ts` - `languages`, `Language`, `fallbackLanguage`, `defaultNamespace`, `resources`
- `src/shared/i18n/i18next.d.ts` - the key types of the library, from the English resources
- `src/shared/i18n/detect-language.ts` - the pure detection function
- `src/shared/i18n/instance.ts` - the instance, `initI18n`, `setLanguage`, `currentLanguage`, the storage key
- `src/shared/i18n/i18n-provider.tsx` - `I18nProvider` and the typed `useTranslation`
- `src/shared/i18n/language-switcher.tsx`, `language-switcher.module.css` - the select
- `src/shared/i18n/index.ts` - the module's public API
- `src/shared/i18n/*.test.ts(x)` - 24 component tests in three files

(Paths from `src/shared/` on are under `src/frontend/user-app/`.)

## Decisions Made

- **The hook.** `useTranslation(namespace?)` returns `{ t, language }`. It wraps the library's hook, so the
  library instance never reaches a feature, and `language` is the active code that the select needs. `t` keeps
  the library's key types.
- **A second `initI18n` call.** The first call starts the instance. A later call resolves the language again
  (the passed one, else the saved choice and the browser list) and switches to it without saving. The test setup
  uses this to put English back, and the tests use it to prove that the saved choice survives a new start.
- **What stays inside the module.** The storage key, the instance and `currentLanguage` are not exported from
  `index.ts`. `index.ts` exports `initI18n`, `I18nProvider`, `useTranslation`, `languages`, `setLanguage`,
  `LanguageSwitcher`, and the types `Language` and `I18nProviderProps`.
- **Namespaces.** `instance.ts` reads the namespace names from the English resources, so the `start` namespace
  of plan 12 is one more entry in `resources.ts` and no change in `instance.ts`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The duplication check found two clones in the new tests**
- **Found during:** Task 3, after the implementation commit
- **Issue:** `pnpm run duplication` (threshold 0) reported two clones: the storage clean-up hooks repeated in
  `instance.test.tsx` and `language-switcher.test.tsx`, and one repeated block inside `instance.test.tsx`.
- **Fix:** One helper (`startAgain`) in `instance.test.tsx`; one clean-up function and a spy restored by the
  test itself in `language-switcher.test.tsx`. No assertion changed.
- **Files modified:** the two test files
- **Verification:** the duplication check finds 0 clones; the 24 tests of the module pass
- **Committed in:** `c53393e`

---

**Total deviations:** 1 auto-fixed (1 bug in test code).
**Impact on plan:** None on the product code. Beyond the behaviour lists the tests also cover: a value with
markup is shown as text (threat T-01-05), a tag such as `est` is not Spanish, and the select starting in Spanish.

## Verification Results

Run in `src/frontend/user-app`, after the last commit of the plan:

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | exit 0 |
| `vitest run --project component src/shared/i18n` | 3 files, 24 tests passed |
| `vitest run --project component src/shared/ui src/app/app.test.tsx` (they share the changed setup file) | passed |
| `eslint --max-warnings 0 src/shared/i18n tooling/vitest-browser-setup.ts` | exit 0 |
| `prettier --check` on the changed files | clean |
| `corepack pnpm install --frozen-lockfile` with the committed lockfile | exit 0 |
| `pnpm run duplication`, `check:file-names`, `check:suppressions`, `check:toolchain` | exit 0 |
| Scratch proof: `request.tryAgain` removed from the Spanish file | `tsc` fails in `resources.ts` (TS2322); restored |
| Scratch proof: `t("request.missing")` in an app file | `tsc` fails at the call (TS2345); removed |
| Same nine keys in both files, `{{traceId}}` in `request.traceId` of both | yes |

Not run here, by the rules of this run: `pnpm check`, `pnpm check:full` and the e2e suite. Coverage of the
module in a targeted run: 100% of lines, 83% of branches (the two branches not taken are the English fallback
of `currentLanguage` before the start, and a select value outside the languages list).

## Issues Encountered

- **Keys are not type-checked in test files.** `tsconfig.test.json` lists only the test files and the setup
  file, so `i18next.d.ts` is not part of that program: a wrong key in a `*.test.tsx` file compiles (proved with
  a scratch file, then removed). App files are checked, and a test with a wrong key fails when it runs. Adding
  `src/**/*.d.ts` to the `include` of `tsconfig.test.json` would close it; that file is outside this plan, so it
  was left for the caller to decide.
- **TAP reports of failed browser locators.** See "The failing-test evidence" above.
- `pnpm` printed two notices that this plan did not cause: "Agent skills awaiting approval:
  @tanstack/react-router", and an unmet peer range of `typescript` for `@typescript-eslint` 8.56.1 packages.
  Neither comes from the two new packages.

## Known Stubs

None. The signature-only versions of `detect-language.ts`, `instance.ts`, `i18n-provider.tsx` and
`language-switcher.tsx` existed only in the failing-test commits and were replaced in the commits that follow
them.

## For the owner

- The Spanish texts are drafts from the UI contract, in one neutral Spanish with the informal "tú". The final
  wording, and the word for "resume", stay the owner's choice (open for Phase 12).
- The pins `i18next` 27.2.10 and `react-i18next` 18.0.3 are the versions older than 30 days that the research
  named (row 11 of `.planning/QUESTIONS.md`): confirm them, or move to the latest.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 03 can write the import rule F-38: the only files that import `i18next` or `react-i18next` are
  `instance.ts`, `i18n-provider.tsx` and `i18next.d.ts`, all under `src/shared/i18n/`.
- Plan 05 can check the texts: both languages have the same files, keys and placeholders today.
- Plan 12 calls `await initI18n()` in `main.tsx` before the first render, wraps the app in `I18nProvider`, puts
  `LanguageSwitcher` in the page header, and adds the `start` namespace to `resources.ts`. The app does not
  import the module yet, so the production build is unchanged by this plan.

## Self-Check: PASSED

- Every file under "key-files" exists on disk.
- The seven commits `c917af8`, `95e77de`, `ccbbd0b`, `26956f5`, `1beb0de`, `bebf36b`, `c53393e` are ancestors
  of HEAD, and `git rev-list --count` from the plan's base gives 7.
- STATE.md, ROADMAP.md and REQUIREMENTS.md were not changed.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
