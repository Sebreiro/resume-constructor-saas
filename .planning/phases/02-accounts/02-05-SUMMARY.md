---
phase: 02-accounts
plan: 05
subsystem: auth
tags: [aspnet-identity, efcore, sqlite, minimal-api, openapi, timeprovider, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 01: the table account, the entity Account, Identity's user manager with EF Core stores in AddDal, the scoped ResumeDbContext"
  - phase: 02-accounts
    provides: "Plan 02: the test values of the settings in ResumeApiFactory and the request header on every client"
provides:
  - "POST /api/account/sign-up (operation signUp, tag account): answers 204 and stores one account"
  - "The account port IAccountStore.CreateAsync with NewAccountDto in DAL.Abstractions, and its adapter AccountStore on Identity's user manager, registered scoped in AddDal"
  - "The use case ISignUpService.SignUpAsync with SignUpCommandDto, and SignUpService, registered scoped"
  - "The registration seams AccountRegistration.AddAccount (Application) and AccountEndpoints.MapAccount (API)"
  - "TimeProvider.System registered once, with TryAddSingleton, in ApplicationRegistration.AddApplication"
  - "The nine route constants of /api/account/ in ApiRoutes, and SignUpRequestDto with its final six members"
  - "The test helpers TestClock (Advance) and TestAccounts (Password, Language, DocumentVersion, ValidSignUp, SignUpAsync, AddStoredAsync)"
affects: [02-07, 02-09, 02-11, 02-13, 02-16, 02-17, 02-18, 02-21, phase-03-google-sign-in]

actuals:
  tokens: 9880
  tasks: 2
  commits: 3
plan_head_before: 818e78510261d04033a5ffbc05238158189ba8f2
plan_head_after: 065da9ef3fc78c3f5b2055d58b8ad7333055abb8

tech-stack:
  added: []
  patterns:
    - "A route has an internal static class with Map(IEndpointRouteBuilder) and HandleAsync; a feature has one MapXxx method that UseApi calls"
    - "A feature of Application has an internal AddXxx method that AddApplication calls"
    - "An account use case and the account adapter are scoped, because Identity's user manager is scoped"
    - "A use case reads the clock once and makes the id and the creation time from that one value"
    - "A test names the account entity through the alias StoredAccount, because the test folder Account makes a namespace of the same name"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/IAccountStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/NewAccountDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/ISignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/SignUpCommandDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/SignUpRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/SignUpEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignUpTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/StoredAccountTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/TestClock.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/TestAccounts.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ApplicationRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs

key-decisions:
  - "The adapter answers false when any error code of Identity is DuplicateEmail or DuplicateUserName, and throws for every other failure with the codes only"
  - "The tag account is one constant of AccountEndpoints, shared by every account route; the operation name is a constant of its route class"
  - "The 204 answer is declared by the typed result of the handler, not by a second Produces call"
  - "The stored account of the tests has LockoutEnabled true, as Identity sets it for a new account, so it differs from a signed-up account only in what the helper names"
  - "TestClock keeps its time as UTC ticks behind Interlocked, because the host reads it on other threads than the test that moves it"

patterns-established:
  - "Route class: Map plus HandleAsync, the request mapped to the command by a constructor call, a typed result"
  - "Account tests start from TestAccounts: SignUpAsync through the route, AddStoredAsync as a row without a request"

requirements-completed: [ACCT-01]

coverage:
  - id: D1
    description: "POST /api/account/sign-up answers 204 and stores one account through Identity's user manager inside DAL: a hash and nowhere the password, the upper-case normalized address, the language of the request, an unverified address, and a version 7 id and a creation time from the injected clock"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpTests.cs#PostSignUp_NewAddress_StoresOneAccountWithAHashedPassword"
        status: pass
    human_judgment: false
  - id: D2
    description: "One address has one account in any letter case: a second sign-up, and a sign-up for the address of a stored account, answer 204 and store no second account"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpTests.cs#PostSignUp_SameAddressInAnotherCase_KeepsOneAccount"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/StoredAccountTests.cs#PostSignUp_AddressOfAStoredAccount_KeepsOneAccount"
        status: pass
    human_judgment: false
  - id: D3
    description: "The account port of DAL.Abstractions names no Identity type and no EF Core type"
    requirement: ACCT-01
    verification:
      - kind: other
        ref: "grep -c 'Microsoft.AspNetCore.Identity\\|Microsoft.EntityFrameworkCore' IAccountStore.cs NewAccountDto.cs: 0 and 0; the project has no package and no project reference, so the build fails on such a name"
        status: pass
    human_judgment: false
  - id: D4
    description: "A test can put one account into its host's database without a route or a port: TestAccounts.AddStoredAsync adds the row through a context and returns its id"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/StoredAccountTests.cs#AddStoredAsync_NewAddress_AddsOneAccountRowAndReturnsItsId"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/StoredAccountTests.cs#AddStoredAsync_TwoAddresses_AddsTwoRowsWithDifferentIds"
        status: pass
    human_judgment: false
  - id: D5
    description: "The sign-up route is published with the operation name signUp, the tag account, a required body SignUpRequestDto with six required members, the answer 204 and ProblemDetails for 500, and with no text"
    requirement: ACCT-01
    verification:
      - kind: other
        ref: "The built host started on a spare port in Development; paths['/api/account/sign-up'] and components.schemas.SignUpRequestDto read from /openapi/v1.json"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs (12 of 13 pass; the committed copy test fails as the plan declares until plan 09)"
        status: pass
    human_judgment: false
  - id: D6
    description: "The system clock is registered once, in the registration of Application, and a test host replaces it with a clock of its own"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpTests.cs#PostSignUp_NewAddress_StoresOneAccountWithAHashedPassword (CreatedAt and the time in the id equal the test clock)"
        status: pass
    human_judgment: false

duration: 13min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 05: Sign-up stores an account through every backend layer Summary

**`POST /api/account/sign-up` reaches a scoped use case of Application, which makes a version 7 id from the injected clock and asks the account port of `DAL.Abstractions`; the adapter in DAL creates the account through Identity's user manager in the table `account`. The tests get a clock of their own and two ways to an account: through the route, and as a stored row.**

## Performance

- **Duration:** 13 min
- **Started:** 2026-12-31T01:43:53Z
- **Completed:** 2026-12-31T01:57:47Z
- **Tasks:** 2
- **Files modified:** 18 (14 created, 4 changed)

## Accomplishments

- The tracer path works end-to-end: the route, the use case, the port, the adapter, Identity and the migrated table. The answer is `204` with no body, for a new address and for a known one.
- The stored account has Identity's password hash and nowhere the password, the upper-case normalized address, the language of the request and an unverified address. Its id is a version 7 Guid of the clock, and `created_at` is the same clock value.
- `IAccountStore` and `NewAccountDto` name no Identity type and no EF Core type. `AccountStore` answers `false` for an address that already has an account and throws, with Identity's error codes and never the address, for any other failure.
- `ApplicationRegistration.AddApplication` adds `TimeProvider.System` with `TryAddSingleton`: the one place of the product that names the system clock, as the Time section of the code architecture doc already says.
- `ApiRoutes` has the nine route constants of `/api/account/`. `SignUpRequestDto` has its final six members, so the published shape of the route does not change later.
- `TestClock` and `TestAccounts` are ready for every later account test. `AddStoredAsync` adds one row through a context of the host and calls no route, no port and no use case.

## Task Commits

Each task was committed atomically:

1. **Task 1: End-to-end "sign up stores an account through Identity in DAL"** - `6f4a62e` (feat)
2. **Task 2: A stored account for the tests that call no route** - `d3751c6` (test, the failing tests) and `065da9e` (feat, the helper)

## TDD record

**Task 1 (tracer, tests first).** `SignUpTests`, `TestClock` and `TestAccounts` were written with only the contract they compile against (the route constants and `SignUpRequestDto`). Both tests ran and failed on `response.StatusCode should be NoContent but was NotFound`. After the path was wired both passed. One commit, as a tracer task has.

**Task 2 (RED, GREEN).**

- RED: `StoredAccountTests` (three tests) with `AddStoredAsync` as a signature that stored nothing and returned the empty Guid, so the test assembly compiled. Command: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*StoredAccountTests" --report-xunit-junit --report-xunit-junit-filename red-task2.junit.xml --results-directory <the ignored evidence folder of the worktree>`, exit code 2, 3 failed and 0 passed. The evidence check on the JUnit report answered `RED_EVIDENCE_OK` (`target_test_failed`).
- Semantic assessment: valid RED. All three tests ran and failed with `ShouldAssertException` on the planned assertions: "should have single item but had 0 items", the two returned ids were equal, and the one row after the sign-up did not have the returned id. No build, load or fixture fault.
- GREEN: the helper was written; `StoredAccountTests` (3) and `SignUpTests` (2) passed.
- REFACTOR: none. The two test classes each keep a small private reader of the table; the plan fixes the members of `TestAccounts`, so the reader was not moved there.

## Files Created/Modified

- `ResumeConstructor.Core.DAL.Abstractions/Account/IAccountStore.cs`, `NewAccountDto.cs` - the account port and its DTO
- `ResumeConstructor.Core.DAL/Accounts/AccountStore.cs` - the adapter on `UserManager<Account>`
- `ResumeConstructor.Core.DAL/DalRegistration.cs` - `AddScoped<IAccountStore, AccountStore>()` after the Identity registration, and the summary of `AddDal`
- `ResumeConstructor.Core.Application.Abstractions/Account/ISignUpService.cs`, `SignUpCommandDto.cs` - the port of the use case
- `ResumeConstructor.Core.Application/Account/SignUpService.cs`, `AccountRegistration.cs` - the use case and its registration
- `ResumeConstructor.Core.Application/ApplicationRegistration.cs` - the system clock and `AddAccount`
- `ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs` - the nine route constants
- `ResumeConstructor.Core.API.Abstractions/Account/SignUpRequestDto.cs` - the body of the route
- `ResumeConstructor.Core.API/Account/SignUpEndpoint.cs`, `AccountEndpoints.cs` - the route and the group, with the tag `account`
- `ResumeConstructor.Core.API/ApiRegistration.cs` - `app.MapAccount()` beside the status route, and the summary of `UseApi`
- `ResumeConstructor.Core.IntegrationTests/Account/SignUpTests.cs` (2 tests), `StoredAccountTests.cs` (3 tests)
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/TestClock.cs`, `TestAccounts.cs`

## Decisions Made

- **Which errors mean "the address has an account".** `AccountStore` answers `false` when any error code is `DuplicateEmail` or `DuplicateUserName`. Identity reports both for a known address, because the address is also the user name.
- **Where the tag lives.** `AccountEndpoints.Tag` (`account`) is shared by every account route; each route class keeps its own `OperationName`.
- **How the 204 is declared.** By the typed result `NoContent` of the handler. The served document shows `204` and `500`; a second `Produces` call would declare the same answer twice.
- **The password of the tests.** `TestAccounts.Password` is `Test-Password-No-001`: 20 characters with an upper-case letter, a lower-case letter, a digit and a sign, so it passes Identity's default rules today and the rules of plan 16 later.
- **The clock of the tests.** `TestClock` takes its start time in the constructor and keeps it as UTC ticks behind `Interlocked`, because the host reads the clock on other threads than the test.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The stored account of the tests has `LockoutEnabled` true**
- **Found during:** Task 2 (the helper)
- **Issue:** The plan lists the members `AddStoredAsync` sets and does not name `LockoutEnabled`. Identity sets it to true for every new account. A stored account with false would never be locked after failed sign-ins, so a later lockout test on such an account would pass or fail for the wrong reason.
- **Fix:** The helper sets `LockoutEnabled = true`, and the first test of `StoredAccountTests` asserts it.
- **Files modified:** `ResumeConstructor.Core.IntegrationTests/Infrastructure/TestAccounts.cs`, `Account/StoredAccountTests.cs`
- **Verification:** `StoredAccountTests` pass.
- **Committed in:** `d3751c6` (the assertion), `065da9e` (the helper)

### Small additions inside the plan's files

- `TestAccounts` has two more constants than the plan names, `Language` (`en`) and `DocumentVersion` (`2026-12-draft`), so a test compares with the constant and not with a copied text.
- The first test of `SignUpTests` sends the address with blanks around it and expects the stored address without them. The plan asks the use case to trim; without this the trim had no proof.
- `AccountStore.CreateAsync` checks its cancellation token before it calls the user manager, whose create method takes no token.
- The summaries of `AddDal`, `AddApplication` and `UseApi` name the new registrations; the plan names only the code lines.

---

**Total deviations:** 1 auto-fixed (1 missing critical), 4 small additions
**Impact on plan:** No file outside the plan's list changed. No scope creep.

## Issues Encountered

- **A started host outlived the shell's `kill`.** To read the served document, the built host was started once on port 5197 with a database file in a temp folder. The shell's `kill` of its job did not end the Windows process. The process was identified by the port it listened on, its command line and its start time (process id 13236) and stopped by that id. Nothing listens on the port now.
- **Member order.** The first build failed on `SCR0008` in `TestClock` (the public method before the internal constructor). Fixed in the file; no rule changed.

## Known and bounded

- `ApiContractTests.OpenApiDocument_CommittedCopy_EqualsTheServedDocument` fails from this plan on: the served document has the new route and the committed copy does not. Plan 09 writes the copy. The other 12 tests of `ApiContractTests` pass.
- Until plan 07 turns Identity's password rules off, a sign-up whose password fails Identity's defaults (a digit, an upper-case and a lower-case letter, a sign, six characters) answers `500`: the adapter throws for every failure that is not a known address. Plan 16 adds the product's own rules with a `400`.
- Two sign-ups for one new address at the same moment can both pass Identity's check; the unique index then refuses the second insert, and that request answers `500`. One account is stored either way. The sign-up of plan 11 works in a transaction and is the place to turn this into the usual answer.
- The route binds any body and checks no request header yet (threat T-02-03, accepted by the plan for the next waves).

## Checks run

| Check | Result |
|-------|--------|
| Task 1 verify: `SignUpTests`, `MigrationChainTests` | 4 passed, 0 failed (run before and after the commit) |
| Task 2 verify: `StoredAccountTests`, `SignUpTests` | 5 passed, 0 failed |
| Plan verification on the committed tree: `SignUpTests`, `MigrationChainTests`, `StoredAccountTests` | 7 passed, 0 failed |
| `ApiContractTests`, once by hand | 12 passed, 1 failed: only `OpenApiDocument_CommittedCopy_EqualsTheServedDocument`, as declared |
| `ContractTypeTests`, `TestNameTests`, `SourceFileTests` of the architecture tests (the new contract type, test names and source files; not named by the plan, three seconds) | 11 passed, 0 failed |
| The served document of the built host | `signUp`, tag `account`, `204`, `500` as ProblemDetails, six required members |
| `git diff --name-only` over the plan's commits | the 18 files of the plan; no lock file, no file under `Migrations/` |

The whole backend suite, the Release build of the whole solution and the frontend checks were not run here; the caller runs them once at the end of the phase.

## For the owner

- `.planning/QUESTIONS.md`, row 37 (220,000 hash iterations): the build assumes "keep".

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plans 11 and 16 extend `SignUpService` and `IAccountStore`; later account routes add one line to `AccountEndpoints.MapAccount` and one to `AccountRegistration.AddAccount`, so `ApiRegistration.cs` and `ApplicationRegistration.cs` stay free for other plans.
- Plan 07 adds its line to `DalRegistration.AddDal` after `AddScoped<IAccountStore, AccountStore>()`.
- Plan 09 writes the committed copy of the contract again; until then the one contract test is red.
- The project documents (`docs/README.md` of DAL.Abstractions, Application, Application.Abstractions, API and IntegrationTests) still describe the state before this plan: they name one port, one use case and no `Account/` folder. They are outside this plan's file list; the later plans of the phase that change those documents bring them up to date.
- A test in the folder `Account/` or in `Infrastructure/` names the account entity through `using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;`, because `Account` alone is the namespace of the test folder there.

## Self-Check: PASSED

- The 14 created files exist and the 4 changed files are in the diff of the plan's commits.
- Commits `6f4a62e`, `d3751c6` and `065da9e` are ancestors of `HEAD`; the count from the recorded base is 3.
- Every acceptance criterion of both tasks was run again on the committed tree and passed.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
