---
phase: 02-accounts
plan: 02
subsystem: infra
tags: [configuration, appsettings, integration-tests, test-host, request-header, rate-limits, mail]

# Dependency graph
requires:
  - phase: 01-foundation
    provides: the host with its two settings files, ResumeApiFactory with UseSetting, HostProcessTests on the real process
provides:
  - The names and defaults of every setting of the phase, in appsettings.json and appsettings.Development.json
  - The contract constants ApiHeaders.Request (X-RC-Request) and ApiHeaders.RequestValue (1)
  - Test host defaults in ResumeApiFactory (mail folder, public address, low hash count, no mail interval, one-hour poll, high limits)
  - The request header on every client of the factory through ConfigureClient
  - The five local-only settings as environment variables of the real host in HostProcessTests
  - HostSettingsTests, the proof of the defaults and of the Development-only split
affects: [02-07, 02-08, 02-10, 02-13, 02-16, 02-18, 02-19, 02-20, 02-21, 02-24, 02-34, sessions, rate-limits, mail, identity]

# Actuals
actuals:
  tokens: 9188
  tasks: 2
  commits: 4
plan_head_before: 468c308d5231c3137d3a6ed65015d244fe934398
plan_head_after: 03e01ae17a3cb7996cc632edbc3f82ed5d7042b1

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A setting whose default is safe only on a local run has its default in appsettings.Development.json only"
    - "Test-only values reach a host only through UseSetting in ResumeApiFactory, never through a settings file"
    - "A settings test reads the files of the host project through a builder that is never built"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiHeaders.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.Development.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs

key-decisions:
  - "The sender of a test host is Resume Constructor with the address no-reply@app.test; the plan's table gave no test sender"
  - "The real host of HostProcessTests gets the public address https://app.test and a catcher folder in a temp folder that RunHostAsync makes"
  - "ResumeApiFactory.MailFolder is internal, as every other member of the internal factory is"
  - "The mail folder belongs to the factory: every host of one factory, also a derived host, writes into the same folder"

patterns-established:
  - "HostSettingsTests.SettingsOf(environment): read the settings of the host for a named environment without starting anything"
  - "ResumeApiFactory.UseTestSettings: the one place that holds the test values of a host; a derived host overrides one with UseSetting"

requirements-completed: [ACCT-01, ACCT-02, ACCT-03, ACCT-05]

coverage:
  - id: D1
    description: "Every setting of the phase has a name and a default; the session, account, document, rate limit and mail queue defaults are in appsettings.json for every environment"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_AnyEnvironment_HoldsTheAccountDefaults"
        status: pass
    human_judgment: false
  - id: D2
    description: "The public address, the mail adapter, the sender and the catcher folder have a default in the Development file only; a Production builder holds none of them"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_Production_HasNoDefaultForTheLocalOnlySettings"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_Development_NamesTheLocalValues"
        status: pass
    human_judgment: false
  - id: D3
    description: "The cookie setting is Always in the base file and SameAsRequest in the Development file only"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_Production_AlwaysSendsTheCookieOverHttpsOnly"
        status: pass
    human_judgment: false
  - id: D4
    description: "In both environments nine tenths of the sign-in window are longer than the lockout of an account"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_AnyEnvironment_SignInWindowOutlastsTheLockout"
        status: pass
    human_judgment: false
  - id: D5
    description: "Every test host gets its mail folder and the test values with UseSetting, in Development and in Production"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#Services_TwoFactories_HaveTheirOwnMailFolders"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#Services_AnyFactory_UseTheTestValues"
        status: pass
    human_judgment: false
  - id: D6
    description: "Every client of the factory sends the request header whose name and value are constants of the contract project"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateClient_AnyFactory_SendsTheRequestHeader"
        status: pass
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class \"*ContractTypeTests\""
        status: pass
    human_judgment: false
  - id: D7
    description: "The host process test still starts the real host in Production, with the five local-only settings given as environment variables"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs (both tests)"
        status: pass
    human_judgment: false
  - id: D8
    description: "On a test host the mail worker of the later plans runs no pass by time: the poll time of every test host is one hour"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#Services_AnyFactory_UseTheTestValues"
        status: pass
    human_judgment: true
    rationale: "The test proves the setting of one hour. That the worker runs no pass by time can be proved only when the worker exists; the plans that build it carry that proof."
  - id: D9
    description: "A test sets a host setting only with UseSetting, never with an environment variable of the test process or a second configuration source"
    verification: []
    human_judgment: true
    rationale: "The plan marks this prohibition as a judgment check: a reviewer reads ResumeApiFactory and the tests."

# Metrics
duration: 14min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 02: Settings and test host defaults Summary

**Every setting of the accounts phase named with its default in the two settings files, the request header
constants `X-RC-Request: 1` in the contract project, and a test factory that gives every host a mail folder, fast
hashing, no limits in the way and the header on every client**

## Performance

- **Duration:** 14 min
- **Started:** 2026-12-31T01:13:29Z
- **Completed:** 2026-12-31T01:27:57Z
- **Tasks:** 2
- **Files modified:** 7 (2 created, 5 changed)

## Accomplishments

- `appsettings.json` holds the defaults of every environment: `Session` (`CookieSecure` `Always`, `Lifetime`,
  `StampCheckInterval`), `Account` (eight members), `Documents` (two versions), `RateLimits` (four entries of 5 in
  ten minutes) and the four times of `Mail`.
- `appsettings.Development.json` alone holds `App:PublicAddress`, `Session:CookieSecure` `SameAsRequest`,
  `Mail:Adapter`, the sender and `MailCatcher:Folder`. A host outside Development has none of them.
- The host's `docs/README.md` has the section "Settings": one table with every setting, its default, its file and
  the project that reads it.
- `ApiHeaders` in the contract project names the request header and its value.
- `ResumeApiFactory` has `MailFolder`, sets twelve settings with `UseSetting` for every host in every environment,
  and adds the header to every client in `ConfigureClient`.
- `HostProcessTests.RunHostAsync` gives the real host the five local-only settings as environment variables of
  the child process.
- `HostSettingsTests` proves all of it with eight test methods (eleven results: three are theories over
  Development and Production).

## Task Commits

Each task was built test first, so each has two commits:

1. **Task 1: Name every setting of the phase and prove which defaults exist only in Development**
   - `a9f3c49` (test): the five failing tests of the settings files
   - `eea89c7` (feat): the settings in both files and the "Settings" section of the host's README
2. **Task 2: Test hosts get their mail folder, their settings and the request header**
   - `fcda79c` (test): the three failing tests, with `ApiHeaders` and the property `MailFolder` so that they compile
   - `03e01ae` (feat): the factory's settings and header, and the environment of the host process test

## TDD Gate Compliance

- **RED, task 1:** `CreateBuilder_Development_NamesTheLocalValues` failed on its planned assertion
  (`App:PublicAddress` should be `http://localhost:5173` but was null). Six of seven results failed, each on a
  setting that did not exist yet. `CreateBuilder_Production_HasNoDefaultForTheLocalOnlySettings` passed before the
  settings existed, as a proof of an absence does; it guards the split from now on. The JUnit report of the run
  was classified as valid RED evidence (`RED_EVIDENCE_OK`, target failed, exit code 2).
- **GREEN, task 1:** the same command passed with 7 of 7 results.
- **RED, task 2:** `Services_TwoFactories_HaveTheirOwnMailFolders` failed on its planned assertion (the host's
  `MailCatcher:Folder` was the Development default, not the folder of the factory). The other three new results
  failed on their planned assertions too: no header on the client, and the public address was not the test value
  in either environment. The report was classified as valid RED evidence (`RED_EVIDENCE_OK`, exit code 2).
- **GREEN, task 2:** the plan's command passed with 21 of 21 results.
- Both tasks have a `test(02-02)` commit followed by a `feat(02-02)` commit. No refactor commit was needed.

## Checks run

| Check | Result |
|-------|--------|
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*HostSettingsTests"` (task 1, after the settings) | passed, 7 of 7 |
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*HostSettingsTests" "*HostProcessTests" "*ServiceStatusEndpointTests"` (task 2 and the plan's verification) | passed, 21 of 21 |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*ContractTypeTests"` (acceptance criterion of task 2) | passed, 4 of 4 |
| The acceptance criteria that are facts of the files (keys of both JSON files, sections of the README, the two constants, the `UseSetting` calls, the five variables) | all passed, read from the files |

No full suite was run: not the whole integration tests, not the other architecture tests, no frontend check.

## Files Created/Modified

- `ResumeConstructor.Core.CompositionRoot/appsettings.json` - the defaults of every environment
- `ResumeConstructor.Core.CompositionRoot/appsettings.Development.json` - the defaults of the local run only
- `ResumeConstructor.Core.CompositionRoot/docs/README.md` - the section "Settings"
- `ResumeConstructor.Core.API.Abstractions/ApiHeaders.cs` - the name and the value of the request header
- `ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs` - the eight tests
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs` - `MailFolder`, the test values, the header
- `ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs` - five more environment variables of the child

All paths are under `src/backend/resume-constructor-core/`. No file outside the plan's list was changed.

## Decisions Made

- **Test sender.** The plan's table of test values names no sender. A test host gets the name `Resume Constructor`
  and the address `no-reply@app.test` (`.test` is a reserved name). Later tests read the sender from the settings.
- **Host process test.** One of its two tests has no temp folder, so `RunHostAsync` makes a temp folder of its own
  for the catcher folder and removes it after the run. The public address of that Production host is
  `https://app.test`.
- **`MailFolder` is internal.** The plan says "public property". The factory is an internal class and all its
  members are internal; the property follows them. Every test reaches it the same way.
- **The mail folder is per factory.** A derived host of a factory shares the folder of its factory, as the plan's
  action states ("the folder `mail` inside the temporary folder the factory already makes").
- **The README table has one row per rate limit entry**, with the sentence that each entry has `PermitLimit` and
  `Window`, instead of eight rows that differ only in the entry name.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The second RED commit holds two pieces of production surface**
- **Found during:** Task 2
- **Issue:** The new tests name `ApiHeaders.Request`, `ApiHeaders.RequestValue` and `factory.MailFolder`. Without
  them the test project does not compile, and a build failure is no valid RED.
- **Fix:** The `test` commit `fcda79c` holds `ApiHeaders.cs` and the property `MailFolder` beside the tests. The
  behaviour (the `UseSetting` calls, the header on the client, the variables of the child) is in the `feat` commit.
- **Files modified:** `ApiHeaders.cs`, `ResumeApiFactory.cs`
- **Verification:** the RED run compiled and failed on four planned assertions
- **Committed in:** `fcda79c`

### Additions inside the plan's files

- `HostSettingsTests` asserts more than the behaviour list names: the four times of `Mail` in the defaults test,
  that the sections `App` and `MailCatcher` do not exist in Production, that the sender is not blank in
  Development, that the catcher folder resolves to `.local/mail` under the repository root, and the adapter and
  the sender of a test host. `Services_AnyFactory_UseTheTestValues` is a theory over Development and Production,
  because the test values matter most where no settings file gives them.

---

**Total deviations:** 1 auto-fixed (1 blocking), plus stronger assertions in the planned tests.
**Impact on plan:** None on scope. Every artifact, name and value of the plan is as written.

## Issues Encountered

- Two code rules stopped the first builds of the tests and were fixed in the test code: `CA1859` (a helper took
  `IConfiguration` where the concrete `ConfigurationManager` was known) and `MA0002` (a string comparison without
  a comparer). No rule was changed.
- The report options of the test runner are `--report-xunit-junit` and `--report-xunit-junit-filename`; the first
  try with other option names ended with exit code 5 before any test ran.
- The run brief says to shut the build servers down at the end, and the note of the caller for this run says never
  to do that while other worktrees build. The note was followed: no build server was shut down, and no process was
  left running by this plan.

## Follow-ups for later plans

Docs outside this plan's file list now lag behind and were left as they are:

- `src/backend/docs/testing.md` and `ResumeConstructor.Core.IntegrationTests/docs/README.md` list the test folders
  and do not name `Hosting/` yet.
- `ResumeConstructor.Core.API.Abstractions/docs/README.md` names "the route constants" and not the header
  constants.
- The first sentence of the new "Settings" section says the readers do not exist yet. It has to change when the
  last reader is built.

## For the owner

- The numbers of the four rate limits (5 in ten minutes each) and the sender of the local run (`Resume Constructor`,
  `no-reply@resume-constructor.localhost`) are choices of the plan. Change the values in the settings files at any
  time. One bound holds, and a test holds it: nine tenths of the sign-in window must be longer than the lockout.
- The sign-in limit hides a locked account from one client address only for five wrong passwords in a row. A
  client that spreads its tries over more than four minutes can still tell a locked account (`429`) from an
  unknown address (`401`) after its limit has freed a try. Row 39 of `.planning/QUESTIONS.md` says more.
- "Stay signed in" is 30 days (`Session:Lifetime`), and the two documents have the version `2026-12-draft`. Both
  are settings.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Later plans bind the sections named here: `App`, `Session`, `Account`, `Documents`, `RateLimits`, `Mail` and
  `MailCatcher`. Each adds its own start refusal with a test.
- Every test host is ready for them: `ResumeApiFactory.MailFolder`, a public address `http://app.test`, 1000 hash
  iterations, no mail interval, a poll time of one hour and a permit limit of 100000 for each of the four limits.
- A test class that needs delivery by time sets `Mail:PollInterval` to 100 ms on its own host with `UseSetting`.
- No blocker.

## Self-Check: PASSED

- Created files exist: `ApiHeaders.cs`, `HostSettingsTests.cs`, this summary.
- Commits exist on this branch: `a9f3c49`, `eea89c7`, `fcda79c`, `03e01ae` (4 commits measured from the recorded
  base `468c308`).
- The working tree was clean after the last task commit.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
