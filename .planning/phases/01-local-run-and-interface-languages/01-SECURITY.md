---
phase: "01"
slug: "local-run-and-interface-languages"
status: verified
threats_total: 36
threats_closed: 36
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: "2026-12-30"
---

# Phase 01 — Security

> Per-phase security contract: threat register, accepted risks, and audit trail.

The register holds 35 numbered threats (T-01-01 to T-01-35) and T-01-SC, the supply chain threat that each of the
15 plans states for itself. T-01-SC counts as one threat; its 15 rows are listed in their own table and each was
verified. Evidence was read in the code at ASVS level 1: the control and its proof exist at the cited place. No
test suite was run by the audit.

Path prefixes: `BE/` is `src/backend/resume-constructor-core/`, `IT/` is
`BE/ResumeConstructor.Core.IntegrationTests/`, `AT/` is `BE/ResumeConstructor.Core.ArchitectureTests/`, `FE/` is
`src/frontend/user-app/`, `PH/` is `.planning/phases/01-local-run-and-interface-languages/`.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| HTTP client → API | Any caller may ask `GET /api/service-status` and `/health` | A readiness code; statuses and durations |
| HTTP client → OpenAPI address | The document describes the API surface | The published contract, Development only |
| Configuration and environment → DAL → file system | `Database:Path` decides where the host writes | A file path |
| Host → logs and HTTP clients | A failure tells the operator the path and a client nothing | Paths and exception text (log only) |
| Developer code → database | Raw SQL would bypass EF Core's parameter handling | SQL text |
| Source tree → build | A file marked as generated code is not checked by the code rules | Source files |
| Project files → layers | A package reference decides which layer reaches the database | Package references |
| Package feeds → build | NuGet packages, a .NET tool and npm packages enter the build | Third-party code |
| Pull request → CI | Workflow files decide what CI runs and with which rights | Workflow definitions |
| Local backend → repository | A document fetched over HTTP becomes a committed file | The contract copy |
| Backend response → api module → page | Bodies, also error bodies, decide what a screen may show | Status values, problem details, trace id |
| Browser storage and settings → app | The saved language and `navigator.languages` are user-controlled | A language code |
| Translation files and source code → screen | Hand-written texts decide what users read | Interface texts |
| Browser → dev server → backend | The dev server forwards requests of the page | Requests under `/api/` |
| Test run and docs → local machine | Tests and the README start programs and write a database file | Processes, ports, a temp file |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation (evidence) | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-01-01 | Information disclosure | `ServiceStatusEndpoint` | medium | mitigate | `BE/ResumeConstructor.Core.API/ServiceStatus/ServiceStatusEndpoint.cs:31-47` returns the DTO built from one contract enum; the DTO has one member, `BE/ResumeConstructor.Core.API.Abstractions/ServiceStatus/ServiceStatusResponseDto.cs:7-18`; tests `IT/ServiceStatus/ServiceStatusEndpointTests.cs:36-44`, `:114-129` | closed |
| T-01-02 | Tampering | `DatabaseProvider` connection string | medium | mitigate | `BE/ResumeConstructor.Core.DAL/Persistence/DatabaseProvider.cs:20-21` builds it with `SqliteConnectionStringBuilder` from `file.FullPath` (`DatabaseFile.cs:25-28`); the only `UseSqlite` call of the solution; the design-time factory goes through it (`DesignTimeContextFactory.cs:16`) | closed |
| T-01-03 | Tampering | the `.editorconfig` section for the migration files | medium | mitigate | `BE/.editorconfig:178-179`, the only `generated_code` in any tracked `.editorconfig`; `AT/Sources/SourceFileTests.cs:39-46` accepts exactly that one setting; record `src/backend/docs/decisions/0004-scaffolded-migrations-are-generated-code.md` | closed |
| T-01-04 | Denial of service | `DatabaseMigrator` at host start | low | accept | Accepted in `PH/01-01-PLAN.md` and logged below as R-01-01. The fail-closed start is in the code: `BE/ResumeConstructor.Core.DAL/Persistence/DatabaseMigrator.cs:45-49`; `IT/Persistence/DatabaseStartupTests.cs:33-53`, `:61-76`; `IT/Persistence/HostProcessTests.cs:27-45` | closed (accepted risk) |
| T-01-05 | Tampering | texts and values rendered by React | medium | mitigate | `FE/src/shared/i18n/instance.ts:46` (`escapeValue: false`); no `dangerouslySetInnerHTML`, `innerHTML`, `Trans` or other markup sink under `FE/src` and `FE/e2e`; texts are JSX children, `FE/src/features/start/start-screen.tsx:115`, `:119`, `:151-152`; test `FE/src/shared/i18n/instance.test.tsx:134` | closed |
| T-01-06 | Tampering | the saved language value | low | mitigate | `FE/src/shared/i18n/detect-language.ts:4-5`, `:20-23`; `instance.ts:43` (`supportedLngs`); `language-switcher.tsx:22-25`; tests `detect-language.test.ts:12`, `instance.test.tsx:77` | closed |
| T-01-07 | Denial of service | storage that throws | low | mitigate | `FE/src/shared/i18n/instance.ts:17-31` (`withStorage`, a `try`/`catch`); tests `instance.test.tsx:84`, `:106`, `language-switcher.test.tsx:107` | closed |
| T-01-08 | Information disclosure | failure of the database at start or at a request | high | mitigate | `BE/ResumeConstructor.Core.DAL/Persistence/DalLog.cs:10`, `:19-23` (event 2000, error level), called only by `DatabaseMigrator.cs:47`; the request path returns a bool (`DatabaseStatusReader.cs:25-44`); errors become ProblemDetails (`BE/ResumeConstructor.Core.API/ApiRegistration.cs:56-60`); test `IT/ServiceStatus/ServiceStatusEndpointTests.cs:138-161`: no path, message, file name or exception name in the 500 body, in Development and Production | closed |
| T-01-09 | Repudiation | a start that fails silently | medium | mitigate | `DatabaseMigrator.cs:45-49` (one log call, then rethrow); `IT/Persistence/DatabaseStartupTests.cs:33-53`, `:61-76`; real process `IT/Persistence/HostProcessTests.cs:27-45` (exit code not zero, exactly one DAL line) | closed |
| T-01-10 | Information disclosure | SQLite files committed to the repository | medium | mitigate | `.gitignore:3` (`/.local/`), `:22-24` (`*.db`, `*.db-shm`, `*.db-wal`); `git check-ignore -q` on `src/backend/probe.db`, `probe.db-wal`, `probe.db-shm` returned 0 and 1 for the control `probe.cs`; no database file is tracked | closed |
| T-01-11 | Information disclosure | `/openapi/v1.json` outside Development | medium | mitigate | `BE/ResumeConstructor.Core.API/ApiRegistration.cs:67-70`, the only `MapOpenApi` call, inside `IsDevelopment()`; test `IT/OpenApi/ApiContractTests.cs:42-52` | closed |
| T-01-12 | Information disclosure | code comments and machine facts in the document | medium | mitigate | `BE/ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs:48` (no servers), `:72` (no description); the XML comment generator is removed from every project, `BE/Directory.Build.targets:13-17`; tests `IT/OpenApi/ApiContractTests.cs:77-83`, `:164-174`, `:183-195`, `:203-220` | closed |
| T-01-13 | Tampering | lenient number parsing | low | mitigate | `BE/ResumeConstructor.Core.API/Json/JsonContract.cs:26` (`JsonNumberHandling.Strict`); tests `IT/Json/JsonContractTests.cs:102-107`, `:111-119` | closed |
| T-01-14 | Tampering | a translation file with a missing key, an empty text or a changed placeholder | low | mitigate | `FE/tooling/check-translations.ts:86-94`, `:101-110`, `:129-132`; part of `check:static`, `FE/package.json:31`, `:33`; tests `FE/tooling/check-translations.test.ts:42`, `:54`, `:65`, `:75`, `:104`, `:140` | closed |
| T-01-15 | Information disclosure | the body of `/health` | medium | mitigate | `BE/ResumeConstructor.Core.DAL/Persistence/DatabaseHealthCheck.cs:29`; `BE/ResumeConstructor.Core.API/Health/HealthResponseWriter.cs:35-39`, `:72-81` (statuses and durations only); test `IT/Health/HealthEndpointTests.cs:151-187` | closed |
| T-01-16 | Tampering | SQL injection through raw SQL | high | mitigate | `BE/build/BannedSymbols.txt:40-56`, seventeen EF Core entries; `BE/.editorconfig:129` (`RS0030` is an error); the list and the analyzer reach every project, `BE/Directory.Build.targets:24-26`, `BE/Directory.Packages.props:41`; `IT/Persistence/RawSqlBanTests.cs:25-32`, `:42-64`; product code holds no raw SQL call, no pragma outside the scaffolded files and no `NoWarn`. The compiler probe was a one-time scratch proof, recorded in `PH/01-09-SUMMARY.md` | closed |
| T-01-17 | Denial of service | a wrong tag that hides a failing dependency | medium | mitigate | `BE/ResumeConstructor.Core.API/Health/HealthResponseWriter.cs:56-70` (no tag or both tags count as critical); `BE/ResumeConstructor.Core.DAL/DalRegistration.cs:37-39`; tests `IT/Health/HealthEndpointTests.cs:122-128`, `:136-142`, `:195-209` | closed |
| T-01-18 | Tampering | the committed contract copy | medium | mitigate | `IT/OpenApi/ApiContractTests.cs:229-236` compares `FE/contract/api.json` with the served document as JSON values; `:244-255` checks the copy itself | closed |
| T-01-19 | Spoofing | the address the contract command fetches from | low | mitigate | `FE/tooling/write-contract.ts:12` (default `http://localhost:5080`), `:131`, `:32-38` (http and https only), `:52-59` (status 200 only), `:72-80`, `:103-106` (an OpenAPI 3.1 JSON document only) | closed |
| T-01-20 | Elevation of privilege | a new workflow step | medium | mitigate | `.github/workflows/frontend-e2e.yml:25-26` uses the local action `./.github/actions/setup-dotnet`; read-only permissions, pinned runner and timeout at `:11-12`, `:17-20`; third-party actions are commit-pinned, `.github/actions/setup-dotnet/action.yml:8`; tests `AT/Workflows/WorkflowTests.cs:27-58`, `:85-98`, `:171-184` | closed |
| T-01-21 | Tampering | a backend change that breaks the browser tests unseen | medium | mitigate | `.github/workflows/frontend.yml:14-16`, `:25-27`; pinned by `AT/Workflows/WorkflowTests.cs:153-164`, `:254-265` | closed |
| T-01-22 | Information disclosure | server text handed to a screen | medium | mitigate | `FE/src/api/request-display-state.ts:9-14` (a kind and a trace id, no text), `:32-33`, `:48-60`; tests `FE/src/api/request-display-state.test.ts:45`, `:77`, `:84` | closed |
| T-01-23 | Tampering | a response body that breaks the contract | medium | mitigate | `FE/src/api/http-client.ts:53-69`, `:112` validate every 2xx body; `FE/src/api/generated/endpoints/service-status/service-status.ts:50-55`; tests `FE/src/api/http-client.test.ts:160`, `service-status-query.test.ts:45`, `request-display-state.test.ts:73` | closed |
| T-01-24 | Tampering | hand edits of the generated client | low | mitigate | `FE/tooling/check-generated.ts:35-61`; part of `check:static`, `FE/package.json:19`, `:33`; proofs `FE/tooling/proofs/pipeline-checks.test.ts:99-143` | closed |
| T-01-25 | Tampering | the `/api/` forward of the dev server | low | mitigate | `FE/vite.config.ts:18-20` forwards only `/api/`; default target `http://localhost:5080` (`:5`), another one only through `BACKEND_URL`; the forward is under `server`, so the build holds none of it | closed |
| T-01-26 | Information disclosure | requests of the page to a foreign origin | medium | mitigate | `FE/e2e/fixtures.ts:26-45` records and aborts every foreign request and fails the test; every spec imports `test` from it; guard proof `FE/e2e/foreign-origin-guard.spec.ts:34-52` | closed |
| T-01-27 | Tampering | mock code in what users load | medium | mitigate | `FE/src/app/main.tsx:1-5` imports no mock code; `FE/vite.config.ts:9` (`publicDir: false`), `FE/vitest.config.ts:25`; `FE/tooling/check-dist.ts:10`, `:18-36`, part of `check:static`; proofs `FE/tooling/proofs/pipeline-checks.test.ts:162-192` | closed |
| T-01-28 | Tampering | a disable comment or a wider ignore that switches the text rule off | low | mitigate | `FE/eslint.config.ts:358-368` (`local/no-literal-text` at error); `FE/tooling/suppressions.ts:18`, `:81-83`, run by `check:suppressions`; known-bad proof `FE/tooling/proofs/i18n-rules.test.ts:33-56`; exemption FX-33, `FE/docs/rule-matrix.md:126`, compared with the config text by `FE/tooling/rule-matrix.ts:400-421` | closed |
| T-01-29 | Tampering | start steps that drift away from what the code does | low | mitigate | The steps of `README.md:38-58`, `:68-72` equal the code defaults: `BE/ResumeConstructor.Core.CompositionRoot/Properties/launchSettings.json:7` (port 5080), `FE/vite.config.ts:5`, `:16-19`, `BE/ResumeConstructor.Core.CompositionRoot/appsettings.json:16`; every browser test run starts both programs, `FE/playwright.config.ts:22-44`; the one-time walk is recorded in `PH/01-15-SUMMARY.md` | closed |
| T-01-30 | Information disclosure | server text shown on the page | medium | mitigate | `FE/src/features/start/start-screen.tsx:65-78` picks every sentence by key, `:146` reads the error only through the mapper; tests `FE/src/features/start/start-screen.test.tsx:251-252`, `:270` | closed |
| T-01-31 | Tampering | a lint override or a wider `ignores` that hides a direct import of the translation library | low | mitigate | `FE/eslint.config.ts:317-336`: `ignores` names only `src/shared/i18n/**`; `no-restricted-imports` and `no-restricted-syntax` at error; proof `FE/tooling/proofs/i18n-rules.test.ts:11-31` | closed |
| T-01-32 | Tampering | hand-written code placed in the migrations folder | medium | mitigate | `AT/Sources/SourceFileTests.cs:68-74` with the name patterns at `:219-223`; the other tests still fail on generated signs elsewhere, `:25-31`, `:54-60`; record 0004 states the limits | closed |
| T-01-33 | Elevation of privilege | EF Core or the provider used outside DAL | medium | mitigate | `AT/Projects/PackageReferenceTests.cs:27-37`, `:45-52`; only `BE/ResumeConstructor.Core.DAL/ResumeConstructor.Core.DAL.csproj:4-5` references EF Core | closed |
| T-01-34 | Tampering | the trace id shown as the server sent it | low | mitigate | `FE/src/features/start/start-screen.tsx:118-120`, a JSX text child through the one placeholder of `FE/src/shared/i18n/locales/en/common.json:13`; tests `FE/src/features/start/start-screen.test.tsx:472`, `:489` | closed |
| T-01-35 | Denial of service | programs left running, or a developer's own program stopped by the check | low | mitigate | The walk starts nothing when port 5080 or 5173 answers, keeps its process ids and stops only those (`PH/01-15-SUMMARY.md`); no listener on 5080, 5173, 5081 or 5174 at audit time; the browser tests use ports of their own and never reuse a running program, `FE/playwright.config.ts:32`, `:42` | closed |
| T-01-SC | Tampering | package installs (15 plan rows, see below) | high | mitigate | Every row verified in the table below | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

### T-01-SC by plan

| Plan | Declared mitigation | Evidence | Status |
|------|---------------------|----------|--------|
| 01 | Exact pins `[10.0.16]`, `rollForward` off for `dotnet-ef`, committed lock files, locked restore in CI | `BE/Directory.Packages.props:15-16`; `BE/.config/dotnet-tools.json:12-18`; 11 tracked `packages.lock.json` and `BE/Directory.Build.props:15`; `.github/actions/setup-dotnet/action.yml:16` (`--locked-mode`) | closed |
| 02 | Exact pins older than 30 days, frozen lockfile, minimum release age, build scripts off | `FE/package.json:40`, `:44` (`i18next` 27.2.10, `react-i18next` 18.0.3); `FE/pnpm-lock.yaml` with integrity hashes; `.github/actions/setup-frontend/action.yml:22` (`--frozen-lockfile`); `FE/pnpm-workspace.yaml:6-11`; `FE/tooling/toolchain.ts:128-133`; `.planning/QUESTIONS.md` row 11 | closed |
| 07 | Exact pin `[10.0.16]`, committed lock files, locked restore in CI | `BE/Directory.Packages.props:21`; `BE/ResumeConstructor.Core.API/packages.lock.json:11-14`; `.github/actions/setup-dotnet/action.yml:16` | closed |
| 03, 05, 10, 11, 12, 13, 14 | No package added (frontend) | `git log main..HEAD` for `FE/pnpm-lock.yaml` shows one commit, `95e77de` (plan 02); plans 05 and 10 add scripts only | closed |
| 04, 06, 08, 09, 15 | No package added | Backend lock files and `BE/Directory.Packages.props` changed only in `367148d` (plan 01) and `55721c0` (plan 07) | closed |

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| R-01-01 | T-01-04 | A host that cannot make or migrate its database file does not start. That is the wanted behaviour: it fails closed, with one error line that names the path and an exit code that is not zero (see T-01-09). Low severity: local availability only | The threat register of plan 01-01 (autonomous run); the owner has not signed it off | 2026-12-30 |

*Accepted risks do not resurface in future audit runs.*

---

## Unregistered Flags

None. No summary of the phase has a "Threat Flags" section.

## Notes from the audit

These are observations, not open threats. None blocks.

- **Mock exports in the api module (T-01-27).** `FE/src/api/index.ts:3-4` exports the mock worker functions from
  the same index that production screens import. The bundle is clean because MSW is loaded by dynamic import only
  and the build drops the unused exports; `check:dist` is the one guard of that.
- **The e2e guard is opt-in (T-01-26).** No tool fails a spec that imports `test` from `@playwright/test` instead
  of `e2e/fixtures.ts`. All three specs comply today; a new spec is a review item.
- **Raw SQL outside the seventeen members (T-01-16).** SQL text given to the model builder or to the connection
  of the context is not banned; `src/backend/docs/code-architecture.md` names it as a review item.
- **The default database path outside a checkout.** `Database:Path` defaults to four folders above the content
  root (`appsettings.json:16`). That is the repository root for a local run; a published host would write above
  its own folder. No threat covers it; settle it before the first deployment phase.
- **Open owner items.** Row 11 of `.planning/QUESTIONS.md` (the pins of the two translation packages) and the
  owner's walk of the README in a browser (plan 15).
- **Proofs not run by the audit.** The audit ran no test suite; the full run at the end of the phase confirms them.

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2026-12-30 | 36 | 36 | 0 | gsd-security-auditor (ASVS level 1, block on high) |

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-12-30
