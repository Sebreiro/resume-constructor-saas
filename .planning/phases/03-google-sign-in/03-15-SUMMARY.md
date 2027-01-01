---
phase: 03-google-sign-in
plan: 15
subsystem: auth
tags: [dotnet, aspnet-core, session, security-stamp, password, rate-limiting, openapi, generated-client]

requires:
  - phase: 03-google-sign-in
    provides: Plan 03 - `IAccountLoginStore` (`GetSignInMethodsAsync`, `AddPasswordAsync`, `RemovePasswordAsync`) with `LoginChangeOutcome`, the last-way-in rule on the stored row and the new security stamp of a change
  - phase: 03-google-sign-in
    provides: Plan 09 - the problem codes `LastSignInMethod` and `PasswordAlreadySet` of the contract
  - phase: 03-google-sign-in
    provides: Plan 11 and 13 - the Google sign-in flow, the test helper `GoogleFlow` and the contract flow of the generated client
provides:
  - Route `GET /api/account/sign-in-methods` (`SignInMethodsEndpoint`, operation `getSignInMethods`)
  - Route `POST /api/account/set-password` (`SetPasswordEndpoint`, operation `setPassword`) under `ResetPasswordLimitPolicy`
  - Route `POST /api/account/remove-password` (`RemovePasswordEndpoint`, operation `removePassword`)
  - Contract types `SignInMethodsResponseDto`, `SetPasswordRequestDto` and the route constants `ApiRoutes.AccountSignInMethods`, `ApiRoutes.AccountSetPassword`, `ApiRoutes.AccountRemovePassword`
  - Port `ISignInMethodsService` (`GetAsync`, `SetPasswordAsync`, `RemovePasswordAsync`) with `SignInMethodsResultDto`, `WayInChangeResultDto`, `WayInChangeOutcome`, and its use case `SignInMethodsService`
  - `WayInAnswers`, the one mapping from the outcome of a change of a way in to its answer, which issues the session cookie again
  - Test classes `SignInMethodsTests`, `PasswordWayInTests` and `WayInStampTests`
  - The contract copy and the generated client, mocks and schemas of the three operations
affects: [03-17 Google half of the ways to sign in, 03-18 account page of the web app, 03-23, 03-25]

tech-stack:
  added: []
  patterns:
    - "A route that changes a way in answers through `WayInAnswers`: a change that is made signs the principal of the new security stamp in again, so the browser that made it stays signed in and every other session ends at its next stamp check"
    - "A use case decides on what it read, for a clear outcome, and the store port repeats the rule on the stored row; the outcome of the port wins"
    - "A test of two sessions of one account holds each session as the value of its cookie and sends it by hand through a client that keeps no cookie, on a host with a test clock"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/SignInMethodsResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/SetPasswordRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/ISignInMethodsService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SignInMethodsResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/WayInChangeOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/WayInChangeResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SignInMethodsService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/SignInMethodsEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/SetPasswordEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/RemovePasswordEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/WayInAnswers.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignInMethodsTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/PasswordWayInTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Session/WayInStampTests.cs
    - src/frontend/user-app/src/api/generated/model/sign-in-methods-response-dto.zod.ts
    - src/frontend/user-app/src/api/generated/model/set-password-request-dto.zod.ts
    - src/frontend/user-app/src/api/generated/model/set-password-body.zod.ts
    - src/frontend/user-app/src/api/generated/mocks/model/sign-in-methods-response-dto.ts
    - src/frontend/user-app/src/api/generated/mocks/model/set-password-request-dto.ts
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/docs/code-architecture.md
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated-mocks.test.ts
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.faker.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.msw.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts

key-decisions:
  - "A change of a way in that is made answers 204 and sets the session cookie again, persistent, with the new security stamp; no other answer of the two routes sets the session cookie"
  - "Removing the password of an account that has none answers 204, stores nothing, keeps the security stamp and sets no cookie, so no session ends for a request that changed nothing"
  - "A session whose account is gone is ended on all three routes: 401 NotSignedIn and the cookie deleted, also on the read route, as the session rules of the architecture document say"
  - "set-password takes the limit policy of reset-password, so one client address has one count for the two routes that set a password"
  - "remove-password and sign-in-methods take no limit: they check no secret, hash no password and send no e-mail"
  - "The use case checks the length of a new password before it reads the account, and judges nothing else of the password: it is stored as it was typed"
  - "An outcome of the store that the use case does not expect ends as AccountMissing, which ends the session; the store outcome always wins over what the use case read"
  - "No route of the ways in sends an e-mail or asks for the present password"

patterns-established:
  - "WayInAnswers.ToAnswerAsync is the answer of every route that adds or removes a way in; WayInAnswers.EndTheSessionAsync is the answer for a session without an account"
  - "A stamp test moves a test clock past Session:StampCheckInterval and asks the session route with each cookie by hand; it never waits"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "GET /api/account/sign-in-methods needs a session and answers hasPassword and hasGoogle and nothing else, never stored by a cache; the session answer keeps its members"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInMethodsTests.cs#GetSignInMethods_PasswordAccount_AnswersPasswordOnly, #GetSignInMethods_GoogleAccount_AnswersGoogleOnly, #GetSignInMethods_AfterAPasswordIsAdded_AnswersBoth, #GetSignInMethods_WithoutASession_Returns401NotSignedIn, #GetSignInMethods_AccountGone_Returns401AndDeletesTheCookie, #GetSignInMethods_Answer_IsNotStored, #GetSession_OfAnAccountOfThisPhase_HasTheMembersOfPhase2"
        status: pass
  - id: D2
    description: "A password is added only while the account has none, under the length rule of 12 to 128, stored as typed; an account that has one is refused with 409 PasswordAlreadySet and keeps its password"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/PasswordWayInTests.cs#PostSetPassword_GoogleAccount_Returns204AndThePasswordSignsIn, #PostSetPassword_AccountWithAPassword_Returns409PasswordAlreadySet, #PostSetPassword_BrokenLength_Returns400WithTheFieldError, #PostSetPassword_PasswordWithSpacesAtItsEnds_IsStoredAsTyped"
        status: pass
  - id: D3
    description: "A password is removed while a Google link is left, is never removed as the last way in (409 LastSignInMethod, nothing changed), and can be added again"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "PasswordWayInTests#PostRemovePassword_AccountWithBothWays_Returns204AndThePasswordNoLongerSignsIn, #PostRemovePassword_PasswordIsTheLastWayIn_Returns409LastSignInMethodAndChangesNothing, #PostRemovePassword_AccountWithoutAPassword_Returns204AndChangesNothing, #PostRemovePassword_ThenSetPassword_Works"
        status: pass
  - id: D4
    description: "Every change renews the security stamp; the answer issues the cookie of this browser again, so it stays signed in, and every other session ends at its next stamp check; a refused change sets no cookie and ends no session"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/WayInStampTests.cs#PostSetPassword_Done_IssuesTheCookieAgainAndThisBrowserStaysSignedIn, #PostRemovePassword_Done_IssuesTheCookieAgainAndThisBrowserStaysSignedIn, #PostSetPassword_Done_EndsEveryOtherSession, #PostRemovePassword_Done_EndsEveryOtherSession, #PostWayInChange_AnyRefusedChange_SetsNoCookieAndEndsNoSession"
        status: pass
  - id: D5
    description: "The three routes need a session (401 NotSignedIn, never a redirect), end the session of an account that is gone, and stand behind the request header check"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "PasswordWayInTests#PostSetPassword_WithoutASession_Returns401NotSignedIn, #PostSetPassword_AccountGone_Returns401AndDeletesTheCookie, #PostSetPassword_WithoutTheRequestHeader_Returns400RequestHeaderMissing, #PostRemovePassword_WithoutASession_Returns401NotSignedIn, #PostRemovePassword_AccountGone_Returns401AndDeletesTheCookie, #PostRemovePassword_WithoutTheRequestHeader_Returns400RequestHeaderMissing"
        status: pass
  - id: D6
    description: "Setting a password is limited per client address with the limit of the reset route, and the two routes count together"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "PasswordWayInTests#PostSetPassword_OverTheLimit_Returns429WithRetryAfter"
        status: pass
  - id: D7
    description: "No change of a way in sends or queues an e-mail, and none asks for a present password"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "PasswordWayInTests#PostSetPassword_Done_QueuesNoMail, #PostWayInChange_AnyChange_QueuesNoMail"
        status: pass
  - id: D8
    description: "The published document, its committed copy and the generated client hold getSignInMethods, setPassword and removePassword; every new answer is a declared answer of the document"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument, ProblemDocumentTests, ArchitectureTests ContractTypeTests"
        status: pass
      - kind: other
        ref: "src/frontend/user-app: typecheck; src/api/generated-mocks.test.ts in the component project; a second run of generate:api and generate:worker that changed no file"
        status: pass
  - id: D9
    description: "The documents state the rule of the session after a change of a way in, the three routes with their outcomes, and the use case with the rule that is checked twice"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "ArchitectureTests, namespaces Documentation and Projects (links, index tree, project references)"
        status: pass

duration: 31min
completed: 2027-01-01
status: complete

actuals:
  tokens: 42860
  tasks: 3
  commits: 5
commits: 5
plan_head_before: 0748d0913fbf2fc970fbafde353e35a048d4f493
plan_head_after: 53e2c839642bec9dc9326dd26b125ac0c686a692
---

# Phase 3 Plan 15: The password half of "Ways to sign in" Summary

**Three session routes that tell which ways in an account has, add a password to an account without one and remove a password that is not the last way in, with the session cookie of the calling browser issued again after each change**

## Performance

- **Duration:** 31 min
- **Started:** 2027-01-01T02:27:23Z
- **Completed:** 2027-01-01T02:58:00Z
- **Tasks:** 3
- **Commits:** 5 (measured from the recorded base)
- **Files changed:** 31 (14 backend source and test files created, 6 backend files modified, 11 files of the
  contract copy, the generated client and its mock test)
- **Realized size:** 42860 tokens, as characters of the whole diff divided by four; about 7600 of them are the
  contract copy and generated files

## Accomplishments

- `GET /api/account/sign-in-methods` answers `hasPassword` and `hasGoogle` for the account of the session, with
  `Cache-Control: no-store`. The session answer of Phase 2 keeps its members.
- `POST /api/account/set-password` gives a password to an account that has none, under the length rule of a
  sign-up (12 to 128), stored as it was typed. An account that has a password is refused with
  `409 PasswordAlreadySet`, so a password that exists changes only through a reset link.
- `POST /api/account/remove-password` removes the password while a Google link is left. A password that is the
  last way in stays: `409 LastSignInMethod`, and nothing is changed.
- `SignInMethodsService` holds the rules behind the port `ISignInMethodsService`. It decides on the ways in it
  read, and the store repeats the last-way-in rule on the stored row; the outcome of the store wins.
- `WayInAnswers` is the one mapping from the outcome of a change to its answer. A change that is made signs the
  principal of the new security stamp in again: the browser that made the change stays signed in, and every
  other session of the account ends at its next stamp check.
- 33 new test cases in three classes prove it, the stamp rule on a test clock without any waiting.
- The contract copy, the generated client, its mocks and schemas hold the three operations, and three documents
  state the rules.

## Task Commits

1. **Task 1: The ways in of an account and adding a password**
   - `2c48043` test: failing tests for the ways in of an account and adding a password
   - `81d1772` feat: tell the ways in of an account and add a password to one that has none
2. **Task 2: Removing the password, never as the last way in, and the session after a change**
   - `9d0a0bf` test: failing tests for removing a password and the session after a change
   - `8f2d776` feat: remove the password of an account, never as its last way in
3. **Task 3: The contract copy, the generated client and the documents**
   - `53e2c83` feat: publish the ways-in operations to the app and document the session after a change

## TDD Gate Compliance

Tasks 1 and 2 ran test first. The plan's type is `execute`, so the gate applied per task.

- **Task 1 RED** (`2c48043`): `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release
  --no-build --filter-class "*SignInMethodsTests" "*PasswordWayInTests"` ended with exit code 2: 18 cases ran
  and 18 failed, each on the assertion of its planned status, `404` in place of it, because no route was
  mapped. The evidence check answered `RED_EVIDENCE_OK`, reason `target_test_failed`, for
  `PostSetPassword_GoogleAccount_Returns204AndThePasswordSignsIn`. No build, load or fixture fault.
- **Task 1 GREEN** (`81d1772`): the two classes passed with `SessionTests`, 29 of 29, and `ContractTypeTests`
  4 of 4.
- **Task 2 RED** (`9d0a0bf`): `--filter-class "*PasswordWayInTests" "*WayInStampTests"` ended with exit code 2:
  26 cases ran, 11 failed and 15 passed. Each of the 11 is a case of the route that removes a password and
  failed on a Shouldly assertion of its planned status or cookie, because the route was not mapped. The
  evidence check answered `RED_EVIDENCE_OK`, reason `target_test_failed`, for
  `PostRemovePassword_AccountWithBothWays_Returns204AndThePasswordNoLongerSignsIn`.
- **Task 2 GREEN** (`8f2d776`): the plan's four classes passed, 61 of 61.
- **No refactor commit:** nothing needed one.

Two points a reader should know:

- The RED commit of task 1 holds one production file, `ApiRoutes.cs`, with the three route constants. The tests
  name the routes by these constants, so the test project would not compile without them. No behaviour came
  with them: every route answered `404`.
- Of the 15 cases that passed at the RED of task 2, 11 are the cases of task 1 and 4 are new cases that were
  green from the start: the two stamp tests of `set-password` and the two rows of the refusal theory that ask
  `set-password`. The behaviour they prove came with task 1, which built `WayInAnswers` with the cookie it
  issues again. They are proofs the plan asks for and hold the behaviour in place; they did not drive new code.

## What the routes answer

`GET /api/account/sign-in-methods`: `200` with `hasPassword` and `hasGoogle`; `401 NotSignedIn` without a
session, and for a session whose account is gone, which is ended.

| Route | Outcome | Answer | Session cookie | Stored |
|-------|---------|--------|----------------|--------|
| `set-password` | Client address over the limit | `429 RateLimited` with `Retry-After` | Not set | Nothing |
| `set-password` | Password empty, shorter than 12 or longer than 128 | `400 ValidationFailed`, one field error on `newPassword` | Not set | Nothing |
| `set-password` | The account has a password | `409 PasswordAlreadySet` | Not set | Nothing |
| `set-password` | Anything else | `204` | Set again, new stamp | The password and a new stamp |
| `remove-password` | The account has no password | `204` | Not set | Nothing; the stamp is kept |
| `remove-password` | The password is the last way in | `409 LastSignInMethod` | Not set | Nothing |
| `remove-password` | Anything else | `204` | Set again, new stamp | No password, and a new stamp |
| both | No session | `401 NotSignedIn` | Not set | Nothing |
| both | The account of the session is gone | `401 NotSignedIn` | Deleted | Nothing |
| both | No request header | `400 RequestHeaderMissing` | Not set | Nothing |

## Checks and results

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` (after each task's code) | Passed, 0 warnings, 0 errors |
| Task 1: `SignInMethodsTests`, `PasswordWayInTests`, `SessionTests` | 29 of 29 passed |
| Task 1: ArchitectureTests `ContractTypeTests` | 4 of 4 passed |
| Task 2: `PasswordWayInTests`, `WayInStampTests`, `SessionStampTests`, `SignInTests` | 61 of 61 passed |
| The whole ArchitectureTests project, after the last edit of a backend test file | 35 of 35 passed |
| Task 3: `ApiContractTests`, `ProblemDocumentTests` | 19 of 19 passed |
| Task 3: ArchitectureTests, namespaces `Documentation` and `Projects` | 15 of 15 passed |
| Task 3: `corepack pnpm run typecheck` in the app | Passed |
| Task 3: `vitest run --project component src/api/generated-mocks.test.ts` | First start failed: the shared port was in use by the other plan of the wave. Repeated alone once the port was free: 2 of 2 passed |
| A second run of `generate:api` and `generate:worker` | Changed no file (hash of the generated tree, the worker folder and the copy equal before and after) |
| The backend host started for the contract flow | Stopped by its own process id; nothing listens on its port |

The whole backend suite, `pnpm check`, `pnpm check:full` and the browser tests were not run, as the run rules say.

## Decisions Made

- **The cookie after a change.** `WayInAnswers` signs the principal of the new stamp in with the session scheme,
  persistent, exactly as the sign-in route does. `WayInStampTests` also send the cookie from before the change
  after the interval and read it as signed out, so the browser stays signed in only because of the answer.
- **Nothing to remove is `204` without a cookie.** The state that was asked for holds already; the stamp is
  kept, and another browser of the account stays signed in.
- **An account that is gone ends the session on every route,** the read route included. The plan's table says
  "`200` always for a session"; the session rules of the architecture document say that a session whose account
  is gone answers `401 NotSignedIn` and deletes the cookie, and the language route does so. The read route
  follows that rule and declares `401`.
- **One count for the two routes that set a password.** `set-password` takes `ResetPasswordLimitPolicy.Name`, as
  the plan says. A limit is counted per policy and client address, so `set-password` and `reset-password` share
  their permits. The test of the limit proves it, and the API document says it.
- **Unexpected store outcomes end as `AccountMissing`.** `SignInMethodsService` maps `Done`, `PasswordAlreadySet`,
  `PasswordNotSet` and `WouldLeaveNoWayIn`; any other outcome of the store means the account could not be
  changed and ends the session with `401`.
- **The safest default where the plan was silent:** a `Done` outcome without a security stamp is treated as an
  account that is gone, never as a success without a cookie.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Two test names of the plan have two parts, and the test name rule asks for three**
- **Found during:** Task 2
- **Issue:** `AnyRefusedChange_SetsNoCookieAndEndsNoSession` and `AnyChange_QueuesNoMail` break the rule
  `Method_State_Expected` that `TestNameTests` of the architecture tests enforce.
- **Fix:** The tests are `PostWayInChange_AnyRefusedChange_SetsNoCookieAndEndsNoSession` and
  `PostWayInChange_AnyChange_QueuesNoMail`. The rule was not weakened.
- **Files modified:** `WayInStampTests.cs`, `PasswordWayInTests.cs`
- **Commit:** `9d0a0bf`

**2. [Rule 2 - Missing critical] A session whose account is gone was not in the plan's list of answers of the read route**
- **Found during:** Task 1
- **Issue:** The plan gives the read route only `200`. A session whose account row is gone has nothing to
  answer with.
- **Fix:** The read route ends the session and answers `401 NotSignedIn`, as the other two routes do, with a
  test per route (`*_AccountGone_Returns401AndDeletesTheCookie`).
- **Files modified:** `SignInMethodsEndpoint.cs`, `SignInMethodsTests.cs`, `PasswordWayInTests.cs`
- **Commit:** `2c48043`, `81d1772`, `9d0a0bf`

**3. [Rule 1 - Bug] Sentences of the documents that the new routes made wrong**
- **Found during:** Task 3
- **Issue:** The architecture document said "a session ends in three ways", and the API document counted
  thirteen account routes, twelve in the contract and nine with a limit, and said that the limit of the reset
  route has a count of its own.
- **Fix:** Four ways, sixteen routes, fifteen in the contract, ten with a limit, and the sentence that two routes
  with one policy count together. All inside the three documents of the plan's list.
- **Commit:** `53e2c83`

### Notes on the plan's wording

- `ISignInMethodsService.cs` is in the plan's list under task 1. `RemovePasswordAsync` was added to it in task 2,
  with its implementation, so that no commit holds a method that only throws.
- The theory over the refusals has three rows: a password for an account that has one, a password that is too
  short, and the removal of the last way in. The removal that finds no password is not a refusal; its own test
  in `PasswordWayInTests` proves that it sets no cookie and keeps the stamp.
- Tests beyond the plan's list: the account that is gone, per route; the limit test also proves that the reset
  route shares the count; the removed password is compared with a wrong password by status, code, media type,
  body apart from the trace id and answer headers.
- The switch that turns a broken length rule into its limit is repeated privately in `SignInMethodsService`. The
  same switch is private in `PasswordResetService`, and `AccountRules.cs` is not in the plan's list.
- The cross-phase defect register `.planning/WINDOWS.md` was not written: it is a shared file, and this plan
  left no stub, no skipped test and no check that was not run.

## Files changed outside the plan's list

None. Every changed file is in `files_modified` of the plan; the five new generated files are under
`src/frontend/user-app/src/api/generated/`. The evidence files of the failing-test runs are under
`.gsd/tdd-evidence/03-15/`, which ignores itself, and were not committed.

## For the owner

Nothing in this plan needs an action of a person. Three things to know:

- A signed-in user adds a password without being asked for anything else, and no notice e-mail is sent
  (`.planning/QUESTIONS.md`, entry 69). The price is row T-03-58 of the plan's threat register: a stolen session
  can add a password to an account that has none. The change ends every other session at its next stamp check,
  and a reset link takes the account back.
- After a change, another browser of the account keeps working until its next stamp check, at most
  `Session:StampCheckInterval`, five minutes with the committed settings. That is the window the stamp check
  already leaves after a password reset.
- `set-password` and `reset-password` share one count per client address, with the numbers of
  `RateLimits:ForgotPassword`. A client that used up the count with one route is refused by the other until the
  window ends.

## Notes for later plans

- **Plan 17 (the Google half).** Add the methods that connect and disconnect Google to `ISignInMethodsService`
  and `SignInMethodsService`, and answer through
  `WayInAnswers.ToAnswerAsync(result, accountId, authenticationService, httpContext)`. Extend the private
  `OutcomeOf` of `SignInMethodsService` for the store outcomes of a link (`AlreadyLinked`, `KeyInUse`,
  `NotLinked`): today every outcome it does not name ends as `AccountMissing`, which ends the session with `401`.
  `WayInChangeOutcome` has no value for a Google account that another account holds. The race test of the
  last-way-in rule (T-03-56) is plan 17's.
- **The account page of the app.** The generated client has `getSignInMethods` with
  `getGetSignInMethodsQueryOptions`, and the mutations `useSetPassword` and `useRemovePassword`. After a `204`
  of either change the page reads the ways in again; `remove-password` also answers `204` when there was nothing
  to remove. The mock of the read answer is `getGetSignInMethodsResponseMock`.
- **`SecretLogTests`** in `IntegrationTests` lists the routes it calls and is not in this plan's list, so the
  three new routes are not in it. The new code writes no log line; a later plan that touches the class adds
  `set-password`, whose body holds a password.
- **Two documents outside the plan's list** have tables that a later plan of documents brings up to date: the
  port table of `Application.Abstractions/docs/README.md` (no row for `ISignInMethodsService`) and the route
  table of `API.Abstractions/docs/README.md` (no rows for the three routes and the two contract types).
- **Test helpers.** `WayInStampTests` shows how to hold two sessions of one account as cookie values on a test
  clock host: `GoogleFlow.SignInAsync` with a fresh browser client gives the cookie of a Google sign-in, and a
  client that keeps no cookie sends it by hand.
- **Component tests of the wave.** The component project uses one fixed port, so two worktrees cannot run it at
  the same time; the run waits for the port and is repeated.

## Known Stubs

None. Nothing in the changed files is a placeholder, and the three routes are wired to real data.

## Threat Flags

None. The three routes and the trust boundary of the signed-in browser are in the plan's threat model (T-03-56
to T-03-60), and each mitigation of this plan has its test: the last way in
(`PostRemovePassword_PasswordIsTheLastWayIn_Returns409LastSignInMethodAndChangesNothing`), the password that
exists (`PostSetPassword_AccountWithAPassword_Returns409PasswordAlreadySet`), the sessions after a change
(`PostSetPassword_Done_EndsEveryOtherSession` and its pair) and the limit
(`PostSetPassword_OverTheLimit_Returns429WithRetryAfter`). No package was added to a project: the app's packages
were restored from the committed lock file (T-03-SC).

## Self-Check: PASSED

- The 31 changed files exist in the tree.
- The five task commits `2c48043`, `81d1772`, `9d0a0bf`, `8f2d776` and `53e2c83` are ancestors of the head.
- The tree was clean before this file was written.
- The one program started for the contract flow, the backend host, was stopped by its own process id, and
  nothing listens on its port.
