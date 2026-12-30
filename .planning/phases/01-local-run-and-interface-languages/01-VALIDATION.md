---
phase: "1"
slug: "local-run-and-interface-languages"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-12-30"
---

# Phase 1 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution. The source is the section
> "Validation Architecture" of `01-RESEARCH.md`; the per-task map is filled from the plans.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | Backend: xUnit v3 on Microsoft.Testing.Platform, with Shouldly. Frontend: Vitest (projects `tooling` and `component`) and Playwright (three engines) |
| **Config file** | `global.json`, `src/backend/resume-constructor-core/Directory.Packages.props`, `src/frontend/user-app/vitest.config.ts`, `src/frontend/user-app/playwright.config.ts` |
| **Quick run command** | Backend: `dotnet test --project src/backend/resume-constructor-core/<TestProject> -c Release --filter-class "*<Class>"`. Frontend, from `src/frontend/user-app`: `corepack pnpm exec vitest run --project <tooling or component> <path>` |
| **Full suite command** | `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build`, then from `src/frontend/user-app`: `corepack pnpm check` and `corepack pnpm run test:e2e` |
| **Estimated runtime** | Quick: under 60 seconds. Full: several minutes |

---

## Sampling Rate

- **After every task commit:** the narrowest command of the changed area, from the table "Narrowest command per area" of `01-RESEARCH.md`.
- **After every plan wave:** the test class or folder of every area the wave touched. Never the full suite.
- **Once, at the end of the phase:** the full suite, in the order of "Phase gate" in `01-RESEARCH.md`. After a fix, only the tests that failed run again.
- **Max feedback latency:** 120 seconds for a quick run.

---

## Per-Task Verification Map

A task id is phase, plan and task. Backend commands run from `src/backend/resume-constructor-core`, frontend
commands from `src/frontend/user-app`; the plan holds the full line. A frontend plan runs
`corepack pnpm install --frozen-lockfile` once before its first command. "File Exists" says whether the test file
of the command is in the repository before the task starts.

| Task ID | Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|------------|-----------------|-----------|-------------------|-------------|--------|
| 01-01-01 | 01 | 1 | I18N-01 | T-01-01, T-01-02, T-01-SC | The status body is one enum name and holds no path, exception text or migration name; the connection string is built by `SqliteConnectionStringBuilder` from the resolved path | integration | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ServiceStatusEndpointTests"` | no, the task writes it | ⬜ pending |
| 01-02-01 | 02 | 1 | I18N-01 | T-01-06, T-01-SC | A saved value that is not a code of the languages list counts as no saved choice; the two packages are pinned exactly | component | `corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/shared/i18n/detect-language.test.ts` | no, the task writes it | ⬜ pending |
| 01-02-02 | 02 | 1 | I18N-01 | T-01-05, T-01-07 | Texts and values reach the page as React text nodes; a storage read or write that throws raises nothing | component | `corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/shared/i18n/instance.test.tsx` | no, the task writes it | ⬜ pending |
| 01-02-03 | 02 | 1 | I18N-01 | T-01-07 | With storage that throws on write the language still switches and no message shows | component | `corepack pnpm exec vitest run --project component src/shared/i18n/language-switcher.test.tsx` | no, the task writes it | ⬜ pending |
| 01-03-01 | 03 | 2 | I18N-01 | T-01-31 | A file outside `src/shared/i18n` that imports the translation library fails lint; the proof holds a known-bad and a clean sample | lint (the proof test runs in CI) | `corepack pnpm exec eslint --max-warnings 0 src eslint.config.ts tooling/proofs/i18n-rules.test.ts` | no, the task writes the proof | ⬜ pending |
| 01-03-02 | 03 | 2 | I18N-01 | T-01-31 | Row F-38 names its mechanism and its proofs, and the matrix check fails on a proof title that does not exist | static check | `corepack pnpm run check:matrix && corepack pnpm exec prettier --check docs` | yes | ⬜ pending |
| 01-04-01 | 04 | 2 | I18N-01 | T-01-03, T-01-32 | Only scaffolded files may sit in the migrations folder, and generated signs still fail everywhere else | architecture | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*SourceFileTests" "*TestNameTests"` | yes | ⬜ pending |
| 01-04-02 | 04 | 2 | I18N-01 | T-01-33 | An EF Core package reference outside DAL, or the SQLite namespace outside the provider class and the test factory, fails | architecture | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*PackageReferenceTests"` | no, the task writes it | ⬜ pending |
| 01-04-03 | 04 | 2 | I18N-01 | none | Documents only | architecture | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Projects ResumeConstructor.Core.ArchitectureTests.Documentation` | yes | ⬜ pending |
| 01-05-01 | 05 | 3 | I18N-01 | T-01-14 | A missing key, an empty text or a changed placeholder in one language fails the check with the file and the key | tooling | `corepack pnpm exec vitest run --project tooling tooling/check-translations.test.ts` | no, the task writes it | ⬜ pending |
| 01-05-02 | 05 | 3 | I18N-01 | T-01-14 | The translation check is part of every `pnpm check` | static check | `corepack pnpm run check:translations && corepack pnpm run check:matrix` | no, the task adds the script | ⬜ pending |
| 01-06-01 | 06 | 3 | I18N-01 | T-01-04, T-01-08, T-01-09 | A start that cannot make or open the file writes exactly one DAL error entry with the full path; the path goes to the log only | integration | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*DatabaseStartupTests"` | no, the task writes it | ⬜ pending |
| 01-06-02 | 06 | 3 | I18N-01 | T-01-09, T-01-10 | The real process ends by itself with a non-zero exit code; git skips database files outside `.local/` too | integration | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*HostProcessTests"` | no, the task writes it | ⬜ pending |
| 01-06-03 | 06 | 3 | I18N-01 | T-01-08, T-01-33 | With a reader that throws, the answer body holds neither the path nor the exception text; a test closes the pooled connections through the test factory, so the SQLite namespace stays in the provider class and the factory | integration, architecture | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*MigrationChainTests" "*ServiceStatusEndpointTests" && dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*PackageReferenceTests"` | the first class no, the second from plan 01, the third from plan 04 | ⬜ pending |
| 01-07-01 | 07 | 3 | I18N-01 | T-01-11, T-01-12, T-01-SC | The OpenAPI document is served in Development only and holds no description and no server list | integration | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ApiContractTests"` | no, the task writes it | ⬜ pending |
| 01-07-02 | 07 | 3 | I18N-01 | T-01-13 | A number sent as a string is rejected | integration | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*JsonContractTests" "*ApiContractTests"` | yes | ⬜ pending |
| 01-08-01 | 08 | 4 | I18N-01 | T-01-20, T-01-21 | Every workflow keeps read-only permissions, timeouts, the pinned runner and commit-pinned actions; the frontend path filter covers the backend folder | architecture | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*WorkflowTests"` | yes | ⬜ pending |
| 01-08-02 | 08 | 4 | I18N-01 | T-01-21 | Row F-35 names the checks as CI runs them | static check | `corepack pnpm run check:matrix && corepack pnpm exec prettier --check docs` | yes | ⬜ pending |
| 01-09-01 | 09 | 4 | I18N-01 | T-01-15, T-01-17 | `/health` sends statuses and durations only; a check with no tag or with both tags counts as critical | integration | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*HealthEndpointTests"` | yes | ⬜ pending |
| 01-09-02 | 09 | 4 | I18N-01 | T-01-16 | The raw SQL members of EF Core are banned API, a build error | integration | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*RawSqlBanTests"` | no, the task writes it | ⬜ pending |
| 01-09-03 | 09 | 4 | I18N-01 | none | Documents only | architecture | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation` | yes | ⬜ pending |
| 01-10-01 | 10 | 4 | I18N-01 | T-01-19 | The command reads the address it is given and writes the copy only for an OpenAPI document | tooling | `corepack pnpm exec vitest run --project tooling tooling/write-contract.test.ts` | no, the task writes it | ⬜ pending |
| 01-10-02 | 10 | 4 | I18N-01 | T-01-18, T-01-19 | The committed copy equals the document the host serves; the task reads only a host that it started itself on a free port | integration | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ApiContractTests"` | from plan 07; the task adds the compare test | ⬜ pending |
| 01-11-01 | 11 | 5 | I18N-01 | none | The sample screen leaves the route and the page box tests stay | component, static check | `corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/app && corepack pnpm run check:matrix` | yes | ⬜ pending |
| 01-11-02 | 11 | 5 | I18N-01 | T-01-23 | Every 2xx body is validated by the generated schema; an unknown status value maps to the `invalid-response` kind | component | `corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/api` | yes, the tests move with the module | ⬜ pending |
| 01-11-03 | 11 | 5 | I18N-01 | T-01-22, T-01-24 | The mapper returns a kind and a trace id and no text of the problem body; a hand edit of the generated client fails `generate:check` | component, static check | `corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/api/request-display-state.test.ts && corepack pnpm run check:matrix` | yes | ⬜ pending |
| 01-12-01 | 12 | 6 | I18N-01 | T-01-30, T-01-34 | The page shows translated texts and the trace id, never the title or the detail of the problem body; a long id breaks inside its box | component | `corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/features/start && corepack pnpm run check:translations` | no, the task writes it | ⬜ pending |
| 01-12-02 | 12 | 6 | I18N-01 | none | The translations are started before the first render | component | `corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/app` | yes | ⬜ pending |
| 01-12-03 | 12 | 6 | I18N-01 | T-01-30 | Row F-14 cites the proof of the start screen | static check | `corepack pnpm run check:matrix && corepack pnpm exec prettier --check docs` | yes | ⬜ pending |
| 01-13-01 | 13 | 7 | I18N-01 | T-01-25, T-01-27 | Only `/api/` is forwarded, to a loopback address by default; `main.tsx` imports no mock code | component | `corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/api src/app` | yes | ⬜ pending |
| 01-13-02 | 13 | 7 | I18N-01 | T-01-26 | A request of the page to another origin fails the browser test | e2e | `corepack pnpm exec playwright test --project=chromium` | no, the task writes the spec that replaces `e2e/app.spec.ts` | ⬜ pending |
| 01-13-03 | 13 | 7 | I18N-01 | T-01-27 | Rules F-12 and F-13 name their guards: no mock code in what users load, and no request of the page to another origin | static check | `corepack pnpm run check:no-backend-calls && corepack pnpm run check:matrix && corepack pnpm run format:check` | yes | ⬜ pending |
| 01-14-01 | 14 | 8 | I18N-01 | none | Screen text written in a component is reported | tooling | `corepack pnpm exec vitest run --project tooling tooling/eslint-rules/no-literal-text.test.ts` | no, the task writes it | ⬜ pending |
| 01-14-02 | 14 | 8 | I18N-01 | T-01-28 | The matrix holds the one exemption of the rule (test files, FX-33) with its reason, and rule F-21 and its row name it as the one test-only exception; the matrix check fails when the exemption's exact text is no longer in `eslint.config.ts` or when a named exemption has no row. No check scans the `ignores` of a block: the known-bad proof in CI and review guard them | lint, static check | `corepack pnpm run lint && corepack pnpm run check:matrix` | yes | ⬜ pending |
| 01-15-01 | 15 | 8 | I18N-01 | T-01-29, T-01-35 | The check starts nothing when port 5080 or 5173 already answers, and stops exactly the two process trees that it started | live walk, architecture | The walk of the two README commands on ports 5080 and 5173 (status 200 with `Ready` through `http://localhost:5173/api/service-status`, the file `.local/data/resume-constructor.db`, both programs stopped by process id), then `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation`. The full line is in the plan | yes | ⬜ pending |
| 01-15-02 | 15 | 8 | I18N-01 | none | Documents only | architecture | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation` | yes | ⬜ pending |

`T-01-SC` (package installs) is in the threat register of every plan. Only plans 01, 02 and 07 add packages, so
the map names it on their rows.

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] Chromium for Playwright on the developer machine, before any component or e2e task
- [ ] `ResumeApiFactory` with one SQLite file per host, before any test that starts a host with the DAL
- [ ] The backend test classes for the status route, the database start failure, the contract copy and the EF Core reference rule
- [ ] `src/shared/i18n/**` tests. No render helper file is made: the setup file `tooling/vitest-browser-setup.ts` starts the translations in English before every component test, and a test that needs the provider wraps its component in `I18nProvider` and switches the language with `setLanguage`
- [ ] `tooling/eslint-rules/<rule>.test.ts`, `tooling/check-translations.test.ts`, their proof entries and samples
- [ ] The e2e file that replaces `e2e/app.spec.ts`

No test framework is installed: xUnit, Vitest and Playwright are already there.

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| The documented start works on a fresh checkout | Success criterion 1 | Task 01-15-01 runs the two commands on their default ports and reads the status through the app's address. What stays is the page in a real browser, as a person reads the README | Follow the steps of the root `README.md`: start the backend, start the web app, open the one local address, see "ready", switch the language and reload |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 120s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
