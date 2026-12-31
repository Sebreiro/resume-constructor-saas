---
phase: 02-accounts
plan: 13
subsystem: api
tags: [request-header, csrf, rate-limiting, sliding-window, problem-details, pipeline-order, decision-record]

requires:
  - phase: 02-accounts
    provides: "Plan 02: the contract constants ApiHeaders.Request and ApiHeaders.RequestValue, the section RateLimits of the settings, and ResumeApiFactory, whose client sends the header and whose host has generous limits"
  - phase: 02-accounts
    provides: "Plan 09: the problem codes RequestHeaderMissing and RateLimited, ProblemResults.CodeMember, and the code by status that gives a 429 problem the code RateLimited"
provides:
  - "RequestHeaderMiddleware: every request under /api whose method is not GET, HEAD or OPTIONS answers 400 with the code RequestHeaderMissing unless it carries the fixed header with its fixed value; it needs no endpoint"
  - "Four limit policies per client address with Name constants: SignUpLimitPolicy, SignInLimitPolicy, ResendVerificationLimitPolicy, ForgotPasswordLimitPolicy; a route takes one with RequireRateLimiting(policyName: XLimitPolicy.Name)"
  - "ClientAddressLimitPolicy: the base of a limit per client address (fixed window, no queue); SignInLimitPolicy counts in a sliding window of SignInLimitPolicy.Segments (10) segments"
  - "RateLimitOptions and RateLimitEntryOptions (section RateLimits, and Account:LockoutDuration) with RateLimitOptionsValidator: the host does not start with a number that is not positive, or with a sign-in window that, less one segment, is not longer than the lockout"
  - "RateLimitRejection: 429 as a problem body with the code RateLimited and a Retry-After header in whole seconds, also for the sliding window"
  - "The pipeline order: UseExceptionHandler, UseStatusCodePages, UseRouting, UseHttpLogging, UseExceptionHandler, UseRateLimiter, UseMiddleware<RequestHeaderMiddleware>, the endpoints"
  - "The section Request protection of code-architecture.md, the part Request protection of record 0004, and the pipeline order in the API document"
affects: [02-14, 02-16, 02-17, 02-20, 02-23, 02-25]

actuals:
  tokens: 26420
  tasks: 2
  commits: 4
plan_head_before: 4207e9f185390028566fb0112b5f675a34b92ea1
plan_head_after: 9f775e9658671d679e180e71825b9fb550684b75

tech-stack:
  added: []
  patterns:
    - "A limit is a policy class that derives from ClientAddressLimitPolicy, takes IOptions<RateLimitOptions> by constructor and holds its Name constant; the limiter activates it by type, so no code resolves a service"
    - "A limit policy answers its own rejected request and passes its window to RateLimitRejection, because not every limiter names the time to wait"
    - "A check that must cover every route reads only the path and the method in a middleware, and its test reads the mapped routes of the host"
    - "A test proves a limit on a route of its own, added with an IStartupFilter, on a host whose limit is lowered with UseSetting"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RequestHeaderMiddleware.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitEntryOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/ClientAddressLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/SignUpLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/SignInLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/ResendVerificationLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/ForgotPasswordLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitRejection.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RequestHeaderTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/docs/code-architecture.md
    - docs/architecture/decisions/0004-error-codes-and-request-protection.md

key-decisions:
  - "Each limit policy answers its own rejected request and passes its window: the lease of a sliding window names no time to wait, so a host-wide rejection method would send the sign-in 429 without Retry-After"
  - "Retry-After of the sign-in limit is its whole window, the longest wait; of a fixed window it is the time the limiter names"
  - "The header check matches the path /api and everything under it without regard to letter case, as routing does"
  - "The header check writes its 400 with TryWriteAsync, so a request with an odd Accept header gets an empty 400 and no exception"
  - "The start check of the sign-in window runs only when the window is positive, so a window of zero gives one failure, not two"
  - "The shortest time the sign-in limit holds a spent permit is one method of SignInLimitPolicy that reads Segments; the validator calls it, so the start check and the limiter cannot drift apart"

patterns-established:
  - "Request protection: a new changing route is covered by the header check without code; a new route that sends an e-mail or checks a secret takes a limit policy (a review item)"
  - "Pipeline order: a step that can refuse a request stands after request logging, so the refused request writes its request log line"

requirements-completed: [ACCT-01, ACCT-03, ACCT-04, ACCT-05]

coverage:
  - id: D1
    description: "Every mapped route under /api that is not a GET, HEAD or OPTIONS answers 400 with the code RequestHeaderMissing without the header or with another value, also a path without a route; a GET needs none"
    requirement: "ACCT-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RequestHeaderTests.cs#EveryMappedRoute_NotAGetWithoutTheHeader_Returns400WithTheCode"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RequestHeaderTests.cs#Post_PathWithoutARouteAndWithoutTheHeader_Returns400"
        status: pass
    human_judgment: false
  - id: D2
    description: "A request the header check or a limit refuses still writes its request log line"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RequestHeaderTests.cs#PostSignUp_WithoutTheHeader_WritesTheRequestLogLine"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs#LimitedRoute_OverTheLimit_WritesTheRequestLogLine"
        status: pass
    human_judgment: false
  - id: D3
    description: "A request over a limit answers 429 as a problem body with the code RateLimited and a Retry-After header in whole seconds, for the sliding and for the fixed window; each policy counts on its own"
    requirement: "ACCT-03"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs#LimitedRoute_OverTheLimit_Returns429WithRetryAfterAndTheCode"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs#TwoPolicies_OneOverItsLimit_TheOtherStillPasses"
        status: pass
    human_judgment: false
  - id: D4
    description: "A host whose limit numbers are not positive, or whose sign-in window less one segment is not longer than the lockout, does not start and names the settings; the sign-in limit holds a spent permit after half its window"
    requirement: "ACCT-04"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs#CreateClient_SignInWindowDoesNotOutlastTheLockout_FailsAndNamesBothSettings"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs#CreateClient_PermitLimitZero_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs#SignInPolicy_SpentPermit_IsStillHeldAfterHalfTheWindow"
        status: pass
    human_judgment: false
  - id: D5
    description: "The rule on request protection is written in code-architecture.md, in record 0004 and in the API document, with the pipeline order in full"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation"
        status: pass
    human_judgment: true
    rationale: "The documentation tests prove the links and the record template, not that the text states the rule well; a reader judges the wording"

duration: 25min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 13: Request protection Summary

**A request header check on every changing request under `/api`, and four limits per client address that answer
`429` with `Retry-After`, with sign-in in a sliding window checked against the lockout time when the host starts**

## Performance

- **Duration:** 25 min
- **Started:** 2026-12-31T02:41:27Z
- **Completed:** 2026-12-31T03:06:00Z
- **Tasks:** 2
- **Files modified:** 16 (12 created, 4 modified)

## Accomplishments

- `RequestHeaderMiddleware` refuses every request under `/api` whose method is not `GET`, `HEAD` or `OPTIONS`
  unless it carries `ApiHeaders.Request` with exactly `ApiHeaders.RequestValue`. The answer is `400` with the code
  `RequestHeaderMissing`. It reads the path and the method only, so a path without a route is refused too.
- Four limit policies per client address exist, with numbers from the section `RateLimits`: sign-up, send-again
  and forgot-password in a fixed window, sign-in in a sliding window of ten segments.
- A request over a limit answers `429` as a problem body with the code `RateLimited` and a `Retry-After` header.
- The host does not start with a permit limit or a window that is not positive, or with a sign-in window that,
  less one segment, is not longer than `Account:LockoutDuration`. The error names the settings and no value.
- The pipeline reads: `UseExceptionHandler`, `UseStatusCodePages`, `UseRouting`, `UseHttpLogging`,
  `UseExceptionHandler`, `UseRateLimiter`, `UseMiddleware<RequestHeaderMiddleware>`, the endpoints. No call that
  existed was moved.
- The rule is written in `code-architecture.md` (section "Request protection" and two review items), in record
  0004 (part "Request protection" and six consequences) and in the API document (folder row, "Pipeline order",
  "Request protection").
- No product route takes a limit policy yet; plans 16, 20, 23 and 25 attach them.

## Task Commits

| Task | Step | Commit | Subject |
|------|------|--------|---------|
| 1 | RED | `c25367c` | test(02-13): add failing tests for the request header check |
| 1 | GREEN | `3348fe0` | feat(02-13): refuse a changing request without the request header |
| 2 | RED | `a52aae1` | test(02-13): add failing tests for the four limits per client address |
| 2 | GREEN | `9f775e9` | feat(02-13): limit four kinds of request per client address |

No refactor commit was needed. The plan metadata commit holds this file only.

## TDD record

The evidence of each RED run is in `.gsd/tdd-evidence/02-13/` (ignored by git): the JUnit report, the console
text, the exit code and the record that the evidence check read.

### Task 1

- **RED run:** `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class
  "*RequestHeaderTests"` with the JUnit report. Exit 2. Seven tests ran: four failed, three passed.
- **Evidence check:** `RED_EVIDENCE_OK` (`target_test_failed`), target
  `RequestHeaderTests.EveryMappedRoute_NotAGetWithoutTheHeader_Returns400WithTheCode`.
- **Semantic assessment:** the four failures are the planned assertions. The every-route test got no code, the
  wrong-value test got `204` in place of `400`, the path without a route got `404` in place of `400`, and the log
  test got a status other than `400`. The three passes are guards of behaviour that must stay: a sign-up with the
  header answers `204`, a `GET` answers `200`, a form body with the header answers `415`. No build, load or
  fixture fault.
- **GREEN run:** the plan's command for Task 1. Exit 0, 27 passed.

### Task 2

- **RED run:** `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class
  "*RateLimitTests"` with the JUnit report. Exit 2. Nine tests ran: six failed, three passed.
- **Evidence check:** `RED_EVIDENCE_OK` (`target_test_failed`), target
  `RateLimitTests.LimitedRoute_OverTheLimit_Returns429WithRetryAfterAndTheCode`.
- **Semantic assessment:** the six failures are the planned assertions. Three tests expected `429` and got `200`,
  because no limiter existed. Three tests expected the host not to start, and it started. The three passes are
  guards: a route without a policy is never limited, the default test host is not limited by ten calls, and a
  host whose sign-in window outlasts the lockout starts. The four policy classes held only their `Name`
  constants, so the test assembly compiled. No build, load or fixture fault.
- **GREEN run:** the plan's command for Task 2. Exit 0: 20 passed in the integration tests, 7 passed in the
  documentation tests.

## Checks

| Check | Result |
|-------|--------|
| Worktree, branch and base at the start | Pass: branch `worktree-agent-a3593d2f7b71bc8a3`, base `4207e9f` |
| Build of the test project, `-c Release`, after each change | Pass, no warning |
| Task 1 RED, `--filter-class "*RequestHeaderTests"` | Exit 2 as planned: 4 failed, 3 passed |
| Task 1 verify: `RequestHeaderTests`, `ProblemDetailsTests`, `ProblemCodeTests`, `RequestLoggingTests`, `SignUpTests` | Pass: 27 of 27 |
| Task 2 RED, `--filter-class "*RateLimitTests"` | Exit 2 as planned: 6 failed, 3 passed |
| Task 2 GREEN, first run of `RateLimitTests` | Fail: 1 of 9, the sign-in `429` had no `Retry-After`; fixed in the code (deviation 2) |
| Task 2 verify: `RateLimitTests`, `RequestHeaderTests`, `HostProcessTests` | Pass: 20 of 20 |
| Task 2 verify: architecture tests, namespace `Documentation` | Pass: 7 of 7, run again after the last doc change |
| `ApiContractTests`, `IdentitySettingsTests`, `HostSettingsTests`, `ProblemCodeTests`, `ProblemDetailsTests`, `RequestLoggingTests`, `SignUpTests` on the final code | Pass: 47 of 47 |
| No literal header name in the API project; the middleware reads `ApiHeaders` | Pass |
| Only `SignInLimitPolicy` has a sliding window; one `Segments` constant | Pass |
| No product route has a limit policy | Pass: `RequireRateLimiting` stands only in `RateLimitTests` |

Not run, as the run's rules ask: the whole backend solution's tests, the architecture tests outside the namespace
`Documentation`, and every frontend check.

## Files Created/Modified

- `ResumeConstructor.Core.API/Protection/RequestHeaderMiddleware.cs` - the header check
- `ResumeConstructor.Core.API/Protection/RateLimitOptions.cs`, `RateLimitEntryOptions.cs` - the numbers of the limits
- `ResumeConstructor.Core.API/Protection/RateLimitOptionsValidator.cs` - the start checks
- `ResumeConstructor.Core.API/Protection/ClientAddressLimitPolicy.cs` - the base of a limit per client address
- `ResumeConstructor.Core.API/Protection/SignUpLimitPolicy.cs`, `SignInLimitPolicy.cs`,
  `ResendVerificationLimitPolicy.cs`, `ForgotPasswordLimitPolicy.cs` - the four policies
- `ResumeConstructor.Core.API/Protection/RateLimitRejection.cs` - the `429` answer
- `ResumeConstructor.Core.API/ApiRegistration.cs` - the registration of the limits, the two new pipeline steps,
  both documentation comments
- `ResumeConstructor.Core.API/docs/README.md` - the folder row, "Pipeline order", "Request protection", the
  request log sentence
- `ResumeConstructor.Core.IntegrationTests/Protection/RequestHeaderTests.cs` - seven tests
- `ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs` - ten tests, eleven cases
- `src/backend/docs/code-architecture.md` - the section "Request protection", two review items
- `docs/architecture/decisions/0004-error-codes-and-request-protection.md` - the part "Request protection", six
  consequences

## Decisions Made

- The partition key is the remote address of the connection, with an IPv4 address inside an IPv6 one written as
  IPv4, and one fixed text when there is none.
- The header check lets `GET`, `HEAD` and `OPTIONS` pass, as the plan's choices say; the every-route test leaves
  the same three out.
- The header check also covers the path `/api` itself and compares the path without regard to letter case.
- `Retry-After` is rounded up to whole seconds and is never below one.
- The message of the lockout check names `RateLimits:SignIn:Window` and `Account:LockoutDuration` and no value.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The RED commit of Task 2 holds the four policy classes as their `Name` constants**
- **Found during:** Task 2, RED
- **Issue:** the tests name `SignInLimitPolicy.Name` and its three siblings, so the test assembly does not
  compile without the classes, and a build fault is no RED evidence.
- **Fix:** the four classes were added as static classes with the `Name` constant only; the GREEN commit made
  them the real policies. Plans 05 and 09 did the same.
- **Files modified:** the four `*LimitPolicy.cs` files
- **Commit:** `a52aae1`

**2. [Rule 1 - Bug] The sign-in `429` had no `Retry-After`, so each policy now answers its own rejected request**
- **Found during:** Task 2, first GREEN run (`LimitedRoute_OverTheLimit_Returns429WithRetryAfterAndTheCode`)
- **Issue:** the plan gives the base policy no rejection handler and passes one rejection method to
  `AddRateLimiter`, which copies the time from the lease. The lease of a sliding window names no time, so the
  sign-in answer carried no `Retry-After`, against the plan's own truth.
- **Fix:** `ClientAddressLimitPolicy.OnRejected` calls `RateLimitRejection.WriteAsync(context, window)` with the
  window of its entry. The method writes the time of the lease when there is one and the window otherwise.
  `AddRateLimiter` sets the status `429` and the four policies, and no rejection method of its own. A host-wide
  method cannot know the window without resolving a service, which the layer rules forbid.
- **Files modified:** `ClientAddressLimitPolicy.cs`, `RateLimitRejection.cs`, `ApiRegistration.cs`
- **Commit:** `9f775e9`

**3. [Rule 2 - Missing proof] Two proofs were added to `RateLimitTests`**
- **Found during:** Task 2, GREEN
- **Issue:** deviation 2 made the fixed and the sliding window take different paths to `Retry-After`, and the
  planned test proved one. The documents also say that a request over a limit writes its request log line, and
  no test proved it.
- **Fix:** `LimitedRoute_OverTheLimit_Returns429WithRetryAfterAndTheCode` became a theory with the sign-in and
  the sign-up policy. `LimitedRoute_OverTheLimit_WritesTheRequestLogLine` was added. The class has ten tests and
  eleven cases; the plan names nine.
- **Files modified:** `RateLimitTests.cs`
- **Commit:** `9f775e9`

### Other differences

- **The truth "a body that is not JSON is refused with 415, with or without the header".** Without the header a
  `POST` is answered `400` by the check before any endpoint reads the body. The test proves `415` with the
  header. The order is the one the plan fixes, so nothing was changed.
- **The first RED run of Task 1 gave no result.** It passed a report option this test runner does not know and
  ended with exit 5 and no test run. It was run again with the right option before any product code was written.
- **Test classes beyond the plan's verify commands.** `ApiContractTests` (named by an acceptance point),
  `IdentitySettingsTests` and `HostSettingsTests` were run on the final code, because the change adds start
  checks of settings.
- **The broken-windows ledger was not written.** It is a planning file outside the plan's list.

## Files changed outside the plan's list

None. The sixteen changed files are the sixteen of the plan's list.

## Known Stubs

None.

## For the owner

Nothing to do.

## Issues Encountered

- The limiter's lease of a sliding window carries no retry-after value. See deviation 2.
- A request without the header to a limited route spends a permit of its limit before it is refused with `400`,
  because the rate limiter stands before the header check, as the plan fixes.

## Notes for later plans

- **Plans 16, 20, 23, 25:** a route takes its limit with `.RequireRateLimiting(policyName: XLimitPolicy.Name)`.
  A test host has no client address, so every call of one host counts as one client. A test that calls a limited
  route more often than the factory's number allows gets `429`; it raises the number with `UseSetting` on a host
  of its own, as `RateLimitTests.WithSettings` does.
- **Plan 20:** `UseAuthentication` and `UseAuthorization` go between `UseMiddleware<RequestHeaderMiddleware>` and
  the endpoints. Record 0004 states that the session cookie is `SameSite=Lax`. The boundary test of the sign-in
  window against the lockout is still to be written there; `SignInLimitPolicy.EarliestReturnOfAPermit` gives the
  shortest time the limit holds a spent permit.
- **`Retry-After` of sign-in** is the whole window, the longest wait. A client that comes back earlier may be
  let in.
- **Plan 14** adds the header in the web app's transport. Record 0004 already says that the web app sends it;
  that is true once plan 14 is merged.
- **A test client of `ResumeApiFactory` sends the header.** A test that proves the header check removes it from
  its own client, as `RequestHeaderTests.CreateClientWithoutTheHeader` does.
- **A new limit** is a sealed class that derives from `ClientAddressLimitPolicy`, with a public constructor that
  takes `IOptions<RateLimitOptions>`, a `Name` constant, an entry in `RateLimitOptions` and its two checks in the
  validator, and one `AddPolicy` line in `ApiRegistration.ConfigureRateLimiter`.
- **Docs that lag, outside this plan's task:** `src/backend/docs/testing.md` and the document of the integration
  tests do not name the test folder `Protection/`. The folder table of the API document has no row for
  `Account/`. The type rules of `code-architecture.md` still say "no options class exists yet", which was
  already untrue before this plan.

## Threat Flags

None. The surface this plan adds is the surface of its threat model.

## Self-Check: PASSED

- The sixteen files of the plan exist in the worktree.
- The four commits `c25367c`, `3348fe0`, `a52aae1` and `9f775e9` are ancestors of `HEAD`.
- `commits: 4` is measured from the plan's ledger, `4207e9f..9f775e9`.
