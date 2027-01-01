---
phase: 03-google-sign-in
plan: 17
subsystem: auth
tags: [dotnet, aspnet-core, google, oidc, session, security-stamp, account-linking, openapi, generated-client]

requires:
  - phase: 03-google-sign-in
    provides: Plan 03 - `IAccountLoginStore` (`AddLoginAsync`, `RemoveLoginAsync`, `FindByLoginAsync`, `GetSignInMethodsAsync`) with `LoginChangeOutcome`, the unique key by provider and subject, the last-way-in rule on the stored row and the new security stamp of a change
  - phase: 03-google-sign-in
    provides: Plan 09 - the problem codes `NotSignedIn`, `LastSignInMethod` and `GoogleAlreadyConnected`, and the result codes `connected` and `google-in-use` of `GoogleResultCodes`
  - phase: 03-google-sign-in
    provides: Plan 11 - the start route, the callback, the flow cookie with a purpose and an account id (`GoogleCookies`, `GoogleFlowState`), `GoogleRedirects.Send`, the Google stand-in and the test helper `GoogleFlow`
  - phase: 03-google-sign-in
    provides: Plan 15 - `ISignInMethodsService`, `SignInMethodsService`, `WayInAnswers` and the route that removes a password
provides:
  - The purpose `GooglePurpose.Connect` of `POST /api/account/google/start`, with the answers `401 NotSignedIn` and `409 GoogleAlreadyConnected`
  - The connect branch of `GET /api/account/google/callback`, which ends on `/account?google=<result>` with `connected`, `google-in-use`, `cancelled` or `failed`
  - Port `IGoogleConnectService` (`CheckAsync`, `ConnectAsync`) with `GoogleConnectOutcome` and `GoogleConnectResultDto`, and its use case `GoogleConnectService`
  - Route `POST /api/account/google/unlink` (`GoogleUnlinkEndpoint`, operation `googleUnlink`) and the route constant `ApiRoutes.AccountGoogleUnlink`
  - `ISignInMethodsService.DisconnectGoogleAsync`
  - `GoogleRedirects.AccountPage` and `GoogleRedirects.AccountPath`
  - Test helpers `GoogleFlow.ConnectAsync`, `GoogleFlow.ConnectBody`, `GoogleFlow.StartAsync(client, body)`, `GoogleFlow.ConnectPurpose` and `GoogleFlow.AccountPage`
  - Test classes `GoogleConnectTests` and `GoogleUnlinkTests`
  - The contract copy and the generated client and mocks with the purpose `Connect` and the operation `googleUnlink`
affects: [03-18 account page of the web app, 03-20 documents, 03-23 secret log tests, 03-25]

tech-stack:
  added: []
  patterns:
    - "A trip to Google that acts for a signed-in account keeps the id of that account in the flow cookie at the start, and the callback acts only when the session of the browser is that account, checked before the provider is called"
    - "The callback decides the page of its redirect by the purpose of the flow cookie: the account page for a connect, the sign-in page for everything else and without a flow cookie"
    - "A use case that links an identity reads the subject alone, so no address can change an outcome"
    - "A proof that a provider was not called: the test redeems the code at the stand-in afterwards and gets 200"
    - "A race of two requests is sent many times on one host, and the account gets both ways back through the port before each round"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/IGoogleConnectService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleConnectOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleConnectResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/GoogleConnectService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleUnlinkEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleConnectTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleUnlinkTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GooglePurpose.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/ISignInMethodsService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SignInMethodsService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleStartEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleCallbackEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleRedirects.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/GoogleFlow.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.msw.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/model/google-purpose.ts
    - src/frontend/user-app/src/api/generated/model/google-purpose.zod.ts
    - src/frontend/user-app/src/api/generated/model/google-start-body.zod.ts
    - src/frontend/user-app/src/api/generated/model/google-start-request-dto.zod.ts

key-decisions:
  - "A connect links only when the session of the browser at the callback is the account the flow cookie names; without a session and with the session of another account it ends as failed before the provider is called, so the code is not redeemed"
  - "A connect always ends on /account under the public address from the moment its flow cookie is read, also for another state value; without a readable flow cookie and over the limit of callbacks the redirect stays /sign-in?google=failed"
  - "The start of a connect is judged before the provider is asked: 401 without a session, 409 GoogleAlreadyConnected for an account with a link, and a session whose account is gone is ended; none sets a flow cookie"
  - "The flow cookie of a connect holds no return path, whatever the body holds"
  - "GoogleConnectService reads the subject of the identity and nothing else: no address is compared, and the verified flag of Google is not asked"
  - "A link that appeared between the start and the callback: to the same Google account ends as connected with no change, no new stamp and no cookie; to another Google account ends as failed"
  - "An error value of the provider is read before the session, so a cancelled connect answers cancelled also when the session is gone; nothing is stored either way"
  - "An account that is gone at the callback of a connect ends as failed; the callback does not end the session, which the next stamp check does"
  - "The unlink route takes no limit and answers through WayInAnswers, as remove-password does"
  - "AccountLoginStore.cs is unchanged: the race test passed against the store as plan 03 built it"

patterns-established:
  - "GoogleRedirects.AccountPage(options, code) is the address of every end of a connect; a product route that redirects still goes through GoogleRedirects.Send"
  - "A test of a connect starts with GoogleFlow.ConnectBody() and reads the flow cookie through GoogleCookies.TakeFlow on a DefaultHttpContext"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The start with the purpose Connect needs a session (401 NotSignedIn, no flow cookie), refuses an account that has a Google link (409 GoogleAlreadyConnected), ends the session of an account that is gone, and keeps the account id and no return path in the flow cookie"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleConnectTests.cs#PostStart_ConnectWithoutASession_Returns401NotSignedInAndSetsNoFlowCookie, #PostStart_ConnectWhenGoogleIsConnected_Returns409GoogleAlreadyConnected, #PostStart_ConnectAccountGone_Returns401AndDeletesTheSessionCookie, #PostStart_Connect_IgnoresTheReturnPath"
        status: pass
  - id: D2
    description: "A connect links the Google account by its subject to the account of the session; the address of the Google account may be any address, the account keeps its own, and the verified flag of Google is not asked"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleConnectTests#Callback_Connect_LinksTheGoogleAccountAndRedirectsToTheAccountPageWithConnected, #Callback_ConnectGoogleAccountWithAnotherAddress_LinksAndTheAccountKeepsItsAddress, #Callback_ConnectGoogleDoesNotVerifyTheAddress_StillLinks"
        status: pass
  - id: D3
    description: "One Google account is linked to at most one account and one account has at most one Google link: a Google account of another account ends as google-in-use and links nothing, and a link that appeared since the start changes nothing"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleConnectTests#Callback_ConnectGoogleAccountOfAnotherAccount_RedirectsWithGoogleInUseAndLinksNothing, #Callback_ConnectSameGoogleAccountLinkedMeanwhile_RedirectsWithConnectedAndChangesNothing, #Callback_ConnectAnotherGoogleAccountLinkedMeanwhile_RedirectsWithFailedAndKeepsTheLink"
        status: pass
  - id: D4
    description: "A connect never links to another account than the one that started it: another state, a signed-out browser and the session of another account end as failed, and for the last two the provider is not called"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleConnectTests#Callback_ConnectAnotherState_RedirectsWithFailed, #Callback_ConnectAfterASignOut_RedirectsWithFailedAndLinksNothing, #Callback_ConnectWithTheSessionOfAnotherAccount_RedirectsWithFailedAndLinksNothing"
        status: pass
  - id: D5
    description: "Every end of a connect is a 302 to /account under the public address with one result, whatever the Host header says; a cancelled and a refused connect link nothing; a callback over the limit keeps the redirect of plan 11"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleConnectTests#Callback_ConnectAnyOutcome_RedirectsUnderThePublicAddressToTheAccountPage (6 rows), #Callback_ConnectCancelled_RedirectsToTheAccountPageWithCancelled, #Callback_ConnectCodeTheProviderRefuses_RedirectsWithFailed, #Callback_ConnectOverTheLimit_RedirectsUnderThePublicAddressAndLinksNothing"
        status: pass
  - id: D6
    description: "A connect and a disconnect that are made renew the security stamp and issue the cookie of this browser again; every other session ends at its next stamp check"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleConnectTests#Callback_Connect_IssuesTheCookieAgainAndEndsEveryOtherSession; ResumeConstructor.Core.IntegrationTests/Google/GoogleUnlinkTests.cs#PostUnlink_Done_IssuesTheCookieAgainAndEndsEveryOtherSession"
        status: pass
  - id: D7
    description: "No connect starts a sign-up, makes an account, sends an e-mail or writes a value of the trip to a log; no disconnect sends an e-mail"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleConnectTests#Callback_ConnectAnyOutcome_SetsNoPendingSignUpCookieAndMakesNoAccount (6 rows), #Callback_Connect_QueuesNoMail, #Callback_ConnectAnyOutcome_WritesNoSecretToALog; GoogleUnlinkTests#PostUnlink_Done_QueuesNoMail"
        status: pass
  - id: D8
    description: "Google is disconnected while a password is left, never as the last way in (409 LastSignInMethod, nothing changed); an account without a link answers 204 without a change; afterwards the Google account opens no account and can be connected again, to this account or to another"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleUnlinkTests#PostUnlink_AccountWithBothWays_Returns204AndGoogleNoLongerOpensTheAccount, #PostUnlink_GoogleIsTheLastWayIn_Returns409LastSignInMethodAndChangesNothing, #PostUnlink_AccountWithoutGoogle_Returns204AndChangesNothing, #PostUnlink_ThenConnectAnotherGoogleAccount_Works, #PostUnlink_ThenTheGoogleAccountConnectsToAnotherAccount_Works"
        status: pass
  - id: D9
    description: "The unlink route needs a session (401 NotSignedIn), ends the session of an account that is gone and stands behind the request header check"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleUnlinkTests#PostUnlink_WithoutASession_Returns401NotSignedIn, #PostUnlink_AccountGone_Returns401AndDeletesTheSessionCookie, #PostUnlink_WithoutTheRequestHeader_Returns400RequestHeaderMissing"
        status: pass
  - id: D10
    description: "The removal of the password and the disconnect of Google at the same moment leave one way in: one request is answered 204 and the other 409 LastSignInMethod"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleUnlinkTests#RemovePasswordAndUnlink_AtTheSameTime_LeaveOneWayIn (24 rounds in one run; 8 runs of the class, 192 rounds, all one 204 and one 409)"
        status: pass
  - id: D11
    description: "The published document, its committed copy and the generated client hold the purpose Connect, the answers 401 and 409 of googleStart and the operation googleUnlink"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument, ProblemDocumentTests, UnpublishedRouteTests"
        status: pass
      - kind: other
        ref: "src/frontend/user-app: typecheck; src/api/generated-mocks.test.ts in the component project; a second run of generate:api and generate:worker that changed no file"
        status: pass
  - id: D12
    description: "The documents state the connect branch of the start and of the callback, the route that disconnects Google, the route counts and the two use cases"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "ArchitectureTests, the whole project (35 of 35), which holds the namespaces Documentation and Projects (links, index tree, project references)"
        status: pass

duration: 32min
completed: 2027-01-01
status: complete

actuals:
  tokens: 48401
  tasks: 3
  commits: 5
commits: 5
plan_head_before: 71e4c54778a6a5372b9e5a0b3b8d472e00e8dff8
plan_head_after: a034d2e1ccd7c9c211373996916ad7731c184ecb
---

# Phase 3 Plan 17: The Google half of "Ways to sign in" Summary

**A signed-in user connects a Google account through the same trip as a sign-in, linked by its subject and only when the session at the callback is the account the flow cookie names, and disconnects it through `POST /api/account/google/unlink`, never as the last way in**

## Performance

- **Duration:** about 32 min
- **Started:** 2027-01-01T03:18:56Z
- **Completed:** 2027-01-01T03:51:00Z
- **Tasks:** 3
- **Commits:** 5 (measured from the recorded base)
- **Files changed:** 27 (7 backend source and test files created, 12 backend files modified, 8 files of the
  contract copy and the generated client)
- **Realized size:** 48401 tokens, as characters of the whole diff divided by four; about 2800 of them are the
  contract copy and generated files. The plan estimated 62000.

## Accomplishments

- `POST /api/account/google/start` takes the purpose `Connect`. It needs a session (`401 NotSignedIn`),
  refuses an account that has a Google link (`409 GoogleAlreadyConnected`) and ends the session of an account
  that is gone, all before the identity provider is asked and without a flow cookie. The flow cookie of a
  connect holds the id of the account of the session and no return path.
- `GET /api/account/google/callback` branches on the purpose of the flow cookie after the state check. For a
  connect it reads the session of the browser and ends as `failed`, before the provider is called, when there
  is no session or it is the session of another account. Otherwise `GoogleConnectService` redeems the code and
  links the Google account to the account of the session.
- Every end of a connect is a `302` to `/account?google=<result>` under the public address, through
  `GoogleRedirects.Send`: `connected`, `google-in-use`, `cancelled` or `failed`.
- `GoogleConnectService` reads the subject of the identity and nothing else. It compares no address and does
  not ask the verified flag. The store's unique key decides `google-in-use`.
- A connect that is made gives the account a new security stamp, and the callback issues the session cookie
  again: this browser stays signed in, and every other session ends at its next stamp check.
- `POST /api/account/google/unlink` (`googleUnlink`) removes the Google link while a password is left. A link
  that is the last way in stays: `409 LastSignInMethod`, and nothing is changed. An account without a link
  answers `204` without a change. The route answers through `WayInAnswers`.
- `ISignInMethodsService.DisconnectGoogleAsync` checks the last-way-in rule on the ways in it read, and the
  login port checks it again on the stored row.
- 42 new test cases in two classes prove it: 31 in `GoogleConnectTests` and 11 in `GoogleUnlinkTests`.
- The contract copy, the generated client and its mocks hold the purpose `Connect` and the operation
  `googleUnlink`, and two documents state the rules.

## Task Commits

1. **Task 1: A signed-in user connects a Google account**
   - `502a880` test: failing tests for connecting a Google account
   - `635f0dc` feat: connect a Google account to the signed-in account
2. **Task 2: Disconnecting Google, never as the last way in**
   - `a54a677` test: failing tests for disconnecting a Google account
   - `ad518f4` feat: disconnect the Google account, never as the last way in
3. **Task 3: The contract copy, the generated client and the documents**
   - `a034d2e` feat: publish the connect and the disconnect in the contract copy, the client and the docs

## TDD Gate Compliance

Tasks 1 and 2 ran test first. The plan's type is `execute`, so the gate applied per task.

- **Task 1 RED** (`502a880`): `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release
  --no-build --filter-class "*GoogleConnectTests"` ended with exit code 2: 31 cases ran and 31 failed, each on
  a Shouldly assertion of its planned status. The start route answered `400` for the purpose `Connect`, which
  the contract did not hold. The evidence check answered `RED_EVIDENCE_OK`, reason `target_test_failed`, for
  `Callback_Connect_LinksTheGoogleAccountAndRedirectsToTheAccountPageWithConnected`. No build, load or fixture
  fault.
- **Task 1 GREEN** (`635f0dc`): the plan's five classes passed, 95 of 95, at the first run.
- **Task 2 RED** (`a54a677`): `--filter-class "*GoogleUnlinkTests"` ended with exit code 2: 11 cases ran and 11
  failed, each on a Shouldly assertion of its planned answer. The route was not mapped, so the host answered
  `404`; in one case the second connect was refused `409` because nothing had been unlinked. The evidence check
  answered `RED_EVIDENCE_OK`, reason `target_test_failed`, for
  `PostUnlink_AccountWithBothWays_Returns204AndGoogleNoLongerOpensTheAccount`.
- **Task 2 GREEN** (`ad518f4`): the plan's four classes passed, 46 of 46, at the first run.
- **No refactor commit:** nothing needed one.

Two points a reader should know:

- The first evidence check of task 1 answered `INVALID_RED`, reason `no_target_test_failure`. The record named
  the target by the bare method name, and the report names a case as `class#class.method`. The record was
  written again with that full name and the check answered `RED_EVIDENCE_OK`. No test and no code was changed
  between the two checks, and no production file was edited before the second one.
- The RED commit of task 2 holds one production file, `ApiRoutes.cs`, with the route constant
  `AccountGoogleUnlink`. The tests name the route by it, so the test project would not compile without it. No
  behaviour came with it: the route answered `404`. Plan 15 did the same.

## What the routes answer

| Request | Case | Answer |
|---------|------|--------|
| `POST /api/account/google/start`, purpose `Connect` | no session | `401 NotSignedIn`, no flow cookie |
| | the account has a Google link | `409 GoogleAlreadyConnected`, no flow cookie |
| | the account of the session is gone | `401 NotSignedIn`, the session cookie deleted |
| | anything else | `200` with the address; the flow cookie holds the account id and no return path |
| `GET /api/account/google/callback`, flow cookie of a connect | the link is stored | `302 /account?google=connected`, the session cookie again |
| | the account got this same link since the start | `302 /account?google=connected`, no cookie, no change |
| | another account holds the Google account | `302 /account?google=google-in-use` |
| | the person cancelled | `302 /account?google=cancelled` |
| | another state, no session, the session of another account, a refused code, a link to another Google account by now | `302 /account?google=failed` |
| | over the limit of callbacks | `302 /sign-in?google=failed`, as for a sign-in |
| `POST /api/account/google/unlink` | a Google link and a password | `204`, the session cookie again |
| | no Google link | `204`, no cookie, no change |
| | a Google link and no password | `409 LastSignInMethod`, no change |
| | no session, or the account is gone | `401 NotSignedIn`; the cookie is deleted for an account that is gone |

## Checks and results

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 errors, 0 warnings, after every code change and at the end |
| Task 1: `--filter-class "*GoogleConnectTests" "*GoogleSignInFlowTests" "*GoogleCallbackRefusalTests" "*LinkingRuleTests" "*GoogleStartTests"` | 95 of 95 passed |
| Task 2: `--filter-class "*GoogleUnlinkTests" "*PasswordWayInTests" "*WayInStampTests" "*RequestHeaderTests"` | 46 of 46 passed |
| `GoogleConnectTests` and `GoogleUnlinkTests` repeated six more times | 42 of 42 passed in each of the six runs |
| Task 3: `--filter-class "*ApiContractTests" "*ProblemDocumentTests" "*UnpublishedRouteTests"` | 23 of 23 passed, the compare test of the contract copy among them |
| Task 3: ArchitectureTests, namespaces `Documentation` and `Projects` | 15 of 15 passed |
| ArchitectureTests, the whole project, after the last edit of a backend test file and again at the end | 35 of 35 passed, both times |
| All twelve test classes the plan names, in one run at the end | 164 of 164 passed |
| `corepack pnpm run typecheck` in `src/frontend/user-app` | exit code 0 |
| `corepack pnpm exec vitest run --project component src/api/generated-mocks.test.ts` | 1 file, 2 of 2 passed, at the first start |
| A second run of `generate:api` and `generate:worker` | changed no file |

Not run, as the rules of the run say: the full backend suite, `pnpm check`, `pnpm check:full`, the e2e suite
and `generate:check`, which cannot run on this machine.

## Decisions Made

- **The session decides the account, and it is checked first.** The callback of a connect reads the account
  from the session of the browser and compares it with the id in the flow cookie. When they differ, or there is
  no session, it returns `failed` and never reaches the use case. Three tests redeem the code at the stand-in
  afterwards and get `200`, which proves that the provider was not asked.
- **A connect ends on the account page from the moment its flow cookie is read.** Another state value with a
  flow cookie of a connect goes to `/account?google=failed`: the flow cookie is protected, so its purpose is
  the service's own. Without a readable flow cookie the callback cannot know the purpose and keeps
  `/sign-in?google=failed`. The limit of callbacks reads nothing of the request, so it keeps that address too.
- **The cookie of a pending sign-up is deleted for a connect too**, after the state check, as for a sign-in. A
  browser that starts a connect has left an unfinished sign-up behind.
- **The order of the refusals of a callback is the order of plan 11:** state, the `error` value, the code, and
  then the session. So a cancelled connect answers `cancelled` also after a sign-out. Nothing is stored in
  either case, and the provider is not called in either.
- **A link that appeared between the start and the callback.** The start refuses an account with a link, but a
  second tab can link in between. The store answers `AlreadyLinked`; the use case then asks which account
  holds the subject. This account: `connected`, with no stamp, no cookie and no change. Otherwise `failed`.
- **A subject that is empty or longer than 255 characters ends as `failed`** before the store is asked, as
  `GoogleSignUpService` does.
- **An account that is gone at the callback ends as `failed`.** The callback sets no cookie there; the session
  ends at its next stamp check.
- **The unlink route takes no limit.** It checks no secret, calls no provider and sends no e-mail, as the
  route that removes a password.
- **The race test runs 24 rounds on one host.** Each round gives the account both ways back through the port
  and sends the two requests from two thread-pool tasks, in alternating order. Eight runs of the class, 192
  rounds, all ended with one `204` and one `409 LastSignInMethod`, so `AccountLoginStore.cs` stays as plan 03
  built it.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing proof] Five test cases beyond the plan's list**
- **Found during:** Tasks 1 and 2
- **Issue:** The plan's table states behaviour that its list of tests does not cover: the start of a connect
  for a session whose account is gone, a link that appeared between the start and the callback (two cases),
  and the rule of the brief that no value of a connect reaches a log. The unlink route has the same case of an
  account that is gone.
- **Fix:** Added `PostStart_ConnectAccountGone_Returns401AndDeletesTheSessionCookie`,
  `Callback_ConnectSameGoogleAccountLinkedMeanwhile_RedirectsWithConnectedAndChangesNothing`,
  `Callback_ConnectAnotherGoogleAccountLinkedMeanwhile_RedirectsWithFailedAndKeepsTheLink`,
  `Callback_ConnectAnyOutcome_WritesNoSecretToALog` and
  `PostUnlink_AccountGone_Returns401AndDeletesTheSessionCookie`. The log test runs a host that writes every
  level and looks for the code, the state, the nonce, the PKCE verifier, the subject and the cookie values.
- **Files modified:** `GoogleConnectTests.cs`, `GoogleUnlinkTests.cs`
- **Commits:** `502a880`, `a54a677`

No bug was found in code of an earlier plan, and no check failed after a GREEN step.

### Notes on the plan's wording

- `PostStart_Connect_IgnoresTheReturnPath` also reads the flow cookie and proves that it holds the purpose of
  a connect and the id of the account of the session.
- `Callback_ConnectAnotherState_RedirectsWithFailed` expects the account page, as the decision above says, and
  also proves that the code was not redeemed and that the flow cookie is spent.
- The plan lets `AccountLoginStore.cs` change only if the race test fails. It did not fail, so the file is
  unchanged.
- The cross-phase defect register `.planning/WINDOWS.md` was not written: it is a shared file, plans 17 and 18
  run at the same time in separate worktrees, and this plan left no stub, no skipped test and no check that
  was not run among those it names.

## Files changed outside the plan's list

None. All 27 changed files are in the plan's `files_modified`. `STATE.md` and `ROADMAP.md` were not touched.

## For the owner

- **A connect asks for no password again and sends no notice e-mail.** The context file decides this
  (`.planning/QUESTIONS.md`, entry 69), and the plan's threat register accepts its price as T-03-68: whoever
  holds a session of an account can connect a Google account of their own and keep a way in. The same holds
  for a disconnect. Nothing here needs an action; it is a product decision to confirm or change.
- **One case of T-03-68 to know about.** A password reset ends the other sessions of an account at their next
  stamp check, at most `Session:StampCheckInterval` (5 minutes) later. Inside that window a session that the
  reset is meant to end can still start and finish a connect, and the connect issues that browser a fresh
  session and leaves it a Google link. The routes that add and remove a password have the same window, but a
  connect is the one change that an account with only a password allows. A stamp comparison at the start and
  at the callback of a connect would close it; this plan did not add one, because the plan's table names the
  outcomes of both routes and does not hold it. It is a decision for the owner.
- **The race of the two removals is proved by repetition.** 192 rounds ended right, and the rule is repeated on
  the stored row by the store. The test cannot show in which rounds the two requests truly overlapped inside
  the store.

## Notes for later plans

- **Plan 18 (account page):** start a connect with `googleStart` and the purpose `Connect`; the body needs no
  return path, and one is ignored. The start answers `401 NotSignedIn` and `409 GoogleAlreadyConnected` as
  problem bodies. The callback comes back to `/account?google=connected|google-in-use|cancelled|failed`, with
  that one value. A cancelled or failed connect of a browser whose session ended also lands on `/account`, so
  the page meets a signed-out visitor there. Disconnect with `googleUnlink`: `204`, or `409 LastSignInMethod`.
  After `connected` and after a `204` of `googleUnlink` the session cookie was issued again, and
  `getSignInMethods` tells the new state.
- **Plan 18, mocks:** the generated mocks hold `googleUnlink` and the purpose `Connect`. `typecheck` and
  `generated-mocks.test.ts` pass without a change to `account-mock-scenarios.ts`, and `statusOfProblemCode`
  needs no new code. The scenarios of the hand-written mocks do not know `googleUnlink` yet.
- **Plan 20 (documents):** three texts outside this plan's list lag. `src/backend/docs/code-architecture.md`
  says, near the session rules, that `WayInStampTests` prove the stamp rule "for the two routes that add and
  remove a password": the unlink route answers through `WayInAnswers` too, and the callback of a connect issues
  the cookie itself. Its section on the linking rule does not say that a connect is the second place a link is
  stored and that it compares no address. The docs of `API.Abstractions` and `Application.Abstractions` do not
  name `GooglePurpose.Connect`, `ApiRoutes.AccountGoogleUnlink`, `IGoogleConnectService` and
  `DisconnectGoogleAsync`, where they list such members.
- **Plan 23 (secret logs):** `SecretLogTests` does not cover the connect and `googleUnlink`.
  `Callback_ConnectAnyOutcome_WritesNoSecretToALog` covers a connect that links and one that is refused as in
  use, on a host that writes every level.
- **Test helpers:** `GoogleFlow.ConnectAsync(client, email, verified, subject)` runs a whole connect for a
  signed-in client. `GoogleFlow.StartAsync(client, body)` starts any purpose. `GoogleFlow.AccountPage` is the
  address of the account page under the public address of the tests.
- **A third purpose of a trip to Google** takes a value of `GooglePurpose`, a branch in
  `GoogleCallbackEndpoint.HandleAsync` after the state check, a line in `EndedBeforeACode` and a case in
  `Ended`, which chooses the page of the redirect.

## Known Stubs

None. Nothing in the changed files is a placeholder, and both changes are wired to the stored links.

## Threat Flags

| Flag | File | Description |
|------|------|-------------|
| threat_flag: session window | `ResumeConstructor.Core.API/Account/GoogleCallbackEndpoint.cs` | A session that a password reset outdated is still accepted until its next stamp check, and inside that window it can finish a connect, which issues it a fresh session. It is a case of the accepted threat T-03-68; see "For the owner" |

The other surface of this plan is in its threat model (T-03-64 to T-03-68), and each mitigation has its test:
the forged callback and the session of another account
(`Callback_ConnectWithTheSessionOfAnotherAccount_RedirectsWithFailedAndLinksNothing`,
`Callback_ConnectAfterASignOut_RedirectsWithFailedAndLinksNothing`,
`Callback_ConnectAnotherState_RedirectsWithFailed`), one Google account for one account
(`Callback_ConnectGoogleAccountOfAnotherAccount_RedirectsWithGoogleInUseAndLinksNothing`) and the two removals
at the same time (`RemovePasswordAndUnlink_AtTheSameTime_LeaveOneWayIn`). No package was added to a project:
the app's packages were restored from the committed lock file.

## Self-Check: PASSED

- The 27 changed files exist in the tree.
- The five task commits `502a880`, `635f0dc`, `a54a677`, `ad518f4` and `a034d2e` are ancestors of the head, and
  the count from the recorded base is 5.
- The tree was clean before this file was written.
- The one program started for the contract flow, the backend host, was stopped by its own process id, and
  nothing listens on its port.
