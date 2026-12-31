---
phase: 02-accounts
plan: 09
subsystem: api
tags: [problem-details, openapi, minimal-api, orval, zod, msw, contract, decision-record]

requires:
  - phase: 02-accounts
    provides: "Plan 05: POST /api/account/sign-up (operation signUp, tag account) and SignUpRequestDto, which the copy of the document and the generated client now hold"
  - phase: 02-accounts
    provides: "Plan 02: ResumeApiFactory with the test values of the settings, which the new integration tests start the host through"
provides:
  - "Contract types ProblemCode (eight sent values), FieldErrorCode (five sent values) and FieldErrorResponseDto (field, code, limit) in API.Abstractions/Problems"
  - "ProblemResults.Problem(statusCode, code) and ProblemResults.Validation(errors): the one way an endpoint writes a problem with a code or with field errors"
  - "The code by status for answers the framework writes: 401 gives NotSignedIn, 429 gives RateLimited; 404, 415 and 500 carry no code"
  - "A JSON body that cannot be bound answers 400 as a problem body in every environment (ThrowOnBadRequest is off)"
  - "The published document describes ProblemDetails with traceId, code and errors; the fourth schema transformer leaves a nullable member of a *ResponseDto out of required"
  - "contract/api.json with the sign-up route and the error shape, and the generated client, schemas and mocks of the tag account (call signUp, hook useSignUp, handler getSignUpMockHandler)"
  - "The mutator's option type schema?: ZodMiniType<T> | ZodMiniType, and the fallback of readProblem that keeps the trace id of a problem with an unknown code"
  - "Repository-wide record 0004 (error codes; its part on request protection is to be written with the code that enforces it)"
affects: [02-11, 02-12, 02-13, 02-14, 02-16, 02-17, 02-18, 02-21, 02-22, phase-03-google-sign-in]

actuals:
  tokens: 23090
  tasks: 3
  commits: 6
plan_head_before: fd5420ac30a1c9b473598e851106c3d6585f409d
plan_head_after: 98f271022c105a0af96067ea5ec6523095c42551

tech-stack:
  added: []
  patterns:
    - "An endpoint writes a problem with a code only through ProblemResults; no endpoint builds the extensions of a problem itself"
    - "A new problem code or field code is a new enum value with a pinned name, so the copy of the document and the generated client are rewritten in the same pull request"
    - "A test-only route is added to the real host through an IStartupFilter passed as testServices of ResumeApiFactory"
    - "The app reads a problem body through the generated schema first and, when that refuses it, again without code and errors"
    - "A tag whose operations answer with no body has no *ResponseMock factory: the mocks test reads the handlers module of that tag"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Problems/ProblemCode.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Problems/FieldErrorCode.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Problems/FieldErrorResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Problems/ProblemResults.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ProblemDocumentTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Http/ProblemCodeTests.cs
    - docs/architecture/decisions/0004-error-codes-and-request-protection.md
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs
    - src/backend/docs/code-architecture.md
    - docs/architecture/decisions/0003-one-address-and-the-api-contract.md
    - docs/architecture/README.md
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/http-client.ts
    - src/frontend/user-app/src/api/http-client.test.ts
    - src/frontend/user-app/src/api/generated-mocks.test.ts

key-decisions:
  - "AddProblemDetails gained its CustomizeProblemDetails in this plan: none existed, the trace id comes from the framework's default writer"
  - "The code by status is added with TryAdd, so a code an endpoint wrote through ProblemResults is never replaced"
  - "The fallback of readProblem parses with the generated ProblemDetails schema without code and errors (zod omit), so it still refuses a body whose other members are wrong"
  - "The mocks test reads account.msw.ts, because the generated account.faker.ts holds no export: sign-up answers 204 with no body"
  - "The RED commit of Task 1 holds the contract types and ProblemResults as signature stubs, so the test assembly compiles and the tests fail on their assertions"

patterns-established:
  - "Problem codes: a client decides by code, never by title or detail; the server sends no sentence meant for a user"
  - "Field errors: field in the casing of the request body, code from FieldErrorCode, limit only where the code has one"

requirements-completed: [ACCT-01, ACCT-03, ACCT-05]

coverage:
  - id: D1
    description: "A problem answer carries code and errors, written through ProblemResults; the framework's 401 and 429 carry their codes and 404, 415 and 500 carry none"
    requirement: "ACCT-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Http/ProblemCodeTests.cs#Problem_WithFieldErrors_WritesCodeAndErrors"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Http/ProblemCodeTests.cs#StatusAnswer_401And429_CarryTheirCodes"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Http/ProblemCodeTests.cs#StatusAnswer_404And415And500_CarryNoCode"
        status: pass
    human_judgment: false
  - id: D2
    description: "A JSON body that cannot be bound answers 400 as a problem body in Development and in Production, never 500 and never with exception text"
    requirement: "ACCT-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Http/ProblemCodeTests.cs#PostSignUp_BodyWithoutARequiredMember_Returns400ProblemInDevelopmentAndProduction"
        status: pass
    human_judgment: false
  - id: D3
    description: "The published document describes ProblemDetails with traceId, code and errors, lists the codes without Unknown, keeps request members required and leaves nullable answer members optional; every operation declares a success answer and every error answer is ProblemDetails"
    requirement: "ACCT-03"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ProblemDocumentTests.cs (6 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The committed copy of the document equals the served document again, and the generated client and mocks are written from it"
    requirement: "ACCT-05"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: other
        ref: "corepack pnpm run generate:api and generate:worker run a second time: git status reports no change"
        status: pass
      - kind: other
        ref: "pnpm run generate:check (cannot run on Windows; CI proves it)"
        status: unknown
    human_judgment: false
  - id: D5
    description: "The mutator accepts a generated call whose answer is empty, reads a problem with a known code and field errors, and keeps the trace id of a problem with a code the app does not know"
    requirement: "ACCT-05"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/http-client.test.ts#a call with an empty answer type-checks and resolves to undefined"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/http-client.test.ts#a problem with a code the app does not know keeps its trace id"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/http-client.test.ts#a problem with a known code and field errors is read"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/http-client.test.ts#a body that is no problem at all gives no problem"
        status: pass
    human_judgment: false
  - id: D6
    description: "The rule Published contract, the section Errors and repository-wide record 0004 state the error shape"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ...Documentation ...Projects (15 tests)"
        status: pass
    human_judgment: false

duration: 24min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 09: Problem codes and field errors in the contract Summary

**Problem answers carry a `code` from `ProblemCode` and `errors` of `field`, `code` and `limit`, in the body and in the published document; the app's copy of the document, its generated client with the tag `account`, and the mutator follow the new shape, and record 0004 keeps why.**

## Performance

- **Duration:** 24 min
- **Started:** 2026-12-31T02:04:54Z
- **Completed:** 2026-12-31T02:29:00Z
- **Tasks:** 3 of 3
- **Files modified:** 35 (17 hand-written, 1 copy of the document, 17 generated)

## Accomplishments

- An endpoint writes a problem with a code through `ProblemResults.Problem` and field errors through
  `ProblemResults.Validation`. The answers the framework writes get their code by status: 401 `NotSignedIn`,
  429 `RateLimited`. A problem body holds no detail and no sentence for a user.
- A JSON body that cannot be bound answers 400 as a problem body in every environment. Before, the Development
  environment answered 500 with the exception.
- The published document describes `ProblemDetails` with `traceId`, `code` and `errors`, and holds the components
  `ProblemCode`, `FieldErrorCode` and `FieldErrorResponseDto`. A fourth schema transformer leaves a nullable member
  of a `*ResponseDto` out of `required`; a request DTO keeps its required list.
- `contract/api.json` equals the served document again, which ends the declared red window of
  `OpenApiDocument_CommittedCopy_EqualsTheServedDocument`. The generated client has the tag `account` with the call
  `signUp`.
- The mutator accepts a generated call with an empty answer, and `readProblem` keeps the trace id of a problem whose
  code or field code the app's copy does not know.
- The rule "Published contract" and the section "Errors" state the shape, and repository-wide record 0004 holds the
  decision. Record 0003 has one line that names 0004 as its amendment.

## Task Commits

1. **Task 1: Codes and field errors in problem answers and in the published document**
   - `8c6f56f` test: failing tests for problem codes and field errors (RED)
   - `593ea17` feat: codes and field errors, in the body and in the document (GREEN)
2. **Task 2: The Published contract rule changes openly, with record 0004**
   - `51ba076` docs: the error shape in the rule, the Errors section and record 0004
3. **Task 3: The copy of the document, the generated client, and the mutator's two changes**
   - `dbcb20b` chore: the contract copy and the generated client from the served document
   - `2bd6fc3` test: failing tests for the empty answer and the unknown problem code (RED)
   - `98f2710` feat: the mutator takes a call with an empty answer and keeps the trace id of an unknown code (GREEN)

## TDD record

### Task 1

- **RED command:** `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class
  "*ProblemDocumentTests" "*ProblemCodeTests"` with a JUnit report. Exit 2: 14 cases, 7 failed, 7 passed.
- **Evidence check:** `RED_EVIDENCE_OK` (`target_test_failed`) for
  `ProblemCodeTests.Problem_WithFieldErrors_WritesCodeAndErrors`.
- **The seven failures, each on its planned assertion:** `Problem_WithFieldErrors_WritesCodeAndErrors` (no code),
  `StatusAnswer_401And429_CarryTheirCodes` twice (no code), `PostSignUp_...(Development)` (500, not 400),
  `..._GivesProblemDetailsACodeAndErrors` (no `errors` member), `..._ListsTheCodesWithoutUnknown` (no `ProblemCode`
  component), `..._LeavesNullableAnswerMembersOutOfRequired` (no `FieldErrorResponseDto` component).
- **The seven that passed before the implementation** guard behaviour that must stay:
  `KeepsEveryRequestMemberRequired`, `EveryOperationDeclaresASuccessAnswer`, `EveryErrorAnswerIsProblemDetails`,
  `StatusAnswer_404And415And500_CarryNoCode` three times, `PostSignUp_...(Production)`.
- **GREEN:** the same classes with `ProblemDetailsTests` and `SignUpTests`: 23 passed.

### Task 3

- **RED command:** `corepack pnpm exec vitest run --project component src/api/http-client.test.ts
  src/api/generated-mocks.test.ts --reporter=junit`. Exit 1: 26 tests, 1 failed, 25 passed.
- **Evidence check:** `RED_EVIDENCE_OK` (`target_test_failed`) for "a problem with a code the app does not know
  keeps its trace id": the thrown error had no problem and no trace id.
- **The second red proof is the type check:** `corepack pnpm run typecheck` failed with one error, TS2379 in the
  generated `signUp` call, because the option type refused the request options of a call with an empty answer.
- **Passed before the implementation:** "a call with an empty answer ... resolves to undefined" at run time (its
  failure is the type check), "a problem with a known code and field errors is read" (the regenerated schema reads
  it) and "a body that is no problem at all gives no problem" (a guard, as the plan says: "as before").
- **GREEN:** type check exit 0, lint exit 0, `vitest run --project component src/api`: 54 passed in 5 files.

The evidence files are in `.gsd/tdd-evidence/02-09/`, which git ignores.

## Checks

| Check | Result |
|-------|--------|
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ProblemDocumentTests" "*ProblemCodeTests" "*ProblemDetailsTests" "*SignUpTests"` (Task 1, run again at the end) | exit 0, 23 passed |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Projects` (Task 2, run again at the end) | exit 0, 15 passed |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*ContractTypeTests"` | exit 0, 4 passed |
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ApiContractTests"` (Task 3) | exit 0, 13 passed |
| `corepack pnpm run typecheck` | exit 0 |
| `corepack pnpm exec eslint --max-warnings 0 src/api` | exit 0 |
| `corepack pnpm exec vitest run --project component src/api` | exit 0, 54 passed |
| `corepack pnpm exec prettier --check` on the three hand-written app files | exit 0 |
| `generate:api` and `generate:worker` run a second time | `git status` reports no change |
| `pnpm run generate:check` | not run: it cannot run on Windows; CI proves it |
| The whole backend solution's tests, `pnpm check`, the e2e suite | not run, as the run's rules say; the phase end runs them |

## Files Created/Modified

Backend contract and API:

- `ResumeConstructor.Core.API.Abstractions/Problems/ProblemCode.cs`, `FieldErrorCode.cs`,
  `FieldErrorResponseDto.cs` - the codes and the field error of the contract
- `ResumeConstructor.Core.API/Problems/ProblemResults.cs` - the two ways to write a problem with a code
- `ResumeConstructor.Core.API/ApiRegistration.cs` - the code by status and `ThrowOnBadRequest` off
- `ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs` - `code` and `errors` in `ProblemDetails`, and the
  fourth transformer

Backend tests:

- `ResumeConstructor.Core.IntegrationTests/OpenApi/ProblemDocumentTests.cs` - six tests of the document
- `ResumeConstructor.Core.IntegrationTests/Http/ProblemCodeTests.cs` - four tests (eight cases) of the bodies

Docs:

- `src/backend/docs/code-architecture.md` - the rule "Published contract", the section "Errors", the review list
- `docs/architecture/decisions/0004-error-codes-and-request-protection.md` - the record
- `docs/architecture/decisions/0003-one-address-and-the-api-contract.md` - one line that names 0004
- `docs/architecture/README.md` - record 0004 in the list
- `ResumeConstructor.Core.API.Abstractions/docs/README.md` and `ResumeConstructor.Core.API/docs/README.md` - the
  folder `Problems/`, the rule on `ProblemResults`, an example body

App:

- `src/frontend/user-app/contract/api.json` - the copy of the served document
- `src/frontend/user-app/src/api/generated/**` - 17 generated files, none edited by hand
- `src/frontend/user-app/src/api/http-client.ts` - the option type and the fallback of `readProblem`
- `src/frontend/user-app/src/api/http-client.test.ts` - four new tests
- `src/frontend/user-app/src/api/generated-mocks.test.ts` - the handlers module of the tag `account`

## Decisions Made

- **The fallback keeps the schema.** `readProblem` parses a refused body with the generated `ProblemDetails`
  schema without `code` and `errors`. A body whose other members are wrong still gives no problem, so no raw text
  of an answer reaches a screen (T-02-21), and the trace id of an unknown code is kept (T-02-22).
- **`TryAdd` for the code by status.** A code an endpoint wrote itself stays; the status only fills an answer that
  has none.
- **Record 0004 is dated 2026-12-30**, as the plan states. Its part "Request protection" says that it is written
  together with the code that enforces it.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The RED commit of Task 1 holds the contract types and `ProblemResults` as stubs**
- **Found during:** Task 1
- **Issue:** The tests name `ProblemCode`, `FieldErrorCode`, `FieldErrorResponseDto` and `ProblemResults`. Without
  them the test assembly does not compile, and a compile error is not a valid RED.
- **Fix:** The RED commit holds the three contract types and `ProblemResults` with its two signatures and no code
  or errors written. The GREEN commit gives them their behaviour. Plan 02-05 did the same.
- **Committed in:** `8c6f56f`

**2. [Rule 3 - Blocking] `CustomizeProblemDetails` did not exist**
- **Found during:** Task 1
- **Issue:** The plan says "in the existing `CustomizeProblemDetails` ... beside the trace id it already adds". No
  such callback existed: the trace id comes from the framework's default writer.
- **Fix:** `AddProblemDetails` got its `CustomizeProblemDetails`, which adds only the code by status.
- **Files modified:** `ResumeConstructor.Core.API/ApiRegistration.cs`
- **Committed in:** `593ea17`

**3. [Rule 3 - Blocking] The mocks test reads `account.msw.ts`, not `account.faker.ts`**
- **Found during:** Task 3
- **Issue:** The generated `account.faker.ts` holds only its header and no export, because sign-up answers 204 with
  no body. TypeScript refuses to import it (TS2306, "is not a module").
- **Fix:** The hand-written list reads the handlers module `account.msw.ts` of the tag. It holds no
  `*ResponseMock` factory today; the first operation of the tag with a body brings one, and the test then asks for
  its schema.
- **Files modified:** `src/frontend/user-app/src/api/generated-mocks.test.ts`
- **Committed in:** `2bd6fc3`

**4. [Rule 2 - Missing] The review list got two lines, the plan named one**
- **Found during:** Task 2
- **Issue:** "An endpoint writes a problem only through `ProblemResults`" is checked by no test, and the page
  lists every rule that only a review checks.
- **Fix:** The review list holds that line beside the planned one on new codes.
- **Files modified:** `src/backend/docs/code-architecture.md`
- **Committed in:** `51ba076`

**5. The contract copy and the generated client are a commit of their own, before the RED commit of Task 3**
- **Why:** The new tests import the generated `signUp` call, so the generated client had to exist first. Between
  `dbcb20b` and `98f2710` the app's type check fails on the generated call (TS2379); `98f2710` ends that.
- **Effect:** Task 3 has three commits instead of two. No check was weakened.

---

**Total deviations:** 5 (3 blocking, 1 missing rule line, 1 commit order). No change of scope.

## Files changed outside the plan's list

None. The plan's list holds 19 entries; the two README files of the API projects are in it.

## Known Stubs

None. `ProblemCode` holds values that no endpoint sends yet (`InvalidCredentials`, `EmailNotVerified`,
`DocumentsChanged`, `LinkInvalid`, `RequestHeaderMissing`): they are the contract of the later plans of this phase,
as record 0004 lists them, and no screen shows them.

## For the owner

Nothing in this plan needs a person. One check waits for CI: `pnpm run generate:check` cannot run on Windows.

## Issues Encountered

- The first RED run of Task 3 used the TAP reporter; the evidence check refused the record (`invalid_record`,
  "Non-TAP data in report"). The run was repeated with the JUnit reporter and the check answered
  `RED_EVIDENCE_OK`. No production code was written between the two runs.
- The backend host for `contract:write` ran on `http://127.0.0.1:58000` with its database and mail folder in a
  temporary folder. It was stopped by its own process id (21472) right after the copy was written; the port is
  free again.

## Notes for later plans

- **Write a problem only through `ProblemResults`.** `ProblemResults.Problem(statusCode: ..., code: ...)` and
  `ProblemResults.Validation(errors: ...)` are internal to the API project. The member names are
  `ProblemResults.CodeMember` (`code`) and `ProblemResults.ErrorsMember` (`errors`).
- **A new code is a contract change.** A new value of `ProblemCode` or `FieldErrorCode` changes the served
  document, so the same pull request runs the contract flow again (`contract:write`, `generate:api`,
  `generate:worker`), or `OpenApiDocument_CommittedCopy_EqualsTheServedDocument` fails.
- **An endpoint that answers 400, 401 or 429 declares it.** The document test
  `EveryErrorAnswerIsProblemDetails` checks each declared error answer. Sign-up declares only 204 and 500 today;
  the plan that adds its validation adds the 400 answer to the route and rewrites the copy.
- **A test-only route.** `ProblemCodeTests.TestRoutes` shows how: an `IStartupFilter` registered through
  `testServices` of `ResumeApiFactory`.
- **The app reads codes from `ApiHttpError.problem`.** `problem.code` and `problem.errors` are typed by the
  generated schema. An unknown code gives a problem without `code` and `errors` but with its `traceId`.
  `toRequestDisplayState` is unchanged: it still returns only a kind and the trace id.
- **The app has no mock scenario of sign-up yet.** `getSignUpMockHandler` is generated (it answers 204); the mock
  worker and `mock-scenarios.ts` still know only the status operation.
- **Docs that lag, outside this plan's list.** `src/frontend/user-app/docs/rules.md` (rule F-14) and its row in
  `rule-matrix.md` do not name the fallback of `readProblem` or the four new tests.
  `ResumeConstructor.Core.API/docs/README.md` still has no row for the folder `Account/` and its endpoints, which
  plan 02-05 added.
- **The cross-phase defect register** (`.planning/WINDOWS.md`) was not written from this worktree: this plan left
  no stub, no skipped test, and the one check that was not run is `generate:check`, named above.

## Threat Flags

None. The plan's threat model covers the changed surface: T-02-20 (`ThrowOnBadRequest` off, no detail in a
problem body), T-02-21 (a problem only through a schema), T-02-22 (the trace id kept in the fallback), T-02-SC (no
package installed on either side).

## Self-Check: PASSED

- All 35 changed files exist in the worktree.
- All six task commits are ancestors of HEAD: `8c6f56f`, `593ea17`, `51ba076`, `dbcb20b`, `2bd6fc3`, `98f2710`.
- `git status` was clean before this summary was written.
