---
phase: 01-local-run-and-interface-languages
plan: 10
subsystem: api
tags: [openapi, contract, tooling, prettier, vitest, integration-tests, dotnet]

# Dependency graph
requires:
  - phase: 01-local-run-and-interface-languages
    provides: "Plan 07: the OpenAPI 3.1 document at /openapi/v1.json, served in Development only, and ApiContractTests; plan 05: the tooling test project of the web app"
provides:
  - "The command pnpm run contract:write (tooling/write-contract.ts): it writes the document a running backend serves into contract/api.json, formatted by Prettier"
  - "The committed copy src/frontend/user-app/contract/api.json of the published contract"
  - "RepositoryRoot in the integration tests: the folder with global.json above the test output"
  - "Two tests in ApiContractTests: the copy equals the served document as JSON values, and the copy holds only /api/ paths, no server and no monitoring route"
  - "The section 'The copy in the web app' of the API project document"
affects: [01-11, 01-13, published-contract, generated-client, frontend-docs]

# Actuals: chars/4 over the realized diff
actuals:
  tokens: 6171
  tasks: 2
  commits: 5
plan_head_before: 38c8b35f54c8ba061fd571e9875f1d6f62bcdf05
plan_head_after: 92a94ab40b2f9761a38afa14a0bebd2211b77aa2

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A tooling command that needs a running backend is a script of its own and joins no check: an exported async function that returns the problems, and a script entry that prints them and ends with exit code 1"
    - "A tooling test plays the backend with a node:http server on a free loopback port; no test uses a fixed port"
    - "An integration test reads a committed file of another part of the repository through RepositoryRoot.PathOf"
    - "A backend started only to be read gets a free loopback port and a database file of its own in a temp folder, and is stopped by its own process id"

key-files:
  created:
    - src/frontend/user-app/tooling/write-contract.ts
    - src/frontend/user-app/tooling/write-contract.test.ts
    - src/frontend/user-app/contract/api.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/RepositoryRoot.cs
  modified:
    - src/frontend/user-app/package.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md

key-decisions:
  - "The command formats the served text as it is served and does not rebuild it from parsed values, so every token of the document reaches the copy unchanged"
  - "The command accepts an openapi member that starts with '3.1.', so '3.10.0' is refused; the plan's wording was 'starts with 3.1'"
  - "A base address must be an http or https address; anything else is refused with a message before any request is made"
  - "A request that gets no answer within 30 seconds is reported like an address that does not answer"
  - "A second test checks the copy itself (only /api/ paths, no servers, no monitoring route text), so that truth does not rest only on the equality with the served document"
  - "A missing copy and a differing copy get two messages; both name pnpm run contract:write"

patterns-established:
  - "Contract flow: a change of the HTTP contract is followed by pnpm run contract:write and pnpm run generate in the web app, and the new copy is committed with the change"
  - "Nobody types contract/api.json by hand: the compare test fails on any difference from the served document"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "pnpm run contract:write writes a served OpenAPI 3.1 document to contract/api.json in the layout Prettier accepts, and replaces the copy of an earlier run"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/write-contract.test.ts#a served OpenAPI 3.1 document is written to contract/api.json in the layout Prettier accepts"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/write-contract.test.ts#a written copy replaces the copy of an earlier run"
        status: pass
    human_judgment: false
  - id: D2
    description: "The command writes nothing and reports why when the answer is not JSON, is not an OpenAPI 3.1 document, has a status other than 200, when the address does not answer, or when the base address is not an address; the script ends with exit code 1"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/write-contract.test.ts#an answer that is not JSON writes nothing and is reported"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/write-contract.test.ts#an answer with %s is not an OpenAPI 3.1 document, writes nothing and is reported (6 cases)"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/write-contract.test.ts#an address that does not answer writes nothing and names the backend that must run there"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/write-contract.test.ts#an answer with a status other than 200 writes nothing, reports the status and keeps the old copy"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/write-contract.test.ts#a base address that is not an address writes nothing and is reported"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/tooling/write-contract.test.ts#the script prints the problem and ends with exit code 1 when the address does not answer"
        status: pass
    human_judgment: false
  - id: D3
    description: "The script contract:write is in package.json once, joins no other script, and the plan adds no package"
    verification:
      - kind: other
        ref: "grep -c contract:write src/frontend/user-app/package.json gives 1; the diff of package.json is that one line; pnpm-lock.yaml is unchanged"
        status: pass
    human_judgment: false
  - id: D4
    description: "contract/api.json is committed as the command wrote it from the real backend: openapi 3.1.1, the one path /api/service-status, no server address and no monitoring route"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_HoldsOnlyProductPathsAndNoServer"
        status: pass
      - kind: other
        ref: "corepack pnpm exec prettier --check contract/api.json (exit 0)"
        status: pass
      - kind: other
        ref: "corepack pnpm run check:no-backend-calls (exit 0)"
        status: pass
    human_judgment: false
  - id: D5
    description: "A backend integration test fails when the committed copy differs from the served document, compared as JSON values, and its message names pnpm run contract:write"
    requirement: "I18N-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: other
        ref: "Hand-edit probe: one enum value changed in the copy; the same test failed, 1 of 13, with the message that names the command; the file was restored"
        status: pass
    human_judgment: false
  - id: D6
    description: "The API project document states the flow: the command, where it runs, its default address and its argument, what follows a change of the HTTP contract, and what the compare test does"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class \"*MarkdownLinkTests\" \"*AgentIndexTests\" \"*ProjectDocumentationTests\" \"*SourceFileTests\" \"*TestNameTests\" (18 tests, all passed)"
        status: pass
    human_judgment: true
    rationale: "The tests prove the link and the required sections. Whether the wording of the flow is right is a reading judgement."

# Metrics
duration: 23min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 10: Contract copy for the web app Summary

**One command, `pnpm run contract:write`, writes the OpenAPI 3.1 document that a running backend serves into the web app's `contract/api.json`, formatted by Prettier, and a backend integration test fails when that committed copy differs from the served document as JSON values**

## Performance

- **Duration:** 23 min
- **Started:** 2026-12-30T16:12:34Z
- **Completed:** 2026-12-30T16:36:00Z
- **Tasks:** 2
- **Files modified:** 7 (4 created, 3 changed)

## Accomplishments

- `tooling/write-contract.ts` exports `writeContract(baseAddress, appFolder)`. It reads `/openapi/v1.json`, accepts
  only a `200` answer that is an OpenAPI 3.1 JSON document, formats the served text with the app's Prettier
  settings and writes `contract/api.json`. Every refusal writes nothing and returns one message that names the
  address. The script `contract:write` runs it for `http://localhost:5080`, or for the base address given as its
  one argument, and ends with exit code 1 on a problem. It joins no other script and adds no package.
- `contract/api.json` is committed as the command wrote it from the real backend: `openapi` `3.1.1`, the one path
  `/api/service-status`, three schemas, no `servers` member.
- `ApiContractTests` has two new tests. `OpenApiDocument_CommittedCopy_EqualsTheServedDocument` compares the copy
  with the served document with `JsonNode.DeepEquals`; its message names the command. The second test checks the
  copy itself. `RepositoryRoot` finds the repository root for them.
- The API project document has the section "The copy in the web app" with the flow.

## Task Commits

Both tasks are test-first, so each has a test commit before its implementation commit.

1. **Task 1: The command that writes the contract copy**
   - `f1c1053` (test) 13 tests, all failing on their own assertion against a skeleton that writes nothing
   - `9014f20` (feat) `writeContract`, the script entry and the script `contract:write`
2. **Task 2: Commit the copy of the real document and guard it with a backend test**
   - `4175323` (test) the two compare tests and `RepositoryRoot`; both tests failing because the copy is missing
   - `ad408b6` (feat) `contract/api.json`, written by the command from the real backend
   - `92a94ab` (docs) the flow in the API project document

## Test-first record

| Step | Target test | Evidence | Assessment |
|------|-------------|----------|------------|
| Task 1 red | `a served OpenAPI 3.1 document is written to contract/api.json in the layout Prettier accepts` | JUnit report, exit 1, 13 tests: 13 failed; classifier `RED_EVIDENCE_OK` | All 13 failed on their own assertion about what `writeContract` returns or prints. None was a load, import or fixture fault: the module existed as a skeleton that returns one fixed message |
| Task 1 green | the plan's verify command | exit 0, 13 of 13 | - |
| Task 2 red | `OpenApiDocument_CommittedCopy_EqualsTheServedDocument` | JUnit report, exit 2, 13 tests: 2 failed, 11 passed; `RED_EVIDENCE_OK` | The two new tests failed on the assertion that the copy exists, with the message that names the command. The project compiled and the host started; the 11 existing tests passed |
| Task 2 green | the plan's verify command | exit 0, 13 of 13 | - |
| Task 2 probe | the same test, with `NotReady` changed to `NotReadyX` in the copy | JUnit report, exit 2, 13 tests: 1 failed, 12 passed | Only the compare test failed, with the "differs" message. The second test passed, as it should: the edit added no path, server or route text. The file was restored with `git checkout` |

The first run of Task 1 used the `tap-flat` reporter. The classifier could not read its multi-line diagnostics
("Malformed TAP"), so the same target was run again with the `junit` reporter and that report is the evidence. The
evidence files are under `.gsd/tdd-evidence/01-10/` of the worktree, which git ignores; this table is the record
that stays.

## Files Created/Modified

- `src/frontend/user-app/tooling/write-contract.ts` - the command: `writeContract`, `defaultBaseAddress`,
  `documentPath`, `contractCopyPath` and the script entry
- `src/frontend/user-app/tooling/write-contract.test.ts` - 13 tests against a `node:http` server on a free
  loopback port
- `src/frontend/user-app/package.json` - the script `contract:write`
- `src/frontend/user-app/contract/api.json` - the committed copy, 83 lines
- `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/RepositoryRoot.cs` -
  `FullPath` and `PathOf`
- `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs` - two
  tests, three message constants and two helpers; the file is 478 lines of the 500 allowed
- `src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md` - the section "The copy in the
  web app"

## Decisions Made

- **The served text is formatted, not rebuilt.** The command gives Prettier the text as the backend served it. It
  parses the text only to check it. Every token of the document reaches the copy unchanged, and the compare test
  does not depend on the layout anyway.
- **`3.1.` and not `3.1`.** The plan says the `openapi` member "starts with `3.1`". The command requires `3.1.`,
  so a version `3.10.0` is refused. This is stricter than the plan's text and is covered by a test.
- **Only http and https.** A base address that is not an address, or has another scheme, is refused before any
  request, with a message that shows the default address as the example.
- **A 30 second limit.** An address that accepts the connection and never answers is reported like one that does
  not answer, so the command cannot hang.
- **Two messages.** A missing copy and a differing copy are different mistakes, so each has its own text. Both
  name the command.
- **The copy is checked by itself too.** See the first deviation.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] A test of the copy itself**
- **Found during:** Task 2
- **Issue:** The plan's third truth is "the committed copy holds only /api/ paths and names neither a server
  address nor the monitoring route". The planned test proves it only through the equality with the served
  document and the tests of plan 07 on that document. RESEARCH Pitfall 13 asks for an assertion that no path
  outside `/api/` is published, and the web app's `check:no-backend-calls` searches `contract/` for the text of
  the monitoring route.
- **Fix:** `OpenApiDocument_CommittedCopy_HoldsOnlyProductPathsAndNoServer` reads the copy and asserts it
  directly: at least one path, every path a product path, no `servers` member, and no text of the health route in
  the file.
- **Files modified:** `ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs`
- **Verification:** failed before the copy existed, passes with it
- **Committed in:** `4175323`

**2. [Rule 2 - Missing critical] More refusals of the command than the behaviour list names**
- **Found during:** Task 1
- **Issue:** The behaviour list has four cases. Three more inputs would have ended in a stack trace or a hang
  instead of a message: a base address that is not an address, an answer that is JSON but no object (`null`, an
  array, a number as the version), and an address that accepts the connection and never answers.
- **Fix:** The checks named under Decisions, each with a test except the 30 second limit. Two more tests cover
  what "writes nothing" means when a copy already exists: an old copy is kept on a refusal and replaced on
  success.
- **Files modified:** `tooling/write-contract.ts`, `tooling/write-contract.test.ts`
- **Verification:** 13 of 13 tests pass
- **Committed in:** `f1c1053` (tests), `9014f20` (code)

### Other differences from the plan's text

- The two test commits each hold one file that is not a test: a skeleton of `write-contract.ts` that writes
  nothing, and `RepositoryRoot.cs`. Without them the new tests would have failed on a missing module or a compile
  error, which is not a valid test-first failure.
- The command tests number 13, not four: the four cases of the plan, split and extended as above.
- Checks run beyond the plan's verify commands, with no file changed for them: `tsc -p tsconfig.node.json` and
  `prettier --check` on the new tooling files, and five architecture test classes that read the changed doc and
  source files (`MarkdownLinkTests`, `AgentIndexTests`, `ProjectDocumentationTests`, `SourceFileTests`,
  `TestNameTests`; 18 tests, all passed). The whole backend suite, `pnpm check` and the e2e tests were not run.
- The JUnit report of the backend tests is asked for with `--report-xunit-junit`; `--report-junit` is not an
  option of this test executable and ends the run with exit code 5.

---

**Total deviations:** 2 auto-fixed (2 missing critical)
**Impact on plan:** The plan's design is kept. Both additions are tests and input checks inside the planned
files. No file outside the plan's list changed.

## Verification

| Check | Result |
|-------|--------|
| `cd src/frontend/user-app && corepack pnpm exec vitest run --project tooling tooling/write-contract.test.ts` | passed, 13 of 13 |
| `corepack pnpm exec eslint --max-warnings 0 tooling/write-contract.ts tooling/write-contract.test.ts` | exit 0 |
| `grep -c "contract:write" src/frontend/user-app/package.json` | 1 |
| `package.json` has no new dependency | the diff is the one script line; the lockfile is unchanged |
| `contract/api.json` is tracked; `openapi` is `3.1.1`; `paths` has the one key `/api/service-status` | yes |
| `corepack pnpm run check:no-backend-calls` | exit 0 |
| `corepack pnpm exec prettier --check contract/api.json` | exit 0 |
| `cd src/backend/resume-constructor-core && dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ApiContractTests"` on the last commit | passed, 13 of 13 |
| The compare test failed during the hand-edit probe | yes, 1 of 13 |
| The host listened on a free port the task picked, passed as the command's argument | port 59664; port 5080 was not used |
| Nothing of this task is left running | a request to port 59664 fails to connect; the database folder is deleted; `git status --porcelain` shows no file under `.local/` |

## Threat Model

- T-01-18: the compare test fails on any difference between the copy and the served document. The probe proved
  it for one changed enum value.
- T-01-19: the copy was made from a host that this task started on port 59664 with a database file of its own.
  The command's default is the loopback address of the local backend, another address is an explicit argument,
  only http and https are accepted, and only a `200` answer that is an OpenAPI 3.1 JSON document is written.
- T-01-SC: no package was added. `corepack pnpm install --frozen-lockfile` installed the committed lockfile, and
  the lockfile is unchanged.

No surface outside the threat model was added. The command makes one outbound request to the address its caller
gives, which is the boundary the threat model names.

## Issues Encountered

- **The stop of the host ended more processes than the host.** The plan asks to stop the whole process tree of
  the kept process id. `taskkill /PID 20136 /T /F` ended six processes at about 17:26 local time: the
  `dotnet run` process, three children and two grandchildren. They were gone before they could be named, and the
  host log holds only the 23 lines of the application. The likely members are the host, build nodes that this
  `dotnet run` started, and their console hosts. Build nodes are started for reuse and are shared by every build
  of the same SDK and user, so a build in another worktree that began in the minute before the stop could have
  been using one of them. What was checked afterwards: five build nodes of other sessions, started at 17:10 and
  17:18 under other parents, were still running, so those were not touched. What could not be checked: whether a
  build elsewhere lost a node. A build hit by this would fail with a message about a build node or a compiler
  server that ended, not with a code error, and would pass when run again. No tree stop was made after this
  one.
- The first build of the tests failed on one style rule (`SCR0009`, the indent of a `+` line in a constant). It
  was fixed in the code.
- The first run of the backend tests with a report option ended with exit code 5 and ran no test; see the last
  point under "Other differences".
- A helper script in the shared scratch folder had the same file name as one of another session and was
  overwritten once in each direction. Both were commit guards of the same protocol; the helper of this plan was
  then moved to a folder of its own. No repository file was involved.

## Notes for the next plans

- **The copy, for plan 11.** `contract/api.json` holds `openapi` `3.1.1`; `info` with the title
  `Resume Constructor API` and `version` `1.0.0`; the path `/api/service-status` with `get`, `tags`
  `["service-status"]`, `operationId` `getServiceStatus`, and the answers `200` (`ServiceStatusResponseDto`,
  `application/json`) and `500` (`ProblemDetails`, `application/problem+json`); the schemas `ProblemDetails`,
  `ServiceReadiness` (`enum` `Ready`, `NotReady`) and `ServiceStatusResponseDto`; `tags` with the one name.
  `contract/fake-api.json` is still there, and `orval.config.ts` still reads it.
- **The Commands row.** The app's `docs/README.md` has no row for `pnpm run contract:write` yet. The plan leaves
  it to plan 11, because plan 08 changes that file in this wave. The text of `contract/` in the same document
  ("for now the frontend-owned fake contract") follows there too.
- **The integration tests' document.** `ResumeConstructor.Core.IntegrationTests/docs/README.md` says that
  `Infrastructure/` holds "the factory, the captured log and the test-only route that throws", and its
  Responsibility does not name the published contract or the compare with the committed copy. It was not
  changed, because plan 09 changes that file in this wave. No `deferred-items.md` was written for it, so that
  two plans of this wave do not create the same file.
- **Room in `ApiContractTests.cs`.** The file is at 478 of 500 lines. The next test there needs the helpers moved
  to a file of their own first.
- **Imports.** `write-contract.ts` exports `defaultBaseAddress`, `documentPath` and `contractCopyPath` for a doc
  check or another script that needs the same names.

## For the owner

Nothing in this plan needs the owner. One thing is worth knowing, and it is described in full under "Issues
Encountered": stopping the backend that this plan started also ended processes that may have been shared build
nodes. If a build of another plan of this wave failed at about 17:26 local time with a message about a build
node or a compiler server, this is the probable cause, and running that build again is the fix.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 11 can point the generator at `contract/api.json` and remove the fake contract.
- The backend tests now fail when the HTTP contract changes without a new copy; the message tells what to run.
- The requirement `I18N-01` is shared with other plans of the phase, so it is not marked complete here; the
  caller settles it after the wave.

## Self-Check: PASSED

- The four created and three changed files named above exist on disk.
- The five commits `f1c1053`, `9014f20`, `4175323`, `ad408b6` and `92a94ab` are ancestors of HEAD, and the
  evaluation scope of plan 01-10 resolves to them.
- The key links are present: `contract:write` in `package.json`, `contract/api.json` in `ApiContractTests.cs`.
- No stub pattern is in the files this plan created or changed.
- `STATE.md`, `ROADMAP.md` and `REQUIREMENTS.md` are unchanged.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
