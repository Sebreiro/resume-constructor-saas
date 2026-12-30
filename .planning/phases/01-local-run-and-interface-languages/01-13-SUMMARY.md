---
phase: 01-local-run-and-interface-languages
plan: 13
subsystem: testing
tags: [vite, playwright, msw, vitest, sqlite, ef-core, i18next, rule-matrix, decision-record]

# Dependency graph
requires:
  - phase: 01-local-run-and-interface-languages
    provides: "Plan 12: the start screen at / under a page header with the language select, and main.tsx awaiting initI18n(); plan 11: the four mock scenarios; plan 06: the backend with Database:Path and the status route; plan 08: the e2e CI job with the setup-dotnet action"
provides:
  - "The dev-server forward: every request under /api/ goes to BACKEND_URL, by default http://localhost:5080"
  - "A main.tsx that imports no mock code; the mock worker starts with the ready scenario and reads no search parameter"
  - "public-dev served only to the component test project; the dev server and the build have no public folder"
  - "A Playwright setup that starts the backend (port 5081, Development, a new SQLite file per run) and the dev server (port 5174) itself and reuses nothing"
  - "e2e/app.spec.ts: the ready text from the real backend through the app's own origin, and the page box geometry"
  - "e2e/language.spec.ts: the switch to Spanish, the saved choice after a reload, and the first visit in Spanish"
  - "The texts of rules F-12 and F-13, their matrix rows, the reason of FX-03, and frontend record 0002"
affects: [01-14, 01-15, e2e, dev-server, mock-worker, frontend-docs, ci-e2e]

# Actuals: chars/4 over the changed lines of the realized diff (43735 characters in 16 paths; three of the
# changed lines are rows of the rule matrix, each several thousand characters long)
actuals:
  tokens: 10934
  tasks: 3
  commits: 6
plan_head_before: 2276fb04bb2f6c446a177083a2f479ae5f648ae6
plan_head_after: 5de4343e51830dd753deafa04e6f25335e5d63d5

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "The browser tests start their own backend and dev server on ports of their own and never reuse a running program"
    - "A web server command of the Playwright config names the tool itself (dotnet, vite) and no package manager"
    - "The public folder of the mock worker is a setting of the component test project, not of the Vite config"
    - "A browser test proves 'no reload' by comparing performance.timeOrigin before and after the action"

key-files:
  created:
    - src/frontend/user-app/e2e/language.spec.ts
    - src/frontend/user-app/docs/decisions/0002-dev-and-e2e-use-the-real-backend.md
  modified:
    - src/frontend/user-app/vite.config.ts
    - src/frontend/user-app/vitest.config.ts
    - src/frontend/user-app/playwright.config.ts
    - src/frontend/user-app/src/app/main.tsx
    - src/frontend/user-app/src/api/mock-worker.ts
    - src/frontend/user-app/src/api/mock-worker.test.ts
    - src/frontend/user-app/src/api/mock-scenarios.ts
    - src/frontend/user-app/e2e/app.spec.ts
    - src/frontend/user-app/e2e/fixtures.ts
    - src/frontend/user-app/e2e/foreign-origin-guard.spec.ts
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/decisions/0001-frontend-stack.md

key-decisions:
  - "The public folder public-dev is set on the component test project of vitest.config.ts; the project setting takes effect, so vite.config.ts needs no signal of a test run and sets publicDir to false"
  - "The forward target is read once as BACKEND_URL with the default http://localhost:5080, and only the prefix /api/ is forwarded"
  - "The browser tests name the backend project by an absolute path built from the config file's own place, so the command does not depend on the folder the run starts in"
  - "The status test also asserts that the response did not come from a service worker, as the proof that no mock answers in the browser tests"
  - "The helper isMockScenarioName is removed with the search parameter; the scenario names and the type stay for the component tests"

patterns-established:
  - "An e2e test reads the app's origin from the open page and compares the origin of an API response with it"
  - "A decision record that replaces one statement of an older record says so, and the older record gains one dated note and no other change"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "pnpm dev forwards every request under /api/ to the backend, by default http://localhost:5080, and BACKEND_URL changes the target; a path outside /api/ is not forwarded"
    requirement: "I18N-01"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/app.spec.ts#the start screen shows the ready text from the real backend through the app's own origin (Chromium; the dev server of the run forwards to the backend of the run through BACKEND_URL)"
        status: pass
      - kind: other
        ref: "a dev server started on port 5174 with no backend: /api/service-status answered 502 from the forward, /apix/service-status answered the app's HTML"
        status: pass
    human_judgment: true
    rationale: "The forward is proven with BACKEND_URL set by the browser tests. The default target, port 5080 with a developer's own backend, is walked once by hand in plan 15."
  - id: D2
    description: "The dev server and the production build load no mock code: main.tsx imports none, the worker script is served only to the component tests, and the bundle holds no mock marker"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "corepack pnpm run build && corepack pnpm run check:dist (exit 0)"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/mock-worker.test.ts#a same-origin request outside the API passes through the worker"
        status: pass
      - kind: other
        ref: "a dev server started on port 5174: /mockServiceWorker.js answered the app's HTML, not a script; without publicDir on the component project the mock worker cannot start (12 tests skipped, setup failed)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The mock worker starts with the ready scenario and reads no search parameter of the page; applyMockScenario still switches the scenario"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/mock-worker.test.ts#the worker reads no search parameter of the page and starts with the ready scenario"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/mock-worker.test.ts#the applied failed scenario answers 500 with a problem-details body"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/mock-worker.test.ts#the applied not-ready scenario answers 200 with the status NotReady"
        status: pass
    human_judgment: false
  - id: D4
    description: "The browser tests start the real backend and the dev server themselves, on ports 5081 and 5174, with a new SQLite file for every run, and leave no process on those ports"
    requirement: "I18N-01"
    verification:
      - kind: e2e
        ref: "corepack pnpm exec playwright test --project=chromium (6 of 6, run twice; afterwards no listener on 5081 and 5174, and a new file resume-constructor-e2e-<id>.db with the SQLite header in the temp folder)"
        status: pass
    human_judgment: false
  - id: D5
    description: "In the browser tests the start screen shows the ready text, answered with 200 by the real backend through the app's own origin and not by a service worker, and the page box keeps its geometry at 1024, 1280 and 1440 px"
    requirement: "I18N-01"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/app.spec.ts#the start screen shows the ready text from the real backend through the app's own origin"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/app.spec.ts#the start screen centres its 1120 px page box and keeps the 24 px gutter below 1168 px"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/app.spec.ts#the app shell renders into the root element"
        status: pass
    human_judgment: false
  - id: D6
    description: "Switching the language on the first screen changes its texts at once with no reload, the choice is still there after a reload, the address stays the same, and English comes back"
    requirement: "I18N-01"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/language.spec.ts#choosing Español changes the texts at once, a reload keeps Spanish and English comes back"
        status: pass
    human_judgment: false
  - id: D7
    description: "A first visit from a browser whose language list starts with Spanish (es-MX), with no saved choice, shows the screen in Spanish"
    requirement: "I18N-01"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/language.spec.ts#a browser whose language list starts with Spanish › a first visit with no saved choice shows the screen in Spanish"
        status: pass
    human_judgment: false
  - id: D8
    description: "No page of the browser tests requests an origin other than the app's own: every spec imports the guarded test, and the guard proof still passes"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/foreign-origin-guard.spec.ts#the guard records and aborts a request to a foreign origin"
        status: pass
      - kind: other
        ref: "corepack pnpm run check:no-backend-calls (exit 0): no tracked source file names the monitoring route"
        status: pass
    human_judgment: false
  - id: D9
    description: "The rule texts of F-12 and F-13, their matrix rows, the reason of FX-03, record 0002 with the note in record 0001, and the app docs describe what the dev server and the browser tests now do"
    verification:
      - kind: other
        ref: "corepack pnpm run check:matrix && corepack pnpm run format:check (exit 0 each)"
        status: pass
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class \"*MarkdownLinkTests\" \"*AgentIndexTests\" \"*DecisionRecordTests\" (7 of 7)"
        status: pass
    human_judgment: true
    rationale: "The checks prove that the proof exists, the record has its parts and the docs are linked and formatted. Whether the wording of the record and of the docs is right is a reading judgement."

# Metrics
duration: 18min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 13: Real backend in development and in browser tests Summary

**The dev server forwards `/api/` to the real backend, the browser tests start the backend and the dev server
themselves and read the service status from a real SQLite file through EF Core, and mock code is loaded only by
the component tests. The language switch, the saved choice and the first visit in Spanish are proven in a browser,
and rules F-12 and F-13 with frontend record 0002 say what changed.**

## Performance

- **Duration:** 18 min
- **Started:** 2026-12-30T18:31:31Z
- **Completed:** 2026-12-30T18:50:00Z
- **Tasks:** 3
- **Files changed:** 16 paths: 2 created, 14 changed

## Accomplishments

- `vite.config.ts` forwards every request whose path starts with `/api/` to the environment variable
  `BACKEND_URL`, by default `http://localhost:5080`. The dev server and the build have no public folder.
- `main.tsx` starts the translations and renders. It imports nothing of the mock worker.
- The mock worker starts with the `ready` scenario and reads no search parameter of the page. The `mock` search
  parameter and its helper `isMockScenarioName` are gone; `applyMockScenario` still switches the scenario in the
  component tests.
- `public-dev/` is the public folder of the component test project only (`vitest.config.ts`).
- `playwright.config.ts` starts two programs and reuses neither: the backend (`dotnet run` on the CompositionRoot
  project, Release, no launch profile, `--no-build` when `CI` is set) on port 5081 in Development with a new
  SQLite file in the temp folder, ready when `http://localhost:5081/api/service-status` answers, start timeout
  180 s; and the dev server (`vite --port 5174 --strictPort`) with `BACKEND_URL` set to that backend.
- `e2e/app.spec.ts` has three tests: the shell, the ready text answered with 200 by the real backend on the app's
  own origin and not by a service worker, and the page box at 1024, 1280 and 1440 px measured from the top of
  `main`.
- `e2e/language.spec.ts` has two tests: the switch to Spanish at once (same address, no reload), Spanish after a
  reload, English back; and a first visit with the locale `es-MX` and no saved choice in Spanish.
- `docs/rules.md` has the new sentences of F-12 and F-13. Row F-12 says where `public-dev` is served, row F-13
  names the scope of the guard and the e2e proof of the status request, and FX-03 says what the entry starts.
- `docs/decisions/0002-dev-and-e2e-use-the-real-backend.md` is the record. Record 0001 has one dated note that
  points to it. `docs/README.md` links the record and describes `pnpm dev`, `BACKEND_URL`, the ports of the browser
  tests and the old service worker.

## Task Commits

Tasks 1 and 2 are test-first, so each has a test commit before its implementation commit.

1. **Task 1: The dev server forwards `/api` to the backend, and mock code stays in component tests**
   - `3f0b8a6` (test) the worker must start with the ready scenario whatever the page address names
   - `a37cb14` (feat) the forward, the public folder, `main.tsx` without the worker, no search parameter
   - `5de4343` (refactor) one helper for the status answer in the tests; the duplication check found a clone
2. **Task 2: The browser tests start the backend and the dev server and prove the first screen**
   - `a8eb0c4` (test) the two specs; three of five tests fail because no backend is started
   - `0b95e63` (feat) the Playwright setup with two programs, and the comments of the fixture and of the guard proof
3. **Task 3: Rules F-12 and F-13, their rows, and record 0002**
   - `3865a07` (docs) the rule texts, the three matrix rows, record 0002, the note in record 0001, the app docs

## Test-first record

| Step | Target test | Evidence | Assessment |
|------|-------------|----------|------------|
| Task 1 red | `the worker reads no search parameter of the page and starts with the ready scenario` | TAP report, exit 1, 12 tests: 1 failed, 11 passed; classifier `RED_EVIDENCE_OK` | The target failed on its assertion, `expected 500 to be 200`: the worker applied the scenario that the search parameter named. No load or fixture fault |
| Task 1 green | the plan's verify command | exit 0: type check, 57 of 57 in 6 files | - |
| Task 1 refactor | `vitest run --project component src/api/mock-worker.test.ts` | 12 of 12; `pnpm run duplication`: 0 clones | No assertion changed |
| Task 2 red | `the start screen shows the ready text from the real backend through the app's own origin` | JUnit report, exit 1, 5 tests: 3 failed, 2 passed; `RED_EVIDENCE_OK` | The target failed on its assertion, `Expected: 200, Received: 502`: the unchanged setup starts no backend. Both language tests failed on the ready text for the same reason. The shell test and the geometry test passed; they need no backend |
| Task 2 green | the plan's verify command | exit 0, 6 of 6 on Chromium, run twice | - |

The evidence files are under `.gsd/tdd-evidence/01-13/` of the worktree, which git ignores; this table is the
record that stays.

## Files Created/Modified

- `src/frontend/user-app/vite.config.ts` - the forward of `/api/` to `BACKEND_URL`; `publicDir` is `false`
- `src/frontend/user-app/vitest.config.ts` - `publicDir: "public-dev"` on the component project
- `src/frontend/user-app/src/app/main.tsx` - no mock worker
- `src/frontend/user-app/src/api/mock-worker.ts`, `mock-scenarios.ts` - no search parameter, no
  `isMockScenarioName`; the doc comments say "For component tests only"
- `src/frontend/user-app/src/api/mock-worker.test.ts` - 12 tests; the scenarios are applied, not read from the page
- `src/frontend/user-app/playwright.config.ts` - two web servers, the ports 5081 and 5174, the database path
- `src/frontend/user-app/e2e/app.spec.ts`, `e2e/language.spec.ts` - five browser tests of the first screen
- `src/frontend/user-app/e2e/fixtures.ts`, `e2e/foreign-origin-guard.spec.ts` - doc comments only
- `src/frontend/user-app/docs/rules.md`, `docs/rule-matrix.md` - F-12, F-13 and FX-03
- `src/frontend/user-app/docs/decisions/0002-dev-and-e2e-use-the-real-backend.md` - the new record
- `src/frontend/user-app/docs/decisions/0001-frontend-stack.md` - one dated note under the status line
- `src/frontend/user-app/docs/README.md` - the first screen, the structure lines, the commands, the record list

## Decisions Made

- **Where `public-dev` is served.** The plan gave two ways. The first works: `publicDir: "public-dev"` on the
  component project of `vitest.config.ts` overrides the `false` of `vite.config.ts`. Proof: with that line removed
  the mock worker cannot start and the 12 tests of `mock-worker.test.ts` are skipped after a failed setup. So
  `vite.config.ts` reads no signal of a test run, and it is now a plain object: the `command` argument had no
  other use.
- **The backend project path.** The first web server names the project by an absolute path built from the place
  of `playwright.config.ts`, in quotes. The command works from any folder and with a space in the path.
- **The readiness address of the app entry** is its own address, `http://localhost:5174`, as the choices table
  says. The backend entry is listed first and waits for its status route.
- **"Nothing mocked" is asserted, not assumed.** The status test checks `response.fromServiceWorker()` is `false`
  and compares the origin of the response with the origin of the open page.
- **"At once" is asserted.** The language test compares `performance.timeOrigin` before and after the switch
  (equal: no reload) and after the reload (different).
- **The guard proof is unchanged.** `foreign-origin-guard.spec.ts` keeps its title, its code and its
  `serviceWorkers: "block"`; only its comment changed.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The duplication check found a clone in the changed mock worker tests**
- **Found during:** the last verification, after Task 3 (`pnpm run duplication`, run as a targeted check)
- **Issue:** two tests of `mock-worker.test.ts` repeated the same seven lines (send the status request, check
  the code and the body); the check allows none.
- **Fix:** the helper `expectStatusAnswer`, used by four tests. No assertion changed.
- **Files modified:** `src/api/mock-worker.test.ts`
- **Verification:** `pnpm run duplication`: 0 clones; the file's 12 tests pass; the component suite passes
- **Commit:** `5de4343`

### Other differences from the plan's text

- **The red run of Task 2 used the unchanged Playwright setup**, which starts `pnpm dev` on port 5173 and
  forwards to port 5080. Both ports had no listener before the run; Playwright started the dev server and stopped
  it after 12 s, and both ports had no listener afterwards. This is the one moment the plan used a port other
  than 5081 and 5174.
- **`docs/README.md` has two additions the plan did not list:** a Commands row for `pnpm run test:e2e`, and one
  paragraph that says the e2e tests start their own backend and dev server. Both describe this plan's change.
- **`docs/README.md` also changes its Responsibility paragraph and the `src/app/` and `src/api/` lines**: each
  said that mocks answer in development or that `main.tsx` starts the mock worker.
- **Commits:** the plan's three tasks have five commits, and one more removes the clone.

---

**Total deviations:** 1 auto-fixed (Rule 1).
**Impact on plan:** none on scope. The fix is inside a file of the plan.

## Verification

Run on the last commit `5de4343`, unless the row says otherwise:

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | exit 0 |
| `corepack pnpm exec vitest run --project component src/api src/app` | 57 of 57 in 6 files |
| `corepack pnpm run test:component` (the component suite with the coverage gate) | 117 of 117 in 12 files; lines 99.37 %, branches 95.71 % |
| `corepack pnpm run build`, then `check:dist` | built; `dist/` holds no mock code |
| `corepack pnpm exec eslint --max-warnings 0 src vite.config.ts vitest.config.ts e2e playwright.config.ts` | exit 0 |
| `corepack pnpm exec playwright test --project=chromium` | 6 of 6, twice (on the tree of `0b95e63`; no file of `e2e/`, `src/` outside tests or the configs changed after it) |
| Ports after the browser tests | no listener on 5081 and 5174; no host process; `git status --porcelain` shows no database file |
| The SQLite file of a run | `resume-constructor-e2e-<id>.db` in the temp folder, 4096 bytes, header `SQLite format 3` |
| `corepack pnpm run check:no-backend-calls`, `check:matrix`, `format:check` | exit 0 each |
| `corepack pnpm run duplication`, `check:file-names`, `check:suppressions` | 0 clones; exit 0 each |
| Backend documentation tests (`MarkdownLinkTests`, `AgentIndexTests`, `DecisionRecordTests`) | 7 of 7 |
| `grep -c "proxy" vite.config.ts`; `grep -c "vite --port 5174 --strictPort" playwright.config.ts` | 1; 1 |
| `playwright.config.ts`: ports 5080 and 5173; `reuseExistingServer: false`; a package manager in a command | none; 2; none |
| `corepack pnpm install --frozen-lockfile` | exit 0, `package.json` and the lockfile unchanged |

Not run, and why:

| Check | Why |
|-------|-----|
| `pnpm check`, `pnpm check:full` | The caller runs them at the end of the phase |
| The e2e tests on Firefox and WebKit | The plan's verify command is Chromium; the caller runs the three engines at the end of the phase. The new specs use `response.fromServiceWorker()`, the locale `es-MX` and `performance.timeOrigin`, which Chromium proves here |
| `pnpm run test:tooling`, `pnpm run generate:check` | Not changed by this plan. `generate:check` stops on this Windows machine when it starts `pnpm` as a child process (`spawnSync pnpm ENOENT`), the failure that `docs/workflow/verification.md` describes |
| The whole backend suite | Not changed by this plan |

## Threat Model

- T-01-25: only the prefix `/api/` is forwarded, and the default target is a loopback address. A dev server with
  no backend answered `/api/service-status` with 502 from the forward and `/apix/service-status` with the app's
  own HTML. The forward is a setting of the dev server; `dist/` holds none of it.
- T-01-26: every spec, the new `language.spec.ts` included, imports `test` and `expect` from `./fixtures.ts`. The
  guard proof passes, and the status test asserts that the response comes from the app's own origin.
- T-01-27: `main.tsx` imports no mock code, the dev server answers `/mockServiceWorker.js` with the app's HTML and
  not with a script, and `check:dist` passes on a new build.
- T-01-SC: no package was added. `corepack pnpm install --frozen-lockfile` installed the committed lockfile.

No surface outside the threat model was added: no endpoint, no auth path and no schema change. The browser tests
write one database file per run into the temp folder, which the threat model names.

## Issues Encountered

- **Translation keys are still not type-checked in test files.** `tsconfig.test.json` does not include
  `src/**/*.d.ts`. This plan does not edit that file, so it is left as it is and reported here. The tests of this
  plan compare against texts written out in the test files, so they do not depend on it.
- **The root `README.md` still lists `pnpm dev` without saying that it needs the backend.** The file is outside
  this plan's file list; plan 15 owns the documented steps. The app's `docs/README.md` links the root README for
  the command that starts the backend, and that command is there today.
- Nothing else. No package was installed, no check was weakened, and no commit skipped the hooks.

## Notes for the next plans

- The browser tests need the .NET SDK and ports 5081 and 5174 free. A taken port fails the run; nothing is reused.
- Locally the first web server builds the backend when it is not built: `dotnet build
  src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release` once before the first run keeps the
  start short. With `CI` set the command adds `--no-build`, so the Release build must exist.
- Every run leaves `resume-constructor-e2e-<id>.db` with its `-shm` and `-wal` files in the temp folder: the
  backend is stopped hard, and old files are left alone on purpose.
- The dev page no longer reads `?mock=`. A state that needs a held or failed request is proven in a component
  test with `applyMockScenario`.
- The texts a browser test can rely on are in `e2e/language.spec.ts` (`english`, `spanish`): the title, the ready
  text, the label of the select and the language code.
- With no backend on port 5080, `pnpm dev` shows the first screen and its status request fails with 502.

## For the owner

- **A browser that opened the app earlier can still hold the old mock service worker.** Unregister it once in the
  developer tools of the browser. The app docs say so.
- **The default run of `pnpm dev` against a backend on port 5080** is not walked by a test: the browser tests use
  their own ports. Plan 15 walks the documented steps once with the default ports.
- **The wording of record 0002 and of the changed docs** is checked for links, format and the parts of a record.
  Whether it reads right is a judgement for a person.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plans 14 and 15 can build on a dev server and browser tests that use the real backend.
- Requirement I18N-01 is shared with plans 14 and 15, so it stays open until they finish.

## Self-Check: PASSED

- The 2 created and the 14 changed files of this summary exist in the worktree.
- The six task commits `3f0b8a6`, `a37cb14`, `a8eb0c4`, `0b95e63`, `3865a07` and `5de4343` are ancestors of HEAD.
- `check evaluation-scope --plan 01-13 --commits-only` resolves the plan's commits on this branch.
- The coverage block is read by `uat classify-coverage`: 9 deliverables.
- STATE.md, ROADMAP.md and REQUIREMENTS.md are unchanged; every changed path is under `src/frontend/user-app/`
  or is this summary.

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
