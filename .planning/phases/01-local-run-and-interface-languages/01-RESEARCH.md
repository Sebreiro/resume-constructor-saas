# Phase 1: Local run and interface languages - Research

**Researched:** 2026-12-30
**Domain:** .NET 10 backend (EF Core 10 on SQLite, built-in OpenAPI), React 19 app (i18next, Vite proxy, Playwright), CI and repository rules
**Confidence:** HIGH for the backend and the contract flow (built and run in a scratch copy), MEDIUM for the frontend (types, lint and build were run; no browser test could run on this machine)

**How to read the tags.** `[VERIFIED: spike]` means the claim was run in this session in a scratch copy of the backend solution or of the app, outside the repository, with the repository's own analyzers, banned lists, lock settings and TypeScript and ESLint configuration. `[VERIFIED: path:lines]` means the file was opened in this session and the value is quoted beside the claim. `[CITED: url]` is official documentation. `[ASSUMED]` is not checked in this session and needs care.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

### Local run
- Every product route of the backend is under `/api/`, in lower-case kebab-case, with no version segment: `/api/<resource>`. The first route is `GET /api/service-status`. The monitoring route `/health` stays outside `/api`, and the web app never calls it. There is no version segment because the web app and the backend ship together, and because 'v1' in this repository means a version of the product. — **Reversibility:** costly — every later route, the published API contract, the generated client, the forward rule of the dev server and the proxy rule of Phase 33 carry this shape; it becomes one-way when outside parties hold these addresses (payment callbacks, links in e-mails).

### Database access layer
- EF Core migrations make the schema, and they are committed from this phase on. The first migration is an empty baseline: applying it makes the database file and EF Core's own migration history table, and no product table. `EnsureCreated` is never used. — **Reversibility:** costly — every later phase adds a migration to this chain, and every developer database, the test harness and the status on the first screen depend on it; the roadmap replaces the whole chain with a new one for PostgreSQL in Phase 33.
- The new backend dependencies are EF Core 10, its SQLite provider and its design-time package, pinned exactly in `Directory.Packages.props`, and `dotnet-ef` as a pinned local tool beside `reportgenerator`. The roadmap already sets EF Core and SQLite. Only the DAL project uses EF Core types. — **Reversibility:** costly — the data access of every later phase is written against EF Core; Phase 33 swaps only the provider package.

### First screen
- The first screen is a start screen at `/`, in place of the sample screen. It shows the product name, one sentence that says what the product is, the language switcher and one status line about the service. (run default, see QUESTIONS.md)
- The status line shows what the backend reads from the database through EF Core: whether the database file opens and every committed migration is applied in it. The request passes every layer: API, Application, DAL, EF Core, SQLite. No product data is invented for it: no table, no counter, no stored language.
- The status line has these states: checking, ready, not ready, and request failed. The last two show a 'Try again' button, and the trace id when the server sent one.
- The first English and Spanish texts are short drafts written in this phase. The product name 'Resume Constructor' is not translated. (run default, see QUESTIONS.md)

### Interface languages
- The translation library is `i18next` with `react-i18next`, pinned exactly, as the research recommends. No loader package is added now. Only the `shared/i18n` module imports the library: screens use that module's exports, and lint keeps it so. — **Reversibility:** costly — every screen text of every later phase goes through its hooks, its key format and its JSON file format.
- The interface language is not part of the address: no path prefix and no query parameter. — **Reversibility:** costly — if public pages later need one address per language, every route and every link changes.
- The backend never sends a sentence for a person to read. An answer carries codes and values (enums of the contract, problem details with a trace id), and the web app turns them into text from its own translation files. The `title` and the `detail` of a problem are never shown on a screen. E-mails are the one place where the backend holds texts, as its own translation files, from Phase 2 on. — **Reversibility:** costly — every later endpoint, its contract and every screen that shows an error build on this split.
- On the first visit the language is the saved choice; else the first language of the browser's list that the app has (`es` or `es-…` gives Spanish, `en` or `en-…` gives English); else English. English is the source language and the fallback.
- The switcher is in the page header, so every later screen has it. It is a labelled native select that lists each language by its own name: 'English', 'Español'. A change applies at once, with no reload, and the `lang` attribute of the page follows it.
- Spanish is one neutral variant under the code `es`, for readers in Spain and in Latin America. Where a text speaks to the user it uses the informal 'tú', and it avoids direct address where it can. (run default, see QUESTIONS.md)

### Tests and CI
- The dev server (`pnpm dev`) and the e2e tests use the real backend. The mock worker answers API calls only in the component tests. This replaces 'MSW answering the calls in development and in tests' in the frontend's record 0001 and '`pnpm dev` needs no backend' in the frontend docs. A new frontend decision record states it. (run default, see QUESTIONS.md)
- A new backend decision record, 0003, replaces the paragraph of record 0002 about PostgreSQL in a container, its consequence about Docker, and the section 'When persistence arrives' of the testing doc. It says: the tests that need a database run on SQLite files through EF Core; each test host gets its own new database; there is no container and no database server; what SQLite cannot show (two writers at the same moment, how PostgreSQL compares text, its date and number types) is an accepted gap until Phase 33; the tests move to PostgreSQL in Phase 33.

### Rules that change and the UI foundation
- Backend rule 'no source file of the solution looks generated' (`SourceFileTests`, and 'Generated code' in the code style doc). Why: EF Core writes each migration as files with a `.Designer.cs` name, a generated header and a `#pragma warning disable`, and the test fails on each of these signs. What replaces it: generated code is allowed in one place, the `Migrations/` folder of the DAL project, and only as the three kinds of file EF Core scaffolds; the test still fails on a generated-looking file anywhere else, and now also on any other file in that folder. A new backend decision record, 0004, states it. (run default, see QUESTIONS.md)
- Frontend rule F-13. Why: criterion 2 needs the real backend in the e2e tests. What replaces it: the sentence 'every API call there is answered by the mock' becomes 'every API call there goes to the real backend through the app's own origin'. The check on the monitoring route and the foreign-origin guard do not change.
- Frontend rule F-11. Why: the fake contract ends with the first real route. What replaces it: the client and the mocks are generated from the committed copy of the contract that the backend publishes; nobody types the contract by hand; a backend integration test fails when the copy differs from the document the host serves.
- The backend publishes its API document with `Microsoft.AspNetCore.OpenApi`, the built-in generator of .NET, pinned exactly. It is a new dependency of the backend. — **Reversibility:** costly — the published contract, the generated client and the test that compares them depend on what this generator writes.
- Frontend rule F-12. Why: the dev server no longer loads mock code. What replaces it: the check stays as it is (no mock code in `dist/`); its text says that mock code is loaded only by the component tests.
- Frontend rule F-14. Why: the display mapper holds English messages and shows the server's `title`. What replaces it: the mapper returns a kind and the trace id, and no text; the text of each kind comes from the translation files.
- Frontend rule F-35 and the pinned list in `WorkflowTests`. Why: the e2e job now builds and starts the backend, so it depends on the backend's files. What replaces it: the path filter of the `frontend` workflow adds the backend solution folder, `global.json` and the `setup-dotnet` action; the rule text, the workflow and the test change together.
- Three new frontend rules, each with a matrix row and a proof: every text a user reads comes from the translation files; every language has every text; only the `shared/i18n` module imports the translation library.
- The UI foundation stays as it is: CSS Modules, the design tokens of `global.css` and the components of `shared/ui`. The phase adds only a page header with the product name and the language switcher. It adds no component library, no form library and no icon set. The look is a placeholder until the owner gives a product design. (run default, see QUESTIONS.md)

### Decided autonomously
- [Local run] Q: "How does a developer get one local address from two programs?" → Selected: "The dev server of the web app on http://localhost:5173 forwards /api to the backend on http://localhost:5080, and the developer opens http://localhost:5173" — only the dev server's config and the documented steps name it
- [Local run] Q: "How is the product started?" → Selected: "Two documented commands in two terminals: dotnet run for the CompositionRoot project, and pnpm dev in the app folder; no start script and no new tool" — the steps are text in the README
- [Local run] Q: "Which ports and settings does the local run use?" → Selected: "The ports stay 5080 and 5173; the target of the forward is a setting of the dev server with that default; plain HTTP on localhost" — a port or a target is one configuration value
- [Local run] Q: "Where are the steps written?" → Selected: "In the root README.md, from a fresh checkout to the open page; the frontend docs and the verification doc are brought in line" — it is documentation
- [Database access layer] Q: "Which backend projects are created now?" → Selected: "Application.Abstractions, Application, DAL.Abstractions and DAL, each with its docs/README.md, because the first route passes every layer; no Domain project until the first domain type" — the layer graph already names all four, and a project is a folder and a solution entry
- [Database access layer] Q: "Where does EF Core live?" → Selected: "Only in DAL: the context, the mapping and the migrations are internal, and the provider is named once, in DAL's registration; an architecture test proves that API, Application and the Abstractions projects reference no EF Core package" — it is local to one project
- [Database access layer] Q: "How does the data access stay free of one database?" → Selected: "EF Core queries and the migrations API only; the raw SQL calls of EF Core join the banned symbols; no column type, function or annotation that only SQLite has" — the ban list is one file, and no data access exists yet
- [Database access layer] Q: "Where is the SQLite file, and how does it stay out of git?" → Selected: ".local/data/resume-constructor.db under the repository root, a folder that .gitignore already skips; the place is one setting in appsettings.json that an environment variable overrides; a relative path is resolved against the content root; the backend makes the missing folder; .gitignore also skips SQLite files by their extensions" — the place is one configuration value
- [Database access layer] Q: "When are the migrations applied?" → Selected: "At every start of the host, before the first request, in every environment; Phase 33 decides the step for production" — it is one start-up step, which a setting or a one-time command can replace
- [Database access layer] Q: "How is 'cannot make or open the file' reported?" → Selected: "The start fails with an exit code other than zero, after one error log line that names the full path of the file; no path and no exception text reaches an HTTP client; an integration test proves it with a path that cannot be made" — it is local to the start-up code of DAL and one log message
- [Database access layer] Q: "What does the first database dependency add to monitoring?" → Selected: "DAL registers the first health check, written by hand with no extra package and tagged critical, and /health starts to read the tags, as the code architecture doc already says" — the doc already states this behaviour
- [First screen] Q: "What does the status route answer?" → Selected: "200 with one status enum of the HTTP contract, ready or not ready; no engine name, file path, version or migration name leaves the server" — it is one route with one caller
- [First screen] Q: "What happens to the sample screen, the sample feature and the fake contract?" → Selected: "They are removed with their tests and mocks, as the frontend docs already say for the first real feature" — the docs call them placeholders
- [Interface languages] Q: "Where are the translation files, and how do later phases add texts?" → Selected: "src/shared/i18n/locales/<language>/<namespace>.json: one folder per language (en, es), one namespace per feature plus common; keys are typed from the English files; a new text goes into every language in the same change" — files and keys can be moved by a script while the texts are few
- [Interface languages] Q: "Are the language files bundled or loaded on demand?" → Selected: "Bundled with the app for now" — the loading is one place in the i18n module
- [Interface languages] Q: "Which check fails on a text outside the translation files?" → Selected: "A local ESLint rule in tooling/eslint-rules, run by pnpm run lint: it fails on literal text in JSX and in the attributes a user reads; it gets a matrix row and a known-bad proof" — a rule is one file with its tests
- [Interface languages] Q: "Which check fails on a text that is missing in one language?" → Selected: "A Node check, pnpm run check:translations, part of check:static: every language has the same files and the same keys, no empty text and the same placeholders; it gets a matrix row and a proof" — a check is one script with its tests
- [Interface languages] Q: "Where is the choice kept?" → Selected: "In localStorage under one key, written when the user switches; a missing or unknown value falls back to detection" — it is one key in one module, and the account takes it over in Phase 2
- [Tests and CI] Q: "How does each backend test run get a clean database?" → Selected: "Each ResumeApiFactory host gets its own new SQLite file in the temp folder through UseSetting; the host makes and migrates it at its start; the factory closes the pooled connections and deletes the file; no EF Core in-memory provider and no in-memory SQLite; test classes stay parallel" — it is local to the test factory
- [Tests and CI] Q: "How are record 0002 and the testing doc changed?" → Selected: "Record 0002 keeps the status Accepted and gets a note that 0003 replaces its persistence paragraph and its Docker consequence; the section of the testing doc is rewritten to describe the harness that is built" — it is documentation
- [Tests and CI] Q: "What do the component tests use?" → Selected: "MSW, with the mocks that orval generates from the published contract, as today" — only the contract file changes
- [Tests and CI] Q: "What do the e2e tests run against?" → Selected: "A backend and a dev server that Playwright starts itself, on ports of their own, with a new SQLite file per run; never the developer's running servers or database; readiness is asked on the app's own status route; the loading and failed states are proved in component tests" — it is Playwright configuration
- [Tests and CI] Q: "What does CI need?" → Selected: "The e2e job adds the existing setup-dotnet action before the tests; no job uses Docker or a service container, and a workflow test fails when one does" — it is one workflow step and one test
- [Tests and CI] Q: "Which proof belongs to which success criterion?" → Selected: "1: the CI e2e job does the documented start on a fresh checkout, and the steps are walked once by hand at the end; 2: backend integration tests for ready, not ready and a file that cannot be made, plus an e2e test that sees ready from the real backend; 3: an e2e test on Chromium, Firefox and WebKit that switches, reloads and still reads Spanish; 4: known-bad samples that fail the lint rule and the translation check, with clean controls; 5: the integration tests themselves and the workflow test" — tests can be added or moved without touching the product
- [Rules that change and the UI foundation] Q: "How does the frontend get the API contract?" → Selected: "The backend serves its OpenAPI 3.1 document in the Development environment only; one documented command writes it into contract/, formatted by Prettier; a backend integration test compares the committed copy with the served document as JSON values; the build writes no file" — the flow is one test, one command and docs, and build-time generation can replace it
- [Rules that change and the UI foundation] Q: "Which decision records are written?" → Selected: "Backend 0003 (database tests on SQLite) and 0004 (migration files are the only generated code); frontend 0002 (real backend in development and e2e) and 0003 (interface translations); one repository-wide record for the one address, the /api shape, the contract flow and where each kind of text lives" — a record is a document, and a later record can supersede it

### Discretion Areas (the section of CONTEXT.md that lists what the plan may choose freely)
The plan may choose these freely, inside the decisions above:
- The names: the route constant, the response DTO and its enum, the feature folder of the start screen, the translation namespaces and keys, the storage key, new scripts and files.
- How the documented command writes the contract copy (a small tooling script, or a fetch from the running backend). Nobody types the contract by hand.
- How the scaffolded migration files meet the code rules inside the `Migrations/` folder (a scoped `.editorconfig` section there, or the generated header), and whether the scaffolded classes keep EF Core's access modifier. Nothing outside that folder is exempted.
- How the migration files count in the coverage measure: a test that applies and reverts them, or a file filter recorded in the testing doc. The thresholds do not change.
- How the host stops when the database cannot be opened (a hosted service of DAL, or a step in `Program.cs`). The log names the file and the exit code is not zero.
- The ports of the e2e servers, and how Playwright starts the backend (built once, then run without a build).
- Whether `check:no-backend-calls` keeps its name. If it is renamed, the rule text, the matrix row and the proofs move with it.
- Whether the mock scenarios stay for the component tests.
- Which records are split or joined, and their file names, inside the documentation rules.
- The layout and the CSS of the page header and of the status line, with the existing tokens.

### Deferred Ideas (OUT OF SCOPE)
- Keeping the interface language with the account, so that e-mails and a second device use it: Phase 2.
- E-mail texts as the backend's own translation files in English and Spanish: Phase 2 builds them. Phase 12 adds the check for a missing text in e-mails and template labels.
- The shape of an error code in problem details, for field errors and rule errors: Phase 2, with the first form.
- Adding an interface language by files only, with no code change (I18N-02): Phase 12. This phase keeps the file layout that allows it.
- The final Spanish variant and wording: the owner's answer in QUESTIONS.md; STATE.md lists it as a concern of Phase 12.
- A component library for accessible widgets and a form library, each with its own decision record: Phase 2, with the first forms.
- HTTPS on the local run: Phase 2, if the session cookie needs it.
- How times, keys and decimal numbers are stored so that SQLite and PostgreSQL sort and compare them alike: Phase 2 for the first stored item, Phase 4 for user data.
- The Domain project: the first phase with a domain type.
- Loading the language files on demand: when the size limit of the first load asks for it (Phase 7).
- Serving the built app on the local run under the page's security policy: Phase 7.
- A pseudo-language run that shows texts which do not fit their place: not needed for I18N-01; a later phase with dense screens.
- The step that applies migrations in production, the PostgreSQL provider, the new migration chain and the record that replaces 0003: Phase 33.
- A run of the backend tests on PostgreSQL in CI before Phase 33: open in STATE.md. It is not taken here, because criterion 5 says that no check needs Docker.
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| I18N-01 | User can use the interface in English or in Spanish and switch between them | Standard Stack (i18next, react-i18next), Pattern 6 (the `shared/i18n` module, typed keys, detection, storage, `lang`), Pattern 7 (the literal-text lint rule and `check:translations`), Pitfalls 9 to 13, Validation Architecture rows I18N-01-a to I18N-01-f |

The roadmap's five success criteria of the phase are mapped to tests in Validation Architecture as SC1 to SC5.
</phase_requirements>

## Summary

The backend part was built end to end in a scratch copy of the solution and runs under the repository's rules. EF Core 10.0.16 with the SQLite provider, the design package and `dotnet-ef` 10.0.16 restore without a pin conflict, a DAL project with a design-time factory scaffolds the empty baseline, and a hosted service of DAL migrates the file before the server takes requests. The 45 existing integration tests pass against a new SQLite file per host in 2 to 3.5 seconds, and the temp folders are gone after the run `[VERIFIED: spike]`. The scaffolded files do break three tests of `SourceFileTests` and three analyzer rules; one scoped `.editorconfig` section (`generated_code = true` for `ResumeConstructor.Core.DAL/Migrations/*.cs`) makes the build green, and the banned-API analyzer still reports raw SQL inside that folder `[VERIFIED: spike]`.

`Microsoft.AspNetCore.OpenApi` 10.0.16 serves OpenAPI 3.1.1 at `/openapi/v1.json`, but its raw output does not fit this host: the enum with the repository's own converter gets an empty schema, `ProblemDetails` has no `traceId`, numbers are offered as strings, and `servers` holds the address of the machine. Three small transformers and strict number handling fix all four, and orval 8.45.0 then generates a working client, Zod schemas and MSW mocks from the served document `[VERIFIED: spike]`.

On the frontend, `i18next` and `react-i18next` type-check under the app's strict TypeScript settings with keys typed from the English JSON files, and a wrong key or a missing Spanish key fails `tsc`. A missing interpolation value does not fail `tsc` with JSON resources, so the translation check and a component test carry that `[VERIFIED: spike]`. Two things need the planner's attention before any frontend test task: no Playwright browser is installed on this machine, so component and e2e tests cannot run locally until the browsers are downloaded; and the package legitimacy gate flags both translation packages as suspicious, only because their latest versions are five days old.

**Primary recommendation:** Build the backend first (projects, DAL, migration, status route, OpenAPI, tests), publish the contract, then switch the frontend to it; keep the scaffolded migration files exactly as EF Core writes them behind one `.editorconfig` section; pin EF Core and OpenAPI at 10.0.16; pin `i18next` 27.2.10 and `react-i18next` 18.0.3 (the newest versions older than 30 days) unless the owner confirms the five-day-old latest ones.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| One local address | Frontend dev server (Vite proxy) | API / Backend | The dev server forwards `/api/` to the backend, so the browser sees one origin; nothing in the backend knows about it |
| Service status (`GET /api/service-status`) | API / Backend | Database / Storage | API maps the route and the DTO, Application asks, DAL reads through EF Core; the browser only shows the enum |
| Schema and migrations | Database / Storage (DAL) | API / Backend (host start) | Only DAL names EF Core and the provider; the host start runs DAL's hosted service |
| "Cannot make or open the file" | Database / Storage (DAL) | — | DAL logs the path and rethrows; the host exits; no HTTP client sees a path |
| Monitoring (`/health`, tags) | API / Backend | Database / Storage | DAL registers the check; API decides the status code |
| API contract (OpenAPI 3.1) | API / Backend | Browser / Client (generated code) | The backend serves the document; the app holds a committed copy and generated code |
| Interface texts, language choice, `lang` | Browser / Client | — | The backend sends codes only; texts, detection and storage live in `shared/i18n` |
| Request failure display | Browser / Client | — | The mapper returns a kind and a trace id; the text comes from the translation files |
| Text checks (literal text, missing text) | Build tooling (ESLint, Node check) | CI | Both run in `pnpm run check:static` |
| Test database per host | Test harness (`ResumeApiFactory`) | Database / Storage | The factory sets the path and removes the file; the host migrates it itself |
| E2e servers | Test harness (Playwright `webServer`) | CI (`setup-dotnet`) | Playwright starts both programs on ports of their own |

## Standard Stack

### Core

| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| `Microsoft.EntityFrameworkCore` | 10.0.16 | The ORM; pinned so that the transitive version is fixed | Locked decision; latest stable 10.0.x on nuget.org on 2026-12-30 `[VERIFIED: nuget.org flat-container index]` |
| `Microsoft.EntityFrameworkCore.Sqlite` | 10.0.16 | The SQLite provider, with the native library bundle | Locked decision; named by the EF Core docs `[CITED: learn.microsoft.com/en-us/ef/core/get-started/overview/install]` |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.16 | Design-time services that `dotnet ef` loads | Named by the EF Core docs: "Install the latest `Microsoft.EntityFrameworkCore.Design` package" `[CITED: same page]` |
| `dotnet-ef` (local tool) | 10.0.16 | Scaffolds migrations | "`dotnet ef` can also be used as a local tool" and "Always use the version of the tools package that matches the major version of the runtime packages" `[CITED: same page]` |
| `Microsoft.AspNetCore.OpenApi` | 10.0.16 | The built-in OpenAPI generator | Locked decision; "Support for generating OpenAPI version 3.1 documents starting with .NET 10" `[CITED: learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0]` |
| `i18next` | 27.2.10 (latest is 27.2.17) | Translation core | Locked decision; see the audit below for the version choice |
| `react-i18next` | 18.0.3 (latest is 18.0.5) | React bindings | Locked decision; peer `i18next >= 27.0.1`, `react >= 18.0.0` `[VERIFIED: npm registry, package.json of both versions]` |

Version 11.0.0 and 11.0.1 of the .NET packages exist on nuget.org and are not for this repository, which is on .NET 10 `[VERIFIED: nuget.org flat-container index; global.json:1-10 "version": "10.0.404"]`.

### Supporting (arrive transitively, no new pin)

| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| `Microsoft.Data.Sqlite.Core` | 10.0.16 | ADO.NET provider; `SqliteConnection.ClearAllPools` | The test factory and the provider class in DAL `[VERIFIED: spike lock file]` |
| `SQLitePCLRaw.bundle_e_sqlite3` (+ `core`, `lib.e_sqlite3`, `provider.e_sqlite3`) | 2.1.14 | The native SQLite library for every runtime | Never referenced directly `[VERIFIED: spike lock file]` |
| `Microsoft.OpenApi` | 2.13.0 | The document model that transformers edit | `using Microsoft.OpenApi;` in the transformer class `[VERIFIED: spike lock file]` |
| `html-parse-stringify` | 4.0.1 | Dependency of `react-i18next` | Never imported `[VERIFIED: scratch pnpm-lock.yaml]` |

### Alternatives Considered

| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| The scoped `.editorconfig` section for `Migrations/` | A `// <auto-generated />` header added by hand to each `<timestamp>_<Name>.cs` | Also builds `[VERIFIED: spike]`, but every `migrations add` then needs a hand edit, and a forgotten one fails the build. Use the section |
| A design-time factory in DAL | CompositionRoot as the start-up project of `dotnet ef` | Would put the design package on the host. Not tried. Use the factory |
| A hosted service of DAL | A migration step in `Program.cs` | The step would resolve a service in `Program.cs` and repeat in every host builder. The hosted service runs in the test host too `[VERIFIED: spike]` |
| A round-trip test for `Down` | A file filter in the coverage gate | The filter hides real code from the measure; the test is ten lines. Use the test |
| `<FrameworkReference Include="Microsoft.AspNetCore.App" />` in Application and DAL | A pin of `Microsoft.Extensions.DependencyInjection.Abstractions` | The pin is a dependency beyond those named in the decisions. See Open Question 2 |

**Installation (backend, from `src/backend/resume-constructor-core/`):**

```sh
# Directory.Packages.props: four exact pins [10.0.16]; DAL and API project files: PackageReference without a version
dotnet tool install dotnet-ef --version 10.0.16      # writes .config/dotnet-tools.json, "rollForward": false
dotnet restore ResumeConstructor.Core.slnx --force-evaluate   # rewrites every packages.lock.json that changes
```

**Installation (frontend, from `src/frontend/user-app/`):**

```sh
corepack pnpm add i18next@27.2.10 react-i18next@18.0.3
```

**What each addition changes in the lock files** `[VERIFIED: spike]`:

- `ResumeConstructor.Core.DAL/packages.lock.json` (new): Direct `Microsoft.EntityFrameworkCore.Design 10.0.16`, `Microsoft.EntityFrameworkCore.Sqlite 10.0.16` and the three analyzer packages; CentralTransitive `Microsoft.EntityFrameworkCore 10.0.16`, `Microsoft.CodeAnalysis.CSharp 5.0.0`, `Microsoft.CodeAnalysis.CSharp.Workspaces 5.0.0`, `Microsoft.CodeAnalysis.Analyzers 5.9.0`; Transitive `Humanizer.Core 2.14.1`, `Microsoft.Build.Framework 18.0.2`, `Microsoft.CodeAnalysis.Common 5.0.0`, `Microsoft.CodeAnalysis.Workspaces.Common 5.0.0`, `Microsoft.CodeAnalysis.Workspaces.MSBuild 5.0.0`, `Microsoft.Data.Sqlite.Core 10.0.16`, `Microsoft.EntityFrameworkCore.Abstractions`, `.Analyzers`, `.Relational`, `.Sqlite.Core 10.0.16`, `Microsoft.Extensions.DependencyModel 10.0.16`, `Microsoft.VisualStudio.SolutionPersistence 1.0.52`, `Mono.TextTemplating 3.0.0`, `Newtonsoft.Json 13.0.4`, four `SQLitePCLRaw.*` 2.1.14, `System.CodeDom 6.0.0`, `System.Composition*` 9.0.0.
- The design package needs Roslyn 5.0.0, which equals the repository's existing pins `[5.0.0]`, so there is no downgrade error.
- `ResumeConstructor.Core.API/packages.lock.json`: adds Direct `Microsoft.AspNetCore.OpenApi 10.0.16` and Transitive `Microsoft.OpenApi 2.13.0`.
- `CompositionRoot` and `IntegrationTests` lock files: add the runtime packages of DAL and API as Transitive and CentralTransitive entries. The design package does not flow (`PrivateAssets="all"`): no `Microsoft.CodeAnalysis*.dll` is in the host's output.
- The three other new projects (`Application.Abstractions`, `Application`, `DAL.Abstractions`) each get a new lock file with the analyzer packages only.
- `Microsoft.Extensions.Logging` and `Microsoft.Extensions.Caching.Memory` 10.0.16, which EF Core depends on, do not appear in any lock file: the framework reference prunes them. The prune range in `project.assets.json` is `(,10.0.32767]`, so SDK 10.0.404 (this machine) and a later 10.0.4xx patch in CI write the same lock file.
- `pnpm-lock.yaml`: two importer entries (`i18next`, `react-i18next`), three package entries and three snapshot entries (`i18next`, `react-i18next`, `html-parse-stringify@4.0.1`). `package.json`: two lines in `dependencies`. Nothing else moves.

## Package Legitimacy Audit

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| `i18next` | npm | first published 2012-01-03; latest 27.2.17 published 2026-12-25 | 35.3M/wk | github.com/i18next/i18next | [SUS] reason `too-new` | Flagged — see below |
| `react-i18next` | npm | first published 2015-12-12; latest 18.0.5 published 2026-12-25 | 26.7M/wk | github.com/i18next/react-i18next | [SUS] reason `too-new` | Flagged — see below |
| `html-parse-stringify` (transitive) | npm | 4.0.1 published 2026-07-22 | 25.1M/wk | github.com/i18next/html-parse-stringify | [OK] | Approved |
| `Microsoft.EntityFrameworkCore`, `.Sqlite`, `.Design` | NuGet | 10.0.16 | not read | github.com/dotnet/dotnet (nuspec), MIT | no verdict: the gate supports npm, PyPI and crates only | Names from the locked decisions and the EF Core docs `[CITED]` |
| `dotnet-ef` | NuGet | 10.0.16 | not read | github.com/dotnet/dotnet (nuspec) | no verdict (same reason) | Name from the EF Core docs `[CITED]` |
| `Microsoft.AspNetCore.OpenApi` | NuGet | 10.0.16 | not read | github.com/dotnet/dotnet (nuspec) | no verdict (same reason) | Name from the ASP.NET Core docs `[CITED]` |

**Packages removed due to [SLOP] verdict:** none.

**Packages flagged as suspicious [SUS]:** `i18next` [WARNING: flagged as suspicious — verify before using.] and `react-i18next` [WARNING: flagged as suspicious — verify before using.]

What the flag means here: the gate looks at the publish date of the latest version and flags anything younger than 30 days. Both packages publish a patch every few days (`i18next` 27.2.10 on 2026-11-27, eight releases since; `react-i18next` 18.0.3 on 2026-11-19, 18.0.4 on 2026-12-19). No other signal fired: neither has an install script, both have a source repository, and both are far above the download floor `[VERIFIED: npm registry]`. The gate's command line judges only the latest version of a name, so it cannot return a verdict for an older pin.

The planning contract asks for a human check before a flagged install. Nobody answers in this run, so the plan should (a) pin the versions that are older than 30 days, `i18next` 27.2.10 and `react-i18next` 18.0.3, which removes the only reason for the flag, and (b) add an entry to `QUESTIONS.md` asking the owner to confirm the pins or to move to the latest. Both pairs of versions were installed and type-checked in the scratch copy `[VERIFIED: spike]`. `react-i18next` 18.0.4 and 18.0.5 fix `Trans` and `IcuTrans` cases and one warning; this phase uses neither component `[VERIFIED: node_modules/react-i18next/CHANGELOG.md]`. The changes between `i18next` 27.2.10 and 27.2.17 were not read `[ASSUMED: patch-level fixes]`.

## Architecture Patterns

### System Architecture Diagram

```text
Browser (http://localhost:5173)
   |
   |  GET /            GET /src/...            GET /api/service-status
   v                                              |
Vite dev server (5173) -- serves the app          |  server.proxy "/api/" -> http://localhost:5080
                                                   v
                                    ASP.NET Core host (5080, CompositionRoot)
                                       |  UseApi: exception handler, routing, HTTP logging
                                       |
                    +------------------+--------------------+-----------------------+
                    |                                       |                       |
        GET /api/service-status                    GET /health              GET /openapi/v1.json
        API maps route -> DTO + enum               (outside /api,           (Development only;
                    |                               reads check tags)        transformers shape it)
                    v                                       |                       |
        Application.Abstractions interface                  |                       v
                    |                                       |           contract/<name>.json  <-- one documented command
                    v                                       |                       |             (fetch + Prettier)
        Application (asks the DAL port)                     |                       v
                    |                                       |               orval -> src/api/generated/**
                    v                                       v                       |
        DAL.Abstractions interface  <------------  DAL health check                 v
                    |                                                      api module -> start screen
                    v                                                      (kind + trace id -> text from shared/i18n)
        DAL: IDbContextFactory -> CanConnectAsync, GetPendingMigrationsAsync
                    |
                    v
        SQLite file  (.local/data/resume-constructor.db, or a temp file per test host / e2e run)
                    ^
                    |  host start: DAL hosted service -> CreateDirectory -> MigrateAsync
                    |      failure -> one DAL error line with the full path -> rethrow -> exit code != 0

Language:  saved choice (localStorage) -> else navigator.languages -> else "en"
           -> i18n instance ready before the first paint -> <html lang> follows every change
```

### Recommended Project Structure

```text
src/backend/resume-constructor-core/
├── ResumeConstructor.Core.Application.Abstractions/   # the status port the API calls; docs/README.md
├── ResumeConstructor.Core.Application/                 # its implementation; AddApplication; docs/README.md
├── ResumeConstructor.Core.DAL.Abstractions/            # the database-status port; docs/README.md
├── ResumeConstructor.Core.DAL/
│   ├── DalRegistration.cs                              # the one public type
│   ├── Persistence/                                    # context, provider, migrator, health check, log, design-time factory
│   ├── Migrations/                                     # only the three kinds of file EF Core scaffolds
│   └── docs/README.md
├── ResumeConstructor.Core.API/OpenApi/                 # the transformer class
└── ResumeConstructor.Core.API.Abstractions/ServiceStatus/   # the response DTO and its enum

src/frontend/user-app/
├── contract/<name>.json                                # the committed copy of the served document
├── src/shared/i18n/
│   ├── index.ts                                        # the only door: provider, hook, languages, switch function
│   ├── i18next.d.ts                                    # the key types, from the English files
│   └── locales/{en,es}/<namespace>.json
├── src/features/<start-screen>/                        # the screen and its status line
├── tooling/eslint-rules/<literal-text-rule>.ts (+ .test.ts)
├── tooling/check-translations.ts (+ .test.ts)
└── proofs/<name>/{known-bad,clean}/                    # one pair per new rule
```

### Pattern 1: DAL registration without a service provider

**What:** `AddDal` reads the path once, builds the file value, and registers `AddDbContextFactory` with a closure. `System.IServiceProvider` is banned for DAL by `build/BannedSymbols.Layers.txt`, so the overload that takes `Action<IServiceProvider, DbContextOptionsBuilder>` is not available.
**When to use:** every DAL service that needs the context takes `IDbContextFactory<TContext>` and makes a short-lived context.
**Checked:** a setting passed with `UseSetting` in `ResumeApiFactory.ConfigureWebHost` is already visible when `Program.cs` reads `builder.Configuration`, so the eager read works in the test host `[VERIFIED: spike]`. See Code Examples.

### Pattern 2: Migration at start in a hosted service of DAL

**What:** an internal `IHostedService` makes the folder, calls `MigrateAsync`, logs one error line with the full path when the failure is `IOException`, `UnauthorizedAccessException` or `DbException`, and rethrows.
**Observed** `[VERIFIED: spike]`:

- Hosted services start before the server listens. A fresh file was ready 1.1 s after the process start.
- A relative path with a missing folder: the folder and the file are made.
- A path whose parent is a file: `System.IO.IOException` from `Directory.CreateDirectory`. A file that is not a database: `SqliteException`, SQLite Error 26. A path that is a folder: SQLite Error 14. An empty file: the host starts, because SQLite treats it as a new database.
- In the process, the exit code is not zero (127 in Git Bash on Windows). The log holds the DAL line (event 2000), then the host's own line `Hosting failed to start` (event 11, category `Microsoft.Extensions.Hosting.Internal.Host`), and the runtime prints the unhandled exception to stderr.
- In `WebApplicationFactory`, the exception surfaces from `CreateClient()`, and a `CapturedLogs` provider added through `testServices` holds the DAL line with `Path` equal to the full path.
- A model change without a migration: `MigrateAsync` throws `InvalidOperationException` ("An error was generated for warning '…PendingModelChangesWarning'"). The filter does not catch it, and the start still fails. Keep it so.

### Pattern 3: One reader for the status route and the health check

**What:** one DAL class answers "does the file open and is every migration applied": `CanConnectAsync`, then `GetPendingMigrationsAsync().Any()`. Both are EF Core relational API with no provider name. The DAL.Abstractions port returns a bool or a small enum; Application passes it on; API maps it to the contract enum. The health check calls the same class.
**Observed** `[VERIFIED: spike]`: on a migrated file `CanConnectAsync` is true and pending is 0; after the file is removed `CanConnectAsync` is false and neither call makes the file again; after `IMigrator.MigrateAsync("0")` pending is 1.
**Guard:** `GetPendingMigrationsAsync` on a file that is not a database throws a `DbException`; catch it in the reader and answer "not ready" `[ASSUMED: the garbage file was probed at start only]`.

### Pattern 4: A new SQLite file per test host

**What:** `ResumeApiFactory` makes one temp folder per factory, sets `Database:Path` to a new file name in `ConfigureWebHost`, and in `Dispose(bool)` calls the base, then `SqliteConnection.ClearAllPools()`, then deletes the folder.
**Observed** `[VERIFIED: spike]`: `ConfigureWebHost` also runs for hosts derived with `WithWebHostBuilder`, so each of them gets its own file; 52 tests (45 existing and 7 probes) pass in parallel in 2.3 s; no temp folder is left; the folder holds `<name>.db`, `<name>.db-shm` and `<name>.db-wal` while the host runs, and the journal mode is `wal`.
**Needs:** `IntegrationTests` references the DAL project, because transitive project references are off and `SqliteConnection` comes with DAL's package. Its `docs/README.md` lists DAL under Allowed dependencies. `InternalsVisibleTo` for the integration tests already exists `[VERIFIED: Directory.Build.props:29 `<InternalsVisibleTo Include="ResumeConstructor.Core.IntegrationTests" />`]`, so a test can resolve the internal context from `factory.Services`.
**"Not ready" without touching the file:** resolve `IDbContextFactory<TContext>`, get `IMigrator` with `context.GetService<IMigrator>()`, call `MigrateAsync(targetMigration: "0")`, then ask the route. The same test migrates up again, which covers `Down` `[VERIFIED: spike]`.

### Pattern 5: The published document, shaped by transformers

**What the raw document looks like for this host** `[VERIFIED: spike]`:

| Part | Raw output | Needed |
|------|-----------|--------|
| `openapi` | `3.1.1` | as is |
| `info.title` | `ResumeConstructor.Core.CompositionRoot \| v1` | set a fixed title |
| `servers` | `[{ "url": "http://localhost/" }]` in the test host | remove |
| `paths` | only `/api/service-status`; `/health` is not described | as is; keep a test on it |
| The enum behind the repository's converter | `{ "description": "…" }`, no type, no values | `type: string`, the pinned wire names, without `Unknown` |
| `ProblemDetails` | `type`, `title`, `status`, `detail`, `instance`; no `traceId` | add `traceId` as string or null |
| `ProblemDetails.status` | `["null","integer","string"]` with a `pattern` | `["null","integer"]` |
| In Production | `GET /openapi/v1.json` answers 404 | as is |

**How:** `services.AddOpenApi(configureOptions: …)` with one document transformer and two schema transformers (Code Examples), `MapOpenApi()` inside `if (app.Environment.IsDevelopment())`, and `options.NumberHandling = JsonNumberHandling.Strict` in `JsonContract`, which removes the string form of numbers from the schema. The 45 existing tests still pass with strict numbers.
**Order** `[CITED: learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0]`: schema transformers run first, then operation transformers, then document transformers; "Schemas for enum types are always replaced with a `$ref` to a schema in components.schemas".
**Route metadata that makes the operation useful to orval:** `.WithName("getServiceStatus")` gives `operationId`; `.WithTags("service-status")` gives the folder of the generated file; `TypedResults.Ok<T>` gives the 200 schema; `.ProducesProblem(500)` gives the `ProblemDetails` component that `src/api/http-client.ts` imports `[VERIFIED: spike]`.
**The compare test:** an integration test starts a Development host, reads `/openapi/v1.json`, reads the committed copy from the repository root, parses both with `JsonNode.Parse` and compares the values with `JsonNode.DeepEquals`. Prettier's layout does not matter. `[ASSUMED: `DeepEquals` ignores the order of object members]`
**The command that writes the copy:** a small Node script in `tooling/` that fetches `http://localhost:5080/openapi/v1.json` from the running backend, formats the text with Prettier and writes `contract/<name>.json`, followed by `pnpm run generate`. It adds no package.

### Pattern 6: The `shared/i18n` module

- **Resources:** JSON files imported statically in one `resources.ts`, typed `as const satisfies Record<Language, …of the English shape>`. A missing Spanish key then fails `tsc` in that file `[VERIFIED: spike]`. No `resolveJsonModule` setting is needed with the app's `moduleResolution: bundler` `[VERIFIED: spike, tsconfig.app.json unchanged]`.
- **Key types:** `i18next.d.ts` with `declare module "i18next" { interface CustomTypeOptions { defaultNS; resources: (typeof resources)["en"] } }` `[CITED: i18next.com/overview/typescript]`. A wrong key fails with `TS2345` and lists the valid keys `[VERIFIED: spike]`.
- **Instance:** `createInstance()`, `.use(initReactI18next)`, `await init({ resources, lng, fallbackLng: "en", supportedLngs, defaultNS, interpolation: { escapeValue: false } })`, called in `main.tsx` before `createRoot().render()`, so the first paint is already in the resolved language (UI-SPEC). React escapes text itself, so `escapeValue: false` is the standard setting with React `[ASSUMED]`.
- **Detection, with no package:** read the storage key inside `try`/`catch` (a storage failure counts as no saved choice, UI-SPEC); accept only a value from the languages list; else walk `navigator.languages`, lower-case, take the part before `-`; else `"en"`. It is a pure function of two inputs, so it is tested without a browser API mock.
- **Switch:** `await i18n.changeLanguage(language)`, write the storage key inside `try`/`catch`, and set `document.documentElement.lang` from an `i18n.on("languageChanged", …)` handler that is also called once after `init`.
- **Exports:** a provider component, a hook that returns `t`, the languages with their own names (`English`, `Español` are data, not translated texts), the current language and the switch function. Features and `shared/ui` import only these.
- **Import ban:** an ESLint block with `files: ["src/**/*.{ts,tsx}"]`, `ignores: ["src/shared/i18n/**"]` and `no-restricted-imports` for `i18next` and `react-i18next` (names and sub-paths). Rule F-22 forbids switching a rule off, so use `ignores`, not an override.
- **Component tests:** `vitest.config.ts` lists pre-bundled packages in `optimizeDeps.include`; add `i18next` and `react-i18next` there, or the first run may reload the page `[ASSUMED]`. A render helper that wraps a component in the provider with a chosen language belongs in `shared/i18n`.

### Pattern 7: The two text checks

- **Literal text rule** (in `tooling/eslint-rules/`, made with the existing `create-rule.ts`): report `JSXText` that holds a letter; a string or template literal that holds a letter as a JSX child expression; and a string literal value of `aria-label`, `aria-description`, `aria-placeholder`, `aria-roledescription`, `aria-valuetext`, `title`, `alt`, `placeholder` and `label`. It needs an entry in `ruleHeadings` of `create-rule.ts`, a registration in `index.ts`, a rule-tester test, a block in `eslint.config.ts`, a pair of samples under `proofs/` and a matrix row.
- **Limits to state in the rule text:** the rule cannot see a text that reaches JSX through a constant or a prop. The matrix row names review for that part.
- **`check:translations`** (in `tooling/`, shaped like `check-no-backend-calls.ts`: an exported pure function, `runCheck`, `isEntryPoint`): the same file names in every language folder; the same flattened keys; no empty or whitespace-only value; the same set of `{{name}}` placeholders per key. It joins `check:static` in `package.json`.

### Pattern 8: Playwright starts both programs

```ts
// playwright.config.ts (shape; names and ports are the plan's choice)
webServer: [
  {
    name: "backend",
    command: `dotnet run --project ${backendProject} -c Release --no-launch-profile${isCi ? " --no-build" : ""}`,
    url: "http://localhost:5081/api/service-status",
    env: { ASPNETCORE_URLS: "http://localhost:5081", ASPNETCORE_ENVIRONMENT: "Development", Database__Path: e2eDatabasePath },
    reuseExistingServer: false,
    timeout: 180_000,
  },
  {
    name: "app",
    command: "vite --port 5174 --strictPort", // the tool itself: the run is started through pnpm, so node_modules/.bin is on PATH; never a pnpm inside a pnpm
    url: "http://localhost:5174/api/service-status",
    env: { <the proxy-target setting>: "http://localhost:5081" },
    reuseExistingServer: false,
  },
],
use: { baseURL: "http://localhost:5174" },
```

- `webServer` takes an array; `env` adds to `process.env`; `url` is ready on "a 2xx, 3xx, 400, 401, 402, or 403 status code"; the default stop is a forced kill; `timeout` defaults to 60000 `[CITED: playwright.dev/docs/test-webserver]`. A 404 or a 502 is "not ready", so asking the app's own status route through the proxy waits for both programs.
- The environment variables reach the host: `ASPNETCORE_URLS` sets the port and `Database__Path` overrides the setting `[VERIFIED: spike, with `dotnet <dll>` and with `dotnet run --no-launch-profile`]`.
- `--no-launch-profile` matters: the launch profile holds `http://localhost:5080`. Without a profile the environment is Production unless `ASPNETCORE_ENVIRONMENT` is set `[VERIFIED: spike log "starting in the Production environment"]`.
- In CI the `setup-dotnet` action has already built Release, so `--no-build` starts in about a second. Locally the command builds first; allow for that in `timeout` `[ASSUMED: build time on a cold machine]`.
- The database path: a new file name under the OS temp folder, computed in the config. The config file is also loaded in each worker process, but only the main process starts the servers, so only its value is used `[ASSUMED]`. Do not delete old files in the config for that reason.

### Anti-Patterns to Avoid

- **`EnsureCreated` anywhere, also in tests:** it bypasses migrations and makes `MigrateAsync` fail `[CITED: learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying]`.
- **In-memory SQLite or the EF Core in-memory provider in tests:** ruled out by the decisions.
- **Editing a scaffolded migration file to please an analyzer:** the next `migrations add` or `remove` rewrites the snapshot and the designer file.
- **Suppressing `PendingModelChangesWarning`:** it is the guard against a forgotten migration.
- **A proxy key of `/api`:** Vite forwards every path that starts with the key, so `/api-docs` would go too `[CITED: vite.dev/config/server-options]`. Use `/api/`.
- **`reuseExistingServer: !isCi` for the e2e servers:** the decision says never the developer's running servers.
- **Showing `title` or `detail` of a problem:** the mapper returns a kind and a trace id only.
- **An ESLint override that turns the import ban off for `shared/i18n`:** F-22 forbids `off`; scope the block with `ignores`.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| "Is every migration applied?" | A query on `__EFMigrationsHistory` | `Database.GetPendingMigrationsAsync()` | Provider-neutral; the table name and shape are EF Core's business |
| "Does the database open?" | Opening a `SqliteConnection` by hand | `Database.CanConnectAsync()` | Provider-neutral; returns false instead of throwing `[VERIFIED: spike]` |
| The SQLite connection string | String concatenation | `SqliteConnectionStringBuilder { DataSource = path }` | "It can also be used to prevent connection string injection attacks" `[CITED: learn.microsoft.com/en-us/dotnet/standard/data/sqlite/connection-strings]` |
| Releasing the file on Windows | Retry loops around `File.Delete` | `SqliteConnection.ClearAllPools()` after the host is disposed | The documented way to release pooled handles `[CITED: same page]` |
| A context for the command-line tool | A fake host | `IDesignTimeDbContextFactory<TContext>` in DAL | Found by `dotnet ef` when DAL is the start-up project `[VERIFIED: spike]` |
| The OpenAPI document | A hand-typed JSON file or a reflection walker | `AddOpenApi` + transformers | Locked decision |
| Non-critical check that fails | Recomputing the report in the response writer | `AddCheck<T>(name, failureStatus: HealthStatus.Degraded, tags: ["non-critical"])` | The framework already reports that check as Degraded `[ASSUMED]`; a test then pins that every registration has exactly one of the two tags |
| Language detection | A detector package | Twelve lines over `navigator.languages` | Locked: no extra package |
| Plural and interpolation | String templates | i18next `{{name}}` and plural keys | Locked library |
| Two servers for e2e | A start script | Playwright `webServer` array | Locked: no start script and no new tool |
| JSON comparison of the contract | Text comparison | `JsonNode.DeepEquals` | Formatting differs by design |

**Key insight:** every "is the database fine" question has a provider-neutral EF Core call. Using it now is what lets Phase 33 swap only the provider package.

## Runtime State Inventory

| Category | Items Found | Action Required |
|----------|-------------|------------------|
| Stored data | None exists before this phase. The phase makes `.local/data/resume-constructor.db` (with `-shm` and `-wal`) on each developer's machine. If the baseline is scaffolded again during the phase, its id changes and an existing file holds the old id in `__EFMigrationsHistory` | Doc line in the README: delete the file after a re-scaffold. No data migration |
| Stored data (browser) | The browser of a developer who ran today's `pnpm dev` has the MSW service worker registered for `http://localhost:5173` | None needed: the worker passes requests through when no page activates it `[ASSUMED]`. A README hint to unregister it is cheap |
| Live service config | The names of the CI jobs do not change, so a required-check list in the repository settings keeps working. The settings themselves were not read | None |
| OS-registered state | None — the phase registers nothing with the OS; verified by reading the workflows and scripts | None |
| Secrets/env vars | No secret. One new optional variable, `Database__Path`, read by the host; used by Playwright only. CI sets no new variable | None |
| Build artifacts | Every changed `packages.lock.json`; `src/api/generated/**` (orval cleans and rewrites it); `public-dev/` stays for the component tests; `.config/dotnet-tools.json` gains a tool, so `dotnet tool restore` is needed once per checkout; stale `bin/` and `obj/` are rebuilt | `dotnet restore --force-evaluate`, `pnpm run generate`, commit the results |

## Common Pitfalls

### Pitfall 1: The scaffolded files fail three tests and the build
**What goes wrong:** `dotnet ef migrations add` writes three files. `<timestamp>_<Name>.cs` has no generated header and fails `IDE0161`, `MA0048` and `MA0053`. `<timestamp>_<Name>.Designer.cs` and `<Context>ModelSnapshot.cs` start with `// <auto-generated />` and hold `#pragma warning disable 612, 618` `[VERIFIED: spike]`.
**Why it happens:** `SourceFileTests` forbids all of these signs: `_generatedSuffixes = [".g.cs", ".g.i.cs", ".designer.cs", ".generated.cs"]` (compared without regard to case), `_generatedMarks = ["<auto-generated", "<autogenerated"]`, `Contains(value: "generated_code", …)` on every `.editorconfig`, and `StartsWith(value: "#pragma warning disable", …)` `[VERIFIED: ResumeConstructor.Core.ArchitectureTests/Sources/SourceFileTests.cs:91-136]`.
**How to avoid:** add to `src/backend/resume-constructor-core/.editorconfig` one section `[ResumeConstructor.Core.DAL/Migrations/*.cs]` with `generated_code = true` and a comment that names record 0004; the build is then green with the files untouched `[VERIFIED: spike]`. Change the three tests so that they skip exactly that folder, allow `generated_code` only in that one section, and add a test that the folder holds only `^\d{14}_\w+\.cs$`, `^\d{14}_\w+\.Designer\.cs$` and one `\w+ModelSnapshot\.cs`. Update `docs/code-style.md` "Exemptions" and "Generated code".
**Warning signs:** a red `SourceFileTests` after any `migrations add`.

### Pitfall 2: A banned-API entry that does not resolve is silently ignored
**What goes wrong:** a typo in a documentation id bans nothing, and the build stays green `[VERIFIED: spike, an entry for a type that does not exist]`. Entries for EF Core are also ignored in projects without EF Core, so they can sit in the shared list.
**How to avoid:** use the fifteen ids in Code Examples, which were printed by Roslyn from the 10.0.16 assemblies. Prove at least one with a known-bad file: `migrationBuilder.Sql("select 1")` in the baseline gave `RS0030` even with `generated_code = true` on the folder `[VERIFIED: spike]`.
**Also:** `HasDefaultValueSql`, `HasComputedColumnSql`, `HasFilter` and `HasCheckConstraint` take SQL text too. They are not banned by the list above; the plan decides whether to add them `[ASSUMED: names]`.

### Pitfall 3: An abandoned migration lock hangs the next start
**What goes wrong:** EF Core 9 and later take a lock before migrating. On SQLite the lock is a row in `__EFMigrationsLock`; "If the application terminates unexpectedly … the lock row … may not be cleaned up. This prevents any subsequent migration from completing, because each attempt will wait indefinitely" `[CITED: learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations]`. The table exists in every migrated file `[VERIFIED: spike: tables `__EFMigrationsHistory`, `__EFMigrationsLock`]`.
**How to avoid:** README line for developers: stop the backend, delete the file. Playwright kills the backend hard, but each run has a new file. A test never reuses a file.
**Warning signs:** a start that hangs with no log line after "starting".

### Pitfall 4: The "one error line" is three lines of output
**What goes wrong:** besides DAL's line, the host writes `Hosting failed to start` with the exception, and the runtime prints the unhandled exception `[VERIFIED: spike]`.
**How to avoid:** word the proof as "exactly one entry of the DAL category, with `Path` equal to the full path". The exit code differs by operating system; assert only "not zero", and state in the plan that the exit code was seen once by hand.

### Pitfall 5: The published document carries code comments or machine facts
**What goes wrong:** with a bare `services.AddOpenApi()` the XML summaries of the DTO and the enum appeared as `description` in the document; with `AddOpenApi(configureOptions: <method group>)` they did not `[VERIFIED: spike; the cause was not found]`. A comment edit would then change the contract and fail the compare test.
**How to avoid:** set `schema.Description = null` in a schema transformer, so the result does not depend on the call shape; remove `servers`; set the title.

### Pitfall 6: `ProblemDetails` without `traceId` breaks the client
**What goes wrong:** `src/api/http-client.ts` imports the generated `ProblemDetails` schema, and the display state needs `traceId`. The raw schema has none `[VERIFIED: spike]`.
**How to avoid:** the schema transformer in Code Examples. orval then writes `traceId: zod.nullish(zod.string())` `[VERIFIED: spike]`.

### Pitfall 7: No browser on the developer machine
**What goes wrong:** `vitest run --project component` fails at once: "Executable doesn't exist at C:\Users\User\AppData\Local\ms-playwright\chromium_headless_shell-1248\…"; the folder `ms-playwright` does not exist `[VERIFIED: this machine]`.
**How to avoid:** the first frontend test task runs `corepack pnpm exec playwright install chromium` (or `corepack pnpm run browsers` for all three). It downloads to the user profile, outside the repository. Firefox and WebKit can be left to CI.

### Pitfall 8: The Windows limits of the tooling proofs
**What goes wrong:** `pnpm run check:static` stops at `test:tooling` or `generate:check` on Windows `[VERIFIED: docs/workflow/verification.md:55-60 "they create symbolic links, which need Developer Mode, and they start `pnpm` as a child process without a shell"]`. New proofs written with `proof-runner.ts` inherit this.
**How to avoid:** run the rule-tester test and the pure-function test of each new check locally by file; let CI run the proofs.

### Pitfall 9: Interpolation values are not type-checked
**What goes wrong:** `t("status.traceId")` without `{ traceId }` compiles, because a JSON import types every value as `string` `[VERIFIED: spike]`. The i18next docs describe the check for literal types only `[CITED: i18next.com/overview/typescript]`.
**How to avoid:** `check:translations` compares placeholders between languages; a component test renders each text that has a placeholder and asserts the value.

### Pitfall 10: The literal-text rule meets the existing tests
**What goes wrong:** rule F-21 says tests follow every production lint rule, and existing component tests hold literal JSX text, for example `<PageTitle>My resumes</PageTitle>` `[VERIFIED: src/shared/ui/page-title.test.tsx, read this session]`.
**How to avoid:** decide in the plan: scope the rule to non-test files and record the exemption in the matrix with its reason (the next free exemption id; FX-24 is unused), or rewrite the test texts. The first is less work and honest: a test fixture text is not read by a user.

### Pitfall 11: `public-dev` is still served by the dev server
**What goes wrong:** `publicDir: command === "serve" ? "public-dev" : false` `[VERIFIED: vite.config.ts:7]` serves the mock worker file in `pnpm dev` as well as in the component tests, while the new text of F-12 says mock code is loaded only by the component tests.
**How to avoid:** key the setting on the test run (Vitest sets `process.env.VITEST`, or use the `mode`) `[ASSUMED: which signal Vitest gives the config]`, and remove the `startMockWorker()` call from `src/app/main.tsx`.

### Pitfall 12: The product name and the language names are literal texts
**What goes wrong:** the header shows "Resume Constructor", and the select shows "English" and "Español"; written in JSX they fail the new rule.
**How to avoid:** keep them as data: the language names in the languages list of `shared/i18n`, the product name as a key with the same value in both languages or as an exported constant. `check:translations` does not require that two languages differ.

### Pitfall 13: `check-no-backend-calls` reads the contract
**What goes wrong:** the check fails on the text `/health` in `contract/` (CONTEXT, Integration Points). A document that described the monitoring route would fail it.
**How to avoid:** nothing to do today: `MapHealthChecks` is not described in the document `[VERIFIED: spike, `paths` holds only `/api/service-status`]`. Keep an assertion in the compare test that no path outside `/api/` is published.

### Pitfall 14: SQLite now, PostgreSQL later
- **Types:** SQLite cannot order or compare `DateTimeOffset`, `TimeSpan` and `ulong` in SQL; `decimal` works through functions EF Core registers `[CITED: learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations]`. The first stored value is in Phase 2 (deferred); this phase stores nothing.
- **Schema features:** the SQLite provider does not support schemas, sequences and database-generated concurrency tokens `[CITED: same page]`. Do not write code that depends on their absence or presence.
- **Migrations:** many operations are done by a table rebuild on SQLite, and "SQLite doesn't currently support generating idempotent migration scripts" `[CITED: learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying]`. The chain is replaced in Phase 33, so no SQLite migration is ever run on PostgreSQL.
- **Provider leak:** `Microsoft.Data.Sqlite` types appear in exactly two places: the provider class in DAL and `ResumeApiFactory`. An architecture test on `using Microsoft.Data.Sqlite` outside those two files is cheap `[ASSUMED: worth it]`.
- **Start-up migration:** the docs call it acceptable for "applications that prefer simple deployment" and list its costs for production `[CITED: same page]`; Phase 33 decides.
- **Concurrency:** one writer at a time; a second writer waits up to the default timeout of 30 s `[CITED: connection-strings page: "The default value is 30"]`. Parallel tests do not share a file, so they do not meet this.
- **Case and collation:** SQLite compares text by bytes unless told otherwise; PostgreSQL uses the database collation `[ASSUMED]`. Record 0003 lists this as an accepted gap.

## Code Examples

All backend examples below were built with the repository's analyzers as errors in the scratch copy `[VERIFIED: spike]`. Names, the setting key, event ids and ports are proposals inside the discretion areas, not values of the repository.

### DAL project file and registration

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

```csharp
public static IServiceCollection AddDal(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
{
    string configured = configuration[key: "Database:Path"] ?? throw new InvalidOperationException(…);
    var file = new DatabaseFile(fullPath: Path.GetFullPath(path: configured, basePath: contentRootPath));
    services.AddSingleton(implementationInstance: file);
    services.AddDbContextFactory<ResumeDbContext>(
            optionsAction: builder => DatabaseProvider.Configure(builder: builder, file: file));
    services.AddHostedService<DatabaseMigrator>();
    services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(name: "database", tags: ["critical"]);
    return services;
}
```

`Program.cs`: `builder.Services.AddDal(configuration: builder.Configuration, contentRootPath: builder.Environment.ContentRootPath);`. With `dotnet run` and in the test host the content root is the CompositionRoot folder, so the repository root is four levels up: `../../../../.local/data/resume-constructor.db`.

### The one place that names the provider, and the design-time factory

```csharp
internal static void Configure(DbContextOptionsBuilder builder, DatabaseFile file)
{
    var connection = new SqliteConnectionStringBuilder { DataSource = file.FullPath };
    builder.UseSqlite(connectionString: connection.ConnectionString);
}

internal sealed class DesignTimeContextFactory : IDesignTimeDbContextFactory<ResumeDbContext>
{
    public ResumeDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<ResumeDbContext>();
        DatabaseProvider.Configure(builder: builder, file: new DatabaseFile(fullPath: "design-time.db"));
        return new ResumeDbContext(options: builder.Options);
    }
}
```

The context is `internal sealed` with a public constructor that takes `DbContextOptions<ResumeDbContext>`. `migrations add` and `has-pending-model-changes` never open the file the factory names.

### The start-up step

```csharp
public async Task StartAsync(CancellationToken cancellationToken)
{
    try
    {
        Directory.CreateDirectory(path: Path.GetDirectoryName(path: _file.FullPath) ?? _file.FullPath);
        await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
                cancellationToken: cancellationToken);
        await context.Database.MigrateAsync(cancellationToken: cancellationToken);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException)
    {
        DalLog.DatabaseUnavailable(logger: _logger, exception: exception, path: _file.FullPath);
        throw;
    }
}
```

The log class follows `HostingLog`: `internal static partial class`, a constant event id, `[LoggerMessage(EventId = …, Level = LogLevel.Error, Message = "The database file {Path} cannot be made or opened")]`.

### The EF Core commands (from `src/backend/resume-constructor-core/`)

```sh
dotnet tool restore
dotnet ef migrations add Baseline --project ResumeConstructor.Core.DAL --startup-project ResumeConstructor.Core.DAL --output-dir Migrations --configuration Release
dotnet ef migrations has-pending-model-changes --project ResumeConstructor.Core.DAL --startup-project ResumeConstructor.Core.DAL --configuration Release
```

The second printed "No changes have been made to the model since the last migration." and exit code 0. The files are UTF-8 with a byte order mark and CRLF line ends; `.gitattributes` (`* text=auto eol=lf`) turns the line ends to LF at commit. The classes are in the namespace `ResumeConstructor.Core.DAL.Migrations`; the migration class is `public partial`, the snapshot is `partial` (internal).

### The `.editorconfig` section

```ini
# EF Core scaffolds the migration files; they are the only generated code that is committed (decision record 0004).
[ResumeConstructor.Core.DAL/Migrations/*.cs]
generated_code = true
```

### The raw SQL entries for the banned list (printed by Roslyn from the 10.0.16 assemblies)

```text
M:Microsoft.EntityFrameworkCore.Migrations.MigrationBuilder.Sql(System.String,System.Boolean)
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSql(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.FormattableString)
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlAsync(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.FormattableString,System.Threading.CancellationToken)
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlInterpolated(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.FormattableString)
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlInterpolatedAsync(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.FormattableString,System.Threading.CancellationToken)
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRaw(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.String,System.Object[])
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRaw(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.String,System.Collections.Generic.IEnumerable{System.Object})
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.String,System.Threading.CancellationToken)
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.String,System.Object[])
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.String,System.Collections.Generic.IEnumerable{System.Object},System.Threading.CancellationToken)
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.SqlQuery``1(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.FormattableString)
M:Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.SqlQueryRaw``1(Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade,System.String,System.Object[])
M:Microsoft.EntityFrameworkCore.RelationalQueryableExtensions.FromSql``1(Microsoft.EntityFrameworkCore.DbSet{``0},System.FormattableString)
M:Microsoft.EntityFrameworkCore.RelationalQueryableExtensions.FromSqlInterpolated``1(Microsoft.EntityFrameworkCore.DbSet{``0},System.FormattableString)
M:Microsoft.EntityFrameworkCore.RelationalQueryableExtensions.FromSqlRaw``1(Microsoft.EntityFrameworkCore.DbSet{``0},System.String,System.Object[])
```

Each line needs `;<reason>` after it, as in the existing lists. Only the first line was proved to fire.

### The test factory

```csharp
protected override void ConfigureWebHost(IWebHostBuilder builder)
{
    builder.UseEnvironment(environment: _environment);
    builder.UseSetting(
            key: "Database:Path",
            value: _databasePath ?? Path.Combine(path1: _databaseFolder, path2: $"{Guid.NewGuid():N}.db"));
    …
}

protected override void Dispose(bool disposing)
{
    base.Dispose(disposing: disposing);
    if (disposing)
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(path: _databaseFolder, recursive: true);
    }
}
```

`_databaseFolder` is `Directory.CreateTempSubdirectory(prefix: "…").FullName`, made in the constructor. The optional `databasePath` parameter is how the "cannot be made" test passes a path whose parent is a file.

### The document transformers

```csharp
internal static void Configure(OpenApiOptions options)
{
    options.AddDocumentTransformer(transformer: ShapeDocument);   // document.Servers = null; document.Info.Title = "…"
    options.AddSchemaTransformer(transformer: DescribeEnum);
    options.AddSchemaTransformer(transformer: DescribeProblem);
}

private static Task DescribeEnum(
        OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
{
    Type type = Nullable.GetUnderlyingType(nullableType: context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
    if (!type.IsEnum)
    {
        return Task.CompletedTask;
    }

    schema.Type = JsonSchemaType.String;
    schema.Enum =
    [
        .. type.GetFields(bindingAttr: BindingFlags.Public | BindingFlags.Static)
                .Where(predicate: field => Convert.ToInt64(value: field.GetRawConstantValue(), provider: null) != 0)
                .Select(selector: field => field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name)
                .OfType<string>()
                .Select(selector: name => (JsonNode)JsonValue.Create(value: name)),
    ];
    return Task.CompletedTask;
}

private static Task DescribeProblem(
        OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
{
    if (context.JsonTypeInfo.Type != typeof(ProblemDetails))
    {
        return Task.CompletedTask;
    }

    schema.Properties ??= new Dictionary<string, IOpenApiSchema>(comparer: StringComparer.Ordinal);
    schema.Properties[key: "traceId"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null };
    return Task.CompletedTask;
}
```

Usings: `Microsoft.AspNetCore.OpenApi`, `Microsoft.OpenApi`, `Microsoft.AspNetCore.Mvc`, `System.Text.Json.Nodes`, `System.Text.Json.Serialization`, `System.Reflection`. Result in the served document: `"ServiceReadiness": { "enum": ["Ready", "NotReady"], "type": "string" }`, and orval writes `zod.enum(["Ready", "NotReady"])`.

### Typed translation resources

```ts
// src/shared/i18n/resources.ts
import enCommon from "./locales/en/common.json";
import esCommon from "./locales/es/common.json";

export const languages = ["en", "es"] as const;
export type Language = (typeof languages)[number];
export const defaultNamespace = "common";
export const resources = {
  en: { common: enCommon },
  es: { common: esCommon },
} as const satisfies Record<Language, { common: typeof enCommon }>;
```

```ts
// src/shared/i18n/i18next.d.ts
import "i18next";
import type { defaultNamespace, resources } from "./resources";

declare module "i18next" {
  interface CustomTypeOptions {
    defaultNS: typeof defaultNamespace;
    resources: (typeof resources)["en"];
  }
}
```

Both files pass `tsc` under `tsconfig.app.json` and `tsconfig.test.json`, ESLint with zero warnings, and Prettier `[VERIFIED: spike, with 27.2.17/18.0.5 and with 27.2.10/18.0.3]`.

### The dev-server forward

```ts
// vite.config.ts, inside server
proxy: { "/api/": { target: process.env["<SETTING>"] ?? "http://localhost:5080" } },
```

`[CITED: vite.dev/config/server-options — "Any requests whose request path starts with that key will be proxied to the specified target"]`. Not run in this session.

## Change Inventory: rules, docs, tests and proofs that must follow

| File | What changes |
|------|--------------|
| `src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Sources/SourceFileTests.cs` | Three tests skip the DAL `Migrations/` folder or allow its one `.editorconfig` section; one new test on the content of that folder |
| `…/ArchitectureTests/Workflows/WorkflowTests.cs` | `_frontendPaths` (lines 207-214: `"src/frontend/user-app/**"`, `".github/workflows/frontend.yml"`, `".github/workflows/frontend-*.yml"`, `".github/actions/setup-frontend/**"`, `".github/actions/upload-results/**"`, `"src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Workflows/**"`) gains the solution folder, `global.json` and `.github/actions/setup-dotnet/**`; the solution folder then covers the last existing entry. New test: no workflow has `services:`, `container:` or a Docker command. `_frontendScripts` (lines 217-221) keeps `("frontend-e2e.yml", "run: pnpm run test:e2e --project=\"$BROWSER\"")` if the script name stays `[VERIFIED: WorkflowTests.cs:207-221]` |
| New architecture test | API, Application and the three Abstractions projects have no `Microsoft.EntityFrameworkCore*` entry in their project file or in their `packages.lock.json` |
| `…/ArchitectureTests/Projects/ProjectDocumentationTests.cs` | No code change; it fails until each new project has `docs/README.md` with Responsibility, Allowed dependencies and Rules `[VERIFIED: spike, the test failed for the undocumented DAL project]` |
| `.github/workflows/frontend.yml` | The path filter, in the order the test builds it |
| `.github/workflows/frontend-e2e.yml` | A `uses: ./.github/actions/setup-dotnet` step before "E2e tests" (today the steps are check out, `setup-frontend`, install the browser, tests, two uploads `[VERIFIED: frontend-e2e.yml:21-52]`) |
| `src/backend/resume-constructor-core/.editorconfig`, `build/BannedSymbols*.txt`, `build/README.md` | The Migrations section; the raw SQL entries and their home |
| `Directory.Packages.props`, `.config/dotnet-tools.json`, `ResumeConstructor.Core.slnx`, every changed `packages.lock.json` | Pins, the tool, four projects |
| `src/backend/docs/code-style.md` | "Exemptions" and "Generated code" (lines 122-138: "no source file of the solution has a generated-code name (`.g.cs`, `.g.i.cs`, `.designer.cs`, `.generated.cs`) or an `<auto-generated>` header, and no `.editorconfig` sets `generated_code` (`SourceFileTests`)") `[VERIFIED: code-style.md:133-138]` |
| `src/backend/docs/testing.md` | The section "When persistence arrives" (lines 62-73, "PostgreSQL runs in a container started once per test run with Testcontainers…") is rewritten for the SQLite harness; the coverage commands stay `[VERIFIED: testing.md:62-73]` |
| `src/backend/docs/code-architecture.md` | The layer graph text for the four new projects; the health checks section (lines 113-120: tags are now read) |
| `src/backend/docs/decisions/0002-tests-are-integration-tests.md` | A note that 0003 replaces its persistence paragraph and its Docker consequence; the `Status:` line stays |
| `src/backend/docs/decisions/0003-….md`, `0004-….md` | New; file name, one `Status:` line, Context, Decision, Consequences (`DecisionRecordTests`) |
| `src/backend/AGENTS.md` | Projects table, decision records list, the text of the `dotnet run` row |
| `docs/README` of CompositionRoot, API, API.Abstractions, IntegrationTests | Allowed dependencies for every new reference |
| `appsettings.json`, `Program.cs`, `ApiRegistration.cs`, `ApiRoutes.cs`, `JsonContract.cs`, `HealthResponseWriter` or its options | The setting; the registrations; the route, OpenAPI and tags; the route constant; strict numbers |
| `…/IntegrationTests/Infrastructure/ResumeApiFactory.cs` and the csproj | The file per host; the DAL reference |
| Root `README.md`, `docs/workflow/verification.md`, `docs/architecture/README.md` (contract paragraph, records list), a new `docs/architecture/decisions/0003-….md` | Fresh-checkout steps; the CI table and the frontend steps; the contract flow |
| `.gitignore` | The comment on `/.local/`; `*.db`, `*.db-shm`, `*.db-wal`, `*.sqlite*` |
| `src/frontend/user-app/docs/rules.md` | Texts of F-11 (line 256 heading "The generated client and worker are committed and current"), F-12 (265), F-13 (274), F-14 (283), F-35 (331); three new headings with `Enforcement:` lines `[VERIFIED: rules.md headings read this session]` |
| `src/frontend/user-app/docs/rule-matrix.md` | Rows F-11 to F-14 and F-35 (scope and proof cells name `contract/fake-api.json`, `src/features/sample/…`, `e2e/app.spec.ts`); the exemption row that mentions the mock worker in `main.tsx`; new rows, the next free ids being F-36, F-37, F-38; `pnpm run check:matrix` checks the format |
| `src/frontend/user-app/docs/README.md`, `docs/decisions/0001-frontend-stack.md` (a note), new `0002-….md`, `0003-….md` | `pnpm dev` now needs the backend; the commands list; the records list |
| `package.json` | Two dependencies; `check:translations` in `check:static`; a contract script |
| `vite.config.ts`, `vitest.config.ts`, `playwright.config.ts`, `orval.config.ts`, `eslint.config.ts`, `index.html` | Proxy and `publicDir`; `optimizeDeps`; two servers; the contract path and target names; two rule blocks; the title stays |
| `contract/fake-api.json` → `contract/<name>.json`; `src/api/generated/**` | Replaced by the served document; regenerated |
| `src/app/main.tsx`, `router.tsx`, `root-layout.tsx`, `app.test.tsx` | No mock worker; `/` is the start screen; the header; the test of the sample heading goes |
| `src/api/request-display-state.ts` (+ test), `sample-greeting-query.ts` (+ test), `index.ts`, `mock-scenarios.ts`, `generated-mocks.test.ts` | Kind and trace id only; the sample query goes; the mocks follow the new contract |
| `src/features/sample/**` | Removed; `use-abort-reask.ts` is worth moving to the new feature |
| `e2e/app.spec.ts` | Rewritten: no `?mock=` scenarios; ready from the real backend; switch, reload, Spanish |
| `tooling/eslint-rules/{create-rule.ts,index.ts}`, new rule and test, `tooling/check-translations.ts` and test, `tooling/proofs/*.test.ts`, `proofs/**`, `tooling/check-no-backend-calls.ts` if renamed | The two new checks and their proofs |
| `.planning/QUESTIONS.md` | The entries named in Open Questions |

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| Swashbuckle or NSwag for the document | `Microsoft.AspNetCore.OpenApi` with transformers | .NET 9; OpenAPI 3.1 by default in .NET 10 | No third-party generator |
| `using Microsoft.OpenApi.Models;` | `using Microsoft.OpenApi;` and `JsonSchemaType` flags | `Microsoft.OpenApi` 2.x with .NET 10 | Older samples do not compile `[VERIFIED: spike]` |
| `Migrate()` with no lock | A database-wide lock; on SQLite the `__EFMigrationsLock` table | EF Core 9 | Pitfall 3 |
| `Migrate()` ignoring a model change | Throws on `PendingModelChangesWarning` | EF Core 9 | A forgotten migration fails every start |
| i18next keys as plain strings | `CustomTypeOptions` with resources from JSON | i18next 21 and later | Wrong keys fail `tsc` |
| `react-i18next` copying `react` options into module defaults | Options stay on the instance; `Trans` re-renders by itself | 18.0.0 `[VERIFIED: CHANGELOG.md of the package]` | Use `createInstance()`, set options on it |

**Deprecated or outdated in the project's older research files:** PostgreSQL, Testcontainers and a reverse proxy from the first phase; a contract written at build time; `i18next-resources-to-backend`. ROADMAP.md, PROJECT.md, STATE.md and CONTEXT.md win.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | `JsonNode.DeepEquals` ignores the order of object members | Pattern 5 | The compare test fails on a reordered copy; fix: Prettier does not reorder, so the copy keeps the served order anyway |
| A2 | `failureStatus: HealthStatus.Degraded` on a registration turns a failing non-critical check into Degraded with 200 | Don't Hand-Roll | The tag behaviour needs code in the writer instead |
| A3 | `GetPendingMigrationsAsync` on a file that is not a database throws a `DbException` at request time | Pattern 3 | The status route answers 500 instead of "not ready"; a test finds it |
| A4 | `Directory.CreateDirectory` under a file throws `IOException` on Linux as on Windows | Pattern 2 | The CI run of the "cannot be made" test fails; widen the filter |
| A5 | `ClearAllPools()` from one disposing factory does not disturb hosts of other test classes | Pattern 4 | Rare test failures; observed clean in 52 parallel tests |
| A6 | Vitest gives the config a signal (`process.env.VITEST` or the mode) to tell a test run from `pnpm dev` | Pitfall 11 | `public-dev` stays served by the dev server; reword F-12 instead |
| A7 | `i18next` and `react-i18next` must be listed in `optimizeDeps.include` | Pattern 6 | A page reload in the first component test run; add them when it shows |
| A8 | `escapeValue: false` and no `Suspense` are right for bundled resources | Pattern 6 | Double-escaped text, or a suspended first render; a component test finds both |
| A9 | The MSW worker left in a developer's browser passes requests through | Runtime State Inventory | Mocked answers in `pnpm dev` until the worker is unregistered |
| A10 | The Playwright config's database path is taken from the main process only | Pattern 8 | None for correctness; a second file name is computed and unused |
| A11 | A cold local Release build fits in a 180 s start timeout | Pattern 8 | The first local e2e run times out; build once before |
| A12 | The changes between `i18next` 27.2.10 and 27.2.17 are patch-level fixes that this phase does not need | Package Legitimacy Audit | A fixed bug is missing; move the pin |
| A13 | The framework reference is acceptable in the Application project | Standard Stack | See Open Question 2 |
| A14 | The proxy snippet works as written; `changeOrigin` is not needed for `localhost` | Code Examples | A 4xx from the backend through the proxy; `AllowedHosts` is `*`, so unlikely |
| A15 | Spanish plural keys: CLDR gives Spanish a `many` form besides `one` and `other` | Pattern 7 | `check:translations` "same keys" would be wrong for plurals; no plural text is in this phase |

## Open Questions (RESOLVED)

Every question below is settled for this run, on 2026-12-30. The plans of the phase build the resolutions; the plan
named in each one holds the detail.

1. **Which versions of the two translation packages are pinned**
   - What we know: the latest versions are five days old and the gate flags them; versions older than 30 days exist and were probed.
   - What's unclear: whether the owner prefers the latest.
   - Recommendation: pin 27.2.10 and 18.0.3, add a `QUESTIONS.md` entry.
   - **RESOLVED:** `i18next` 27.2.10 and `react-i18next` 18.0.3 are pinned exactly: the newest versions older than 30 days. The latest ones are flagged only for being too new. No human checkpoint; the item is row 11 of `.planning/QUESTIONS.md`. Built by plan 01-02.

2. **How Application and DAL get `IServiceCollection`, `IHostedService` and health check types**
   - What we know: `<FrameworkReference Include="Microsoft.AspNetCore.App" />` works in DAL and adds no package `[VERIFIED: spike]`; the API project already uses it.
   - What's unclear: whether the layer rules want Application to see ASP.NET Core types at all. The alternative is a new pin, which the decisions forbid without a record.
   - Recommendation: the framework reference in both; say so in each project's `docs/README.md` and in the repository-wide record; add a `QUESTIONS.md` entry.
   - **RESOLVED:** `Application` and `DAL` use `<FrameworkReference Include="Microsoft.AspNetCore.App" />` and add no package for these types. Each project's `docs/README.md` (plan 01-04) and the repository-wide record (plan 01-15) say so; the item is row 12 of `.planning/QUESTIONS.md`. Built by plan 01-01.

3. **The e2e host environment**
   - What we know: Development and Production both start; the document is served in Development only.
   - Recommendation: Development, because criterion 1 proves the documented start.
   - **RESOLVED:** the backend that the e2e tests start runs in the Development environment. Built by plan 01-13.

4. **The scaffolded migration class is `public`**
   - What we know: the build and the architecture tests did not object `[VERIFIED: spike]`; the docs say an implementation project has one public type.
   - Recommendation: keep the file as scaffolded and state the exception in record 0004.
   - **RESOLVED:** the scaffolded migration class stays as scaffolded (`public`), and record 0004 states the exception. Scaffolded by plan 01-01; the record is written by plan 01-04.

5. **Does the literal-text rule cover test files** (Pitfall 10)
   - Recommendation: no, with a matrix exemption row.
   - **RESOLVED:** the rule covers production files only. Test files are exempt, with the matrix exemption row FX-33. Built by plan 01-14.

6. **Old e2e database files in the temp folder**
   - What we know: the backend is killed hard, so nothing deletes its file on Windows while it runs.
   - Recommendation: leave them; CI machines are thrown away, and a file is about 100 KB.
   - **RESOLVED:** old e2e database files in the temp folder are left alone. Built by plan 01-13.

Two more points were settled for this run, although they were not listed as questions:

7. **What "one error log line" means** (Pitfall 4)
   - **RESOLVED:** the proof asserts exactly one log entry of the DAL's category that holds the full path, and a non-zero exit code. Lines that the host and the runtime add are not counted. Built by plan 01-06.

8. **How descriptions are kept out of the OpenAPI document** (Pitfall 5)
   - **RESOLVED:** a schema transformer clears them. Built by plan 01-07.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | Backend build, tests, `dotnet ef` | ✓ | 10.0.404 (runtimes 10.0.15) | — |
| NuGet packages 10.0.16 on runtime 10.0.15 | The host and the tests | ✓ | runs `[VERIFIED: spike]` | — |
| nuget.org | Restore of the new packages | ✓ | reached this session | — |
| Node | Frontend | ✓ | 24.22.1, under `.local/tools/node/` | — |
| pnpm | Frontend | ✓ as `corepack pnpm`; plain `pnpm` is on PATH on this machine only since `corepack enable pnpm` was run in the local Node folder | 12.15.0 | Corrected: when this was measured a script started by pnpm could NOT call `pnpm` (plain `pnpm` was not on PATH inside a pnpm child); it can now only because of that one-time step on this machine. A command that must start on every machine calls the tool itself (`vite`, `orval`, `msw`), which pnpm finds in `node_modules/.bin`, or runs the steps of a script one by one with `corepack pnpm run <step>` |
| npm registry | The two packages | ✓ | installed in 6 s | — |
| Playwright browsers | Component tests, e2e | ✗ | — | `corepack pnpm exec playwright install chromium`; Firefox and WebKit in CI |
| Symbolic links, child `pnpm` without a shell | Some tooling proofs | ✗ on Windows | — | Run single test files; CI runs the proofs |
| Docker | Nothing | ✗ | — | Not needed; a workflow test keeps it so |
| `git` | `check:file-names`, `check:suppressions` | ✓ | — | — |

**Missing dependencies with no fallback:** none.

**Missing dependencies with fallback:** the Playwright browsers (download once, outside the repository); the Windows limits of the proofs (CI).

## Validation Architecture

### Test Framework

| Property | Value |
|----------|-------|
| Backend framework | xUnit v3 `[4.0.2]` on Microsoft.Testing.Platform, Shouldly `[4.3.0]`, `Microsoft.AspNetCore.Mvc.Testing [10.0.13]` |
| Backend config | `global.json` (test runner), `Directory.Packages.props` |
| Frontend framework | Vitest 5.0.5 (projects `tooling` and `component`, browser mode on Chromium), Playwright 1.64.1 (three engines) |
| Frontend config | `vitest.config.ts`, `playwright.config.ts` |
| Backend quick run | `dotnet test --project src/backend/resume-constructor-core/<TestProject> -c Release --filter-class "*<Class>"` |
| Backend full run | `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build` |
| Frontend quick run | `corepack pnpm exec vitest run --project component <path>` |
| Frontend full run | `corepack pnpm check`, then `corepack pnpm run test:e2e` |

The filters `--filter-class`, `--filter-method` and `--filter-not-class` with `*` work with this runner `[VERIFIED: spike]`.

### Narrowest command per area (while the phase is built)

Backend commands run from `src/backend/resume-constructor-core/`; frontend commands from `src/frontend/user-app/`.

| Area changed | Command |
|--------------|---------|
| Package pins, a new project | `dotnet restore ResumeConstructor.Core.slnx --force-evaluate` then `dotnet build <Project> -c Release --no-restore` |
| One production project | `dotnet build <Project> -c Release` (analyzers and banned lists are errors) |
| A migration | `dotnet ef migrations has-pending-model-changes --project ResumeConstructor.Core.DAL --startup-project ResumeConstructor.Core.DAL --configuration Release` |
| Status route, DAL, factory | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*<ServiceStatus or Database test class>"` |
| Health tags | `… --filter-class "*HealthEndpointTests"` |
| Contract copy | `… --filter-class "*<Contract test class>"` |
| Source rules | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*SourceFileTests"` |
| Project docs, references | `… --filter-class "*ProjectDocumentationTests"` |
| Workflows | `… --filter-class "*WorkflowTests"` |
| Markdown, records, links | `… --filter-class "*DecisionRecordTests"`, `"*MarkdownLinkTests"`, `"*AgentIndexTests"` |
| TypeScript | `corepack pnpm run typecheck` |
| Lint of changed files | `corepack pnpm exec eslint --max-warnings 0 <paths>` |
| A local ESLint rule | `corepack pnpm exec vitest run --project tooling tooling/eslint-rules/<rule>.test.ts` |
| The translation check | `corepack pnpm exec vitest run --project tooling tooling/check-translations.test.ts` and `corepack pnpm run check:translations` |
| A component or the i18n module | `corepack pnpm exec vitest run --project component <path>` (needs Chromium) |
| Generated client | `corepack pnpm run generate:api`, then `corepack pnpm run generate:worker` (the two steps of the script `generate`, run one by one so that no pnpm starts a pnpm), then `corepack pnpm run typecheck` |
| Docs of the app, the matrix | `corepack pnpm run format:check` and `corepack pnpm run check:matrix` |
| One e2e file | `corepack pnpm exec playwright test e2e/<file> --project=chromium` |

After a fix, run again only the command that failed, with `--filter-method "*<Method>"` or the test file.

### Phase Requirements → Test Map

| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| SC2-a | Status route answers 200 and `Ready` on a migrated file | integration | `dotnet test --project …IntegrationTests -c Release --filter-class "*ServiceStatus*"` | ❌ Wave 0 |
| SC2-b | `NotReady` after `IMigrator.MigrateAsync("0")`; up again gives `Ready` (covers `Down`) | integration | same class | ❌ Wave 0 |
| SC2-c | A path that cannot be made: the start throws; one DAL log entry with the full path; no path in any HTTP answer | integration | `--filter-class "*Database*"` | ❌ Wave 0 |
| SC2-d | `/health`: critical failing gives 503, non-critical failing gives 200 Degraded; body leaks nothing new | integration | `--filter-class "*HealthEndpointTests"` | ✅ extend |
| SC2-e | The start screen shows ready from the real backend | e2e | `corepack pnpm exec playwright test e2e/<file> --project=chromium` | ❌ Wave 0 (replaces `e2e/app.spec.ts`) |
| SC2-f | Checking, not ready, the four failure kinds, trace id, Try again | component (MSW) | `vitest run --project component src/features/<screen>` | ❌ Wave 0 |
| SC5-a | Each host has its own file; the folder is gone after dispose | integration | covered by every integration test; one explicit test in the factory's test class | ❌ Wave 0 |
| SC5-b | No workflow uses Docker or a service container; the path filter is pinned | architecture | `--filter-class "*WorkflowTests"` | ✅ extend |
| SC5-c | API, Application and Abstractions reference no EF Core package | architecture | new class or `ProjectDocumentationTests` | ❌ Wave 0 |
| SC5-d | `Migrations/` holds only scaffolded files; generated signs nowhere else | architecture | `--filter-class "*SourceFileTests"` | ✅ change |
| CONTRACT-a | The committed copy equals the served document as JSON values; no `servers`; no path outside `/api/`; no `Unknown` | integration | `--filter-class "*<Contract test>"` | ❌ Wave 0 |
| CONTRACT-b | Every generated mock passes its schema | component | `vitest run --project component src/api/generated-mocks.test.ts` | ✅ follows the contract |
| I18N-01-a | Detection: saved, then browser list, then English; unknown saved value ignored; storage failure tolerated | component (pure function) | `vitest run --project component src/shared/i18n` | ❌ Wave 0 |
| I18N-01-b | Switch applies at once; `lang` follows; the choice is written | component | same folder | ❌ Wave 0 |
| I18N-01-c | Switch, reload, still Spanish, on three engines | e2e | `corepack pnpm run test:e2e` | ❌ Wave 0 |
| I18N-01-d (SC4) | Literal text in JSX or a user-facing attribute fails lint; the clean control passes | tooling (rule tester + proof) | `vitest run --project tooling tooling/eslint-rules/<rule>.test.ts` | ❌ Wave 0 |
| I18N-01-e (SC4) | A missing file, key, empty text or placeholder fails `check:translations`; the clean control passes | tooling | `vitest run --project tooling tooling/check-translations.test.ts` | ❌ Wave 0 |
| I18N-01-f | An import of the library outside `shared/i18n` fails lint | tooling proof | the lint-rules proof file | ❌ Wave 0 |
| SC1 | The documented start works on a fresh checkout | CI e2e job (three engines) + one manual walk at the end | `corepack pnpm run test:e2e` | manual part justified: it is the README read by a person |
| SC3 | Same as I18N-01-c | e2e | — | — |

### Sampling Rate

- **Per task commit:** the narrowest command of the area, from the table above.
- **Per wave merge:** the test class or folder of every area the wave touched; never the full suite.
- **Phase gate (once, at the end):**
  1. `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode`
  2. `dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-restore`
  3. `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build`
  4. The coverage measure of `docs/testing.md` (90% lines, 80% branches of `+ResumeConstructor.Core.*;-*Tests`)
  5. `corepack pnpm install --frozen-lockfile`, `corepack pnpm check` (on Windows, the scripts of `check:static` one by one past the known proof failures), `corepack pnpm run test:e2e`
  6. The CI run of the pull request on Linux is the final word for the proofs and for Firefox and WebKit.

### Coverage notes for the gate

With only the 45 existing tests, the scratch copy measured 92.3% lines and 83.3% branches over four assemblies, with DAL at 77.9%: the migration class 75% (`Down` not run), the design-time factory 0%, the log class 0%, the migrator 83.3% (the catch not run) `[VERIFIED: spike]`. The tests SC2-b and SC2-c cover `Down`, the catch and the log. The design-time factory needs one test: create it, call `CreateDbContext([])`, assert `Database.HasPendingModelChanges()` is false `[ASSUMED: the method name]`. The model snapshot and `BuildTargetModel` are covered by `MigrateAsync` itself (100% and counted).

### Wave 0 Gaps

- [ ] Install Chromium for Playwright on the developer machine (Pitfall 7) — before any component or e2e task
- [ ] `ResumeApiFactory` with the file per host — before any test that starts a host with DAL
- [ ] The backend test classes of SC2-a to SC2-c, CONTRACT-a, SC5-c
- [ ] `src/shared/i18n/**` tests and a render helper with the provider
- [ ] `tooling/eslint-rules/<rule>.test.ts`, `tooling/check-translations.test.ts`, the proof entries and `proofs/**` samples
- [ ] The e2e file that replaces `e2e/app.spec.ts`
- [ ] No framework install: xUnit, Vitest and Playwright are already there

## Security Domain

### Applicable ASVS Categories (level 1)

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no | No account in this phase |
| V3 Session Management | no | No session |
| V4 Access Control | no | The status route is public by design and carries one enum |
| V5 Input Validation | yes | The route takes no input; the saved language is accepted only if it is in the languages list; responses are validated by the generated Zod schemas; no raw SQL (banned list) |
| V6 Cryptography | no | Nothing is encrypted or signed |
| V7 Error Handling and Logging | yes | Problem details with a trace id and no exception text; the file path only in the log; the status route answers 200 with an enum |
| V8 Data Protection | yes | The database file is under `.local/`, ignored by git, with the SQLite extensions ignored too |
| V12 Files | yes | The path comes from configuration, never from a request |
| V14 Configuration | yes | The API document is mapped in Development only (404 in Production `[VERIFIED: spike]`); exact pins and locked restores; no Docker |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| The status or health answer leaks the engine, the path or a migration name | Information disclosure | One enum in the DTO; `HealthResponseWriter` already hides descriptions and exceptions; tests assert the body |
| The API document reachable in production | Information disclosure | `MapOpenApi()` inside the Development check; a test for 404 in Production |
| SQL injection through raw SQL | Tampering | The fifteen banned symbols; EF Core queries only |
| Connection string injection through the path | Tampering | `SqliteConnectionStringBuilder` |
| Script injection through a translated text or an interpolated value | Tampering | React escapes text; no `dangerouslySetInnerHTML`; no `Trans` with HTML; the server's `title` and `detail` are never shown |
| A tampered `localStorage` value | Tampering | Accept only a value of the languages list; else detect |
| The dev proxy used to reach another host | Elevation of privilege | A fixed target from the developer's own setting; only `/api/`; dev server on `localhost` (Vite default host) |
| The database file committed by accident | Information disclosure | `.gitignore` for the folder and the extensions |
| A fresh, compromised package release | Tampering | Exact pins, frozen lockfile, install scripts off, versions older than 30 days for the two new packages |
| Two instances migrating at once | Denial of service | EF Core's lock; known abandoned-lock case documented (Pitfall 3); production step decided in Phase 33 |

## Project Constraints (from AGENTS.md and the indexed docs)

- Rules are enforced by tools: backend rules fail the build or the architecture tests; frontend rules fail `pnpm check`.
- Never weaken a check to make it pass. Fix the code, or record an exemption with its reason at the place the rule names: a `[SuppressMessage]` with a justification or a scoped `.editorconfig` section with a comment (backend); a matrix exemption row (frontend). No `#pragma warning disable`, no inline suppression.
- Repository docs are tool-neutral: they name no planning tool and no assistant, and they describe behaviour as rules for whoever does the work.
- Every change follows the git workflow: a feature branch, a pull request, the owner merges.
- Use "versions" (v1, v2), never the three-letter word for a first cut.
- Docs rules checked by tests: every relative link points at an existing file with the same casing; the import file beside each `AGENTS.md` stays the single line `@AGENTS.md`; an `AGENTS.md` uses plain links; every doc is reached from the root `AGENTS.md`; a decision record is `NNNN-short-name.md` in a `decisions/` folder with a `Status:` line and the sections Context, Decision and Consequences.
- Backend: central package management with exact pins; lock files and locked restore in CI; warnings are errors; named arguments; lines of 120 characters or fewer; explicit types instead of `var` where the rule asks; one public registration type per implementation project; only CompositionRoot and the tests reference implementation projects; transitive project references are off; no `IServiceProvider` outside CompositionRoot; DTOs and enums follow `ContractTypeTests`; tests go through the real host, are named `Method_State_Expected`, use Shouldly, and never change process environment variables; coverage gate 90% lines and 80% branches.
- Frontend: exact versions for direct dependencies; frozen lockfile; install scripts off; kebab-case files; named exports with TSDoc; modules imported through `index.ts`; layers checked by `eslint-plugin-boundaries`; every rule has a matrix row and a proof; a rule is never set to off or warn.
- The phase adds no dependency beyond those named in the decisions; another one needs a record with its reason and an entry in `QUESTIONS.md`.

## Sources

### Primary (HIGH confidence)
- The scratch copies built and run in this session: the backend solution with a DAL project, a baseline migration, the status route, OpenAPI and probes; the app with both translation packages; orval on the served document.
- nuget.org flat-container index and nuspec files of the five .NET packages; npm registry metadata of `i18next`, `react-i18next`, `html-parse-stringify`.
- Repository files read in this session, cited with their lines above.
- https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying — runtime migration, locking, pending model changes, `EnsureCreated`.
- https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations — types, migrations, the lock table.
- https://learn.microsoft.com/en-us/ef/core/get-started/overview/install — package and tool names, version matching.
- https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/connection-strings — pooling, `ClearAllPools`, the builder, the default timeout.
- https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0 — version 3.1, the route, Development mapping.
- https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0 — transformers and their order.

### Secondary (MEDIUM confidence)
- https://playwright.dev/docs/test-webserver — the `webServer` options (read through a summarizing fetch).
- https://vite.dev/config/server-options — `server.proxy`, `strictPort`, `host` (same).
- https://www.i18next.com/overview/typescript — `CustomTypeOptions` (same).
- `CHANGELOG.md` inside the installed `react-i18next` package.

### Tertiary (LOW confidence)
- The items of the Assumptions Log.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH for the .NET packages (restored, built, run); MEDIUM for the npm versions (the gate's flag, the pin choice is open).
- Architecture: HIGH for the backend and the contract flow (run); MEDIUM for the frontend module and the Playwright configuration (typed and linted, not run in a browser).
- Pitfalls: HIGH for 1 to 9 (observed); MEDIUM for 10 to 14.

**Research date:** 2026-12-30
**Valid until:** 2027-01-13 for the npm versions (they move weekly); 2027-01-29 for the rest.
