---
phase: 01-local-run-and-interface-languages
plan: 08
subsystem: infra
tags: [ci, github-actions, workflows, dotnet, architecture-tests, rule-matrix, docs]

# Dependency graph
requires:
  - phase: 01-local-run-and-interface-languages
    provides: "Plans 03 and 05: the rule matrix with rows F-35, F-37 and F-38, the rules doc and the app's docs index in their current form; the foundation: WorkflowTests, the four frontend workflow files and the local action setup-dotnet"
provides:
  - "The path filter of the frontend workflow covers the backend solution folder, global.json and the setup-dotnet action, in both triggers"
  - "The e2e job runs the local action setup-dotnet after the check-out, so a built backend is there before the browser tests"
  - "WorkflowTests.FrontendE2eWorkflow_Job_SetsUpDotnetBeforeTheTests and WorkflowTests.Workflows_Everywhere_UseNoContainer"
  - "Three new entries of the pinned list _frontendPaths"
  - "Rule F-35, its matrix row, the CI section of the app docs and 'What CI runs' state the same facts"
affects: [01-13, 01-15, ci, frontend-e2e, phase-33-docker]

# Actuals: chars/4 over the realized diff (git diff with the default context)
actuals:
  tokens: 12618
  tasks: 2
  commits: 3
plan_head_before: 38c8b35f54c8ba061fd571e9875f1d6f62bcdf05
plan_head_after: afcce7e6e7b4640b87f89d96458ab1ba3f68caec

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A workflow test that bans a thing reads every .yml file below .github, comment lines removed, and collects '<file>: <line>' into a list that must be empty"
    - "A step order in a workflow is proved on the trimmed lines of the file: the index of the 'uses:' line is lower than the index of the 'run:' line"
    - "A matrix row is changed inside the column widths of the table, so Prettier leaves every other row as it is"

key-files:
  created: []
  modified:
    - .github/workflows/frontend.yml
    - .github/workflows/frontend-e2e.yml
    - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Workflows/WorkflowTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/docs/README.md
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md
    - src/frontend/user-app/docs/README.md
    - docs/workflow/verification.md

key-decisions:
  - "The no-container test fails on any line outside a comment that names Docker, in any letter case, not only on a line that runs a Docker command: a text scan cannot tell a command position from another, and the wide form also catches a Docker action and a Dockerfile"
  - "The .NET step of the e2e job is the first step after the check-out, before the frontend toolchain setup"
  - "The timeout of the e2e job stays at 20 minutes: the locked restore and the Release build of the whole solution took 19 seconds here"
  - "The e2e workflow name and its test script are constants of WorkflowTests now, used by the pinned script list and by the new step-order test"

patterns-established:
  - "A ban on containers in CI is one test over every workflow and local action file; Phase 33 changes that test and rule F-35 together when Docker arrives"

requirements-completed: [I18N-01]

# Coverage metadata: one entry per shipped deliverable
coverage:
  - id: D1
    description: "The frontend workflow runs on a change of the backend solution folder, of global.json and of the setup-dotnet action, on pull requests and on pushes to main, and the pinned list of WorkflowTests holds the same nine entries in the same order"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests.Workflows.WorkflowTests.FrontendWorkflow_Entry_HasTriggersPathFilterAndConcurrency"
        status: pass
    human_judgment: false
  - id: D2
    description: "The e2e job sets up .NET with the repository's setup-dotnet action before the step that runs the browser tests"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests.Workflows.WorkflowTests.FrontendE2eWorkflow_Job_SetsUpDotnetBeforeTheTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "No workflow and no local action uses a service container, a job container or Docker, and a test fails when one does"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests.Workflows.WorkflowTests.Workflows_Everywhere_UseNoContainer"
        status: pass
    human_judgment: false
  - id: D4
    description: "Rule F-35, its matrix row, the CI section of the app docs and the verification doc name the backend solution folder, global.json, the setup-dotnet action and the ban on containers"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/frontend/user-app && corepack pnpm run check:matrix && corepack pnpm exec prettier --check docs"
        status: pass
      - kind: other
        ref: "dotnet test --project src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests -c Release (35 tests: links, index tree, workflows)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The changed workflows run green on GitHub: the e2e job installs the SDK, restores and builds the backend inside its 20 minutes"
    verification: []
    human_judgment: true
    rationale: "A workflow file is only run by GitHub. This run proves the text of the files with tests; the first real run is the pull request of the phase."

# Metrics
duration: 13min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 08: CI follows the real backend Summary

**The frontend workflow now also runs on a change of the backend solution folder, `global.json` and the
`setup-dotnet` action; its e2e job builds the backend with that action before the browser tests; and a new
workflow test fails on a service container, a job container or Docker in any workflow or local action.**

## Performance

- **Duration:** 13 min
- **Started:** 2026-12-30T16:11:48Z
- **Completed:** 2026-12-30T16:25:35Z
- **Tasks:** 2
- **Files modified:** 8

## Accomplishments

- The path filter of `.github/workflows/frontend.yml` has nine entries in both triggers. The three new ones follow
  the six existing ones: `src/backend/resume-constructor-core/**`, `global.json` and
  `.github/actions/setup-dotnet/**`. The pinned list `_frontendPaths` of `WorkflowTests` holds the same nine, in
  the same order.
- `.github/workflows/frontend-e2e.yml` has the step "Set up .NET, restore and build" right after the check-out. It
  uses the local action `./.github/actions/setup-dotnet`: the SDK of `global.json`, a locked restore and a Release
  build. Until plan 13 the step only builds the backend; from plan 13 on the browser tests start the built host.
- Two new tests in `WorkflowTests`: `FrontendE2eWorkflow_Job_SetsUpDotnetBeforeTheTests` and
  `Workflows_Everywhere_UseNoContainer`. The class has nine tests now.
- Rule F-35, matrix row F-35, the CI section of `src/frontend/user-app/docs/README.md` and "What CI runs" in
  `docs/workflow/verification.md` state the new path filter, the .NET step and the ban on containers.

## Task Commits

Each task was committed atomically. Task 1 is test-first, so it has two commits.

1. **Task 1: The workflow tests and the workflow files change together**
   - `b5cfc56` (test): the three new entries of `_frontendPaths`, the two new tests, the document of the test project
   - `14053e1` (feat): the path filter entries in both triggers and the .NET step of the e2e job
2. **Task 2: Rule F-35, its matrix row and the CI docs follow** - `afcce7e` (docs)

**Plan metadata:** the commit that adds this file (docs: complete plan)

## Files Created/Modified

- `.github/workflows/frontend.yml` - three more path entries under `push` and under `pull_request`
- `.github/workflows/frontend-e2e.yml` - the step that uses `./.github/actions/setup-dotnet`
- `src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Workflows/WorkflowTests.cs` - the
  pinned list, two new tests, the helper `UsesContainer`, and the constants `E2eWorkflow`, `E2eScript`,
  `SetupDotnet` and `DockerName`
- `src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/docs/README.md` - the row of the
  `Workflows/` folder names the two new proofs
- `src/frontend/user-app/docs/rules.md` - the text of "CI runs every frontend check on three engines"
- `src/frontend/user-app/docs/rule-matrix.md` - row F-35 only: mechanism, scope and proofs
- `src/frontend/user-app/docs/README.md` - the section "CI"
- `docs/workflow/verification.md` - the frontend row of "What CI runs" and the sentence below the table

## Decisions Made

- **The no-container test is wider than "a line that runs a Docker command".** It fails on a `services` key, on a
  `container` key, and on any line outside a comment that holds the word `docker` in any letter case. A test that
  reads text cannot tell where a command starts inside a multi-line `run` block, after `sudo` or after `&&`. The
  wide form needs no such knowledge, and it also fails on a Docker action (`uses: docker://…`, `using: docker`)
  and on a Dockerfile. The cost: a step name or a description that mentions Docker fails too, and is reworded.
  The docs say "a line that names Docker", so the rule text and the test agree.
- **Where the .NET step sits.** It is the first step after the check-out, as in the two backend workflows. The
  frontend docs said "every job first runs `setup-frontend`"; they now say that the e2e job runs `setup-dotnet`
  before it.
- **The timeout of the e2e job stays at 20 minutes.** The plan asks to check it against a Release build. Here the
  locked restore took 2 seconds and the Release build of the whole solution 17 seconds, with the packages already
  on the machine. A cold runner adds the SDK download and the package download; the `backend-integration` job
  does the same setup plus the integration tests inside 25 minutes. This number is first proved by the pull
  request of the phase.
- **No existing filter entry was removed**, also not the entry for the workflow tests folder, which the solution
  folder now covers. The plan's table of choices says so.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The document of the test project names the two new proofs**
- **Found during:** Task 1
- **Issue:** `ResumeConstructor.Core.ArchitectureTests/docs/README.md` lists what the tests of each folder prove.
  The plan's file list does not hold that document, so its row for `Workflows/` would have left out the .NET step
  and the ban on containers.
- **Fix:** one row was extended: "no workflow and no local action uses a container or names Docker" and "the e2e
  workflow sets up .NET before the browser tests".
- **Files modified:** `src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/docs/README.md`
- **Verification:** the whole `ArchitectureTests` project passed (35 tests), the link tests included. No plan of
  this wave and no later plan of the phase lists this file.
- **Committed in:** `b5cfc56`

**2. [Rule 1 - Bug] The app docs said that every job runs `setup-frontend` first**
- **Found during:** Task 2
- **Issue:** with the .NET step right after the check-out, "Every job first runs the `setup-frontend` action" in
  the app's CI section and "each called job runs `setup-frontend` first" in row F-35 were no longer true for the
  e2e job.
- **Fix:** both sentences say "runs `setup-frontend` and then its script", and name the `setup-dotnet` step of the
  e2e job before it.
- **Files modified:** `src/frontend/user-app/docs/README.md`, `src/frontend/user-app/docs/rule-matrix.md`
- **Verification:** `check:matrix` and `prettier --check docs` passed.
- **Committed in:** `afcce7e`

### Other points

- **A sentence beyond the task list, in a file the plan names:** `docs/workflow/verification.md` now also says
  "No job uses a container or Docker" below the table, beside the sentence about timeouts and permissions.
- **Checks beyond the verify commands:** the whole `ArchitectureTests` project was run twice after the docs changed
  (35 tests, under two seconds), because `docs/workflow/verification.md` asks for it after a Markdown change. The
  backend solution was restored and built once, to time the Release build for the timeout decision. No other test
  project, no `pnpm check` and no e2e test was run.

---

**Total deviations:** 2 auto-fixed (1 missing critical, 1 bug)
**Impact on plan:** both keep a document true to the changed workflow. No rule, test or check was weakened.

## TDD

Task 1 is marked for test-first work. The plan type is `execute`, so the gate of a whole TDD plan does not apply;
the cycle of the task was followed.

| Step | Target test | Evidence | Assessment |
|------|-------------|----------|------------|
| Red | `FrontendWorkflow_Entry_HasTriggersPathFilterAndConcurrency` | JUnit report, exit 2, 9 tests: 2 failed, 7 passed; classifier `RED_EVIDENCE_OK` | Failed on its own assertion: the expected trigger block with nine entries is not in `frontend.yml` |
| Red | `FrontendE2eWorkflow_Job_SetsUpDotnetBeforeTheTests` | the same run; `RED_EVIDENCE_OK` | Failed on its own assertion: the index of the step was -1, "frontend-e2e.yml has no step 'uses: ./.github/actions/setup-dotnet'" |
| Guard, seen failing | `Workflows_Everywhere_UseNoContainer` | JUnit report of a run with three scratch lines, exit 2, 9 tests: 3 failed; `RED_EVIDENCE_OK` | The test passes on the committed tree, as the plan expects: it guards a state that already holds. With a scratch `services:` key in `frontend-static.yml`, a scratch `container:` key in `backend-integration.yml` and a scratch `run: sudo docker compose up -d` in the `setup-frontend` action it failed and named exactly these three lines with their files |
| Green | all nine tests of `WorkflowTests` | exit 0, 9 of 9 passed | After the three filter entries and the .NET step were added |

Semantic assessment of each record: the build succeeded, the target test ran and failed on its planned assertion,
and the other tests of the class passed, so there was no load, build or fixture fault. The first classifier call
returned `INVALID_RED` (`no_target_test_failure`) for both red records, because the record named the target by its
method name and the report writes the full name, namespace and class included. The records were written again
with the full name, on the same unchanged report, and passed. The three scratch lines were removed with
`git checkout` of those three files, and `git status` showed only the test file afterwards. The evidence files are
under `.gsd/tdd-evidence/01-08/` of the worktree, which git ignores; this table is the lasting record.

No refactor commit: the green code needed no cleanup.

## Verification

| Check | Result |
|-------|--------|
| Task 1 red: `--filter-class "*WorkflowTests"` on the changed tests and the unchanged workflows | exit 2; 2 of 9 failed, the two planned ones |
| Probe: scratch `services:`, `container:` and Docker command lines | `Workflows_Everywhere_UseNoContainer` failed and named all three; the lines were removed |
| Task 1 verify: `cd src/backend/resume-constructor-core && dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*WorkflowTests"` | exit 0; 9 of 9 passed |
| `grep -c "global.json" .github/workflows/frontend.yml` | 2 (one line per trigger) |
| `grep -c "setup-dotnet" .github/workflows/frontend-e2e.yml` | 1 |
| Task 2 verify: `corepack pnpm run check:matrix` | "Rule matrix check passed" |
| Task 2 verify: `corepack pnpm exec prettier --check docs` | "All matched files use Prettier code style!" |
| Row F-35 names both new tests with namespace and class | yes, both full names are in its proofs cell |
| The rule text, the row, the app's CI section and the verification doc name the backend solution folder, `global.json` and the `setup-dotnet` action | yes; the row names the folder as the filter entry `src/backend/resume-constructor-core/**` |
| The whole `ArchitectureTests` project after the docs changed | exit 0; 35 of 35 passed |
| The matrix diff | one line changed; row F-35 keeps the line length 4643 of the other rows |

Not run here, by the rules of this run: the whole backend solution's tests, `pnpm check`, `pnpm check:full` and
the e2e suite. The workflows themselves run on the pull request of the phase.

## Threat Model

- T-01-20: the new step uses the repository's own local action `./.github/actions/setup-dotnet`, which the path
  filter now covers too. The existing tests still hold for every workflow: read-only permissions, a timeout per
  job, the pinned runner and commit-pinned actions; all passed.
- T-01-21: the path filter of the frontend workflow covers `src/backend/resume-constructor-core/**` and
  `global.json` in both triggers, and `FrontendWorkflow_Entry_HasTriggersPathFilterAndConcurrency` pins the list.
- T-01-SC: no package was added. `pnpm install --frozen-lockfile` and the locked .NET restore changed no lock
  file; `git status` was clean after both.

No surface outside the threat model was added.

## Issues Encountered

- The JUnit report of this test runner writes a test's name with its namespace and class, so a red record names
  its target that way (see TDD).
- The scope cell of row F-35 has 500 characters, and the widest scope cell of the table has 503. A longer text in
  that cell makes Prettier pad every row of the table again.

## Known Stubs

None.

## Notes for the next plans

- Plan 13 changes the Playwright setup so that the browser tests start the backend the e2e job has built. The
  step is "Set up .NET, restore and build", before "Set up pnpm, Node and the packages"; the build is Release.
- A workflow or action line that holds the word `docker`, also in a step name or a description, fails
  `Workflows_Everywhere_UseNoContainer`. Phase 33 changes that test, rule F-35 and its row together.
- Room left in row F-35 before the other matrix rows must be padded again: mechanism 380 characters, scope 3,
  proofs 1532.
- The frontend docs still say "`pnpm dev` needs no backend" and "MSW answers the API calls" in the section
  "Commands"; plan 13 owns those sentences.
- A JUnit report of a test run: `--report-xunit-junit --report-xunit-junit-filename <name> --results-directory <folder>`;
  the target of a red record is `<namespace>.<class>.<method>`.

## For the owner

Nothing in this plan needs the owner.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- CI is ready for browser tests that start the real backend: the e2e job has a built backend, and a backend change
  runs the frontend workflow.
- Open until the pull request of the phase: the first real run of the changed workflows on GitHub, and with it the
  20-minute timeout of the e2e job on a cold runner.

## Self-Check: PASSED

- The eight changed files exist in the worktree.
- The commits `b5cfc56`, `14053e1` and `afcce7e` are ancestors of `HEAD`; the scope check of the plan lists all
  three, and the commit count from the recorded base is 3.
- Every acceptance criterion of both tasks and both plan-level checks were run again after the last change and
  passed.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
