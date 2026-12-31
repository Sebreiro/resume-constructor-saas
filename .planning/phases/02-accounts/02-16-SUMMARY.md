---
phase: 02-accounts
plan: 16
subsystem: api
tags: [sign-up, validation, field-errors, consent-versions, enumeration-resistance, rate-limiting, options, openapi, generated-client]

requires:
  - phase: 02-accounts
    provides: "Plan 09: ProblemResults.Validation and ProblemResults.Problem, the contract types FieldErrorResponseDto, FieldErrorCode and ProblemCode, and the contract flow (contract:write, generate:api, generate:worker)"
  - phase: 02-accounts
    provides: "Plan 11: IAccountStore.CreateAsync (hash before the transaction, false for a known address), FindByEmailAsync and QueueMailAsync with the mail stamp per account and kind"
  - phase: 02-accounts
    provides: "Plan 13: SignUpLimitPolicy.Name and the 429 problem with RateLimited and Retry-After"
provides:
  - "ISignUpService.SignUpAsync returns SignUpResultDto: Outcome (SignUpOutcome: Accepted, Invalid, DocumentsChanged) and Errors (FieldErrorDto: Field, Kind, nullable Limit)"
  - "AccountField (Email, Password, AcceptsDocuments, Language, NewPassword) and FieldErrorKind (Required, InvalidEmail, TooShort, TooLong, Invalid) in Application.Abstractions"
  - "AccountRules: CheckEmail, CheckPassword(password, minLength, maxLength), CheckLanguage; each answers the broken rule or nothing, with no state and no setting"
  - "AccountOptions (section Account: PasswordMinLength, PasswordMaxLength, MailInterval) and DocumentOptions (section Documents: TermsVersion, PrivacyVersion), each with a validator checked at start"
  - "FieldErrorMapping.ToResponse: a use case's field errors to the contract's, with the JSON member name of the field"
  - "POST /api/account/sign-up answers 204, 400 ValidationFailed with field errors, 409 DocumentsChanged, 429 RateLimited, and takes the sign-up limit per client address"
  - "A sign-up for a known address answers 204 and queues AccountExists (verified) or VerifyEmail (not verified) inside the mail interval"
  - "contract/api.json and the generated client declare 204, 400, 409, 429 and 500 for signUp"
affects: [02-17, 02-18, 02-19, 02-20, 02-21, 02-23, 02-25, 02-26]

actuals:
  tokens: 21191
  tasks: 3
  commits: 5
plan_head_before: 0284f0829208b4caf84d06a70b8012326017f86c
plan_head_after: 4790c7b9fd9da107420a5b6d0c5c421a1f77189a

tech-stack:
  added: []
  patterns:
    - "A use case answers a sealed result DTO with an outcome enum; the endpoint maps the outcome to a typed result and writes problems only through ProblemResults"
    - "A rule of a value is a pure static method that answers the broken rule or nothing; numbers of the settings come in as arguments"
    - "An options class of Application has private setters, is bound in the feature's registration with BindConfiguration and BindNonPublicProperties, and has a validator registered by type with ValidateOnStart"
    - "A test proves a queued e-mail by the mail stamp of the account and the kind, never by the row of the queue"
    - "A test wraps a registered service with a counting stand-in through the test services of the factory"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SignUpResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SignUpOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/FieldErrorDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/FieldErrorKind.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/AccountField.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRules.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/DocumentOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/DocumentOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/FieldErrorMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/ISignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/SignUpEndpoint.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts

key-decisions:
  - "An address of more than 254 characters is reported as InvalidEmail without a limit: the rule method answers a kind only, and the plan names two address errors, Required and InvalidEmail"
  - "The dot rule of an address reads: the part after the at sign holds a dot and neither starts nor ends with one"
  - "The endpoint returns Results<NoContent, ProblemHttpResult>: the validation problem and the 409 problem are the same typed result, so a union of three would not compile"
  - "A field or a rule the mapping does not know throws ArgumentOutOfRangeException: Unknown is never a value of a field error"
  - "When the account of a known address is gone by the time it is looked up, the sign-up still ends as Accepted and queues nothing"
  - "A blank or missing version name in the request is a version that differs: it answers 409, not a field error"

patterns-established:
  - "Sign-up order: field rules (400, every failed field in the order of the form), then the version names (409), then the store; a refused sign-up never reaches the store"
  - "No lookup of an address stands in front of CreateAsync: the store hashes first, so a known address costs the hash a new one costs"

requirements-completed: [ACCT-01, ACCT-08]

coverage:
  - id: D1
    description: "A sign-up that breaks a rule of a field answers 400 with the code ValidationFailed and one field error per failed member, in the order of the form, with the limit on a length error; nothing is stored"
    requirement: "ACCT-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_SeveralBadFields_ReportsEachInTheOrderOfTheForm"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_NotAnAddress_Returns400WithInvalidEmail"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_BadLanguageCode_Returns400WithInvalidOnLanguage"
        status: pass
    human_judgment: false
  - id: D2
    description: "The least and the greatest password length come from the settings; a password of exactly either length is accepted"
    requirement: "ACCT-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_OtherLengthsInTheSettings_AreUsed"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_PasswordOfExactlyTheLeastOrTheGreatestLength_IsAccepted"
        status: pass
    human_judgment: false
  - id: D3
    description: "No account is made without the acceptance of both documents in their current versions: a missing acceptance answers 400, another version name answers 409 with DocumentsChanged, and a host with a blank version name does not start"
    requirement: "ACCT-08"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_WithoutTheAcceptance_Returns400AndStoresNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_OldTermsOrPrivacyVersion_Returns409DocumentsChangedAndStoresNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#CreateClient_BlankDocumentVersion_FailsAndNamesTheSetting"
        status: pass
    human_judgment: false
  - id: D4
    description: "A sign-up for an address that already has an account answers exactly as a new one, changes nothing of the account, costs one password hash, and tells the owner by e-mail at most once in the mail interval"
    requirement: "ACCT-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs#PostSignUp_KnownAddress_AnswersExactlyAsANewOne"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs#PostSignUp_KnownVerifiedAddress_Returns204AndQueuesTheAccountExistsMail"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs#PostSignUp_KnownUnverifiedAddress_Returns204AndQueuesTheVerificationAgain"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs#PostSignUp_KnownAddressWithinTheMailInterval_QueuesNothingAndStillReturns204"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs#PostSignUp_KnownAddressWithAnotherPassword_DoesNotChangeTheStoredHash"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs#PostSignUp_KnownAddress_HashesThePasswordBeforeTheDuplicateCheck"
        status: pass
    human_judgment: false
  - id: D5
    description: "The sign-up route is limited per client address and answers 429 with RateLimited and Retry-After over the limit"
    requirement: "ACCT-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs#PostSignUp_OverTheLimit_Returns429WithRetryAfter"
        status: pass
    human_judgment: false
  - id: D6
    description: "The published document declares 204, 400, 409, 429 and 500 for signUp, and the committed copy and the generated client match it"
    requirement: "ACCT-01"
    verification:
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*ApiContractTests\" \"*ProblemDocumentTests\""
        status: pass
      - kind: other
        ref: "corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/api"
        status: pass
    human_judgment: false
  - id: D7
    description: "The password is never part of an answer, an exception message or a log entry"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpRulesTests.cs#PostSignUp_PasswordShorterThanTheLeastLength_Returns400WithTooShortAndTheLimit"
        status: pass
    human_judgment: true
    rationale: "Two tests prove that a refusal does not echo the password; that no exception message and no log entry holds it is read from the code, which writes no log line and builds no message from a value of the request"

duration: 17min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 16: Sign-up complete Summary

**The sign-up route checks every field by hand-written rules with lengths from the settings, refuses old document
versions with `409`, answers a known address exactly like a new one while telling its owner by e-mail, takes the
sign-up limit, and the contract copy with the generated client declares its five answers**

## Performance

- **Duration:** 17 min
- **Started:** 2026-12-31T03:11:50Z
- **Completed:** 2026-12-31T03:28:30Z
- **Tasks:** 3
- **Files modified:** 19 (13 created, 6 modified)

## Accomplishments

- A sign-up that breaks a rule answers `400` as `application/problem+json` with the code `ValidationFailed`, a
  `traceId` and one field error per failed member, in the order address, password, acceptance, language. A length
  error carries its limit. Nothing is stored for it.
- The rules are pure methods of `AccountRules`. An address: not empty, at most 254 characters, no white space,
  exactly one `@` with text on both sides, a dot after it that is neither first nor last. A password: not empty,
  its length in UTF-16 characters between the two settings. A language code: two or three lower-case letters, and
  optionally a hyphen with two to eight letters or digits.
- `AccountOptions` and `DocumentOptions` bind the sections `Account` and `Documents`. A host with a least length
  below 1, a greatest length below the least, a negative mail interval or a blank version name does not start, and
  the failure names the setting.
- A sign-up that names another version of a document than the current one answers `409` with the code
  `DocumentsChanged` and stores nothing.
- A sign-up for an address that already has an account answers `204` with no body, like a new one. The use case
  finds the account only after the store refused the duplicate, and queues `AccountExists` for a verified address
  and `VerifyEmail` for one that is not, with the mail interval of the settings.
- The route takes `SignUpLimitPolicy` and answers `429` over the limit.
- `contract/api.json` declares `204`, `400`, `409`, `429` and `500` for `signUp`; the generated mock types follow.

## Task Commits

| Task | Step | Commit | Subject |
|------|------|--------|---------|
| 1 | RED | `3107299` | test(02-16): add failing tests for the rules of a sign-up |
| 1 | GREEN | `8a525d8` | feat(02-16): refuse a sign-up that breaks a rule or names an old document version |
| 2 | RED | `70f4563` | test(02-16): add failing tests for a sign-up with a known address and the route limit |
| 2 | GREEN | `93faa96` | feat(02-16): answer a known address like a new one and limit the sign-up route |
| 3 | - | `4790c7b` | chore(02-16): write the contract copy and the generated client for the sign-up answers |

No refactor commit was needed. The plan metadata commit holds this file only.

## TDD record

Both test commits compile, so every failure of a RED run is a failed assertion and not a build fault. The evidence
of each RED run is in `.gsd/tdd-evidence/02-16/` of the worktree (ignored by git): the JUnit report, the console
text, the exit code and the record that the evidence check read.

### Task 1

- **RED run:** `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class
  "*SignUpRulesTests"` with the JUnit report. Exit 2. 43 cases ran: 33 failed, 10 passed.
- **Evidence check:** `RED_EVIDENCE_OK` (`target_test_failed`), target
  `SignUpRulesTests.PostSignUp_WithoutTheAcceptance_Returns400AndStoresNothing`. The first call of the check
  answered `no_target_test_failure` because the record named the method without its class; the report writes the
  full name, and the record was written again with it. The run and the report did not change.
- **Semantic assessment:** the 33 failures are the planned assertions. A refusal test got `204` in place of `400`
  or `409`, or `500` where Identity refused an empty address or a text without `@`; the five host cases saw a host
  start that must not. The 10 passes are guards of behaviour that already held and must stay: unusual valid
  addresses, the two exact password lengths, language codes with a second part, and the trimmed address.
- **GREEN run:** the plan's command for Task 1. Exit 0, 48 passed (43, 3 of `SignUpTests`, 2 of
  `HostProcessTests`).

### Task 2

- **RED run:** the same command with `"*SignUpKnownAddressTests"`. Exit 2. 7 tests ran: 3 failed, 4 passed.
- **Evidence check:** `RED_EVIDENCE_OK` (`target_test_failed`), target
  `SignUpKnownAddressTests.PostSignUp_KnownVerifiedAddress_Returns204AndQueuesTheAccountExistsMail`.
- **Semantic assessment:** the three failures are the planned assertions: no `AccountExists` stamp for a verified
  known address, the `VerifyEmail` stamp did not move for an unverified one, and the second sign-up over the limit
  got `204` in place of `429`. The four passes are guards.
- **GREEN run:** the plan's command for Task 2. Exit 0, 60 passed.

What the RED runs do not prove, said plainly: four tests of Task 2 passed before any product change, because the
behaviour came from plan 11's store. The answer for a known address already equalled the one for a new address,
the stored hash already stayed, the hasher already ran once for each, and inside the mail interval nothing was
queued because nothing was queued at all. The mail-interval test gets its meaning from the GREEN side: with the
interval at zero the stamp moves (the unverified test), with one minute it does not.

## Files Created/Modified

- `Application.Abstractions/Account/`: `SignUpResultDto`, `SignUpOutcome`, `FieldErrorDto`, `FieldErrorKind`,
  `AccountField` (new); `ISignUpService` now returns the result.
- `Application/Account/AccountRules.cs`: the three rules.
- `Application/Account/AccountOptions.cs`, `DocumentOptions.cs` and their validators.
- `Application/Account/AccountRegistration.cs`: binds and validates the two options classes.
- `Application/Account/SignUpService.cs`: the three outcomes and the known-address branch.
- `API/Account/FieldErrorMapping.cs`: field errors of a use case to the contract's.
- `API/Account/SignUpEndpoint.cs`: the union of the answers, the limit, the declared problems.
- `IntegrationTests/Account/SignUpRulesTests.cs` (459 lines) and `SignUpKnownAddressTests.cs` (398 lines).
- `src/frontend/user-app/contract/api.json` and `src/api/generated/mocks/account/account.ts`.

## Decisions Made

- **An address over 254 characters is `InvalidEmail`.** The rule method answers a kind and no number, and the plan
  names two errors of an address.
- **The dot rule.** "A dot in the part after it, not first and not last" is built as: the part after `@` holds a
  dot, does not start with one and does not end with one. `a@b..io` is not judged.
- **The endpoint's return type is `Results<NoContent, ProblemHttpResult>`.** The plan says "the union of the three
  typed results"; the validation problem and the `409` problem are one typed result, and a union that names a type
  twice does not compile.
- **A missing or blank version name answers `409`,** like any name that is not the current one. A body without the
  member still answers `400` from the binder, as before.
- **A known address whose account is gone when it is looked up** ends as `Accepted` and queues nothing.
- **Constants in `AccountRules`.** The acceptance criterion says "no field"; the class has eight private constants
  (the lengths and three characters) and no field that holds state.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing proof] Two test methods beyond the thirteen of the behaviour list**
- **Found during:** Task 1 (writing `SignUpRulesTests`)
- **Issue:** The action states behaviour that no listed test proves: the validators refuse a least length below 1,
  a greatest length below the least and a negative mail interval; and the language rule accepts a code with a
  second part.
- **Fix:** `CreateClient_AccountNumberOutOfRange_FailsAndNamesTheSetting` (three cases) and
  `PostSignUp_LanguageCodeWithThreeLettersOrASecondPart_IsAccepted` (four cases). `SignUpRulesTests` holds 15
  methods and 43 cases. Three listed theories also got extra rows: an address of blanks, `a@.io`, `a@b.` and an
  address of 260 characters, more bad language codes, and both version settings for the blank version name.
- **Files modified:** `SignUpRulesTests.cs`
- **Verification:** all pass in the GREEN runs
- **Committed in:** `3107299`

---

**Total deviations:** 1 auto-fixed (1 missing proof). **Impact on plan:** tests only; no product behaviour beyond
the plan. `SignUpTests.cs` is in the plan's file list and needed no change: its three tests pass as they are.

## Issues Encountered

- Two build errors in my first test file, fixed before the RED run: an unnamed argument (`SCR0001`) and an unused
  using (`IDE0005`).
- The evidence check wants the test name as the report writes it, with namespace and class.
- The contract flow ran as the plan orders it. The host ran on `http://127.0.0.1:60451` with its database and
  mail folder in a temporary folder, as Windows process 9136 (the id the shell gave and the id that listened on
  the port were the same). It was stopped with `taskkill //PID 9136 //F` right after the copy was written; the
  port is free. `dotnet build-server shutdown` was not run.

## Checks

| Check | Result |
|-------|--------|
| Task 1 command (`SignUpRulesTests`, `SignUpTests`, `HostProcessTests`) | exit 0, 48 passed |
| Task 2 command (`SignUpKnownAddressTests`, `SignUpRulesTests`, `SignUpTests`, `RequestHeaderTests`) | exit 0, 60 passed |
| Task 3 backend (`ApiContractTests`, `ProblemDocumentTests`) | exit 0, 19 passed |
| Task 3 `corepack pnpm run typecheck` | exit 0 |
| Task 3 `corepack pnpm exec vitest run --project component src/api` | exit 0, 7 files, 64 tests passed |
| Final tree: the seven backend classes of the plan with `RateLimitTests` and `ProblemCodeTests` | exit 0, 100 passed |
| RED evidence check, task 1 and task 2 | `RED_EVIDENCE_OK` twice |
| `signUp` in `contract/api.json` | answers 204, 400, 409, 429, 500 |

Not run, as the run rules say: the whole backend solution, the architecture tests, `pnpm check`, `pnpm check:full`
and the browser tests.

## For the owner

- No list of leaked passwords is checked, and a password has no rule beyond its length (`.planning/QUESTIONS.md`).
  The build assumes this stays.

## Notes for later plans

- **The real sign-up route is limited now.** The default is 5 sign-ups in 10 minutes per client address.
  `playwright.config.ts` sets no `RateLimits` value yet: the plan that adds a browser test which signs up gives the
  test backend high limits (`RateLimits__SignUp__PermitLimit` and the others) and a mail interval of zero by
  environment variables, or the engines share five permits.
- **A test host that signs up with another version name** sets `Documents:TermsVersion` and
  `Documents:PrivacyVersion` on its own host, or it gets `409`. `TestAccounts.DocumentVersion` equals the default.
- **A test password needs 12 to 128 characters now.** `TestAccounts.Password` has 20.
- **`AccountOptions`** is the reader of `Account:PasswordMinLength`, `Account:PasswordMaxLength` and
  `Account:MailInterval` for Application: the use cases of send-again, forgot-password and reset-password take
  `IOptions<AccountOptions>` and call `AccountRules.CheckPassword` with its lengths. A field error on the new
  password uses `AccountField.NewPassword`, which `FieldErrorMapping` maps to `newPassword`.
- **`FieldErrorMapping.ToResponse(errors:)`** is the one mapping for every account endpoint.
- **A new route that answers a problem** declares it with `ProducesProblem` and runs the contract flow in the same
  plan.
- **The mock worker** still knows only the status operation; `getSignUpMockHandler` can now answer the typed 400,
  409 and 429 problems.

## Files outside the plan's list

None changed. These texts lag behind this plan and belong to no file of its list:

- `ResumeConstructor.Core.Application/docs/README.md` ("Today it holds one, `ServiceStatusService`") and
  `ResumeConstructor.Core.Application.Abstractions/docs/README.md` ("Today it holds one port").
- `src/backend/docs/code-architecture.md`: "no options class exists yet".
- The class summary of `RateLimitTests`: "No product route has a limit policy yet".
- The `Account/` row of the API document, and the summary of `ApplicationRegistration.AddApplication`, which does
  not say that the account registration binds two options classes.

The broken-windows ledger `.planning/WINDOWS.md` was not written: this plan leaves no stub, no skipped test and no
verify that was not run, and the file is shared by the plans of the wave.

## Known Stubs

None.

## Next Phase Readiness

- Ready: the server side of ACCT-01 and ACCT-08 for sign-up. The sign-up screen can show a text per field code
  and per problem code, and the contract types for it are generated.
- The requirement ids ACCT-01 and ACCT-08 are shared with later plans; `REQUIREMENTS.md` was not changed.

## Self-Check: PASSED

- The 19 changed files exist on disk.
- The five task commits `3107299`, `8a525d8`, `70f4563`, `93faa96` and `4790c7b` are ancestors of `HEAD`.
- Every acceptance criterion of the three tasks was checked again on the final tree.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
