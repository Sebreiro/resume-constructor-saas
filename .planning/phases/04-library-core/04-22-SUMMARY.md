---
phase: 04-library-core
plan: 22
subsystem: api
tags: [dotnet, aspnet-core, rate-limiting, endpoint-filter, settings]
status: complete

# Dependency graph
requires:
  - phase: 02-accounts
    provides: "RateLimitOptions with its check at the start, RateLimitRejection and the session with the account id"
  - phase: 04-library-core
    provides: "plan 08: the documents setting in appsettings.json; plan 09: the tables a change writes to"
provides:
  - "LibraryChangeLimit: an endpoint filter that counts the library changes of one account"
  - "LibraryChangeCount: the one count of the host, a fixed window for each account"
  - "The setting RateLimits:LibraryChange, 600 in ten minutes, checked when the host starts and lifted in every test host and in the host of the browser tests"
  - "LibraryChangeLimitTests: the start checks, and the limit over HTTP on routes that exist only in the tests"
affects: [04-13, 04-14, 04-16, 04-21, 04-23]

# Actuals - chars/4 over the realized diff (52,898 characters of git diff base..HEAD)
actuals:
  tokens: 13224
  tasks: 2
  commits: 3
plan_head_before: 4c6f8735fe0b530a54546a03fc089b21ad762a06
plan_head_after: 110900a813760fe216c9c4f1992b7081d4442c5c

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "An endpoint filter keeps no state, because the framework makes it anew for each request; what has to last is a singleton it takes through its constructor"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/LibraryChangeLimit.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/LibraryChangeCount.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitRejection.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs
    - src/frontend/user-app/playwright.config.ts
    - src/backend/docs/code-architecture.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - docs/architecture/decisions/0004-error-codes-and-request-protection.md

key-decisions:
  - "The count of library changes is a class of its own, LibraryChangeCount, registered once for the host; the filter LibraryChangeLimit only asks it"
  - "A request that reaches the filter takes a permit also when a value of it is missing (an empty body, null, an id that is no id); only a body that cannot be read takes none"

patterns-established:
  - "A limit per account is an endpoint filter on the group of the routes, never a policy of the rate limiter"

requirements-completed: [LIB-01, LIB-03, ACCT-07]

coverage:
  - id: D1
    description: "The host holds 600 library changes in ten minutes for an account and does not start when the number or the window is zero"
    requirement: LIB-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs#CreateClient_LibraryChangePermitZero_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs#CreateClient_LibraryChangeWindowZero_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_AnyEnvironment_HoldsTheLimitOfLibraryChanges"
        status: pass
    human_judgment: false
  - id: D2
    description: "Changes are counted per account: two accounts from one address count apart, two clients and two routes of one account share one count, and a change over the limit answers 429 with RateLimited and Retry-After"
    requirement: ACCT-07
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs#LimitedRoute_TwoAccountsFromOneAddress_CountApart"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/LibraryChangeLimitTests.cs#LimitedRoutes_OneAccountFromTwoClients_ShareOneCount"
        status: pass
    human_judgment: false
  - id: D3
    description: "The limits per client address are as before, and every test host lifts the new limit"
    verification:
      - kind: integration
        ref: "RateLimitTests, GoogleLimitTests, GoogleLimitSettingsTests and HostSettingsTests#Services_AnyFactory_UseTheTestValues"
        status: pass
    human_judgment: false
  - id: D4
    description: "The documents say which limit counts what, what takes no permit and why this limit stands at the endpoint"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release"
        status: pass
    human_judgment: false

# Metrics
duration: 8min
completed: 2027-01-01
---

# Phase 4 Plan 22: The limit of library changes Summary

**An endpoint filter that allows one account 600 library changes in ten minutes, with one count for the whole host, and a host that does not start when the setting is zero or missing**

## Performance

- **Duration:** about 8 min
- **Completed:** 2027-01-01
- **Tasks:** 2
- **Files:** 15 (3 created, 12 changed)

## Accomplishments

- `LibraryChangeLimit` counts the changes of the account of the session, after authorization. The routes it stands
  on share one count, and so do all clients of the account. No change is counted for another account.
- A change over the limit gets the answer of every other limit, written by `RateLimitRejection`.
- `RateLimits:LibraryChange` is the eighth entry of the section, is checked at the start like the others, and is
  lifted in every test host and in the host of the browser tests.
- `UseApi` is unchanged: the order of the pipeline and the limits per client address are as before.
- The tests prove the filter over HTTP already, on routes that exist only in the tests.

## Task Commits

1. **Task 1: the limit, its settings and its tests** - `7e8920e` (feat), `c5e9011` (test)
2. **Task 2: the documents of the limits** - `110900a` (docs)

## Checks

| Check | Result |
|-------|--------|
| Build of the solution, Release | 0 warnings, 0 errors |
| `LibraryChangeLimitTests`, `HostSettingsTests`, `RateLimitTests`, `GoogleLimitTests`, `GoogleLimitSettingsTests` | 57 passed |
| `LibraryChangeLimitTests` after its last edit | 14 passed |
| ArchitectureTests project after the last edit | 35 passed |
| Type check of the app; eslint and the formatter on `playwright.config.ts`; the duplication check | passed |
| `grep -c "seven entries" src/backend/docs/code-architecture.md` | 0 |
| Proof of the tests: the count registered anew for each request and the start check taken away | 12 of 13 tests failed; both put back |

The component suite of the app was not run: the only file of the app that changed is the configuration of the
browser tests, which no component test reads. No browser test was run, as the plan says.

## What takes a permit

| Request | Answer | Takes a permit |
|---------|--------|----------------|
| Without the request header | 400 | No |
| Without a session | 401 | No |
| Broken JSON, or a value of the wrong type | 400 | No |
| A body of another media type | 415 | No |
| An empty body, or the JSON value `null` | 400 | Yes |
| An id in the path that is no id | 400 | Yes |
| A change that the endpoint refuses | as the endpoint says | Yes |

Each row is a test. The plan said that a body that is no readable JSON takes no permit, which is right; the other
failures of the binding do run the filter, as the check of the plans supposed. The document says both.

## Decisions Made

- The count is its own class. See the first deviation.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The count does not live in the filter**
- **Found during:** Task 1
- **Issue:** The plan registers `LibraryChangeLimit` itself as the one instance. `AddEndpointFilter<T>()` does not
  take the filter from the services: it makes one anew for each request, so a count inside it would start at zero
  each time and never refuse anything. Taking the registered instance by hand needs `IServiceProvider`, which is
  banned outside the host.
- **Fix:** `LibraryChangeCount` holds the count, is registered once and is disposed by the host; the filter takes it
  through its constructor.
- **Files:** `Protection/LibraryChangeCount.cs`, a new file that the plan does not list
- **Verification:** with the count made anew for each request, the tests of the limit fail
- **Committed in:** `7e8920e`

**2. [Rule 2 - Missing proof] Tests of the filter over HTTP**
- **Found during:** Task 1
- **Issue:** The plan leaves every test over HTTP to plan 13, so the filter would have been merged unproved, and the
  document may state only what a test shows.
- **Fix:** seven more test methods in `LibraryChangeLimitTests`, on routes of the test class.
- **Committed in:** `7e8920e`, `c5e9011`

**Total deviations:** 2 (one bug of the design, one missing proof). **Impact:** plan 13 uses the filter as planned.

## Issues Encountered

- The comments of `RateLimitEntryOptions.cs` still say "how many requests one client address may send", which is not
  true for the entry `LibraryChange`. The file is not in the list of this plan, so it was left: a fix for plan 21.

## Known Stubs

None. No route of the product takes the filter yet; plan 13 puts it on its group.

## For the owner

Nothing to do. The number is a setting, `RateLimits:LibraryChange`.

## Next Phase Readiness

- Plan 13: `changes.AddEndpointFilter<LibraryChangeLimit>()` on the group of the changing routes, and
  `.ProducesProblem(429)` there. Nothing else is to be registered. `LibraryChangeLimitTests` has helpers for a
  signed-in client and for the answer over the limit; the tests of `PutProfile` go beside the existing ones.
- Plan 13: the endpoint must still end a session whose principal names no account: the filter lets it pass.
- `testing.md` and the document of the test project do not name `LibraryChangeLimitTests` yet (plan 13).

---
*Phase: 04-library-core*
*Completed: 2027-01-01*

## Self-Check: PASSED
