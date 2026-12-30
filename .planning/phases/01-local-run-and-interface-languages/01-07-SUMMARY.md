---
phase: 01-local-run-and-interface-languages
plan: 07
subsystem: api
tags: [dotnet, openapi, minimal-api, json, contract, integration-tests]

# Dependency graph
requires:
  - phase: 01-local-run-and-interface-languages
    provides: "Plan 01: GET /api/service-status with ServiceStatusResponseDto and ServiceReadiness; plan 04: the backend docs and the architecture tests that read project and build files"
provides:
  - "The OpenAPI 3.1 document v1 at /openapi/v1.json, served in the Development environment only"
  - "OpenApiContract: one document transformer (fixed title, no servers) and two schema transformers (enums as pinned names without the zero member; traceId on ProblemDetails and no schema description)"
  - "The operation getServiceStatus under the tag service-status, with ServiceStatusResponseDto for 200 and ProblemDetails for 500"
  - "Strict JSON numbers in JsonContract.Configure"
  - "The build target RemoveOpenApiXmlCommentGenerator in Directory.Build.targets"
  - "ApiContractTests (11 tests) and three new JsonContractTests"
  - "The section Published contract of src/backend/docs/code-architecture.md"
affects: [01-10, 01-11, 01-13, published-contract, generated-client, coverage-gate]

# Actuals: chars/4 over the realized diff
actuals:
  tokens: 12071
  tasks: 2
  commits: 8
plan_head_before: 52d07a443a68ca1faf2e05b159c8b563103782fc
plan_head_after: 0b4b67becf03d4a57b7fb9dabf57c5c102fde0be

# Tech tracking
tech-stack:
  added:
    - "Microsoft.AspNetCore.OpenApi [10.0.16] (API project only; brings Microsoft.OpenApi 2.13.0)"
  patterns:
    - "The published document is shaped in one internal static class, OpenApiContract.Configure, wired in AddApi like JsonContract"
    - "A product route gets its contract metadata where it is mapped: WithName, WithTags and ProducesProblem, with the names as constants of the endpoint class"
    - "A source generator that a package brings and the repository does not want is removed from every project by one target in Directory.Build.targets, with a test on the built assemblies"
    - "A contract test reads the served document as JSON values with System.Text.Json.Nodes"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs
  modified:
    - src/backend/resume-constructor-core/Directory.Packages.props
    - src/backend/resume-constructor-core/Directory.Build.targets
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ResumeConstructor.Core.API.csproj
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ServiceStatus/ServiceStatusEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Json/JsonContract.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Json/JsonContractTests.cs
    - src/backend/docs/code-architecture.md

key-decisions:
  - "The XML comment source generator of the OpenAPI package is removed from every project in Directory.Build.targets, because it compiled code comments into three assemblies, copied them into the document and put its own code into the coverage measure"
  - "The enum values of the document are ordered by their numeric value, so the order does not depend on reflection order"
  - "The operation name and the tag are constants of ServiceStatusEndpoint; the route is still mapped in ApiRegistration.UseApi"
  - "MapOpenApi keeps its default address; the document name v1 is the constant OpenApiContract.DocumentName"
  - "The path test accepts a segment in braces as a route parameter, so the first route with a parameter does not break the rule"
  - "The contract tests name the address, the title, the operation name and the tag as literals of their own, so a rename in the product code fails a test"

patterns-established:
  - "Published contract: no text taken from the code. A route gets no summary and no description; the tests fail on either"
  - "Contract metadata per route: operation name in camelCase, one tag in kebab-case, ProblemDetails for the error answer"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "GET /openapi/v1.json answers 200 with an OpenAPI 3.1 document in Development and 404 in Production"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_Returns200WithVersion31"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Production_Returns404"
        status: pass
    human_judgment: false
  - id: D2
    description: "The document publishes only paths under /api/ in lower-case kebab-case with no version segment, never the monitoring route, has no server address and the fixed title"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_PublishesOnlyKebabCaseApiPaths"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_HasNoServersAndTheFixedTitle"
        status: pass
    human_judgment: false
  - id: D3
    description: "The status operation is getServiceStatus under the tag service-status, answers ServiceStatusResponseDto for 200 and ProblemDetails with traceId for 500; the readiness enum is Ready and NotReady and no enum offers Unknown"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_DescribesTheStatusOperation"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_GivesProblemDetailsATraceId"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_NeverOffersUnknown"
        status: pass
    human_judgment: false
  - id: D4
    description: "The document holds no text taken from the code: no description on a schema, no summary or description on an operation, and no assembly holds the code of the package's XML comment generator"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_HasNoSchemaDescriptions"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_HasNoOperationText"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#Build_AnyProject_AddsNoXmlCommentCode"
        status: pass
    human_judgment: false
  - id: D5
    description: "A number is read and written only as a JSON number, and the document types the status of ProblemDetails as an integer with no string form"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Json/JsonContractTests.cs#JsonContract_NumberAsString_IsRejected"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Json/JsonContractTests.cs#JsonContract_NumberAsNumber_IsRead"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Json/JsonContractTests.cs#JsonContract_RealHost_UsesSharedSettings"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#GetOpenApiDocument_Development_TypesNumbersAsNumbers"
        status: pass
    human_judgment: false
  - id: D6
    description: "The package is pinned exactly, referenced by the API project file only, and the committed lock files restore in locked mode"
    verification:
      - kind: other
        ref: "dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode (exit 0)"
        status: pass
      - kind: other
        ref: "grep -c Microsoft.AspNetCore.OpenApi Directory.Packages.props gives 1; one project file holds the PackageReference"
        status: pass
    human_judgment: false
  - id: D7
    description: "The docs state the rules of the published contract with what enforces each: the section Published contract of code-architecture.md and the API project document"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class \"*MarkdownLinkTests\" \"*AgentIndexTests\" \"*ProjectDocumentationTests\" (part of a run of 20 tests, all passed)"
        status: pass
    human_judgment: true
    rationale: "The tests prove the links and the required sections. Whether the wording of the rules is right is a reading judgement."

# Metrics
duration: 26min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 07: Published OpenAPI contract Summary

**The backend serves its HTTP contract as an OpenAPI 3.1 document at `/openapi/v1.json` in Development only, shaped by `OpenApiContract` so a client generator gets the operation `getServiceStatus`, enums without `Unknown`, `ProblemDetails` with `traceId`, strict numbers, no server address and no text taken from the code**

## Performance

- **Duration:** 26 min
- **Started:** 2026-12-30T15:41:53Z
- **Completed:** 2026-12-30T16:08:00Z
- **Tasks:** 2
- **Files modified:** 14 (3 of them are lock files)

## Accomplishments

- `Microsoft.AspNetCore.OpenApi` is pinned `[10.0.16]` and referenced by the API project only. `AddApi` registers
  the document `v1` with the transformers of `OpenApiContract`, and `UseApi` calls `MapOpenApi` only when the
  environment is Development.
- The served document holds one path, `/api/service-status`, with the operation `getServiceStatus` under the tag
  `service-status`, `ServiceStatusResponseDto` for `200` and `ProblemDetails` for `500`. `ServiceReadiness` is the
  string enum `Ready`, `NotReady`. `ProblemDetails` has `traceId`, a string or null.
- Numbers are strict: a number sent as a JSON string no longer binds, and the document types
  `ProblemDetails.status` as `null` or `integer`, with no `string` and no `pattern`.
- No code comment reaches the document or an assembly: the package's XML comment source generator is removed
  from every project by one build target, and a test fails when an assembly holds its code.
- The code architecture doc has the section "Published contract", and the API project document names the
  address, the Development-only rule, the folder `OpenApi/` and the package.

## Task Commits

Both tasks are test-first, so each has a test commit before its implementation commit.

1. **Task 1: Serve the shaped OpenAPI document in Development only**
   - `0fa040f` (test) the eight tests of the plan, seven failing with 404
   - `9cae0aa` (test) a ninth test, that no operation holds text; failing on the `summary` of the operation
   - `55721c0` (feat) the pin, the lock files, `OpenApiContract`, the registration and the route metadata
   - `75061b4` (test) a test that no assembly holds the code of the package's XML comment generator; failing
   - `0b4b67b` (fix) the build target that removes the generator, and `OpenApiContract` back to the planned
     three transformers
2. **Task 2: Strict JSON numbers, and the contract rules in the docs**
   - `4a6aecc` (test) the two tests of the plan and a control, three planned failures
   - `69c616e` (feat) `NumberHandling = JsonNumberHandling.Strict`
   - `1f26830` (docs) the two documents

## Test-first record

| Step | Target test | Evidence | Assessment |
|------|-------------|----------|------------|
| Task 1 red | `GetOpenApiDocument_Development_Returns200WithVersion31` | JUnit report, exit 2, 8 tests: 7 failed, 1 passed; classifier `RED_EVIDENCE_OK` | The seven failed on the planned assertion: 404 where 200 is expected. `GetOpenApiDocument_Production_Returns404` passed: the address answers nothing before the document exists, and the test is the guard that it stays so outside Development |
| Task 1 red, added | `GetOpenApiDocument_Development_HasNoOperationText` | JUnit report, exit 2, 9 tests: 2 failed; `RED_EVIDENCE_OK` | Failed on `summary` in the operation. `..._HasNoSchemaDescriptions` failed in the same run on a description beside the `$ref` of the `status` property |
| Task 1 green | the plan's verify command | exit 0, 9 of 9 | - |
| Task 1 red, added | `Build_AnyProject_AddsNoXmlCommentCode` | JUnit report, exit 2, 11 tests: 1 failed; `RED_EVIDENCE_OK` | Failed on the generated types in the assemblies of the HTTP layer (14), the host (13) and the tests (13) |
| Task 2 red | `JsonContract_NumberAsString_IsRejected`, `GetOpenApiDocument_Development_TypesNumbersAsNumbers` | JUnit report, exit 2, 20 tests: 3 failed; `RED_EVIDENCE_OK` for both targets | The string `"2"` was read as a number; the status was typed `null`, `integer`, `string`; the real-host test saw `AllowReadingFromString`. `JsonContract_NumberAsNumber_IsRead` passed: it is the control |
| Final green | the plan's verify command for Task 2 | exit 0, 21 of 21 | - |

The evidence files are under `.gsd/tdd-evidence/01-07/` of the worktree, which git ignores; this table is the
record that stays. No failure was a compile, load or fixture fault.

## Files Created/Modified

Paths are under `src/backend/resume-constructor-core/` unless they start with `src/`.

- `Directory.Packages.props` - the item group with the pin `[10.0.16]`
- `Directory.Build.targets` - the target `RemoveOpenApiXmlCommentGenerator`
- `ResumeConstructor.Core.API/ResumeConstructor.Core.API.csproj` - the package reference
- `ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs` - `DocumentName`, `DocumentTitle`, `Configure` and the
  three transformers
- `ResumeConstructor.Core.API/ApiRegistration.cs` - `AddOpenApi` in `AddApi`; the route metadata and
  `MapOpenApi` inside `IsDevelopment()` in `UseApi`
- `ResumeConstructor.Core.API/ServiceStatus/ServiceStatusEndpoint.cs` - the constants `OperationName` and `Tag`
- `ResumeConstructor.Core.API/Json/JsonContract.cs` - strict numbers
- `ResumeConstructor.Core.API/docs/README.md` - the folder table, the package, the rules, the section "Published
  contract"
- `ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs` - 11 tests
- `ResumeConstructor.Core.IntegrationTests/Json/JsonContractTests.cs` - two new tests, one more assertion
- `packages.lock.json` of `API`, `CompositionRoot` and `IntegrationTests`
- `src/backend/docs/code-architecture.md` - the number rule, the section "Published contract", two review items

## Decisions Made

- **The generator is removed, not cleaned up after.** See the second deviation. Where the plan left this open,
  this is the choice that keeps code comments out of the shipped assemblies as well as out of the document.
- **Enum values in numeric order.** `PinnedNames` orders the members by value, so the list in the document does
  not depend on the order reflection returns. Plan 10 compares the document with a committed copy, and an array
  order that could change would fail that compare for no reason.
- **Names beside the endpoint.** `getServiceStatus` and `service-status` are constants of `ServiceStatusEndpoint`.
  The route is still mapped in `ApiRegistration.UseApi`, with the constant of `ApiRoutes`.
- **The default address.** `MapOpenApi()` is called with no pattern, and the document name is the constant
  `OpenApiContract.DocumentName`. No route constant was added to `ApiRoutes`: the plan does not list that file,
  and the address is not a product route.
- **The tests hold their own literals.** The address, the title, the operation name and the tag are written in
  the tests, not read from the product constants, so a rename fails a test.
- **A route parameter is allowed in a path.** `IsProductSegment` accepts a segment in braces. No route has one
  yet; the first one will not have to change the rule.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] A test and a rule for the text of an operation**
- **Found during:** Task 1, on the first served document
- **Issue:** The plan clears descriptions with a schema transformer and tests only the schemas under
  `components`. The served document also held `"summary": "Answers 200 with the readiness of the service, read
  now."` on the operation: the XML comment of the handler. That breaks the plan's truth "no description text
  taken from code comments" and the mitigation of threat T-01-12, and a comment edit would have changed the
  contract that plan 10 compares.
- **Fix:** The test `GetOpenApiDocument_Development_HasNoOperationText`: no operation, parameter or request body
  holds `summary` or `description`, and the description of each answer is the reason phrase of its status code.
  The cause is fixed by deviation 2.
- **Files modified:** `ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs`
- **Verification:** the test failed before the fix and passes after it
- **Committed in:** `9cae0aa`

**2. [Rule 1 - Bug] The package's XML comment source generator**
- **Found during:** Task 1 and the check of the coverage measure after Task 2
- **Issue:** `Microsoft.AspNetCore.OpenApi` ships a source generator. It ran in the API project and, through the
  project references, in the host and the integration test project. It did three things the plan does not want.
  It copied XML comments into the document after the schema transformers had run: the operation summary, and a
  description beside the `$ref` of a property, which is why the planned test `..._HasNoSchemaDescriptions`
  failed against the planned transformer. It compiled the comments of each project into its assembly as
  strings. And its code is counted by the coverage measure of two product assemblies: in a run of the two
  changed test classes the measured complexity was 552 with the generator and 92 without it, and the host
  assembly stood at 6% of lines. The coverage gate of the phase would very likely have failed, and it must not
  be lowered. RESEARCH Pitfall 5 saw the descriptions and recorded "the cause was not found"; this is the
  cause.
- **Fix:** A target in `Directory.Build.targets` removes the analyzer
  `Microsoft.AspNetCore.OpenApi.SourceGenerators` from every project before the compile. It is in the shared
  build file because the generator also reaches the projects that reference the HTTP layer. The test
  `Build_AnyProject_AddsNoXmlCommentCode` fails when the assembly of the HTTP layer, the host or the tests holds
  a type of that generator. A first fix inside the document transformer (a walk that cleared the texts) was
  written in `55721c0` and taken out again in `0b4b67b`: with the generator gone nothing adds text, and
  `OpenApiContract` is the planned one document transformer and two schema transformers.
- **Files modified:** `Directory.Build.targets` (not in the plan's file list),
  `ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs`, the two documents, `ApiContractTests.cs`
- **Verification:** the build test failed before and passes after; the coverage report of the same run holds no
  class of the generator; the solution builds in Release with every warning as an error; the served document
  did not change
- **Committed in:** `75061b4` (test), `0b4b67b` (fix)

**3. [Rule 2 - Missing critical] More proof of strict numbers**
- **Found during:** Task 2
- **Issue:** The plan's test proves that a string is rejected. Nothing proved that a JSON number is still read,
  or that the real host carries the setting.
- **Fix:** The control `JsonContract_NumberAsNumber_IsRead`, and one more assertion in the existing
  `JsonContract_RealHost_UsesSharedSettings`.
- **Files modified:** `ResumeConstructor.Core.IntegrationTests/Json/JsonContractTests.cs`
- **Committed in:** `4a6aecc`

### Other differences from the plan's text

- `ApiContractTests` has 11 tests, not the nine the plan names: the nine, plus the two of deviations 1 and 2.
- The API project document had no folder list, so the plan's "name `OpenApi/` in its folder list" became a new
  small table "Folders" with the four folders of the project.
- The section "Published contract" states one rule the plan does not spell out: a product route is mapped with
  an operation name and one tag. The tests check it for the status route; for a new route it is marked as a
  review item, and the review checklist got two items.
- Checks run beyond the plan's verify commands, with no file changed for them: the architecture test classes
  that read the changed files (`PackageReferenceTests`, `ProjectDocumentationTests`, `SourceFileTests`,
  `TestNameTests`, `MarkdownLinkTests`, `AgentIndexTests`; 20 tests, all passed); the integration test project
  once at the end (59 tests, all passed), because the HTTP layer, the JSON settings and a build file of every
  project changed; one build of the solution; and a coverage run of the two changed test classes only, to see
  which classes the measure counts. The analyzer tests and the other architecture tests were not run.
- The built host was started three times on a free local port with a database file in a temp folder, asked for
  the document and stopped by its process id. The database file was deleted.

---

**Total deviations:** 3 auto-fixed (1 bug, 2 missing critical)
**Impact on plan:** The plan's design is kept: one document transformer and two schema transformers. One file
outside the plan's list changed, the shared build file, and it is the smallest change that removes the cause.
No scope was added beyond tests and the rule text.

## Verification

| Check | Result |
|-------|--------|
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ApiContractTests"` | passed, 11 of 11 |
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*JsonContractTests" "*ApiContractTests"` on the last code commit | passed, 21 of 21 |
| `grep -c "Microsoft.AspNetCore.OpenApi" Directory.Packages.props` | 1 |
| `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode` | exit 0 |
| Project files with a `PackageReference` to the package | only `ResumeConstructor.Core.API.csproj` |
| `code-architecture.md` has the heading "Published contract" | yes |
| The API document names `/openapi/v1.json` and the Development-only rule | yes |
| The integration test project, once | passed, 59 of 59 |
| The six architecture test classes named above | passed, 20 of 20 |

## Threat Model

- T-01-11: `MapOpenApi` is inside `if (app.Environment.IsDevelopment())`; `GetOpenApiDocument_Production_Returns404`
  proves the 404.
- T-01-12: the schema transformer clears descriptions, the document transformer removes the servers, and the
  generator that copied comments is removed from the build. Four tests assert it: no servers, no schema
  description, no operation text, no generator code in an assembly.
- T-01-13: strict number handling; `JsonContract_NumberAsString_IsRejected`.
- T-01-SC: the exact pin `[10.0.16]`, three committed lock files, and the locked restore passes. The package was
  restored from `https://api.nuget.org/v3/index.json`.

No surface outside the threat model was added.

## Issues Encountered

- The first build of the tests failed on four style rules (`IDE0007`, `MA0002` three times) and later on two
  lines over 120 characters. All were fixed in the code.
- `dotnet restore --force-evaluate` wrote every lock file with CRLF line ends, as the summary of plan 01 notes.
  Eight lock files with no change in content showed as modified until they were staged; they are not in a
  commit.

## Notes for the next plans

- **The served document, for plans 10 and 11.** `openapi` is `3.1.1`; `info` is the title and `version`
  `1.0.0`; there is no `servers` member; `tags` is `[{ "name": "service-status" }]`. The operation has `tags`,
  `operationId` and `responses`, with the answer descriptions `OK` and `Internal Server Error`.
  `ServiceStatusResponseDto` has `required: ["status"]` and `status` is a bare `$ref` to `ServiceReadiness`.
  `ProblemDetails` has `type`, `title`, `detail`, `instance` and `traceId` typed `["null", "string"]`, `status`
  typed `["null", "integer"]` with `format: int32`, and no `required` list.
- **No summary and no description on a route.** `WithSummary`, `WithDescription` or a `[Description]` attribute
  on a route or a parameter fails `GetOpenApiDocument_Development_HasNoOperationText`.
- **Branches no test reaches yet** in `OpenApiContract`: the `??=` for a `ProblemDetails` schema with no
  properties, and a member without a pinned name in `PinnedNames`. The converter already rejects such an enum,
  so the second cannot happen through the host.
- **Texts in other files that are stale and were not changed**, because the files are outside this plan: the
  summary of `ProblemDetailsTests` ("the production host still has exactly one route", "Every path other than
  `/health` returns 404") and the code rules line of `src/backend/AGENTS.md`, which lists the topics of the code
  architecture doc without the published contract. No `deferred-items.md` was written for them, so that two
  plans of this wave do not create the same file.

## For the owner

Nothing in this plan needs the owner. One choice is worth knowing about, because it is a build rule the plan did
not name: the XML comment generator of the OpenAPI package is switched off for every project of the backend in
`Directory.Build.targets`. The other way would have been to keep it and filter its code out of the coverage
measure, which weakens a check.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 10 can copy the document from `http://localhost:5080/openapi/v1.json` of a backend started in
  Development and compare the copy with the served one as JSON values.
- Plan 11 gets the names it needs: the operation `getServiceStatus`, the tag `service-status`, the schemas
  `ServiceStatusResponseDto`, `ServiceReadiness` and `ProblemDetails` with `traceId`.
- The coverage gate is measured by the caller at the end of the phase. This plan adds no generated code to the
  measure.

## Self-Check: PASSED

- The created and changed files named above exist on disk.
- The eight commits `0fa040f`, `9cae0aa`, `55721c0`, `75061b4`, `0b4b67b`, `4a6aecc`, `69c616e` and `1f26830`
  are ancestors of HEAD, and the evaluation scope of plan 01-07 resolves to them.
- The key links are present: `MapOpenApi` in `ApiRegistration.cs`, `getServiceStatus` in
  `ServiceStatusEndpoint.cs`.
- No stub pattern is in the files this plan created or changed.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
