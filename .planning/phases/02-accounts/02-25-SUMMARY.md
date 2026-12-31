---
phase: 02-accounts
plan: 25
subsystem: auth
tags: [aspnetcore, password-reset, identity-tokens, security-stamp, session-cookie, rate-limiting, logging, openapi, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 17: IAccountLinkStore.ResetPasswordAsync (Done or LinkInvalid; checks no password rule; verifies the address, clears the lock and changes the security stamp)"
  - phase: 02-accounts
    provides: "Plan 11 and 16: IAccountStore.FindByEmailAsync and QueueMailAsync with the mail stamp per kind, AccountRules.CheckEmail and CheckPassword, AccountOptions, FieldErrorMapping with newPassword, ProblemResults"
  - phase: 02-accounts
    provides: "Plan 13: ForgotPasswordLimitPolicy and the request header check; the route constants AccountForgotPassword and AccountResetPassword"
  - phase: 02-accounts
    provides: "Plan 18 and 21: the mail worker, the reset e-mail with the link /reset-password#id=...&token=..., OutboxSignal, CaughtMail"
  - phase: 02-accounts
    provides: "Plan 22, 23 and 24: the sign-out call of SignOutEndpoint, MailLink.Parse, the stamp check of the session at Session:StampCheckInterval, the contract flow"
provides:
  - "IPasswordResetService: RequestAsync(email) and ResetAsync(accountId as text, token, newPassword), both returning PasswordResetResultDto (Outcome, Errors) with PasswordResetOutcome (Unknown, Done, Invalid, LinkInvalid)"
  - "POST /api/account/forgot-password, the operation forgotPassword, with ForgotPasswordRequestDto (email): 204 for every address shaped like one, 400 ValidationFailed with a field error on email, 429 with Retry-After, 500"
  - "POST /api/account/reset-password, the operation resetPassword, with ResetPasswordRequestDto (accountId, token, newPassword): 204 that deletes the session cookie of the browser that did it, 400 ValidationFailed with a field error on newPassword, 400 LinkInvalid, 500; no limit; signs nobody in"
  - "AccountMailRequest.QueueAsync(accountId, kind): the one place of the application layer that queues an e-mail at most once in Account:MailInterval and tells the mail worker of a queued row"
  - "SecretLogTests: the whole account flow on a host that writes every level, with every log entry read whole"
  - "The API document with the table of the nine account routes; contract/api.json and the generated client, schemas and mocks with all nine account operations"
affects: [02-26, 02-27, 02-28]

actuals:
  tokens: 33626
  tasks: 3
  commits: 5
plan_head_before: 053c581dc3fe04702c46afe8c61e0009a00e42fa
plan_head_after: eaeebc6e7041e3fe5ed0f97cb607766b6ff31765

tech-stack:
  added: []
  patterns:
    - "A route that changes what a session may rely on signs the calling browser out by its own answer, with the call SignOutEndpoint makes, and leaves the other sessions to the stamp check"
    - "A use case checks the rules of its input before it asks the link port, so a refused input never spends a link"
    - "A test that needs the reset link asks for it through the forgot-password route and reads the caught e-mail by recipient and subject, so it does not depend on the order of the files"
    - "A proof about the log reads every entry whole through a logger provider of its own, on a host whose levels are set to Trace, and asserts that the capture saw the flow before it asserts that the flow wrote no secret"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/IPasswordResetService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/PasswordResetResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/PasswordResetOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/PasswordResetService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountMailRequest.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/ForgotPasswordRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/ResetPasswordRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/ForgotPasswordEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/ResetPasswordEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SecretLogTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/EmailVerificationService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/docs/code-architecture.md
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.msw.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts

key-decisions:
  - "The shared block showed, so AccountMailRequest was created: asking for the reset e-mail and sending the verification e-mail again both queue with the mail interval and notify the worker only when a row was queued"
  - "The account id of a reset link is read only in the form with hyphens, as the verification link is; a text that is no id and an empty token are LinkInvalid without asking the link port"
  - "The password rules come before the link, and the route fails closed: every outcome that is neither Done nor Invalid answers 400 LinkInvalid"
  - "The route signs the session scheme out on Done only, whether the request carried a session or not, so the 204 always carries the header that deletes rc_session and never one that gives it a value"
  - "The port IPasswordResetService got RequestAsync in Task 1 and ResetAsync in Task 2, so no commit holds a member without its behaviour"
  - "SecretLogTests keeps its own logger provider: the shared CapturedLogs keeps no message text and no exception, and it is not a file of this plan"

patterns-established:
  - "The API document holds one table of every account route with its operation name and its answers; a later route adds its row there"
  - "The two new routes answer with no body, so the generated mocks got handlers and no response factory, and generated-mocks.test.ts needed no new entry"

requirements-completed: [ACCT-05]

coverage:
  - id: D1
    description: "Forgot-password answers 204 for every address shaped like one and tells nothing about it: an account, verified or not, gets the reset e-mail with one link to /reset-password; an unknown address gets nothing (T-02-82; prohibition: no answer tells whether the address has an account)"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_VerifiedAccount_Returns204AndSendsAResetMail"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_UnverifiedAccount_AlsoSendsAResetMail"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_UnknownAddress_Returns204AndSendsNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_KnownAndUnknownAddress_AnswerAlike"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_AccountInSpanish_SendsTheSpanishText"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_EmptyOrMalformedAddress_Returns400OnEmail"
        status: pass
    human_judgment: false
  - id: D2
    description: "The forgot-password route has its own limit per client address, and one account gets the reset e-mail at most once in Account:MailInterval (T-02-85)"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_WithinTheMailInterval_Returns204AndSendsNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_OverTheClientLimit_Returns429WithRetryAfter"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ForgotPasswordTests.cs#PostForgot_WithoutTheRequestHeader_Returns400RequestHeaderMissing"
        status: pass
    human_judgment: false
  - id: D3
    description: "The link of the caught reset e-mail with a new password sets the password: 204, the old password is refused and the new one signs in"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_LinkOfTheCaughtMail_Returns204AndTheNewPasswordSignsIn"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_WithoutTheRequestHeader_Returns400RequestHeaderMissing"
        status: pass
    human_judgment: false
  - id: D4
    description: "The reset link works once, and the use of one link ends every other link of the account (T-02-83; prohibition: a reset link never works twice)"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_SameLinkAgain_Returns400LinkInvalidAndKeepsThePassword"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_SecondLinkAfterTheFirstWasUsed_IsLinkInvalid"
        status: pass
    human_judgment: false
  - id: D5
    description: "A new password that breaks the password rules gets 400 ValidationFailed with one field error on newPassword, with the limit for a length, and the link stays usable"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_BadNewPassword_Returns400OnNewPasswordAndKeepsTheLink"
        status: pass
    human_judgment: false
  - id: D6
    description: "A link that is wrong in any of seven ways gets one answer, 400 LinkInvalid, equal but for the trace id, and sets no password"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_WrongLink_Returns400LinkInvalid"
        status: pass
    human_judgment: false
  - id: D7
    description: "A reset ends every session of the account: the browser that did it is signed out by the answer, whatever the age of its cookie, and every other session reads as signed out at its first call after the stamp check interval (T-02-84, T-02-128; prohibition: a successful reset never leaves the browser that did it signed in)"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_SignedInClient_DeletesTheCookieAndReadsSignedOut"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_StampCheckNotDue_SignsOutOnlyTheClientThatDidIt"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_OlderSession_IsSignedOutAfterTheCheckInterval"
        status: pass
    human_judgment: false
  - id: D8
    description: "A reset signs nobody in, verifies the address of an unverified account and unlocks a locked account (T-02-87; prohibition: a reset link never signs anybody in)"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_AnyAnswer_IssuesNoSessionCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_UnverifiedAccount_CanSignInAfterwards"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResetPasswordTests.cs#PostReset_LockedAccount_CanSignInAtOnce"
        status: pass
    human_judgment: false
  - id: D9
    description: "After the whole account flow no log entry, at any level, holds an address, a password, a token, a link or the value of a session cookie, and none is at Error or above (T-02-86; prohibition: no log entry of the account flow holds an address, a password, a token or a link)"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SecretLogTests.cs#AccountFlow_FromSignUpToSignOut_LogsNoSecret"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SecretLogTests.cs#AccountFlow_FromSignUpToSignOut_LogsNoEntryAtErrorOrAbove"
        status: pass
    human_judgment: false
  - id: D10
    description: "The published document declares every answer of the two routes, and the committed copy and the generated client match it"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: other
        ref: "corepack pnpm run typecheck; corepack pnpm exec vitest run --project component src/api"
        status: pass
    human_judgment: false

duration: 30min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 25: Forgot password and reset password Summary

**The password reset on the backend: `forgotPassword` sends a reset link and tells nothing about the address, and
`resetPassword` sets the new password with the link once, signs the browser that did it out by its answer and
leaves every other session to the stamp check; a test of the whole account flow reads every log entry and finds no
secret**

## Performance

- **Duration:** about 30 min
- **Started:** 2026-12-31T12:31:22Z
- **Completed:** 2026-12-31
- **Tasks:** 3 of 3
- **Commits:** 5 (measured), before this summary
- **Files changed:** 27 (15 backend source and test files, 2 docs, the contract copy, 9 generated files)

## Accomplishments

- `IPasswordResetService` with `PasswordResetService`, scoped and registered in `AddAccount`.
  - `RequestAsync` trims the address, checks it with `AccountRules.CheckEmail`, finds the account and, for every
    account, verified or not, hands the request to `AccountMailRequest` with `MailKind.ResetPassword`. Every
    address shaped like one ends as `Done`.
  - `ResetAsync` checks the new password with `AccountRules.CheckPassword` and the lengths of `AccountOptions`
    first: a broken rule ends as `Invalid` with one error on `NewPassword` (with the limit for `TooShort` and
    `TooLong`) and the link port is not asked. Then a text that is no id in the form with hyphens, or an empty
    token, ends as `LinkInvalid` without asking the port. Otherwise it maps
    `IAccountLinkStore.ResetPasswordAsync`: `Done` to `Done`, anything else to `LinkInvalid`.
  - The class holds no logging call.
- `AccountMailRequest` (internal, scoped): `QueueAsync(accountId, kind)` calls `QueueMailAsync` with
  `AccountOptions.MailInterval` and calls `OutboxSignal.Notify()` only when a row was queued.
  `EmailVerificationService.ResendAsync` now calls it.
- `ForgotPasswordEndpoint` (`forgotPassword`, tag `account`): takes `ForgotPasswordLimitPolicy.Name` and declares
  204, 400, 429 and 500.
- `ResetPasswordEndpoint` (`resetPassword`, tag `account`): declares 204, 400 and 500 and has no limit. On `Done`
  it signs the request out of `SessionAuthentication.Scheme`, with the call `SignOutEndpoint` makes, and answers
  204. `Invalid` answers through `ProblemResults.Validation` with the JSON name `newPassword`; every other outcome
  answers 400 `LinkInvalid`. Only `Done` touches the session, and no answer signs anybody in.
- Three test classes on the real host that follow the link of the caught e-mail: `ForgotPasswordTests`,
  `ResetPasswordTests` and `SecretLogTests`.
- The API document names all nine account routes in "Responsibility", in the `Account/` row and in a new section
  "Account routes" with one table: the route, the operation name and the answers. The section "Sessions" of the
  code architecture says how a session ends.
- `contract/api.json` and the generated client, schemas and mocks hold the nine account operations. With this plan
  every backend route of the phase exists.

## Task Commits

1. **Task 1: Ask for a reset link** (TDD)
   - `e627b64` test(02-25): add failing tests for asking for a reset link
   - `3f461f0` feat(02-25): send the e-mail with a reset link
2. **Task 2: Set a new password with the link, once, and prove the flow logs no secret** (TDD)
   - `cf754f1` test(02-25): add failing tests for the reset of a password and the secrets of the log
   - `5df85bc` feat(02-25): set a new password with the reset link
3. **Task 3: The copy of the document and the generated client follow the two routes**
   - `eaeebc6` chore(02-25): update the contract copy and the generated client for the two reset routes

## TDD record

The evidence of the RED runs is in `.gsd/tdd-evidence/02-25/` of the worktree (ignored by git): the JUnit reports,
the console output and the records the classifier read.

| Task | RED run | Result | Classifier |
|------|---------|--------|------------|
| 1 | `--filter-class "*ForgotPasswordTests"` | exit 2; 14 cases of 9 methods, 13 failed, each on its status assertion (404 of a route that was not mapped, where 204, 400 or 429 is planned) | `RED_EVIDENCE_OK`, `target_test_failed` |
| 2 | `--filter-class "*ResetPasswordTests" "*SecretLogTests"` | exit 2; 24 cases of 14 methods, 23 failed, each on a status assertion (404 of the reset route, where 204 or 400 is planned) | `RED_EVIDENCE_OK`, `target_test_failed`, for two records: the target `PostReset_LinkOfTheCaughtMail_Returns204AndTheNewPasswordSignsIn` and the target `AccountFlow_FromSignUpToSignOut_LogsNoSecret` |

Semantic assessment. In each RED run one case passed before any production code, and for a reason that is not a
defect of the test: `PostForgot_WithoutTheRequestHeader_Returns400RequestHeaderMissing` and
`PostReset_WithoutTheRequestHeader_Returns400RequestHeaderMissing` are answered by the request header check, which
needs no route. Both tests of `SecretLogTests` failed at the reset step of the flow, not on their log assertions:
before the route existed the flow could not run to its end, so the RED run proves that the tests run the flow
through the reset route, and the GREEN run is the first run that reaches the log assertions.

The first record of Task 1 named its target by the bare method name, and the classifier answered `INVALID_RED`,
`no_target_test_failure`, because the JUnit report writes fully qualified names. The record was corrected to the
fully qualified name; the report was not touched.

No RED run failed for a build, discovery or fixture reason. Each GREEN commit follows its RED commit. No refactor
commit was needed.

## Checks

| Check | Result |
|-------|--------|
| Task 1 verify: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ForgotPasswordTests" "*ResendVerificationTests" "*RateLimitTests"` | exit 0; 39 of 39 pass |
| Task 2 verify, part 1: `--filter-class "*ResetPasswordTests" "*SecretLogTests" "*ForgotPasswordTests" "*RequestHeaderTests"` | exit 0; 45 of 45 pass (run twice: after the code and again after the two docs) |
| Task 2 verify, part 2: `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation` | exit 0; 7 of 7 pass |
| `ApiContractTests` once by hand after Task 2 | exit 2; 12 of 13 pass; the one red test is `OpenApiDocument_CommittedCopy_EqualsTheServedDocument`, as the plan says for the time before Task 3 |
| Task 3 verify, part 1: `--filter-class "*ApiContractTests" "*ProblemDocumentTests"` | exit 0; 19 of 19 pass |
| Task 3 verify, part 2: `corepack pnpm run typecheck` | exit 0 |
| Task 3 verify, part 3: `corepack pnpm exec vitest run --project component src/api` | exit 0; 7 files, 64 of 64 pass |
| Beyond the plan's commands: `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release`, the whole project, after Task 1 and again after Task 2 | exit 0; 35 of 35 pass both times |
| `corepack pnpm run generate:check` | not run: it is not a command of this plan, and the notes of the run record that it fails in this shell with `spawnSync pnpm ENOENT`. Done by hand in its place: `generate:api` and `generate:worker` ran again after the commit of Task 3 and `git status` showed no change |
| Every build of the runs above | no warning and no error |
| The started host | started on `http://127.0.0.1:51697` (a port the system gave as free; nothing listened on it before) with its database file and mail folder in a new folder of the scratch space; process id 3036, found by the port and seen as `dotnet.exe`; stopped with `taskkill //PID 3036 //F` after the copy was written; nothing listened on the port afterwards |

Acceptance criteria, checked again at the end:

- Task 1: the nine tests of `ForgotPasswordTests` (14 cases) pass with `ResendVerificationTests` and
  `RateLimitTests`; the route uses `ForgotPasswordLimitPolicy.Name`; `AccountMailRequest.cs` was created and
  `EmailVerificationService.cs` is changed by the call of `QueueAsync` and by what follows from it (see the first
  deviation); `PasswordResetService.cs` holds no logging call.
- Task 2: the twelve tests of `ResetPasswordTests` (22 cases) and the two of `SecretLogTests` pass, with
  `ForgotPasswordTests` and `RequestHeaderTests`; `ResetPasswordEndpoint.cs` calls `SignOutAsync` in the branch of
  `Done` only and holds no sign-in call; `RequestHeaderTests` pass without a change; the API document has the
  table of the nine routes and its row of `resetPassword` names the deleted session cookie; the section "Sessions"
  says that a successful reset deletes the cookie of the browser that did it.
- Task 3: every test of `ApiContractTests` and `ProblemDocumentTests` passes; `contract/api.json` holds nine
  operations with the tag `account` (`signUp`, `verifyEmail`, `resendVerification`, `signIn`, `signOut`,
  `getSession`, `forgotPassword`, `resetPassword`, `setLanguage`), read from the file by a script; the started
  process is stopped by its id.

The whole backend suite, `pnpm check`, `pnpm check:full` and the e2e suite were not run, as the rules of the run
say. `ResendVerificationTests` and `RateLimitTests` last ran after Task 1; Task 2 changed nothing they read but
the constructor of `PasswordResetService`.

## Files

Backend, created:

- `Application.Abstractions/Account/IPasswordResetService.cs`, `PasswordResetResultDto.cs`,
  `PasswordResetOutcome.cs`: the port and its types.
- `Application/Account/PasswordResetService.cs`: the two use cases.
- `Application/Account/AccountMailRequest.cs`: the shared request for an e-mail.
- `API.Abstractions/Account/ForgotPasswordRequestDto.cs`, `ResetPasswordRequestDto.cs`: the two bodies.
- `API/Account/ForgotPasswordEndpoint.cs`, `ResetPasswordEndpoint.cs`: the two routes.
- `IntegrationTests/Account/ForgotPasswordTests.cs` (9 tests, 14 cases), `ResetPasswordTests.cs` (12 tests, 22
  cases), `SecretLogTests.cs` (2 tests).

Backend, changed:

- `Application/Account/EmailVerificationService.cs`: `ResendAsync` calls `AccountMailRequest.QueueAsync`.
- `Application/Account/AccountRegistration.cs`: registers the service and `AccountMailRequest`.
- `API/Account/AccountEndpoints.cs`: maps the two routes.
- `API/docs/README.md` and `src/backend/docs/code-architecture.md` (the section "Sessions" only).

Frontend, written by the tools and not by hand:

- `contract/api.json`.
- `src/api/generated/endpoints/account/account.ts`, `mocks/account/account.msw.ts`, `mocks/account/account.ts`
  (changed); `model/forgot-password-body.zod.ts`, `model/forgot-password-request-dto.zod.ts`,
  `model/reset-password-body.zod.ts`, `model/reset-password-request-dto.zod.ts`,
  `mocks/model/forgot-password-request-dto.ts`, `mocks/model/reset-password-request-dto.ts` (new).

No file outside the plan's list was changed.

## Decisions Made

- **The shared block showed.** The block "queue with the mail interval, notify when a row was queued" would have
  been the same nine lines in `ResendAsync` and in `RequestAsync`, so `AccountMailRequest.cs` was created and
  `EmailVerificationService.cs` changed by the call. `SignUpService` has a block of the same kind; it is not a
  file of this plan and was left as it is.
- **The id of a link is read in one form**, the GUID with hyphens that the product writes into a link, as plan 23
  decided for the verification link.
- **The route fails closed.** The use case maps every outcome of the link port other than `Done` to
  `LinkInvalid`, and the endpoint answers 400 `LinkInvalid` for every outcome that is neither `Done` nor
  `Invalid`.
- **The sign-out is not conditional on a session.** On `Done` the route signs the scheme out for every request,
  so the 204 of a browser with no session also carries the deleting `Set-Cookie`. It is the behaviour of the
  sign-out route, and `PostReset_AnyAnswer_IssuesNoSessionCookie` proves that the header gives the cookie no
  value.
- **A password Identity refuses, or five lost writes, is a 500.** `ResetPasswordAsync` throws
  `InvalidOperationException` for both. The use case checks the product's rules first, so the first cannot come
  from a password the rules accept, and it does not catch the exception: it reaches the exception handler as an
  error of the service.
- **The tests post plain JSON** with the member names of the wire (`accountId`, `token`, `newPassword`, `email`),
  so they compiled before the DTOs existed and they prove the wire names.
- **Reset e-mails are found by recipient and subject**, not by the order of the files, so a test with two
  accounts, or with a verification e-mail in the same folder, reads the right link. The test of a second link
  picks the link whose token differs from the first.
- **The older session of the test clock test is one cookie sent by hand.** The reset is posted with no cookie,
  as another browser would, and the cookie of the older session is sent one second before the interval (still
  signed in) and at the interval (signed out, and `PUT language` answers 401).
- **How `SecretLogTests` reads the log.** A logger provider of the test class keeps, for every entry, the
  category, the written message, every named value of the state, the text of the exception and the values of the
  scopes around it. The host of the tests sets `Logging:LogLevel:Default` and the two categories the settings
  file of the host names (`Microsoft.AspNetCore.Hosting.Diagnostics`, `Microsoft.AspNetCore.Routing`) to `Trace`.
  Before a test asserts that nothing was found, it asserts that the capture holds the request line of each of the
  seven routes of the flow, an entry of the product's own code and an entry below `Information`. A failed test
  names the secret, the category, the level and the event id, and never the text of the entry. The address and
  the public address are looked for without regard to letter case. No entry held a secret, so no code was
  changed for it.
- **No entry in `generated-mocks.test.ts`.** Both routes answer with no body, so the generator made handlers
  (`getForgotPasswordMockHandler`, `getResetPasswordMockHandler`) and no response factory.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] `EmailVerificationService.cs` changed by more than the one call**

- **Found during:** Task 1
- **Issue:** The plan allows a change of `EmailVerificationService.cs` "only by the call of `QueueAsync`". With
  the call, the class no longer uses `AccountOptions` and `OutboxSignal`, and the build refuses an unused field
  and an unused using.
- **Fix:** The constructor takes `AccountMailRequest` in place of the options and the signal; the two fields, the
  two usings and one sentence of the class summary follow. `AccountRegistration.cs` registers `AccountMailRequest`.
  The behaviour of `ResendAsync` is the same.
- **Verification:** `ResendVerificationTests` pass unchanged in the verify run of Task 1
- **Committed in:** `3f461f0`

**2. [Rule 3 - Blocking] The port got `ResetAsync` in Task 2, not in Task 1**

- **Found during:** Task 1
- **Issue:** The plan lists `IPasswordResetService.cs` under Task 1 only. A port with both members in Task 1
  would need a body for `ResetAsync` before its tests exist: the real one, which skips the RED run of Task 2, or
  one that throws, which the commit of Task 1 would ship. Plan 23 met the same point and split the port.
- **Fix:** Task 1 declares `RequestAsync` only. Task 2 adds `ResetAsync` to the port and the link port and the
  options to the constructor of the service, after its RED run.
- **Files modified:** `IPasswordResetService.cs` in Task 2 (a file of the plan, listed under Task 1)
- **Committed in:** `3f461f0` and `5df85bc`

**3. [Rule 2 - Stronger proof] The tests of a refused reset prove that no password was set**

- **Found during:** Task 2
- **Issue:** An answer of 400 does not prove that the password stayed as it was, and the token of another account
  and the verification token of the same account are the cases where a mistake would set one.
- **Fix:** `PostReset_WrongLink_Returns400LinkInvalid` signs both accounts in with their old password after all
  seven posts; `PostReset_BadNewPassword_Returns400OnNewPasswordAndKeepsTheLink` and
  `PostReset_WithoutTheRequestHeader_Returns400RequestHeaderMissing` sign in with the old password after the
  refusal; `PostReset_AnyAnswer_IssuesNoSessionCookie` also calls `PUT language`, which answers 401.
- **Files modified:** `ResetPasswordTests.cs`
- **Committed in:** `cf754f1`

**4. [Rule 2 - Docs that stayed true] The API document changed in three more places**

- **Found during:** Task 2
- **Issue:** Beside the table the plan asks for, three places of the same document would have been wrong after
  this plan: "Responsibility" and the `Account/` row named five routes (the dispatch of the run asks for all
  nine), the last paragraph of "Request protection" said that the routes for send-again and forgot-password take
  their limits "in the change that builds each route", and the stamp check item spoke of one window for every
  session after a reset.
- **Fix:** "Responsibility" and the `Account/` row name the nine routes and their classes; the paragraph names the
  four routes with a limit and the two link routes without one; the stamp check item says that the window is
  that of the sessions of other browsers.
- **Files modified:** `ResumeConstructor.Core.API/docs/README.md` (a file of the plan)
- **Committed in:** `5df85bc`

---

**Total deviations:** 4 auto-fixed (2 blocking, 1 stronger proof, 1 docs)
**Impact on plan:** No behaviour differs from the plan and no file outside its list changed. The port, the routes,
the answers and the test names are the planned ones.

Two notes on the way the work was done, which change no result: the whole `ArchitectureTests` project ran twice
although the plan names only its Documentation namespace, and seven source files of Task 1 were first written
through the shell; their line endings are LF like the rest of the repository.

## Issues Encountered

- **The background task of the host ends with exit code 1.** That is the stop by `taskkill`, not a failure of the
  host: it served `/openapi/v1.json` with 200.
- **`generate:check` cannot run in this shell**, as plans 22 and 23 found. Its question was answered by running
  both generators again after the commit, which changed nothing.

## Known Stubs

None. Both routes do their whole work; no value is hardcoded and no text is a placeholder. No test is skipped and
no verify command of the plan was left unrun, so nothing was added to `.planning/WINDOWS.md`.

## For the owner

Nothing in this plan needs a person. The three flagged assumptions of the plan are built as written and are for
the owner to confirm with the other open points of the phase:

- The new password may equal the old one: the product keeps no password history, and no test refuses it.
- Asking for a second link does not end the first: the first link still works after a second e-mail was sent, and
  the use of one ends the other (`PostReset_SecondLinkAfterTheFirstWasUsed_IsLinkInvalid`).
- A reset that is refused, by the password rules or by the link, leaves the session of the browser as it was. For
  the password rules a signed-in browser proves it (`PostReset_SignedInClient_DeletesTheCookieAndReadsSignedOut`).
  For a wrong link the proof is that the answer sets no cookie
  (`PostReset_AnyAnswer_IssuesNoSessionCookie`); no test sends a wrong link from a signed-in browser.

One point the owner may want to know: a reset from a browser signs that browser out and sends the user to sign in
with the new password, as the UI contract says; the other browsers of the account stay signed in for at most
`Session:StampCheckInterval`, five minutes by default.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- The app's pages "Forgot password" and "Reset password" can call `forgotPassword` and `resetPassword` of the
  generated client. Forgot-password shows the same text for every address and handles `429` with `Retry-After`.
  Reset-password maps the field error on `newPassword` (`Required`, `TooShort` with the limit 12, `TooLong` with
  the limit 128) and the problem code `LinkInvalid`; after `204` the browser is signed out, so the app reads the
  session again and shows the visitor's links.
- A use case that queues an e-mail for an account calls `AccountMailRequest.QueueAsync`. `SignUpService` still has
  its own block of the same kind; a later change of that file can move it.
- A backend test that needs a reset link posts the address to the forgot-password route and reads the caught
  e-mail by recipient and the subject "Set a new password"; `ResetPasswordTests.AskForALinkAsync` is a private
  helper that does it.
- A later proof about the log can follow `SecretLogTests`: a logger provider that keeps entries whole, on a host
  set to `Trace`. The shared `CapturedLogs` keeps named values only.
- Lagging docs, not in this plan's list: the document of `Application.Abstractions` does not name
  `IPasswordResetService`; the document of `Application` does not name `PasswordResetService` and
  `AccountMailRequest`; the document of `API.Abstractions` does not name the two request DTOs; the document of
  the integration tests and `src/backend/docs/testing.md` do not name `ForgotPasswordTests`, `ResetPasswordTests`
  and `SecretLogTests`.
- The mock worker and `mock-scenarios.ts` of the app know no scenario of the two operations yet; the plan that
  builds the two pages adds them.

## Self-Check: PASSED

- Every file under "key-files" exists in the worktree: the 27 files of `git diff --name-only 053c581..HEAD` were
  each found.
- The five commits `e627b64`, `3f461f0`, `cf754f1`, `5df85bc` and `eaeebc6` are ancestors of `HEAD`.
- `commits: 5` is measured with `git rev-list --count 053c581dc3fe04702c46afe8c61e0009a00e42fa..HEAD` before the
  commit of this summary. `tokens: 33626` is the count of characters of the added and removed lines of
  `git diff 053c581..eaeebc6`, divided by four.
- Nothing listens on the port of the started host, and its process is gone.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
