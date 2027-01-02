---
phase: 06-resume-selection
plan: 04
subsystem: i18n
tags: [i18n, resumes, privacy-policy, consent, settings]

requires:
  - phase: 05-library-sections
    provides: "The 249 library texts and the privacy policy with the version name 2027-01-draft-2"
provides:
  - "The namespace resumes with 69 texts in English and Spanish"
  - "The keys common:header.resumes and library:delete.leavesResumes"
  - "Draft privacy policy that names resumes, as version 2027-01-draft-3 in app and backend"
affects: [06-resume-selection, launch]

actuals:
  tokens: 6638
  tasks: 2
  commits: 3
plan_head_before: a87b14317cd220ce5bd06dcbb90b025814a1dc65
plan_head_after: 8bd250b3f19e47dd369d440626b08ead830dbe65

tech-stack:
  added: []
  patterns: []

key-files:
  created:
    - src/frontend/user-app/src/shared/i18n/locales/en/resumes.json
    - src/frontend/user-app/src/shared/i18n/locales/es/resumes.json
    - src/frontend/user-app/src/shared/i18n/locales-resumes.test.ts
  modified:
    - src/frontend/user-app/src/shared/i18n/resources.ts
    - src/frontend/user-app/src/shared/i18n/locales.test.ts
    - src/frontend/user-app/src/shared/i18n/locales/en/common.json
    - src/frontend/user-app/src/shared/i18n/locales/es/common.json
    - src/frontend/user-app/src/shared/i18n/locales/en/library.json
    - src/frontend/user-app/src/shared/i18n/locales/es/library.json
    - src/frontend/user-app/src/shared/i18n/locales/en/legal.json
    - src/frontend/user-app/src/shared/i18n/locales/es/legal.json
    - src/frontend/user-app/src/shared/legal/document-versions.ts
    - src/frontend/user-app/src/features/legal/legal-screens.test.tsx
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json

key-decisions:
  - "The privacy policy version is 2027-01-draft-3; the terms keep 2026-12-draft"
  - "The groups of resumes.json stand in the order of the plan; the texts of rows 431 to 433 stand at the end of their groups"

patterns-established: []

requirements-completed: [RES-01, RES-02, RES-11, RES-12]

coverage:
  - id: D1
    description: "The 71 new texts are there in both languages, with the same keys and the same placeholders"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales-resumes.test.ts#the resumes namespace holds the keys of the design contract"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales.test.ts#the library namespace holds the keys of the design contract"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales.test.ts#the header texts are in the common namespace"
        status: pass
      - kind: other
        ref: "pnpm run check:translations"
        status: pass
    human_judgment: false
  - id: D2
    description: "No text of resumes.json holds a tag or a word of the code, and no Spanish one calls a resume resumen"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales-resumes.test.ts#the resume texts use the words of the screens"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales-resumes.test.ts#no resume text holds a tag or asks for another text, so a typed name inside it stays plain text"
        status: pass
    human_judgment: false
  - id: D3
    description: "The privacy policy names resumes in both languages and shows the version 2027-01-draft-3"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#the privacy policy states each fact about the library and the resumes in both languages"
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
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#a visitor signs up and is told to open the e-mail"
        status: pass
    human_judgment: false
  - id: D5
    description: "The changed paragraphs and the version name wrap at 320 px and inside the column of 560 px, in both languages"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page has no horizontal scroll bar at 320 px and is 560 px wide in a wide window"
        status: pass
    human_judgment: false
  - id: D6
    description: "The words of the drafts in English and Spanish"
    verification: []
    human_judgment: true
    rationale: "The quality of a wording and the legal check of the policy are judgements of a person"

duration: 14min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 04: The texts of the resume pages and the privacy policy Summary

**71 new English and Spanish texts for the two resume pages, and a draft privacy policy that names resumes under the version `2027-01-draft-3` in the app and the backend**

## Performance

- **Duration:** 14 min
- **Started:** 2027-01-02T10:38:54Z
- **Completed:** 2027-01-02T10:52:28Z
- **Tasks:** 2
- **Files modified:** 20

## Accomplishments

- The new file `resumes.json` holds 69 texts per language; `common` and `library` have one key more each.
- The policy says that resumes are stored, what of them, and why.
- The new version name stands in all ten places; the old one is found nowhere outside the planning files.

## Task Commits

1. **Task 1: a sign-up accepts the new version of the privacy policy** - `48340427` (feat)
2. **Task 2: the 71 new texts** - `1b55c204` (test, failing first), `8bd250b3` (feat)

What failed before each change, each on its planned assertion:

- Task 1: the facts about the library and the resumes, and the version of the policy (2 tests).
- Task 2: 6 tests: the 69 keys, the placeholders, the counted texts, the quote of "Try again", the header keys and
  the library keys. The commit registers the file while it is still empty, so the tests fail on what they expect and
  not on a missing file. The two tests that look for forbidden words and signs pass on an empty file.

## How the texts were compared with the design contract

A script wrote the texts from the table, so none was typed by hand. A second script, which reads the table in another
way, compared every cell with the files:

- 71 rows, 363 to 433 with no gap: 142 texts equal, 0 different;
- rows 71 and 73: the 4 paragraphs of the policy are the old ones with exactly the changed words of the contract, and
  the last sentence of `privacy.s1Text` is the one it was;
- no other text of `common`, `library` and `legal` changed, and the order of the keys is the same in both languages;
- no cell of the table and no new text holds a no-break character.

Rows 363, 364, 378, 395 and 431 were also read side by side with the contract, in both languages: no difference.

With `save.close` taken out of the Spanish file, the type check and the translation check both failed and named the
key. The file was put back and compared again: 142 equal.

## Checks

| Check | Result |
|-------|--------|
| Backend build, Release | 0 warnings, 0 errors |
| `HostSettingsTests` and the sign-up tests | 125 passed |
| ArchitectureTests | 36 passed |
| `tooling/document-versions.test.ts` | 1 passed |
| `e2e/sign-up.spec.ts`, Chromium and WebKit | 14 passed |
| All component tests, after the last edit | 3799 passed |
| Type check, lint of the changed folders, translations, formatting, matrix, suppressions, file names | passed |
| Duplication | 0 clones |

The browser tests ran before the 71 texts were added. No code reads those yet, so they were not repeated.

## Decisions Made

- `header.resumes` stands after `header.library`, and `delete.leavesResumes` at the end of its group.
- Nobody is asked to accept the policy again: only the two sign-up services of the backend compare the version name, and
  no code was added.

## Deviations from Plan

None that changes the result. The comment of `TestAccounts.PrivacyVersion` was corrected with its value, because it
lists the reasons for a newer policy.

## Issues Encountered

None.

## Known Limits

- `PostSignUp_EarlierPrivacyVersion_Returns409DocumentsChanged` sends `2026-12-draft`, not the name this plan
  replaced. The backend compares the whole name, so that one is refused too, but no test sends it. The file is outside
  the plan's list.

## For the owner

- Read the 71 new texts and the two changed paragraphs of the privacy policy, in English and in Spanish. They are
  drafts and can be changed in the translation files and the tests that quote them.
- The legal check of the policy is still open. Until then the product shows the drafts.

## Next Phase Readiness

- No later plan of this phase has to open a translation file.
- `src/frontend/user-app/docs/README.md` does not name the file `resumes` yet; plan 13 adds it.
- This plan delivers only the texts of RES-01, RES-02, RES-11 and RES-12. Other plans of the phase build them, so
  `REQUIREMENTS.md` was not changed.

## Self-Check: PASSED

The created files exist, the three commits are on the branch, and every acceptance criterion holds after the last edit.
