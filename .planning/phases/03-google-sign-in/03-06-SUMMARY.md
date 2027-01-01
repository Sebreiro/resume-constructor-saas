---
phase: 03-google-sign-in
plan: 06
subsystem: auth
tags: [openid-connect, google, pkce, jwt, dotnet, integration-adapter, http-client-factory]

# Dependency graph
requires:
  - phase: 03-google-sign-in (plan 01)
    provides: The Google stand-in under /dev/google-stand-in with its discovery document, keys, page and token endpoint
  - phase: 03-google-sign-in (plan 02)
    provides: The identity port IIdentityProvider with its DTOs in Integration.Abstractions
  - phase: 03-google-sign-in (plan 03)
    provides: The settings section Google (Provider, Authority, ClientId, ClientSecret) and App:PublicAddress
provides:
  - The project ResumeConstructor.Core.Integration.Google, the one implementation of IIdentityProvider
  - GoogleRegistration.AddGoogle, registered by the host after AddGoogleStandIn
  - StartAsync, which builds the address of the provider with state, nonce and a PKCE challenge
  - RedeemAsync, which exchanges a code and hands on subject, address and verified flag of a checked ID token
  - ProviderConfigurationCache with IsLoaded, the twelve-hour reload and the bounded reload for an unknown key id
  - The named HTTP client "google-identity", which every test host binds to its in-process server
  - StandInPage.SubmitAsync, the test helper that sends the form of the stand-in's page
affects: [03-07, 03-08, 03-21, google-callback, health-check, secret-log-tests]

actuals:
  tokens: 31848
  tasks: 3
  commits: 6
plan_head_before: f514e635f0c65049d45b57e5177b4f591d72e22e
plan_head_after: 3caba0b62e3fa5b2f579709836483387c600a226

# Tech tracking
tech-stack:
  added:
    - "Microsoft.IdentityModel.Protocols.OpenIdConnect [8.23.0]"
    - "Microsoft.Bcl.Cryptography [10.0.16] (central transitive pin, removes advisory NU1903 of 10.0.2)"
  patterns:
    - "An integration adapter reaches its provider only through one named HttpClient of the factory"
    - "A test host gives that named client the handler of its in-process server, so no test opens a port"
    - "A failure is logged by the type name of its exception only; GoogleLog takes the exception and writes nothing else of it"
    - "A cached remote configuration keeps two times: loaded and last tried, so a failed reload is not repeated per request"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleIdentityProvider.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleTokenCheck.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/ProviderConfigurationCache.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/FactoryDocumentRetriever.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleLog.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/IdentityProviderTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/StandInPage.cs
  modified:
    - src/backend/resume-constructor-core/Directory.Packages.props
    - src/backend/resume-constructor-core/ResumeConstructor.Core.slnx
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Program.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/AGENTS.md
    - src/backend/docs/code-architecture.md

key-decisions:
  - "The cache refuses a configuration whose authorization or token endpoint is not https under an https authority, and one that lacks the issuer, an endpoint or a signing key"
  - "A failed reload of the configuration is tried again after thirty seconds at the earliest; the old configuration is kept meanwhile"
  - "A refused exchange has its own warning 6002 with the status code; every other failed redemption is warning 6001 with the type of the exception"
  - "The verified flag is read with the truth-value reader of the token library: JSON true and the text true in any letter case; anything else is not verified"
  - "The lifetime of an ID token is counted on the TimeProvider of the host with a skew of two minutes; a token with no expiry is refused"
  - "The adapter project has the log event ids 6000 to 6999"

patterns-established:
  - "Named client of an adapter: GoogleRegistration.HttpClientName; a test adds handlers to it with AddHttpClient(name).AddHttpMessageHandler"
  - "A test of the identity port takes IIdentityProvider from host.Services and signs in at the stand-in through StandInPage.SubmitAsync"
  - "The one exemption of the TestServer ban is ResumeApiFactory.InProcessHandler, recorded with SuppressMessage and its reason"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The adapter project is in the solution, references only Integration.Abstractions, and its package is pinned exactly with the transitive pin that removes the advisory"
    requirement: "ACCT-06"
    verification:
      - kind: other
        ref: "dotnet restore ResumeConstructor.Core.slnx --locked-mode"
        status: pass
      - kind: other
        ref: "dotnet list ResumeConstructor.Core.slnx package --vulnerable --include-transitive"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.ArchitectureTests --filter-namespace Projects Documentation"
        status: pass
    human_judgment: false
  - id: D2
    description: "StartAsync answers the address of the authorization endpoint with the code flow, a state value, a nonce and a PKCE challenge of 32 random bytes each, and null when the provider cannot be reached"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "IdentityProviderTests#StartAsync_StandInProvider_ReturnsAnAddressOfTheAuthorizeEndpoint"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#StartAsync_Twice_ReturnsDifferentStateNonceAndVerifier"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#StartAsync_AnyCall_ChallengeIsTheHashOfTheVerifier"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#StartAsync_ProviderNotReachable_ReturnsNull"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#StartAsync_ManyCalls_LoadsTheDocumentOnce"
        status: pass
    human_judgment: false
  - id: D3
    description: "RedeemAsync exchanges a code of the stand-in and hands on the subject, the address and the verified flag of an ID token the library checked; a reused code, another verifier, another redirect address, another nonce and an unknown code fail"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "IdentityProviderTests#RedeemAsync_CodeOfTheStandIn_ReturnsSubjectAddressAndTheVerifiedFlag"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#RedeemAsync_UnverifiedAddress_ReturnsTheFlagAsFalse"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#RedeemAsync_CodeUsedTwice_FailsTheSecondTime"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#RedeemAsync_AnotherVerifier_Fails"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#RedeemAsync_AnotherRedirectAddress_Fails"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#RedeemAsync_AnotherNonce_Fails"
        status: pass
      - kind: integration
        ref: "IdentityProviderTests#RedeemAsync_UnknownCode_Fails"
        status: pass
    human_judgment: false
  - id: D4
    description: "A failed redemption is one outcome and one warning that names the type of the exception or the status code; no entry the host writes during a redemption holds a code, a verifier, a nonce, a state value, the subject, the client secret or a part of a token"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "IdentityProviderTests#RedeemAsync_AnyFailure_LogsNoCodeAndNoToken"
        status: pass
    human_judgment: false
  - id: D5
    description: "Every test host hands the handler of its in-process server to the named client of the adapter, through the one recorded exemption of the TestServer ban"
    verification:
      - kind: integration
        ref: "IdentityProviderTests (13 tests) with StandInProviderTests, StandInTokenTests and HostSettingsTests: 73 passed"
        status: pass
    human_judgment: false
  - id: D6
    description: "Checks of the ID token that no test of this plan exercises: the bounded reload for an unknown key id, an expired token, another issuer, another audience, another algorithm, a forged signature"
    requirement: "ACCT-06"
    verification:
      - kind: other
        ref: "Plan 21 proves these with a key rollover and the refusal tests (threats T-03-18 and T-03-21)"
        status: unknown
    human_judgment: false

# Metrics
duration: 29min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 06: The client of the identity provider Summary

**An OpenID Connect client behind the identity port: it builds the address of Google or its stand-in with state, nonce and PKCE, redeems the code, and hands on subject, address and verified flag of an ID token that Microsoft.IdentityModel validated**

## Performance

- **Duration:** 29 min
- **Started:** 2026-12-31T23:45:49Z
- **Completed:** 2027-01-01T00:15:00Z
- **Tasks:** 3
- **Files modified:** 24 (12 created, 12 changed)

## Accomplishments

- The project `ResumeConstructor.Core.Integration.Google` is in the solution. It references only
  `Integration.Abstractions`, its only public type is `GoogleRegistration`, and the host registers it with
  `AddGoogle()` after `AddGoogleStandIn()`.
- `Microsoft.IdentityModel.Protocols.OpenIdConnect` is pinned at `[8.23.0]`, and `Microsoft.Bcl.Cryptography` at
  `[10.0.16]` as a central transitive pin. The locked restore passes and no project reports a vulnerable package.
- `StartAsync` builds the address from the authorization endpoint of the cached configuration: code flow, client id,
  redirect address, `openid email`, state, nonce, `code_challenge` with `S256`, `prompt=select_account`. State, nonce
  and verifier are 32 bytes each from `RandomNumberGenerator`.
- `RedeemAsync` posts the token request with the named client, and `GoogleTokenCheck` lets the library validate the
  ID token (signature with `RS256` only, issuer, audience, lifetime on the clock of the host) and then the nonce and
  `at_hash`. The identity is the subject, the address and the verified flag.
- The port works end to end against the stand-in in process: an address, a code, an identity.
- Every test host gives the named client `google-identity` the handler of its in-process server. No test opens a
  port or calls Google.

## Task Commits

1. **Task 1: The adapter project, its pinned package, the options and the documents** - `758c2fb` (feat)
2. **Task 2: Discovery, the cache, and the address to go to**
   - `e338c6a` (test, RED)
   - `8972779` (feat, GREEN)
3. **Task 3: Redeem a code: the exchange and the library's check of the ID token**
   - `b140595` (test, RED)
   - `1204224` (test, the scope of one assertion, see Deviations)
   - `3caba0b` (feat, GREEN)

## RED and GREEN evidence

### Task 2

- **RED command:** `cd src/backend/resume-constructor-core && dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --no-build --filter-class "*IdentityProviderTests" --report-xunit-junit --report-xunit-junit-filename red-task2.xml --results-directory <worktree>/.gsd/tdd-evidence/03-06`
- **Started:** 2026-12-31T23:57:14Z. **Exit code:** 2. **Result:** 5 of 5 failed.
- **Failure:** `Shouldly.ShouldAssertException: host.Services.GetService<IIdentityProvider>() should not be null but was`.
- **Classifier:** `RED_EVIDENCE_OK` (reason `target_test_failed`, format junit).
- **Semantic assessment:** all five tests ran and failed on the assertion that the host offers the port. No build,
  load or fixture fault.
- **GREEN:** the same class with `StandInProviderTests`, `StandInTokenTests` and `HostSettingsTests`: 65 passed, 0 failed.

### Task 3

- **RED command:** the same command with `red-task3.xml`.
- **Started:** 2027-01-01T00:05:11Z. **Exit code:** 2. **Result:** 8 of 13 failed; the five `StartAsync` tests passed.
- **Failure:** `Shouldly.ShouldAssertException`: the three redemptions that must succeed read `Succeeded` false, and
  the four refusals and the nonce test found no warning of the adapter (`should have single item but had 0 items`).
- **Classifier:** `RED_EVIDENCE_OK`.
- **Semantic assessment:** all eight tests signed in at the stand-in, read a code, and failed on a planned assertion.
  The refusal tests assert the reason of the failure (the warning with its event id), so the stand-in method that
  always failed did not pass them. No build, load or fixture fault.
- **GREEN:** `IdentityProviderTests`: 13 passed, 0 failed.

## Checks run, with results

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` (after Task 1, after Task 2, at the last commit) | exit 0, no `NU19xx` |
| `dotnet build ResumeConstructor.Core.slnx -c Release` (after each task, at the last commit) | succeeded, 0 warnings, 0 errors |
| `dotnet list ResumeConstructor.Core.slnx package --vulnerable --include-transitive` (Task 1) | exit 0, 15 projects, none vulnerable |
| Architecture tests, namespaces `Projects` and `Documentation` (Task 1, Task 2 RED, Task 3) | 15 of 15 passed |
| `IdentityProviderTests` (Task 3) | 13 of 13 passed |
| `IdentityProviderTests`, `StandInProviderTests`, `StandInTokenTests`, `HostSettingsTests` (at the last commit) | 73 of 73 passed |

The full backend suite, the frontend checks and the end-to-end suite were not run: the run allows only the checks
the plan names.

## Files Created/Modified

Created in `src/backend/resume-constructor-core/`:

- `ResumeConstructor.Core.Integration.Google/ResumeConstructor.Core.Integration.Google.csproj` and `packages.lock.json`
- `ResumeConstructor.Core.Integration.Google/GoogleRegistration.cs` - `AddGoogle`, the name of the HTTP client, the timeout of ten seconds
- `ResumeConstructor.Core.Integration.Google/GoogleOptions.cs` - the section `Google`, the address of the discovery document, the `https` rule
- `ResumeConstructor.Core.Integration.Google/FactoryDocumentRetriever.cs` - reads a document of the provider with the named client
- `ResumeConstructor.Core.Integration.Google/ProviderConfigurationCache.cs` - the kept configuration, its reloads and `IsLoaded`
- `ResumeConstructor.Core.Integration.Google/GoogleIdentityProvider.cs` - `StartAsync` and `RedeemAsync`
- `ResumeConstructor.Core.Integration.Google/GoogleTokenCheck.cs` - what the library checks of an ID token, and the three claims that are read
- `ResumeConstructor.Core.Integration.Google/GoogleLog.cs` - warnings 6000, 6001 and 6002
- `ResumeConstructor.Core.Integration.Google/docs/README.md` - responsibility, allowed dependencies, rules
- `ResumeConstructor.Core.IntegrationTests/Google/IdentityProviderTests.cs` - 13 tests
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/StandInPage.cs` - sends the form of the stand-in's page

Changed:

- `Directory.Packages.props` - the two exact pins
- `ResumeConstructor.Core.slnx` - the new project
- `ResumeConstructor.Core.CompositionRoot/` - the project reference, the lock file, `AddGoogle()` in `Program.cs`, the list item and the registration order in `docs/README.md`
- `ResumeConstructor.Core.IntegrationTests/` - two project references, the lock file, `ResumeApiFactory.cs` (the in-process handler for the named client), `docs/README.md`
- `src/backend/AGENTS.md` and `src/backend/docs/code-architecture.md` - the new project in the table and in the layer graph

Every changed file is in the list of the plan. No file outside the list was changed.

## Decisions Made

- **A usable configuration only.** The cache keeps a configuration only when it names the issuer, both endpoints
  and a signing key, and when both endpoints are allowed under the authority. The adapter posts the client secret
  to the token endpoint itself, not through the document retriever, so the `https` rule of the retriever alone did
  not cover it.
- **Two times in the cache.** The time of the last load and the time of the last try. A reload that fails keeps the
  old configuration and is tried again after thirty seconds at the earliest, so a provider that is down, or a stream
  of tokens with unknown key ids, cannot cause one call per request.
- **Two warnings for a failed redemption.** `6002` for an answer of the token endpoint that is not a success, with
  the status code; `6001` for everything else, with the type of the exception. The exception object is never given
  to the logger: a message of the token library can hold parts of a token.
- **The verified flag.** Read with `TryGetPayloadValue` as a truth value. A probe of the library at version 8.23.0
  showed: JSON `true` and the text `true` in any letter case are true; `false`, `null`, a number, other text, a
  list, an object and a missing claim are not verified; nothing throws.
- **Safest defaults taken where the context left a choice:** a skew of two minutes, a reload after twelve hours,
  a timeout of ten seconds, a subject of at most 255 characters.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The endpoints of the configuration are checked, not only the documents**
- **Found during:** Task 2
- **Issue:** Threat T-03-22 names the retriever, which refuses a plain address. The token endpoint, where the
  client secret goes, is not read through the retriever.
- **Fix:** `ProviderConfigurationCache` refuses a configuration with a plain authorization or token endpoint under
  an `https` authority, and an incomplete one.
- **Files modified:** `ProviderConfigurationCache.cs`, `GoogleOptions.cs`
- **Commit:** `8972779`

**2. [Rule 2 - Missing critical] A failed reload is bounded**
- **Found during:** Task 2
- **Issue:** Without a bound, every request would call a provider that is down.
- **Fix:** the second time stamp and the thirty seconds described above.
- **Files modified:** `ProviderConfigurationCache.cs`
- **Commit:** `8972779`

**3. [Scope of a test] The log test reads the entries of the redemptions, not of the arranged sign-in**
- **Found during:** Task 3, at the first run after the implementation
- **Issue:** As first written (commit `b140595`), `RedeemAsync_AnyFailure_LogsNoCodeAndNoToken` read every entry of
  the host, also the ones of the two sign-ins at the page of the stand-in that the test arranges. It failed on four
  entries of the category `Microsoft.AspNetCore.Http.Result.RedirectResult` (event 1): the page of the stand-in
  answers with `TypedResults.Redirect`, and the framework logs the destination of that result at the level
  Information. The destination holds the code and the state value. The adapter wrote nothing secret.
- **What was done:** the fix of that line is in `StandInAuthorizeEndpoint.cs`, a file of plan 01 outside the list of
  this plan, so it was not made. The test now reads the entries the whole host writes from the first redemption on,
  at every level, which is what the plan asks of it (commit `1204224`). This narrows an assertion that was wider
  than the plan; it is stated here so that nobody reads it as a passed check of the stand-in.
- **Open:** the stand-in writes a code and a state value into the log of a local run. See "Next Phase Readiness".

### Other differences

- `GoogleOptions.cs` and `GoogleRegistration.cs` are in the plan under Task 1; both changed again in Task 2, and
  `GoogleRegistration.cs` in Task 3 (the registration of `GoogleTokenCheck`).
- The document of the project was written in Task 1 in its full form and corrected in Task 3 (the verified flag,
  the second validation after a reload).
- In Task 2 the test of a provider that cannot be reached got one more assertion in the GREEN commit: the request
  log shows the call for the discovery document with status 404, which proves the call stayed in process.
- The document of the host now names `AddGoogleStandIn` and `MapGoogleStandIn` in the registration order, which it
  lacked since plan 01, and the backend index says "the mail port and the identity port".
- `.planning/WINDOWS.md` was not written: it is not in the list of this plan and other worktrees run at the same time.

## TDD Gate Compliance

Both TDD tasks have a `test` commit with classified RED evidence before their `feat` commit. Two points differ from
the plain sequence and are stated for the verifier:

- Task 2: the GREEN commit `8972779` also changed the test file (one added assertion, none removed).
- Task 3: a second `test` commit, `1204224`, sits between RED and GREEN and narrows one assertion, as deviation 3
  explains. No test was skipped or removed.

## Issues Encountered

- `OpenIdConnectParameterNames` of version 8.23.0 has no names for the PKCE parameters; the adapter has its own
  constants `code_challenge`, `code_challenge_method` and `code_verifier`.
- `JwtRegisteredClaimNames` exists in two namespaces of the library; the adapter names the three claims itself.
- A restore with `--force-evaluate` rewrites every lock file with other line ends. The ones whose content did not
  change were restored one by one before the commit.

## For the owner

- Nothing of this plan waits for a person. A sign-in at the real Google needs a client id and a client secret of a
  Google Cloud project, which only the owner can make. The adapter is built and tested against the stand-in, and the
  same code talks to Google when the settings name it.

## Next Phase Readiness

Ready: the port answers an address and redeems a code. Notes for later plans:

- **The stand-in logs a code and a state value (open).** `StandInAuthorizeEndpoint` answers with
  `TypedResults.Redirect`, which logs its destination at Information in the category
  `Microsoft.AspNetCore.Http.Result.RedirectResult`. It happens only in Development with the stand-in, and a code of
  the stand-in is good once and for a short time. A plan that owns the stand-in, or the secret-log tests of this
  phase, should answer the redirect without that log line, or lower that category in the host settings. The callback
  of the product must not redirect with a result that carries the code either.
- **Plan 07 and 08 (the callback, the host):** the query of the callback request holds the code and the state value.
  The request log of the host writes the path without the query today; keep it so.
- **Plan 08 (health check, validator):** `ProviderConfigurationCache.IsLoaded` answers without a call. `GoogleOptions`
  has no validator yet, and the table "Which class reads a section" of the host document has no row for it.
- **Plan 21 (refusals, key rollover):** `ProviderConfigurationCache.GetAfterUnknownKeyAsync` is the bounded reload.
  Within thirty seconds of a load or a try, no call is made. No test of this plan exercises it, nor an expired
  token, another issuer, audience or algorithm (deliverable D6).
- **Tests:** take the port with `host.Services.GetService<IIdentityProvider>()`; sign in with
  `StandInPage.SubmitAsync` and a client that follows no redirect. `WholeLog`, `ProviderCalls` and `SignIn` are
  private types of `IdentityProviderTests`; move them to `Infrastructure/` when a second class needs them.
- **Logs:** the framework's own categories `System.Net.Http.HttpClient.google-identity.*` write the address of each
  call at Information (no query, no body). They are outside the namespace of the adapter.
- **Docs that lag, outside the list of this plan:** `src/backend/docs/testing.md` does not name the exemption of the
  TestServer ban or `StandInPage`.

## Known Stubs

None. The placeholder body of `RedeemAsync` that Task 2 left, which always answered a failed outcome, is replaced.

## Self-Check: PASSED

- The summary, the twelve created files of the plan and the changed files exist in the worktree.
- The commits `758c2fb`, `e338c6a`, `8972779`, `b140595`, `1204224` and `3caba0b` are ancestors of the branch head.
- The working tree is clean, and every commit of the plan ends with its trailer.
