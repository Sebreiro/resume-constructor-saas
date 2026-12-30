---
phase: 01-local-run-and-interface-languages
plan: 05
subsystem: testing
tags: [i18n, translations, node-check, vitest, rule-matrix, typescript]

# Dependency graph
requires:
  - phase: 01-02
    provides: "The translation files under src/shared/i18n/locales/<language>/<namespace>.json, English as the source language"
  - phase: 01-03
    provides: "Rule F-38 in rules.md and rule-matrix.md, which row F-37 sits before"
provides:
  - "checkTranslations(root) in tooling/check-translations.ts: one message per gap between the languages"
  - "The package script check:translations, part of check:static right after check:file-names"
  - "Known-bad and clean translation samples under proofs/translations/"
  - "The rule 'Every language has every text' in the new section 'Interface texts' of rules.md, and matrix row F-37"
affects: [01-12, 01-13, 01-14, 01-15, i18n, translation-files, rule-matrix, check-static]

# Actuals: chars/4 over the realized diff (git diff plan_head_before..plan_head_after), the scale plan 02 used.
# About 28,000 of the 43,710 characters are the unchanged matrix rows that git prints around the one new row.
actuals:
  tokens: 10928
  tasks: 2
  commits: 3
plan_head_before: 52d07a443a68ca1faf2e05b159c8b563103782fc
plan_head_after: 02fc8b931c66d4cf9a73f3ac415b8dd65915943b

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A Node check is an exported pure function that returns its messages, plus a script entry that prints them and sets the exit code"
    - "A check that reads only files is proved by calling its function on the samples, with no child process; the script entry is proved by starting node itself"
    - "A test builds a small translation tree in the temp folder when a case needs a tree the samples do not hold"

key-files:
  created:
    - src/frontend/user-app/tooling/check-translations.ts
    - src/frontend/user-app/tooling/check-translations.test.ts
    - src/frontend/user-app/proofs/translations/known-bad/src/shared/i18n/locales/en/common.json
    - src/frontend/user-app/proofs/translations/known-bad/src/shared/i18n/locales/en/start.json
    - src/frontend/user-app/proofs/translations/known-bad/src/shared/i18n/locales/es/common.json
    - src/frontend/user-app/proofs/translations/clean/src/shared/i18n/locales/en/common.json
    - src/frontend/user-app/proofs/translations/clean/src/shared/i18n/locales/es/common.json
  modified:
    - src/frontend/user-app/package.json
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "The check reads the folders on disk, not the tracked files of git: every folder under locales/ is a language, and every *.json file in it, at any depth, is a translation file"
  - "A message starts with the path of the file to change: a key that English lacks is reported on the English file"
  - "A file that cannot be read as a JSON object is reported once and compared no further, so one broken file does not give a message per key"
  - "Placeholders are compared by name: {{count}} and {{ count, number }} are the same placeholder"
  - "An empty text is reported once, as empty, and not again for its placeholders"

patterns-established:
  - "Translation samples copy the app's layout: proofs/translations/<sample>/src/shared/i18n/locales/<language>/<namespace>.json"
  - "The rules of the interface texts live in the section 'Interface texts' of rules.md"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "checkTranslations reports, with the file and the dotted key, a translation file or a key that one language has and the other lacks, an empty or whitespace-only text, and a text with other placeholders than the English text"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#a translation file missing in one language is reported with the path of the missing file"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#a key missing in one language is reported with its file and key, in both directions"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#an empty or whitespace-only text is reported with its file and key"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#a text with other placeholders than the English text is reported with its file, its key and both sets"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#the known-bad sample gives one message per defect and no other message"
        status: pass
    human_judgment: false
  - id: D2
    description: "An input the check cannot compare fails instead of passing: no language folder, no English folder, an English folder with no translation file, a file that is not a JSON object, a value that is not a text"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#a folder with no language folder or with no English folder is reported instead of passing"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#a file that is not a JSON object of texts is reported with its path and compared no further"
        status: pass
    human_judgment: false
  - id: D3
    description: "The check passes on the clean sample and on the translation files of the real app, and the script ends with exit code 1 on a gap and 0 otherwise"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#the clean sample gives no message"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#the real app gives no message"
        status: pass
      - kind: integration
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#the script prints every message of the known-bad sample and ends with exit code 1"
        status: pass
      - kind: integration
        ref: "src/frontend/user-app/tooling/check-translations.test.ts#the script prints the passed line for the real app and ends with exit code 0"
        status: pass
    human_judgment: false
  - id: D4
    description: "check:static names check:translations right after check:file-names, and the rule has its text in rules.md and row F-37 in rule-matrix.md with the tests of the check as its proofs"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run check:translations && corepack pnpm run check:matrix"
        status: pass
      - kind: other
        ref: "grep -c \"check:translations\" src/frontend/user-app/package.json gives 2; grep -c 'id=\"f-37\"' src/frontend/user-app/docs/rule-matrix.md gives 1"
        status: pass
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run format:check"
        status: pass
    human_judgment: false

# Metrics
duration: 12min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 05: The translation check Summary

**A Node check, `pnpm run check:translations`, that fails `check:static` when the interface languages differ: a
missing file, a missing key, an empty text or other placeholders, each reported with its file and its dotted key.**

## Performance

- **Duration:** 12 min
- **Started:** 2026-12-30T15:41:05Z
- **Completed:** 2026-12-30T15:53:00Z
- **Tasks:** 2
- **Files modified:** 10 (7 created, 3 modified)

## Accomplishments

- `checkTranslations(root)` reads every `*.json` file under `src/shared/i18n/locales/<language>/` of the folder it
  is given, with English (`en`) as the reference, and returns one message per problem. It needs no child process
  and no package.
- It reports: a translation file that one language has and the other lacks (with the path of the missing file); a
  key that one language has and the other lacks, in both directions; an empty or whitespace-only text; a text whose
  `{{name}}` placeholders differ from the English text of its key, with both sets. A nested object counts as dotted
  keys (`actions.close`).
- An input it cannot compare fails instead of passing: no language folder, no English folder, an English folder
  with no translation file, a file that is not a JSON object, and a value that is not a text.
- The script entry prints the messages and `Translation check failed with N problem(s).` with exit code 1, or one
  line that starts with `Translation check passed` with exit code 0. Its optional argument is the folder to check.
- `check:static` runs `check:translations` right after `check:file-names`, so `pnpm check` and the CI `static` job
  fail on a text that is missing in one language.
- `rules.md` has the new section "Interface texts" with the rule "Every language has every text", and
  `rule-matrix.md` has row F-37 between F-35 and F-38. The row names the eleven tests of the check as its proofs.
  The row added one line to the matrix: no column grew, so no other row changed.

## Task Commits

1. **Task 1: The translation check, with its known-bad and clean samples**
   - `b666d41` test: failing tests for the translation check, with the two samples
   - `c81b647` feat: the check and its script entry
2. **Task 2: Run the check on every `pnpm check`, with its rule text and row F-37**
   - `02fc8b9` feat: the script `check:translations` in `check:static`, the rule text and row F-37

## The failing-test evidence

The record was checked with `check tdd-red-evidence` and returned `RED_EVIDENCE_OK` before the implementation was
written. The records are in the ignored folder `.gsd/tdd-evidence/01-05/`, which leaves with the worktree, so this
section is the lasting record.

| Task | Target test | Result of the run | Assessment |
|------|-------------|-------------------|------------|
| 1 | `tooling/check-translations.test.ts > a key missing in one language is reported with its file and key, in both directions` | exit 1, `expected [ Array(1) ] to include 'src/shared/i18n/locales/es/common.jso…'` | The target ran and failed on its planned assertion against a signature-only `checkTranslations` that returned one fixed message. No load, syntax or fixture fault |

- In the full run of the file all 11 tests failed, each on its own assertion (the fixed message of the
  signature-only function made the two "gives no message" tests fail too, and the script printed nothing).
- The report of that full run is not valid TAP: a failed `toEqual` prints its expected and actual lists over several
  lines. The check returned `INVALID_RED` (`invalid_record`) for it. The record that passed is a second, real run of
  the same file with `-t "<target test>"`, where the ten other tests are reported as skipped.
- Order: the accepted verdict came first, the commit `b666d41` second, the implementation third.

## Files Created/Modified

- `src/frontend/user-app/tooling/check-translations.ts` - `checkTranslations` and the script entry
- `src/frontend/user-app/tooling/check-translations.test.ts` - 11 tests: the samples, small trees in the temp
  folder, the real app and the script
- `src/frontend/user-app/proofs/translations/known-bad/` - one tree with every defect: `start.json` in English
  only, `actions.close` missing in Spanish, `actions.open` missing in English, an empty and a whitespace-only
  Spanish text, and `{{nombre}}` where English has `{{name}}`
- `src/frontend/user-app/proofs/translations/clean/` - two small matching files, with a nested key and a placeholder
- `src/frontend/user-app/package.json` - the script `check:translations`, named in `check:static`
- `src/frontend/user-app/docs/rules.md` - the section "Interface texts" with the rule
- `src/frontend/user-app/docs/rule-matrix.md` - row F-37

## Decisions Made

- **Folders on disk, not tracked files.** The plan says the function needs no child process, so it lists the
  folders itself and does not ask git. Every folder under `locales/` is a language. A file that is on disk and not
  yet committed is checked too.
- **The message names the file to change.** A key that Spanish lacks is reported on the Spanish file, and a key
  that English lacks is reported on the English file; each message also names the file that has the key.
- **One message for a file that cannot be read.** A file that is not valid JSON, or not an object, gets one message
  and is compared no further.
- **Placeholders by name.** `{{count}}`, `{{ count }}`, `{{- count}}` and `{{count, number}}` are the same
  placeholder. The sets are compared, so the order in the text does not matter.
- **The order of the messages is fixed:** the English files first, then each other language by name, each file by
  name: the file's own texts, the keys it lacks, the keys English lacks, the placeholders.
- **The level of row F-37 is "Node check"**, as the plan says; its proofs are tooling tests, as in row F-13.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] Inputs the behaviour list does not name are reported instead of passing or throwing**
- **Found during:** Task 1, while writing the tests
- **Issue:** With only the six behaviours, a translation file that is not valid JSON would end the check with a
  stack trace and no message, a value that is a number, a list or `null` would count as a text, and an English
  folder with no translation file would pass. The pattern notes of the phase say that an empty input is a failure,
  never a pass.
- **Fix:** Four more messages: `the file is not valid JSON`, `the file does not hold an object of texts`,
  `the value of "<key>" is not a text`, and `the English folder holds no translation file`.
- **Files modified:** `tooling/check-translations.ts`, `tooling/check-translations.test.ts`
- **Verification:** the tests "a file that is not a JSON object of texts is reported with its path and compared no
  further" and "a folder with no language folder or with no English folder is reported instead of passing"
- **Committed in:** `b666d41` (tests), `c81b647` (check)

**2. [Rule 2 - Missing critical] The script entry has its own two tests**
- **Found during:** Task 1
- **Issue:** `check:static` depends on the exit code of the script, and a test of the pure function alone does not
  prove it.
- **Fix:** Two tests start `node tooling/check-translations.ts` itself, once on the known-bad sample (exit code 1,
  every message printed) and once on the real app (the passed line, exit code 0). They start `node` directly, with
  no shell and no symbolic link, so they also pass on Windows.
- **Files modified:** `tooling/check-translations.test.ts`
- **Committed in:** `b666d41`

---

**Total deviations:** 2 auto-fixed (2 missing critical).
**Impact on plan:** No file outside the plan's list changed, and no package was added. The test file holds 11
tests: one for each of the first five lines of the behaviour list, two for the sixth line (the clean sample, the
real app), and four more (the exact list of the known-bad sample, the unreadable inputs, the two script tests).

## Verification Results

Run in `src/frontend/user-app`, after the last commit of the plan:

| Check | Result |
|-------|--------|
| `corepack pnpm exec vitest run --project tooling tooling/check-translations.test.ts` | 1 file, 11 tests passed |
| `node tooling/check-translations.ts proofs/translations/known-bad` | exit 1, 6 messages |
| `node tooling/check-translations.ts proofs/translations/clean` | exit 0 |
| `node tooling/check-translations.ts` | exit 0 |
| `corepack pnpm exec eslint --max-warnings 0 tooling/check-translations.ts tooling/check-translations.test.ts` | exit 0 |
| `corepack pnpm run check:translations && corepack pnpm run check:matrix` | exit 0 |
| `grep -c "check:translations" package.json` | 2 |
| `grep -c 'id="f-37"' docs/rule-matrix.md` | 1 |
| `corepack pnpm run format:check` | exit 0 |
| `tsc -p tsconfig.node.json --noEmit` (the project of `tooling/`) | exit 0 |
| `corepack pnpm run check:file-names`, `check:suppressions` | exit 0 |
| `vitest run --project tooling tooling/rule-matrix.test.ts` | passed |
| Scratch proof on a copy of the real texts, outside the repository: `request.tryAgain` removed from Spanish and `{{traceId}}` renamed | exit 1, both reported with file and key; the copy was deleted |

Not run here, by the rules of this run: `pnpm run check:static` as a whole, `pnpm check`, `pnpm check:full`, the
other tooling tests and the e2e suite. That `check:static` runs the new script is read from `package.json`; the
whole chain runs once, by the caller, at the end of the phase.

## Issues Encountered

- **TAP report of the failing run.** See "The failing-test evidence" above.
- **Plural forms.** The check does not know the plural forms of a language. i18next writes them as key endings
  (`_one`, `_other`), and Spanish has one more form (`_many`) than English, so the first text with a count would
  be reported as a key that English lacks. No text uses plural forms today. The scope cell of row F-37 states the
  limit; the phase that adds the first counted text extends the check together with the rule.
- **Values at a call.** The check compares the placeholders of the texts. It cannot see whether a call passes a
  value for each placeholder (pitfall 9 of the research); a component test of a text with a placeholder covers that.
- `pnpm` printed the two notices that plan 02 already lists (agent skills awaiting approval, an unmet peer range
  of `typescript`). This plan did not cause them.

## Known Stubs

None. The signature-only version of `check-translations.ts` existed only in the failing-test commit `b666d41` and
was replaced in `c81b647`.

## For the owner

Nothing from this plan: it needs no account, key, text or judgement of a look.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 12 adds the `start` namespace: `locales/en/start.json` and `locales/es/start.json` with the same keys and
  placeholders, or `check:translations` fails.
- Plan 14 adds rule F-36 to the section "Interface texts" of `rules.md` and its row between F-35 and F-37.
- Plan 15 can name the heading "Every language has every text" (F-37) as it stands.
- A new interface language is a new folder under `locales/`: the check compares it with English with no change.

## Self-Check: PASSED

- The seven created files exist on disk, and the three modified files hold the change.
- The commits `b666d41`, `c81b647` and `02fc8b9` are ancestors of HEAD; `git rev-list --count` from the plan's base
  gives 3. The failing-test commit comes before the two `feat` commits.
- Every acceptance criterion of both tasks and both verify commands were run again after the last commit.
- STATE.md, ROADMAP.md and REQUIREMENTS.md were not changed.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
