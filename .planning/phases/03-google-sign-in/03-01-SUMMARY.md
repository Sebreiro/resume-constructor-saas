---
phase: 03-google-sign-in
plan: 01
subsystem: auth
tags: [openid-connect, oauth, pkce, rs256, jwt, aspnetcore, minimal-api, integration-tests]

# Dependency graph
requires:
  - phase: 02-accounts-email
    provides: The host with its pipeline, the test host `ResumeApiFactory`, the test clock, the shape of an integration project (the mail catcher)
provides:
  - The project `ResumeConstructor.Core.Integration.GoogleStandIn`, a small OpenID Connect provider inside the host
  - The routes `/dev/google-stand-in/.well-known/openid-configuration`, `/keys`, `/authorize` and `/token`, on a Development host whose `Google:Provider` is `StandIn` and on no other host
  - `GoogleStandInRegistration.AddGoogleStandIn` and `MapGoogleStandIn`, with the public constants `ProviderName` (`StandIn`) and `BasePath` (`/dev/google-stand-in`)
  - The page a developer signs in on, with the form fields `email`, `verified`, `sub` and `action` (`continue`, `cancel`)
  - The tests `StandInProviderTests` and `StandInTokenTests` in `IntegrationTests/Google/`
affects: [03-04, 03-06, 03-08, 03-21, google-sign-in, e2e]

# Actuals: chars/4 over the whole text of the 21 files changed, lock files included
actuals:
  tokens: 46570
  tasks: 3
  commits: 4
plan_head_before: ad21086d09b2b15c3d9f48e020edeb3aa6163dcd
plan_head_after: 576a5c31118a8af5276bc179e21fe5ba9bcaa048

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "An integration project answers JSON as text built from JsonObject, so it does not depend on the JSON contract of the host"
    - "A project that maps routes only on some hosts reads the configuration and the environment of the WebApplication, not a service"
    - "A provider state object removes a code first and checks it afterwards, so a refused request spends its code"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/GoogleStandInRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/GoogleStandInOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/GoogleStandInOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInState.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInTokenSigner.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInDiscoveryEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInAuthorizeEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/StandInTokenEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/StandInProviderTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/StandInTokenTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.slnx
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Program.cs
    - src/backend/AGENTS.md
    - src/backend/docs/code-architecture.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md

key-decisions:
  - "The stand-in redirects only to the redirect address it builds from App:PublicAddress, never to a value of a request"
  - "The token endpoint removes a code before it checks the client, so a wrong secret spends the code too"
  - "The token endpoint also refuses a grant type other than authorization_code with 400 unsupported_grant_type, which the plan does not list"
  - "The default subject is the first 21 lower-case hexadecimal characters of the SHA-256 of the address in upper case"
  - "The ID token holds no azp claim and holds nonce only when the request had one"
  - "The tests reach the stand-in over HTTP only, with literal routes and their own client id and secret: the test project does not reference the stand-in project"

patterns-established:
  - "Stand-in settings in a test: Google:Provider=StandIn, Google:Authority=http://localhost/dev/google-stand-in, Google:ClientId and Google:ClientSecret through UseSetting on a derived host; clients with AllowAutoRedirect = false"
  - "A test of a lifetime moves a TestClock given to the host as its TimeProvider; no test waits"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "A Development host with the provider StandIn serves a discovery document, the keys, a page and a token endpoint; one visit of the page ends in an RS256 ID token whose signature verifies against the served key and which holds the planned claims"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/StandInProviderTests.cs#PostToken_CodeFromThePage_AnswersASignedIdTokenWithTheClaims"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/StandInProviderTests.cs#GetDiscovery_HostWithTheStandIn_NamesWhatTheProviderSupports"
        status: pass
    human_judgment: false
  - id: D2
    description: "The page is a plain form with no script; it refuses a request with 400 and never redirects for an unknown client, another redirect address, a response type other than code or a missing S256 challenge; cancel answers access_denied with the state; continue without an address gives no code"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*StandInProviderTests\""
        status: pass
    human_judgment: false
  - id: D3
    description: "The token endpoint answers a code once, within 60 seconds on the clock of the host, for the client, the redirect address and the PKCE verifier of the request that got it, and stamps iat and exp from that clock"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*StandInTokenTests\""
        status: pass
    human_judgment: false
  - id: D4
    description: "The stand-in is not reachable on a Development host whose provider is Google or on a Production host, and no route of it is in the published OpenAPI document"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/StandInProviderTests.cs#GetDiscovery_DevelopmentWithProviderGoogle_Returns404"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/StandInProviderTests.cs#GetDiscovery_ProductionWithStandInNamed_Returns404"
        status: pass
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*ApiContractTests\""
        status: pass
    human_judgment: false
  - id: D5
    description: "The project is in the solution, in the backend index, in the layer graph and in the folder table of the integration tests, and its own document states its rules as built"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Projects (14 of 15 pass)"
        status: pass
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests/Projects/ProjectDocumentationTests.cs#ProjectReferences_InTheSolution_AreAllowedByTheProjectDocs"
        status: fail
    human_judgment: false

# Metrics
duration: 25min
completed: 2026-12-31
status: complete
---

# Phase 3 Plan 01: The Google stand-in Summary

**A small OpenID Connect provider inside the Development host: a plain page, one-use codes with PKCE S256, and
RS256 ID tokens signed by hand with a key made in memory.**

One check of this plan is red and is not fixed here, because its fix is one line in a file this plan does not
list. See [Open check](#open-check-one-line-in-the-host-document) first.

## Performance

- **Duration:** 25 min
- **Started:** 2026-12-31T23:11:46Z
- **Completed:** 2026-12-31T23:37:00Z
- **Tasks:** 3 of 3
- **Files changed:** 21 (13 created, 8 modified), all in the plan's list

## Accomplishments

- The project `ResumeConstructor.Core.Integration.GoogleStandIn` exists with the shape of the mail catcher: one
  public type, `GoogleStandInRegistration`, a reference to `Integration.Abstractions` only, and no package.
- A Development host whose `Google:Provider` is `StandIn` serves the discovery document, the key set, the page
  and the token endpoint under `/dev/google-stand-in/`. A standard client can use them: response type `code`,
  `S256`, `client_secret_post`, `RS256`.
- The provider behaves like Google where a client can tell: a code is answered once, is good for 60 seconds, and
  is bound to the redirect address and the PKCE verifier; cancel answers `access_denied` with the state.
- The page redirects only to the registered redirect address, which the stand-in builds from its own settings.
  A request it does not accept is answered 400 as plain text and is never redirected.
- No other host has the routes, and no route is in the published OpenAPI document.
- A host that uses the stand-in and lacks one of its settings does not start, and the error names the setting.

## Task Commits

1. **Task 1: The project and one path end to end** - `c7469ab` (feat)
2. **Task 2: The page, the refusals and where the stand-in is not reachable** - `8991d6c` (test, RED), then
   `f97d6ec` (feat, GREEN)
3. **Task 3: The documents** - `576a5c3` (docs)

## Checks run

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | Exit 0 |
| `dotnet build ResumeConstructor.Core.slnx -c Release` | Build succeeded, 0 warnings, 0 errors (run again after Task 2) |
| Task 1: `--filter-class "*StandInProviderTests"` | 1 of 1 passed, and again after the commit |
| Task 2 RED: `--filter-class "*StandInProviderTests" "*StandInTokenTests"` | 46 cases, 25 failed, 21 passed; the evidence check answered `RED_EVIDENCE_OK` |
| Task 2: `--filter-class "*StandInProviderTests" "*StandInTokenTests" "*ApiContractTests"` | 59 of 59 passed |
| Task 3: architecture tests, namespaces `Projects` and `Documentation` | 14 of 15 passed, 1 failed (below) |
| Task 3: `--filter-class "*FreshHostLogTests" "*HealthEndpointTests"` | 15 of 15 passed |

The whole backend suite, the frontend checks and the end-to-end suite were not run: the plan names only the
checks above.

## Open check: one line in the host document

`ProjectDocumentationTests.ProjectReferences_InTheSolution_AreAllowedByTheProjectDocs` fails with

```
["ResumeConstructor.Core.CompositionRoot -> ResumeConstructor.Core.Integration.GoogleStandIn"]
```

The test reads the list under "Allowed dependencies" in
`src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md`. This plan adds the
project reference to CompositionRoot, but that document is not in the plan's file list, and no plan of the phase
is declared to add the line. Plan 04 of the same wave edits the settings table of the same file, so a change here
could also collide with it. The rule of the run is to make no fix outside the plan's list and to say so.

The fix, to make once after the wave is merged:

- Add `- \`ResumeConstructor.Core.Integration.GoogleStandIn\`` to the list under "Allowed dependencies" of
  `ResumeConstructor.Core.CompositionRoot/docs/README.md`.
- If that document lists the registrations of `Program.cs` in order, name `AddGoogleStandIn` (after
  `AddMailCatcher`) and `MapGoogleStandIn` (after `UseApi`) there too.

Until then the architecture tests of the backend are red on this one test. Nothing was weakened to hide it.

## Files Created/Modified

Under `src/backend/resume-constructor-core/` unless a full path is given.

- `ResumeConstructor.Core.Integration.GoogleStandIn/GoogleStandInRegistration.cs` - the one public type: the
  services, the routes, `ProviderName` and `BasePath`
- `.../GoogleStandInOptions.cs`, `GoogleStandInOptionsValidator.cs` - the settings of the sections `Google` and
  `App`, checked at the start only on a host that uses the stand-in
- `.../StandInState.cs` - the signing key, its id and the codes, one per host
- `.../StandInTokenSigner.cs` - the ID token, signed as `RS256` by hand
- `.../StandInDiscoveryEndpoints.cs` - the discovery document and the key set
- `.../StandInAuthorizeEndpoint.cs` - the page, its refusals, continue and cancel
- `.../StandInTokenEndpoint.cs` - the token endpoint and its refusals
- `.../docs/README.md` - Responsibility, Allowed dependencies, Rules
- `.../ResumeConstructor.Core.Integration.GoogleStandIn.csproj`, `packages.lock.json` - the project
- `ResumeConstructor.Core.IntegrationTests/Google/StandInProviderTests.cs` - 14 tests, 24 cases: the path end to
  end, the discovery document, the page, the refusals of the page, the reach, the start check
- `ResumeConstructor.Core.IntegrationTests/Google/StandInTokenTests.cs` - 11 tests, 22 cases: the token endpoint
- `ResumeConstructor.Core.slnx`, `ResumeConstructor.Core.CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj`,
  `ResumeConstructor.Core.CompositionRoot/Program.cs` - the project in the solution and in the host
- `ResumeConstructor.Core.CompositionRoot/packages.lock.json`, `ResumeConstructor.Core.IntegrationTests/packages.lock.json` -
  the project entries, written by the restore
- `src/backend/AGENTS.md`, `src/backend/docs/code-architecture.md`,
  `ResumeConstructor.Core.IntegrationTests/docs/README.md` - the project table, the layer graph, the test folders

## Decisions Made

- **Redirects.** The stand-in redirects only to `<App:PublicAddress>/api/account/google/callback`, built from its
  settings. The `redirect_uri` of a request is compared with it exactly and is never used as a target.
- **A refused request spends its code.** The token endpoint takes the code out of the state before it checks
  anything, as the plan says. The order of the answers is: not a form (400 `invalid_request`), the client (401
  `invalid_client`), the grant type (400 `unsupported_grant_type`), the code (400 `invalid_grant`).
- **JSON as text.** The answers are built from `JsonObject` and written as text, so the snake-case names of
  OpenID Connect do not depend on the JSON contract of the host.
- **No service location.** `MapGoogleStandIn` reads the configuration and the environment of the application,
  because resolving a service outside CompositionRoot is a build error. The services are added on every host and
  the key is made only when a route first uses the state.
- **The subject.** The default subject is lower-case hexadecimal. The plan fixes the length and the input, not
  the letter case.
- **Claims.** The token holds the claims of the plan's list. It holds no `azp`, and `nonce` only when the request
  had one.
- **Old codes.** A code that nobody redeemed is dropped when a new code is made after its lifetime, so the state
  does not grow without end on a long local run.
- **One type per file, no new file.** What a code keeps is a private nested class of `StandInState`, so no file
  outside the plan's list was needed.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The token endpoint refuses another grant type**
- **Found during:** Task 2
- **Issue:** The plan's list of refusals does not name the grant type, so a request with `grant_type=refresh_token`
  and a good code would have been answered with a token.
- **Fix:** A grant type other than `authorization_code` answers 400 `unsupported_grant_type`, after the client
  check. Test: `PostToken_OtherGrantType_Returns400UnsupportedGrantType`.
- **Files modified:** `StandInTokenEndpoint.cs`, `StandInTokenTests.cs`
- **Committed in:** `8991d6c`, `f97d6ec`

**2. [Rule 2 - Missing critical] Old codes are dropped**
- **Found during:** Task 2
- **Issue:** A code that is never redeemed stayed in memory for the life of the host.
- **Fix:** `StandInState.Issue` removes the codes older than the lifetime before it keeps a new one.
- **Files modified:** `StandInState.cs`
- **Committed in:** `f97d6ec`

### Other deviations

**3. The tracer test of Task 1 was not seen red.** The plan says "test first". In Task 1 the test and the
handlers were written in the same task and committed together in `c7469ab`; the test was run only after the
handlers existed. Task 2 followed the red-green order with recorded evidence.

**4. More tests than the behaviour list.** Besides every test of the plan's list, the classes hold: the
discovery document's supported values, a value with markup written encoded, the published document of a host
with the stand-in, the start check per setting, a wrong client id, a code at the end of its lifetime, a body that
is no form, a code of another host, and two hosts with different keys. Some theories have more cases than the
plan names (a redirect address with a slash at the end, a missing challenge method, an empty and a missing
secret, a missing verifier).

**5. One check is red and reported, not fixed.** See
[Open check](#open-check-one-line-in-the-host-document). The plan's acceptance for Task 3 is therefore met for 14
of the 15 architecture tests it names.

**6. The defect register was not written.** The entry for the open check was not appended to
`.planning/WINDOWS.md`: that file is shared by the plans of the wave and is not in this plan's list. Whoever
merges the wave records it there if the register is in use.

---

**Total deviations:** 2 auto-fixed (both missing critical), 4 others reported.
**Impact on plan:** No scope beyond the stand-in. One architecture test stays red until the host document gets
its line.

## TDD record (Task 2)

- **RED** `8991d6c`: 46 cases run, 25 failed and 21 passed. The target test
  `GetAuthorize_Cancel_RedirectsWithAccessDeniedAndTheState` failed on its first assertion (302 expected, 200
  received). Every failure was an assertion about behaviour the task adds. The 21 that passed pin what the tracer
  already did: the form, the encoding, the subject, the verified flag, an unknown and a used code, the request
  header, the test clock, the two hosts without the routes, the start check, the published document.
- **GREEN** `f97d6ec`: all 46 pass, with `ApiContractTests` unchanged and green (59 of 59).
- **REFACTOR:** none was needed.
- No test sleeps: the lifetime of a code and the times of a token are proved on a `TestClock`.

## Threat model

| Threat | State |
|--------|-------|
| T-03-01 the stand-in on a real host | Mitigated: `MapGoogleStandIn` maps only in Development with the provider `StandIn`; two tests. The start refusal is plan 08 |
| T-03-02 the page as an open redirect | Mitigated: one redirect address, built from the settings; the theory of the page's refusals, for every action |
| T-03-03 a code replayed or redeemed without the verifier | Mitigated: one use, 60 seconds, the redirect address and the S256 verifier; the theories of `StandInTokenTests` |
| T-03-04 markup through a value on the page | Mitigated: every value is HTML-encoded and the page has no script; `GetAuthorize_ValueWithMarkup_IsWrittenEncoded` |
| T-03-SC package installs | Mitigated: no package was added; the lock files changed only by project entries |

No surface beyond the plan's threat model was added. No secret is committed: the client values in the tests are
test values that guard nothing.

## Known Stubs

None. The switches that make the stand-in misbehave are not part of this plan (plan 21).

## Issues Encountered

- `dotnet restore --force-evaluate` rewrote eleven lock files of other projects with other line endings and no
  other change. Each was returned to its committed bytes, so only the three lock files of the plan changed.
- Two build errors in the first test file (a dictionary without a comparer, an explicit type where `var` is
  required) and two in the second (a string comparison without a comparer) were fixed before the first run.

## For the owner

Nothing to do. The stand-in exists because there is no Google client yet; it is a development tool and is never
part of a real host. Its page is in English by a stated exception.

## Next Phase Readiness

For the plans that follow:

- **The host document needs its line** (see the open check). Until it is added,
  `ProjectDocumentationTests.ProjectReferences_InTheSolution_AreAllowedByTheProjectDocs` is red.
- **Settings of a host that uses the stand-in:** `Google:Provider` = `StandIn`
  (`GoogleStandInRegistration.ProviderName`), `Google:Authority` (the address the backend reaches the stand-in
  at, for a test host `http://localhost/dev/google-stand-in`), `Google:ClientId`, `Google:ClientSecret`, and
  `App:PublicAddress`. Plan 04 owns the settings files; this plan added no setting to them.
- **The registered redirect address** is `<App:PublicAddress>/api/account/google/callback`. The callback route of
  the product must have exactly this path.
- **The authorize address** in the discovery document is built from `App:PublicAddress`, the address of the
  browser; the issuer, the token endpoint and the keys are built from `Google:Authority`.
- **The test project does not reference the stand-in project.** The tests use literal routes. A plan that wants
  the constants adds the project reference and the line in the document of the integration tests.
- **A client that follows the page** needs `AllowAutoRedirect = false`, or it follows the redirect to the
  callback.
- **Plan 08** replaces `GetDiscovery_ProductionWithStandInNamed_Returns404` by a start refusal: today such a host
  starts and has no route.
- **Plan 21** adds the switches. `StandInState.Issue` and `Redeem` and the signer are the places they attach to.

## Self-Check: PASSED

- The 13 created files exist.
- The commits `c7469ab`, `8991d6c`, `f97d6ec` and `576a5c3` are ancestors of the branch head.
- `git diff --name-only` from the base lists 21 files, each in the plan's file list.

---
*Phase: 03-google-sign-in*
*Completed: 2026-12-31*
