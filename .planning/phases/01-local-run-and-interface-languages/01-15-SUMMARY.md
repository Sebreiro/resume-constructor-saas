---
phase: 01-local-run-and-interface-languages
plan: 15
subsystem: docs
tags: [readme, local-run, sqlite, openapi, decision-record, vite, dotnet-run]

# Dependency graph
requires:
  - phase: 01-local-run-and-interface-languages
    provides: "Plan 13: the dev-server forward of /api/ to BACKEND_URL (default http://localhost:5080) and browser tests on ports 5081 and 5174; plan 09: the published contract, contract:write and the compare test; plan 06: the backend with Database:Path and the status route"
provides:
  - "The start steps in the root README: the needs, two commands in two terminals, the one address http://localhost:5173, the forward and BACKEND_URL"
  - "The part 'Local data' of the README: the SQLite file under .local/data/, the failed start, the abandoned migration lock"
  - "The repository-wide record 0003: the one address, the shape of /api, the contract flow, where each kind of text lives, and the framework reference of Application and DAL"
  - "A verification doc that says what the tests need (no container; .NET SDK and ports 5081 and 5174 for the browser tests) and what a changed HTTP contract needs"
  - "Side indexes and an architecture overview that describe the run and the contract as they are now"
affects: [phase-01-verification, every later phase that adds a route, a text or a start step]

# Actuals: chars/4 over the changed lines of the realized diff (16011 characters in 6 paths)
actuals:
  tokens: 4003
  tasks: 2
  commits: 2
plan_head_before: 385c170af2d64ee79b4be764867689e3eac108d9
plan_head_after: 4b9d42aa0f6ba8a0767684d31e7c66dbc92e7565

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "The root README holds every start step; the side indexes and the verification doc link to it and repeat none"
    - "A repository-wide record states a rule, names what enforces it, and links the side doc that holds the detail"
    - "A walk of documented steps stops the listener of each port by its own process id, after checking that the process descends from a program the walk started"

key-files:
  created:
    - docs/architecture/decisions/0003-one-address-and-the-api-contract.md
  modified:
    - README.md
    - docs/workflow/verification.md
    - docs/architecture/README.md
    - src/backend/AGENTS.md
    - src/frontend/AGENTS.md

key-decisions:
  - "The README splits 'Start the product' (the steps), 'Local data' and 'Build and check'; the build and test commands stay, outside the start steps"
  - "The steps for a changed HTTP contract are their own section of the verification doc, 'A changed HTTP contract', because the doc has no part named 'Before a pull request'"
  - "The verification doc links the frontend rule F-11 for the contract flow, and the architecture overview links record 0003"
  - "Record 0003 names the three text checks by what they do and by the headings of their rules, and links the frontend rules doc as a file with no anchor"
  - "The walk stops the host and the dev server by their own process ids and never kills the tree of dotnet run, so build nodes that other builds share stay alive"

patterns-established:
  - "A doc that names a port or an address of the local run takes it from the README steps: 5173 is opened, 5080 is the forward target, 5081 and 5174 belong to the browser tests"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "The root README takes a developer from a fresh checkout to the open page: the needs, two commands in two terminals, the one address http://localhost:5173, the forward of /api/ to http://localhost:5080 and BACKEND_URL; no step needs Docker, a container or a database server"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "the walk of the README steps on the default ports: dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot and corepack pnpm dev, then GET http://localhost:5173/api/service-status answered 200 with the status Ready after 6 s"
        status: pass
      - kind: other
        ref: "grep -c 'localhost:5173' README.md (2); grep -c 'BACKEND_URL' README.md (1); the only line that names Docker, a container or a database server is the one that says none is needed"
        status: pass
    human_judgment: true
    rationale: "A program checked the commands, the ports and the forward. That the page opens in a real browser, shows the ready line and keeps the chosen language after a reload is the owner's walk (success criterion 1)."
  - id: D2
    description: "The README says where the local database file is made, that it is made at the first start, what a failed start prints, and how to get rid of an abandoned migration lock"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "the walk: .local/data/resume-constructor.db did not exist before the start and existed after it, 4096 bytes with the header 'SQLite format 3'; git check-ignore names the rule /.local/"
        status: pass
    human_judgment: true
    rationale: "The file and its place are proven. The failed start is proven by the backend's integration tests of an earlier plan, and the advice about the migration lock comes from the EF Core docs; neither was exercised here."
  - id: D3
    description: "The verification doc, the backend index and the frontend index describe the product as it now starts and is tested, and link the README steps"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation (7 of 7)"
        status: pass
      - kind: other
        ref: "grep -n '5081\\|5174\\|contract:write' docs/workflow/verification.md (lines 39 and 50); no doc outside the decision records says that the dev server needs no backend"
        status: pass
    human_judgment: true
    rationale: "The tests prove the links and the index tree. Whether the wording reads right is a reading judgement."
  - id: D4
    description: "Record 0003 states the one address, the shape of /api, the contract flow and where each kind of text lives, with what enforces each part, and notes the framework reference of Application and DAL; the architecture overview links it and no longer says that the backend publishes no OpenAPI document"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation (7 of 7: DecisionRecordTests, MarkdownLinkTests, AgentIndexTests)"
        status: pass
      - kind: other
        ref: "grep -c '0003-one-address-and-the-api-contract.md' docs/architecture/README.md (2); grep -c -i 'does not publish an OpenAPI' docs/architecture/README.md (0)"
        status: pass
    human_judgment: true
    rationale: "The tests prove the form of the record and its links. Whether the record states the decisions rightly is a reading judgement, and one heading it quotes is written by plan 14 in the same wave."

# Metrics
duration: 10min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 15: The documented start and the repository-wide record Summary

**The root README now takes a developer from a fresh checkout to the open page with two commands and one address,
`http://localhost:5173`, and those steps were walked once on the default ports: the status answered `Ready`
through the dev server's forward and the SQLite file appeared under `.local/data/`. Record 0003 states the one
address, the shape of `/api`, the contract flow and where each kind of text lives.**

## Performance

- **Duration:** 10 min
- **Started:** 2026-12-30T18:53:01Z
- **Completed:** 2026-12-30T19:03:00Z
- **Tasks:** 2
- **Files changed:** 6 paths: 1 created, 5 changed

## Accomplishments

- `README.md` has the part "Start the product": what is needed (the .NET SDK of `global.json`, the pinned Node
  and pnpm; no Docker, no container and no database server), then four numbered steps: two terminals,
  `dotnet run` for the CompositionRoot project, `pnpm install --frozen-lockfile` and `pnpm dev` in the app
  folder, and the address `http://localhost:5173` with what the page shows. It says that the dev server forwards
  `/api/` to `http://localhost:5080`, that `BACKEND_URL` changes the target, and, in one line, that an old mock
  service worker is unregistered once when the page shows stale data.
- `README.md` has the part "Local data": the file `.local/data/resume-constructor.db`, made at the first start
  with the migrations applied by the backend itself; git skips the folder; `Database:Path` and `Database__Path`;
  a start that cannot make or open the file ends with one error line that names the full path; an abandoned
  migration lock is removed by stopping the backend and deleting the file.
- The repository map of the README says what the backend and the app are in the local run.
- `docs/workflow/verification.md` says that the backend tests need no container and use SQLite files in the temp
  folder, that the browser tests start their own backend and dev server on ports 5081 and 5174 and so need the
  .NET SDK, and, in the new section "A changed HTTP contract", that such a change needs
  `pnpm run contract:write` and `pnpm run generate` in the same pull request. "Local runs on Windows" is
  unchanged.
- `src/backend/AGENTS.md`: the row of the run command names the address, the database file and
  `GET /api/service-status`, and one sentence links the README steps.
- `src/frontend/AGENTS.md`: one paragraph says that the app runs against the real backend and links the same
  steps. The file held no sentence that the app runs with no backend.
- `docs/architecture/decisions/0003-one-address-and-the-api-contract.md` is the repository-wide record, with the
  four parts, what enforces each, links to the side docs, the note about the framework reference of
  `Application` and `DAL`, and seven consequences.
- `docs/architecture/README.md` links the record in its list and describes the contract flow in two sentences in
  place of "the backend does not publish an OpenAPI document yet".

## Task Commits

1. **Task 1: The start steps in the root README, and the docs that follow them** - `551fa71` (docs)
2. **Task 2: The repository-wide record of the address, the API shape, the contract flow and the homes of text** -
   `4b9d42a` (docs)

## The walk of the README steps

Run once, from the root of this checkout, on the default ports, with no setting besides the two commands.

| Step | Result |
|------|--------|
| Before the start | Nothing answered and nothing listened on ports 5080 and 5173; `.local/data/resume-constructor.db` did not exist |
| Backend | `dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot` |
| App | `corepack pnpm dev` in `src/frontend/user-app` (`corepack pnpm install --frozen-lockfile` ran before, exit 0) |
| `GET http://localhost:5173/api/service-status` | `200` with `{"status":"Ready"}`, 6 s after the start |
| The same route on `http://localhost:5080` | `200`: the launch profile gives the address the README names |
| `GET http://localhost:5173/` | `200`, the app's HTML with the root element |
| The database file | `.local/data/resume-constructor.db`, 4096 bytes, header `SQLite format 3`; git ignores it by the rule `/.local/` |
| The stop | The host `ResumeConstructor.Core.CompositionRoot.exe` (the listener of 5080) was ended by its own process id, and `dotnet run` ended by itself. The dev server (the listener of 5173, `node.exe`) was ended with the processes under it, and the package manager above it ended by itself |
| After the stop | No listener and no answer on ports 5080 and 5173; no host process left |

Each listener was stopped only after a process list showed that it descends from a program the walk started. No
other process was stopped.

## Files Created/Modified

- `README.md` - the repository map, "Start the product", "Local data", "Build and check"
- `docs/workflow/verification.md` - what the tests need, "A changed HTTP contract", one more sentence under
  "What CI runs"
- `src/backend/AGENTS.md` - the row of the run command and the link to the README steps
- `src/frontend/AGENTS.md` - the paragraph about the real backend and the link to the README steps
- `docs/architecture/decisions/0003-one-address-and-the-api-contract.md` - the new record
- `docs/architecture/README.md` - the contract paragraph and the list of records

## Decisions Made

- **Three parts in the README.** "Start the product" holds only what a developer does to see the page. The build
  and test commands that the old "Build and run" part held stay, under "Build and check".
- **`pnpm` and `corepack pnpm`.** The README writes `pnpm`, as the plan asks, and says in one sentence that
  `corepack pnpm` is the same command where `corepack enable pnpm` was not run.
- **The node setup doc.** It gives a Node to the planning tool and puts it on no `PATH`, so the README names it
  for what it is and keeps the app's own needs: the Node of `.node-version` and the pnpm of `packageManager`.
- **"A changed HTTP contract" is its own section of the verification doc.** The doc has no part named "Before a
  pull request"; the steps are three and numbered, and they link the README for the start of the backend.
- **The record names the first of the three text rules by its planned heading**, "Screen text lives in the
  translation files", and links the frontend rules doc as a file with no anchor, as the plan chose.
- **E-mails in the record.** One bullet says that no e-mail exists yet and that e-mail texts will be the one kind
  of user text the backend holds, as the phase's decisions say. It names no phase.

## Deviations from Plan

### Auto-fixed Issues

None.

### Other differences from the plan's text

- **The walk stops each program by its own process id, not by a tree kill of `dotnet run`.** The plan's verify
  command ends the whole tree of `dotnet run` with `taskkill /T /F`. The caller of this run asked for a narrower
  stop, because a tree kill of `dotnet run` in an earlier plan ended build nodes that other builds can share, and
  plan 14 builds in the same wave. The walk here did what the verify command does, in the same order: the same
  pre-check of ports 5080 and 5173, the same two commands, the same address, the same test for `200` with
  `"Ready"`, the same check of the database file. It differs in the stop (above), in the time limit (300 s of
  wall time, where the command tries 100 times), and in three more checks (no listener in `netstat`, the route on
  port 5080, the page itself). The Documentation tests then ran with the command of the plan, unchanged.
- **The backend was built once before the walk** (`dotnet build` of the CompositionRoot project), so the start of
  the walk was short. The command of the walk is the README's, with no `--no-build`.
- **The verification doc links rule F-11, not record 0003,** for the contract flow. Task 1 is committed before the
  record exists, and a link to a missing file fails `MarkdownLinkTests`. Record 0003 links that section of the
  verification doc.

---

**Total deviations:** 0 auto-fixed.
**Impact on plan:** none on scope. The stop of the walk is narrower than the plan's, by the caller's instruction;
what the walk proves is the same.

## Verification

| Check | Result |
|-------|--------|
| The walk of the README steps on the default ports | passed (table above) |
| Nothing answers on ports 5080 and 5173 after the walk | passed; checked again after the last commit |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation` after Task 1 | 7 of 7, exit 0 |
| The same command after Task 2 | 7 of 7, exit 0 |
| `grep -c "localhost:5173" README.md`; `grep -c "BACKEND_URL" README.md` | 2; 1 |
| The README names `.local/data/`; it names Docker, a container or a database server | yes; only in the line "No Docker, no container and no database server." |
| `docs/workflow/verification.md` names 5081, 5174 and `pnpm run contract:write` | yes (lines 39 and 50) |
| `grep -c "0003-one-address-and-the-api-contract.md" docs/architecture/README.md` | 2 |
| `docs/architecture/README.md` says that the backend does not publish an OpenAPI document | no |
| The record: one `Status:` line, Context, Decision, Consequences, the four parts, the framework reference | yes |
| Claims of the record checked against the code | the test `OpenApiDocument_CommittedCopy_EqualsTheServedDocument` exists; `e2e/app.spec.ts` compares the origin of the status response with the page's; `e2e/language.spec.ts` asserts the same address after each switch and reload |

Not run, and why:

| Check | Why |
|-------|-----|
| The whole backend suite, `pnpm check`, `pnpm check:full`, the e2e suite | The caller runs them once at the end of the phase |
| `pnpm run format:check`, `pnpm run check:matrix` | No file under `src/frontend/user-app/` changed |

## Threat Model

- T-01-29: the walk started both programs with the commands of the README on their default ports and read the
  status through the app's address. A wrong port or a wrong default forward in the README would have failed it.
  No step and no default had to be corrected.
- T-01-35: the walk started nothing until it saw that ports 5080 and 5173 were free. It kept the process ids of
  the two programs, stopped only processes under them, and saw no listener on either port afterwards.
- T-01-SC: no package was added. `corepack pnpm install --frozen-lockfile` installed the committed lockfile, and
  the backend restored the committed lock files.

No surface outside the threat model was added: the plan changes Markdown only.

## Issues Encountered

None. No check was weakened, no package was installed outside the lockfiles, and no commit skipped the hooks.

## Notes for the caller

- **One heading that the record quotes is written by plan 14:** "Screen text lives in the translation files".
  After both plans are merged, check that `src/frontend/user-app/docs/rules.md` has exactly that heading. When it
  differs, the sentence in "Where each kind of text lives" of record 0003 is corrected in place.
- **The walk left its database file** in this worktree: `.local/data/resume-constructor.db` with its `-shm` and
  `-wal` files. Git ignores them, and the plan does not ask to remove them.
- **Requirement I18N-01 is shared with plan 14,** so it stays open until that plan finishes. `STATE.md`,
  `ROADMAP.md` and `REQUIREMENTS.md` are unchanged.
- The builds of this plan are in this worktree only: Debug for the host, Release for the architecture tests.

## For the owner

- **Walk the steps once by hand** (success criterion 1): on a fresh checkout follow the root `README.md`, open
  `http://localhost:5173`, switch the language and reload. A program checked the commands, the ports and the
  forward. What stays for a person is the page in a real browser: that it opens, shows "The service is ready.",
  and keeps the chosen language after a reload.
- **A browser that opened the app before** can still hold the old mock service worker. Unregister it once in the
  developer tools; the README says so.
- **The wording of record 0003 and of the changed docs** is checked for links and for the parts of a record.
  Whether it states the decisions as the owner means them is a reading judgement.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- The documented start exists and is proven on the default ports. Every later phase starts the product with the
  same two commands.
- Record 0003 is the place a later phase reads before it adds a route, changes the contract or adds a text.
- Open: the owner's walk in a browser, and the heading of plan 14 named above.

## Self-Check: PASSED

- The 1 created and the 5 changed files of this summary exist in the worktree.
- The two task commits `551fa71` and `4b9d42a` are ancestors of HEAD.
- `check evaluation-scope --plan 01-15 --commits-only` resolves the plan's commits on this branch.
- The coverage block is read by `uat classify-coverage`: 4 deliverables, each presented to a person.
- The acceptance criteria of both tasks were run again after the last task commit and hold.
- `STATE.md`, `ROADMAP.md` and `REQUIREMENTS.md` are unchanged: the plan's commits change the six doc paths and
  this summary.
- No listener on ports 5080 and 5173 after the last commit.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
