---
phase: 04-library-core
plan: 08
subsystem: legal
tags: [privacy-policy, consent, i18n, settings]

requires:
  - phase: 03
    provides: "The privacy policy with the facts about Google sign-in and the stored version name of a consent"
provides:
  - "Draft privacy policy that states, in both languages, what the library stores, why, and how long"
  - "Version name 2027-01-draft in the app's constant and in the backend setting"
affects: [04-library-core, account-deletion, launch]

actuals:
  tokens: 3840
  tasks: 2
  commits: 3
plan_head_before: 9e47b3bef6e6aae55ab8b4effbdaa76d3edf31a7
plan_head_after: ef5c93fc40b8322017f73b1e8b2de40f3e282c26

tech-stack:
  added: []
  patterns: []

key-files:
  created: []
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/TestAccounts.cs
    - src/frontend/user-app/src/shared/legal/document-versions.ts
    - src/frontend/user-app/src/api/account-calls.test.ts
    - src/frontend/user-app/src/api/http-client.test.ts
    - src/frontend/user-app/e2e/sign-up.spec.ts
    - src/frontend/user-app/src/shared/i18n/locales/en/legal.json
    - src/frontend/user-app/src/shared/i18n/locales/es/legal.json
    - src/frontend/user-app/src/features/legal/legal-screens.test.tsx

key-decisions:
  - "The privacy policy version is 2027-01-draft; the terms keep 2026-12-draft"
  - "The facts about the library are tested as a second list beside the facts about Google"

patterns-established:
  - "A changed policy gets its text, its version name in app and backend, and a list of tested facts in one plan"

requirements-completed: [LIB-01, ACCT-07]

coverage:
  - id: D1
    description: "The privacy policy states in both languages that the name, the location, the contacts and the work history are stored, why, and that earlier wordings and deleted items stay until the account is deleted"
    requirement: LIB-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#the privacy policy states each fact about the library in both languages"
        status: pass
    human_judgment: false
  - id: D2
    description: "The policy page shows 2027-01-draft, and app and backend hold the same name"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/document-versions.test.ts#the app names the document versions of the backend settings"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#both documents open from the sign-up form in a new tab"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#a visitor signs up and is told to open the e-mail"
        status: pass
    human_judgment: false
  - id: D3
    description: "A sign-up that names the earlier version of the policy is refused with DocumentsChanged"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_EarlierPrivacyVersion_Returns409DocumentsChanged"
        status: pass
    human_judgment: false
  - id: D4
    description: "The longer paragraphs wrap at a window of 320 px and inside the column of 560 px"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page has no horizontal scroll bar at 320 px and is 560 px wide in a wide window"
        status: pass
    human_judgment: false
  - id: D5
    description: "The legal wording of the draft"
    verification: []
    human_judgment: true
    rationale: "A lawyer or the owner confirms the words before the launch"

duration: 6min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 08: The privacy policy names the library Summary

**The draft privacy policy says in English and Spanish what the library stores, why and how long, under the version name `2027-01-draft` that app and backend share**

## Performance

- **Duration:** 6 min
- **Started:** 2027-01-01T10:11:30Z
- **Completed:** 2027-01-01T10:17:00Z
- **Tasks:** 2
- **Files modified:** 11

## Accomplishments

- Sections 1 and 2 of the policy carry the texts of the design contract (rows 71 and 73), copied from it word for word.
- The version name changed in the app's constant, the backend setting, its document and every test that pins it.
- A sign-up with the new name works in Chromium and WebKit against the real backend; one with the earlier name is refused.

## Task Commits

1. **Task 1: a sign-up accepts the policy that names the library** - `31348ad` (feat)
2. **Task 2: the two paragraphs in both languages** - `7683292` (test, failing first), `ef5c93f` (feat)

RED of Task 2: "the privacy policy states each fact about the library in both languages" ran and failed because no
paragraph stated the first fact (expected 1 paragraph, found 0). The evidence check answered `RED_EVIDENCE_OK`.
GREEN: the two paragraphs in both files. No refactoring was needed.

## Checks

| Check | Result |
|-------|--------|
| Backend build, Release | 0 warnings, 0 errors |
| `HostSettingsTests`, `SignUpTests`, `SignUpRulesTests`, `GoogleSignUpTests` | 109 passed |
| `tooling/document-versions.test.ts` | 1 passed |
| The two api tests | 86 passed |
| `e2e/sign-up.spec.ts` on Chromium and WebKit | 14 passed |
| Type check, translations check, eslint and formatting of the changed parts | passed |
| Legal screens and `shared/i18n` | 56 passed |
| All component tests | 1633 passed |
| Duplication | 0 clones |
| ArchitectureTests | 35 passed |
| `git grep "2026-12-draft-2" -- src docs` | nothing |

The browser tests ran after Task 1, before the texts of Task 2. They read the version line and not the changed
paragraphs, so they were not repeated.

## Decisions Made

None beyond the choices of the plan.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing proof] A check that the policy claims no encryption**
- **Found during:** Task 2
- **Issue:** The plan says a test verifies that the policy claims no protection the product does not have, and its task names no such test.
- **Fix:** The tests of the facts also expect no word for encryption in any paragraph, in both languages. Other claims of protection are not searched for.
- **Files modified:** `src/frontend/user-app/src/features/legal/legal-screens.test.tsx`
- **Committed in:** `7683292`

**2. [Rule 3 - Blocking] One fact became two**
- **Found during:** Task 2
- **Issue:** The Spanish words about the kept history made a line longer than the lint rule allows.
- **Fix:** The list holds two facts: earlier wordings and deleted items stay stored; the history stays until the account is deleted.
- **Files modified:** `src/frontend/user-app/src/features/legal/legal-screens.test.tsx`
- **Committed in:** `ef5c93f`

**Total deviations:** 2. **Impact on plan:** none on the product; no file outside the plan's list changed.

## Issues Encountered

None.

## For the owner

- The policy is a draft. A lawyer or the owner confirms its words before the launch (`.planning/QUESTIONS.md`).

## Next Phase Readiness

- The policy is in place before the first library is stored.
- `LIB-01` and `ACCT-07` are shared with other plans of this phase: this plan delivers only what the policy says about them, and `REQUIREMENTS.md` was not changed.
- The policy promises that the kept history ends with the account. The plan that builds account deletion has to delete earlier wordings and deleted items too.
- The comments of `TestAccounts.PrivacyVersion` and of `PostSignUp_EarlierPrivacyVersion` name only Google sign-in as the reason for a newer policy. They were left as they are, because the plan allows no other change there.

## Self-Check: PASSED

The changed files exist, and the commits `31348ad`, `7683292` and `ef5c93f` are on the branch.
