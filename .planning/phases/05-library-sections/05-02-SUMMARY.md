---
phase: 05-library-sections
plan: 02
subsystem: i18n
tags: [i18n, library, privacy-policy, consent, settings]

requires:
  - phase: 04-library-core
    provides: "The library texts, the privacy policy that names the library, and the version name 2027-01-draft"
provides:
  - "118 new texts per language for the seven further sections of the library (249 keys in all)"
  - "General sentences for a parent that is gone, the hint of a formatted text and too many parts"
  - "Draft privacy policy that names the seven new kinds of data, as version 2027-01-draft-2 in app and backend"
affects: [05-library-sections, launch]

actuals:
  tokens: 11883
  tasks: 3
  commits: 5
plan_head_before: cf4706c9b38a942ed256e6c3758d0df35b84f8c3
plan_head_after: 71a9542681b9adc065fb0b88f9c4c1a80083f5c2

tech-stack:
  added: []
  patterns: []

key-files:
  created: []
  modified:
    - src/frontend/user-app/src/shared/i18n/locales/en/library.json
    - src/frontend/user-app/src/shared/i18n/locales/es/library.json
    - src/frontend/user-app/src/shared/i18n/locales/en/legal.json
    - src/frontend/user-app/src/shared/i18n/locales/es/legal.json
    - src/frontend/user-app/src/shared/i18n/locales.test.ts
    - src/frontend/user-app/src/shared/legal/document-versions.ts
    - src/frontend/user-app/src/features/legal/legal-screens.test.tsx
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json

key-decisions:
  - "The privacy policy version is 2027-01-draft-2; the terms keep 2026-12-draft"
  - "The group sections stands after load, the groups of the new kinds after bullet, and hint after field"

patterns-established: []

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "The library has 249 texts in each language, with the same keys and the same placeholders"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales.test.ts#the library namespace holds the keys of the design contract"
        status: pass
      - kind: other
        ref: "pnpm run check:translations"
        status: pass
    human_judgment: false
  - id: D2
    description: "A form whose parent is gone, the hint of a formatted text and the error for too many parts name no bullet, job or role"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/bullet-form.test.tsx#keeps the text when the role is gone"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/formatted-text/formatted-text-field.test.tsx#names the area by its label and describes it by the error line and the hint line"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/library/library-texts.test.ts#tells a bullet that is too long from one that is too mixed"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/library-two-tabs.spec.ts#a bullet for a role and a role for a job that the other tab deleted keep their text until Cancel"
        status: pass
    human_judgment: false
  - id: D3
    description: "The privacy policy names the seven new kinds of data in both languages and shows the version 2027-01-draft-2"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#the privacy policy states each fact about the library in both languages"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#the privacy policy shows its version"
        status: pass
    human_judgment: false
  - id: D4
    description: "A sign-up with the new version is accepted, and app and backend hold the same name"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/document-versions.test.ts#the app names the document versions of the backend settings"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_EarlierPrivacyVersion_Returns409DocumentsChanged"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#a visitor signs up and is told to open the e-mail"
        status: pass
    human_judgment: false
  - id: D5
    description: "The longer paragraph of the policy wraps at 320 px and inside the column of 560 px"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page has no horizontal scroll bar at 320 px and is 560 px wide in a wide window"
        status: pass
    human_judgment: false
  - id: D6
    description: "The words of the drafts, and that no text promises what a resume prints for a level"
    verification: []
    human_judgment: true
    rationale: "The quality of the wording and the absence of a promise are judgements over the texts"

duration: 13min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 02: The texts of the library sections and the privacy policy Summary

**118 new English and Spanish texts for the seven further sections of the library, three sentences made general, and a draft privacy policy that names the new data under the version `2027-01-draft-2`**

## Performance

- **Duration:** 13 min
- **Started:** 2027-01-02T00:15:26Z
- **Completed:** 2027-01-02T00:28:00Z
- **Tasks:** 3
- **Files modified:** 22

## Accomplishments

- Both `library.json` files hold 249 texts: rows 245 to 362 of the design contract were added and rows 183, 219 and 232 changed.
- The policy names summaries, education, skills, languages, projects, certifications and own sections (row 71).
- The new version name stands in the app, the backend setting, its document and every test that pins it.

## Task Commits

1. **Task 1: a sign-up accepts the new version of the privacy policy** - `788c428` (feat)
2. **Task 2: three sentences become general** - `0f8b82b` (test, failing first), `aa93ebf` (feat)
3. **Task 3: the 118 new texts** - `bec2e69` (test, failing first), `71a9542` (feat)

What failed before each change, each on its planned assertion:

- Task 1: the facts of the library and the version of the policy (2 tests). The test of the facts stops at the first
  fact it misses, so the seven new ones were not each seen failing.
- Task 2: 23 tests that quote one of the three sentences.
- Task 3: the list of the library keys, 249 expected and 131 found.

## How the texts were compared with the design contract

A script wrote the texts from the table, so none was typed by hand. A second script with its own way of reading the
table compared every cell with the two files: 242 texts equal (121 rows in two languages), 0 differences. It also
found that:

- every other text of Phase 4 is unchanged;
- the placeholders and the order of the keys are the same in both languages;
- `fieldError.yearMissing` quotes `month.none`, and `hint.level` names `level.native`, in both languages.

Row 71 was replaced from the table in the same way. The table carries no no-break characters, so the files have none.

The texts of `level` and `hint.level` were read once against "what a resume prints is settled later": they name levels
and how to choose one, and promise no printed form.

## Checks

| Check | Result |
|-------|--------|
| Backend build, Release | 0 warnings, 0 errors |
| `HostSettingsTests` and the sign-up tests | 125 passed |
| ArchitectureTests | 36 passed |
| `tooling/document-versions.test.ts` | 1 passed |
| `e2e/sign-up.spec.ts`, Chromium and WebKit | 14 passed |
| `e2e/library-two-tabs.spec.ts`, Chromium and WebKit | 30 passed |
| All component tests, after the last edit | 2808 passed |
| Type check, lint, translations, matrix, formatting, suppressions, file names | passed |
| Duplication | 0 clones |
| The old version name and the old sentence under `src` and `docs` | not found |

The two specs ran before the 118 texts were added; no code reads those yet, so the specs were not repeated.

## Decisions Made

- `sections` stands after `load`, because it names the page's navigation. The groups of the new kinds stand after
  `bullet`, then `skill`, `ownItem` and `level`; `hint` stands after `field`. New keys of an existing group stand at its end.

## Deviations from Plan

None that changes the result. The comment of `TestAccounts.PrivacyVersion` was corrected with its value, because it
lists the reasons for a newer policy.

## Issues Encountered

None.

## Known Limits

- `PostSignUp_EarlierPrivacyVersion_Returns409DocumentsChanged` sends `2026-12-draft`, not `2027-01-draft`, the name
  this plan replaced. The backend compares the whole name exactly, so the latter is refused too, but no test sends it.
  `SignUpRulesTests.cs` is outside the plan's list.
- No test quotes the Spanish hint or the Spanish error for too many parts. The comparison above covers their words.

## For the owner

- Read the 118 new texts and the changed sentences, in English and in Spanish. They are drafts and can be changed in
  the translation files alone.
- Row 339 reads "Delete education entry", while every other red button says "Delete the …". It was kept as the
  contract has it.

## Next Phase Readiness

- No later plan of this phase has to open a translation file.
- This plan delivers only the texts of LIB-05 to LIB-11. Other plans of the phase share these requirements, so
  `REQUIREMENTS.md` was not changed.

## Self-Check: PASSED

The changed files exist, the five commits are on the branch, and every acceptance criterion was checked again after the
last edit.
