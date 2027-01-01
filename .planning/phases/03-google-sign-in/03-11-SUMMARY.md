---
phase: 03-google-sign-in
plan: 11
subsystem: auth
tags: [dotnet, aspnet-core, openid-connect, state, pkce, data-protection, cookies, rate-limiting, redirects, linking-rule]

requires:
  - phase: 03-google-sign-in
    provides: Plan 03 - the login port `IAccountLoginStore` (`FindByLoginAsync`, `AddLoginAsync`, `GetSignInMethodsAsync`) and `IAccountRestartStore.CreateLinkedAsync`
  - phase: 03-google-sign-in
    provides: Plan 07 - the identity port `IIdentityProvider.RedeemAsync` and the stand-in that redeems a code once
  - phase: 03-google-sign-in
    provides: Plan 09 - the start route, `GoogleCookies` with the flow cookie, `GoogleFlowOptions`, `ApiRoutes.AccountGoogleCallback`, `GoogleResultCodes`, `GoogleCallbackLimitPolicy`
provides:
  - Route `GET /api/account/google/callback` (`GoogleCallbackEndpoint`), outside the published contract, which always answers with a redirect under `App:PublicAddress`
  - Port `IGoogleSignInService.CompleteAsync(GoogleCompletionDto, CancellationToken)` with `GoogleCallbackResultDto` and `GoogleCallbackOutcome` (`SignedIn`, `SignUpPending`, `EmailNotVerified`, `AccountExists`, `Failed`)
  - The linking rule in one method, `GoogleSignInService.CompleteAsync`
  - `GoogleRedirects` (`SignInPage`, `SignUpPage`, `Send`, `SignInPath`, `SignUpPath`, `ReturnToName`), the one builder of the addresses a sign-in sends the browser to
  - The cookie of a pending sign-up `rc_google_sign_up` with the payload `GooglePendingSignUp` and `GoogleCookies.WritePendingSignUp` / `ReadPendingSignUp` / `DeletePendingSignUp` / `DeleteFlow` / `PendingSignUpCookieName` / `PendingSignUpPurpose`
  - `ClientAddressLimitPolicy.Reject`, protected and virtual, and its override in `GoogleCallbackLimitPolicy`
  - Test helper `GoogleFlow`: `AddLinkedAccountAsync`, `SignInAsync`, `CallbackAsync`, `LocationOf`, `QueryOf`, `SetCookieOf`, `CookieValueOf`, `CookieAttributeOf`, `Sets`, `Deletes`, `SignedInEmailAsync`, `FindAccountAsync` and the constants of the pages and cookies
  - Test classes `GoogleSignInFlowTests`, `GoogleCallbackRefusalTests`, `LinkingRuleTests`, `GoogleLimitTests`, `UnpublishedRouteTests`
  - The section "The linking rule" of `src/backend/docs/code-architecture.md` and the two notes of repository record 0004
affects: [03-12 web app sign-in page, 03-13 sign-up with Google, 03-15 link routes, 03-17 connect, 03-25]

actuals:
  tokens: 46484
  tasks: 3
  commits: 6

plan_head_before: f244f44b62048a18f604bcb5afc39e010be29303
plan_head_after: 4c6adb4c86dd7e5a6baf0a54574391263b57d84e

tech-stack:
  added: []
  patterns:
    - "A route a browser reaches from another site answers with redirects only; each address is the public address of the settings and a fixed path, and nothing of the request is part of it"
    - "A redirect whose address holds a text a browser gave is written on the response and the handler returns the empty result, because the redirect result of the framework logs its destination"
    - "The state of a callback is compared in fixed time before any other value of the request is read and before anything is changed"
    - "An answer names a cookie once: a cookie that is set replaces what the same answer said of it before"
    - "A limit policy may answer a refused request in its own way by overriding the refusal of its base"
    - "A use case that decides who is signed in reports an outcome and writes no log line; the HTTP layer sets the cookies"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleCompletionDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleCallbackOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleCallbackResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleCallbackEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleRedirects.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GooglePendingSignUp.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleSignInFlowTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleCallbackRefusalTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/LinkingRuleTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/GoogleLimitTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/UnpublishedRouteTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/IGoogleSignInService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/GoogleSignInService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleCookies.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/ClientAddressLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/GoogleCallbackLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/GoogleFlow.cs
    - src/backend/docs/code-architecture.md
    - docs/architecture/decisions/0004-error-codes-and-request-protection.md

key-decisions:
  - "The callback reads its values from the query of the request itself, the state first and the error value and the code only after the state matched, instead of binding them as parameters, which would read all three before the handler runs"
  - "A callback whose state does not match keeps the return path of the flow cookie when the cookie could be read: the return path is the one this browser gave at its own start"
  - "GoogleRedirects is a static class that takes GoogleFlowOptions, so nothing had to be registered and ApiRegistration stayed unchanged"
  - "Every redirect of the callback is written on the response and the handler returns the empty result; no redirect of the sign-in uses the redirect result of the framework"
  - "The callback sets Cache-Control no-store on every answer"
  - "An error value of the provider ends the sign-in without a call to the provider also when a code comes with it; an error value that is present and empty counts as an error"
  - "GoogleCookies sets a cookie through one private method that first drops what the same answer said of that cookie, so a callback that deletes the cookie of a pending sign-up and then starts a sign-up sends one Set-Cookie for it"
  - "A linked account whose address is not verified, or that has no security stamp, ends as Failed"
  - "The limit refusal of the callback reads nothing of the request: it deletes the flow cookie and redirects to /sign-in?google=failed without a return path"

patterns-established:
  - "GoogleFlow in the tests drives a whole sign-in through the stand-in and reads the redirect, the cookies and the session of the answer"
  - "A test that must send a cookie the browser would have dropped uses a client that keeps no cookies and sets the Cookie header itself"
  - "A test proves that a refused callback redeemed nothing by redeeming the same code at the token route of the stand-in afterwards"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "An account that stores a link to the Google account is signed in: the session cookie is set and the browser goes to the sign-in page, with the return path of the start unchanged as one value and no result"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleSignInFlowTests.cs#Callback_LinkedAccount_SetsTheSessionCookieAndRedirectsToSignIn, #Callback_LinkedAccountWithReturnTo_AppendsItUnchanged, #Callback_SignInTwice_OpensTheSameAccountBothTimes, #Callback_VisitorSignedInAsAnotherAccount_IsSignedInAsTheLinkedOne"
        status: pass
  - id: D2
    description: "The account is found by the subject alone: another address at Google opens the same account, which keeps its own address, and a link wins over what Google says about the address"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignInFlowTests#Callback_SameSubjectWithAnotherAddressAtGoogle_OpensTheSameAccountAndKeepsItsAddress; LinkingRuleTests#Callback_LinkExistsAndGoogleDoesNotVerifyTheAddress_SignsIn"
        status: pass
  - id: D3
    description: "No link and Google does not call the address verified: nothing is made, nothing is opened, the result is email-not-verified"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "LinkingRuleTests#Callback_NoLinkAndGoogleDoesNotVerifyTheAddress_MakesAndOpensNothing"
        status: pass
  - id: D4
    description: "No link and an account whose address is verified holds the address: it is neither opened nor linked, also when it is linked to another Google account; the result is account-exists"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "LinkingRuleTests#Callback_NoLinkAndAVerifiedAccountOfTheAddress_OpensAndLinksNothing, #Callback_VerifiedAccountLinkedToAnotherGoogleAccountOfTheSameAddress_OpensNothing"
        status: pass
  - id: D5
    description: "No link and no account of the address, or one that never verified it: a sign-up starts with the cookie of a pending sign-up and the page /sign-up/google; no account is made, opened or changed"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignInFlowTests#Callback_NewAddress_SetsThePendingSignUpCookieAndRedirectsToTheConsentPage; LinkingRuleTests#Callback_NoLinkAndAnUnverifiedAccountOfTheAddress_StartsASignUpAndOpensNothing"
        status: pass
  - id: D6
    description: "An account whose address is not verified is never opened, not even through a link"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "LinkingRuleTests#Callback_LinkedAccountWhoseAddressIsNotVerified_OpensNothing"
        status: pass
  - id: D7
    description: "The lockout after wrong passwords does not block a sign-in with Google, and a sign-in with Google does not reset the count"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "LinkingRuleTests#Callback_LockedAccountWithALink_SignsIn, #Callback_GoogleSignIn_DoesNotResetTheCountOfWrongPasswords; SignInTests pass unchanged"
        status: pass
  - id: D8
    description: "The callback is protected by the state, compared before anything else is read or changed, and by the flow cookie, which is used once: another state, a missing, changed or too old cookie and a second use all end as failed and redeem nothing"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleCallbackRefusalTests#Callback_AnotherState_RedirectsWithFailedAndRedeemsNothing, #Callback_AnotherStateWithAnErrorValue_RedirectsWithFailedAndKeepsThePendingSignUp, #Callback_WithoutTheFlowCookie_RedirectsWithFailed, #Callback_ChangedFlowCookie_RedirectsWithFailed, #Callback_FlowCookieOlderThanItsLifetime_RedirectsWithFailed, #Callback_SameCallbackAgain_RedirectsWithFailed; GoogleSignInFlowTests#Callback_AnyOutcome_DeletesTheFlowCookie"
        status: pass
  - id: D9
    description: "A cancelled sign-in, another error of the provider, a missing code and a code the provider refuses each redirect with their result, keep the return path, and sign nobody in"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleCallbackRefusalTests#Callback_Cancelled_RedirectsWithCancelled, #Callback_AnotherErrorValue_RedirectsWithFailed, #Callback_MissingCode_RedirectsWithFailed, #Callback_CodeTheProviderRefuses_RedirectsWithFailed, #Callback_RefusalWithAReadableFlowCookie_KeepsTheReturnTo, #Callback_AnyRefusal_SetsNoSessionCookie (6 cases)"
        status: pass
  - id: D10
    description: "Every answer of the callback is a redirect without a body under the public address; a Host header, a return path of another site and extra values of the address change nothing"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignInFlowTests#Callback_AnyOutcome_IsARedirectWithoutABody, #Callback_AnotherHostHeader_StillRedirectsUnderThePublicAddress, #Callback_ReturnToOfAnotherSite_IsAppendedAndNeverFollowed; GoogleCallbackRefusalTests#Callback_ExtraQueryValues_AreIgnored"
        status: pass
  - id: D11
    description: "No code, state value, nonce, PKCE verifier, subject or cookie value of a sign-in reaches a log, at the level Trace"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignInFlowTests#Callback_AnyOutcome_WritesNoSecretToALog"
        status: pass
  - id: D12
    description: "A callback over its limit is a redirect with the result failed, deletes the flow cookie and shows no 429; every other limited route keeps its 429"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/GoogleLimitTests.cs#Callback_OverTheLimit_RedirectsWithFailed, #Callback_OverTheLimit_DeletesTheFlowCookie, #PostSignIn_OverItsLimit_StillAnswers429; RateLimitTests pass unchanged"
        status: pass
  - id: D13
    description: "The callback and the stand-in are not in the published document; the callback is mapped as a GET only and is answered without the request header; the committed copy of the contract did not change"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/UnpublishedRouteTests.cs (4 tests); ApiContractTests and RequestHeaderTests pass unchanged"
        status: pass
  - id: D14
    description: "The linking rule and the one changing GET are written in the code architecture document and noted in repository record 0004, with working links"
    requirement: ACCT-06
    verification:
      - kind: architecture
        ref: "ResumeConstructor.Core.ArchitectureTests, the whole project, which holds the Documentation and the Projects tests"
        status: pass

duration: 33min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 11: The callback of a Google sign-in and the linking rule Summary

**`GET /api/account/google/callback` checks the state against the single-use flow cookie, redeems the code and
signs in only the account that stores a link to the Google subject; every other outcome is a redirect to a page
of the app with one result code.**

## Performance

- **Duration:** 33 min
- **Started:** 2027-01-01T01:04:33Z
- **Completed:** 2027-01-01T01:38:00Z
- **Tasks:** 3 of 3
- **Files changed:** 22 (11 created, 11 modified), 2828 lines added and 39 removed
- **Commits:** 6, measured with `git rev-list --count f244f44..HEAD` before the commit of this summary
- **`actuals.tokens`:** 46484, the characters of `git diff f244f44 HEAD` (185934) divided by four

## Accomplishments

- The callback route finishes a sign-in with Google. It is the one `GET` of the product that changes something,
  and it answers with a `302` to a page under `App:PublicAddress` in every case, with `Cache-Control: no-store`
  and no body.
- The linking rule is one method that reads from top to bottom, `GoogleSignInService.CompleteAsync`. An account
  is opened only through a stored link found by provider and subject. No path looks an account up by e-mail
  address to open it.
- A sign-in with a Google account that no account is linked to starts a sign-up: the cookie of a pending
  sign-up holds the subject and the address, protected, for plan 13 to read.
- A callback over its limit is a redirect too, through a refusal that a limit policy may now replace.
- 46 new test cases in five classes (13, 26 and 7 by task), and the helper `GoogleFlow` that drives a whole sign-in through the
  stand-in.
- The rule, the exception to "a reading request changes nothing" and the unpublished routes are written in the
  code architecture document, the two project documents and as two notes in repository record 0004.

## Task Commits

1. **Task 1: The callback signs a linked account in and starts a sign-up for a new address**
   - `e817578` test(03-11): add failing tests for the callback of a Google sign-in (RED)
   - `34ef861` feat(03-11): sign a linked account in at the callback of a Google sign-in (GREEN)
2. **Task 2: The linking rule and the refusals of the callback**
   - `876e493` test(03-11): add failing tests for the linking rule and the refusals of the callback (RED)
   - `48708dc` feat(03-11): apply the linking rule and refuse a callback that cannot sign in (GREEN)
3. **Task 3: The limit of the callback, the unpublished routes and the documents**
   - `d3d00ba` test(03-11): add failing tests for the limit of the callback and the unpublished routes (RED)
   - `4c6adb4` feat(03-11): redirect a callback over its limit and document the callback (GREEN)

## TDD Gate Compliance

Each task has a `test(03-11)` commit before its `feat(03-11)` commit. Each RED run wrote a JUnit report, and
`gsd-tools check tdd-red-evidence` answered `RED_EVIDENCE_OK` (`target_test_failed`) for all three records,
which are in the ignored folder `.gsd/tdd-evidence/03-11/`.

| Task | RED run | Target test | GREEN run |
|------|---------|-------------|-----------|
| 1 | 13 test cases, 13 failed, each on the Shouldly assertion of the status: the route was not mapped and answered 404 | `Callback_LinkedAccount_SetsTheSessionCookieAndRedirectsToSignIn` | `GoogleSignInFlowTests`, `GoogleStartTests`, `ApiContractTests`: 51 passed |
| 2 | 26 test cases, 9 failed on the assertion of the redirect | `Callback_NoLinkAndAVerifiedAccountOfTheAddress_OpensAndLinksNothing` (expected `account-exists`, got `failed`) | `LinkingRuleTests`, `GoogleCallbackRefusalTests`, `GoogleSignInFlowTests`, `SignInTests`: 68 passed |
| 3 | 7 test cases, 2 failed on the assertion of the status | `Callback_OverTheLimit_RedirectsWithFailed` (expected 302, got 429) | `GoogleLimitTests`, `UnpublishedRouteTests`, `RateLimitTests`, `ApiContractTests`, `RequestHeaderTests`: 42 passed |

Three things to know about the RED phases:

- **In the RED run of task 2, 17 of the 26 cases passed at once.** Task 1 had already built the order of the
  handler (the flow cookie, the state, then the rest), so the refusals for a missing, changed or too old flow
  cookie, another state, a missing code, a refused code and a second use were green from the start, as were the
  two lockout tests and the test of a link with an unverified address at Google. They pin that behaviour. The
  nine failing cases drove the code of task 2: the results `email-not-verified` and `account-exists`, the
  sign-up for an address held by an unverified account, the refusal of a linked unverified account, and the
  error value of the provider.
- **In the RED run of task 3 only the two tests of the limit failed.** The route was excluded from the document
  in task 1, because `ApiContractTests` is part of the verification of task 1 and would have failed otherwise.
  The four tests of `UnpublishedRouteTests` and the test of the 429 of sign-in pin that.
- **The GREEN commit of task 1 changed two expectations of its RED tests.** See deviation 1.

## What the callback answers

| Outcome | The browser is sent to | Cookies |
|---------|------------------------|---------|
| An account stores a link to the Google account | `/sign-in`, with `returnTo` when the start gave one | session cookie set |
| A sign-up starts | `/sign-up/google` | `rc_google_sign_up` set |
| Cancelled at Google (`error=access_denied`) | `/sign-in?google=cancelled` | none set |
| No link, Google does not call the address verified | `/sign-in?google=email-not-verified` | none set |
| No link, a verified account holds the address | `/sign-in?google=account-exists` | none set |
| Anything else | `/sign-in?google=failed` | none set |
| Over the limit | `/sign-in?google=failed`, never a return path | flow cookie deleted |

A refusal keeps `returnTo` before the result whenever the flow cookie could be read. Every answer that took the
flow cookie deletes it. Every callback whose state matched deletes the cookie of a pending sign-up first.

## Checks and results

All run in the worktree, from `src/backend/resume-constructor-core`, with `-c Release`.

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | exit 0 |
| `dotnet build ResumeConstructor.Core.slnx -c Release`, after the last change of code | 0 warnings, 0 errors |
| Task 1: `--filter-class "*GoogleSignInFlowTests" "*GoogleStartTests" "*ApiContractTests"` | 51 passed, 0 failed |
| Task 2: `--filter-class "*LinkingRuleTests" "*GoogleCallbackRefusalTests" "*GoogleSignInFlowTests" "*SignInTests"` | 68 passed, 0 failed |
| Task 3: `--filter-class "*GoogleLimitTests" "*UnpublishedRouteTests" "*RateLimitTests" "*ApiContractTests" "*RequestHeaderTests"`, run again after the documents were written | 42 passed, 0 failed |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release`, the whole project, after the last change of a test file and of a document | 35 passed, 0 failed |
| All ten integration classes the plan names, in one run on the final code | 135 passed, 0 failed |
| `git diff f244f44 HEAD -- src/frontend` | empty: the committed copy of the contract did not change |

The plan names the Documentation and the Projects namespaces of the architecture tests for task 3. The whole
project was run instead, as the run asks after the last change of a backend test file; it holds both.

Not run, as the run rules say: the whole solution's tests, `pnpm check`, the e2e tests.

## Decisions Made

- **The values of the query are read in the handler, the state first.** The plan says the callback compares the
  state before it reads or changes anything else. Parameters of a minimal API handler are all bound before the
  handler runs, so the handler takes the query itself and reads `error` and `code` only after the state matched.
- **A wrong state keeps the return path** when the flow cookie could be read. The path is the one this browser
  gave at its own start, and the app checks it against its own list.
- **`GoogleRedirects` is static** and takes `GoogleFlowOptions`: `ApiRegistration.cs` is not in the plan's list
  of files, and the class has no state.
- **No redirect of the sign-in uses `TypedResults.Redirect`.** That result logs its destination at Information,
  and a destination holds `returnTo`, a text a browser gave. The redirect is written on the response and the
  handler returns `TypedResults.Empty`. `Callback_AnyOutcome_WritesNoSecretToALog` reads every log line at
  Trace.
- **An error value with a code does not redeem the code.** The test redeems the same code at the stand-in
  afterwards and gets `200`.
- **A linked account without a security stamp ends as `Failed`.** The account was deleted between the two reads.
- **The limit refusal reads nothing**: not the flow cookie, so it gives no return path. It deletes the cookie,
  so the sign-in has ended and the person starts again.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Two expectations of the RED tests of task 1 were wrong**
- **Found during:** Task 1, GREEN
- **Issue:** Two tests of a linked sign-in expected the answer to say nothing of the cookie of a pending
  sign-up. The plan's order deletes that cookie on every callback whose state matched, so the answer does carry
  a deleting `Set-Cookie` for it. A third test counted the cookies of the answer and counted that deletion.
- **Fix:** The two tests now expect that the cookie is not set (`GoogleFlow.Sets` is false), and the third
  counts only the cookies with a value. No production behaviour was bent to the tests.
- **Files modified:** `IntegrationTests/Google/GoogleSignInFlowTests.cs`
- **Commit:** `34ef861`

**2. [Rule 1 - Bug] An answer named the cookie of a pending sign-up twice**
- **Found during:** Task 1, GREEN
- **Issue:** The callback deletes the cookie of a pending sign-up and may then set it. The answer then held two
  `Set-Cookie` headers of one name, a deletion and a value, and the outcome rested on the order in which a
  browser applies them.
- **Fix:** `GoogleCookies` sets a cookie through one private method that first removes what the same answer
  said of that cookie. The flow cookie is set the same way.
- **Files modified:** `API/Account/GoogleCookies.cs`
- **Commit:** `34ef861`

**3. [Rule 2 - Missing critical functionality] `Cache-Control: no-store` on every answer of the callback**
- **Found during:** Task 1
- **Issue:** The plan does not name the header. The address of a callback holds a code and a state, and its
  answer may set a session cookie, so no cache should keep it. The start route sets the header too.
- **Fix:** `GoogleRedirects.Send` sets it, also on the redirect of the limit. Two tests check it.
- **Files modified:** `API/Account/GoogleRedirects.cs`
- **Commit:** `34ef861`

### Notes on the plan's wording

- The plan puts the pin "a wrong state with `error=access_denied` answers `failed` and leaves the cookie of a
  pending sign-up" inside the test of another state. It is a test of its own,
  `Callback_AnotherStateWithAnErrorValue_RedirectsWithFailedAndKeepsThePendingSignUp`.
- `GoogleCookies.DeleteFlow` is one more member than the plan's frontmatter lists for the class; the plan's
  action for task 3 names it.
- The section "Request protection" of `code-architecture.md` got two new bullets, for the exception and for the
  limit of the callback. Its older bullet "Six limits count the requests of one client address" still does not
  list the three Google limits; it was so before this plan, and this plan did not rewrite it.

## Files changed outside the plan's list

None. All 22 files are in the plan's list. `Infrastructure/GoogleFlow.cs` is the one file of an earlier plan
that was extended.

## For the owner

- The linking rule is the default of this run (`.planning/QUESTIONS.md`, entry 64): equal verified addresses do
  not link by themselves. A person with a password account who tries Google is sent back to the sign-in page
  with the result `account-exists`, signs in with the password and connects Google on the account page.
- Nothing here needs a person before the phase goes on.

## Notes for later plans

- **Plan 12, the web app.** The sign-in page gets the result as `?google=<code>` with the codes of
  `GoogleResultCodes`, and the return path as `returnTo`, which stands before the result and is escaped as one
  value. After a sign-in that went well the browser lands on `/sign-in` already signed in, with `returnTo` when
  there was one and no `google` value, so the page has to send a signed-in visitor on. After a sign-up that
  starts the browser lands on `/sign-up/google` with no value at all.
- **Plan 13, the sign-up with Google.** `GoogleCookies.ReadPendingSignUp(httpContext)` gives
  `GooglePendingSignUp` (`Subject`, `Email`, `IssuedAt`) or nothing, and leaves the cookie; the route deletes it
  with `DeletePendingSignUp` when it is done. The cookie has the path `/api/account/google`, so the route that
  reads it has to sit under that path, and the page cannot read it, since it is `HttpOnly`. The route takes
  `GoogleSignUpLimitPolicy`, which no route takes yet. Two cases are left to that plan by this one: the address
  of the cookie may belong to an account that never verified it, which the sign-up has to restart or replace,
  and may by then belong to a verified account; and the length of the subject is not checked here, so the
  sign-up has to refuse a subject the store cannot hold before it calls `CreateLinkedAsync`.
- **Plan 17, connect.** `GoogleCallbackEndpoint.EndedBeforeACode` ends every flow whose purpose is not `SignIn`
  as `failed`; the connect branch goes there. `GoogleRedirects` has no address of the account page yet.
  `GoogleResultCodes.GoogleInUse` and `Connected` exist and are not sent by this plan.
- **A new limit whose caller is not the app** overrides `ClientAddressLimitPolicy.Reject`.
- **A forged callback ends the sign-in of the browser it reaches.** `TakeFlow` deletes the flow cookie before
  the state is compared, so a page of another site that sends a browser to the callback with a wrong state
  makes that browser start again. It cannot sign anybody in. The plan accepts this with the single-use rule.
- **`GoogleFlow.SignInAsync(client, email, verified, subject, returnTo)`** runs start, stand-in and callback and
  returns the answer of the callback. `GoogleFlow.Sets` and `Deletes` tell a cookie that is set from one that
  is deleted; `SetCookieOf` is nothing only when the answer does not name the cookie at all.
- **Merge of this wave.** Plans 12 and 25 were built at the same time. This plan changed
  `API/docs/README.md`, `Application/docs/README.md`, `code-architecture.md` and record 0004; a plan that
  touched the same passages needs a look at the merge.

## Known Stubs

None. The cookie of a pending sign-up is written here and read by plan 13; until then the page
`/sign-up/google` has no route to call, which is the plan's split and not a stub of this code.

## Threat Flags

None. The one new surface is the callback, which the plan's threat model covers (T-03-39 to T-03-45). The
mitigations are in the code and each has a test: the state and the single-use cookie (D8), the subject as the
only key (D2, D4), the unverified account (D5, D6), no open redirect (D10), the limit (D12), the replay (D8).
No package was installed.

## Self-Check: PASSED

- All 22 changed files exist in the worktree.
- The six commits `e817578`, `34ef861`, `876e493`, `48708dc`, `d3d00ba` and `4c6adb4` are ancestors of `HEAD`.
- The three RED records exist in `.gsd/tdd-evidence/03-11/`.
- The working tree was clean before this summary was written.
