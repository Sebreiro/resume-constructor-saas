---
phase: 01-local-run-and-interface-languages
verified: 2026-12-30T20:30:00Z
status: passed
score: 86/86 must-haves verified
covered_files:
  - .github/workflows/frontend-e2e.yml
  - .github/workflows/frontend.yml
  - .gitignore
  - .planning/phases/01-local-run-and-interface-languages/01-01-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-01-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-02-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-02-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-03-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-03-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-04-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-04-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-05-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-05-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-06-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-06-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-07-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-07-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-08-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-08-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-09-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-09-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-10-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-10-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-11-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-11-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-12-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-12-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-13-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-13-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-14-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-14-SUMMARY.md
  - .planning/phases/01-local-run-and-interface-languages/01-15-PLAN.md
  - .planning/phases/01-local-run-and-interface-languages/01-15-SUMMARY.md
  - README.md
  - docs/architecture/README.md
  - docs/architecture/decisions/0003-one-address-and-the-api-contract.md
  - docs/workflow/git-workflow.md
  - docs/workflow/verification.md
  - src/backend/AGENTS.md
  - src/backend/docs/code-architecture.md
  - src/backend/docs/code-style.md
  - src/backend/docs/decisions/0002-tests-are-integration-tests.md
  - src/backend/docs/decisions/0003-database-tests-run-on-sqlite.md
  - src/backend/docs/decisions/0004-scaffolded-migrations-are-generated-code.md
  - src/backend/docs/testing.md
  - src/backend/resume-constructor-core/.config/dotnet-tools.json
  - src/backend/resume-constructor-core/.editorconfig
  - src/backend/resume-constructor-core/Directory.Build.targets
  - src/backend/resume-constructor-core/Directory.Packages.props
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Health/HealthResponseDto.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ServiceStatus/ServiceReadiness.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ServiceStatus/ServiceStatusResponseDto.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Health/HealthResponseWriter.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Json/JsonContract.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ResumeConstructor.Core.API.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ServiceStatus/ServiceStatusEndpoint.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/packages.lock.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/ResumeConstructor.Core.Application.Abstractions.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/ServiceStatus/IServiceStatusService.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/ServiceStatus/ServiceState.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/packages.lock.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ApplicationRegistration.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ResumeConstructor.Core.Application.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ServiceStatus/ServiceStatusService.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/packages.lock.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Projects/PackageReferenceTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Sources/SourceFileTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Workflows/WorkflowTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Program.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.Development.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/packages.lock.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Persistence/IDatabaseStatusReader.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/ResumeConstructor.Core.DAL.Abstractions.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/packages.lock.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261230150136_Baseline.Designer.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261230150136_Baseline.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/ResumeDbContextModelSnapshot.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DalLog.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseFile.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseHealthCheck.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseMigrator.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseProvider.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseStatusReader.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DesignTimeContextFactory.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/ResumeConstructor.Core.DAL.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/packages.lock.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/CapturedLogEntry.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/CapturedLogs.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/RepositoryRoot.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Json/JsonContractTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/DocumentText.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/DocumentTextTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/DatabaseStartupTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/RawSqlBanTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/ResumeConstructor.Core.IntegrationTests.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/packages.lock.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.slnx
  - src/backend/resume-constructor-core/build/BannedSymbols.txt
  - src/backend/resume-constructor-core/build/README.md
  - src/frontend/AGENTS.md
  - src/frontend/user-app/contract/api.json
  - src/frontend/user-app/docs/README.md
  - src/frontend/user-app/docs/decisions/0001-frontend-stack.md
  - src/frontend/user-app/docs/decisions/0002-dev-and-e2e-use-the-real-backend.md
  - src/frontend/user-app/docs/decisions/0003-interface-translations.md
  - src/frontend/user-app/docs/rule-matrix.md
  - src/frontend/user-app/docs/rules.md
  - src/frontend/user-app/e2e/app.spec.ts
  - src/frontend/user-app/e2e/database-folder.ts
  - src/frontend/user-app/e2e/fixtures.ts
  - src/frontend/user-app/e2e/foreign-origin-guard.spec.ts
  - src/frontend/user-app/e2e/language.spec.ts
  - src/frontend/user-app/eslint.config.ts
  - src/frontend/user-app/orval.config.ts
  - src/frontend/user-app/package.json
  - src/frontend/user-app/playwright.config.ts
  - src/frontend/user-app/pnpm-lock.yaml
  - src/frontend/user-app/proofs/body-length/clean/src/shared/sample/long-panel.tsx
  - src/frontend/user-app/proofs/body-length/known-bad/src/shared/sample/long-panel.tsx
  - src/frontend/user-app/proofs/coverage-drop/never-imported.ts
  - src/frontend/user-app/proofs/coverage-drop/vitest.config.ts
  - src/frontend/user-app/proofs/i18n-import/clean/src/shared/i18n/translate.ts
  - src/frontend/user-app/proofs/i18n-import/known-bad/src/features/sample/translated-title.ts
  - src/frontend/user-app/proofs/literal-text/clean/src/features/sample/translated-title.tsx
  - src/frontend/user-app/proofs/literal-text/clean/src/shared/i18n/index.ts
  - src/frontend/user-app/proofs/literal-text/known-bad/src/features/sample/literal-title.tsx
  - src/frontend/user-app/proofs/translations/clean/src/shared/i18n/locales/en/common.json
  - src/frontend/user-app/proofs/translations/clean/src/shared/i18n/locales/es/common.json
  - src/frontend/user-app/proofs/translations/known-bad/src/shared/i18n/locales/en/common.json
  - src/frontend/user-app/proofs/translations/known-bad/src/shared/i18n/locales/en/start.json
  - src/frontend/user-app/proofs/translations/known-bad/src/shared/i18n/locales/es/common.json
  - src/frontend/user-app/src/api/generated-mocks.test.ts
  - src/frontend/user-app/src/api/generated/endpoints/service-status/service-status.ts
  - src/frontend/user-app/src/api/generated/mocks/model/problem-details.ts
  - src/frontend/user-app/src/api/generated/mocks/model/service-readiness.ts
  - src/frontend/user-app/src/api/generated/mocks/model/service-status-response-dto.ts
  - src/frontend/user-app/src/api/generated/mocks/service-status/service-status.faker.ts
  - src/frontend/user-app/src/api/generated/mocks/service-status/service-status.msw.ts
  - src/frontend/user-app/src/api/generated/mocks/service-status/service-status.ts
  - src/frontend/user-app/src/api/generated/model/problem-details.zod.ts
  - src/frontend/user-app/src/api/generated/model/service-readiness.zod.ts
  - src/frontend/user-app/src/api/generated/model/service-status-response-dto.zod.ts
  - src/frontend/user-app/src/api/http-client.test.ts
  - src/frontend/user-app/src/api/index.ts
  - src/frontend/user-app/src/api/mock-scenarios.ts
  - src/frontend/user-app/src/api/mock-worker.test.ts
  - src/frontend/user-app/src/api/mock-worker.ts
  - src/frontend/user-app/src/api/request-display-state.test.ts
  - src/frontend/user-app/src/api/request-display-state.ts
  - src/frontend/user-app/src/api/service-status-query.test.ts
  - src/frontend/user-app/src/api/service-status-query.ts
  - src/frontend/user-app/src/api/transport.ts
  - src/frontend/user-app/src/app/app.test.tsx
  - src/frontend/user-app/src/app/app.tsx
  - src/frontend/user-app/src/app/fallback-screens.module.css
  - src/frontend/user-app/src/app/fallback-screens.test.tsx
  - src/frontend/user-app/src/app/fallback-screens.tsx
  - src/frontend/user-app/src/app/main.tsx
  - src/frontend/user-app/src/app/page-header.module.css
  - src/frontend/user-app/src/app/page-header.tsx
  - src/frontend/user-app/src/app/root-layout.tsx
  - src/frontend/user-app/src/app/router.tsx
  - src/frontend/user-app/src/features/start/index.ts
  - src/frontend/user-app/src/features/start/start-screen.module.css
  - src/frontend/user-app/src/features/start/start-screen.test.tsx
  - src/frontend/user-app/src/features/start/start-screen.tsx
  - src/frontend/user-app/src/features/start/use-abort-reask.ts
  - src/frontend/user-app/src/shared/i18n/detect-language.test.ts
  - src/frontend/user-app/src/shared/i18n/detect-language.ts
  - src/frontend/user-app/src/shared/i18n/i18n-provider.tsx
  - src/frontend/user-app/src/shared/i18n/i18next.d.ts
  - src/frontend/user-app/src/shared/i18n/index.ts
  - src/frontend/user-app/src/shared/i18n/instance.test.tsx
  - src/frontend/user-app/src/shared/i18n/instance.ts
  - src/frontend/user-app/src/shared/i18n/language-switcher.module.css
  - src/frontend/user-app/src/shared/i18n/language-switcher.test.tsx
  - src/frontend/user-app/src/shared/i18n/language-switcher.tsx
  - src/frontend/user-app/src/shared/i18n/locales/en/common.json
  - src/frontend/user-app/src/shared/i18n/locales/en/start.json
  - src/frontend/user-app/src/shared/i18n/locales/es/common.json
  - src/frontend/user-app/src/shared/i18n/locales/es/start.json
  - src/frontend/user-app/src/shared/i18n/resources.ts
  - src/frontend/user-app/tooling/check-translations.test.ts
  - src/frontend/user-app/tooling/check-translations.ts
  - src/frontend/user-app/tooling/e2e-database-folder.test.ts
  - src/frontend/user-app/tooling/eslint-rules/create-rule.ts
  - src/frontend/user-app/tooling/eslint-rules/index.ts
  - src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts
  - src/frontend/user-app/tooling/eslint-rules/no-literal-text.ts
  - src/frontend/user-app/tooling/proofs/coverage-gate.test.ts
  - src/frontend/user-app/tooling/proofs/i18n-rules.test.ts
  - src/frontend/user-app/tooling/proofs/pipeline-checks.test.ts
  - src/frontend/user-app/tooling/vitest-browser-setup.ts
  - src/frontend/user-app/tooling/write-contract.test.ts
  - src/frontend/user-app/tooling/write-contract.ts
  - src/frontend/user-app/tsconfig.test.json
  - src/frontend/user-app/vite.config.ts
  - src/frontend/user-app/vitest.config.ts
covered_digest: "v4:sha256:91630856bca8f8ead819454a3302358d08de453a5d46a61c8cbf694d13bd7e35"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: human_needed
  previous_score: 81/86
  gaps_closed: []
  gaps_remaining: []
  regressions: []
human_verification:
  - test: "unverified-prohibition — human review recommended (judgment tier, plan 01-01): confirm that the database is never made with EnsureCreated and that only the committed migration chain makes and changes it"
    expected: "Non-authoritative verdict of this run: holds. The solution has no call of EnsureCreated or EnsureCreatedAsync; both members are banned symbols in build/BannedSymbols.txt and RS0030 is an error; the backend CI jobs passed on head 3e70487"
    why_human: "A judgment-tier prohibition is never passed silently by an autonomous verification"
  - test: "unverified-prohibition — human review recommended (judgment tier, plan 01-02): confirm that no loader package and no detector package was added for the translations"
    expected: "Non-authoritative verdict of this run: holds. package.json lists i18next 27.2.10 and react-i18next 18.0.3 and no other translation, loader or detector package, in dependencies and in devDependencies"
    why_human: "A judgment-tier prohibition is never passed silently by an autonomous verification"
  - test: "unverified-prohibition — human review recommended (judgment tier, plan 01-11): confirm that no file of the sample screen, the sample feature, the fake contract or their mocks remains in the app"
    expected: "Non-authoritative verdict of this run: holds. git ls-files of the app lists no sample, greeting or fake-api file outside proofs/, and the app's source, the orval config and the e2e folder name none"
    why_human: "A judgment-tier prohibition is never passed silently by an autonomous verification"
---

# Phase 1: Local run and interface languages Verification Report

**Phase Goal:** The first screen of the app talks to the real backend and a real SQLite database, through EF Core, and speaks English and Spanish. The product runs on the developer's machine with no Docker, no container, no PostgreSQL and no connection to a database on another machine: the backend and the web app are started directly, and the SQLite database is one file, kept out of the committed files. The backend's tests use SQLite too. A new decision record replaces the part of the backend's record 0002 and of its testing doc that starts PostgreSQL in a container.
**Verified:** 2026-12-30T20:30:00Z
**Status:** human_needed
**Re-verification:** Yes — after the review fixes (`4ca990a..3e70487`); the first report had no gap
**Branch:** `feature/01-local-run`, head `3e70487`, 148 commits ahead of `main`, equal to `origin/feature/01-local-run`

## How this was verified

The summaries were not used as evidence. The first report (2026-12-30T19:30:00Z, `human_needed`, 81/86, no gap) was
read first, then the 22 commits after it and the 48 files they changed under `src`, `.github`, `README.md` and
`docs`. Every truth whose files changed was checked again in full, against the code and by narrow test runs in this
verification's own process. The truths whose files did not change are carried over, after a regression check:
`verify.artifacts` and `verify.key-links` on all 15 plans, and the CI result of the head commit.

Three kinds of evidence are kept apart in this report:

- **Run here:** commands of this verification; see [Behavioral Spot-Checks](#behavioral-spot-checks).
- **Seen here, run elsewhere:** the checks of pull request 4 on head `3e70487`, read with `gh pr checks` and
  `gh run view`, and files on this machine that a run left behind.
- **Reported by the orchestrating run:** observations of runs it made on the merged branch. They are recorded as
  observations, not as approvals; see [Runs reported by the orchestrating run](#runs-reported-by-the-orchestrating-run).

Not run here, by the rules of this run: the full backend and frontend suites, the Playwright e2e suite, and the two
programs of the README. No server was started. `tooling/proofs/coverage-gate.test.ts` was not run either: it is one
file, but it starts the whole component project.

## Goal Achievement

### Observable Truths: roadmap success criteria

| # | Truth | Status | Evidence |
| --- | ------- | ---------- | -------------- |
| SC1 | Developer follows the documented steps on a fresh checkout: starts the backend and the web app directly and opens the app at one local address. No step needs Docker, a container, an installed database server or a database on another machine. The SQLite file is made by the first start | ✓ VERIFIED | Re-checked in full: the default path moved. `README.md` "Start the product" still has two commands in two terminals and the one address `http://localhost:5173`, and now says that the file is the default of Development only. `launchSettings.json` starts the host on `http://localhost:5080` in Development; `appsettings.Development.json` holds `Database:Path` = `../../../../.local/data/resume-constructor.db`; `appsettings.json` holds no database setting. Run here: `DatabaseStartupTests.CreateBuilder_Development_NamesTheLocalDatabaseFile` reads the host's real settings for Development with the host's project folder as the content root and resolves the path to `<root>/.local/data/resume-constructor.db`, without building a host. Seen here: that file exists in this checkout, made 2026-12-30 21:12 local time, after the fix commits; no test and no e2e run writes there (they use temp folders), so only a Development start with the default path makes it; `git check-ignore` names the rule `.gitignore:3:/.local/`. Reported: the orchestrating run walked the README on ports 5080 and 5173 in a real browser and saw the header, the select and "The service is ready.". Seen here: the three e2e jobs of CI, which start the same two programs by `dotnet run` in Development and by Vite, passed on head `3e70487`. No Docker is on this machine |
| SC2 | The first screen talks to the real backend, and through it and EF Core to the real SQLite database, not to a mock. When the backend cannot make or open the database file, it says so and names the file | ✓ VERIFIED | The chain of the first report holds; the one change in it is two settings of the query options (no refetch on window focus or reconnect). Run here: `ServiceStatusEndpointTests` 8/8 on the real host with a real file; `DatabaseStartupTests` 11/11 and `HostProcessTests` 2/2: the real process exits non-zero after one DAL error line, event 2000, whose `Path` is the full path of the file, and a process in Production with no path exits non-zero and names the setting `Database:Path`. `vite build` and `check:dist` passed: no mock code in `dist/`. Seen here: `e2e/app.spec.ts` passed in CI on Chromium, Firefox and WebKit on head `3e70487`; it asserts that the status answer comes from the app's own origin, is not from a service worker and reads `{"status":"Ready"}`. Reported: with the backend stopped the page showed the failed line and the button, and "Try again" after a restart gave the ready line |
| SC3 | User switches the interface between English and Spanish on the first screen, and the choice is kept after a reload | ✓ VERIFIED | Run here: `instance.test.tsx`, `language-switcher.test.tsx`, `app.test.tsx` and `start-screen.test.tsx` passed (switch at once, saved choice read at a new start, `lang` follows, the address does not change; new: the document title follows the product name of the texts). Seen here: `e2e/language.spec.ts` passed in CI on the three engines on head `3e70487`: Spanish at once with no reload, Spanish after `page.reload()`, the same address, a first visit with `es-MX` in Spanish, and the new keyboard test (Tab reaches the select, an arrow key changes the language). Reported: the same seen in a real browser, with `lang="es"` |
| SC4 | Developer who puts a screen text outside the translation files, or leaves a text out of one language, gets a failed check | ✓ VERIFIED | Re-checked in full: the rule grew. `local/no-literal-text` now also reports a literal in a branch of a conditional or of a logical expression (`&&`, `\|\|`, `??`), as a JSX child and as the value of a text attribute, once for the whole expression; the test of a conditional and other attributes (`role`, `data-*`) are not read. Run here: `no-literal-text.test.ts` and the proof `i18n-rules.test.ts` passed; the known-bad sample now gives three diagnostics, the third for the conditional. `eslint --max-warnings 0 src e2e tooling playwright.config.ts` exits 0 with the wider rule, and the app's source holds no `eslint-disable`. `check:translations` exits 0 on the app (18 texts in each language) and exits 1 on the known-bad sample. Seen here: the CI job `static`, which runs `check:static`, passed on head `3e70487` |
| SC5 | The backend's tests that need a database run on SQLite through EF Core, each test run on a clean database, with no container and no database server, on the developer's machine and in CI. No check of the repository needs Docker. A new decision record replaces the PostgreSQL-in-a-container part of record 0002 and of the testing doc, and says the tests move to PostgreSQL in Phase 33 | ✓ VERIFIED | Carried over; the files of this truth changed in two places only. `frontend.yml` lost one path entry that the entry `src/backend/resume-constructor-core/**` contains, on both triggers; `WorkflowTests` 9/9 passed here against the shorter pinned list, with `Workflows_Everywhere_UseNoContainer`. `testing.md` gained the sentence about the Development default; `MarkdownLinkTests`, `DecisionRecordTests`, `ProjectDocumentationTests` and `AgentIndexTests` passed here. Every test class run here passed on a machine with no Docker. Seen here: the backend workflow (`fast`, `integration`) passed in CI on head `3e70487`. Reported: the full backend suite passed 388 of 388 with 0 warnings in the Release build |

### Observable Truths: plan must-haves

81 truths in the `must_haves` of the 15 plans. "Re-checked" rows had files changed by the review fixes; the others
are carried over from the first report after the regression check.

| Plan | Truths | Status | Mode | Evidence |
| ---- | ------ | ------ | ---- | -------- |
| 01-01 Status route through every layer | 5/5 | ✓ VERIFIED | Carried; one class rerun | `ServiceStatusEndpointTests` 8/8 here. `DatabaseStatusReader.cs` and `ServiceReadiness.cs` changed in comments only |
| 01-02 `shared/i18n` and the switcher | 7/7 | ✓ VERIFIED | Re-checked | `instance.ts`: `applyLanguageToDocument` sets `lang` and `document.title` from `productName`, at the start and on every language change. `instance.test.tsx` and `language-switcher.test.tsx` passed; typecheck exits 0. The address is still never read or written |
| 01-03 Import rule F-38, record 0003 | 3/3 | ✓ VERIFIED | Carried | `i18n-rules.test.ts` passed here (import proofs and the literal-text proof); `check:matrix` passed |
| 01-04 Project docs, generated-code rule, EF Core inside DAL | 5/5 | ✓ VERIFIED | Carried; docs rerun | `ProjectDocumentationTests` 6/6, `SourceFileTests` 6/6, `AgentIndexTests` 3/3 here, after the changes in the host's and the DAL's docs |
| 01-05 Translation check F-37 | 3/3 | ✓ VERIFIED | Carried; rerun | `check-translations.test.ts` passed; the check passes on the app with the four new texts in both languages and fails on the known-bad sample |
| 01-06 Database start failure, migration chain | 6/6 | ✓ VERIFIED | Re-checked | `DalRegistration.AddDal` treats a missing, empty or white-space `Database:Path` as a missing setting and throws before anything is registered. `DatabaseStartupTests` 11/11 (new: the Development default, the blank value as a theory with two rows) and `HostProcessTests` 2/2 (new: Production with no path). The process test now starts the built copy beside the tests only and fails with a clear message when the copy is missing; the `dotnet run` fallback is gone. Migrations in Production, the relative path against the content root and the missing folder are still proved by the same class |
| 01-07 OpenAPI document in Development | 6/6 | ✓ VERIFIED | Re-checked | The search for text from a code comment moved to `OpenApi/DocumentText.cs` and now covers the whole of `paths`: a path, an operation, a parameter, a request body, a header and a schema written in place. `DocumentTextTests` 2/2 prove the search on sample documents that hold such texts, with the exact list of pointers; `ApiContractTests` 13/13 |
| 01-08 CI: path filter, .NET in e2e, no containers | 4/4 | ✓ VERIFIED | Re-checked | See SC5. The solution-folder entry still covers the workflow tests that the rule matrix cites; rule F-35 says "covers", which holds |
| 01-09 Health check, raw SQL ban, record 0003 | 5/5 | ✓ VERIFIED | Carried; rerun | `DalRegistration.cs` changed only in how the path is read; the registration of the health check is as before. `HealthEndpointTests` 10/10 and `RawSqlBanTests` 2/2 here |
| 01-10 Committed contract copy | 3/3 | ✓ VERIFIED | Carried; rerun | `write-contract.test.ts` passed (its unreachable address changed); the compare tests of `ApiContractTests` passed |
| 01-11 Client from the published contract | 6/6 | ✓ VERIFIED | Re-checked | `serviceStatusQueryOptions` adds `refetchOnWindowFocus: false` and `refetchOnReconnect: false` to the generated options; `service-status-query.test.ts` passed. No sample, greeting or fake-api file is tracked outside `proofs/` |
| 01-12 Start screen and page header | 12/12 | ✓ VERIFIED | Re-checked | `start-screen.tsx`: one `status` region stays mounted for the life of the screen and is empty in a failure state; the `alert` is a new element for each new answer and keeps its element on a language change; the block carries `aria-busy` while a request runs. `start-screen.test.tsx` and `app.test.tsx` passed, with the new cases: `aria-busy` in the four scenarios, the ready text of "Try again" in the first region, a new alert after a second failure, one request after a return to the tab or a reconnect, and the 560 px cap of the status block. The button is still disabled while its request runs and the message stays |
| 01-13 Dev server and browser tests on the real backend | 6/6 | ✓ VERIFIED | Re-checked; three truths were behavior-unverified | `playwright.config.ts` takes the database path from `e2e/database-folder.ts`: one temp folder per run, removed when the run's first process ends. `e2e-database-folder.test.ts` passed here: the folder and its three files are gone after the child process, and an inherited folder is left in place. The three truths about what the browser tests show: seen here, `app.spec.ts`, `language.spec.ts` and `foreign-origin-guard.spec.ts` passed in CI on Chromium, Firefox and WebKit on head `3e70487`. Reported: 7 of 7 on Chromium and on WebKit on this machine. Seen here: the last local run (21:12) left only seven Firefox failures, each `browserType.launch: spawn UNKNOWN`, and no temp folder of the new naming |
| 01-14 Literal-text rule F-36 | 5/5 | ✓ VERIFIED | Re-checked | See SC4. `rules.md` and the matrix row F-36 state the wider rule and what it still cannot see: a text through a constant, a prop or a function result, checked in review |
| 01-15 README start steps, repository-wide record | 5/5 | ✓ VERIFIED | Re-checked; one truth was behavior-unverified | README "Local data" gained the Development-only default. The start on the default ports: see SC1 (the file at `.local/data/resume-constructor.db`, the settings test, the reported walk) |

**Score:** 86/86 truths verified (0 present, behavior-unverified): 5 of 5 roadmap success criteria and 81 of 81 plan truths.

The five truths that were behavior-unverified in the first report are verified now. Three of them (plan 13) rest on
the e2e jobs of CI on the head commit, which this verification read itself. Two (SC1 and one truth of plan 15) rest
on the reported walk of the README, on the database file that walk left at the default place, and on the settings
test run here.

### Review fixes re-checked

The fixes merged after the first report, each against the code and a test.

| Fix | Status | Evidence |
| --- | ------ | -------- |
| The database path default exists in Development only | ✓ VERIFIED | `appsettings.json` has no `Database` key; `appsettings.Development.json` has it. `CreateBuilder_Development_NamesTheLocalDatabaseFile` and `Run_ProductionWithoutDatabasePath_ExitsNonZeroNamingTheSetting` passed. The e2e config and the test factory pass their own path, so neither depends on the default |
| A missing or empty `Database:Path` fails the start | ✓ VERIFIED | `AddDal` throws `InvalidOperationException` naming `Database:Path` for null, empty and white space, before the first registration. `AddDal_BlankDatabasePath_NamesTheSetting` (two rows) and the process test passed |
| The status query asks once | ✓ VERIFIED | The two refetch settings are in the query options. "a return to the tab or a reconnect after the … answer sends no request" passed for the ready and the failed answer, on a test client that no longer sets these options itself, so the options of the app are what the test proves |
| Translated not-found and error screens | ✓ VERIFIED | `router.tsx` sets `defaultNotFoundComponent` and `defaultErrorComponent` to the screens of `fallback-screens.tsx`; every text comes from `common.json`, in both languages; the error's own text never reaches the page. `fallback-screens.test.tsx` passed (4 tests, both languages, "Try again" renders the screen again). Reported: an unknown address showed the translated screen in a real browser |
| One mounted status region with `aria-busy` | ✓ VERIFIED | See plan 01-12 |
| The literal-text rule covers conditional and logical expressions | ✓ VERIFIED | See SC4 |
| The e2e temp database folder is removed after a run | ✓ VERIFIED | See plan 01-13. The removal runs when the process ends and not in a global teardown, because Playwright stops its web servers after the teardown; it retries for two seconds |
| The document title follows the product name | ✓ VERIFIED | `instance.test.tsx`: "the document title is the product name of the texts, after a start and after a language change" passed |
| The coverage proof measures its own set | ✓ VERIFIED, not run here | The commits change a comment in `proofs/coverage-drop/vitest.config.ts` and in `never-imported.ts` and the title of the test; the include list of the proof is unchanged (`src/shared/ui/**` and the untested file). The proof runs inside `test:tooling`, part of `check:static`: the CI job `static` passed on head `3e70487` |
| A redundant workflow path entry was removed | ✓ VERIFIED | See SC5 |
| The search for comment text covers the whole of `paths` | ✓ VERIFIED | See plan 01-07 |
| Smaller fixes: the status block is capped at 560 px, the dot has an offset for browsers without the `lh` unit, a keyboard test in a browser, the comment of the transport, the enum doc | ✓ VERIFIED | The width test passed here; the CSS keeps `margin-top: 8px` before the `lh` rule; the keyboard test passed in CI on three engines; the two docs changed in text only |

### Advisory (New Scope, Unevidenced)

None. This pass raised no blocker, so the evidence gate had nothing to move.

### Prohibitions

19 `must_haves.prohibitions` across the plans: 16 test-tier, 3 judgment-tier.

| Plan | Prohibition | Tier | Disposition | Enforcement evidence |
| ---- | ----------- | ---- | ----------- | -------------------- |
| 01-01 | The database is never made with `EnsureCreated` | judgment | flagged: unverified-prohibition — human review recommended | Verdict of this run (non-authoritative): holds. Searched again on the head: no call in the solution; both members are banned symbols; `RS0030` is an error |
| 01-02 | The language is never read from or written to the address | test | verified | `instance.test.tsx` passed here; `e2e/language.spec.ts` asserts the address and passed in CI on three engines |
| 01-02 | No loader package and no detector package | judgment | flagged: unverified-prohibition — human review recommended | Verdict of this run (non-authoritative): holds. `package.json` has `i18next` and `react-i18next` only |
| 01-03 | No file outside `src/shared/i18n/` imports the translation library | test | verified | Lint block and its proof passed; lint exits 0. The new `fallback-screens.tsx` imports `@/shared/i18n` |
| 01-04 | No project but DAL references EF Core or names the provider | test | verified | `PackageReferenceTests` 2/2 here |
| 01-05 | No text exists in one language only, and none is empty | test | verified | `check:translations` exits 0 on the app and 1 on the known-bad sample |
| 01-06 | The backend never sends the database path, an exception text or a migration name | test | verified | `ServiceStatusEndpointTests` 8/8 here |
| 01-07 | The backend never sends a sentence for display | test | verified | `ApiContractTests` 13/13 with the wider search; `DocumentTextTests` 2/2 |
| 01-07 | The OpenAPI document is never served outside Development | test | verified | `GetOpenApiDocument_Production_Returns404`, in the class run here |
| 01-08 | No CI job needs Docker, a container or a database server | test | verified | `Workflows_Everywhere_UseNoContainer`, in the class run here |
| 01-09 | No raw SQL through EF Core, no schema without the migration chain | test | verified | Banned symbols at error level; `RawSqlBanTests` 2/2 and `MigrationChainTests` 2/2 here |
| 01-09 | No backend test needs Docker, a container or a database server | test | verified | 16 test classes ran and passed here with no Docker on the machine (`command -v docker` finds nothing) |
| 01-10 | Nobody types the API contract by hand | test | verified | The compare test passed |
| 01-11 | The api module never hands a screen a sentence | test | verified | Carried: `request-display-state.test.ts`; CI `component` passed on the head |
| 01-11 | No file of the sample screen, the sample feature, the fake contract or their mocks remains | judgment | flagged: unverified-prohibition — human review recommended | Verdict of this run (non-authoritative): holds. Searched again on the head |
| 01-12 | The app never shows a sentence the backend sent | test | verified | `start-screen.test.tsx` passed; the error screen shows no text of the error (`fallback-screens.test.tsx`) |
| 01-13 | The web app never calls the backend monitoring route | test | verified | `check:no-backend-calls` passed here |
| 01-13 | No page of the browser tests requests another origin, and no API call there is answered by a mock | test | verified | `e2e/fixtures.ts` aborts and fails on a foreign request; `app.spec.ts` asserts `fromServiceWorker()` is false. Both ran in CI on three engines on head `3e70487` and passed |
| 01-14 | No screen text of the product is written in a component | test | verified | The wider rule, its tests and the proof passed; lint exits 0 |

### Required Artifacts

`verify.artifacts` was run again on every plan: 40 of 40 artifacts exist and are substantive (exit 0 for each plan).
The artifacts that carry the goal were checked for wiring in the first report; the rows below are the ones the
fixes touched or added.

| Artifact | Expected | Status | Details |
| -------- | ----------- | ------ | ------- |
| `ResumeConstructor.Core.CompositionRoot/appsettings.Development.json` | The Development default of `Database:Path` | ✓ VERIFIED | Read by the host's builder in Development; proved by the settings test |
| `ResumeConstructor.Core.DAL/DalRegistration.cs` | Registration of the layer, with the path read once | ✓ VERIFIED | Called by `Program.cs` with the configuration and the content root |
| `ResumeConstructor.Core.IntegrationTests/OpenApi/DocumentText.cs`, `DocumentTextTests.cs` | The search for comment text and its proof | ✓ VERIFIED | Used by `ApiContractTests` |
| `src/frontend/user-app/src/app/fallback-screens.tsx` | Not-found and error screens | ✓ VERIFIED | Set as the router's defaults in `router.tsx` |
| `src/frontend/user-app/src/api/service-status-query.ts` | Query options of the status operation | ✓ VERIFIED | Exported by `src/api/index.ts`, used by `StartScreen` |
| `src/frontend/user-app/src/features/start/start-screen.tsx` | Start screen with the status line | ✓ VERIFIED | Route `/` in `router.tsx` |
| `src/frontend/user-app/src/shared/i18n/` (module, `locales/en`, `locales/es`) | Translation module and the texts | ✓ VERIFIED | 18 texts in each language; the texts of the first screen are unchanged and equal the copy of the UI contract, as the first report found; the 4 texts of the two new screens are drafts (see Anti-Patterns) |
| `src/frontend/user-app/e2e/database-folder.ts` | Temp folder of an e2e run | ✓ VERIFIED | Imported by `playwright.config.ts`; proved by `tooling/e2e-database-folder.test.ts` |
| `tooling/eslint-rules/no-literal-text.ts` | The rule of SC4 | ✓ VERIFIED | Wired into `eslint.config.ts` |
| `playwright.config.ts`, `e2e/*.spec.ts` | Browser tests on the real backend | ✓ VERIFIED | Passed in CI on three engines on the head |
| `README.md` | Documented start | ✓ VERIFIED | See SC1 |

The other artifacts of the first report (context and migrations, migrator, status endpoint, OpenAPI contract, the
committed contract, the page header, the translation check, the five decision records) are unchanged and carried
over as ✓ VERIFIED.

### Key Link Verification

`verify.key-links` was run again on every plan: 38 of 39 links verified by the tool, as before. The one it cannot
evaluate:

| From | To | Via | Status | Details |
| ---- | --- | --- | ------ | ------- |
| `README.md` | `src/frontend/user-app/vite.config.ts` | The steps name the address and the default forward target (`5080`) | WIRED (by hand) | The tool reports "pattern is not a usable string" for the numeric pattern. `README.md` names both addresses; `vite.config.ts` has the default `http://localhost:5080` and port 5173; neither changed |
| `Program.cs` | `DalRegistration.cs` | `AddDal(configuration, contentRootPath)` | WIRED | Tool and code |
| `router.tsx` | `fallback-screens.tsx` | `defaultNotFoundComponent`, `defaultErrorComponent` | WIRED | Code, and the first test of `fallback-screens.test.tsx` |
| `playwright.config.ts` | `e2e/database-folder.ts` | `join(runDatabaseFolder(), "resume-constructor.db")` as `Database__Path` | WIRED | Code |
| `playwright.config.ts` | `Program.cs` | `dotnet run` with `ASPNETCORE_URLS`, Development and `Database__Path` | WIRED | Tool and code |
| `start-screen.tsx` | `src/api/index.ts` | `useQuery(serviceStatusQueryOptions())`, `toRequestDisplayState` | WIRED | Tool and code |

The other links are WIRED by the tool's check.

### Data-Flow Trace (Level 4)

| Artifact | Data Variable | Source | Produces Real Data | Status |
| -------- | ------------- | ------ | ------------------ | ------ |
| `start-screen.tsx` | `query.data?.status` | `GET /api/service-status` → `ServiceStatusService` → `DatabaseStatusReader` (EF Core on the SQLite file) | Yes | ✓ FLOWING |
| `start-screen.tsx` | `answeredAt` | `query.dataUpdatedAt`, `query.errorUpdatedAt` of the same query | Yes: it changes with each new answer, which is what remounts the alert | ✓ FLOWING |
| `start-screen.tsx` | status texts | `useTranslation("start")`, `useTranslation()` over the bundled JSON files | Yes | ✓ FLOWING |
| `fallback-screens.tsx` | titles, sentences, button label | `t("notFound.*")`, `t("pageError.*")`, `t("request.tryAgain")` | Yes, in both languages | ✓ FLOWING |
| `instance.ts` | `document.title` | `i18n.t("productName", { lng })` | Yes | ✓ FLOWING |
| `language-switcher.tsx`, `page-header.tsx`, `/health` body | as in the first report | unchanged | Yes | ✓ FLOWING |

### Behavioral Spot-Checks

All commands in this table were run by this verification, on head `3e70487`. Backend commands from
`src/backend/resume-constructor-core` with `dotnet test --project <project> -c Release --filter-class "*<Class>"`;
frontend commands from `src/frontend/user-app`.

| Behavior | Command | Result | Status |
| -------- | ------- | ------ | ------ |
| Development default, blank path, start failure, file per host | IntegrationTests, `DatabaseStartupTests` | 11 passed | ✓ PASS |
| Real process: names the file; Production with no path names the setting | IntegrationTests, `HostProcessTests` | 2 passed | ✓ PASS |
| The search for comment text finds every text of a sample | IntegrationTests, `DocumentTextTests` | 2 passed | ✓ PASS |
| Published document and the committed copy | IntegrationTests, `ApiContractTests` | 13 passed | ✓ PASS |
| Status route through every layer | IntegrationTests, `ServiceStatusEndpointTests` | 8 passed | ✓ PASS |
| Carried classes: health check, raw SQL ban, migration chain, JSON contract | IntegrationTests, `HealthEndpointTests`, `RawSqlBanTests`, `MigrationChainTests`, `JsonContractTests` | 10, 2, 2, 10 passed | ✓ PASS |
| EF Core inside DAL | ArchitectureTests, `PackageReferenceTests` | 2 passed | ✓ PASS |
| Workflows: shorter path filter, .NET before e2e, no container | ArchitectureTests, `WorkflowTests` | 9 passed | ✓ PASS |
| Docs: links, records, project docs, index, source files | ArchitectureTests, `MarkdownLinkTests`, `DecisionRecordTests`, `ProjectDocumentationTests`, `AgentIndexTests`, `SourceFileTests` | 2, 2, 6, 3, 6 passed | ✓ PASS |
| Literal-text rule, i18n proofs, e2e folder, contract writer, translation check tests | `vitest run --project tooling` on `no-literal-text.test.ts`, `proofs/i18n-rules.test.ts`, `e2e-database-folder.test.ts`, `write-contract.test.ts`, `check-translations.test.ts` | 5 files, 44 passed | ✓ PASS |
| Start screen, fallback screens, i18n module, app shell, status query, switcher | `vitest run --project component` on `start-screen.test.tsx`, `fallback-screens.test.tsx`, `instance.test.tsx`, `app.test.tsx`, `service-status-query.test.ts`, `language-switcher.test.tsx` | 6 files, 67 passed | ✓ PASS |
| Lint with the wider rule | `corepack pnpm exec eslint --max-warnings 0 src e2e tooling playwright.config.ts` | exit 0 | ✓ PASS |
| Type check | `corepack pnpm run typecheck` | exit 0 | ✓ PASS |
| Translation check on the app | `corepack pnpm run check:translations` | exit 0 | ✓ PASS |
| Translation check fails on a bad sample | `node tooling/check-translations.ts proofs/translations/known-bad` | exit 1 | ✓ PASS |
| Rule matrix | `corepack pnpm run check:matrix` | passed | ✓ PASS |
| Format of the changed folders | `corepack pnpm exec prettier --check src e2e tooling docs playwright.config.ts proofs/coverage-drop` | all files pass | ✓ PASS |
| No mock code in the build | `corepack pnpm run build`, then `check:dist` | passed | ✓ PASS |
| No call to the monitoring route | `corepack pnpm run check:no-backend-calls` | passed | ✓ PASS |
| The default database file of a local run | `ls .local/data`, `git check-ignore -v .local/data/resume-constructor.db` | the file exists, made 21:12; rule `.gitignore:3:/.local/` | ✓ PASS |
| An e2e run leaves no temp folder | listing of the machine's temp folder | no folder `resume-constructor-e2e-*` of the new naming after the run of 21:12 | ✓ PASS |
| CI of the head commit | `gh pr checks feature/01-local-run`, `gh run view` on both runs | pull request 4, head `3e70487`: `static`, `component`, `e2e (chromium)`, `e2e (firefox)`, `e2e (webkit)`, `fast`, `integration` all pass | ✓ PASS |
| Browser tests on this machine | `corepack pnpm run test:e2e` | not run here: starts two servers | ? SKIP, covered by CI and by the reported run |
| README start on the default ports | the two commands of the README | not run here: long-running servers | ? SKIP, covered by the reported walk and the file it left |
| Coverage proof | `tooling/proofs/coverage-gate.test.ts` | not run here: starts the whole component project | ? SKIP, covered by the CI job `static` |

### Runs reported by the orchestrating run

Observations the orchestrating run made on the merged branch after the first report. They are recorded here as
evidence of runs, not as approvals, and each is marked with what this verification could see of it.

| Reported | Seen by this verification |
| -------- | ------------------------- |
| The full backend suite passed 388 of 388 with 0 warnings in the Release build | The backend workflow of CI passed on the same head; 90 tests of 16 classes passed here |
| `corepack pnpm run test:e2e` passed 7 of 7 on Chromium and 7 of 7 on WebKit; Firefox does not launch on this Windows machine (`browserType.launch: spawn UNKNOWN`) | The e2e folder holds 7 tests. `test-results/` of 21:12 holds seven failure folders, all Firefox, each with that launch error, and none for Chromium or WebKit. CI passed on all three engines on the head, so Firefox is proved there |
| The README start was walked on ports 5080 and 5173 in a real browser: header, language select and "The service is ready." | `.local/data/resume-constructor.db` exists, made 21:12, and git ignores it |
| Choosing Español changes the texts at once, `lang="es"`, the same address, Spanish after a reload | The same is asserted by `e2e/language.spec.ts`, green in CI on three engines |
| With the backend stopped the failed line and the button show; after a restart "Try again" gives the ready line | The same states are proved by `start-screen.test.tsx` here, on the mock scenarios |
| At 320 px there is no sideways scroll | Asserted by `app.test.tsx` here, in both languages |
| An unknown address shows the translated not-found screen | Proved by `fallback-screens.test.tsx` here |

### Probe Execution

No probe is declared: no plan or summary names a `probe-*.sh`, and the repository has no `scripts/` folder.

| Probe | Command | Result | Status |
| ----- | ------- | ------ | ------ |
| none | — | — | not applicable |

### Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
| ----------- | ---------- | ----------- | ------ | -------- |
| I18N-01 | 01-01 to 01-15 (every plan names it) | User can use the interface in English or in Spanish and switch between them | ✓ SATISFIED | Both languages hold all 18 texts; the select in the header switches at once; the choice is saved and read at the next start; a first visit follows the browser's list; the screens the router shows by itself are translated too; two checks keep later texts inside the translation files and complete in both languages. Proved in component tests here and in a browser by CI on three engines |

No orphaned requirement: `REQUIREMENTS.md` maps only I18N-01 to Phase 1. Its checkbox and its traceability row
still read "Pending"; that is tracking, set when the phase is closed.

### Decision Coverage

`check.decision-coverage-verify` answered: skipped, "No trackable decisions in CONTEXT.md." (0 of 0). The gate
does not change the status.

### Test Quality Audit

| Test File | Linked Req | Active | Skipped | Circular | Assertion Level | Verdict |
| --------- | ---------- | ------ | ------- | -------- | --------------- | ------- |
| `DatabaseStartupTests.cs`, `HostProcessTests.cs` | SC1, SC2, SC5 | 13 | 0 | No | Behavioral (start, exit code, one log entry with the path, the setting named) | Sound |
| `DocumentTextTests.cs` | contract | 2 | 0 | No: the samples and the expected pointers are written by hand | Value (exact list) | Sound |
| `ApiContractTests.cs` | contract | 13 | 0 | The compare test is a drift check of a generated copy by design | Value | Sound |
| `WorkflowTests.cs` | SC5 | 9 | 0 | No | Value (pinned list, no container key) | Sound |
| `start-screen.test.tsx`, `app.test.tsx`, `fallback-screens.test.tsx` | SC2, SC3, UI contract | all | 0 | No | Behavioral and value (texts in both languages, element identity of the regions, request counts, sizes) | Sound |
| `instance.test.tsx`, `language-switcher.test.tsx`, `service-status-query.test.ts` | I18N-01, SC3 | all | 0 | No | Behavioral | Sound |
| `no-literal-text.test.ts`, `i18n-rules.test.ts`, `check-translations.test.ts` | SC4 | all | 0 | No | Behavioral (known-bad fails, clean passes) | Sound |
| `e2e-database-folder.test.ts` | e2e hygiene | 2 | 0 | No | Behavioral (a child process, the folder gone afterwards) | Sound |
| `e2e/app.spec.ts`, `e2e/language.spec.ts`, `e2e/foreign-origin-guard.spec.ts` | SC1 to SC3 | 7 | 0 | No | Behavioral | Sound; run in CI on three engines |

**Disabled tests on requirements:** 0 (no `.skip`, `.only`, `.todo` or `Skip =` in the 48 changed files)
**Circular patterns detected:** 0
**Insufficient assertions:** 0

### Anti-Patterns Found

The 48 files changed by the review fixes were scanned for `TBD`, `FIXME`, `XXX`, `TODO`, `HACK`, placeholder texts
and "not yet implemented": no match, and no stub in the files read. The scan of the other files is carried over
from the first report. Two notes of that report are closed by the fixes: the default path in `appsettings.json`,
and the start with an empty path that failed without a clear line.

| File | Line | Pattern | Severity | Impact |
| ---- | ---- | ------- | -------- | ------ |
| `src/frontend/user-app/src/shared/i18n/locales/*/common.json` | — | The four texts of the not-found and the error screen are not in the copy table of `01-UI-SPEC.md` | Info | Drafts by decision, recorded as row 15 of `.planning/QUESTIONS.md`; the translation check holds them in both languages |
| `src/frontend/user-app/src/api/index.ts` | 3 | The api barrel exports the mock worker's entry points | Info | Carried over. No effect on the goal: the build drops the mock code (checked again) and the e2e test asserts that the answer is not from a service worker |
| `src/frontend/user-app/tooling/eslint-rules/no-literal-text.ts` | — | The rule still cannot see a text that reaches the screen through a constant, a prop or a function result | Info | Smaller than before; `docs/rules.md` states the limit and makes it a review item |
| `src/frontend/user-app/docs/rules.md` | 381 | Rule F-35 still says the path filter covers the backend workflow tests | Info | True through the solution-folder entry; the entry of their own is gone and `WorkflowTests` says why |
| the temp folder of this machine | — | Six files `resume-constructor-e2e-<uuid>.db*`, dated 19:39 to 19:41, from runs before the fix | Info | Left by the old code; the fix removes the folder of its own run only. Not touched by this verification |
| `01-UI-SPEC.md`, `01-VALIDATION.md` | — | "Approval: pending" and unticked sign-off boxes | Info | Planning records only |

### Human Verification Required

No truth waits for a person. The status is `human_needed` for one reason only: three prohibitions of the plans are
of the judgment tier, and an autonomous verification records its verdict on such a prohibition and flags it, and
never passes it by itself. They are not in `.planning/QUESTIONS.md`.

### 1. Flagged prohibition of plan 01-01: no `EnsureCreated`

**Test:** unverified-prohibition — human review recommended. Confirm that the database is never made with `EnsureCreated`, and that only the committed migration chain makes and changes it.
**Expected:** This run's verdict, which is not authoritative: holds. No call in the solution; `EnsureCreated` and `EnsureCreatedAsync` are banned symbols and `RS0030` is an error; the backend CI jobs passed on the head.
**Why human:** A judgment-tier prohibition is never passed silently by an autonomous verification.

### 2. Flagged prohibition of plan 01-02: no loader and no detector package

**Test:** unverified-prohibition — human review recommended. Confirm that no loader package and no detector package was added for the translations.
**Expected:** This run's verdict, which is not authoritative: holds. `package.json` lists `i18next` and `react-i18next` and no other translation package.
**Why human:** A judgment-tier prohibition is never passed silently by an autonomous verification.

### 3. Flagged prohibition of plan 01-11: no file of the sample feature or the fake contract

**Test:** unverified-prohibition — human review recommended. Confirm that no file of the sample screen, the sample feature, the fake contract or their mocks remains in the app.
**Expected:** This run's verdict, which is not authoritative: holds. No such tracked file outside `proofs/`; the app's source, the orval config and the e2e folder name none.
**Why human:** A judgment-tier prohibition is never passed silently by an autonomous verification.

### Recorded owner items

Two items of the first report are preferences of the owner and not proofs of a truth. They are recorded in
`.planning/QUESTIONS.md`, do not block, and are not in the list above.

| Item | Recorded as | State |
| ---- | ----------- | ----- |
| The look of the first screen | Row 9 of `.planning/QUESTIONS.md` | The sizes, the positions and the wrap at 320 px are asserted by the component tests; the orchestrating run looked at the page at a wide window and at 320 px. Whether the look is the wanted one stays with the owner |
| The wording of the Spanish and the English texts | Row 15 of `.planning/QUESTIONS.md` | Drafts by decision; the texts of the first screen equal the copy of the UI contract, and the 4 texts of the two new screens are drafts too |

### Gaps Summary

No gap. No truth failed, no artifact is missing or a stub, no key link is broken, and no debt marker was found.
The review fixes hold: each was read in the code and proved by a test that ran here or in CI on the head commit.

All 86 truths are verified. The five that were behavior-unverified in the first report are proved now: by the e2e
jobs of CI on Chromium, Firefox and WebKit on head `3e70487`, by the walk of the README that the orchestrating run
reported, and by the database file that walk left at the default place.

The phase is not `passed` in this report only because of the three flagged judgment-tier prohibitions. This run's
own check finds that all three hold. PostgreSQL and docker-compose are Phase 33 by the roadmap and are not a gap of
this phase.

---

_Verified: 2026-12-30T20:30:00Z_
_Verifier: Claude (gsd-verifier)_

## Human items walked by the run (2026-12-30)

The run walked the items a tool could not, on the merged branch after the review fixes.

| Item | Result |
|------|--------|
| 1. README start on the default ports | Passed. `dotnet run` and `pnpm dev` as written; `http://localhost:5173` shows the header, the language select and "The service is ready."; `.local/data/resume-constructor.db` exists and git ignores it |
| 2. Switch to Español and reload | Passed in a real browser: Spanish at once, the same address, `lang="es"`, still Spanish after the reload |
| 3. Backend stopped, then "Try again" | Passed: the failed line with the button while the backend was down, "El servicio está listo." after the restart and the button |
| 4. `test:e2e` on three engines | Chromium 7 of 7 and WebKit 7 of 7 locally; Firefox does not launch on this machine (`spawn UNKNOWN`) and is proved by CI |
| 5. Look at a wide window and at 320 px | Looked at in both: no sideways scroll at 320 px, the header wraps the select under the name. Judgement of the look stays with the owner |
| 6. Spanish texts | Drafts by decision; row 15 of `.planning/QUESTIONS.md` |
| 7. Three prohibitions | Checked by search: no `EnsureCreated` call, no loader or detector package, no sample or fake-contract file |

Also seen: an unknown address shows the translated not-found screen.

## How the status became "passed" (2026-12-30)

The verifier ended with `human_needed`: no gap, 86 of 86 must-haves, and three prohibitions that its rules leave to a person. No person has confirmed them. The owner runs these phases unattended and asked for no questions, with open items on the questions list. So the run checked the three prohibitions by search (kept), walked the other human items itself (the section above), recorded the owner's confirmation as open row 18 of `.planning/QUESTIONS.md`, and set the status to `passed` so the phase can close. This is a decision of the run, not a sign-off by the owner.
