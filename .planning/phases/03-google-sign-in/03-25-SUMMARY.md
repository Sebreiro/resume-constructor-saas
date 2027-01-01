---
phase: 03-google-sign-in
plan: 25
subsystem: auth
tags: [google, user-secrets, configuration, test-host, playwright, docs, dotnet]

# Dependency graph
requires:
  - phase: 03-google-sign-in (plan 04)
    provides: The settings section Google in the two settings files, and the Google values the test factory and the browser tests' backend already set
  - phase: 03-google-sign-in (plan 06)
    provides: The in-process handler of the identity adapter's HTTP client, so no call of a test host leaves the process
  - phase: 03-google-sign-in (plan 08)
    provides: The start rules of the section Google (client id and secret required, https authority and no stand-in outside Development)
  - phase: 03-google-sign-in (plan 10)
    provides: The privacy version of the tests, which the host settings tests read
provides:
  - The user secrets id resume-constructor-core-host of the host project, so a Development host reads the user secrets of its machine
  - A test factory that sets Google:Provider, Google:Authority, Google:ClientId and Google:ClientSecret on every test host, in every environment
  - A browser test backend that gets the stand-in's provider, authority, client id and client secret as environment variables
  - The part "Google sign-in" of the root README: the stand-in, the client to make at Google, the redirect address, the two ways to give the values, and the four settings of a local run against Google
affects: [03-11, 03-12, 03-14, 03-16, 03-20, 03-23, 03-24, deployment-settings, phase-34]

actuals:
  tokens: 7135
  tasks: 2
  commits: 3
plan_head_before: f244f44b62048a18f604bcb5afc39e010be29303
plan_head_after: 3401b9936e95b24d1c1f0d8919d497ac3cbdf41d

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A test host sets every setting that a developer may keep on the machine: the factory gives the whole group, not only the part a settings file lacks"
    - "Proof of where a setting comes from: find the last configuration source that holds the key, and compare it with the source of a value only the factory can give (its mail folder)"
    - "A settings file is proved as committed by reading that one file alone, not through a host builder that also reads the machine"

key-files:
  created: []
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs
    - src/frontend/user-app/playwright.config.ts
    - README.md

key-decisions:
  - "The user secrets id is resume-constructor-core-host, a property of the host project; no package was added and no lock file changed"
  - "The test factory sets all four Google values in every environment: the stand-in's values in Development, Google with test client values elsewhere; the effective values of every test host stay what they were"
  - "A local run against Google needs four settings (provider, authority, client id, client secret), because the Development file pins the first two to the stand-in; the README says so instead of 'nothing else changes'"
  - "No test writes into the user secrets folder of the machine; one test pins the id in the project file and in the built host"

patterns-established:
  - "HostSettingsTests.WinningSourceOf: the configuration source a host really uses for a key"
  - "The settings of a ResumeApiFactory reach the host as its last configuration source (command-line arguments), so they win over user secrets and environment variables"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The host project declares the user secrets id resume-constructor-core-host and the built host carries it"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#HostProject_AsCommitted_DeclaresTheUserSecretsId"
        status: pass
    human_judgment: false
  - id: D2
    description: "A test host takes the provider, the authority, the client id and the client secret of Google from the settings of its factory, in Development and outside it"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#TestHost_Development_TakesEveryGoogleValueFromItsOwnSettings"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#TestHost_OtherEnvironment_TakesEveryGoogleValueFromItsOwnSettings"
        status: pass
    human_judgment: false
  - id: D3
    description: "No settings file of the host but the Development one holds a client id or a client secret of Google, and that one holds the stand-in's fixed values"
    requirement: "ACCT-06"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#SettingsFiles_OfTheHost_HoldNoGoogleClientIdOrSecretOutsideDevelopment"
        status: pass
    human_judgment: false
  - id: D4
    description: "The backend of a browser test run gets the stand-in's provider, authority, client id and client secret as environment variables"
    requirement: "ACCT-06"
    verification:
      - kind: other
        ref: "pnpm run typecheck; pnpm exec eslint --max-warnings 0 playwright.config.ts"
        status: pass
    human_judgment: true
    rationale: "The type check and the lint prove only that the file is well formed. No browser test was run in this plan (the ports belong to another plan of the wave), and no check proves that the run's backend ignores a user secret of the machine."
  - id: D5
    description: "The root README says how the real Google values are given, which redirect address to register, and what a local run against Google needs; the host's document names the user secrets id"
    requirement: "ACCT-06"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation"
        status: pass
    human_judgment: true
    rationale: "The documentation tests check links and the docs tree, not whether the text is right and clear for the owner."

# Metrics
duration: 11min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 25: The real Google values and test hosts that ignore the machine Summary

**The host reads user secrets in Development under the id `resume-constructor-core-host`, every test host and the browser tests' backend set all four Google values themselves, and the root README says how the owner gives the real client values**

## Performance

- **Duration:** 11 min
- **Started:** 2027-01-01T01:04:46Z
- **Completed:** 2027-01-01T01:15:29Z
- **Tasks:** 2
- **Files modified:** 6

## Accomplishments

- The host project declares `UserSecretsId` = `resume-constructor-core-host`. The build writes the id into the host assembly, which is where the framework reads it, so a host in Development reads the user secrets of its machine. No package was added; the locked restore passes and no lock file changed.
- `ResumeApiFactory` sets `Google:Provider`, `Google:Authority`, `Google:ClientId` and `Google:ClientSecret` on every host, in every environment. In Development they are the stand-in's values, elsewhere Google with the test client values. The effective values of every test host are what they were before; only their source changed.
- `playwright.config.ts` gives the backend of a run `Google__Provider`, `Google__ClientId` and `Google__ClientSecret` with the stand-in's values beside `Google__Authority`, and its comment says why.
- Four new tests in `HostSettingsTests` prove the id, the files and the source of the four values of a test host.
- The root README has a part "Google sign-in" and a sixth step in "Walk the account flow". The host's document names the id and says that the tests set their Google values themselves.

## Task Commits

1. **Task 1 (RED): failing tests** - `be68c20` (test)
2. **Task 1 (GREEN): the id, the factory, the browser tests' backend** - `77239de` (feat)
3. **Task 2: the root README and the host's document** - `3401b99` (docs)

## TDD record of task 1

- **RED.** `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --no-build --filter-class "*HostSettingsTests"` with a JUnit report: 18 tests, 15 passed, 3 failed, exit code 2. The three failures were the three target tests, each on its own assertion:
  - `HostProject_AsCommitted_DeclaresTheUserSecretsId`: the project file held no `UserSecretsId` element ("should have single item but had 0 items").
  - `TestHost_Development_TakesEveryGoogleValueFromItsOwnSettings`: `Google:Provider` came from the file `appsettings.Development.json`, not from the source of the factory's settings.
  - `TestHost_OtherEnvironment_TakesEveryGoogleValueFromItsOwnSettings`: `Google:Provider` came from the file `appsettings.json`.
  The evidence check answered `RED_EVIDENCE_OK` for each of the three. Semantic assessment: each target ran and failed on the planned assertion; there was no build, load or fixture fault.
- **Not RED, and said openly:** the fourth test, `SettingsFiles_OfTheHost_HoldNoGoogleClientIdOrSecretOutsideDevelopment`, passed from its first run. It pins a state the settings files already had (plan 04), so that a later change cannot put a client value into a settings file unseen. It was never seen failing.
- **GREEN.** After the change: `HostSettingsTests`, `GoogleStartRuleTests` and `StandInProviderTests` together, 64 tests, 64 passed.
- **REFACTOR.** None.

## Checks run

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` (also once with `--force`) | passed, no lock file changed |
| `dotnet build ResumeConstructor.Core.slnx -c Release --no-restore` | 0 warnings, 0 errors |
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*HostSettingsTests" "*GoogleStartRuleTests" "*StandInProviderTests"` | 64 of 64 passed |
| `pnpm run typecheck` | passed |
| `pnpm exec eslint --max-warnings 0 playwright.config.ts` | passed |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation` | 7 of 7 passed |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release` (whole project, after the last edit) | 35 of 35 passed |

Not run, by the rules of the run: the whole backend test suite, `pnpm check`, and every browser test. The Google tests outside the three classes above were not run either; they use the same values as before.

## Files Created/Modified

- `src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj` - the `UserSecretsId` property with a comment
- `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs` - all four Google values in every environment, and the corrected summary comment
- `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs` - four tests and two helpers
- `src/frontend/user-app/playwright.config.ts` - three more environment variables of the backend, and the reason in the comment
- `README.md` - the part "Google sign-in", step 6 of the account walk, the row `/sign-up/google`, and the second forwarded path
- `src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md` - the user secrets id, the four settings of a local run against Google, and the sentence on the tests

## Decisions Made

- The proof of the source does not name a type of the framework as the expected one. It finds the source that gives the factory's own mail folder, and asks that each Google key comes from that same source, which must be neither a file source nor the environment variables. On this framework version that source is the command line: the factory hands its settings to the host as arguments, the last source a host reads.
- The test of the id reads both the project file and the attribute of the built host assembly. The second is what the framework reads, so it proves that the property takes effect without a package.
- The settings files are read one by one, as committed. A host builder would also read the environment variables of the machine, and the proof must not depend on them.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The test name of the plan has two parts**
- **Found during:** Task 1
- **Issue:** The plan names the test `HostProject_DeclaresTheUserSecretsId`. The test-name rule (`TestNameTests`) asks for exactly three parts, so that name would fail the architecture tests.
- **Fix:** The test is named `HostProject_AsCommitted_DeclaresTheUserSecretsId`.
- **Files modified:** `HostSettingsTests.cs`
- **Verification:** the whole ArchitectureTests project passes (35 of 35)
- **Committed in:** `be68c20`

**2. [Correction given with the task] A local run against Google needs four settings, not two**
- **Found during:** Task 2
- **Issue:** The plan, and the context file, say that a developer sets the provider and the two client values "and nothing else changes". Since plan 08 that is not true: the Development file pins `Google:Authority` to the stand-in.
- **Fix:** The README and the host's document say that such a run is given `Google:Provider` = `Google`, `Google:Authority` = `https://accounts.google.com` and the two client values, and why.
- **Consequence:** the second must-have truth of the plan does not hold as written; the corrected sentence holds.
- **Committed in:** `3401b99`

**3. [Scope note] Two more corrections in the root README, a file of this plan**
- The sentence that named `/api/` as the one forwarded path now also names `/dev/google-stand-in/` (it was on the list of lagging docs).
- The table of the account pages got the row `/sign-up/google`.
- **Committed in:** `3401b99`

---

**Total deviations:** 1 auto-fixed (blocking), 1 correction given with the task, 1 scope note.
**Impact on plan:** none on the scope. No file outside the plan's list was changed.

## Issues Encountered

None.

## Open points, stated plainly

- **The README describes the end of the phase, not this commit.** Step 6 of the account walk uses "Continue with Google" (plan 12, this wave), the callback (plan 11, this wave) and the page `/sign-up/google` (plans 13 and 16, later waves). The walk was not done in a browser here. Plan 20 reads the README against the finished phase.
- **Nothing here was tried against Google.** The README's facts about the Google client (the type, the scopes, the secret shown once, the exact match of the redirect address) come from the research of the phase, which cites Google's documents. The proof on the real address is Phase 34.
- **The two commands of the README were not run with values.** Only `dotnet user-secrets list` was run for the host project, with its output thrown away, to see that the tool finds the id; it ended with exit code 0. Nothing was written into the user secrets of this machine.
- **Two client values alone, in the user secrets, do not reach Google.** With only `Google:ClientId` and `Google:ClientSecret` set, a local run still uses the stand-in, now with the real values as the stand-in's client values. It works and sends nothing out of the process, but it is not what the developer meant. The README says that four settings are needed.
- **Older tests of `HostSettingsTests` still read the machine's environment.** `CreateBuilder_Production_HasNoDefaultForTheLocalOnlySettings` and `CreateBuilder_Development_NamesTheLocalValues` read the settings through a host builder, which also reads environment variables. On a machine where `Google__ClientId` is set for every process they fail. They call nothing, so no test reaches Google through them, and the plan asked to leave the existing tests unchanged. The new file test does not have this weakness. It is a candidate for the code review.
- **`HostProcessTests`** starts the real program in Production, where user secrets are not read, and passes its own client values as environment variables. It does not set the provider or the authority; in Production both come from the base file unless the machine sets them.

## For the owner

- Make the Google OAuth client: type "web application", scopes `openid` and `email`. Store the client secret when Google shows it; it is shown once.
- Register one redirect address per environment: `<public address>/api/account/google/callback`; for the local run `http://localhost:5173/api/account/google/callback`.
- Give the two values as the root README says, part "Google sign-in": the environment variables `Google__ClientId` and `Google__ClientSecret`, or in Development the user secrets of the host project. `.planning/QUESTIONS.md`, entry 63.
- Until then every local run and every test uses the stand-in, and a host outside Development does not start.

## User Setup Required

None for the local run and the tests. The Google client above is needed only for a host outside Development or for a local run against Google.

## Notes for later plans

- A test that needs another Google value still sets it with `UseSetting` on its own host; that replaces the factory's value, because both travel the same way.
- Do not give a test host a Google value through another mechanism (an in-memory source added to the app configuration, an environment variable): it would lose against the factory's value.
- Lagging docs outside this plan's files, for plan 20: `src/backend/docs/testing.md`, "The settings of a test host", does not name the four Google values or that they win over user secrets; the IntegrationTests document says that `HostSettingsTests` prove "the defaults of the settings files and the values of every test host" and does not name the user secrets id or the source proof; the frontend app's document does not say that the browser tests' backend gets the stand-in's provider and client values.

## Next Phase Readiness

- The way for the real values exists and is documented; the tests are closed against a developer's own values.
- Open for the phase: the browser tests have not run with the three new environment variables; the plan that owns the browser ports runs them.

## Self-Check: PASSED

- The six modified files exist and are committed.
- The commits `be68c20`, `77239de` and `3401b99` are ancestors of HEAD; the commit count of the plan was measured as 3.
- RED came before GREEN: the `test(03-25)` commit is the parent of the `feat(03-25)` commit.

---
*Phase: 03-google-sign-in*
*Completed: 2027-01-01*
