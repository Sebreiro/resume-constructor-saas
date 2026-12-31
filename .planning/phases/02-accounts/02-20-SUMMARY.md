---
phase: 02-accounts
plan: 20
subsystem: auth
tags: [aspnetcore, cookie-authentication, session, sign-in, rate-limiting, lockout, openapi, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 17: IAccountSignInStore.CheckPasswordAsync with its four outcomes, the account id, the security stamp and the time a lock still lasts"
  - phase: 02-accounts
    provides: "Plan 13: the request header check, the four limit policies with SignInLimitPolicy (sliding window, EarliestReturnOfAPermit) and the 429 answer with Retry-After"
  - phase: 02-accounts
    provides: "Plan 16: the account routes (AccountEndpoints, SignUpEndpoint), FieldErrorMapping, ProblemResults and the contract flow"
provides:
  - "ISignInService.SignInAsync(email, password, cancellationToken) with SignInResultDto (Outcome, Errors, AccountId, SecurityStamp, LockedFor) and the enum SignInOutcome (Unknown, SignedIn, Invalid, InvalidCredentials, EmailNotVerified, LockedOut)"
  - "POST /api/account/sign-in, the operation signIn, with SignInRequestDto (email, password): 204 with the session cookie, 400, 401, 403, 429 with Retry-After, 500"
  - "The session: one plain cookie scheme, SessionAuthentication (Scheme 'Session', CookieName 'rc_session', AccountIdClaim 'account_id', StampClaim 'security_stamp', CreatePrincipal)"
  - "SessionOptions (CookieSecure, Lifetime, StampCheckInterval) from the section Session, checked at the start by SessionOptionsValidator"
  - "SessionCookieSetup (the cookie's attributes) and SessionCookieEvents (401 and 403 in place of a redirect)"
  - "UseAuthentication and UseAuthorization in the pipeline, between the request header check and the endpoints"
  - "Test helpers TestAccounts.CreateVerifiedAsync and TestAccounts.SignInAsync"
  - "contract/api.json and the generated client, schemas and mocks with signIn"
affects: [02-22, 02-23, 02-24, 02-25, 02-26, 02-27]

actuals:
  tokens: 29862
  tasks: 3
  commits: 4
plan_head_before: 6e05b23a0f2335bd207e620e263568fbe5f243c3
plan_head_after: 7634918a87cccdc1cff9cad05649047e1cf1e090

tech-stack:
  added: []
  patterns:
    - "The session is plain cookie authentication with one scheme, registered in API; the principal is made by API from two values a use case returns, so no Identity type is named above DAL"
    - "The options of a framework scheme are set by a class of their own (IConfigureNamedOptions) that reads the product's options, so the scheme's setup takes no service from the provider"
    - "A route handler takes IAuthenticationService as a parameter and signs the principal in through it, not through the extension method of the request"
    - "A locked account is answered by the handler exactly as the rate limiter answers a request over a limit: 429, the code RateLimited and Retry-After in whole seconds, rounded up, never below one"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/ISignInService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SignInResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SignInOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SignInService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/SignInRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/SignInEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Session/SessionAuthentication.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Session/SessionOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Session/SessionOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Session/SessionCookieSetup.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Session/SessionCookieEvents.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs
    - src/frontend/user-app/src/api/generated/model/sign-in-body.zod.ts
    - src/frontend/user-app/src/api/generated/model/sign-in-request-dto.zod.ts
    - src/frontend/user-app/src/api/generated/mocks/model/sign-in-request-dto.ts
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/TestAccounts.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.msw.ts

key-decisions:
  - "ISignInService.SignInAsync takes the address, the password and the token as plain parameters, with no command DTO: the use case has two values"
  - "The use case trims the address and refuses an empty address or password with one Required error per field before it asks the store; it writes no log line"
  - "Session:CookieSecure is typed as the framework's CookieSecurePolicy and defaults to Always, so a host without the setting sets Secure"
  - "SessionOptionsValidator refuses a Lifetime or a StampCheckInterval that is not greater than zero and names the setting, never its value; the check of the environment stays with plan 24"
  - "The cookie is always persistent: sign-in has no 'remember me'"
  - "Only an accepted sign-in that carries both the account id and the security stamp issues a cookie; an accepted outcome without them falls to the 401 answer"
  - "The handler rounds the time of a lock for Retry-After itself, the same way as RateLimitRejection, because that file is outside this plan's list"
  - "The claim types are 'account_id' and 'security_stamp'; the id is written in the format D"

patterns-established:
  - "A test reads the Set-Cookie header itself (name, value, attributes, expiry) through a small parser in the test class, and never trusts the cookie container of the client"
  - "A test of a setting that differs from the shared host makes a derived host with WithWebHostBuilder and UseSetting; the derived host has its own database file"
  - "A test of a wait in real time starts its stopwatch before the first request that counts, and compares the time held with the bound the policy itself names"

requirements-completed: [ACCT-03]

coverage:
  - id: D1
    description: "The right address and password of a verified account answer 204 and set one session cookie: rc_session, HttpOnly, SameSite=Lax, path /, persistent, with the lifetime of Session:Lifetime; the address is trimmed and found in any letter case (T-02-58, T-02-62)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_VerifiedAccountRightPassword_Returns204AndSetsTheSessionCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_AddressWithSpacesAndAnotherLetterCase_SignsIn"
        status: pass
    human_judgment: false
  - id: D2
    description: "The cookie carries Secure when Session:CookieSecure is Always and follows the request when it is SameAsRequest (T-02-59)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_ProductionHost_SetsASecureCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_DevelopmentHostOverHttp_SetsACookieWithoutSecure"
        status: pass
    human_judgment: false
  - id: D3
    description: "A wrong password and an unknown address get the same answer, 401 with InvalidCredentials and no cookie; 'not verified' is told only after the right password (T-02-57)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_WrongPassword_Returns401InvalidCredentialsAndNoCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_UnknownAddress_AnswersExactlyAsAWrongPassword"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_UnverifiedAccountRightPassword_Returns403EmailNotVerifiedAndNoCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_UnverifiedAccountWrongPassword_Returns401InvalidCredentials"
        status: pass
    human_judgment: false
  - id: D4
    description: "An empty address or password gets 400 with ValidationFailed and a field error Required"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_EmptyAddressOrPassword_Returns400WithRequired"
        status: pass
    human_judgment: false
  - id: D5
    description: "A locked account gets 429 with RateLimited and Retry-After, as the limit per client address does, and the route has that limit (T-02-60)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_LockedAccount_Returns429RateLimitedWithRetryAfter"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_OverTheClientLimit_Returns429"
        status: pass
    human_judgment: false
  - id: D6
    description: "After five wrong passwords in a row from one client address, that address is answered 429 for the locked account and for an unknown address alike, and when the limit frees its next try the lockout has already ended (T-02-124)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_FiveWrongPasswordsInARow_LimitsTheClientForEveryAddressUntilTheLockoutEnded"
        status: pass
    human_judgment: false
  - id: D7
    description: "No answer of the route is a redirect, and a host whose Session:Lifetime is zero does not start and names the setting"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#PostSignIn_AnyAnswer_HasNoLocationHeader"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignInTests.cs#CreateClient_LifetimeZero_FailsAndNamesTheSetting"
        status: pass
    human_judgment: false
  - id: D8
    description: "Authentication is plain cookie authentication registered in API, with one scheme; no Identity type is named above DAL; the header check covers the route (T-02-61)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*SignInTests\" \"*RequestHeaderTests\" \"*HostProcessTests\""
        status: pass
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release (35 tests, the project references among them)"
        status: pass
      - kind: other
        ref: "No file of API, API.Abstractions, Application or Application.Abstractions has a using of Microsoft.AspNetCore.Identity (search)"
        status: pass
    human_judgment: false
  - id: D9
    description: "The API document names the folder Session/, the one cookie scheme, the cookie's attributes and the pipeline order in full"
    requirement: ACCT-03
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Projects"
        status: pass
    human_judgment: true
  - id: D10
    description: "The published document declares the answers 204, 400, 401, 403, 429 and 500 of signIn, and the committed copy and the generated client match it"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*ApiContractTests\" \"*ProblemDocumentTests\""
        status: pass
      - kind: other
        ref: "corepack pnpm run typecheck; corepack pnpm exec vitest run --project component src/api"
        status: pass
    human_judgment: false

duration: 30min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 20: Sign-in and the session cookie Summary

**`POST /api/account/sign-in` checks an address and a password through a use case of the application layer and, for
a verified account, issues the session cookie of one plain cookie scheme; every refusal is a problem body with its
code, and the contract copy with the generated client declares the route's six answers**

## Performance

- **Duration:** about 30 min of work. The run began at 2026-12-31T03:42Z, was stopped by a usage limit for about
  7 h 30 min and went on at 11:14Z; it ended at 11:26Z. The wall clock is therefore 7 h 44 min.
- **Started:** 2026-12-31T03:42:36Z
- **Completed:** 2026-12-31T11:26Z
- **Tasks:** 3
- **Files modified:** 24 (15 created, 9 modified)

## Accomplishments

- **The use case.** `ISignInService.SignInAsync` trims the address, refuses an empty address or password with one
  `Required` error per field without asking the store, and maps the four outcomes of
  `IAccountSignInStore.CheckPasswordAsync`: accepted, not verified, locked, and everything else as
  `InvalidCredentials`. It writes no log line and names no Identity type.
- **The route.** `SignInEndpoint` maps `POST /api/account/sign-in` as the operation `signIn` under the tag of the
  account routes, with the sign-in limit per client address. It answers `204` with the cookie, `400`
  `ValidationFailed`, `401` `InvalidCredentials`, `403` `EmailNotVerified` and `429` `RateLimited` with
  `Retry-After`. Only an accepted sign-in issues a cookie.
- **The session.** `AddApi` registers one cookie scheme, `Session`, as the default scheme. The cookie `rc_session`
  is `HttpOnly`, `SameSite=Lax`, has the path `/`, is persistent, slides, and takes its lifetime and its `Secure`
  policy from the section `Session`. The principal holds two claims: the account id and the security stamp.
  A challenge answers `401` and never a redirect.
- **The pipeline.** `UseAuthentication` and `UseAuthorization` stand right after the request header check and
  before the endpoints. Nothing else moved: request logging still follows routing directly.
- **The start check.** A host whose `Session:Lifetime` or `Session:StampCheckInterval` is not greater than zero does
  not start, and the failure names the setting.
- **The document.** The API document has the folders `Account/` and `Session/`, a section Session with the cookie's
  attributes and the answers of sign-in, the rule that API names no Identity type with a link to record 0005, and
  the pipeline order in ten steps.
- **The contract.** `contract/api.json` holds the route with its six answers, and the generated client, schemas and
  mocks follow it.

## Task Commits

| Task | Phase | Commit | Message |
|------|-------|--------|---------|
| 1 | RED | `1f788ba` | test(02-20): add failing tests for sign-in and the session cookie |
| 1 | GREEN | `860ea45` | feat(02-20): sign in and issue the session cookie |
| 2 | - | `ea89a98` | docs(02-20): name the session folder and the pipeline order in the API document |
| 3 | - | `7634918` | chore(02-20): write the contract copy and the generated client for sign-in |

## TDD record

The evidence of the RED run is in `.gsd/tdd-evidence/02-20/` of the worktree (ignored by git): the JUnit report,
the console text, the exit code and the record `red.json`.

| Task | RED run | Evidence check | GREEN run |
|------|---------|----------------|-----------|
| 1 | 22 cases, 22 failed, exit 2 | `RED_EVIDENCE_OK`, target `PostSignIn_VerifiedAccountRightPassword_Returns204AndSetsTheSessionCookie` | 22 cases, 22 passed, exit 0 (31 with `RequestHeaderTests` and `HostProcessTests`) |

- Every RED failure was an assertion: 21 cases read `404` where the route was not mapped yet, and
  `CreateClient_LifetimeZero_FailsAndNamesTheSetting` failed because the host started.
- The evidence check first answered `no_target_test_failure`, because the record named the method without its
  namespace and class. The record was written again with the name as the report writes it. The run and the report
  did not change.
- The 14 test methods are 22 cases: two theories have three and seven rows.

## Checks

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | exit 0 |
| `dotnet build ResumeConstructor.Core.IntegrationTests -c Release` | Build succeeded, no warning |
| Task 1: `SignInTests`, `RequestHeaderTests`, `HostProcessTests` | exit 0, 31 passed |
| Task 1, by hand: `ApiContractTests` before the copy was written | 12 passed, 1 failed: `OpenApiDocument_CommittedCopy_EqualsTheServedDocument`, as the plan expects until Task 3 |
| Task 1, by hand: `ProblemCodeTests`, `ProblemDetailsTests`, `RequestLoggingTests`, `RateLimitTests`, `HostSettingsTests`, `SignUpTests` | 43 passed |
| Task 2: the Documentation and Projects tests of `ArchitectureTests` | exit 0, 15 passed |
| Task 2, by hand: all of `ArchitectureTests` | 35 passed |
| Task 3: `ApiContractTests`, `ProblemDocumentTests` | exit 0, 19 passed |
| Task 3: `corepack pnpm run typecheck` | exit 0 |
| Task 3: `corepack pnpm exec vitest run --project component src/api` | exit 0, 7 files, 64 tests passed |
| `signIn` in `contract/api.json` | tag `account`, answers 204, 400, 401, 403, 429, 500, body `SignInRequestDto` (email, password) |
| The generated files are current: `corepack pnpm run generate` again | exit 0, no file changed, the work tree clean |
| `corepack pnpm run generate:check` | did not run to its end: see Issues Encountered |

The acceptance points of Task 1 were read in the code: one authentication scheme; `UseAuthentication` after
`UseRateLimiter` and the header check; `UseHttpLogging` directly after `UseRouting`; `SessionOptions` has no public
setter; the boundary test uses real time only.

## Files

Created:

- `Application.Abstractions/Account/ISignInService.cs`, `SignInResultDto.cs`, `SignInOutcome.cs`: the port.
- `Application/Account/SignInService.cs`: the use case.
- `API.Abstractions/Account/SignInRequestDto.cs`: the body of the request.
- `API/Account/SignInEndpoint.cs`: the route and its handler.
- `API/Session/SessionAuthentication.cs`, `SessionOptions.cs`, `SessionOptionsValidator.cs`,
  `SessionCookieSetup.cs`, `SessionCookieEvents.cs`: the session.
- `IntegrationTests/Account/SignInTests.cs`: 14 tests.
- Three generated files of the web app for `SignInRequestDto`.

Modified:

- `Application/Account/AccountRegistration.cs`: registers `ISignInService`, one per request.
- `API/Account/AccountEndpoints.cs`: maps the sign-in route.
- `API/ApiRegistration.cs`: the session's services, and authentication and authorization in the pipeline.
- `API/docs/README.md`: the session, the folders and the pipeline order.
- `IntegrationTests/Infrastructure/TestAccounts.cs`: `CreateVerifiedAsync` and `SignInAsync`.
- `contract/api.json` and three generated files of the account routes.

## Decisions Made

- **Plain parameters for the use case.** `SignInAsync(email, password, cancellationToken)` has no command DTO.
- **The use case owns the two `Required` errors.** The handler only maps them to the contract.
- **`CookieSecure` is the framework's enum.** The setting takes `Always` or `SameAsRequest`, and a host without it
  sets `Secure`.
- **The start check covers the two times only.** The refusal of `SameAsRequest` outside Development is plan 24's.
- **A cookie needs both values.** An accepted outcome without an id or a stamp answers `401`.
- **The scheme's options are set by `SessionCookieSetup`.** It is registered by type and reads `SessionOptions`, so
  nothing is taken from the service provider by hand.
- **`ApiRegistration` names `SessionOptions` through an alias.** `Microsoft.AspNetCore.Builder` has a type of the
  same name.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] `SignInRequestDto` is in the RED commit**
- **Found during:** Task 1, RED
- **Issue:** The tests post the request DTO, so they do not compile without it.
- **Fix:** The DTO, a contract type with no behaviour, was committed with the tests. The RED run still failed on
  assertions only.
- **Files modified:** `API.Abstractions/Account/SignInRequestDto.cs`
- **Commit:** `1f788ba`

**2. [Rule 3 - Blocking] `TestAccounts.CreateVerifiedAsync` takes the base type of the host**
- **Found during:** Task 1, RED
- **Issue:** The plan names the parameter as `ResumeApiFactory`. A host with its own settings is a
  `WebApplicationFactory<Program>` made by `WithWebHostBuilder`, and several tests need a verified account on such
  a host.
- **Fix:** The parameter is `WebApplicationFactory<Program>`, which a `ResumeApiFactory` is too. The helper also
  returns the id of the account.
- **Files modified:** `IntegrationTests/Infrastructure/TestAccounts.cs`
- **Commit:** `1f788ba`

**3. [Rule 2 - Missing check] A blank address is a third row of the empty-field test**
- **Found during:** Task 1, RED
- **Issue:** The use case trims the address, so an address of spaces is empty too, and nothing proved it.
- **Fix:** The theory has the rows empty address, blank address and empty password.
- **Files modified:** `IntegrationTests/Account/SignInTests.cs`
- **Commit:** `1f788ba`

**4. [Rule 3 - Blocking] The handler rounds `Retry-After` itself**
- **Found during:** Task 1, GREEN
- **Issue:** The rounding to whole seconds lives in `RateLimitRejection`, as a private part of the answer of the
  limiter. That file is outside this plan's list.
- **Fix:** `SignInEndpoint` has a private method with the same rule: rounded up, never below one. A later plan can
  make the two one.
- **Files modified:** `API/Account/SignInEndpoint.cs`
- **Commit:** `860ea45`

**5. [Rule 2 - Docs] The API document also got the folder `Account/` and the state of the limits**
- **Found during:** Task 2
- **Issue:** The folder table did not list `Account/`, and the document said that no product route takes a limit
  policy, which is no longer true.
- **Fix:** The row was added, and the sentence now says which two routes take their limits and which two are still
  to come.
- **Files modified:** `API/docs/README.md`
- **Commit:** `ea89a98`

No file outside the plan's list was changed.

## Issues Encountered

- **A usage limit stopped the run** for about 7 h 30 min before the RED commit. The work tree was checked after
  the pause and was as it had been left.
- **A comment line was too long three times in a row** after an edit of `ApiRegistration.cs` (SCR0007). The
  comment was wrapped again; no rule was changed.
- **`corepack pnpm run generate:check` could not run here.** The script starts `pnpm` by its bare name, and this
  shell has `corepack` only, so it stopped with `spawnSync pnpm ENOENT` before it compared anything. The plan does
  not list this check. What it checks was done by hand: `corepack pnpm run generate` ran again after the commit,
  changed no file and left the work tree clean. Nothing was written to `.planning/WINDOWS.md`: the check is not
  one of the plan's, and the file is shared with the plan that runs beside this one.
- **The contract flow** ran as the plan orders it. The host ran on `http://127.0.0.1:65229` with its database and
  its mail folder in a new folder of the scratch space, and was stopped with `taskkill //PID 12688 //F` right after
  the copy was written. The process was confirmed as the one this run started before it was stopped, and the port
  is free. `dotnet build-server shutdown` was not run.

## Known Stubs

None. Two parts are built here and used later, and neither holds up this plan's goal:

- `SessionOptions.StampCheckInterval` is bound and checked at the start, and nothing reads it yet. The check of the
  security stamp of a session is a later plan's.
- `SessionCookieEvents` answers `401` and `403` in place of a redirect, and no route needs a session yet, so no
  test reaches the two events. The first route that needs a session has to prove them.

## Threat Flags

None. The route, the cookie and the scheme are the surface the plan's threat register names. Every threat with
the disposition `mitigate` has its mitigation in the code: T-02-57 to T-02-62 and T-02-124 by the tests named in
the coverage block, and T-02-SC because no package was installed.

## For the owner

Nothing in this plan needs a person. Two facts worth knowing:

- The session cookie carries `Secure` by the setting `Session:CookieSecure`. It is `Always` in `appsettings.json`
  and `SameAsRequest` in the Development settings, so the local run over plain HTTP gets a cookie the browser
  keeps. Nothing refuses `SameAsRequest` outside Development yet: that start check is plan 24's.
- T-02-124 is covered for five wrong passwords in a row, as the plan says. Tries spread over more time than the
  sign-in window less the lockout are not covered.

## Notes for later plans

- **Reading the session.** The account id of a signed-in request is the claim `SessionAuthentication.AccountIdClaim`
  in the format `D`, and the stamp is `SessionAuthentication.StampClaim`. Sign-out signs out of
  `SessionAuthentication.Scheme`.
- **The stamp check** belongs in `SessionCookieEvents.ValidatePrincipal`, with `SessionOptions.StampCheckInterval`
  and `IAccountSignInStore.GetSecurityStampAsync` behind a port of the application layer. The events class is
  registered as scoped, so it can take scoped services in its constructor.
- **The first route that needs a session** has to prove that a request without one answers `401` with the code
  `NotSignedIn` as a problem body and without `Location`.
- **Tests that need a session** call `TestAccounts.CreateVerifiedAsync(factory, client, email)` and then
  `TestAccounts.SignInAsync(client, email)`; the client of `ResumeApiFactory` keeps the cookie.
- **A host with a short lockout** needs `RateLimits:SignIn:Window` to outlast `Account:LockoutDuration`, or it does
  not start; the boundary test sets both.
- **`Retry-After` is rounded in two places**, `RateLimitRejection` and `SignInEndpoint`.
- **`Application.Abstractions/docs/README.md` still says it holds one port.** It was outside this plan's list, as
  plan 16 noted already.
- **`generate:check` needs `pnpm` on the path**; under `corepack` alone it stops before it checks.

## Self-Check: PASSED

- All 24 files of the four commits exist in the work tree.
- The commits `1f788ba`, `860ea45`, `ea89a98` and `7634918` are ancestors of the head.
- The work tree was clean before this file was written, and no process of this run is left.
