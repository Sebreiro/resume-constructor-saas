# Phase 1: Local run and interface languages - Context

**Gathered:** 2026-12-30
**Status:** Ready for planning

<domain>
## Phase Boundary

This phase delivers the local run that every phase up to Phase 32 is built and proved on, and the two interface languages (requirement I18N-01).

- A developer follows the documented steps on a fresh checkout, starts the backend and the web app directly, and opens the app at one local address. No step needs Docker, a container or a database server.
- The first screen asks the real backend. The backend reads the real SQLite database file through EF Core. When the backend cannot make or open the file, it says so and names the file.
- The screen is in English and in Spanish. The user switches the language on the first screen, and the choice is kept after a reload.
- A check fails when a screen text is outside the translation files, and when a text is missing in one language.
- The backend's tests that need a database run on SQLite through EF Core, each on a clean database, on the developer's machine and in CI. New decision records replace what the docs say about PostgreSQL in a container.

Not in this phase: accounts, stored user data, any product table, e-mails, the built app served under a security policy, PostgreSQL and Docker.

The owner answers no question during this run. The run settled every grey area below by itself. A point that is hard to reverse, or that only the owner can give or confirm, is also listed in `.planning/QUESTIONS.md`.

</domain>

<decisions>
## Implementation Decisions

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

### Claude's Discretion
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

</decisions>

<code_context>
## Existing Code Insights

### Reusable Assets
- `ResumeApiFactory` (`IntegrationTests/Infrastructure/`): the one test host. It takes an environment and test services, and passes settings with `UseSetting`. The captured log beside it can prove a log line.
- `ApiRegistration.AddApi` and `UseApi`, `ApiRoutes`, `JsonContract.Configure` and `HealthResponseWriter`: the HTTP layer that the new route joins. The health answer already hides descriptions, exceptions and tags.
- `HostingLog`: the pattern for source-generated log messages with fixed event ids.
- `Directory.Packages.props` (exact pins), `.config/dotnet-tools.json` (local tools) and `build/BannedSymbols*.txt` (ban lists).
- Frontend `shared/ui`: `Button` (filled, tonal, outlined; sizes), `PrimaryButton` and `PageTitle`. There is no select, no menu and no header component yet.
- `RootLayout` (`src/app/root-layout.tsx`): the `main` landmark and the 1120 px page box. The design tokens are custom properties in `src/app/global.css`.
- The api module: `transport.ts` (ky), `http-client.ts` (the orval mutator with Zod validation), `errors.ts` (four typed errors) and `request-display-state.ts` (the one display mapper).
- `e2e/fixtures.ts`: the guarded Playwright `test` that fails on a request to another origin.
- `tooling/eslint-rules/` (`create-rule.ts` and three local rules with rule-tester tests), `tooling/proof-runner.ts` with `proofs/` (known-bad samples and clean controls), and `tooling/rule-matrix.ts` (the matrix check).
- The CI composite actions: `setup-dotnet` (SDK from `global.json`, locked restore, Release build), `setup-frontend`, `coverage-gate` and `upload-results`.

### Established Patterns
- Backend layers: an implementation project has one public type, its registration class with `AddXxx`; everything else is internal. An `.Abstractions` project holds interfaces, DTOs, enums and constants only. Only CompositionRoot and the test projects reference an implementation project.
- Each project has `docs/README.md` with Responsibility, Allowed dependencies and Rules. `ProjectDocumentationTests` compares the project file with that list, and every project file is in the solution file.
- HTTP contract: a response DTO is named `*ResponseDto`, is sealed, and has private setters and one constructor. A contract enum starts with `Unknown = 0`, which is never sent, and pins every wire name. Routes are constants of `ApiRoutes`.
- An options class has private setters and is bound with `BindNonPublicProperties`. A setting has one home: `appsettings.json`, or an environment variable.
- Log messages are source-generated with `[LoggerMessage]`. Errors are problem details with no exception text. Time comes from an injected `TimeProvider`.
- Backend tests go through the real host, are named `Method_State_Expected` and assert with Shouldly. Classes run in parallel. A test never changes the environment variables of the process. The coverage gate is 90% of lines and 80% of branches.
- Frontend layers: app shell, features, shared and api. `eslint-plugin-boundaries` checks the imports, and a module is imported through its `index.ts`. Files are kebab-case, exports are named, and every export has TSDoc.
- Every frontend rule has a row in `docs/rule-matrix.md` with its mechanism and its proof: a known-bad sample that fails and a clean control that passes. There is no inline suppression. Direct dependencies have exact versions.
- Component tests sit beside their file and run in Vitest browser mode with MSW. Whole-app tests sit in `e2e/` and run on Chromium, Firefox and WebKit.
- A decision record is `NNNN-short-name.md` with one `Status:` line and the sections Context, Decision and Consequences. A record is not rewritten; a new one supersedes it. Every doc is reached by links from the root `AGENTS.md`. The architecture tests check all of this.

### Integration Points
- `Program.cs` of CompositionRoot calls each layer's registration in order: the new layers add theirs. `appsettings.json` gets the database setting. The launch profile keeps `http://localhost:5080`.
- `ApiRegistration.UseApi` maps the new route and, in Development, the OpenAPI document. `ApiRoutes` gets the route constant, and `API.Abstractions` gets the response DTO and its enum.
- `ResumeApiFactory` gives every host its own database file. Existing tests start hosts in Development and in Production with no settings, and one test expects `404` for the path `/api`.
- `SourceFileTests` (the signs of generated code), `WorkflowTests` (the pinned path filter and scripts), `ProjectDocumentationTests` (the new READMEs), the solution file and the lock files.
- `vite.config.ts` has no forward rule yet. `src/app/main.tsx` starts the mock worker in development: that call goes. `src/app/router.tsx` maps `/` to the sample screen. `index.html` has `lang="en"`.
- `orval.config.ts` reads `contract/fake-api.json`. `src/api/http-client.ts` imports the generated `ProblemDetails` schema, so the published contract keeps a schema of that name with the trace id.
- `src/api/request-display-state.ts` holds English messages and shows the server's `title`. `src/features/sample/` holds literal English texts. Both go.
- `playwright.config.ts` starts one server (`pnpm dev`) and reuses a running one outside CI. `e2e/app.spec.ts` uses the mock scenarios `?mock=loading` and `?mock=failed`.
- `tooling/check-no-backend-calls.ts` fails on the text `/health` in `src/`, `e2e/`, `contract/`, `index.html` and the top-level `*.config.ts` files.
- `.github/workflows/frontend-e2e.yml` has no .NET step. The `frontend` workflow has a path filter; the `backend` workflow runs on every pull request.
- Docs that describe today's state and must follow: the root `README.md`, `docs/architecture/README.md` (the contract paragraph), `docs/workflow/verification.md`, the backend's `code-architecture.md` (layer graph text, health checks), `code-style.md` (generated code) and `testing.md`, the frontend's `docs/README.md`, `rules.md` and `rule-matrix.md`, and the comment on `/.local/` in `.gitignore`.

</code_context>

<specifics>
## Specific Ideas

- Tests while the phase is built: run only the tests of what changed, never the full suite. The full test suite runs once, at the end of the phase. After a fix, run again only the tests that failed.
- The phase is built and proved on a local run with no Docker, no container and no database server.
- Use "versions" (v1, v2), never "MVP", in every text. Repository docs name no AI tool or agent.
- The published API document is the same on every machine: it holds no server address. It leaves the monitoring route out. It does not offer `Unknown` as a value of an enum.
- EF Core refuses to migrate when the model has a change that no migration holds. Keep that: a forgotten migration then fails at every start and in every test host.
- On Windows a SQLite file stays locked while a pooled connection is open. A test closes the pool before it deletes or replaces its file.
- `docs/workflow/verification.md` says that some frontend tooling proofs fail on Windows (symlinks, a child `pnpm` without a shell). Those failures are known and are not caused by this phase.
- The older research files plan PostgreSQL, Testcontainers and a reverse proxy from the first phase, and a contract written at build time. ROADMAP.md, PROJECT.md and STATE.md win over them.
- The package versions that the research names (EF Core, `Microsoft.AspNetCore.OpenApi`, `i18next`, `react-i18next`) are checked again when the phase is planned, and then pinned exactly.
- The phase adds no dependency beyond those named in the decisions. If the plan finds that it needs another one, the plan records it with its reason, and it is listed in QUESTIONS.md.

</specifics>

<deferred>
## Deferred Ideas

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

</deferred>
