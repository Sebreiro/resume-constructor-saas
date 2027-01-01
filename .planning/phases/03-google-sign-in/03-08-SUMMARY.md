---
phase: 03-google-sign-in
plan: 08
subsystem: auth
tags: [google, openid-connect, options-validation, health-check, hosted-service, dotnet]

# Dependency graph
requires:
  - phase: 03-google-sign-in (plan 01)
    provides: The Google stand-in under /dev/google-stand-in, mapped in Development with the provider StandIn only
  - phase: 03-google-sign-in (plan 03)
    provides: The settings section Google (Provider, Authority, ClientId, ClientSecret) in the settings files
  - phase: 03-google-sign-in (plan 06)
    provides: The adapter Integration.Google with GoogleOptions, GoogleRegistration.AddGoogle, GoogleLog and ProviderConfigurationCache.IsLoaded
provides:
  - GoogleOptionsValidator, the start rules of the section Google, checked at the start of the host
  - The key and provider name constants of GoogleOptions (ProviderKey, AuthorityKey, ClientIdKey, ClientSecretKey, GoogleProvider, StandInProvider)
  - GoogleWarmUp, which loads the provider configuration once right after the host started, bounded to five seconds
  - GoogleHealthCheck, the check google of /health, tagged non-critical, which reads one flag and calls nothing
  - The warning 6003 of GoogleLog for a load at the start that did not end in its bound
affects: [03-09, 03-10, 03-20, 03-21, 03-23, 03-25, health-endpoint, request-log-tests, deployment-settings]

actuals:
  tokens: 18190
  tasks: 2
  commits: 4
plan_head_before: 3d79468457080bbe26643f1f4a0c91739cdbad0f
plan_head_after: f9c07eaa1f8989fdeeb22e60dd3f5fae01b0cb2d

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "Start rules of an adapter: an IValidateOptions class with constant messages that name full keys, with ValidateOnStart"
    - "A health check of a remote dependency reads a flag of a cache; a hosted lifecycle service loads the cache in StartedAsync"
    - "A warm-up never fails the start: it bounds its load, logs one warning by exception type and is quiet on a host stop"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleWarmUp.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleHealthCheck.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleStartRuleTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleHealthTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/GoogleLog.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/StandInProviderTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs
    - src/backend/docs/code-architecture.md

key-decisions:
  - "In Development the authority only has to be given and may be a plain address, for either provider; https and the provider Google are enforced outside Development"
  - "The client id and the client secret are required in every environment and for either provider"
  - "A provider that cannot be reached at the start is the warning 6000 of the cache, once; the warm-up writes its own warning 6003 only for a load the cache did not end itself"
  - "The bound of the warm-up is five seconds on the TimeProvider of the host, shorter than the ten seconds of the HTTP client"
  - "The check google is Degraded, never Unhealthy, when no configuration is held, and it is tagged non-critical"

patterns-established:
  - "GoogleStartRuleTests: a start refusal is read from the OptionsValidationException of GoogleOptions, also when two option classes fail together"
  - "GoogleHealthTests: a recording handler on GoogleRegistration.HttpClientName counts what the client asked of its provider"

requirements-completed: []

coverage:
  - id: D1
    description: "A host outside Development does not start with the provider StandIn, without a client id, without a client secret, or with an authority that is not an absolute https address; the error names the setting"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_OutsideDevelopmentWithTheStandIn_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_OutsideDevelopmentWithoutTheClientId_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_OutsideDevelopmentWithoutTheClientSecret_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_OutsideDevelopmentWithAPlainAuthority_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_OutsideDevelopmentWithTheRealSettings_Starts"
        status: pass
      - kind: integration
        ref: "StandInProviderTests#CreateClient_ProductionWithStandInNamed_RefusesToStart"
        status: pass
    human_judgment: false
  - id: D2
    description: "A Development host needs the authority and the two client values for either provider, an unknown provider name is refused in every environment, and no refusal holds a value of a setting"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_DevelopmentWithTheStandInWithoutItsValues_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_DevelopmentWithGoogleWithoutAClientValue_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_DevelopmentWithGoogleAndTheClientValues_Starts"
        status: pass
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_UnknownProviderName_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "GoogleStartRuleTests#CreateClient_AnyRefusal_HoldsNoValueOfASetting"
        status: pass
    human_judgment: false
  - id: D3
    description: "/health lists the check google, tagged non-critical: Healthy on a host that loaded the configuration, Degraded with status 200 on a host whose provider cannot be reached"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "GoogleHealthTests#GetHealth_DevelopmentHost_ReportsGoogleAsHealthy"
        status: pass
      - kind: integration
        ref: "GoogleHealthTests#GetHealth_ProviderNotReachable_Returns200Degraded"
        status: pass
      - kind: integration
        ref: "GoogleHealthTests#HealthChecks_GoogleCheck_IsTaggedNonCritical"
        status: pass
      - kind: integration
        ref: "HealthEndpointTests#HealthChecks_OfTheProductHost_CarryExactlyOneOfTheTwoTags"
        status: pass
      - kind: integration
        ref: "HealthEndpointTests#GetHealth_FailingCheck_SendsOnlyStatusesAndDurations"
        status: pass
      - kind: integration
        ref: "HealthEndpointTests#GetHealth_NoFailingCheck_Returns200Healthy"
        status: pass
    human_judgment: false
  - id: D4
    description: "The warm-up loads the configuration once at the start, never fails the start, writes one warning without a value when the provider is away or silent, and a request to /health asks the provider nothing"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "GoogleHealthTests#Start_DevelopmentHost_LoadsTheConfigurationOnce"
        status: pass
      - kind: integration
        ref: "GoogleHealthTests#Start_ProviderNotReachable_LogsOneWarningWithoutAValue"
        status: pass
      - kind: integration
        ref: "GoogleHealthTests#Start_ProviderDoesNotAnswer_StartsWithOneWarningAndReadsDegraded"
        status: pass
      - kind: integration
        ref: "GoogleHealthTests#GetHealth_ManyRequests_AskTheProviderNothing"
        status: pass
      - kind: integration
        ref: "FreshHostLogTests (whole class, unchanged)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The tests that existed before this plan still pass with the warm-up"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "IdentityProviderTests#StartAsync_ProviderNotReachable_ReturnsNull"
        status: fail
      - kind: integration
        ref: "RequestLoggingTests#UnhandledException_Get_IsLoggedWithStatus500"
        status: fail
      - kind: integration
        ref: "RequestLoggingTests#UnknownPath_Get_IsLoggedWithStatus404"
        status: fail
      - kind: integration
        ref: "RequestLoggingTests#Health_Get_WritesNoRequestLine"
        status: fail
      - kind: integration
        ref: "RequestHeaderTests#PostSignUp_WithoutTheHeader_WritesTheRequestLogLine"
        status: fail
      - kind: integration
        ref: "RateLimitTests#LimitedRoute_OverTheLimit_WritesTheRequestLogLine"
        status: fail
    human_judgment: false
  - id: D6
    description: "The adapter's document and the architecture document describe the start rules, the warm-up and the check in the present tense"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.ArchitectureTests --filter-namespace Documentation Projects"
        status: pass
    human_judgment: false

# Metrics
duration: 23min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 08: Start rules, warm-up and health check of the identity provider Summary

**The host refuses a start with wrong or missing Google settings, loads the provider configuration once right
after its start, and reports the identity provider on `/health` as the non-critical check `google` that never
calls the provider. Six tests outside this plan's files are red because of the load at the start; they are not
fixed here.**

## Open issue: six red tests outside this plan's files

The warm-up asks the provider for its configuration right after the host started. On a test host the request
stays in the process, so the host itself serves it and writes its request log line. Six tests that existed
before this plan count every request line, or every warning of the adapter, that a host wrote since its start.
They now also count those of the load at the start. None of their files is in this plan's list, so none was
changed.

| Test | File | Expects | Gets | Cause |
|------|------|---------|------|-------|
| `IdentityProviderTests.StartAsync_ProviderNotReachable_ReturnsNull` | `IntegrationTests/Google/IdentityProviderTests.cs` | one warning of the adapter, one request line | two of each | Production host: the load at the start fails (`404` in process), then the call of the test loads again, because the cache does not remember a failed first try |
| `RequestLoggingTests.UnhandledException_Get_IsLoggedWithStatus500` | `IntegrationTests/Http/RequestLoggingTests.cs` | one request line | three | Development host: two lines of the load (discovery document and keys of the stand-in, `200`) |
| `RequestLoggingTests.UnknownPath_Get_IsLoggedWithStatus404` | same | one request line | three | same |
| `RequestLoggingTests.Health_Get_WritesNoRequestLine` | same | no request line | two | same |
| `RequestHeaderTests.PostSignUp_WithoutTheHeader_WritesTheRequestLogLine` | `IntegrationTests/Protection/RequestHeaderTests.cs` | one request line | three | same |
| `RateLimitTests.LimitedRoute_OverTheLimit_WritesTheRequestLogLine` | `IntegrationTests/Protection/RateLimitTests.cs` | two request lines | four | same |

The cause was confirmed in the output of the run: every Development test host wrote the two lines
`GET /dev/google-stand-in/.well-known/openid-configuration 200` and `GET /dev/google-stand-in/keys 200` at its
start.

The first of the six is part of the verify command of Task 2, so that command does not end with exit code 0.
The other five are not named by the plan; they were found by running the classes that read the request log.
Only the classes named in "Checks run" were run, so a test in a class that was not run can be red for the same
cause. Every class that reads the request log category was run: `SecretLogTests`, `IdentityProviderTests`,
`RequestLoggingTests`, `RateLimitTests` and `RequestHeaderTests`.

Possible fixes, all in files outside this plan's list:

1. The tests look only at the lines of their own requests: the five tests of the request log filter the lines
   by the path of their request (or leave out the paths under `/dev/google-stand-in`), and
   `StartAsync_ProviderNotReachable_ReturnsNull` expects the warning and the request of the start too (two
   warnings with the event id 6000, two request lines with the status code 404).
2. Or, for the first test only, `ProviderConfigurationCache` remembers a failed first try for thirty seconds, as
   it does for a failed reload. Then the call of the test loads nothing and answers `null`, and the test sees one
   warning and one request line. This changes when a host that started without its provider tries again, and
   plan 21 of this wave lists that file.
3. Or the two discovery routes of the stand-in write no request line (`WithHttpLogging` with no fields, as the
   health route does). This fixes the five Development tests and changes what the request log of a local run
   holds; `StandInDiscoveryEndpoints.cs` is a file of plan 21.

No check was weakened, skipped or disabled.

## Performance

- **Duration:** 23 min
- **Started:** 2027-01-01T00:23:53Z
- **Completed:** 2027-01-01T00:47:00Z
- **Tasks:** 2
- **Files modified:** 13 (5 created, 8 changed)

## Accomplishments

- `GoogleOptionsValidator` checks the section `Google` when the host starts. Every failure names the full key of
  its setting, all failures are reported together, and no message holds a value of a setting.
- `GoogleWarmUp` loads the provider configuration once in `StartedAsync`, under a bound of five seconds. It
  never throws, and a host that is stopped during the load writes nothing.
- `GoogleHealthCheck` is the check `google` of `/health`, tagged `non-critical`. It reads
  `ProviderConfigurationCache.IsLoaded` and makes no call, so a request to `/health` costs no call to the
  provider.
- `/health` lists three checks. A host whose provider is away starts, writes one warning and answers `200` with
  the status `Degraded`.
- The adapter's document and the section "Health checks" of the architecture document describe all of this.

## Task Commits

1. **Task 1: The start rules of the Google settings**
   - `46840a6` test(03-08): add failing tests for the start rules of the Google settings (RED)
   - `8abcf75` feat(03-08): refuse a start with wrong or missing Google settings (GREEN)
2. **Task 2: The warm-up and the health check**
   - `504b2f2` test(03-08): add failing tests for the health check and the warm-up of the identity provider (RED)
   - `f9c07ea` feat(03-08): report the identity provider on /health and load its configuration at the start (GREEN)

The commit of this summary follows them.

## RED and GREEN evidence

The evidence files are in `.gsd/tdd-evidence/03-08/` of the worktree, which git ignores.

### Task 1

- **RED:** `--filter-class "*GoogleStartRuleTests" "*StandInProviderTests" "*HostProcessTests"` before the
  validator existed: exit code 2, 48 tests, 20 failed, 28 passed. All 20 failed on the missing refusal ("should
  throw ... but did not", or the refusal of the adapter missing among the thrown exceptions); none failed on a
  build, load or fixture fault. `check tdd-red-evidence` answered `RED_EVIDENCE_OK` (`target_test_failed`) for
  `GoogleStartRuleTests.CreateClient_OutsideDevelopmentWithoutTheClientId_FailsAndNamesTheSetting`.
- **GREEN:** the verify command of Task 1: exit code 0, 111 passed, 0 failed.

### Task 2

- **RED:** `--filter-class "*GoogleHealthTests" "*HealthEndpointTests"` before the check and the warm-up
  existed: exit code 2, 20 tests, 10 failed, 10 passed. All 10 failed on the missing check `google` or the
  missing load at the start (for example "`StatusOf(google)` should be Healthy but was null"); none failed on a
  build, load or fixture fault. `check tdd-red-evidence` answered `RED_EVIDENCE_OK` (`target_test_failed`) for
  `GoogleHealthTests.GetHealth_DevelopmentHost_ReportsGoogleAsHealthy`.
- **GREEN:** the classes of this plan pass; see the table below for the one red test of the verify command.

## Checks run, with results

| Check | Result |
|-------|--------|
| Branch and base of this run's working copy | Passed: its own branch, base `3d79468` |
| `dotnet build ResumeConstructor.Core.slnx -c Release` (after each set of changes, four times) | Succeeded each time, 0 warnings, 0 errors |
| Task 1 RED run | Exit code 2, 20 of 48 failed, as intended |
| Task 1 verify: `*GoogleStartRuleTests` `*StandInProviderTests` `*HostProcessTests` `*HostSettingsTests` `*SessionStartupTests` `*MailSettingsTests` `*LocalMailCatcherTests` `*DatabaseStartupTests` | Exit code 0, 111 passed, 0 failed |
| After Task 1, other hosts outside Development: `*SignInTests` `*ProblemDetailsTests` `*ApiContractTests` `*IdentityProviderTests` | Exit code 0, 62 passed, 0 failed |
| Task 2 RED run | Exit code 2, 10 of 20 failed, as intended |
| Task 2 verify, integration part: `*GoogleHealthTests` `*HealthEndpointTests` `*FreshHostLogTests` `*IdentityProviderTests` | **Exit code 2: 35 passed, 1 failed** (`IdentityProviderTests.StartAsync_ProviderNotReachable_ReturnsNull`, see "Open issue") |
| Task 2 verify, architecture part: `--filter-namespace` Documentation and Projects | Exit code 0, 15 passed, 0 failed |
| After Task 2, classes that start hosts or read the request log: `*GoogleStartRuleTests` `*StandInProviderTests` `*HostProcessTests` `*RequestLoggingTests` `*RateLimitTests` `*RequestHeaderTests` `*SecretLogTests` `*StandInTokenTests` | **Exit code 2: 92 passed, 5 failed** (the five request log tests of "Open issue") |

Not run: the full suite, the frontend checks and the end-to-end tests, by the rules of this run. The last two
integration runs were made before the two documents were changed; only documents changed after them.

## Files Created/Modified

- `Integration.Google/GoogleOptionsValidator.cs` (new): the start rules.
- `Integration.Google/GoogleOptions.cs`: the full keys of the four settings and the two provider names as
  constants.
- `Integration.Google/GoogleWarmUp.cs` (new): the load at the start.
- `Integration.Google/GoogleHealthCheck.cs` (new): the check `google`.
- `Integration.Google/GoogleLog.cs`: the warning 6003.
- `Integration.Google/GoogleRegistration.cs`: the validator with `ValidateOnStart`, the warm-up as a hosted
  service, the check registered by hand with its name and tag.
- `Integration.Google/docs/README.md`: the start rules, the warm-up, the check, the log table, the test classes.
- `IntegrationTests/Google/GoogleStartRuleTests.cs` (new), `IntegrationTests/Google/GoogleHealthTests.cs` (new).
- `IntegrationTests/Google/StandInProviderTests.cs`: the Production host that names the stand-in now refuses to
  start; the test `GetDiscovery_ProductionWithStandInNamed_Returns404` became
  `CreateClient_ProductionWithStandInNamed_RefusesToStart`.
- `IntegrationTests/Health/HealthEndpointTests.cs`: the constant `GoogleCheckName`, three names in the pinned
  list, four in the body of the failing-check test, the two comments.
- `IntegrationTests/Persistence/HostProcessTests.cs`: the child process gets a client id and a client secret
  that open nothing, so each run still ends for the reason its test names.
- `src/backend/docs/code-architecture.md`: the identity provider as the third dependency of "Health checks".

## Decisions Made

- **The authority in Development.** In Development the authority has to be given and may be a plain address,
  for the provider `StandIn` and for the provider `Google`. Outside Development it is an absolute `https`
  address. See the first deviation.
- **The client values.** `Google:ClientId` and `Google:ClientSecret` are required in every environment and for
  either provider. The Development settings file holds the two fixed values of the stand-in.
- **Provider names.** `Google` and `StandIn`, compared in exactly that spelling; any other name stops the start
  in every environment.
- **Who writes the warning of a failed start.** The cache already writes the warning 6000 when a load fails, so
  the warm-up writes nothing for that case. It writes the warning 6003 only when the load did not end in its
  bound or ended in a way the cache does not log. A failed start is one warning either way.
- **The bound.** Five seconds, on the `TimeProvider` of the host. A host with a replaced clock that never moves
  is bounded by the ten seconds of the HTTP client instead.
- **Degraded, not Unhealthy.** The check answers `Degraded` when no configuration is held, so the entry of the
  check and the overall status agree, and the tag `non-critical` keeps the answer at `200` in any case.

## Deviations from Plan

### Auto-fixed Issues

None.

### Other differences

**1. The rules of a Development host with the provider `Google`**
- **Found during:** Task 1
- **Plan:** the table "Choices" says that with `Google` the same rules as outside Development apply, which
  includes an `https` authority.
- **Built:** in Development the authority only has to be given, for either provider.
- **Why:** the plan's own truth says that a developer who sets the provider to `Google` with a client id and a
  secret starts the local product with nothing else changed, and the Development settings file pins the
  authority to the plain address of the stand-in. The existing test
  `GetDiscovery_DevelopmentWithProviderGoogle_Returns404`, which the plan says needs no edit, starts exactly such
  a host. The `https` rule would have made both impossible. The safest reading was kept: `https` is enforced
  wherever the product is deployed, and the stand-in is still refused outside Development.
- **Consequence:** see the second item of "For the owner".

**2. Tests beyond the behaviour list**
- `GoogleStartRuleTests` also proves the two client values for a Development host with `Google`
  (`CreateClient_DevelopmentWithGoogleWithoutAClientValue_FailsAndNamesTheSetting`).
- `GoogleHealthTests` also proves that the start loads once (`Start_DevelopmentHost_LoadsTheConfigurationOnce`)
  and that a provider that never answers does not hold the start
  (`Start_ProviderDoesNotAnswer_StartsWithOneWarningAndReadsDegraded`; this test waits the five seconds of the
  bound in real time).
- `GetHealth_ManyRequests_AskTheProviderNothing` runs on a Development host and on a Production host.

**3. The verify command of Task 2 is red on one test**
- See "Open issue". The fix needs a file outside this plan's list, so it was not made.

**4. The defect register was not written**
- `.planning/WINDOWS.md` is shared by the plans of this wave, and an entry written here would take the same
  number as an entry of a parallel plan. The entry was tried, then taken back with a checkout of that one file.
  The command for the entry is in "Next Phase Readiness".

## TDD Gate Compliance

- Task 1: `test(03-08)` commit `46840a6` before `feat(03-08)` commit `8abcf75`. RED evidence `RED_EVIDENCE_OK`.
- Task 2: `test(03-08)` commit `504b2f2` before `feat(03-08)` commit `f9c07ea`. RED evidence `RED_EVIDENCE_OK`.
- No refactor commit was needed.

## Issues Encountered

- The first RED record named its target as `Class#Method` and the check answered `INVALID_RED`; the target has to
  be the name the report writes (`Namespace.Class.Method`). Fixed in the record, not in a test.
- The output of a test run is more than a megabyte of JSON log lines; every run writes to a file and only its
  end is read.

## For the owner

- **Decide how the six red tests are fixed** ("Open issue"): the tests look at their own lines only, or the
  cache remembers a failed first try, or the discovery routes of the stand-in write no request line. Each
  changes a file outside this plan's list.
- **A local run against the real Google needs three settings, not two.** The Development settings file pins
  `Google:Authority` to the stand-in. A developer who sets only `Google:Provider` to `Google` and the two client
  values gets a host that starts and reads `Degraded`, because it asks its own address for a discovery document
  that is not mapped. `Google:Authority` must also be set to `https://accounts.google.com`. The sentence "nothing
  else changes" of the plan, which plan 25 writes into the README, is not true as it stands.
- **The client id and the client secret of Google** for a deployed host come from the Google Cloud console and
  are given through the environment of the host (`Google__ClientId`, `Google__ClientSecret`). Without them a
  host outside Development no longer starts. No secret is in the repository.
- **A deployed host asks Google once at every start**, for the discovery document and the keys. A host without
  a route to Google still starts after five seconds at most, and `/health` answers `200` with `Degraded`. A
  load balancer must treat `Degraded` as alive.

## Next Phase Readiness

- Plans 09 and 10 can rely on the start rules: outside Development the client values are always present and the
  authority is `https`.
- **For whoever merges this wave:** every Development test host now writes two request lines at its start, and
  every Production test host one request line with `404` and one warning 6000 of the adapter. A new test that
  counts request lines or warnings of a host has to count only its own.
- **Plan 21** lists `ProviderConfigurationCache.cs`. If it changes what the cache does after a failed first
  try, `GoogleHealthTests.Start_ProviderNotReachable_LogsOneWarningWithoutAValue` and
  `GetHealth_ManyRequests_AskTheProviderNothing` still hold, because they make no call of their own after the
  start.
- **Plan 20** writes the architecture document; the section "Health checks" already holds the third check and
  the warm-up.
- **Plan 23** adds the secret log tests of the Google flows: the two request lines of the start hold no query
  and no secret.
- **Plan 25** writes the README: see the second item of "For the owner".
- The entry for the defect register, to be added once after the wave is merged, with the `windows append`
  command of the planning tool:
  - kind: `deviation`; phase: `03`
  - file: `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/IdentityProviderTests.cs`
  - description: "Plan 03-08: six tests outside the plan's files count every request line or adapter warning of
    a host and fail since the warm-up loads the provider configuration at the start"

## Threat Flags

| Flag | File | Description |
|------|------|-------------|
| threat_flag: outbound-call-at-start | `Integration.Google/GoogleWarmUp.cs` | The host makes one outbound request sequence at every start (discovery document, then keys). It sends no secret and no client id, goes through the named HTTP client, follows the `https` rule of `FactoryDocumentRetriever`, and is bounded to five seconds. The plan's threat model names `/health` and the settings, not this call. |

## Known Stubs

None.

## Self-Check: PASSED

- The five created source files and this summary exist.
- The commits `46840a6`, `8abcf75`, `504b2f2` and `f9c07ea` are ancestors of the head of the branch; the count
  from the base to `f9c07ea` is 4.
- Every file changed since the base, except this summary, is in the plan's list.
- The six red tests of "Open issue" are open; the self-check covers the claims of this summary, not them.
