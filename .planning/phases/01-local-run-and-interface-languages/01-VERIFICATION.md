---
phase: 01-local-run-and-interface-languages
verified: 2026-12-30T19:30:00Z
status: human_needed
score: 81/86 must-haves verified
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
  - src/frontend/user-app/src/app/app.test.tsx
  - src/frontend/user-app/src/app/app.tsx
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
  - src/frontend/user-app/tooling/eslint-rules/create-rule.ts
  - src/frontend/user-app/tooling/eslint-rules/index.ts
  - src/frontend/user-app/tooling/eslint-rules/no-literal-text.test.ts
  - src/frontend/user-app/tooling/eslint-rules/no-literal-text.ts
  - src/frontend/user-app/tooling/proofs/i18n-rules.test.ts
  - src/frontend/user-app/tooling/proofs/pipeline-checks.test.ts
  - src/frontend/user-app/tooling/vitest-browser-setup.ts
  - src/frontend/user-app/tooling/write-contract.test.ts
  - src/frontend/user-app/tooling/write-contract.ts
  - src/frontend/user-app/tsconfig.test.json
  - src/frontend/user-app/vite.config.ts
  - src/frontend/user-app/vitest.config.ts
covered_digest: "v4:sha256:d7f7aa2af68876cc687e9b2079d3e7bd7c3f550663035d0357b0ef8c9d93726c"
behavior_unverified: 5
overrides_applied: 0
behavior_unverified_items:
  - truth: "SC1: Developer follows the documented steps on a fresh checkout: starts the backend and the web app directly and opens the app at one local address"
    test: "From the repository root run the two commands of README.md on their default ports (dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot; then in src/frontend/user-app: corepack pnpm install --frozen-lockfile and corepack pnpm dev) and open http://localhost:5173"
    expected: "The page opens at http://localhost:5173 and shows 'Resume Constructor', the language select and 'The service is ready.'; .local/data/resume-constructor.db exists afterwards and git status does not list it"
    why_human: "The verification run may start no long-running server, so the two programs were never started together here. Every link of the chain is present and wired, and the parts are test-proven, but the start itself was not observed"
  - truth: "01-15: Started with the two commands of the README on their default ports, http://localhost:5173/api/service-status answers 200 with the ready value through the dev server's forward to http://localhost:5080, and the database file exists at .local/data/resume-constructor.db"
    test: "With both programs of the README running, request http://localhost:5173/api/service-status"
    expected: "200 with {\"status\":\"Ready\"}; the file .local/data/resume-constructor.db exists (it does not exist in this checkout now: the earlier walk ran in a worktree)"
    why_human: "Needs both servers running on the default ports"
  - truth: "01-13: In the browser tests the start screen shows the ready text, answered by the real backend through EF Core and a real SQLite file, and every request of the page goes to the app's own origin"
    test: "In src/frontend/user-app run corepack pnpm run test:e2e (part of the end-of-phase full run)"
    expected: "e2e/app.spec.ts passes on chromium, firefox and webkit: the status answer comes from the app's own origin, is not from a service worker, and reads {\"status\":\"Ready\"}"
    why_human: "The Playwright run starts a backend and a dev server; it is part of the full suite, which this verification must not run"
  - truth: "01-13: Switching the language on the first screen changes its texts at once, the choice is still there after a reload, and the address stays the same"
    test: "Same Playwright run: e2e/language.spec.ts, first test"
    expected: "Passes on the three engines: Spanish texts after the choice with no reload, Spanish again after page.reload(), the same address throughout"
    why_human: "The real page reload is proved only by the browser test; the component tests that ran here prove the save and the new start of the module, not a browser reload"
  - truth: "01-13: A first visit from a browser whose language list starts with Spanish shows the screen in Spanish"
    test: "Same Playwright run: e2e/language.spec.ts, the describe block with locale es-MX"
    expected: "Passes on the three engines, and nothing is saved in localStorage"
    why_human: "Browser-level proof; the detection function and the module start were proved here by component tests only"
human_verification:
  - test: "Walk the README from the repository root on the default ports. Terminal 1: dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot. Terminal 2: cd src/frontend/user-app; corepack pnpm install --frozen-lockfile; corepack pnpm dev. Open http://localhost:5173"
    expected: "The page shows the header with 'Resume Constructor' and the select 'Language', the title 'One library, many resumes', the sentence, and the status line 'The service is ready.' with a green dot. .local/data/resume-constructor.db exists and git status does not list it. No step used Docker, a container or a database server"
    why_human: "Success criterion 1 is a walk of documented steps with two running programs and a browser; this verification may start no server"
  - test: "On the open page choose 'Español' in the select, then reload the page (F5), then choose 'English'"
    expected: "After the choice every text is Spanish at once, with no reload: 'Idioma', 'Una biblioteca, muchos currículums', 'El servicio está listo.'; the address stays http://localhost:5173/ and the html element has lang='es'. After the reload the page is still Spanish, with no English flash. 'English' brings the English texts back"
    why_human: "Success criterion 3 in a real browser: the reload and the first paint cannot be seen by a component test"
  - test: "Stop the backend (Ctrl+C in terminal 1) and reload the page; then start the backend again and press 'Try again'"
    expected: "With the backend stopped the status line turns to an alert with a red dot, 'The server failed to answer. Try again.' (or the Spanish text) and the button 'Try again'; no server text, path or stack is on the page. After the restart 'Try again' shows 'The service is ready.' and the button leaves"
    why_human: "Shows in the browser that the screen reads the real backend and not a mock (success criterion 2); needs running programs"
  - test: "Run the browser tests in the end-of-phase full run: in src/frontend/user-app, corepack pnpm run test:e2e"
    expected: "e2e/app.spec.ts, e2e/language.spec.ts and e2e/foreign-origin-guard.spec.ts pass on chromium, firefox and webkit"
    why_human: "The Playwright run starts the backend and the dev server and is part of the full suite; it was not run here. It carries the three behavior-unverified truths of plan 13"
  - test: "Look at the page against 01-UI-SPEC.md: at a wide window and at 320 px width, in English and in Spanish; hover the select; Tab to the select"
    expected: "White header bar with a 1 px line below, product name left in 15 px bold, select right; at 320 px the select drops under the product name and the page has no horizontal scroll bar; the title is the largest and darkest element; nothing is blue on a healthy page except the select border on hover and the focus ring; the status dot is green when ready"
    why_human: "The look of the screen. The component tests assert sizes and positions, not what a person sees"
  - test: "Read the Spanish texts in src/frontend/user-app/src/shared/i18n/locales/es/common.json and es/start.json"
    expected: "The 15 texts read as natural neutral Spanish with the informal 'tú'. They equal the copy of 01-UI-SPEC.md word for word; they are drafts by decision (QUESTIONS.md entries 8 and 9)"
    why_human: "Wording is the owner's call; a program can only compare the texts with the contract"
  - test: "unverified-prohibition — human review recommended (3 judgment-tier prohibitions): (a) 01-01 'The database is never made with EnsureCreated'; (b) 01-02 'No loader package and no detector package is added'; (c) 01-11 'No file of the sample screen, the sample feature, the fake contract or their mocks remains in the app'"
    expected: "Non-authoritative verdict of this run: all three hold. (a) no call in the solution, and EnsureCreated and EnsureCreatedAsync are banned symbols at error level, RawSqlBanTests passed; (b) package.json lists only i18next and react-i18next as translation packages; (c) git ls-files of the app holds no sample, greeting or fake-api file outside proofs/, and the app's source names none"
    why_human: "Judgment-tier prohibitions are never passed silently by an autonomous verification"
---

# Phase 1: Local run and interface languages Verification Report

**Phase Goal:** The first screen of the app talks to the real backend and a real SQLite database, through EF Core, and speaks English and Spanish. The product runs on the developer's machine with no Docker, no container, no PostgreSQL and no connection to a database on another machine: the backend and the web app are started directly, and the SQLite database is one file, kept out of the committed files. The backend's tests use SQLite too. A new decision record replaces the part of the backend's record 0002 and of its testing doc that starts PostgreSQL in a container.
**Verified:** 2026-12-30T19:30:00Z
**Status:** human_needed
**Re-verification:** No — initial verification
**Branch:** `feature/01-local-run`, head `8310e38`, 125 commits ahead of `main`

## How this was verified

The summaries were not used as evidence. Each claim below was checked against the code, the docs and the tests
that exist now. Narrow commands were run in this verification's own process; their results are in
[Behavioral Spot-Checks](#behavioral-spot-checks).

Not run, by the rules of this run: the full backend and frontend suites, the Playwright e2e suite (it starts a
backend and a dev server), `pnpm run generate:check`, and the two programs of the README on their default ports.
Truths that rest only on those runs are marked PRESENT_BEHAVIOR_UNVERIFIED and are listed under human verification.

No Docker is on this machine (`command -v docker` finds nothing), and every test run below passed.

## Goal Achievement

### Observable Truths: roadmap success criteria

| # | Truth | Status | Evidence |
| --- | ------- | ---------- | -------------- |
| SC1 | Developer follows the documented steps on a fresh checkout: starts the backend and the web app directly and opens the app at one local address. No step needs Docker, a container, an installed database server or a database on another machine. The SQLite file is made by the first start | ⚠️ PRESENT_BEHAVIOR_UNVERIFIED | Present and wired. `README.md` "Start the product" has two commands in two terminals and the one address `http://localhost:5173`; the only line that names Docker says none is needed. `vite.config.ts`: port 5173, `strictPort`, forward of `/api/` to `BACKEND_URL ?? "http://localhost:5080"`. `launchSettings.json`: `http://localhost:5080`, Development. `appsettings.json`: `Database:Path` = `../../../../.local/data/resume-constructor.db`; `dotnet msbuild -getProperty:RunWorkingDirectory` gives the project folder, so the path resolves to `<root>/.local/data/resume-constructor.db`; `git check-ignore` names the rule `/.local/`. `DatabaseMigrator` makes the folder and applies the migrations at start (`DatabaseStartupTests.CreateClient_MissingFolder_MakesTheFolderAndTheFile` passed). Not observed: the two programs running together and the page in a browser. `.local/data/` does not exist in this checkout (the walk of plan 15 ran in a worktree) |
| SC2 | The first screen talks to the real backend, and through it and EF Core to the real SQLite database, not to a mock. When the backend cannot make or open the database file, it says so and names the file | ✓ VERIFIED | Data flow traced end to end: `StartScreen` → `useQuery(serviceStatusQueryOptions())` → generated `getServiceStatus` → `httpClient` → ky over `fetch` → `/api/service-status` on the page's own origin → dev-server forward → `MapGet(ApiRoutes.ServiceStatus)` → `IServiceStatusService` → `IDatabaseStatusReader` → `CanConnectAsync` and `GetPendingMigrationsAsync` on the SQLite file through `ResumeDbContext`. No static fallback anywhere in the chain. `main.tsx` starts no mock worker; only `tooling/vitest-browser-setup.ts` calls `startMockWorker`; `vite build` + `check:dist` passed here (no mock marker in `dist/`). `ServiceStatusEndpointTests` 8/8 passed on the real host with a real file. Failure: `DatabaseStartupTests` 8/8 and `HostProcessTests` 1/1 passed: the real process exits non-zero after exactly one DAL error line, event 2000, whose `Path` is the full path of the file. Live view in a browser: human items 1 and 3 |
| SC3 | User switches the interface between English and Spanish on the first screen, and the choice is kept after a reload | ✓ VERIFIED | `LanguageSwitcher` (native select, visible label) is in `PageHeader`, which `RootLayout` renders above `main` on `/`. `setLanguage` changes the language, writes `localStorage["resume-constructor.language"]`, and `lang` on `html` follows; `initI18n` reads the saved value before the first render (`main.tsx` awaits it). Ran and passed: `instance.test.tsx` ("setLanguage switches a rendered text at once, saves the choice and sets the lang attribute", "the saved choice is still there after a new start"), `language-switcher.test.tsx`, `detect-language.test.ts` (24 tests), and `app.test.tsx` "choosing Español in the header changes the screen title and the select label at once". The reload in a real browser is `e2e/language.spec.ts`, not run here: human items 2 and 4 |
| SC4 | Developer who puts a screen text outside the translation files, or leaves a text out of one language, gets a failed check | ✓ VERIFIED | Text outside the files: local rule `local/no-literal-text` at `error` in the block `user-app/literal-text` (`src/**/*.tsx`), run by `pnpm run lint`, inside `check:static`. Its rule-tester cases and the proof on the known-bad sample `proofs/literal-text/known-bad` passed here; `eslint --max-warnings 0 src` on the real app exits 0. Text missing in a language: `node tooling/check-translations.ts proofs/translations/known-bad` exits 1 with 6 problems, each with file and key (missing file, missing key both ways, empty text, other placeholder); on the real app it exits 0. `check:translations` is inside `check:static`, which the CI job `static` runs. The type check also fails on a key missing in Spanish (`resources.ts`, `satisfies`) |
| SC5 | The backend's tests that need a database run on SQLite through EF Core, each test run on a clean database, with no container and no database server, on the developer's machine and in CI. No check of the repository needs Docker. A new decision record replaces the PostgreSQL-in-a-container part of record 0002 and of the testing doc, and says the tests move to PostgreSQL in Phase 33 | ✓ VERIFIED | `ResumeApiFactory`: one temp folder per factory, a new `{guid}.db` per host through `UseSetting("Database:Path")`, pools cleared and folder deleted on dispose; `CreateClient_TwoFactories_UseTheirOwnFiles` passed. No `InMemory`, `:memory:`, `Npgsql`, `Testcontainers` or `postgres` in the solution's code or pins. `.github/` holds no `docker`, `container`, `services:` or `postgres`; `WorkflowTests` 9/9 passed, with `Workflows_Everywhere_UseNoContainer`. All test classes run here passed on a machine with no Docker. `src/backend/docs/decisions/0003-database-tests-run-on-sqlite.md` (Accepted) names the three replaced texts, the accepted gaps and Phase 33; record 0002 keeps its status and carries the note of 2026-12-30; `testing.md` has the section "Database tests" in place of "When persistence arrives"; `DecisionRecordTests` and `MarkdownLinkTests` passed |

### Observable Truths: plan must-haves

81 truths in the `must_haves` of the 15 plans. Each was checked against the code; a plan row lists what proved it.

| Plan | Truths | Status | Evidence |
| ---- | ------ | ------ | -------- |
| 01-01 Status route through every layer | 5/5 | ✓ VERIFIED | `ServiceStatusEndpointTests` 8/8 (`{"status":"Ready"}` through API, Application, DAL, EF Core, SQLite); `DatabaseStartupTests`; Baseline migration `20261230150136` with its designer and snapshot; `.editorconfig` section `[ResumeConstructor.Core.DAL/Migrations/*.cs]` with `generated_code = true` and nothing else; the integration project compiles against DAL types |
| 01-02 `shared/i18n` and the switcher | 7/7 | ✓ VERIFIED | 24 component tests passed; `resources.ts` types Spanish against the English shape; `i18next.d.ts` types the keys; `pnpm run typecheck` exits 0; the tests assert an unchanged `window.location.href` |
| 01-03 Import rule F-38, record 0003 | 3/3 | ✓ VERIFIED | Block `user-app/i18n-imports` (paths, sub-path patterns, dynamic import selector), `ignores: ["src/shared/i18n/**"]`; `tooling/proofs/i18n-rules.test.ts` passed; matrix row F-38; `check:matrix` passed; `docs/decisions/0003-interface-translations.md` linked |
| 01-04 Project docs, generated-code rule, EF Core inside DAL | 5/5 | ✓ VERIFIED | `SourceFileTests` 6/6, `PackageReferenceTests` 2/2, `ProjectDocumentationTests` 6/6, `AgentIndexTests` 3/3; `src/backend/AGENTS.md` lists the four new projects; no "to be created" text left; record 0004 exists |
| 01-05 Translation check F-37 | 3/3 | ✓ VERIFIED | See SC4; `tooling/check-translations.test.ts` passed; `check:static` names `check:translations` |
| 01-06 Database start failure, migration chain | 6/6 | ✓ VERIFIED | `HostProcessTests` 1/1, `DatabaseStartupTests` 8/8 (Production applies migrations, relative path against the content root, missing folder made), `MigrationChainTests` 2/2, `ServiceStatusEndpointTests` (NotReady body holds only `status`; a throwing reader gives a 500 with no path and no exception text); `.gitignore` skips `*.db`, `*.db-shm`, `*.db-wal` |
| 01-07 OpenAPI document in Development | 6/6 | ✓ VERIFIED | `ApiContractTests` 13/13 (200 in Development, 404 in Production, only kebab-case `/api/` paths, no servers, fixed title, no `Unknown`, `getServiceStatus` under `service-status`, `ProblemDetails` with `traceId`, no description text); `JsonContractTests` 10/10; `MapOpenApi` only inside `IsDevelopment()` |
| 01-08 CI: path filter, .NET in e2e, no containers | 4/4 | ✓ VERIFIED | `frontend.yml` path filter on both triggers holds the solution folder, `global.json` and `setup-dotnet`; `frontend-e2e.yml` uses `./.github/actions/setup-dotnet` before the tests; `WorkflowTests` 9/9; rule F-35 text and row agree |
| 01-09 Health check, raw SQL ban, record 0003 | 5/5 | ✓ VERIFIED | `HealthEndpointTests` 10/10; `DalRegistration` adds the check `database` tagged `critical`; `HealthResponseWriter` computes status and code from tags; `BannedSymbols.txt` bans the raw SQL calls and `EnsureCreated`, `RS0030` is `error`, warnings are errors; `RawSqlBanTests` 2/2; record 0003 |
| 01-10 Committed contract copy | 3/3 | ✓ VERIFIED | `tooling/write-contract.ts` fetches `/openapi/v1.json` and writes `contract/api.json` through Prettier (the script itself needs a running backend and was not run); `OpenApiDocument_CommittedCopy_EqualsTheServedDocument` and `..._HoldsOnlyProductPathsAndNoServer` passed; no build script writes the file |
| 01-11 Client from the published contract | 6/6 | ✓ VERIFIED | `orval.config.ts` reads `./contract/api.json` for the client and the mocks; no sample, greeting or fake-api file is tracked outside `proofs/`; scenarios `ready`, `not-ready`, `loading`, `failed`; `request-display-state.test.ts` passed ("no display state holds a message"); matrix rows F-11 and F-14; typecheck exits 0. The truth "the route / shows the page shell with nothing in the page box" was the state between plans 11 and 12; plan 12 put `StartScreen` there, as planned |
| 01-12 Start screen and page header | 12/12 | ✓ VERIFIED | `start-screen.test.tsx` and `app.test.tsx` passed (47 tests with the mapper tests): header in the first paint with the status still pending, 320 px wrap in both languages with no scroll, the four states and the four failed kinds in both languages, trace id, no text of the problem body, "Try again" disabled while asking, long message and long trace id wrap, button grows with its label. CSS modules use only existing tokens and the sizes of the UI contract; `global.css` and `shared/ui` are unchanged against `main`. How it looks: human item 5 |
| 01-13 Dev server and browser tests on the real backend | 3/6 | ✓ 3 VERIFIED, ⚠️ 3 PRESENT_BEHAVIOR_UNVERIFIED | Verified: the forward and `BACKEND_URL` (`vite.config.ts`); no mock code in the build (`check:dist` passed) and none started by the app's entry; `playwright.config.ts` starts the backend on 5081 with a new `Database__Path` per run and Vite on 5174, `reuseExistingServer: false`, readiness on `/api/service-status`. Not run: the three truths about what the browser tests show (ready from the real backend, switch and reload, first visit in Spanish). The specs exist and are substantive (`e2e/app.spec.ts`, `e2e/language.spec.ts`, guarded `fixtures.ts`) |
| 01-14 Literal-text rule F-36 | 5/5 | ✓ VERIFIED | Rule and 26 tooling tests passed; `ignores: ["src/**/*.test.tsx", "src/api/generated/**"]`; exemption row FX-33; rows F-21 and F-36; lint on `src` exits 0; `rules.md` states what the rule cannot see |
| 01-15 README start steps, repository-wide record | 4/5 | ✓ 4 VERIFIED, ⚠️ 1 PRESENT_BEHAVIOR_UNVERIFIED | Verified: README steps, "Local data" with the place of the file, the failed start and the abandoned migration lock; `docs/architecture/decisions/0003-one-address-and-the-api-contract.md` linked from `docs/architecture/README.md`; `verification.md` and the frontend docs describe the real backend; no doc outside the superseded records still says the old state. Not run: the start on the default ports |

**Score:** 81/86 truths verified (5 present, behavior-unverified): 4 of 5 roadmap success criteria and 77 of 81 plan truths.

### Prohibitions

19 `must_haves.prohibitions` across the plans: 16 test-tier, 3 judgment-tier.

| Plan | Prohibition | Tier | Disposition | Enforcement evidence |
| ---- | ----------- | ---- | ----------- | -------------------- |
| 01-01 | The database is never made with `EnsureCreated` | judgment | flagged: unverified-prohibition — human review recommended | Verdict of this run (non-authoritative): holds. No call in the solution; both members are banned symbols; `RawSqlBanTests` passed |
| 01-02 | The language is never read from or written to the address | test | verified | `instance.test.tsx` asserts the address; `e2e/language.spec.ts` asserts it too (not run) |
| 01-02 | No loader package and no detector package | judgment | flagged: unverified-prohibition — human review recommended | Verdict of this run (non-authoritative): holds. `package.json` has `i18next` and `react-i18next` only |
| 01-03 | No file outside `src/shared/i18n/` imports the translation library | test | verified | Lint block and its proof passed; lint on `src` exits 0 |
| 01-04 | No project but DAL references EF Core or names the provider | test | verified | `PackageReferenceTests` 2/2 |
| 01-05 | No text exists in one language only, and none is empty | test | verified | `check:translations` exits 0 on the app and 1 on the known-bad sample |
| 01-06 | The backend never sends the database path, an exception text or a migration name | test | verified | `ServiceStatusEndpointTests` 8/8 |
| 01-07 | The backend never sends a sentence for display | test | verified | `ApiContractTests` (no schema description, no operation text) |
| 01-07 | The OpenAPI document is never served outside Development | test | verified | `GetOpenApiDocument_Production_Returns404` |
| 01-08 | No CI job needs Docker, a container or a database server | test | verified | `Workflows_Everywhere_UseNoContainer` |
| 01-09 | No raw SQL through EF Core, no schema without the migration chain | test | verified | Banned symbols at error level; `RawSqlBanTests` 2/2 |
| 01-09 | No backend test needs Docker, a container or a database server | test | verified | 15 test classes ran and passed here with no Docker on the machine |
| 01-10 | Nobody types the API contract by hand | test | verified | The compare test passed |
| 01-11 | The api module never hands a screen a sentence | test | verified | `request-display-state.test.ts` passed |
| 01-11 | No file of the sample screen, the sample feature, the fake contract or their mocks remains | judgment | flagged: unverified-prohibition — human review recommended | Verdict of this run (non-authoritative): holds. No such tracked file outside `proofs/`; the app's source names none |
| 01-12 | The app never shows a sentence the backend sent | test | verified | `start-screen.test.tsx`: no text of the problem body on the page |
| 01-13 | The web app never calls the backend monitoring route | test | verified | `check:no-backend-calls` passed here |
| 01-13 | No page of the browser tests requests another origin, and no API call there is answered by a mock | test | enforcement wired, not run here | `e2e/fixtures.ts` aborts and fails on a foreign request; `app.spec.ts` asserts `fromServiceWorker()` is false. Runs with the e2e suite |
| 01-14 | No screen text of the product is written in a component | test | verified | Rule, its tests and the proof passed; lint on `src` exits 0 |

### Required Artifacts

`verify.artifacts` was run on every plan: 40 of 40 artifacts exist and are substantive (exit 0 for each plan).
Wiring was checked by hand for the ones that carry the goal.

| Artifact | Expected | Status | Details |
| -------- | ----------- | ------ | ------- |
| `ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs` and `Migrations/` | EF Core context and the committed chain | ✓ VERIFIED | Used by the migrator, the status reader and the design-time factory |
| `ResumeConstructor.Core.DAL/Persistence/DatabaseMigrator.cs`, `DalLog.cs` | Start step and its one error line | ✓ VERIFIED | Registered as a hosted service in `AddDal`; `Program.cs` calls `AddDal` |
| `ResumeConstructor.Core.API/ServiceStatus/ServiceStatusEndpoint.cs` | Handler of `GET /api/service-status` | ✓ VERIFIED | Mapped in `UseApi` |
| `ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs` | Shape of the published document | ✓ VERIFIED | `AddOpenApi` in `AddApi`, `MapOpenApi` in Development |
| `src/frontend/user-app/contract/api.json` | Committed copy of the contract | ✓ VERIFIED | Input of `orval.config.ts`; guarded by the compare test |
| `src/frontend/user-app/src/api/service-status-query.ts` | Query options of the status operation | ✓ VERIFIED | Exported by `src/api/index.ts`, used by `StartScreen` |
| `src/frontend/user-app/src/features/start/start-screen.tsx` | Start screen with the status line | ✓ VERIFIED | Route `/` in `router.tsx` |
| `src/frontend/user-app/src/app/page-header.tsx` | Banner with the product name and the select | ✓ VERIFIED | Rendered by `RootLayout` |
| `src/frontend/user-app/src/shared/i18n/` (module, `locales/en`, `locales/es`) | Translation module and the texts | ✓ VERIFIED | `initI18n` awaited in `main.tsx`; `I18nProvider` in `app.tsx`; 15 texts equal the copy of the UI contract in both languages |
| `tooling/eslint-rules/no-literal-text.ts`, `tooling/check-translations.ts` | The two checks of SC4 | ✓ VERIFIED | Wired into `eslint.config.ts` and `check:static` |
| `playwright.config.ts`, `e2e/*.spec.ts` | Browser tests on the real backend | ✓ EXISTS, WIRED; not run | See plan 13 |
| `src/backend/docs/decisions/0003-…`, `0004-…`; frontend `0002-…`, `0003-…`; `docs/architecture/decisions/0003-…` | The five decision records | ✓ VERIFIED | Each has `Status:`, Context, Decision, Consequences; all linked; `DecisionRecordTests`, `MarkdownLinkTests`, `AgentIndexTests` passed |
| `README.md` | Documented start | ✓ VERIFIED | See SC1 |

### Key Link Verification

`verify.key-links` was run on every plan: 38 of 39 links verified by the tool. The one it could not evaluate:

| From | To | Via | Status | Details |
| ---- | --- | --- | ------ | ------- |
| `README.md` | `src/frontend/user-app/vite.config.ts` | The steps name the address and the default forward target (`5080`) | WIRED (by hand) | The tool reported "pattern is not a usable string" for the numeric pattern. `README.md` names `http://localhost:5080` three times and `http://localhost:5173` twice; `vite.config.ts` has the default `http://localhost:5080` and port 5173 |
| `Program.cs` | `DalRegistration.cs` | `AddDal(configuration, contentRootPath)` | WIRED | Tool and code |
| `start-screen.tsx` | `src/api/index.ts` | `useQuery(serviceStatusQueryOptions())`, `toRequestDisplayState` | WIRED | Tool and code |
| `router.tsx` | `features/start/index.ts` | Route `/` renders `StartScreen` | WIRED | Tool and code |
| `main.tsx` | `shared/i18n/index.ts` | `await initI18n()` before the first render | WIRED | Tool and code |
| `vite.config.ts` | `launchSettings.json` | `/api/` forward to `http://localhost:5080` | WIRED | Tool and code |
| `playwright.config.ts` | `Program.cs` | `dotnet run` with `ASPNETCORE_URLS`, Development and `Database__Path` | WIRED | Tool and code |
| `ApiContractTests.cs` | `contract/api.json` | The compare test reads the copy through `RepositoryRoot` | WIRED | Test passed |

The other 31 links are WIRED by the tool's check.

### Data-Flow Trace (Level 4)

| Artifact | Data Variable | Source | Produces Real Data | Status |
| -------- | ------------- | ------ | ------------------ | ------ |
| `start-screen.tsx` | `query.data?.status` | `GET /api/service-status` → `ServiceStatusService` → `DatabaseStatusReader` (EF Core on the SQLite file) | Yes: `Ready` only when the file opens and no migration is pending; `NotReady` proved for a pending migration, a removed file and a file that is not a database | ✓ FLOWING |
| `start-screen.tsx` | status texts | `useTranslation("start")`, `useTranslation()` over the bundled JSON files | Yes | ✓ FLOWING |
| `language-switcher.tsx` | `language`, option names | `currentLanguage()` of the one instance; `resources[code].common.language.name` | Yes | ✓ FLOWING |
| `page-header.tsx` | product name | `t("productName")` | Yes | ✓ FLOWING |
| `/health` body | check `database` | `DatabaseHealthCheck` → the same reader | Yes | ✓ FLOWING |

### Behavioral Spot-Checks

All commands were run by this verification. Backend commands from `src/backend/resume-constructor-core` with
`dotnet test --project <project> -c Release --filter-class "*<Class>"`; frontend commands from
`src/frontend/user-app`.

| Behavior | Command | Result | Status |
| -------- | ------- | ------ | ------ |
| Status route through every layer | IntegrationTests, `ServiceStatusEndpointTests` | 8 passed | ✓ PASS |
| Start: file made, folder made, own file per host, failure line | IntegrationTests, `DatabaseStartupTests` | 8 passed | ✓ PASS |
| Real process exits non-zero and names the file | IntegrationTests, `HostProcessTests` | 1 passed | ✓ PASS |
| Published document and the committed copy | IntegrationTests, `ApiContractTests` | 13 passed | ✓ PASS |
| Migration chain down and up, no pending model change | IntegrationTests, `MigrationChainTests` | 2 passed | ✓ PASS |
| Health check and tags | IntegrationTests, `HealthEndpointTests` | 10 passed | ✓ PASS |
| Raw SQL ban names real members | IntegrationTests, `RawSqlBanTests` | 2 passed | ✓ PASS |
| JSON contract | IntegrationTests, `JsonContractTests` | 10 passed | ✓ PASS |
| Workflows: path filter, .NET before e2e, no container | ArchitectureTests, `WorkflowTests` | 9 passed | ✓ PASS |
| Decision records, links, index | ArchitectureTests, `DecisionRecordTests`, `MarkdownLinkTests`, `AgentIndexTests` | 2, 2, 3 passed | ✓ PASS |
| EF Core inside DAL; generated code only in `Migrations/`; project docs | ArchitectureTests, `PackageReferenceTests`, `SourceFileTests`, `ProjectDocumentationTests` | 2, 6, 6 passed | ✓ PASS |
| Translation check on the app | `corepack pnpm run check:translations` | exit 0 | ✓ PASS |
| Translation check fails on a bad sample | `node tooling/check-translations.ts proofs/translations/known-bad` | exit 1, 6 problems with file and key | ✓ PASS |
| Literal-text rule, i18n proofs, translation check tests | `vitest run --project tooling` on `no-literal-text.test.ts`, `proofs/i18n-rules.test.ts`, `check-translations.test.ts` | 3 files, 26 passed | ✓ PASS |
| i18n module | `vitest run --project component` on `instance.test.tsx`, `language-switcher.test.tsx`, `detect-language.test.ts` | 3 files, 24 passed | ✓ PASS |
| Start screen, app shell, display mapper | `vitest run --project component` on `start-screen.test.tsx`, `app.test.tsx`, `request-display-state.test.ts` | 3 files, 47 passed | ✓ PASS |
| Lint on the app's source | `corepack pnpm exec eslint --max-warnings 0 src` | exit 0 | ✓ PASS |
| Type check | `corepack pnpm run typecheck` | exit 0 | ✓ PASS |
| No mock code in the build | `corepack pnpm run build`, then `check:dist` | passed; no `msw` or mock name in `dist/` | ✓ PASS |
| No call to the monitoring route | `corepack pnpm run check:no-backend-calls` | passed | ✓ PASS |
| Rule matrix | `corepack pnpm run check:matrix` | passed | ✓ PASS |
| Default database path | `dotnet msbuild …CompositionRoot.csproj -getProperty:RunWorkingDirectory` | the project folder; the setting resolves to `<root>\.local\data\resume-constructor.db` | ✓ PASS |
| Browser tests on the real backend | `corepack pnpm run test:e2e` | not run: starts two servers, part of the full suite | ? SKIP |
| README start on the default ports | the two commands of the README | not run: long-running servers | ? SKIP |

### Probe Execution

No probe is declared: no plan or summary names a `probe-*.sh`, and the repository has no `scripts/` folder.

| Probe | Command | Result | Status |
| ----- | ------- | ------ | ------ |
| none | — | — | not applicable |

### Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
| ----------- | ---------- | ----------- | ------ | -------- |
| I18N-01 | 01-01 to 01-15 (every plan names it) | User can use the interface in English or in Spanish and switch between them | ✓ SATISFIED in code and component tests; the browser view is human item 2 | Both languages hold all 15 texts of the first screen; the select in the header switches at once; the choice is saved and read at the next start; first visit follows the browser's list; two checks keep later texts inside the translation files and complete in both languages |

No orphaned requirement: `REQUIREMENTS.md` maps only I18N-01 to Phase 1. Its checkbox and its traceability row
still read "Pending"; that is tracking, set when the phase is closed.

### Decision Coverage

`check.decision-coverage-verify` answered: skipped, "No trackable decisions in CONTEXT.md." (0 of 0). The gate
does not change the status. The decisions of `01-CONTEXT.md` were checked through the plan truths above; none was
found dropped.

### Test Quality Audit

| Test File | Linked Req | Active | Skipped | Circular | Assertion Level | Verdict |
| --------- | ---------- | ------ | ------- | -------- | --------------- | ------- |
| `ServiceStatusEndpointTests.cs` | SC2 | 8 | 0 | No | Value (exact JSON body) | Sound |
| `DatabaseStartupTests.cs`, `HostProcessTests.cs` | SC2, SC5 | 9 | 0 | No | Behavioral (start, exit code, one log entry with the path) | Sound |
| `ApiContractTests.cs` | contract | 13 | 0 | The compare test is a drift check of a generated copy by design; the shape tests assert fixed values | Value | Sound |
| `WorkflowTests.cs` | SC5 | 9 | 0 | No | Value (pinned list, no container key) | Sound |
| `instance.test.tsx`, `language-switcher.test.tsx`, `detect-language.test.ts` | I18N-01, SC3 | 24 | 0 | No | Behavioral | Sound |
| `start-screen.test.tsx`, `app.test.tsx` | SC2, SC3, UI contract | 36 | 0 | No | Behavioral and value (texts in both languages, sizes) | Sound |
| `no-literal-text.test.ts`, `i18n-rules.test.ts`, `check-translations.test.ts` | SC4 | 26 | 0 | No | Behavioral (known-bad fails, clean passes) | Sound |
| `e2e/app.spec.ts`, `e2e/language.spec.ts` | SC1 to SC3 | present | 0 | No | Behavioral | Not run here |

**Disabled tests on requirements:** 0 (the only `.skip`, `.only` and `.todo` texts are fixture strings of `tooling/suppressions.test.ts`; no `Skip =` in the backend tests)
**Circular patterns detected:** 0
**Insufficient assertions:** 0

### Anti-Patterns Found

186 files changed by the phase (planning files and lock files left out) were scanned for `TBD`, `FIXME`, `XXX`,
`TODO`, `HACK`, placeholder texts and "not yet implemented": no match. No stub was found in the files read.

| File | Line | Pattern | Severity | Impact |
| ---- | ---- | ------- | -------- | ------ |
| `src/frontend/user-app/src/api/index.ts` | 3 | The api barrel exports the mock worker's entry points, so the dev server serves the modules `mock-worker.ts` and `mock-scenarios.ts` to the page | ℹ️ Info | No effect on the goal: MSW and the generated mocks are loaded only by dynamic imports inside functions the app never calls, the production build drops them (checked), and the e2e test asserts that the answer is not from a service worker |
| `src/frontend/user-app/tooling/eslint-rules/no-literal-text.ts` | — | The rule sees literals in JSX only: a text passed through a constant, a prop or a conditional expression is not reported | ℹ️ Info | Matches the decision in `01-CONTEXT.md`; `docs/rules.md` states the limit and makes it a review item |
| `ResumeConstructor.Core.CompositionRoot/appsettings.json` | 16 | The default `Database:Path` is relative, and lands in the repository's `.local/data/` because `dotnet run` starts the host in the project folder | ℹ️ Info | Holds for the documented command (confirmed through `RunWorkingDirectory`). A host started another way from another folder would resolve the default elsewhere; `Database__Path` overrides it, and production is Phase 33 |
| `ResumeConstructor.Core.DAL/Persistence/DatabaseMigrator.cs` | 46 | The error line is written for `IOException`, `UnauthorizedAccessException` and `DbException` | ℹ️ Info | Read from the code, not run: a setting that is not a usable path at all (for example an empty value) would fail the start earlier, without the DAL line. The two proved cases, a path under a file and a path that is a folder, are logged |
| `01-UI-SPEC.md`, `01-VALIDATION.md` | — | "Approval: pending" and unticked sign-off boxes | ℹ️ Info | Planning records only |

Two untracked paths appeared in `.planning/` while this verification ran and were not made by it:
`01-UI-REVIEW.md` in the phase folder and `.planning/ui-reviews/`. They were left alone.

### Human Verification Required

The automated checks found no gap. The items below are what a person, or the end-of-phase run, still has to see.

### 1. Walk the documented start

**Test:** From the repository root, terminal 1: `dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot`. Terminal 2: `cd src/frontend/user-app`, `corepack pnpm install --frozen-lockfile`, `corepack pnpm dev`. Open `http://localhost:5173`.
**Expected:** The header with "Resume Constructor" and the select "Language"; the title "One library, many resumes"; the sentence; the status line "The service is ready." with a green dot. `.local/data/resume-constructor.db` exists and `git status` does not list it. Nothing needed Docker, a container or a database server.
**Why human:** Success criterion 1 is a walk with two running programs and a browser. This also settles the truth of plan 15 about the default ports.

### 2. Switch the language and reload

**Test:** On the open page choose "Español", then reload (F5), then choose "English".
**Expected:** Spanish at once with no reload ("Idioma", "Una biblioteca, muchos currículums", "El servicio está listo."), the address stays `http://localhost:5173/`, `lang="es"` on the `html` element. Still Spanish after the reload, with no English flash. "English" brings English back.
**Why human:** Success criterion 3 in a real browser.

### 3. See the real backend behind the status line

**Test:** Stop the backend with Ctrl+C and reload the page. Start the backend again and press "Try again".
**Expected:** Stopped: an alert with a red dot, "The server failed to answer. Try again." and the button; no server text, path or stack. After the restart: "The service is ready." and no button.
**Why human:** Shows in the browser that the screen is answered by the backend and not by a mock.

### 4. Browser tests in the end-of-phase run

**Test:** In `src/frontend/user-app`: `corepack pnpm run test:e2e`.
**Expected:** `app.spec.ts`, `language.spec.ts` and `foreign-origin-guard.spec.ts` pass on chromium, firefox and webkit.
**Why human:** The run starts a backend and a dev server and belongs to the full suite. It carries three truths of plan 13.

### 5. The look of the screen

**Test:** Compare the page with `01-UI-SPEC.md` at a wide window and at 320 px, in both languages; hover the select; Tab to it.
**Expected:** White header bar with a thin line below; product name left, select right; at 320 px the select drops under the name and there is no horizontal scroll bar; the title is the largest and darkest element; nothing is blue on a healthy page except the select's border on hover and the focus ring.
**Why human:** Visual appearance.

### 6. The Spanish texts

**Test:** Read `src/frontend/user-app/src/shared/i18n/locales/es/common.json` and `es/start.json`.
**Expected:** Natural neutral Spanish with the informal "tú". The texts equal the copy of the UI contract; they are drafts by decision (`QUESTIONS.md`, entries 8 and 9).
**Why human:** Wording is the owner's call.

### 7. Flagged prohibitions

**Test:** unverified-prohibition — human review recommended: the three judgment-tier prohibitions of plans 01-01, 01-02 and 01-11 (no `EnsureCreated`; no loader or detector package; no file of the sample feature or the fake contract left).
**Expected:** This run's verdict, which is not authoritative: all three hold, with the evidence in the Prohibitions table.
**Why human:** A judgment-tier prohibition is never passed silently by an autonomous verification.

### Gaps Summary

No gap. No truth failed, no artifact is missing or a stub, no key link is broken, and no debt marker was found.

The phase is not `passed` because five truths rest on runs this verification was not allowed to make: the start of
the two programs on their default ports (success criterion 1 and one truth of plan 15) and the Playwright suite
(three truths of plan 13). The code behind each of them is present, wired and proved in its parts by tests that
ran here. PostgreSQL and docker-compose are Phase 33 by the roadmap and are not a gap of this phase.

---

_Verified: 2026-12-30T19:30:00Z_
_Verifier: Claude (gsd-verifier)_
