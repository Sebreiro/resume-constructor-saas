---
phase: 03-google-sign-in
plan: 21
subsystem: auth
tags: [openid-connect, google, stand-in, jwt, key-rollover, test-harness, dotnet, secret-logs]

# Dependency graph
requires:
  - phase: 03-google-sign-in (plan 01)
    provides: The Google stand-in under /dev/google-stand-in with its state, its signer, its page and its token endpoint
  - phase: 03-google-sign-in (plan 06)
    provides: The client of the identity provider with ProviderConfigurationCache and GoogleTokenCheck, the named client bound to the in-process server, StandInPage.SubmitAsync
provides:
  - StandInSwitches, the nine misbehaviours a test can ask of the stand-in, reached through StandInState.Switches
  - StandInState.RollKey(), a second key that is never published, and the counters ConfigurationsServed and KeySetsServed
  - The discovery route and the keys route that answer 503 while DiscoveryUnavailable is on
  - An authorize route whose redirect leaves no code and no state value in the log
  - ClientRefusalTests, one proof per refusal of the client, and KeyRolloverTests, the proofs of the key cache on a test clock
  - The section of the testing document that describes the harness of the identity provider
affects: [03-08, 03-11, 03-20, 03-23, google-callback, secret-log-tests, health-check]

actuals:
  tokens: 27702
  tasks: 2
  commits: 5
plan_head_before: 3d79468457080bbe26643f1f4a0c91739cdbad0f
plan_head_after: 0fe184449d7ba54727365b307fb82c075a49a81a

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A test double that lives in the host misbehaves through members of its singleton state, which a test takes from the services of its host; no request reaches them"
    - "A test that needs the double to misbehave before the host starts adds a state instance of its own to the test services"
    - "A route that redirects to an address with a secret in its query writes the redirect on the response and returns the empty result; the redirect result of the framework logs its destination"
    - "A key change keeps every key the state made and signs with the key the header names, so a token and its header never disagree"
    - "Counters of served documents are compared as differences, so a load the host makes at its start does not change a test"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInSwitches.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/ClientRefusalTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/KeyRolloverTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInState.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInTokenSigner.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInTokenEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInDiscoveryEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInAuthorizeEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/docs/testing.md

key-decisions:
  - "The client of the identity provider needed no change: GoogleTokenCheck and ProviderConfigurationCache refuse every misbehaviour and follow every cache rule as plan 06 built them"
  - "The authorize route of the stand-in writes its redirect on the response and returns the empty result, because the redirect result of the framework logs the destination with the code and the state value at Information"
  - "A test of a secret-free log raises the default level and the routing category to Trace and leaves Microsoft.AspNetCore.Hosting.Diagnostics at Warning, where the settings file of the host holds it: that category writes the whole query of every request"
  - "A switch of the stand-in is a member of its state and is read per token or per request; no route reads a switch from a query, a form or a header"
  - "A 503 answer of the discovery route or the keys route is not counted as a served document"
  - "The helpers of a sign-in and of a whole log are private copies in the two new test classes, because Infrastructure is outside the file list of this plan"

patterns-established:
  - "Harness of an HTTP provider: the in-process stand-in, driven through StandInPage, StandInState and the test clock; no recorded responses and no Fixtures folder"
  - "Provider unavailable from the start: new StandInState with the switch on, added to the test services of the factory"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The client refuses an ID token with another nonce, for another audience, of another issuer, past its lifetime, signed by a key the provider does not publish, without a subject or without an address; each refusal is the one failed outcome with no identity"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_TokenWithAnotherNonce_Fails"
        status: pass
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_TokenForAnotherAudience_Fails"
        status: pass
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_TokenOfAnotherIssuer_Fails"
        status: pass
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_ExpiredToken_Fails"
        status: pass
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_TokenSignedByAnUnpublishedKey_Fails"
        status: pass
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_TokenWithoutASubject_Fails"
        status: pass
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_TokenWithoutAnAddress_Fails"
        status: pass
    human_judgment: false
  - id: D2
    description: "The client reads the verified flag when the provider sends it as the JSON strings true and false"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_VerifiedFlagAsTheStringTrue_ReturnsVerified"
        status: pass
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_VerifiedFlagAsTheStringFalse_ReturnsNotVerified"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every refusal writes one warning of the adapter that names the type of the exception, and the whole log of the host at Trace holds no code, verifier, nonce, state value, subject, address, client secret, access token or part of the ID token"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ClientRefusalTests#RedeemAsync_EveryRefusal_LogsOneWarningWithoutAPartOfTheToken (7 cases)"
        status: pass
    human_judgment: false
  - id: D4
    description: "No request can set a switch of the stand-in: the name of every switch, in three spellings, as a query value of the page, as a query value of every call of the adapter and as a form field of the token request changes nothing"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ClientRefusalTests#GetAuthorize_SwitchNameInTheQuery_ChangesNothing (9 cases)"
        status: pass
      - kind: integration
        ref: "ClientRefusalTests#Redeem_AfterASwitchIsSetBack_SucceedsAgain"
        status: pass
      - kind: other
        ref: "grep: no route handler of the stand-in reads a switch from a request; the switches are read from StandInState only"
        status: pass
    human_judgment: false
  - id: D5
    description: "A sign-in at the page of the stand-in, with continue and with cancel, leaves neither the code nor a state value nor a nonce in the whole log of the host at Trace"
    verification:
      - kind: integration
        ref: "ClientRefusalTests#GetAuthorize_SignInAtThePage_LogsNeitherTheCodeNorTheStateValue"
        status: pass
    human_judgment: false
  - id: D6
    description: "After the provider changed its signing key the client accepts tokens of the new key once the last load is older than thirty seconds, with one more load of the keys per change"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "KeyRolloverTests#RedeemAsync_AfterAKeyRolloverAndThirtySeconds_AcceptsTheNewKey"
        status: pass
    human_judgment: false
  - id: D7
    description: "An unknown key id inside thirty seconds of the last load is refused without a call to the provider, and a stream of unknown key ids makes one load"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "KeyRolloverTests#RedeemAsync_UnknownKeyInsideThirtySeconds_FailsWithoutACall"
        status: pass
      - kind: integration
        ref: "KeyRolloverTests#RedeemAsync_ManyUnknownKeysInsideThirtySeconds_CallTheProviderAtMostOnce"
        status: pass
    human_judgment: false
  - id: D8
    description: "After twelve hours the client loads the configuration again, a failed reload keeps the old one with one warning, and a provider that is unavailable from the start gives no address until it answers"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "KeyRolloverTests#RedeemAsync_AfterTwelveHours_LoadsTheConfigurationAgain"
        status: pass
      - kind: integration
        ref: "KeyRolloverTests#RedeemAsync_ReloadFails_KeepsTheOldConfiguration"
        status: pass
      - kind: integration
        ref: "KeyRolloverTests#StartAsync_DiscoveryUnavailableFromTheStart_ReturnsNullAndRecoversLater"
        status: pass
    human_judgment: false
  - id: D9
    description: "The testing document describes the harness of the identity provider, links decision record 0007, and the documents of the stand-in and of the integration tests describe the switches, the key change, the counters and the two test classes"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.ArchitectureTests --filter-namespace Documentation Projects: 15 passed"
        status: pass
    human_judgment: false
  - id: D10
    description: "The tests of plans 01 and 06 pass unchanged, and the stand-in project has no package reference"
    verification:
      - kind: integration
        ref: "StandInProviderTests, StandInTokenTests (46 passed) and IdentityProviderTests (13 passed)"
        status: pass
      - kind: other
        ref: "grep -c PackageReference ResumeConstructor.Core.Integration.GoogleStandIn.csproj = 0"
        status: pass
    human_judgment: false

# Metrics
duration: 24min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 21: The refusals of the identity client and its key cache Summary

**The Google stand-in misbehaves when a test asks it to (nine switches, a key change, counters, a 503 answer), and 33 new test cases prove that the client refuses every forged token, follows a key change within its cache rules and writes no secret to a log; the client itself needed no change.**

## Performance

- **Duration:** 24 min
- **Started:** 2027-01-01T00:23:54Z
- **Completed:** 2027-01-01T00:47:47Z
- **Tasks:** 2
- **Files modified:** 11 (3 created, 8 changed)

## Accomplishments

- `StandInSwitches` holds nine misbehaviours, every one off at first: `WrongNonce`, `WrongAudience`,
  `WrongIssuer`, `Expired`, `SignWithUnpublishedKey`, `VerifiedAsString`, `OmitSubject`, `OmitEmail` and
  `DiscoveryUnavailable`. The token endpoint reads them from the state for each token, and the two document
  routes read `DiscoveryUnavailable` for each request. No route reads one from a request.
- `StandInState` keeps every key it made. `RollKey()` makes a new published key with a new id, a second key that
  the keys route never serves is made only when a token is signed by it, and `Sign(data, keyId)` signs with the
  key the header names. The state counts the discovery documents and the keys documents it served.
- `ClientRefusalTests` (27 cases) prove one refusal per check of the client, the verified flag as a JSON string,
  the one warning of a refusal in a log without a secret, that no request sets a switch, and that the page's
  redirect reaches no log.
- `KeyRolloverTests` (6 tests) prove the cache on a test clock, without a wait: a key change followed after
  thirty seconds (twice on one host), an unknown key id refused without a call, a stream of unknown key ids that
  makes one load, the reload after twelve hours, a failed reload that keeps the old configuration, and a
  provider that is unavailable from the start of the host.
- The run's addition: the authorize route of the stand-in no longer returns the redirect result of the
  framework. That result wrote the destination, with the code and the state value, to the log at Information
  (category `Microsoft.AspNetCore.Http.Result.RedirectResult`, event 1). The route now writes the status 302 and
  the `Location` header on the response and returns the empty result.
- The testing document describes the harness that exists: the in-process stand-in on the handler of the host's
  own server, the page helper, the switches, the key change, the counters and the test clock. The text about
  recorded responses in `Fixtures/<provider>/` is gone.

## Task Commits

1. **Task 1: The misbehaviour switches, and every refusal of the client**
   - `06d4f29` test: failing tests for the refusals of the identity client (RED)
   - `28247af` feat: the stand-in misbehaves on request, and its redirect reaches no log (GREEN)
2. **Task 2: The key cache on the test clock, and the harness in the testing document**
   - `3e45b07` test: failing tests for the key cache of the identity client (RED)
   - `53f6462` feat: the stand-in changes its key, counts its documents and can be unavailable (GREEN)
   - `0fe1844` docs: describe the stand-in as the harness of the identity provider

## RED and GREEN evidence

The reports and records are in `.gsd/tdd-evidence/03-21/` (ignored by git).

### Task 1

- RED run, 2027-01-01T00:33:32Z, `--filter-class "*ClientRefusalTests"`: exit 2, 27 cases, 18 failed and 9 passed.
  The 18 failed on their planned assertions: the outcome of a redemption `should be False but was True`, the
  verified flag was the JSON boolean and not the string, and the log test of the page found the code and both
  state values in the entry of the redirect result and nowhere else. The 9 that passed are the cases of
  `GetAuthorize_SwitchNameInTheQuery_ChangesNothing`: a prohibition holds before the switches do anything.
- Record `red-task1.json`, target `ClientRefusalTests.RedeemAsync_TokenForAnotherAudience_Fails`:
  `RED_EVIDENCE_OK`, reason `target_test_failed`.
- GREEN run: `ClientRefusalTests`, `IdentityProviderTests`, `StandInTokenTests` and `StandInProviderTests`, 86 of
  86 passed.

### Task 2

- RED run, 2027-01-01T00:42:09Z, `--filter-class "*KeyRolloverTests"`: exit 2, 6 tests, 5 failed and 1 passed.
  The 5 failed on their planned assertions: a counter difference `should be 1 but was 0`, the address of a
  provider that should be unavailable `should be null`, and the missing warning of a failed reload.
  `RedeemAsync_UnknownKeyInsideThirtySeconds_FailsWithoutACall` passed already: the cache refuses an unknown key
  id inside thirty seconds since plan 06, and the test needed only the key change of the state.
- Record `red-task2.json`, target
  `KeyRolloverTests.StartAsync_DiscoveryUnavailableFromTheStart_ReturnsNullAndRecoversLater`: `RED_EVIDENCE_OK`,
  reason `target_test_failed`.
- GREEN run: all five test classes, 92 of 92 passed. `KeyRolloverTests` alone passed five runs in a row, 6 of 6
  each.

## Checks run, with results

| Check | Result |
|-------|--------|
| Worktree branch and base (`worktree-agent-a476c17ef284eb861`, `3d79468`) | as expected |
| `dotnet build ResumeConstructor.Core.slnx -c Release` before any change | 0 errors |
| The same build after each step, last after the documents | 0 warnings, 0 errors |
| Task 1 verify: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ClientRefusalTests" "*IdentityProviderTests" "*StandInTokenTests" "*StandInProviderTests"` | exit 0, 86 passed, 0 failed |
| Task 2 verify, first half: `... --filter-class "*KeyRolloverTests" "*ClientRefusalTests" "*IdentityProviderTests"` | exit 0, 46 passed, 0 failed |
| Task 2 verify, second half: `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Projects` | exit 0, 15 passed, 0 failed |
| `StandInTokenTests` and `StandInProviderTests` after Task 2 | exit 0, 46 passed, 0 failed |
| `KeyRolloverTests`, five runs in a row | 6 of 6 each run |
| No route handler of the stand-in reads a switch from a request (grep of the endpoint files) | holds: the only reads are `state.Switches` |
| `PackageReference` in the project file of the stand-in | 0 |

Not run, as the rules of this run say: the whole backend test suite, `pnpm check`, `pnpm check:full` and the e2e
suite.

## Files Created/Modified

- `ResumeConstructor.Core.Integration.GoogleStandIn/StandInSwitches.cs` (new): the nine switches.
- `.../StandInState.cs`: the switches, the keys by id, `UnpublishedKeyId`, `RollKey()`, `ReadPublishedKey`,
  the counters and `Sign(data, keyId)`. The properties `Modulus` and `Exponent` are gone: the keys route reads
  the three values of one key in one call.
- `.../StandInTokenSigner.cs`: `CreateIdToken` takes the switches and changes the claims, the times and the key.
- `.../StandInTokenEndpoint.cs`: hands the switches of the state to the signer.
- `.../StandInDiscoveryEndpoints.cs`: counts what it serves; 503 with `temporarily_unavailable` while the switch
  is on.
- `.../StandInAuthorizeEndpoint.cs`: the redirect written on the response (the run's addition).
- `.../GoogleStandIn/docs/README.md`: the switches, the 503 answer, the key change, the counters, the tests and
  the rule of the quiet redirect.
- `ResumeConstructor.Core.IntegrationTests/Google/ClientRefusalTests.cs` (new), `.../KeyRolloverTests.cs` (new).
- `ResumeConstructor.Core.IntegrationTests/docs/README.md`: the `Google/` row, the dependency note and one rule.
- `src/backend/docs/testing.md`: the section "Answers of external providers".

`GoogleTokenCheck.cs` and `ProviderConfigurationCache.cs` are in the list of the plan and were not changed: no
test showed a gap.

## Decisions Made

- **No change of the client.** Every refusal came from the check plan 06 built, with these exception types in
  the one warning: another nonce `OpenIdConnectProtocolInvalidNonceException`; another audience
  `SecurityTokenInvalidAudienceException`; another issuer `SecurityTokenInvalidIssuerException`; a lifetime that
  is over `SecurityTokenInvalidLifetimeException`; an unpublished key
  `SecurityTokenSignatureKeyNotFoundException`; no subject and no address `OpenIdConnectProtocolException`.
- **The quiet redirect.** `TypedResults.Redirect` is replaced by `HttpResponse.Redirect` and
  `TypedResults.Empty`. The document of the stand-in states it as a rule for every later route that redirects.
- **The request line of the framework stays at Warning in a secret-log test.** A probe with
  `Microsoft.AspNetCore.Hosting.Diagnostics` at Trace failed 8 of 8 probed cases: its events 1 and 2 write the
  whole query of every request at Information, so the state value, the nonce, the subject and the address of
  the request to the page appear. Nothing in the stand-in can prevent that. The settings file of the host pins
  the category to Warning, and the tests keep it there and say so in their comments. The probe was removed.
- **A 503 is not a served document.** The counters count answers with a document only, so a test reads "the
  client got a document" from them.
- **An expired token ended an hour ago.** The switch `Expired` moves the issue time back so that `exp` is an
  hour before now, well outside the two minutes of skew of the client.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The skeleton of Task 2 could not be empty**
- **Found during:** Task 2, RED
- **Issue:** The plan's RED step needs members that compile and do nothing yet. An empty `RollKey()` and two
  counters that nothing writes are build errors here (`CA1822`, `CS0649`).
- **Fix:** The RED commit `3e45b07` holds a working `RollKey()` and the two counting methods in `StandInState`.
  The routes still counted nothing and read no switch, so 5 of 6 tests failed on their planned assertions.
- **Files modified:** `StandInState.cs`
- **Commit:** `3e45b07`

### Other differences

- **The run's addition to the file list.** `StandInAuthorizeEndpoint.cs` is not in the list of the plan. The
  dispatch of this run added it, with the test
  `GetAuthorize_SignInAtThePage_LogsNeitherTheCodeNorTheStateValue`.
- **Two refusals more than the plan names.** `OmitSubject` and `OmitEmail` each have a refusal test and a case
  of the log theory, beside the five the plan lists.
- **The helpers are copies.** `ClientRefusalTests` has its own harness, sign-in record and whole-log provider,
  and `KeyRolloverTests` has a small harness of its own, because `WholeLog`, `SignIn` and `ProviderCalls` are
  private to `IdentityProviderTests` and `Infrastructure/` is outside the list of this plan.
- `.planning/WINDOWS.md` was not written: it is not in the list of this plan and other worktrees run at the
  same time. There is nothing to record in it.

## TDD Gate Compliance

Both tasks have a `test` commit with classified RED evidence before their `feat` commit. Two points differ from
the plain sequence and are stated for the verifier:

- Task 1: the GREEN commit `28247af` also changed the test file, in two doc comments only (they now say that the
  request line of the framework stays at Warning). No assertion changed.
- Task 2: the RED commit `3e45b07` holds more than a do-nothing skeleton, as deviation 1 explains.

## Issues Encountered

- The console output of a host that logs at Trace is very large. The results were read from the JUnit reports,
  not from the console.

## For the owner

Nothing to do.

## Next Phase Readiness

Notes for later plans:

- **Plan 08 (warm-up and health check).** `KeyRolloverTests` compare the counters as differences, and the test
  of a provider that is unavailable from the start sets the switch on a state it adds to the test services
  before the host starts. Its last assertions expect exactly one discovery document and one keys document after
  the switch is off: a warm-up that fails while the switch is on is not counted, but a warm-up that tries again
  by itself on a timer would change that count.
- **Plans 11 and 23 (the callback route and the secret-log tests).** The request line of the framework,
  `Microsoft.AspNetCore.Hosting.Diagnostics`, writes the whole query of every request at Information. The
  settings file holds it at Warning. If a test or a deployment raises it, the query of
  `GET /api/account/google/callback`, with the code and the state value, is written the same way. This was seen
  for the page of the stand-in; it was not tested for the callback route, which this plan does not touch. A
  route of the product that redirects with a secret in the destination should also not return
  `TypedResults.Redirect`.
- **Plans 20 and 23 (shared test helpers).** Three test classes now hold copies of the sign-in helper and of
  the whole-log provider (`IdentityProviderTests`, `ClientRefusalTests`, `KeyRolloverTests`). A plan that may
  change `Infrastructure/` can move them there.
- **Any test that turns a switch on** sets it back or uses a host of its own: the state is one for the whole
  host.

## Known Stubs

None.

## Self-Check: PASSED

The three created files and this summary exist. The five commits `06d4f29`, `28247af`, `3e45b07`, `53f6462` and
`0fe1844` are ancestors of the head. The eleven files of the diff from `3d79468` are the ones listed above. No
changed file holds a stub marker.
