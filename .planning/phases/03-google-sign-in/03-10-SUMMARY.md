---
phase: 03-google-sign-in
plan: 10
subsystem: legal
tags: [privacy-policy, document-versions, consent, i18n, dotnet, vitest, playwright]

requires:
  - phase: 02-accounts
    provides: The setting `Documents:PrivacyVersion`, the app's constant `documentVersions`, the refusal `DocumentsChanged`, the document pages and their texts
  - phase: 03-google-sign-in
    provides: Plan 04 - the settings file with the `Google` section; plan 07 - the sign-up tests that two sign-ups touch
provides:
  - Setting `Documents:PrivacyVersion` = `2026-12-draft-2`; the terms keep `2026-12-draft`
  - The app's constant `documentVersions.privacy` = `2026-12-draft-2`
  - Test constant `TestAccounts.PrivacyVersion`; `TestAccounts.DocumentVersion` is now the version name of the terms only
  - Test `PostSignUp_EarlierPrivacyVersion_Returns409DocumentsChanged`
  - The texts of rows 71, 75 and 77 of the design contract under `privacy.s1Text`, `privacy.s3Text` and `privacy.s4Text`, in English and in Spanish
affects: [03-13 sign-up with Google (sends the two version names), 03-16 and later web plans that show the consent, 03-20 docs, phase 20 account export]

actuals:
  tokens: 6360
  tasks: 2
  commits: 4

plan_head_before: 3d79468457080bbe26643f1f4a0c91739cdbad0f
plan_head_after: 880b6a64156a8cc8b9f3fb22d8a8053d64e3a763

tech-stack:
  added: []
  patterns:
    - "A changed document gets a new version name in the backend setting and in the app's constant in one commit; the tooling test compares the two"
    - "A test sign-up sends `TestAccounts.DocumentVersion` for the terms and `TestAccounts.PrivacyVersion` for the privacy policy"
    - "A test of a document page pins the core words of a fact in each language, not a whole paragraph"

key-files:
  created: []
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/TestAccounts.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs
    - src/frontend/user-app/src/shared/legal/document-versions.ts
    - src/frontend/user-app/src/shared/i18n/locales/en/legal.json
    - src/frontend/user-app/src/shared/i18n/locales/es/legal.json
    - src/frontend/user-app/src/features/legal/legal-screens.test.tsx
    - src/frontend/user-app/e2e/sign-up.spec.ts

key-decisions:
  - "TestAccounts.DocumentVersion keeps its name and now means the terms only; TestAccounts.PrivacyVersion is new. No rename, so no file outside the plan's list had to change for the build"
  - "The earlier privacy name 2026-12-draft is a private literal of SignUpRulesTests, not the terms constant: it is a fact of history and must not follow the terms"
  - "The browser test of the sign-up holds one version line per document, because the two documents no longer share a name"
  - "The test of the privacy page pins the core words of each of the three facts in both languages and the literal new version name, not whole paragraphs"

patterns-established:
  - "Two version names in tests: DocumentVersion for the terms, PrivacyVersion for the privacy policy"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The privacy policy has the version name 2026-12-draft-2 in the backend setting and in the app's constant together, and the terms keep 2026-12-draft"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_AnyEnvironment_HoldsTheAccountDefaults"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/document-versions.test.ts#the app names the document versions of the backend settings"
        status: pass
    human_judgment: false
  - id: D2
    description: "A sign-up that names the earlier version of the privacy policy is refused with DocumentsChanged and stores nothing; one with the new name is accepted"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_EarlierPrivacyVersion_Returns409DocumentsChanged"
        status: pass
    human_judgment: false
  - id: D3
    description: "The privacy page states the three Google facts in English and in Spanish, shows the new version name, and every text wraps at 320 px and inside 560 px"
    requirement: "ACCT-06"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#the privacy page says what the product does with a Google account, in both languages"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page has no horizontal scroll bar at 320 px and is 560 px wide in a wide window"
        status: pass
      - kind: other
        ref: "pnpm run check:translations"
        status: pass
    human_judgment: false
  - id: D4
    description: "The browser test of the sign-up expects each document's own version line on its page"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/sign-up.spec.ts#both documents open from the sign-up form in a new tab"
        status: unknown
    human_judgment: true
    rationale: "Not run in this plan: the browser ports belong to another plan of the wave, and the plan's checks name no browser test. The run of all browser tests at the end of the phase proves it."

duration: 12min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 10: The privacy policy for Google sign-in Summary

**The draft privacy policy states the three Google facts in English and Spanish and is named `2026-12-draft-2` in the backend setting and in the app's constant together; a sign-up with the earlier name answers `DocumentsChanged`.**

## Performance

- **Duration:** 12 min
- **Started:** 2027-01-01T00:23:49Z
- **Completed:** 2027-01-01T00:35:30Z
- **Tasks:** 2
- **Files modified:** 16

## Accomplishments

- `Documents:PrivacyVersion` and `documentVersions.privacy` hold `2026-12-draft-2`, changed in one commit; the terms and
  their name `2026-12-draft` did not change.
- A sign-up that names `2026-12-draft` for the privacy policy is refused with `409 DocumentsChanged` and stores no
  account; the same sign-up with the new name is accepted.
- The privacy page says, in both languages, that the product stores the identifier of the connected Google account,
  that a sign-in with Google sets two short-lived cookies, and what Google tells the product. The texts are those of
  rows 71, 75 and 77 of the design contract, copied by a script, under their existing keys.
- `TestAccounts` has `PrivacyVersion`, and every test of the plan's list sends or sets it for the privacy policy.

## Task Commits

1. **Task 1: The new version name, in the backend setting and in the app's constant together**
   - `1f9d7de` (test): the failing tests
   - `9d85209` (feat): the setting, the constant and the host's document
2. **Task 2: The three changed paragraphs of the privacy policy, in both languages**
   - `b6a32aa` (test): the failing test of the privacy page
   - `880b6a6` (feat): the six texts

## TDD record

The plan is of type `execute` with two tasks marked for TDD. Each has a test commit before its change.

| Task | RED: target test | Why it failed | Classifier | GREEN |
|------|------------------|---------------|------------|-------|
| 1 | `SignUpRulesTests.PostSignUp_EarlierPrivacyVersion_Returns409DocumentsChanged` | The status should be `Conflict` and was `NoContent`: the setting still held `2026-12-draft` | `RED_EVIDENCE_OK`, 1 test, 1 failure, JUnit report of the run | `9d85209`: the test passes |
| 2 | `the privacy page says what the product does with a Google account, in both languages` | No paragraph of the English page held "the identifier of your connected Google account" | `RED_EVIDENCE_OK`, 9 tests, 8 passed, 1 failure, JUnit report of the run | `880b6a6`: 9 of 9 pass |

Semantic assessment of both: the target ran and failed on its planned assertion; no build, load, fixture or
browser-start fault. The first RED run of task 2 failed by a time-out of a polling locator after 15 seconds, which
names no fact; the assertion was rewritten to read the paragraphs once the title of the language is shown, and the
run that is recorded fails in 0.6 seconds with the fact in its message.

## Checks and results

| Check | Result |
|-------|--------|
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class` for `HostSettingsTests`, `SignUpRulesTests`, `SignUpKnownAddressTests`, `ForgotPasswordTests`, `SecretLogTests`, `MailSettingsTests`, `SignUpTests` | 101 passed, 0 failed, exit 0 |
| `pnpm run typecheck` | exit 0 (run after the last change of each task) |
| `vitest run --project tooling tooling/document-versions.test.ts` | 1 passed |
| `vitest run --project component src/api/account-calls.test.ts src/api/http-client.test.ts` | 48 passed |
| `pnpm run check:translations` | passed |
| `eslint --max-warnings 0 src/features/legal` | exit 0 |
| `vitest run --project component src/features/legal/legal-screens.test.tsx` | 9 passed |
| Not named by the plan, run on the changed web files only: `eslint --max-warnings 0` and `prettier --check` on the four files of task 1 and on the two `legal.json` files | exit 0 |

Not run, because the plan names none of them: the browser tests, `pnpm check`, the whole backend test project and
the architecture tests.

## Files Created/Modified

- `ResumeConstructor.Core.CompositionRoot/appsettings.json` - `Documents:PrivacyVersion` = `2026-12-draft-2`
- `ResumeConstructor.Core.CompositionRoot/docs/README.md` - the default of `PrivacyVersion` in the settings table
- `IntegrationTests/Infrastructure/TestAccounts.cs` - the constant `PrivacyVersion`; `ValidSignUp` sends it
- `IntegrationTests/Account/SignUpRulesTests.cs` - the new test, the helper `ShouldBeDocumentsChangedAsync`, the default of `Body`
- `IntegrationTests/Hosting/HostSettingsTests.cs` - two pinned names in place of one
- `IntegrationTests/Account/ForgotPasswordTests.cs`, `SecretLogTests.cs`, `SignUpKnownAddressTests.cs`, `IntegrationTests/Mail/MailSettingsTests.cs` - the privacy version is `TestAccounts.PrivacyVersion`
- `user-app/src/shared/legal/document-versions.ts` - `privacy: "2026-12-draft-2"`
- `user-app/src/api/account-calls.test.ts`, `http-client.test.ts` - the new literal in the request of the test
- `user-app/e2e/sign-up.spec.ts` - one version line per document
- `user-app/src/shared/i18n/locales/en/legal.json`, `es/legal.json` - `privacy.s1Text`, `privacy.s3Text`, `privacy.s4Text`
- `user-app/src/features/legal/legal-screens.test.tsx` - the test of the three facts and of the version line

## Decisions Made

- `TestAccounts.DocumentVersion` keeps its name and means the terms only. A rename would have changed four files
  outside the plan's list for the build alone.
- The earlier name `2026-12-draft` in `SignUpRulesTests` is a literal of its own. It equals the name of the terms
  today by history, not by rule.
- The test of the privacy page pins the core words of each fact (for example "two more cookies, which last a few
  minutes") and expects exactly one paragraph to hold them, in each language. It also pins the literal
  `2026-12-draft-2` on the page, so a later change of the texts without a new name has one more place to notice.

## Deviations from Plan

### The plan's file list does not hold every test that sends the privacy version

- **Found during:** Task 1, at the search for `DocumentVersion` the action asks for.
- **Issue:** The acceptance criterion "no test of either side holds the privacy version as `2026-12-draft` except the
  test that proves the earlier name is refused" cannot be met inside the plan's file list. Four test files outside
  the list send or set the privacy version through `TestAccounts.DocumentVersion`, which is now the name of the terms.
  Two of them were added by plan 07 after this plan was written; two are from Phase 2.
- **What was done:** Nothing in those files: the rule of the run is to change only the files the plan lists. The
  criterion is met for every file of the list.
- **What it means, read from the code and NOT run (the plan names none of these classes):** three classes fail on
  the merged tree until four lines change. Every failure is a sign-up that expects 204 and gets
  `409 DocumentsChanged`.

| File (under `ResumeConstructor.Core.IntegrationTests/`) | Line | Now | Has to be | Effect if left |
|---|---|---|---|---|
| `Account/SignUpTwiceTests.cs` | 297 | `privacyVersion: TestAccounts.DocumentVersion,` | `privacyVersion: TestAccounts.PrivacyVersion,` | Fails: the default host wants the new name |
| `Mail/OutboxSignalTests.cs` | 264 | `builder.UseSetting(key: "Documents:PrivacyVersion", value: TestAccounts.DocumentVersion);` | `value: TestAccounts.PrivacyVersion` | Fails: the host wants the terms' name, `TestAccounts.SignUpAsync` sends the new one |
| `Mail/OutboxWorkerTests.cs` | 397 | the same `UseSetting` line | `value: TestAccounts.PrivacyVersion` | Fails for every test that signs up with `TestAccounts.SignUpAsync` or `ValidSignUp` |
| `Mail/OutboxWorkerTests.cs` | 421 | `privacyVersion: TestAccounts.DocumentVersion,` | `privacyVersion: TestAccounts.PrivacyVersion,` | Needed together with line 397 |
| `Account/PasswordlessSignInTests.cs` | 211 | `new AccountConsentDto(kind: DocumentKind.Privacy, version: TestAccounts.DocumentVersion),` | `version: TestAccounts.PrivacyVersion` | Stays green (the store checks no name); it stores a stale name |

No other plan of wave 3 lists one of these four files. Plan 13 runs `SignUpTwiceTests` in its own checks, so the
lines have to change before plan 13 is built.

**Total deviations:** 1, not fixed by the rule of the run. **Impact on plan:** the product change is complete; five
lines of four test files outside the list wait for the caller.

## Issues Encountered

None beyond the deviation above.

## For the owner

- The three paragraphs are drafts and claim no legal review. The final text is the owner's (`.planning/QUESTIONS.md`,
  entry 72).
- The version name `2026-12-draft-2` is the run's choice.
- Assumption of the plan, not checked by a test: no account of a real person exists yet, so nobody is asked to
  accept the new version again. An account made before this plan keeps the consent row of the version it accepted.

## Notes for later plans

- A test sign-up sends `TestAccounts.DocumentVersion` for the terms and `TestAccounts.PrivacyVersion` for the privacy
  policy. A host that sets `Documents:PrivacyVersion` itself sets it to `TestAccounts.PrivacyVersion`.
- Plan 13 (the sign-up with Google) sends both names: the privacy one is `2026-12-draft-2`. A test of a refused
  Google sign-up can use the literal `2026-12-draft` as an earlier privacy name, as `SignUpRulesTests` does.
- The app reads both names from `documentVersions`; no screen holds a literal. The browser tests that read a version
  line need one line per document (`e2e/sign-up.spec.ts` shows the shape). That file was changed here and not run
  in a browser.
- Docs for plan 20: nothing outside the host's settings table names a version; that table is correct now.
- The broken-windows ledger `.planning/WINDOWS.md` was not written from this worktree (a shared file of the caller);
  the deviation above is the one entry it would get.

## Known Stubs

None.

## Self-Check: PASSED

- The four commits `1f9d7de`, `9d85209`, `b6a32aa`, `880b6a6` are ancestors of HEAD; the measured count from the
  recorded base is 4.
- The 16 changed files exist and are exactly the files of the plan's list.
- Every check of the plan ran after the last change of the files it covers.
