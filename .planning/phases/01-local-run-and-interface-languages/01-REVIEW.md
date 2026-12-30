---
phase: 01-local-run-and-interface-languages
reviewed: 2026-12-30T19:28:13Z
depth: standard
files_reviewed: 138
files_reviewed_list:
  - .github/workflows/frontend-e2e.yml
  - .github/workflows/frontend.yml
  - README.md
  - docs/architecture/README.md
  - docs/workflow/verification.md
  - src/backend/AGENTS.md
  - src/backend/docs/code-architecture.md
  - src/backend/docs/code-style.md
  - src/backend/docs/testing.md
  - src/backend/resume-constructor-core/.config/dotnet-tools.json
  - src/backend/resume-constructor-core/.editorconfig
  - src/backend/resume-constructor-core/Directory.Build.targets
  - src/backend/resume-constructor-core/Directory.Packages.props
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Health/HealthResponseDto.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ServiceStatus/ServiceReadiness.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ServiceStatus/ServiceStatusResponseDto.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ApiRegistration.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Health/HealthResponseWriter.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Json/JsonContract.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ResumeConstructor.Core.API.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/ServiceStatus/ServiceStatusEndpoint.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/ResumeConstructor.Core.Application.Abstractions.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/ServiceStatus/IServiceStatusService.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/ServiceStatus/ServiceState.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ApplicationRegistration.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ResumeConstructor.Core.Application.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/ServiceStatus/ServiceStatusService.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Projects/PackageReferenceTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Sources/SourceFileTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Workflows/WorkflowTests.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Program.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
  - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Persistence/IDatabaseStatusReader.cs
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/ResumeConstructor.Core.DAL.Abstractions.csproj
  - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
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
  - src/backend/resume-constructor-core/ResumeConstructor.Core.slnx
  - src/backend/resume-constructor-core/build/BannedSymbols.txt
  - src/backend/resume-constructor-core/build/README.md
  - src/frontend/AGENTS.md
  - src/frontend/user-app/contract/api.json
  - src/frontend/user-app/docs/README.md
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
  - src/frontend/user-app/proofs/coverage-drop/vitest.config.ts
  - src/frontend/user-app/proofs/i18n-import/clean/src/shared/i18n/translate.ts
  - src/frontend/user-app/proofs/i18n-import/known-bad/src/features/sample/translated-title.ts
  - src/frontend/user-app/proofs/literal-text/clean/src/features/sample/translated-title.tsx
  - src/frontend/user-app/proofs/literal-text/clean/src/shared/i18n/index.ts
  - src/frontend/user-app/proofs/literal-text/known-bad/src/features/sample/literal-title.tsx
  - src/frontend/user-app/proofs/translations/known-bad/src/shared/i18n/locales/en/common.json
  - src/frontend/user-app/proofs/translations/known-bad/src/shared/i18n/locales/es/common.json
  - src/frontend/user-app/src/api/generated-mocks.test.ts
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
findings:
  critical: 0
  warning: 5
  info: 10
  total: 15
  necessity: 1
status: issues_found
---

# Phase 01: Code Review Report

**Reviewed:** 2026-12-30T19:28:13Z
**Depth:** standard
**Files Reviewed:** 138
**Status:** issues_found

## Summary

The review covers the source changes of Phase 01 on `feature/01-local-run` against `main`: the backend production
code (API, Application, DAL, CompositionRoot and their abstractions), the backend integration and architecture tests,
the build files, the two frontend workflows, and the web app (source, component tests, e2e tests, tooling, proofs,
configs and docs). Lock files, `src/api/generated/**`, the scaffolded migration files and `.planning/` were left out
as instructed. The scope was read at standard depth. No test suite and no build was run; every statement below comes
from reading the code and from narrow read-only commands. Both reference rubrics (`necessity-review.md` and
`cicd-review-patterns.md`) were read. No structural findings and no external reviewer evidence were provided.

No critical issue was found. The following security points were checked and hold:

- The OpenAPI document is mapped only in Development (`ApiRegistration.cs:67-70`), and a test asserts `404` in
  Production.
- The connection string is built with `SqliteConnectionStringBuilder`, never by joining text.
- No file path and no exception text reaches an HTTP answer: the service status answer is one code, the health body
  holds only statuses and durations, and the tests cover Development and Production.
- The process test starts the host on port 0, bounds the wait and kills the whole process tree on a timeout.
- Playwright starts its own servers with `reuseExistingServer: false` on strict ports.
- The workflows keep pinned actions, job timeouts, read-only permissions and no container.

On weakened checks: the diff adds no suppression, no `eslint-disable`, no skipped or focused test, no `NoWarn`, and
the coverage thresholds of both sides are unchanged. Two changes do narrow what a check proves, and both are reported:
the coverage proof was re-scoped after it stopped failing (WR-01), and the lint rule for screen text has a test that
asserts a known hole passes (WR-02). The `generated_code = true` section for the migrations folder and the re-scoped
generated-code architecture test are recorded by decision record 0004 and guarded by a name check, so they are not
reported.

The main concerns are the coverage proof, which now states something the real gate does not do, the lint rule that
misses the most common form of conditional screen text, and three robustness gaps around the database path and the
e2e temp file.

## Narrative Findings (AI reviewer)

## Warnings

### WR-01: The coverage proof was re-scoped so that it fails again, and its title, matrix row and comment now state what the real gate does not do

**File:** `src/frontend/user-app/proofs/coverage-drop/vitest.config.ts:14-25`
**Issue:** Commit 8310e38 replaced the measured set of the proof. Before, the proof ran the app's own coverage set
(`src/**/*.{ts,tsx}`) plus `proofs/coverage-drop/never-imported.ts`, so it proved that one untested source file
fails the real gate. After the start screen landed the app had enough covered lines that the 69-line file no longer
pulled the total below 90%, so the proof's run passed. The fix swaps the include list for
`["src/shared/ui/**/*.{ts,tsx}", "proofs/coverage-drop/never-imported.ts"]`, about 83 measured lines next to 69
uncovered ones. The proof now shows only that the threshold mechanism fails a run for a set built to be below 90%.
Three texts still claim the old behaviour:

- the proof title in `tooling/proofs/coverage-gate.test.ts:20`, "a source file no test imports drops the component
  coverage below the lines threshold and fails the run";
- row F-15 in `docs/rule-matrix.md:59`, which cites that title as the proof of the rule whose include is
  `src/**/*.{ts,tsx}`;
- the comment in `proofs/coverage-drop/never-imported.ts:6-8`, "the component coverage falls below the 90% line
  threshold".

For the real app all three are false today: an untested file of this size passes the gate. The comment at
`vitest.config.ts:14-15` also says the result "does not depend on how much code the app holds", but the set still
depends on the size of `src/shared/ui`: once that folder holds about 620 covered lines, the 69 uncovered lines are
under 10% and the proof passes again in the same way. The repository rule is "Never weaken a check to make it pass";
the gate's thresholds are untouched, but the proof of the gate was narrowed until it went red, and the docs were not
changed to match.
**Fix:** Make the proof own its whole measured set, so no app folder can change the result, and correct the three
texts. For example, add a small tested file to the proof folder and measure only the two proof files:

```ts
// proofs/coverage-drop/vitest.config.ts
coverage: {
  ...merged.test?.coverage,
  include: ["proofs/coverage-drop/covered.ts", "proofs/coverage-drop/never-imported.ts"],
},
```

Rename the proof to what it shows ("a measured set below the lines threshold fails the run"), update row F-15 and
the comment in `never-imported.ts`, and state in `rules.md` that the threshold is global, so one untested file fails
the run only when it pulls the total below 90%. If the rule is meant to be "every new file is tested", add
`perFile: true` (or a per-file floor) to the real thresholds instead and prove that.

### WR-02: The lint rule for screen text does not report a literal inside a conditional or logical expression, and its test asserts that this passes

**File:** `src/frontend/user-app/tooling/eslint-rules/no-literal-text.ts:33-41`
**Issue:** `isLiteralText` accepts only a `Literal` or a `TemplateLiteral` node, and the two visitors at lines 88-99
call it on the expression itself. So `<h1>{isMine ? "My resumes" : "Resumes"}</h1>`,
`<p>{count > 0 && "Saved"}</p>`, `<p>{error ?? "Something failed"}</p>` and
`<input placeholder={isNew ? "Name" : "New name"} />` all pass. The test at
`tooling/eslint-rules/no-literal-text.test.ts:163-170` pins the first of these as valid code. The success criterion
this rule serves is "a check fails when a screen text is outside the translation files", and a ternary or `&&` in a
JSX child is the most common way a second text enters a component. The limit is documented (`rules.md`, row F-36 and
the rule's own comment at lines 65-67 pass it to review), but the hole is cheap to close, and a test that asserts a
violation passes makes it permanent.
**Fix:** Descend into the branches of an expression before deciding:

```ts
const holdsLiteralText = (node: TSESTree.Node): boolean => {
  switch (node.type) {
    case AST_NODE_TYPES.ConditionalExpression:
      return holdsLiteralText(node.consequent) || holdsLiteralText(node.alternate);
    case AST_NODE_TYPES.LogicalExpression:
      return holdsLiteralText(node.left) || holdsLiteralText(node.right);
    default:
      return isLiteralText(node);
  }
};
```

Use it in both visitors, move the ternary case of the test from the valid list to the invalid list, add `&&`, `??`
and an attribute ternary as invalid cases, and add one of them to the known-bad proof sample. Keep the documented
limit for constants, props and function results.

### WR-03: Every e2e run leaves its SQLite file in the temp folder

**File:** `src/frontend/user-app/playwright.config.ts:13`
**Issue:** `databasePath = join(tmpdir(), "resume-constructor-e2e-<uuid>.db")` is made for each run and passed to the
backend as `Database__Path`, and nothing removes it: the config has no `globalTeardown`, and the backend does not
delete its file. Each local `pnpm run test:e2e` or `pnpm check:full` leaves one database file, plus its `-wal` and
`-shm` files when the backend is stopped hard, which is how Playwright stops a web server on Windows. The files
gather without limit on a developer machine. The backend tests clean up after themselves (`ResumeApiFactory`
deletes its temp folder in `Dispose`), so this is the one place that leaks.
**Fix:** Put the file in a folder made for the run and remove the folder in a global teardown:

```ts
// playwright.config.ts
const databaseFolder = mkdtempSync(join(tmpdir(), "resume-constructor-e2e-"));
process.env["E2E_DATABASE_FOLDER"] = databaseFolder;
const databasePath = join(databaseFolder, "resume-constructor.db");
// defineConfig({ globalTeardown: "./e2e/global-teardown.ts", ... })

// e2e/global-teardown.ts
export default (): void => {
  const folder = process.env["E2E_DATABASE_FOLDER"];
  if (folder !== undefined) {
    rmSync(folder, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
  }
};
```

The retries cover the short time in which the stopped backend still holds the file on Windows.

### WR-04: An empty `Database:Path` passes the check and makes the content root the database file

**File:** `src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs:29-31`
**Issue:** Only `null` is rejected. An empty or whitespace value, such as the environment variable `Database__Path=`
set with no value, or `"Path": ""` in a settings file, passes the `??` and reaches `DatabaseFile.Resolve`, where
`Path.GetFullPath(path: "", basePath: contentRootPath)` returns the content root itself (`DatabaseFile.cs:27`). The
host then tries to open the content root folder as a SQLite file. The start still fails, but the one error line
(event id 2000) names the content root folder as "the database file", which sends the reader to the wrong cause; the
real cause is the missing setting, for which the code already has a clear message. No test covers the empty value:
`DatabaseStartupTests.cs:187` covers only the absent key.
**Fix:**

```csharp
string? configuredPath = configuration[key: DatabasePathKey];
if (string.IsNullOrWhiteSpace(value: configuredPath))
{
    throw new InvalidOperationException(message: $"The setting {DatabasePathKey} is missing.");
}
```

Add an integration test beside the absent-key test with the value `""` and one with `"  "`.

### WR-05: The development path of the database is the default of every environment and points four levels above the content root

**File:** `src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json:15-17`
**Issue:** `"Path": "../../../../.local/data/resume-constructor.db"` sits in the base settings file, which every
environment reads, and it is resolved against the content root. From the project folder this is the repository's
`.local/data/`, as the phase decided. For any other content root, such as a published folder or a host started with
`--contentRoot`, the same value climbs four folders up and the migrator creates `.local/data/` there
(`DatabaseMigrator.cs:40`) and writes the database into it, outside the app's own folder and at a place nobody
chose. Nothing fails and nothing warns, so a Production start with no setting of its own gets a database at an
accidental path. The phase context records the setting in `appsettings.json` as a decision, so this is a robustness
finding for the next environment rather than a defect of the local run.
**Fix:** Keep the relative default out of the settings that Production reads. Either move the `Database` section to
`appsettings.Development.json` (the launch profile and the e2e run both set Development) so that a start in another
environment fails with "The setting Database:Path is missing", or keep it and make `AddDal` reject a relative path
that leaves the content root outside Development. Record the choice in the DAL docs.

## Info

### IN-01: The enum comment promises a client fallback that the only client does not have

**File:** `src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ServiceStatus/ServiceReadiness.cs:5-9`
**Issue:** The XML comment says "The enum is extensible: values are only ever added, so a client maps a value it
does not know to its own fallback". The web app's generated schema is `zod.enum(["Ready", "NotReady"])`, so a new
value is a contract violation there: the request rejects with `ApiValidationError` and the screen shows the
invalid-response state (`http-client.test.ts` asserts exactly this for `"Starting"`). Adding a value is therefore a
breaking change for the deployed app, the opposite of what the comment tells the next backend change.
**Fix:** Change the comment to say that a new value needs a regenerated client first, or make the client tolerant
(map an unknown value to its own "not ready" state before validation) and test it.

### IN-02: The enum transformer drops `null` for a nullable enum and silently drops a member with no pinned name

**File:** `src/backend/resume-constructor-core/ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs:57-62`
**Issue:** For `Nullable<TEnum>` the transformer unwraps the type and sets `schema.Type = JsonSchemaType.String`,
which overwrites the `null` part of the type, so the contract would say a nullable enum member is never null. At
lines 85-96 `PinnedNames` ends in `.OfType<string>()`, so an enum member without `JsonStringEnumMemberName` vanishes
from the published enum with no error, while the serializer can still send it. Neither case exists today (one enum,
not nullable, fully pinned), so both are latent.
**Fix:** Keep the null flag (`schema.Type = isNullable ? JsonSchemaType.String | JsonSchemaType.Null :
JsonSchemaType.String`) and throw `InvalidOperationException` for a non-zero member with no pinned name, so the
document fails loudly instead of lying.

### IN-03: The readiness question can re-create a database file that was deleted between its two calls

**File:** `src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseStatusReader.cs:31-38`
**Issue:** `CanConnectAsync` answers without creating a file, but `GetPendingMigrationsAsync` opens the connection
in read-write-create mode. If the file is deleted between the two calls, the second call makes an empty file and
answers "pending", so the result is still `NotReady`, but an empty database file now exists, against the port's
statement that the question never makes a missing file. The window is tiny and the answer stays correct.
**Fix:** Accept and note it in the comment, or open the status connection with `Mode=ReadOnly` so neither call can
create a file.

### IN-04: The `dotnet run` fallback of the process test is never taken

**File:** `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/HostProcessTests.cs:91-104`
**Category:** necessity
**Issue:** The fallback branch runs only when `<HostName>.runtimeconfig.json` is absent from the test output. The
test project references the host project, so the build copies that file beside the host assembly; it is present in
`ResumeConstructor.Core.IntegrationTests/bin/Release/net10.0/`. The branch guards a state the build does not
produce, is never exercised, and derives a project path from the output folder layout, so it would be the first
thing to break if the layout changed. This rests on the build behaviour as observed, not on a proof for every
configuration.
**Fix:** Replace the branch with a clear failure (`throw new InvalidOperationException("... runtimeconfig.json is
missing from the test output")`), so a broken output is reported rather than papered over.

### IN-05: The translation check will report i18next plural keys as missing

**File:** `src/frontend/user-app/tooling/check-translations.ts:91-94,142-143`
**Issue:** The check requires the same key set in every language. i18next plural keys differ by language: English
has `_one` and `_other`, Spanish also has `_many`. The first plural text will make the check report
`key_many` as missing from English, and the only way to pass will be a fake English key. No plural text exists yet.
**Fix:** Before comparing, fold the plural suffixes (`_zero`, `_one`, `_two`, `_few`, `_many`, `_other`) into the
base key, and require for each language the forms `Intl.PluralRules` lists for it.

### IN-06: The contract tests check descriptions only under `components/schemas`

**File:** `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs:159-195`
**Issue:** The schema test walks `components/schemas` only, and the operation test reads the summary and
description of an operation, its parameters and its request body. A description inside an inline schema under
`paths` (a parameter schema or a response schema that is not a reference) is checked by neither. Today every schema
is a reference, and a second test fails when the comment generator is in an assembly, so nothing leaks now.
**Fix:** Walk the whole `paths` object with the same collector, allowing only the response description that the
OpenAPI format requires.

### IN-07: A start after a killed migration waits forever and logs nothing

**File:** `src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DatabaseMigrator.cs:43`
**Issue:** `README.md:77` documents that when a start was killed during a migration, the next start waits on the
migration lock and never begins to listen. The code gives the reader of the log no hint: `MigrateAsync` runs with
the host's start token only, so there is no bound and no log line, and the catch at line 45 never runs. The phase
decision asks for a non-zero exit code and one clear error line when the database cannot be used; this case gets
neither.
**Fix:** Bound the migration with a linked `CancellationTokenSource` (for example 60 seconds), and on the timeout
log the same event with the path and a text that names the lock, then fail the start.

### IN-08: A transport comment still says the mock worker runs in development

**File:** `src/frontend/user-app/src/api/transport.ts:34-35`
**Issue:** The comment says a fetch is replaced "such as the MSW service worker in development and tests". This
phase removed the worker from development (decision record 0002; `main.tsx` loads no mock code), so the comment now
states something the code does not do. The file itself was not changed in the phase.
**Fix:** Change the text to "such as the MSW service worker in the component tests".

### IN-09: `unusedAddress` can hand out a port that another process takes

**File:** `src/frontend/user-app/tooling/write-contract.test.ts:100-104`
**Issue:** The helper starts a server on a free port, stops it and returns the address, and the tests at lines 178
and 212 expect "did not answer" from it. Another process can take the port in between; the test then fails with a
different message. The window is small, and the failure is loud, not a false pass.
**Fix:** Use an address that refuses by design, such as port 1 on `127.0.0.1`, or keep a listening socket that
closes each connection at once.

### IN-10: The frontend path filter keeps an entry that the new backend entry already covers

**File:** `.github/workflows/frontend.yml:13,24`
**Issue:** `src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Workflows/**` is inside
`src/backend/resume-constructor-core/**`, which lines 14 and 25 add. The same pair is pinned in
`WorkflowTests.cs:261-262`. The entry has no effect and makes the list read as if the folder needed its own rule.
**Fix:** Remove the narrower entry from both triggers and from `_frontendPaths`, and adjust the sentence in
`rules.md` (F-35) that names it.

---

_Reviewed: 2026-12-30T19:28:13Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
