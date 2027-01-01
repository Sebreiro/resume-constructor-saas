---
phase: 03-google-sign-in
plan: 02
subsystem: auth
tags: [openid-connect, identity-port, problem-codes, openapi, orval, decision-record]

# Dependency graph
requires:
  - phase: 02-accounts-and-sessions
    provides: the contract enum ProblemCode with eight codes, the committed contract copy, the generated client, the mail port as the pattern of a port
provides:
  - The identity port IIdentityProvider (StartAsync, RedeemAsync) with IdentityRequestDto, IdentityRedemptionDto, IdentityOutcomeDto and ExternalIdentityDto in Integration.Abstractions
  - GoogleResultCodes in API.Abstractions (QueryName and six result codes of the callback)
  - ProblemCode.LastSignInMethod = 9, PasswordAlreadySet = 10, GoogleAlreadyConnected = 11, GoogleSignUpExpired = 12
  - The contract copy, the generated client and mocks, and the app's two code maps with the four new codes
  - Backend decision record 0007, with notes in backend record 0005 and repository record 0004
affects: [03-06, 03-07, 03-08, 03-09, 03-10, 03-11, 03-12, 03-13, 03-14, 03-15, 03-16, 03-17, 03-18]

# Actuals
actuals:
  tokens: 11724
  tasks: 3
  commits: 4
plan_head_before: ad21086d09b2b15c3d9f48e020edeb3aa6163dcd
plan_head_after: 578e83088a921d1a022bb08db71fd0291199d7c4

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A port takes what its adapter cannot read (the absolute redirect address) as an argument and keeps nothing between calls"
    - "A failure of an outside provider is one outcome with no detail, so nothing of its answer can reach a log or a response"
    - "A list of names that two sides hold is pinned by one reflection test over a constants class"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/Identity/IIdentityProvider.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/Identity/IdentityRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/Identity/IdentityRedemptionDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/Identity/IdentityOutcomeDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/Identity/ExternalIdentityDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GoogleResultCodes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/GoogleResultCodeTests.cs
    - src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Problems/ProblemCode.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ProblemDocumentTests.cs
    - src/backend/docs/decisions/0005-accounts-on-identity-inside-dal.md
    - docs/architecture/decisions/0004-error-codes-and-request-protection.md
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/account-mock-scenarios.ts
    - src/frontend/user-app/src/features/account/form-texts.ts
    - src/frontend/user-app/src/features/account/form-texts.test.ts

key-decisions:
  - "The four DTOs of the port are sealed classes, not records: the backend's type rule says a DTO is a class, and the mail port is the pattern"
  - "GoogleResultCodeTests finds the constants class by its full name in the contract assembly, so the failing test compiled before the class existed and did not change when the class was added"
  - "Record 0005 gets one 'Amended by' line under its status and a short note at each of the two sentences about the login table"
  - "The four new problem codes have no text of their own in the app: a form that met one shows the failed text until the screens that meet them are built"

patterns-established:
  - "Contract change in one commit: contract:write from a host started on a free port with a temporary database, then generate:api and generate:worker, then the hand-written maps"
  - "RED evidence for a .NET test: the JUnit report of xUnit v3 (--report-xunit-junit), with the target named as the report writes it, fully qualified"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The identity port IIdentityProvider and its four DTOs compile in Integration.Abstractions with every public member documented, and name no vendor, no token type and no package type"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "dotnet build ResumeConstructor.Core.slnx -c Release (0 warnings, 0 errors)"
        status: pass
      - kind: other
        ref: "grep -rni 'google\\|Microsoft.IdentityModel' ResumeConstructor.Core.Integration.Abstractions/Identity/ (no match)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Backend record 0007 follows the record template and is reached by a link from record 0005"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.ArchitectureTests --filter-namespace ...Projects ...Documentation (15 passed)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The six result codes of the Google callback and the name of their query value are constants of the HTTP contract, pinned by a test"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/GoogleResultCodeTests.cs#GoogleResultCodes_AllValues_AreTheSixPinnedNames"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/GoogleResultCodeTests.cs#GoogleResultCodes_QueryName_IsGoogle"
        status: pass
    human_judgment: false
  - id: D4
    description: "ProblemCode holds four new codes numbered 9 to 12, and the published document lists twelve codes in the order of their numbers"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ProblemDocumentTests.cs#GetOpenApiDocument_Development_ListsTheCodesWithoutUnknown"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests --filter-class *ProblemCodeTests (passed)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The committed contract copy equals the served document, and the generated client is what the copy gives"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests --filter-class *ApiContractTests *ProblemDocumentTests (19 passed)"
        status: pass
      - kind: other
        ref: "second run of generate:api and generate:worker: git status and git diff unchanged"
        status: pass
    human_judgment: false
  - id: D6
    description: "The app's two code maps hold the four new codes: the mocks answer 409, and a form shows the failed text for each"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "pnpm run typecheck (exit 0)"
        status: pass
      - kind: unit
        ref: "vitest run --project component src/api/generated-mocks.test.ts src/features/account/form-texts.test.ts (212 passed)"
        status: pass
    human_judgment: false

# Metrics
duration: 12min
completed: 2026-12-31
status: complete
---

# Phase 3 Plan 02: The identity port, the contract names and record 0007 Summary

**The identity port `IIdentityProvider` with four DTOs, the six result codes of the Google callback, four new `409` problem codes carried through the contract copy and the generated client, and backend decision record 0007**

## Performance

- **Duration:** 12 min
- **Started:** 2026-12-31T23:11:41Z
- **Completed:** 2026-12-31T23:23:49Z
- **Tasks:** 3
- **Files modified:** 22

## Accomplishments

- Application can reach an identity provider through `IIdentityProvider` of `Integration.Abstractions`. `StartAsync(string redirectAddress, CancellationToken)` answers `IdentityRequestDto?` (`Address`, `State`, `Nonce`, `CodeVerifier`; `null` when the provider could not be reached). `RedeemAsync(IdentityRedemptionDto redemption, CancellationToken)` answers `IdentityOutcomeDto` (`Succeeded`, nullable `Identity`), and `ExternalIdentityDto` holds `Subject`, `Email`, `EmailVerified`.
- `GoogleResultCodes` in `API.Abstractions/Account/` holds `QueryName` = `google` and `Cancelled`, `Failed`, `EmailNotVerified`, `AccountExists`, `GoogleInUse`, `Connected`. `GoogleResultCodeTests` pins the list by reflection.
- `ProblemCode` holds `LastSignInMethod = 9`, `PasswordAlreadySet = 10`, `GoogleAlreadyConnected = 11`, `GoogleSignUpExpired = 12`, each with its pinned wire name. The eight earlier members are unchanged.
- The contract copy `contract/api.json` was written from the served document, and the client and the mocks were generated again. `statusOfProblemCode` answers `409` for the four codes, and `problemKeys` gives them no text of their own.
- Backend record 0007 states the port, the adapter, the stand-in, the linking rule with its five cases, the changed password sign-up, the start rules, the warm-up and the health check, the callback and the test server exemption. Record 0005 is amended, and repository record 0004 lists the four codes.

## Task Commits

Each task was committed atomically:

1. **Task 1: The identity port and decision record 0007** - `0da7c55` (feat)
2. **Task 2: The result codes of the callback and the four problem codes** - `1dbedb8` (test, RED), `4d65ece` (feat, GREEN)
3. **Task 3: The contract copy, the generated client and the app's two code maps** - `578e830` (feat)

**Plan metadata:** the commit that adds this summary (docs)

## TDD record of Task 2

- **RED:** `GoogleResultCodeTests` (two tests) and the pinned list of `ProblemDocumentTests` extended to twelve names. The run of the two classes ended with exit code 2: 8 tests, 3 failed, 5 passed. The classifier answered `RED_EVIDENCE_OK` (`target_test_failed`) for the JUnit report of that run, with the target `ResumeConstructor.Core.IntegrationTests.Account.GoogleResultCodeTests.GoogleResultCodes_AllValues_AreTheSixPinnedNames`. Semantic assessment: the three target tests ran and failed on their planned assertions. Both tests of `GoogleResultCodeTests` failed with "The HTTP contract has no type ...GoogleResultCodes", and `ListsTheCodesWithoutUnknown` failed because the served document listed eight codes and the pinned list twelve. There was no build, load or fixture fault.
- **GREEN:** the constants class and the four enum members. The three classes passed: 16 tests.
- **REFACTOR:** none was needed.

## Files Created/Modified

- `src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/Identity/` - the port and its four DTOs
- `src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/docs/README.md` - names the second port and its rules
- `src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md` - the decision record of the phase
- `src/backend/docs/decisions/0005-accounts-on-identity-inside-dal.md` - "Amended by" line and two notes about the login table
- `src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GoogleResultCodes.cs` - the result codes of the callback
- `src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Problems/ProblemCode.cs` - four new members
- `src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md` - the new class and the new codes
- `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/GoogleResultCodeTests.cs` - the pin of the six codes
- `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ProblemDocumentTests.cs` - the pinned list with twelve names
- `docs/architecture/decisions/0004-error-codes-and-request-protection.md` - four lines in the code table and a link to record 0007
- `src/frontend/user-app/contract/api.json` - the copy of the served document
- `src/frontend/user-app/src/api/generated/` - four generated files (`model/problem-code.zod.ts`, `model/problem-details.zod.ts`, `mocks/model/problem-code.ts`, `mocks/model/problem-details-code.ts`)
- `src/frontend/user-app/src/api/account-mock-scenarios.ts` - `409` for the four codes
- `src/frontend/user-app/src/features/account/form-texts.ts` - the four codes with no text of their own, and the corrected comment
- `src/frontend/user-app/src/features/account/form-texts.test.ts` - each new code shows the failed text on every page

## Decisions Made

- The DTOs of the port are `public sealed class` types with one constructor and private setters. The plan's text said "sealed records"; the backend's type rule says a DTO is a class, and the mail port, which the plan names as the pattern, is one.
- `GoogleResultCodeTests` reads the class by its full name from the contract assembly. So the test compiled and failed on its assertion before the class existed, and the same test passes unchanged after it.
- Record 0005 keeps its text. It got one "Amended by" line under the status, in the manner of repository record 0003, and a one-sentence note at each of the two sentences about the login table.
- Record 0004 got one sentence under its code table that links record 0007, beside the four table lines.
- Record 0007 says in its Decision that the port is in the code with the record and that the other parts are built by the same phase, because the documentation rules ask a doc to say when it describes code that does not exist yet.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Project rule] The DTOs of the port are classes, not records**
- **Found during:** Task 1
- **Issue:** The plan's action says "public, sealed records". The backend's type rules say "A DTO is a class named `*Dto`", and positional records are a build error (`SCR0003`).
- **Fix:** Wrote the four DTOs as sealed classes in the shape of `MailMessageDto`.
- **Files modified:** the four DTO files in `Integration.Abstractions/Identity/`
- **Verification:** the Release build with 0 warnings
- **Committed in:** `0da7c55`

---

**Total deviations:** 1 auto-fixed (1 project rule)
**Impact on plan:** None on the names or the shape of the port. No scope was added.

## Issues Encountered

- The first RED run used `--report-junit`, which the test platform of this project does not know, and ended with exit code 5 before any test ran. The option is `--report-xunit-junit` with `--report-xunit-junit-filename`. The run was repeated with it.
- The classifier first answered `no_target_test_failure`, because the record named the target by its method name only. The JUnit report of xUnit v3 writes the fully qualified name. The record was corrected to that name; the report was not changed.

## Checks Run

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| ArchitectureTests, namespaces `Projects` and `Documentation` | 15 passed (run after Task 1 and again after Task 3) |
| ArchitectureTests, namespaces `Types` and `Sources` | 11 passed |
| IntegrationTests, `*GoogleResultCodeTests` `*ProblemDocumentTests` `*ProblemCodeTests` | 16 passed |
| IntegrationTests, `*ApiContractTests` `*ProblemDocumentTests` | 19 passed |
| `pnpm run typecheck` | exit 0 |
| `vitest run --project component src/api/generated-mocks.test.ts src/features/account/form-texts.test.ts` | 2 files, 212 tests passed, first start |
| Second run of `generate:api` and `generate:worker` | `git status` and `git diff` unchanged |
| `prettier --check` and `eslint` on the three hand-written app files | clean |

The host started for the contract flow listened on `127.0.0.1:65442` with a temporary database and mail folder. It was stopped by its own process id, and the port is free.

## For the owner

- The names of the six result codes and of the four problem codes are the run's choice. Renaming one later is a change of the published contract.
- Two defaults that this plan's record states can be changed later and are listed in `.planning/QUESTIONS.md`: the callback is not in the published document (entry 75), and Google sign-in has no off switch.
- Record 0007 says that the proof against the real Google waits for Phase 34. Until the owner has a Google client, the real client is a matter of settings that nobody has tried.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plans 06 to 17 can build on the names above. The port's namespace is `ResumeConstructor.Core.Integration.Abstractions.Identity`.
- Notes for later plans, each about a file outside this plan's list:
  - `src/backend/AGENTS.md` still says that `Integration.Abstractions` holds "today the mail port", and its record list ends at 0006. Plan 06 adds record 0007 to the list.
  - `ResumeConstructor.Core.IntegrationTests/docs/README.md` lists the test classes of `Account/` and does not name `GoogleResultCodeTests` yet.
  - The Consequences of repository record 0004 still say "All eight problem codes are in the contract from the start". The code table above it now has twelve lines and a sentence that says when the four were added.
  - `src/backend/docs/code-architecture.md` does not name the four codes, the result codes or the linking rule yet.
- `problemKeys` in `form-texts.ts` gives the four codes no text. The plan that builds the section "Ways to sign in" gives three of them their text keys; `GoogleSignUpExpired` never gets one, because the consent page shows its ended state for it. The test `on the page $page a refused request with the code $code shows the failed text` in `form-texts.test.ts` then changes with them.
- A plan that needs a JUnit report of a .NET test run uses `--report-xunit-junit --report-xunit-junit-filename <name> --results-directory <folder>`.

## Self-Check: PASSED

- The eight created files exist.
- The commits `0da7c55`, `1dbedb8`, `4d65ece` and `578e830` are ancestors of HEAD.
- Every acceptance criterion of the three tasks was run again after the last task commit.

---
*Phase: 03-google-sign-in*
*Completed: 2026-12-31*
