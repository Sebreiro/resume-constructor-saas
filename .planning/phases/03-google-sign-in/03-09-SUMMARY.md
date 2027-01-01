---
phase: 03-google-sign-in
plan: 09
subsystem: auth
tags: [dotnet, aspnet-core, openid-connect, pkce, data-protection, cookies, rate-limiting, openapi, orval]

requires:
  - phase: 03-google-sign-in
    provides: Plan 02 - the identity port `IIdentityProvider.StartAsync` with `IdentityRequestDto`
  - phase: 03-google-sign-in
    provides: Plan 04 - the adapter of the identity port and the stand-in at `/dev/google-stand-in`
  - phase: 03-google-sign-in
    provides: Plan 06 - `GoogleStartLimitPolicy` and the settings `Google:FlowLifetime`, `Google:SignUpLifetime`
provides:
  - Route `POST /api/account/google/start` (`ApiRoutes.AccountGoogleStart`, operation `googleStart`) and the route constant `ApiRoutes.AccountGoogleCallback`
  - Contract types `GooglePurpose` (`SignIn`), `GoogleStartRequestDto` (`purpose`, optional `returnTo`), `GoogleStartResponseDto` (`address`)
  - Port `IGoogleSignInService.StartAsync(redirectAddress, cancellationToken)` with `GoogleStartResultDto` and `GoogleStartOutcome`, and the use case `GoogleSignInService`
  - `GoogleCookies` (`WriteFlow`, `TakeFlow`, `FlowCookieName`, `CookiePath`, `FlowPurpose`) with the payload `GoogleFlowState`
  - `GoogleFlowOptions` (`FlowLifetime`, `SignUpLifetime`, `PublicAddress`) with `GoogleFlowOptionsValidator`
  - `GoogleStartEndpoint.RedirectAddressOf(options)`, the one builder of the redirect address
  - `ProblemResults.Unavailable()`, the one answer 503, without a code
  - Test helper `GoogleFlow` (`CreateClient`, `StartAsync`, `SignInBody`) and the test class `GoogleStartTests`
  - The contract copy and the generated client, mocks and schemas with `googleStart`
affects: [03-11 callback, 03-12 web app start of the sign-in, 03-13 sign-up with Google, 03-17 connect, 03-15 link routes]

actuals:
  tokens: 32177
  tasks: 3
  commits: 5

plan_head_before: 3d79468457080bbe26643f1f4a0c91739cdbad0f
plan_head_after: 7d88e1e685f6495226d43a7c671173d0e4d7d562

tech-stack:
  added: []
  patterns:
    - "State between two requests of one browser rests in a cookie whose payload is JSON protected by Data Protection with a purpose of the cookie's own; the issue time is inside the payload and is compared with the clock of the service"
    - "A cookie that is used once is deleted on the answer before it is read, whatever the request carries, and every failed read is 'none', never an exception"
    - "An address the service gives a provider is built from App:PublicAddress and a route constant, never from a request"
    - "A test reads a protected cookie back through the helper of the host on a request context of its own"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GooglePurpose.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GoogleStartRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GoogleStartResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/IGoogleSignInService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleStartOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleStartResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/GoogleSignInService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleStartEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleCookies.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleFlowState.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleFlowOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleFlowOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/GoogleFlow.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleStartTests.cs
    - src/frontend/user-app/src/api/generated/model/google-purpose.zod.ts
    - src/frontend/user-app/src/api/generated/model/google-start-body.zod.ts
    - src/frontend/user-app/src/api/generated/model/google-start-request-dto.zod.ts
    - src/frontend/user-app/src/api/generated/model/google-start-response-dto.zod.ts
    - src/frontend/user-app/src/api/generated/mocks/model/google-purpose.ts
    - src/frontend/user-app/src/api/generated/mocks/model/google-start-request-dto.ts
    - src/frontend/user-app/src/api/generated/mocks/model/google-start-response-dto.ts
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Problems/ProblemResults.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.faker.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.msw.ts
    - src/frontend/user-app/src/api/generated-mocks.test.ts

key-decisions:
  - "A body whose purpose is missing or is no value of the contract answers 400 without a code, as every body that cannot be bound, not 400 ValidationFailed as the plan wrote: the JSON contract refuses such a body before the route runs"
  - "GoogleFlowState.AccountId is a nullable id that is nothing for a sign-in, not an empty id"
  - "GoogleCookies is one instance for the host; WriteFlow stamps the issue time itself from the clock of the service, so no caller passes a time"
  - "TakeFlow deletes the cookie before it reads it, and a cookie is too old when it was issued Google:FlowLifetime ago or earlier; an issue time in the future is accepted"
  - "The flow cookie is Secure by Session:CookieSecure, read from the session settings: Always gives Secure, SameAsRequest gives Secure on a request over HTTPS"
  - "GoogleFlowOptions is bound from the sections Google and App; its validator checks the two lifetimes only, because the application layer already checks App:PublicAddress"
  - "A return path of more than 512 characters is dropped and the start still answers 200; the service never reads the path"
  - "GoogleStartRequestDto.returnTo has a default of nothing, so a body may leave the member out"
  - "IGoogleSignInService.StartAsync takes the absolute redirect address from the HTTP layer and writes no log line"

patterns-established:
  - "GoogleCookies keeps a private generic read and one builder of the cookie attributes, so the cookie of a pending sign-up is one more pair of members"
  - "GoogleFlow in the tests: a client that keeps cookies and follows no redirect, and a start that returns the address"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "POST /api/account/google/start for a sign-in answers 200 with one value, the address of the provider, with Cache-Control no-store, and sets the flow cookie"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleStartTests.cs#PostGoogleStart_SignIn_Returns200WithTheAddressOfTheProvider, #PostGoogleStart_SignedInCaller_StartsAFlow, #PostGoogleStart_BodyWithUnknownMembers_ReadsTheBodyWithoutThem"
        status: pass
  - id: D2
    description: "The flow cookie is HttpOnly, SameSite=Lax, limited to /api/account/google, lives 600 seconds and is Secure by the setting of the session cookie"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleStartTests#PostGoogleStart_SignIn_SetsTheFlowCookieWithItsAttributes, #PostGoogleStart_CookieSecureAlways_SetsASecureCookie"
        status: pass
  - id: D3
    description: "The cookie holds the state, the nonce, the PKCE verifier, the purpose, the return path and the issue time, protected: not readable, not changeable, used once, too old by the clock of the service"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleStartTests#PostGoogleStart_FlowCookie_HoldsTheStateOfTheAddressAndIsNotReadable, #TakeFlow_ChangedCookieValue_ReadsAsNone, #TakeFlow_CookieOlderThanItsLifetimeOnTheTestClock_ReadsAsNone, #TakeFlow_AnyRead_DeletesTheCookieWithItsPath, #PostGoogleStart_Twice_GivesANewStateEachTime, #PostGoogleStart_ReturnToLongerThan512Characters_IsNotKept, #PostGoogleStart_SignIn_WritesNoValueOfTheFlowToALog"
        status: pass
  - id: D4
    description: "The redirect address is built from App:PublicAddress and the route constant of the callback, never from the Host header"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleStartTests#PostGoogleStart_AnyHostHeader_BuildsTheRedirectAddressFromThePublicAddress, #PostGoogleStart_PublicAddressEndsWithASlash_BuildsTheSameRedirectAddress"
        status: pass
  - id: D5
    description: "The route carries the request header check and the limit per client address; the header check runs before the limit"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleStartTests#PostGoogleStart_WithoutTheRequestHeader_Returns400RequestHeaderMissing, #PostGoogleStart_OverTheLimit_Returns429WithRetryAfter, #PostGoogleStart_LimitedRequestWithoutTheHeader_IsRefusedForTheHeader; RequestHeaderTests (every mapped route)"
        status: pass
  - id: D6
    description: "An unreachable provider answers 503 as a problem body without a code and sets no cookie"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleStartTests#PostGoogleStart_ProviderNotReachable_Returns503WithoutACodeAndSetsNoCookie; ProblemCodeTests pass unchanged"
        status: pass
  - id: D7
    description: "A purpose that is missing or unknown answers 400 and sets no cookie. Met without the validation code the plan named: the answer is the 400 without a code of a body that cannot be bound"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleStartTests#PostGoogleStart_MissingOrUnknownPurpose_Returns400AndSetsNoCookie (5 cases)"
        status: pass
    human_judgment: "The plan's truth says '400 with the validation code'. The built answer is 400 without a code. See 'Deviations from Plan', item 1."
  - id: D8
    description: "A lifetime of a cookie that is not positive stops the host at start and names the setting"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleStartTests#CreateClient_GoogleLifetimeZero_FailsAndNamesTheSetting (2 cases); HostSettingsTests pass unchanged"
        status: pass
  - id: D9
    description: "The published document, its committed copy and the generated client hold googleStart, and no path of the callback or of the stand-in"
    verification:
      - kind: integration
        ref: "ApiContractTests and ProblemDocumentTests (19 tests); pnpm run typecheck; vitest src/api/generated-mocks.test.ts (2 tests); a second run of both generators changed nothing"
        status: pass
  - id: D10
    description: "The document of the HTTP layer describes the start route, the flow cookie with its helper and settings, and the answers without a code"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation (7 tests)"
        status: pass

duration: 26min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 09: The start of a sign-in with Google Summary

**`POST /api/account/google/start` answers the address of the identity provider and keeps the state value, the
nonce and the PKCE verifier of the sign-in in the flow cookie `rc_google_flow`, protected by Data Protection with
a purpose of its own; the redirect address comes from `App:PublicAddress` alone, the route is limited per client
address, and an unreachable provider answers 503 without a code.**

## Performance

- **Duration:** 26 min
- **Started:** 2027-01-01T00:23:41Z
- **Completed:** 2027-01-01T00:49:08Z
- **Tasks:** 3 of 3
- **Files changed:** 33
- **Commits:** 5 task commits, measured from `3d79468` to `7d88e1e`

## Accomplishments

- The start route, with its operation `googleStart`, its tag, its limit policy and its declared answers
  (200, 400, 429, 500, 503). No answer is a redirect; the app moves the browser to the address.
- `GoogleCookies`, the one class that writes, reads and deletes a cookie of the Google flow. The flow cookie is
  `HttpOnly`, `SameSite=Lax`, limited to `/api/account/google`, lives `Google:FlowLifetime` and is `Secure` by
  `Session:CookieSecure`. Its lifetime is counted on the clock of the service, and it is used once.
- The use case `GoogleSignInService` behind `IGoogleSignInService`: it asks the identity port and names no
  identity library and no HTTP type.
- `GoogleFlowOptionsValidator`: a host whose `Google:FlowLifetime` or `Google:SignUpLifetime` is not positive
  does not start, and the failure names the full key.
- `ProblemResults.Unavailable()`, the one answer 503 of the product routes, without a code.
- The contract copy, the generated client, its mocks and its schemas hold `googleStart`; the mock of the start
  answer is checked against its schema.
- The document of the HTTP layer has a part "Cookies of a sign-in with Google", the row of the route, the
  outcome table and the list of the answers without a code.

## Task Commits

1. **Task 1: The start route answers the address and sets the flow cookie**
   - `4d9c3a6` test(03-09): add failing tests for the start of a Google sign-in (RED)
   - `0b75902` feat(03-09): start a Google sign-in and keep its values in the flow cookie (GREEN)
2. **Task 2: The refusals of the start route and the start rule of the lifetimes**
   - `de8a430` test(03-09): add tests for the refusals of the Google start and its lifetimes (RED)
   - `6b57a92` feat(03-09): refuse wrong lifetimes of the Google cookies at the start of the host (GREEN)
3. **Task 3: The contract copy, the generated client and the document of the HTTP layer**
   - `7d88e1e` feat(03-09): publish the Google start in the contract copy and the generated client

## TDD Gate Compliance

Both TDD tasks have a `test(03-09)` commit before their `feat(03-09)` commit. Each RED run wrote a JUnit report,
and `gsd-tools check tdd-red-evidence` answered `RED_EVIDENCE_OK` (`target_test_failed`) for both records, which
are in the ignored folder `.gsd/tdd-evidence/03-09/`.

| Task | RED run | Target test | GREEN run |
|------|---------|-------------|-----------|
| 1 | 14 tests, 14 failed, each on a Shouldly assertion: the start route was not mapped and answered 404 | `PostGoogleStart_SignIn_Returns200WithTheAddressOfTheProvider` | `GoogleStartTests` and `RequestHeaderTests`: 23 passed |
| 2 | 25 test cases, 2 failed: the two cases of `CreateClient_GoogleLifetimeZero_FailsAndNamesTheSetting`, because no rule checked the lifetimes | that theory, case `Google:FlowLifetime` | `GoogleStartTests`, `ProblemDetailsTests`, `RateLimitTests`, `HostSettingsTests`: 59 passed |

Two things to know about the RED phases:

- **The RED commit of task 1 holds production types.** The tests name `GooglePurpose`, the two DTOs, the two
  route constants, `GoogleFlowState` and `GoogleCookies.TakeFlow`, so these are in the RED commit for the tests to
  compile. `GoogleCookies` was there with the one member the tests call, which threw; the GREEN commit replaced
  it whole. Plan 03-07 of this run did the same.
- **In the RED run of task 2 only the lifetime theory was red.** The nine other new test cases passed at once:
  the 400 of a body that cannot be bound, the request header check, the limit and the order of the two come from
  the pipeline, and task 1 already answered 503 for an unreachable provider, as its own action said. They pin
  that behaviour; they did not drive new code. The GREEN commit of task 2 moved the 503 into
  `ProblemResults.Unavailable()` and added the validator.

## What the route answers

| Outcome | Status | Code | Cookie |
|---------|--------|------|--------|
| A sign-in is started | `200` with `address`, `Cache-Control: no-store` | | `rc_google_flow` is set |
| A body whose `purpose` is missing, `Unknown`, another name, another casing or a number | `400` | none | none |
| No request header | `400` | `RequestHeaderMissing` | none |
| A client address over `RateLimits:GoogleStart` | `429` with `Retry-After` | `RateLimited` | none |
| The identity provider cannot be reached | `503` | none | none |

## Checks and results

Every check the plan names was run, and all pass. No run of the whole solution, of `pnpm check` or of the e2e
suite was made.

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | pass |
| `dotnet build ResumeConstructor.Core.slnx -c Release` (after every change) | pass, 0 warnings |
| Task 1: `--filter-class "*GoogleStartTests" "*RequestHeaderTests"` | 23 passed |
| Task 1: ArchitectureTests `--filter-class "*ContractTypeTests"` | 4 passed |
| Task 2: `--filter-class "*GoogleStartTests" "*ProblemDetailsTests" "*RateLimitTests" "*HostSettingsTests"` | 59 passed |
| Task 2, added: `--filter-class "*ProblemCodeTests" "*RequestHeaderTests"`, for "no other answer changed its code" | 17 passed |
| Task 3: `--filter-class "*ApiContractTests" "*ProblemDocumentTests"` | 19 passed |
| Task 3: ArchitectureTests `--filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation` | 7 passed |
| Task 3: `corepack pnpm run typecheck` | pass |
| Task 3: `corepack pnpm exec vitest run --project component src/api/generated-mocks.test.ts` (run alone, first try) | 2 passed |
| A second run of `generate:api` and `generate:worker` | no file changed |
| `prettier --check` of the edited test file and the contract copy | pass |
| Acceptance: the endpoint reads no `Host` header and no scheme of a request | pass, by search |
| Acceptance: no Application type of the plan names an identity library or an HTTP type | pass, by search |
| Acceptance: the copy holds `/api/account/google/start` and no path of the callback or of the stand-in | pass |

The contract flow started the built host on `http://127.0.0.1:50593` with a database and a mail folder in a
temp folder, wrote the copy, and stopped that one process by its id (17336). The port was free afterwards. No
other program was started.

## Decisions Made

- **The purpose is refused by the JSON contract, not by the route.** See deviation 1.
- **`AccountId` is a nullable id.** The plan's text says "empty for a sign-in". A nullable id that is nothing
  says the same without a magic value, and the project rules prefer `is null` checks. Plan 17 writes the id of
  the account for the purpose `Connect`.
- **`WriteFlow` stamps the issue time.** The helper reads the clock, so the start route and later callers cannot
  pass a wrong time.
- **The age rule.** A cookie is too old when `now - issuedAt >= Google:FlowLifetime`: it reads at 9:59 and is none
  at 10:00. An issue time in the future is accepted, because only the service writes it.
- **`Secure` follows the session cookie.** `GoogleCookies` reads `SessionOptions.CookieSecure`. Outside the
  Development environment that setting must be `Always`, which the session's own start check enforces, so no
  such host sets a flow cookie without `Secure`.
- **One options class for two sections.** `GoogleFlowOptions` takes the two lifetimes from `Google` and the
  public address from `App`, as `RateLimitOptions` does with its two sections. The application layer's
  `PublicAddressOptions` is internal to Application, and API may not reference that project.
- **The validator checks the lifetimes only.** `App:PublicAddress` is already checked at start by the
  application layer, and a second failure for the same setting would break the tests that expect one.
- **A return path that is too long is dropped, not refused.** The start answers 200 and the cookie holds no
  return path. The server never reads the path; the app's list of safe paths decides (plan 12).
- **A signed-in caller may start a flow**, and the start changes nothing of the session. Plan 17 decides what a
  callback does for a caller who is signed in.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Plan against a documented rule] A missing or unknown purpose answers 400 without a code**
- **Found during:** Task 2
- **Issue:** The plan asks for `PostGoogleStart_MissingOrUnknownPurpose_Returns400ValidationFailed`: a body
  without `purpose`, with `Unknown` or with a name the enum does not have answers 400 `ValidationFailed` with a
  field error `purpose: Required`. The JSON contract of the product cannot give that answer. A constructor
  parameter without a default is required, and an enum is read only by an exact name of the contract, so all
  three bodies are refused when the body is bound, before the route runs. The answer is then the 400 without a
  code that every route gives for a body that cannot be bound. The code in the route would be unreachable.
- **What was built:** The DTO stays strict (`GooglePurpose purpose`, required), and the route has no branch for
  a purpose that is not `SignIn`. The test is `PostGoogleStart_MissingOrUnknownPurpose_Returns400AndSetsNoCookie`,
  a theory of five bodies (no member, `Unknown`, another name, another casing, a number): each answers 400 as a
  problem body with a trace id, no code, no field errors and no cookie.
- **Ways that were not taken:** a nullable, optional `purpose`, which would publish the member as optional and
  still not catch `Unknown` or another name; a change of the enum converter, which is outside the plan's file
  list and would weaken a rule of the contract for every route; reading the body by hand in the route.
- **Effect:** The plan's truth "A purpose that is missing or unknown answers 400 with the validation code" is
  met as "answers 400 and sets no cookie", without the code. The app always sends `SignIn`, so no user sees the
  difference. If the validation code is wanted, it needs a decision about the JSON contract.
- **Files:** `GoogleStartTests.cs`, `GoogleStartEndpoint.cs` (its summary states the rule), API `docs/README.md`
- **Commits:** `de8a430`, `6b57a92`, `7d88e1e`

**2. [Rule 2 - Missing proofs] Tests beyond the plan's list**
- **Found during:** Task 1
- **Added:** `PostGoogleStart_SignIn_WritesNoValueOfTheFlowToALog` (no state, nonce, verifier or cookie value in
  any log entry of the host), `PostGoogleStart_PublicAddressEndsWithASlash_BuildsTheSameRedirectAddress`,
  `PostGoogleStart_SignedInCaller_StartsAFlow` and `PostGoogleStart_BodyWithUnknownMembers_ReadsTheBodyWithoutThem`.
- **Commit:** `4d9c3a6`

### Notes on the plan's wording

- `GoogleStartRequestDto` has `returnTo = null` as a default. Without it the member would be required, and the
  app sends no return path from the sign-up page.
- The plan's action for task 3 speaks of "the two cookies' helper". Only the flow cookie exists after this plan.
  The document says that the change that adds the sign-up with Google adds the second cookie.
- `.planning/WINDOWS.md`, `STATE.md` and `ROADMAP.md` were not written: the caller owns them.

## For the owner

Nothing to do. The answer 503 without a code for an unreachable provider is the default of the run
(`.planning/QUESTIONS.md`, entry 78).

One thing to look at when there is time: deviation 1. The start answers 400 without a code, not 400
`ValidationFailed`, for a body whose purpose cannot be read.

## Notes for later plans

- **Plan 11 (callback).** Read the flow with `GoogleCookies.TakeFlow(httpContext)`: it deletes the cookie and
  returns `GoogleFlowState?` (`State`, `Nonce`, `CodeVerifier`, `Purpose`, `AccountId`, `ReturnTo`, `IssuedAt`),
  or nothing. Compare `State` with the query in fixed time. Give the provider
  `GoogleStartEndpoint.RedirectAddressOf(options: options.Value)`, the same address as the start. The public
  address is `GoogleFlowOptions.PublicAddress`. For the cookie of a pending sign-up add `WritePendingSignUp`,
  `ReadPendingSignUp` and `DeletePendingSignUp` to `GoogleCookies` with a purpose constant of their own; the
  private `Read<TPayload>`, `IsYoungerThan` and `OptionsOf` already serve any payload, and
  `GoogleFlowOptions.SignUpLifetime` is bound and checked.
- **Plans 11, 13, 17 (tests).** `GoogleFlow.CreateClient(factory)` gives a client that keeps cookies and follows
  no redirect; `GoogleFlow.StartAsync(client, returnTo)` posts the start and returns the address;
  `GoogleFlow.SignInBody(returnTo)` is the body as a `JsonObject`. The enum goes as its name: `PostAsJsonAsync`
  of the DTO would send a number, which the server refuses. The cookie has the path `/api/account/google`, so
  the client sends it to the callback only under that path.
- **Plan 17 (connect).** Add `Connect` to `GooglePurpose`; pass the id of the account as `accountId` to
  `WriteFlow`, which the start route gives as `null` today. The case `"NotAPurpose"` of the purpose theory stays
  valid; no test uses the name `Connect` as an unknown value.
- **Plan 12 (web app).** The generated client has `googleStart` with the body `{ purpose: "SignIn", returnTo? }`
  and the answer `{ address }`. The 503 and the 400 of a body that cannot be bound carry no code.
- **Documents that lag, outside this plan's file list, not changed:**
  - `src/backend/docs/code-architecture.md`: "Six limits" (line 228) and the list of options classes that are
    checked at start (line 88) do not name the Google start and `GoogleFlowOptions`.
  - `ResumeConstructor.Core.API.Abstractions/docs/README.md`: "nine account routes", and its route table lacks
    `AccountGoogleStart` and `AccountGoogleCallback`.
  - `ResumeConstructor.Core.Application.Abstractions/docs/README.md` and the Application document: no
    `IGoogleSignInService`.
  - `ResumeConstructor.Core.CompositionRoot/docs/README.md`: the table of start checks lacks the two lifetimes.
  - `ResumeConstructor.Core.IntegrationTests/docs/README.md`: "nine account routes"; no `GoogleStartTests`, no
    `GoogleFlow`.
- The API document still says that the published document does not name the 429 of `verifyEmail` and
  `resetPassword`. That is true after this plan; plan 15 owns those two routes.

## Known Stubs

None.

## Threat Flags

None. The new surface, the start route and the flow cookie, is the surface of the plan's threat model
(T-03-32 to T-03-36), and each mitigation has its test. No package was installed.

## Self-Check: PASSED

- Every created file of the list exists.
- The commits `4d9c3a6`, `0b75902`, `de8a430`, `6b57a92` and `7d88e1e` are ancestors of `HEAD`.
- Every changed file is in the plan's file list; the working tree was clean before this file was written.
