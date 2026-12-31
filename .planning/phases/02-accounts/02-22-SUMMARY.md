---
phase: 02-accounts
plan: 22
subsystem: auth
tags: [aspnetcore, cookie-authentication, session, sign-out, language, authorization, openapi, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 20: the session scheme (SessionAuthentication, SessionCookieEvents, SessionCookieSetup), sign-in, UseAuthentication and UseAuthorization in the pipeline, TestAccounts.CreateVerifiedAsync and SignInAsync"
  - phase: 02-accounts
    provides: "Plan 17 and the account store: IAccountStore.FindByIdAsync, SetLanguageAsync (false for a missing account, InvalidOperationException for a refused write, no retry), QueueMailAsync; IAccountSignInStore.GetSecurityStampAsync"
  - phase: 02-accounts
    provides: "Plan 13 and 16: the request header check, ProblemResults, FieldErrorMapping, AccountRules.CheckLanguage, the route constants and the contract flow"
  - phase: 02-accounts
    provides: "Plan 21: the mail worker with its signal, and CaughtMail.WaitForAsync"
provides:
  - "ISessionService: GetAsync(accountId) returns SessionAccountDto (Email, Language) or null; SetLanguageAsync(accountId, language) returns SetLanguageResultDto (Outcome, Errors) with SetLanguageOutcome (Unknown, Changed, Invalid, AccountMissing); IsStampCurrentAsync(accountId, securityStamp) returns a boolean"
  - "GET /api/account/session, the operation getSession: always 200 with SessionResponseDto (state, email, language) and Cache-Control no-store"
  - "POST /api/account/sign-out, the operation signOut: always 204, deletes the cookie of the calling browser; 400 without the request header"
  - "PUT /api/account/language, the operation setLanguage, with SetLanguageRequestDto (language): 204, 400 ValidationFailed, 401 NotSignedIn, 500; the first route that requires authorization"
  - "SessionAuthentication.TryGetAccountId(principal, out accountId): the one place that reads the account id from the principal"
  - "The contract enum SessionState (Unknown, SignedIn, SignedOut)"
  - "The section Sessions of src/backend/docs/code-architecture.md and the NotSignedIn rule under Errors"
  - "contract/api.json and the generated client, schemas and mocks with getSession, signOut and setLanguage"
affects: [02-23, 02-24, 02-25, 02-26, 02-27]

actuals:
  tokens: 29185
  tasks: 3
  commits: 6
plan_head_before: 8c1fce31e54a840be7bd0830a72c07a945ccc04e
plan_head_after: 23908a672738b8769a998fb4ba5931e0977bea87

tech-stack:
  added: []
  patterns:
    - "A route that needs a session calls RequireAuthorization and reads the account id with SessionAuthentication.TryGetAccountId; a missing session is answered by the scheme with 401, and the status code pages add the problem body with the code NotSignedIn"
    - "A handler that finds the account of a valid session gone signs the request out of the scheme and answers the 401 problem itself through ProblemResults"
    - "The session answer deletes the cookie of every request that reads as signed out and still carries the cookie, so a broken cookie and the cookie of a removed account answer alike"
    - "A use case does not catch and does not retry a write the store refuses; the exception becomes the 500 problem body and no session ends"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/ISessionService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SessionAccountDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SetLanguageResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SetLanguageOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SessionService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/SessionResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/SessionState.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/SetLanguageRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/SessionEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/SignOutEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/LanguageEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs
    - src/frontend/user-app/src/api/generated/model/session-response-dto.zod.ts
    - src/frontend/user-app/src/api/generated/model/session-state.zod.ts
    - src/frontend/user-app/src/api/generated/model/set-language-body.zod.ts
    - src/frontend/user-app/src/api/generated/model/set-language-request-dto.zod.ts
    - src/frontend/user-app/src/api/generated/mocks/model/session-response-dto.ts
    - src/frontend/user-app/src/api/generated/mocks/model/session-state.ts
    - src/frontend/user-app/src/api/generated/mocks/model/set-language-request-dto.ts
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Session/SessionAuthentication.cs
    - src/backend/docs/code-architecture.md
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.faker.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.msw.ts

key-decisions:
  - "The session answer deletes the cookie of any request that reads as signed out and still carries rc_session, not only of a session whose account is gone, so the answer never tells whether a cookie was once valid"
  - "SessionAuthentication.TryGetAccountId has the shape bool with an out Guid and answers false for a principal that is not authenticated or whose id claim is not a Guid in the format D"
  - "The language route ends a session whose account is gone: it signs the request out of the scheme and answers 401 NotSignedIn through ProblemResults"
  - "A language write that the store refuses is not caught and not tried again: the call answers 500 without a code, sets no cookie and keeps the session"
  - "SessionCookieEvents is unchanged: the tests showed no gap, the 401 of a challenge already comes as a problem body with NotSignedIn and no Location"
  - "The doc states the end of every session after a password reset as not built yet, because no request compares the security stamp until plan 24"

patterns-established:
  - "A test class of a route that needs a session sends every request through one helper that fails on a Location header or a status of the 300 range"
  - "A test of a refused store write registers a wrapper of the real port (ActivatorUtilities.CreateInstance of the DAL class) through ResumeApiFactory(testServices:) that throws for the one method"
  - "A test that needs a port of Application.Abstractions reaches it by reflection, because the test project has no reference to that project"

requirements-completed: [ACCT-03, ACCT-04]

coverage:
  - id: D1
    description: "GET /api/account/session always answers 200: SignedIn with the address and the language for a valid session, SignedOut with no other member otherwise; the answer never holds the account id or the stamp"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#GetSession_NoCookie_Returns200SignedOutWithoutOtherMembers"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#GetSession_AfterSignIn_Returns200SignedInWithAddressAndLanguage"
        status: pass
    human_judgment: false
  - id: D2
    description: "A cookie that is broken, or whose account is gone, reads as signed out and is deleted, and the two answers do not differ (prohibition: a visitor never learns whether a cookie was once valid)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#GetSession_BrokenCookie_Returns200SignedOut"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#GetSession_AccountGone_Returns200SignedOutAndDeletesTheCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#GetSession_CookieOfARemovedAccountAndBrokenCookie_AnswerAlike"
        status: pass
    human_judgment: false
  - id: D3
    description: "The session answer carries Cache-Control no-store in every state (T-02-68)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#GetSession_AnyState_IsNotCacheable"
        status: pass
    human_judgment: false
  - id: D4
    description: "POST /api/account/sign-out always answers 204 and deletes the cookie of this browser only; without the request header it answers 400 and the session stays (T-02-70)"
    requirement: ACCT-04
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#PostSignOut_SignedIn_Returns204AndDeletesTheCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#PostSignOut_NoSession_Returns204"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#PostSignOut_WithoutTheRequestHeader_Returns400"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#PostSignOut_OneClient_LeavesTheOtherClientSignedIn"
        status: pass
    human_judgment: false
  - id: D5
    description: "PUT /api/account/language stores a language code for the signed-in account and answers 204; the session answer and the next e-mail use it; a code without texts (fr) is stored as given"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_SignedIn_Returns204AndTheSessionShowsIt"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_LanguageWithoutTexts_IsStored"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_SignedIn_TheNextMailUsesTheNewLanguage"
        status: pass
    human_judgment: false
  - id: D6
    description: "A text that is not shaped like a language code gets 400 with ValidationFailed and one field error Invalid on language, and nothing is stored (T-02-71)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_BadCode_Returns400WithInvalidOnLanguage"
        status: pass
    human_judgment: false
  - id: D7
    description: "A route that needs a session answers a missing session, a broken cookie and the cookie of a removed account with 401 as problem details with the code NotSignedIn and a trace id, never with a redirect or a Location header; the header check answers first (T-02-67, T-02-69, T-02-70)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_NoSession_Returns401NotSignedInAsProblemDetails"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_BrokenCookie_Returns401NotSignedIn"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_AccountGone_Returns401AndDeletesTheCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_WithoutTheRequestHeader_Returns400RequestHeaderMissing"
        status: pass
    human_judgment: false
  - id: D8
    description: "A language write that the store refuses answers 500 as a problem body, sets no cookie and keeps the session; the use case does not retry"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/LanguageTests.cs#PutLanguage_StoreRefusesTheWrite_Returns500AndKeepsTheSession"
        status: pass
    human_judgment: false
  - id: D9
    description: "The use case can tell whether a security stamp is still the account's stamp"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SessionTests.cs#IsStampCurrentAsync_SameAndOtherStamp_AnswersTrueAndFalse"
        status: pass
    human_judgment: false
  - id: D10
    description: "The architecture doc has the section Sessions, which names SessionTests, LanguageTests and SignInTests and links record 0005, and the NotSignedIn rule under Errors"
    requirement: ACCT-03
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Projects"
        status: pass
    human_judgment: true
  - id: D11
    description: "The published document declares every answer of getSession, signOut and setLanguage, the session answer requires only state, and the committed copy and the generated client match it"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*ApiContractTests\" \"*ProblemDocumentTests\""
        status: pass
      - kind: other
        ref: "corepack pnpm run typecheck"
        status: pass
      - kind: other
        ref: "corepack pnpm exec vitest run --project component src/api (62 pass; 2 fail in src/api/generated-mocks.test.ts, a hand-written file outside this plan's list, see Deviations)"
        status: fail
    human_judgment: false

duration: 24min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 22: The session route, sign-out and the language change Summary

**The three routes that live on a session: `GET /api/account/session` (always 200, never cached), `POST
/api/account/sign-out` (always 204) and `PUT /api/account/language`, the first route that requires authorization,
with the 401 problem body `NotSignedIn` in place of any redirect.**

One check of this plan is red in part and is not fixed here, by the rule of the plan: two tests of
`src/frontend/user-app/src/api/generated-mocks.test.ts` fail until that hand-written file names a schema for the
new mock of the session answer. See "Deviations from Plan", item 6.

## Performance

- **Duration:** 24 min
- **Started:** 2026-12-31T11:35:08Z
- **Completed:** 2026-12-31T11:59:00Z
- **Tasks:** 3 of 3
- **Files changed:** 29 (13 backend source and test files, 1 doc, the contract copy, 14 generated files)

## Accomplishments

- `ISessionService` with `SessionService`: it reads the account of a session, changes the language of an account
  after the shape check of `AccountRules.CheckLanguage`, and compares a security stamp with the stored one. It is
  scoped and registered in `AccountRegistration`.
- `SessionEndpoint` (`getSession`): always `200` with `SessionResponseDto`. A valid session answers `SignedIn` with
  the address and the language; everything else answers `SignedOut` with no other member. The answer carries
  `Cache-Control: no-store`. A request that reads as signed out and still carries `rc_session` gets the cookie
  deleted.
- `SignOutEndpoint` (`signOut`): always `204`, signs the request out of the session scheme, so the cookie of the
  calling browser is deleted and no other session ends.
- `LanguageEndpoint` (`setLanguage`): requires authorization, declares 204, 400, 401 and 500. `Changed` answers
  `204`, `Invalid` answers the validation problem with one field error on `language`, and a session whose account
  is gone is ended and answers `401` with `NotSignedIn`.
- `SessionAuthentication.TryGetAccountId`: the one place that reads the account id from the principal.
- The 401 of a route that needs a session is proven for the first time: a problem body with `NotSignedIn`, a
  `traceId`, no `Location` header and no status of the 300 range. `SessionCookieEvents` needed no change.
- `src/backend/docs/code-architecture.md` has the section "Sessions" and the `NotSignedIn` rule under "Errors", and
  two new items in the review checklist.
- `contract/api.json` and the generated client, schemas and mocks hold the three new operations.

## Task Commits

1. **Task 1: the session answer and sign-out** (TDD)
   - `9e91955` test(02-22): add failing tests for the session answer and sign-out
   - `c8bec50` feat(02-22): answer the session and sign out
2. **Task 2: the language of the account and the 401 of a missing session** (TDD)
   - `150627b` test(02-22): add failing tests for the language of the account and the 401 of a missing session
   - `b45d4df` test(02-22): add a failing test for a language write the store refuses
   - `4177ec5` feat(02-22): change the language of the account behind a session
3. **Task 3: the contract copy and the generated client**
   - `23908a6` chore(02-22): write the contract copy and the client for the session routes

## TDD record

The evidence of the RED runs is in `.gsd/tdd-evidence/02-22/` of the worktree (ignored by git): the JUnit reports,
the console output and the records the classifier read.

| Task | RED run | Result | Classifier |
|------|---------|--------|------------|
| 1 | `--filter-class "*SessionTests"` | exit 2; 11 cases, 11 failed, all on a Shouldly assertion (10 read 404 of a route that was not mapped, 1 found no port type) | `RED_EVIDENCE_OK`, `target_test_failed` |
| 2 | `--filter-class "*LanguageTests"` | exit 2; 11 cases of 8 methods, 11 failed, all on the status assertion (404 of a route that was not mapped) | `RED_EVIDENCE_OK`, `target_test_failed` |
| 2 | `--filter-method "*PutLanguage_StoreRefusesTheWrite_Returns500AndKeepsTheSession"` | exit 2; 1 case, 1 failed on the status assertion (404 where 500 is planned) | `RED_EVIDENCE_OK`, `target_test_failed` |

No RED run failed for a build, discovery or fixture reason. Each GREEN commit followed its RED commit, and no
refactor commit was needed.

## Checks

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | exit 0 |
| Task 1 verify: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*SessionTests" "*SignInTests" "*RequestHeaderTests"` | exit 0; 40 of 40 pass |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*ContractTypeTests"` (after Task 1) | exit 0; 4 of 4 pass |
| Task 2 verify, part 1: `--filter-class "*LanguageTests" "*SessionTests" "*ProblemDocumentTests"` | exit 0; 29 of 29 pass |
| Task 2 verify, part 2: `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Projects` | exit 0; 15 of 15 pass |
| ArchitectureTests, namespaces `Sources` and `Types` (after Task 2) | exit 0; 7 of 7 and 4 of 4 pass |
| Task 3 verify, part 1: `--filter-class "*ApiContractTests" "*ProblemDocumentTests"` | exit 0; 19 of 19 pass |
| Task 3 verify, part 2: `corepack pnpm run typecheck` | exit 0 |
| Task 3 verify, part 3: `corepack pnpm exec vitest run --project component src/api` | **exit 1; 62 of 64 pass, 2 fail**, both in `src/api/generated-mocks.test.ts` (Deviations, item 6) |
| `corepack pnpm run generate:check` | did not run: the script starts `pnpm`, which is not on the path of this shell (`spawnSync pnpm ENOENT`). Done by hand in its place: `generate:api` and `generate:worker` ran again after the commit and `git status` showed no change |
| All backend tests of the plan in one run after Task 3: `--filter-class "*SessionTests" "*SignInTests" "*RequestHeaderTests" "*LanguageTests" "*ApiContractTests" "*ProblemDocumentTests"` | exit 0; 71 of 71 pass |
| Every build of the runs above | no warning and no error |
| The started host | started on `http://127.0.0.1:5391` with its database file and mail folder in a new folder of the scratch space; stopped with `taskkill //PID 21592 //F` after the copy was written; the port was free afterwards |

The whole backend suite, `pnpm check`, `pnpm check:full` and the e2e suite were not run, as the rules of the run
say.

## Files

Backend, created:

- `Application.Abstractions/Account/ISessionService.cs`, `SessionAccountDto.cs`, `SetLanguageResultDto.cs`,
  `SetLanguageOutcome.cs`: the port and its types.
- `Application/Account/SessionService.cs`: the use cases.
- `API.Abstractions/Account/SessionResponseDto.cs`, `SessionState.cs`, `SetLanguageRequestDto.cs`: the contract.
- `API/Account/SessionEndpoint.cs`, `SignOutEndpoint.cs`, `LanguageEndpoint.cs`: the three routes.
- `IntegrationTests/Account/SessionTests.cs` (11 tests) and `LanguageTests.cs` (9 test methods, 12 cases).

Backend, changed:

- `Application/Account/AccountRegistration.cs`: registers `ISessionService`.
- `API/Account/AccountEndpoints.cs`: `MapAccount` maps the three new routes.
- `API/Session/SessionAuthentication.cs`: `TryGetAccountId`.
- `src/backend/docs/code-architecture.md`: the section "Sessions", the rule under "Errors", two review items.

Frontend: `contract/api.json` and the files under `src/api/generated/` listed in the frontmatter, all written by
the tools, none by hand.

`API/Session/SessionCookieEvents.cs` is in the plan's list and was not changed.

## Decisions Made

- **The session answer deletes the cookie of every signed-out request that carries it.** See Deviations, item 1.
- **`TryGetAccountId` is `bool` with `out Guid`.** It answers false for a principal that is not authenticated and
  for an id claim that is not a Guid in the format `D`, the format `CreatePrincipal` writes.
- **The language route ends the session of a removed account.** The handler signs the request out and answers
  the 401 problem through `ProblemResults`, so the answer has the same body as the 401 of the scheme.
- **A refused write is a 500.** The dispatch note says the account port throws `InvalidOperationException` for a
  write that loses to another one and does not retry. The safest reading was taken: the use case neither catches
  nor retries, so the caller gets `500`, nothing is stored and no session ends. A retry would need a rule about
  which write wins, which the context file does not give.
- **The mail test queues through the port.** It waits for the verification e-mail of its own sign-up first, then
  queues a reset e-mail through `IAccountStore.QueueMailAsync`, which signals nobody, and reads the stored row.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical functionality] The session answer also deletes a broken cookie**
- **Found during:** Task 1
- **Issue:** The action of Task 1 signs the scheme out only when the account of a valid cookie is gone. The
  plan's own truth says a broken cookie is deleted too, and its prohibition says a visitor never learns from the
  answer whether a cookie was once valid. With the action as written, a `Set-Cookie` header would tell a cookie
  that was once valid from one that never was.
- **Fix:** `SessionEndpoint` signs the scheme out for every request that reads as signed out and carries
  `rc_session`. An eleventh test, `GetSession_CookieOfARemovedAccountAndBrokenCookie_AnswerAlike`, proves the two
  answers are alike, and the broken-cookie test asserts the deletion.
- **Files modified:** `API/Account/SessionEndpoint.cs`, `IntegrationTests/Account/SessionTests.cs`
- **Commits:** `9e91955`, `c8bec50`

**2. [Rule 2 - Missing critical functionality] A test of a write the store refuses**
- **Found during:** Task 2
- **Issue:** The plan has no behaviour for the case the dispatch note names: the port throws on a concurrency
  failure and does not retry. Without a proof, a later change could report such a write as stored or take it for
  a missing account and end the session.
- **Fix:** A ninth test method, `PutLanguage_StoreRefusesTheWrite_Returns500AndKeepsTheSession`, on a host whose
  account port refuses the write: `500` as a problem body without a code and without the text of the failure, no
  `Set-Cookie`, and the session still reads signed in with the old language. The doc comments of the port and
  the use case state it.
- **Files modified:** `IntegrationTests/Account/LanguageTests.cs`, `Application.Abstractions/Account/ISessionService.cs`,
  `Application/Account/SessionService.cs`
- **Commits:** `b45d4df`, `4177ec5`

**3. [Rule 2 - Stronger proof] Every answer of both test classes is checked for a redirect**
- **Found during:** Tasks 1 and 2
- **Issue:** The acceptance says no answer of the three routes has a `Location` header; the plan's tests assert
  that in one test only.
- **Fix:** The one send helper of each class fails on a `Location` header or a status of the 300 range.
  `PostSignOut_WithoutTheRequestHeader_Returns400` also asserts that the session stays and that the same call
  with the header answers `204`, and `PutLanguage_WithoutTheRequestHeader_...` asserts that the same call with
  the header answers `401`, so both tests fail for the right reason before the route exists.
- **Commits:** `9e91955`, `150627b`

**4. [Docs rule] "A password reset ends every session" is written as not built yet**
- **Found during:** Task 2
- **Issue:** The plan asks the section "Sessions" to state that a password reset ends every session through the
  security stamp. No request compares the stamp yet (plan 24), and the documentation rules say a doc describes
  what the repository does now and marks a rule for code that does not exist.
- **Fix:** The bullet starts with "Not built yet" and says what exists today: the stamp in the principal and
  `ISessionService.IsStampCurrentAsync`. Plan 24 removes the mark when it wires the comparison.
- **Files modified:** `src/backend/docs/code-architecture.md`
- **Commit:** `4177ec5`

**5. [Docs rule] Two review items added to the doc**
- **Found during:** Task 2
- **Issue:** The section "Sessions" states two rules no tool checks ("no Identity type above DAL", which record
  0005 already calls unchecked, and "a new route of one account requires authorization"). The doc lists every
  such rule once more under "Review checklist".
- **Fix:** Both items were added to the checklist. The sentence about `NotSignedIn` under "Errors" stands after
  the bullet that counts "the four rules above", so that count stays true.
- **Commit:** `4177ec5`

### Not fixed, by the rule of the plan

**6. Two tests of `src/api/generated-mocks.test.ts` fail after the client was generated again**
- **Found during:** Task 3, the last part of its verify command
- **Issue:** The session answer is the first account answer with a JSON body, so the generator now writes a mock
  factory `getGetSessionResponseMock`. The hand-written test `src/frontend/user-app/src/api/generated-mocks.test.ts`
  requires a schema in its table `schemaOfMock` for every generated factory:
  `every generated mock factory has a schema to check against` fails because the table has no entry for the new
  factory, and `every generated mock passes its own Zod schema` fails for the same reason (seven seeds, no schema
  to parse with).
- **Why it is not fixed here:** the file is a hand-written file of `src/api` and is not in this plan's list. The
  plan says to edit no hand-written file of `src/api`, and the rules of the run say to make no fix outside the
  list. Plan 26 lists this file and has the step "add the account tag to `generated-mocks.test.ts`".
- **What the fix is:** one import and one entry in that file:
  `getGetSessionResponseMock: SessionResponseDto`, with `SessionResponseDto` from
  `./generated/model/session-response-dto.zod`. By reading the generated code the mock fits the schema: `state`
  is one of the enum values, and `email` and `language` are a string or `null`, which the schema allows
  (`nullish`). This was not run.
- **Effect until then:** `corepack pnpm exec vitest run --project component src/api` exits 1 with 62 of 64
  passing, so `pnpm check` of the app is red on this branch until that entry exists. The type check passes, and
  the backend contract tests pass.

No check, rule or test was weakened, skipped or disabled.

## Issues Encountered

- **Build errors on the first build of a test file**, fixed in the code: a line over 120 characters and a `var`
  rule in `SessionTests.cs`; the member order rule (`SCR0008`) in the nested test store of `LanguageTests.cs`,
  whose constructor became `public`.
- **`generate:check` cannot run in this shell**: `tooling/check-generated.ts` starts `pnpm`, and only
  `corepack pnpm` is on the path here. The same comparison was made by hand (see Checks).
- **A scripted file patch inside a shell command failed** on a backtick in the text and changed nothing. The
  patches were then written as script files in the scratch space and run from there.

## Known Stubs

None. No changed file holds a placeholder, an empty stand-in value or a "to do" note.

## Threat Flags

None. The three routes and their surface are the ones of the plan's threat model: T-02-67 (the language route
requires authorization; three tests), T-02-68 (no-store), T-02-69 (401 problem, no `Location`), T-02-70 (the
header check; two tests), T-02-71 (the request DTO has one member and the answer DTO three). No package was
installed (T-02-SC).

## For the owner

Nothing in this plan needs a person. The one open item, the two red tests of `generated-mocks.test.ts`, is
resolved by the step plan 26 already has.

## Notes for later plans

- **Plan 26 (or an earlier plan, if the orchestrator prefers):** add
  `getGetSessionResponseMock: SessionResponseDto` to `schemaOfMock` in
  `src/frontend/user-app/src/api/generated-mocks.test.ts`. Until then the component tests of `src/api` are red.
- **Plan 24:** wire `ISessionService.IsStampCurrentAsync` into the session scheme, then remove "Not built yet"
  from the last but one bullet of the section "Sessions" in `src/backend/docs/code-architecture.md`. The setting
  `Session:StampCheckInterval` exists and is read by nothing yet.
- **A route that needs a session** copies `LanguageEndpoint`: `RequireAuthorization()`,
  `ProducesProblem(401)`, `SessionAuthentication.TryGetAccountId`, and for an account that is gone a sign-out of
  the scheme with `ProblemResults.Problem(statusCode: 401, code: ProblemCode.NotSignedIn)`.
- **`IAccountStore.SetLanguageAsync` can throw `InvalidOperationException`**; the language route lets it become
  a `500`. A plan that wants a retry needs a rule for which write wins.
- **The app** reads who is signed in only from `getSession`; the answer has `state` always and `email` and
  `language` only for `SignedIn`. The generated schema is `SessionResponseDto` in
  `src/api/generated/model/session-response-dto.zod.ts`.
- **Docs that lag, outside this plan's list:**
  `src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md` still says "No route needs a
  session yet, so no test reaches the two events" and does not name the session, sign-out and language routes
  or `TryGetAccountId`; `ResumeConstructor.Core.Application.Abstractions/docs/README.md` still says it holds one
  port; the document of `ResumeConstructor.Core.IntegrationTests` does not name the two new test classes.
- **Test helpers are private copies.** `SessionTests` and `LanguageTests` each hold their own `Answer` class and
  send helper, because `Infrastructure/` was outside the list. A later plan with that folder in its list can
  move them there.

## Self-Check: PASSED

- The six commits `9e91955`, `c8bec50`, `150627b`, `b45d4df`, `4177ec5` and `23908a6` are ancestors of the head.
- Every file of the diff from `8c1fce3` to the head exists, and every one of them is in the plan's list.
- `commits: 6` is measured with `git rev-list --count 8c1fce31e54a840be7bd0830a72c07a945ccc04e..HEAD` before the
  commit of this file.
- The work tree was clean after the last task commit, and no started program is left running.
