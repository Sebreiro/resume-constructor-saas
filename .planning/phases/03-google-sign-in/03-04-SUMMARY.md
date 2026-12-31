---
phase: 03-google-sign-in
plan: 04
subsystem: infra
tags: [configuration, rate-limiting, aspnetcore, options, playwright, google-sign-in]

# Dependency graph
requires:
  - phase: 02-email-accounts
    provides: The section RateLimits with four limits, RateLimitOptions with its validator, ResumeApiFactory.UseTestSettings and the pinned lists of HostSettingsTests
provides:
  - The section Google in both settings files (Provider, Authority, ClientId, ClientSecret, FlowLifetime, SignUpLifetime)
  - Three limits RateLimits:GoogleStart, RateLimits:GoogleCallback and RateLimits:GoogleSignUp, checked at the start of the host
  - GoogleStartLimitPolicy, GoogleCallbackLimitPolicy and GoogleSignUpLimitPolicy, registered under google-start, google-callback and google-sign-up
  - The Google values of every test host per environment and the three lifted limits
  - The environment of the browser tests' backend for the stand-in (Google__Authority and three high limits)
affects: [03-01, 03-06, 03-08, 03-09, 03-11, 03-13, 03-14, 03-16, 03-19, 03-20]

actuals:
  tokens: 10150
  tasks: 3
  commits: 5
plan_head_before: ad21086d09b2b15c3d9f48e020edeb3aa6163dcd
plan_head_after: c90bdda1d55b9a971fb9a08041e0d895abf48b09

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A limit per client address is one entry of RateLimits, one property of RateLimitOptions, one check of the validator, one policy class with its Name and one AddPolicy call"
    - "A test host gets only the Google values its environment lacks; the rest comes from the settings files"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/GoogleStartLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/GoogleCallbackLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/GoogleSignUpLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/GoogleLimitSettingsTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.Development.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs
    - src/frontend/user-app/playwright.config.ts

key-decisions:
  - "HostSettingsTests keeps the four account limits in a list of their own, _accountLimits, pinned at 5 in ten minutes; _rateLimits holds all seven names for the test values of a factory"
  - "The repository documents say that the routes take the three policies in the changes that add those routes, and name no plan number, because repository docs are tool-neutral"
  - "The browser tests' backend gets its authority from the constant backendUrl of playwright.config.ts, so the address is written once"
  - "The host document states that user secrets need a user secrets id in the host project, which the project does not have today"

patterns-established:
  - "Google settings of a test host: Development gets Google:Authority = http://localhost/dev/google-stand-in; every other environment gets Google:ClientId = test-client-id and Google:ClientSecret = test-client-secret"
  - "High limits exist only in ResumeApiFactory and in playwright.config.ts, never in a settings file"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The section Google in appsettings.json (Provider Google, the authority of Google, the two lifetimes, no client value) and in appsettings.Development.json (Provider StandIn, the local authority, the stand-in's fixed client values)"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_Production_NamesGoogleAsTheProvider"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_Development_NamesTheLocalValues"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_Production_HasNoDefaultForTheLocalOnlySettings"
        status: pass
    human_judgment: false
  - id: D2
    description: "Every test host gets the Google values of its environment and lifts all seven limits"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#Services_AnyFactory_UseTheTestValues"
        status: pass
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*HostSettingsTests\" \"*SessionStartupTests\" \"*MailSettingsTests\""
        status: pass
    human_judgment: false
  - id: D3
    description: "Three limits of the Google sign-in with their numbers in configuration, checked at the start of the host, with three registered policies"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/GoogleLimitSettingsTests.cs#CreateClient_GoogleLimitPermitZero_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/GoogleLimitSettingsTests.cs#CreateClient_GoogleLimitWindowZero_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_AnyEnvironment_HoldsTheGoogleLimits"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs (unchanged, 13 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The backend of a browser run gets Google__Authority on its own listening address and three high limits"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "corepack pnpm run typecheck && corepack pnpm exec eslint --max-warnings 0 playwright.config.ts"
        status: pass
    human_judgment: true
    rationale: "No browser test uses the stand-in yet: the specs of plans 14, 16 and 19 are the first to start a backend with these values. The type check and the lint prove the file, not the run."

# Metrics
duration: 11min
completed: 2026-12-31
status: complete
---

# Phase 3 Plan 04: Settings of the Google sign-in Summary

**The section `Google` in both settings files, three limits per client address (20, 20 and 5 in ten minutes) with
their policies and start checks, the Google values of every test host, and the stand-in's address for the browser
tests' backend**

## Performance

- **Duration:** 11 min
- **Started:** 2026-12-31T23:12:19Z
- **Completed:** 2026-12-31T23:23:51Z
- **Tasks:** 3
- **Files modified:** 14 (4 created, 10 changed)

## Accomplishments

- `appsettings.json` holds `Google:Provider` = `Google`, `Google:Authority` = `https://accounts.google.com`,
  `Google:FlowLifetime` = `00:10:00` and `Google:SignUpLifetime` = `00:15:00`, and no client id or secret.
- `appsettings.Development.json` holds `Provider` = `StandIn`, `Authority` =
  `http://localhost:5080/dev/google-stand-in`, `ClientId` = `resume-constructor-local` and `ClientSecret` =
  `local-stand-in-not-a-secret`. The host document names the two client values as not secret.
- `RateLimits` has seven entries: `GoogleStart` and `GoogleCallback` at 20 and `GoogleSignUp` at 5, each in
  `00:10:00`. `RateLimitOptions` has seven entries, the validator checks each, and a host whose number is not
  positive does not start and names the setting.
- Three policies are registered: `GoogleStartLimitPolicy.Name` = `google-start`,
  `GoogleCallbackLimitPolicy.Name` = `google-callback`, `GoogleSignUpLimitPolicy.Name` = `google-sign-up`. No
  route takes one yet.
- Every `ResumeApiFactory` host gets its Google values: in Development `Google:Authority` =
  `http://localhost/dev/google-stand-in`, in every other environment `Google:ClientId` = `test-client-id` and
  `Google:ClientSecret` = `test-client-secret`. All seven limits are lifted to `100000`.
- The backend of a browser run gets `Google__Authority` = `http://localhost:5081/dev/google-stand-in` and the three
  new `RateLimits__…__PermitLimit` at `100000`.

## Task Commits

Each task was committed on its own. The two tasks marked for tests first have a test commit and a feature commit.

1. **Task 1: The section Google in the settings files and in every test host**
   - `a7e6a91` (test): failing tests for the Google settings of the host
   - `88ce2b3` (feat): the section in both files, the values of every test host, the settings table
2. **Task 2: The three limits: options, policies, registration**
   - `08b3d77` (test): failing tests for the three limits
   - `a81a9e0` (feat): the entries, the options, the checks, the policies, the registration, the documents
3. **Task 3: The backend of the browser tests** - `c90bdda` (chore)

## Tests first: what failed and why

- **Task 1, RED.** `dotnet test … --filter-class "*HostSettingsTests"` ended with exit code 2: 12 tests, 4 failed,
  8 passed. `CreateBuilder_Production_NamesGoogleAsTheProvider` failed on `settings[key: "Google:Provider"] should
  be "Google" but was null`; `CreateBuilder_Development_NamesTheLocalValues` and both cases of
  `Services_AnyFactory_UseTheTestValues` failed on Google values in the same way. The evidence check answered
  `RED_EVIDENCE_OK` (`target_test_failed`). Assessment: the target ran and failed on its planned assertion, because
  the section did not exist; no build, load or fixture failure.
  `CreateBuilder_Production_HasNoDefaultForTheLocalOnlySettings` passed before and after: it is a guard that the
  base file never gains a client value, so it cannot be red first.
- **Task 1, GREEN.** The three classes of the verify command: 33 tests, 0 failed.
- **Task 2, RED.** `dotnet test … --filter-class "*GoogleLimitSettingsTests" "*HostSettingsTests"` ended with exit
  code 2: 20 tests, 10 failed, 10 passed. All six cases of the new class failed on `factory.CreateClient() should
  throw OptionsValidationException but did not`; both cases of `CreateBuilder_AnyEnvironment_HoldsTheGoogleLimits`
  failed on a missing number; both cases of `Services_AnyFactory_UseTheTestValues` failed on a limit the factory did
  not lift. The evidence check answered `RED_EVIDENCE_OK`. Assessment: every failure is a planned assertion.
- **Task 2, GREEN.** The solution builds with 0 warnings and 0 errors; the three classes of the verify command: 33
  tests, 0 failed.

## Checks run

| Check | Result |
|-------|--------|
| Task 1: `HostSettingsTests`, `SessionStartupTests`, `MailSettingsTests` (run again after Task 2) | 35 passed, 0 failed |
| Task 2: `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| Task 2: `GoogleLimitSettingsTests`, `RateLimitTests`, `HostSettingsTests` | 33 passed, 0 failed |
| Task 3: `pnpm run typecheck` | passed |
| Task 3: `eslint --max-warnings 0 playwright.config.ts` | passed |
| Task 3: Documentation tests of the architecture tests | 7 passed, 0 failed |
| Extra, one file: `prettier --check playwright.config.ts` | passed |

No full suite was run: not the whole backend solution's tests, not `pnpm check`, not the browser tests.

Acceptance criteria, each checked by a command:

- `appsettings.json` holds no `ClientId` and no `ClientSecret`: 0 matches.
- `RateLimitOptions` has 7 entries, the validator has 7 checks, `ConfigureRateLimiter` registers 9 policies.
- `RateLimitTests.cs` is unchanged, and `CreateBuilder_AnyEnvironment_HoldsTheAccountDefaults` passes with its body
  unchanged: the four account limits keep 5 in ten minutes.
- No settings file of the backend holds `100000` or the port `5081`.

## Files Created/Modified

- `ResumeConstructor.Core.CompositionRoot/appsettings.json` - the section `Google` and three entries of `RateLimits`
- `ResumeConstructor.Core.CompositionRoot/appsettings.Development.json` - the stand-in's values
- `ResumeConstructor.Core.CompositionRoot/docs/README.md` - eight rows for the six keys of `Google`, three rows for
  the limits, what a host outside Development has to be given, and why the Development client values are no secrets
- `ResumeConstructor.Core.API/Protection/RateLimitOptions.cs` - `GoogleStart`, `GoogleCallback`, `GoogleSignUp`
- `ResumeConstructor.Core.API/Protection/RateLimitOptionsValidator.cs` - one check per new limit
- `ResumeConstructor.Core.API/Protection/Google{Start,Callback,SignUp}LimitPolicy.cs` - the three policies
- `ResumeConstructor.Core.API/ApiRegistration.cs` - three `AddPolicy` calls; the summary says nine policies and
  seven entries
- `ResumeConstructor.Core.API/docs/README.md` - the three policies in "Request protection"
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs` - `UseGoogleSettings` and seven
  names in `_rateLimits`
- `ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs` - the pinned lists and four changed or new
  tests
- `ResumeConstructor.Core.IntegrationTests/Protection/GoogleLimitSettingsTests.cs` - two theories, six cases
- `src/frontend/user-app/playwright.config.ts` - `googleSettings`, spread into the backend's environment

## Decisions Made

- **Two lists in `HostSettingsTests`.** `_accountLimits` holds the four limits whose defaults are pinned at 5;
  `_rateLimits` holds all seven for the test value of a factory. The Google limits have their own test with their
  own numbers, as the plan asks.
- **No plan number in a repository document.** The plan asks for "the sentence that plans 09, 11 and 13 put them on
  their routes". The API document says instead that no route takes a policy yet and that the start route, the
  callback and the sign-up with Google take them in the changes that add those routes.
- **`backendUrl` in the authority.** `Google__Authority` is `${backendUrl}/dev/google-stand-in`, which is
  `http://localhost:5081/dev/google-stand-in`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Project rule] The API document names no plan number**
- **Found during:** Task 2
- **Issue:** The plan's sentence names plans 09, 11 and 13. The root guide says repository docs are tool-neutral.
- **Fix:** The sentence says what happens and not which plan does it.
- **Files modified:** `ResumeConstructor.Core.API/docs/README.md`
- **Committed in:** `a81a9e0`

**2. [Rule 1 - Accuracy] The host document says what user secrets need**
- **Found during:** Task 1
- **Issue:** The plan says the real client values may come "from the user secrets of the host". The host project
  has no user secrets id, so user secrets are not read today.
- **Fix:** The document says that user secrets are for a local run that asks Google itself and need a user secrets
  id in the project. The environment variables work as they are.
- **Files modified:** `ResumeConstructor.Core.CompositionRoot/docs/README.md`
- **Committed in:** `88ce2b3`

---

**Total deviations:** 2 auto-fixed (1 project rule, 1 accuracy). Both are wording of documents.
**Impact on plan:** None on behaviour. No file outside the plan's list was changed.

## Not changed, because the file is outside this plan's list

The plan asks to correct every summary that counts the limits. These places still say "four" and belong to files
this plan may not change:

- `ResumeConstructor.Core.API/Protection/SignUpLimitPolicy.cs`, `SignInLimitPolicy.cs`,
  `ResendVerificationLimitPolicy.cs` and `ForgotPasswordLimitPolicy.cs`: the parameter comment "The numbers of the
  four limits." The three new policies say "The numbers of the limits."
- `src/backend/docs/code-architecture.md`, line 226: "The section has four entries".
- `src/backend/docs/testing.md`, "The settings of a test host": it does not name the Google values of a test host.
- `ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs`: its summaries say "four limits". They are
  true for what that class proves, and the plan keeps the file unchanged.

The cross-phase defect list `.planning/WINDOWS.md` was not written: it is a shared file of the orchestrator.

## Issues Encountered

- The first run of the new test class did not build: `IDE0005`, an unused `using Microsoft.AspNetCore.Hosting`
  (`UseSetting` is a member of the builder's interface). The line was removed before the RED run that is recorded.
- The machine has no Python, so the files were edited one change at a time.

## Known Stubs

None.

## For the owner

- When the Google client exists, give the host its two values through the environment variables
  `Google__ClientId` and `Google__ClientSecret`. Never put them into a settings file. User secrets work only after
  the host project gets a user secrets id; say so if that is wanted.
- The numbers of the three limits (20, 20 and 5 in ten minutes) and the two lifetimes (ten and fifteen minutes) are
  the run's defaults and plain configuration.
- A backend that listens on another port than 5080 on a local run needs `Google__Authority` for that run.

## Notes for later plans

- **Plans 01, 06, 08 (options).** The keys are exactly `Google:Provider`, `Google:Authority`, `Google:ClientId`,
  `Google:ClientSecret`, `Google:FlowLifetime`, `Google:SignUpLifetime`. A test host in Development has
  `Provider` = `StandIn`, `Authority` = `http://localhost/dev/google-stand-in` and the stand-in's client values of
  the Development file. A test host in Production or Staging has `Provider` = `Google`, the authority
  `https://accounts.google.com` and the test client values, so the start rules of plan 08 let it start.
- **Plan 08.** `HostProcessTests` starts the real program in Production and gets no value from the factory: it needs
  `Google__ClientId` and `Google__ClientSecret` when the start rules arrive.
- **Plans 09, 11, 13.** Take the policies by `GoogleStartLimitPolicy.Name`, `GoogleCallbackLimitPolicy.Name` and
  `GoogleSignUpLimitPolicy.Name`. Each is a plain copy of `SignUpLimitPolicy`; plan 11 gives the callback its own
  refusal. A test of a limit lowers `RateLimits:Google…:PermitLimit` with `UseSetting` on its own host.
- **Plans 14, 16, 19.** The browser tests' backend needs no further setting.
- **Plan 20.** The four places listed above still count four limits, and the API document's sentence "No route
  takes one yet" becomes untrue when the routes exist.
- `RateLimitTests._permitLimitKeys` names the four account limits only; `RouteWithoutAPolicy_ManyCalls_IsNeverLimited`
  therefore lowers four of the seven.

## User Setup Required

None for this plan. The Google client is the owner's item above.

## Next Phase Readiness

The settings, the limits and the test hosts are ready for the stand-in (plan 01), the client (plan 06), the start
rules (plan 08) and the routes (plans 09, 11, 13). No blocker.

## Self-Check: PASSED

- The four created files exist.
- The five commits `a7e6a91`, `88ce2b3`, `08b3d77`, `a81a9e0` and `c90bdda` are ancestors of `HEAD`.
- No stub pattern in the changed files.

---
*Phase: 03-google-sign-in*
*Completed: 2026-12-31*
