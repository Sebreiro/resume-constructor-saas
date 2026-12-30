# Phase 1: Local run and interface languages - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-12-30
**Phase:** 01-local-run-and-interface-languages
**Areas discussed:** Local run, Database access layer, First screen, Interface languages, Tests and CI, Rules that change and the UI foundation

No question was put to the owner. The owner started an autonomous run and answers no question during it. Every question was classified first, and then decided by the run:

- A hard-to-reverse question and a product or preference question got the safest default. Their tables below show the options, and "decided by the run default" marks the choice.
- A reversible technical question was decided at once. These are the `[auto]` lines under "Decided autonomously". The table "Other options weighed" in an area keeps the options that those decisions turned down.

The safest default was, in this order: what PROJECT.md, ROADMAP.md, STATE.md and the repository docs already say; the conventional, well-supported choice; the choice that is easiest to change later; the smallest scope that meets the success criteria.

---

## Local run

### Which shape do the API addresses have? (hard to reverse: costly)

| Option | Description | Selected |
|--------|-------------|----------|
| `/api/<resource>`, no version segment | The web app and the backend ship together, so no client needs an old version. A later version can be added as a new prefix beside these routes. 'v1' in this repository means a version of the product. | ✓ |
| `/api/v1/<resource>` | Room for a second API version from the first day. Every address is longer, and 'v1' reads like the product version. | |
| No prefix: `/<resource>` | The shortest addresses. The dev server and the later proxy cannot tell an API call from a page of the app. | |

**User's choice:** `/api/<resource>`, no version segment — decided by the run default
**Notes:** The research already puts the API under `/api` on one origin (STACK choice 16), and the frontend's fake contract uses `/api/` with kebab-case. The first route is `GET /api/service-status`. `/health` stays outside `/api`: frontend rule F-13 keeps the app away from it.

### Other options weighed

| Question | Option turned down | Why |
|----------|--------------------|-----|
| One local address | The backend serves the built app from its own port | No hot reload, a build before every run, and not the shape of production. |
| One local address | A local reverse proxy in front of both programs | One more program to install; the dev server can forward by itself. |
| One local address | Two addresses with CORS | It is not one address, and the session cookie of Phase 2 would need extra rules. |
| Starting | One script that starts both programs | A new tool to keep working on Windows and Linux; two commands are enough. |
| Ports | New ports | 5080 and 5173 are already in the launch profile, the Vite config and the docs. |

---

## Database access layer

### How is the schema made? (hard to reverse: costly)

| Option | Description | Selected |
|--------|-------------|----------|
| EF Core migrations, committed, from this phase; the first is an empty baseline | The roadmap plans migrations for SQLite. The whole path (scaffold, apply at start, test, show on the first screen) is proved now with nothing in it, and Phase 2 only adds tables. It needs the exemption for generated files in this phase. | ✓ |
| `EnsureCreated` now, migrations from the first table in Phase 2 | Smaller now. A database made by `EnsureCreated` cannot be migrated later, so it is made again. The rule change for generated files lands inside the accounts phase. | |
| `Migrate()` wired, but no migration until the first table | No generated file yet. With an empty chain the status cannot tell a prepared database from an empty file, so the first screen proves only that a file opens. | |

**User's choice:** EF Core migrations from this phase, with an empty baseline — decided by the run default
**Notes:** 'No pending migration' is a readiness test that keeps working in every later phase. Phase 33 replaces the whole chain with a new one for PostgreSQL, as the roadmap says.

### Which new backend dependencies? (hard to reverse: costly)

| Option | Description | Selected |
|--------|-------------|----------|
| EF Core 10, its SQLite provider and design-time package, and `dotnet-ef` as a pinned local tool | The roadmap sets EF Core and SQLite. The tool scaffolds each migration and keeps the model snapshot. | ✓ |
| The same packages, migrations written by hand, no tool | One tool less. The model snapshot is kept by hand, and a mistake in it shows only in the next migration. | |

**User's choice:** The packages and the pinned local tool — decided by the run default
**Notes:** The versions are checked when the phase is planned and pinned exactly, as `Directory.Packages.props` requires.

### Other options weighed

| Question | Option turned down | Why |
|----------|--------------------|-----|
| Projects | A `Domain` project now | No domain type exists. Record 0001 says a project is created by the first feature that needs it. |
| Projects | A route that reads the database without the Application layer | The layer rules forbid API to reference DAL. |
| Place of the file | A folder inside the host project | A new ignore rule, and a data file among the source files. |
| Place of the file | The user's application-data folder | Hidden from the developer, and shared by every checkout and worktree. |
| Applying migrations | A separate documented command | One more step to forget after every pull. The criterion allows 'by the first start'. |
| Applying migrations | At start, but only in Development | Test hosts in Production would need a second way. Phase 33 decides the step for production. |
| A file that cannot be opened | Start anyway and answer 'not ready' | The developer can miss the log line, and a host with no database serves nothing. |
| Staying free of one database | Review only | In this repository a rule is a tool setting with a test. |

---

## First screen

### What does the first screen show? (product)

| Option | Description | Selected |
|--------|-------------|----------|
| A start screen: the product name, one sentence, the language switcher and one status line | A screen a user could meet, and the smallest one that carries both proofs: the real chain and the two languages. | ✓ |
| A technical status page only | It proves the chain. It is not a first screen of a product, and Phase 2 would throw all of it away. | |
| Sign-in and sign-up forms without function | It looks like the product. The controls are dead, and the forms belong to Phase 2. | |

**User's choice:** The start screen — decided by the run default
**Notes:** The owner has given no product design, so the content and the look are placeholders. Listed in QUESTIONS.md.

### What does the screen read from the database? (product)

| Option | Description | Selected |
|--------|-------------|----------|
| The state of the database itself: the file opens and every committed migration is applied | A real read through EF Core of a real table that the product wrote, the migration history. Nothing is invented. | ✓ |
| A row of a small invented table (a greeting, a visit counter) | A real row. Nobody asked for the data, and a later phase must remove the table with a migration. | |
| The list of interface languages, stored in the database | Real, and useful on this screen. It contradicts I18N-02: a language is added by files only. | |
| The monitoring route `/health` | It already exists. Frontend rule F-13 forbids the app to call it, and that rule is not weakened. | |

**User's choice:** The state of the database itself — decided by the run default
**Notes:** The answer is one status enum. The file name and the reason go to the log, never to the browser. The states on screen are: checking, ready, not ready and request failed.

### Who writes the first texts? (product)

| Option | Description | Selected |
|--------|-------------|----------|
| Short drafts written in this phase, in both languages | The phase needs texts to prove the languages. They are few and cheap to change. | ✓ |
| Keys shown as text until the owner writes the texts | Nothing to review later. The screen would read as neither English nor Spanish, so criterion 3 could not be seen. | |

**User's choice:** Drafts written in this phase — decided by the run default
**Notes:** The product name 'Resume Constructor' is not translated. Listed in QUESTIONS.md with the Spanish variant.

---

## Interface languages

### Which translation library? (hard to reverse: costly)

| Option | Description | Selected |
|--------|-------------|----------|
| `i18next` with `react-i18next` | The research's choice: JSON files per language and namespace, plural rules from the platform, typed keys, no build plugin. | ✓ |
| Lingui | It extracts texts by itself. It needs a compile-time macro plugin in the Vite toolchain; the research turns it down. | |
| `react-intl` | It works, with ICU messages. No namespaces and no lazy loading out of the box. | |
| No library: a typed dictionary and a React context | No dependency. Plurals, placeholders and loading are written and kept by hand. | |

**User's choice:** `i18next` with `react-i18next` — decided by the run default
**Notes:** Only the `shared/i18n` module imports the library, so a later change of library touches one module and the files. No loader package is added now.

### Is the language part of the address? (hard to reverse: costly)

| Option | Description | Selected |
|--------|-------------|----------|
| No: the choice is kept in the browser | Every route stays as it is. Nothing in the roadmap asks for one page per language. | ✓ |
| A path prefix, such as `/es/` | One address per language, which public pages and search engines like. Every route and every link carries it. | |
| A query parameter | A link can carry the language. Every link must pass it on. | |

**User's choice:** Not part of the address — decided by the run default
**Notes:** The choice is kept in `localStorage`. The account takes it over in Phase 2.

### Who holds the texts that come from the server? (hard to reverse: costly)

| Option | Description | Selected |
|--------|-------------|----------|
| The server sends codes and values; the web app holds the texts; e-mails are the server's own translation files | Each kind of text has one place (research, ARCHITECTURE pattern 8). Phase 12 of the roadmap names the same split. | ✓ |
| The server translates its messages by the `Accept-Language` header | The web app shows what it gets. The texts of one screen then live in two places, and the server must know the interface language on every call. | |
| English sentences from the server, shown as they are | No work now. It breaks 'every text a user reads comes from translation files'. | |

**User's choice:** Codes and values from the server, texts in the web app — decided by the run default
**Notes:** The `title` and the `detail` of a problem are never shown on a screen. The shape of an error code waits for the first form in Phase 2.

### How is the language found and switched? (product)

| Option | Description | Selected |
|--------|-------------|----------|
| The saved choice, then the browser's languages, then English; a labelled native select in the page header | A Spanish reader meets Spanish at once. The native select needs no new library, works with a keyboard and a screen reader, and grows when a language is added. | ✓ |
| Always English until the user switches | The simplest. A Spanish reader meets an English first screen. | |
| Two buttons, 'English' and 'Español' | Both choices are visible at once. It does not grow when Phase 12 adds a language. | |
| A custom menu | It can look better. It needs a component library or hand-built keyboard handling, and that choice waits for Phase 2. | |

**User's choice:** Saved choice, browser languages, English; a native select in the header — decided by the run default
**Notes:** Each language is listed by its own name. A change applies at once, and the `lang` attribute of the page follows it.

### Which Spanish? (product)

| Option | Description | Selected |
|--------|-------------|----------|
| One neutral variant under `es`, with the informal 'tú' | One set of files serves Spain and Latin America. 'tú' is the usual voice of consumer web apps. | ✓ |
| Spain (`es-ES`) | Exact for one market. Its words and forms read as foreign elsewhere. | |
| Latin America (`es-419`) | Exact for the larger group of readers. Fewer tools know this code. | |
| The formal 'usted' | Safer in formal settings. It reads distant in a consumer product. | |

**User's choice:** Neutral `es` with 'tú' — decided by the run default
**Notes:** STATE.md lists the variant as open. The texts of this phase are few, so a change is cheap now and grows with every screen. Listed in QUESTIONS.md.

### Other options weighed

| Question | Option turned down | Why |
|----------|--------------------|-----|
| File layout | Translation files beside each feature | Adding a language would touch every feature folder. One folder per language keeps I18N-02 a matter of files. |
| Loading | Load each language on demand now | An asynchronous first paint for a handful of texts. |
| Text outside the files | The `no-literal-string` rule of `eslint-plugin-i18next` | A new dev dependency. The repository already writes its own lint rules with tests and proofs. |
| Missing text | Only the typed keys of TypeScript | They prove that a key exists in English, not in Spanish. |
| Keeping the choice | A cookie | The server does not need the language before accounts exist. |

---

## Tests and CI

### What do the dev server and the e2e tests talk to? (preference)

| Option | Description | Selected |
|--------|-------------|----------|
| The real backend for both; the mock worker only in the component tests | Criterion 2 says 'not to a mock'. One mode: what the developer sees is what the e2e tests prove. | ✓ |
| The real backend, plus a mocked dev mode on request | Screen work without the backend. A second mode to keep working, and a screen could be shown working on mocks. | |
| Mocks in the dev server, the real backend only in e2e | The dev server needs no backend, as today. The developer does not see the real chain while working. | |

**User's choice:** The real backend for both — decided by the run default
**Notes:** This replaces a sentence of the frontend's record 0001, so a new frontend record states it. The backend starts with one command and needs nothing installed but the .NET SDK. Listed in QUESTIONS.md.

### What replaces 'PostgreSQL in a container' in record 0002 and in the testing doc? (set by the roadmap)

| Option | Description | Selected |
|--------|-------------|----------|
| A new backend record 0003: SQLite files through EF Core, a new database for each test host, no container; the tests move to PostgreSQL in Phase 33 | The roadmap asks for this record. Record 0002 keeps its status and gets a note. | ✓ |
| Rewrite record 0002 in place | One record less. The documentation rules say that a record is not rewritten when the decision changes. | |

**User's choice:** A new record 0003 — decided by the run default
**Notes:** The record names the accepted gap: two writers at the same moment, how PostgreSQL compares text, and its date and number types cannot be shown on SQLite.

### Other options weighed

| Question | Option turned down | Why |
|----------|--------------------|-----|
| Clean database | One template file migrated once and copied for each test class | Faster with many migrations. Not needed yet, and it can replace the migration per host later. |
| Clean database | SQLite in memory | No file, so making and opening the file is not proved, and the data lives only while one connection is open. |
| Clean database | The EF Core in-memory provider | It is not a relational database. Record 0002 already refuses substitutes. |
| Clean database | One shared file for the whole run | Tests would see each other's data, and classes could not run in parallel. |
| e2e | Reuse the developer's running servers | The tests would run on the developer's database. From Phase 2 on they would leave accounts there. |
| e2e | Answer the API with Playwright routes | That is a mock. It breaks criterion 2. |
| CI | Run the backend tests on PostgreSQL as an early warning | It needs a container or a database server. Criterion 5 says no check needs Docker. It stays open in STATE.md. |

---

## Rules that change and the UI foundation

### How do EF Core's migration files live with the check on generated code? (the owner's rule)

| Option | Description | Selected |
|--------|-------------|----------|
| A narrow exemption: only the `Migrations/` folder of DAL, only the three kinds of file EF Core scaffolds; the test fails on anything else there | The files stay as the tool writes them, so the next scaffold fits. The rule keeps its purpose: hand-written code never looks generated. | ✓ |
| Rewrite every scaffolded file by hand until it passes every rule | No exemption. Every migration becomes hand work, and the tool writes the model snapshot again at the next migration. | |
| A custom code generator for EF Core that writes rule-clean files | No exemption. A fragile extension that must follow every EF Core release. | |
| No migrations: make the schema at start | No generated file. Against the roadmap, and no way to change a schema later. | |

**User's choice:** The narrow exemption — decided by the run default
**Notes:** The hard rule of the repository says: never weaken a check; record an exemption with its reason where the rule names it. So the rule text, the test and a new backend record (0004) change together, in the open. Listed in QUESTIONS.md for the owner to confirm.

### Which generator publishes the API document? (hard to reverse: costly)

| Option | Description | Selected |
|--------|-------------|----------|
| `Microsoft.AspNetCore.OpenApi`, the built-in generator of .NET | Part of .NET 10. It writes OpenAPI 3.1, and the research names it. | ✓ |
| Swashbuckle | Well known. The research says that the built-in generator replaced it for this job. | |
| NSwag | It can also generate clients. The research says the same of it, and orval already generates the client. | |

**User's choice:** The built-in generator — decided by the run default
**Notes:** It is a new dependency of the backend, pinned exactly. The document is served at run time, in Development only, and the build writes no file; the `[auto]` line on the contract flow says how the copy is kept.

### What does the first screen need from the UI foundation? (UX)

| Option | Description | Selected |
|--------|-------------|----------|
| Keep CSS Modules, the tokens and `shared/ui`; add a page header and a native select | The smallest set for one screen. Nothing new to pin. | ✓ |
| Add `react-aria-components` now | The research wants it from the first real screen. This screen has one select; the library is chosen with the first forms in Phase 2, in its own record. | |
| A full component library with its own styles | Fast screens. Against record 0001, which sets CSS Modules. | |

**User's choice:** Keep the foundation, add a header and a native select — decided by the run default
**Notes:** The tokens are placeholders from the source app. The owner has given no product design. Listed in QUESTIONS.md.

### The other rule changes

Each of these follows from a decision above, so no option was weighed for it. CONTEXT.md says for each one which rule changes, why, and what replaces it.

| Rule | What changes |
|------|--------------|
| Frontend F-13 | 'Every API call there is answered by the mock' becomes 'goes to the real backend through the app's own origin'. The check on the monitoring route and the foreign-origin guard stay. |
| Frontend F-11 | The client is generated from the committed copy of the contract that the backend publishes. A backend integration test compares the copy with the served document. |
| Frontend F-12 | The check stays. The text says that mock code is loaded only by the component tests. |
| Frontend F-14 | The display mapper returns a kind and the trace id, and no text. |
| Frontend F-35 and `WorkflowTests` | The path filter of the `frontend` workflow adds the backend solution folder, `global.json` and the `setup-dotnet` action. |
| New frontend rules | Every text a user reads comes from the translation files. Every language has every text. Only `shared/i18n` imports the translation library. |

### Other options weighed

| Question | Option turned down | Why |
|----------|--------------------|-----|
| Contract flow | The document written at build time by `Microsoft.Extensions.ApiDescription.Server` (research, STACK choice 15) | The build would start the app's entry point each time. Start-up could then never touch the database, and every later background worker would need a guard. The file would also need a Prettier exemption and a new CI step. |
| Contract flow | A contract typed by hand in the frontend | It is how the fake contract worked. Nothing compares it with the backend. |
| F-13 | Keep 'answered by the mock' and mock the API in e2e | It breaks criterion 2. |
| F-14 | Keep the English messages in the mapper | It breaks 'every text a user reads comes from translation files'. |
| F-35 | Leave the path filter as it is | A backend change could break the e2e tests without running them. |

---

## Decided autonomously

[auto] [Local run] — Q: "How does a developer get one local address from two programs?" → Selected: "The dev server of the web app on http://localhost:5173 forwards /api to the backend on http://localhost:5080, and the developer opens http://localhost:5173" (reversible technical — decided autonomously: only the dev server's config and the documented steps name it)

[auto] [Local run] — Q: "How is the product started?" → Selected: "Two documented commands in two terminals: dotnet run for the CompositionRoot project, and pnpm dev in the app folder; no start script and no new tool" (reversible technical — decided autonomously: the steps are text in the README)

[auto] [Local run] — Q: "Which ports and settings does the local run use?" → Selected: "The ports stay 5080 and 5173; the target of the forward is a setting of the dev server with that default; plain HTTP on localhost" (reversible technical — decided autonomously: a port or a target is one configuration value)

[auto] [Local run] — Q: "Where are the steps written?" → Selected: "In the root README.md, from a fresh checkout to the open page; the frontend docs and the verification doc are brought in line" (reversible technical — decided autonomously: it is documentation)

[auto] [Database access layer] — Q: "Which backend projects are created now?" → Selected: "Application.Abstractions, Application, DAL.Abstractions and DAL, each with its docs/README.md, because the first route passes every layer; no Domain project until the first domain type" (reversible technical — decided autonomously: the layer graph already names all four, and a project is a folder and a solution entry)

[auto] [Database access layer] — Q: "Where does EF Core live?" → Selected: "Only in DAL: the context, the mapping and the migrations are internal, and the provider is named once, in DAL's registration; an architecture test proves that API, Application and the Abstractions projects reference no EF Core package" (reversible technical — decided autonomously: it is local to one project)

[auto] [Database access layer] — Q: "How does the data access stay free of one database?" → Selected: "EF Core queries and the migrations API only; the raw SQL calls of EF Core join the banned symbols; no column type, function or annotation that only SQLite has" (reversible technical — decided autonomously: the ban list is one file, and no data access exists yet)

[auto] [Database access layer] — Q: "Where is the SQLite file, and how does it stay out of git?" → Selected: ".local/data/resume-constructor.db under the repository root, a folder that .gitignore already skips; the place is one setting in appsettings.json that an environment variable overrides; a relative path is resolved against the content root; the backend makes the missing folder; .gitignore also skips SQLite files by their extensions" (reversible technical — decided autonomously: the place is one configuration value)

[auto] [Database access layer] — Q: "When are the migrations applied?" → Selected: "At every start of the host, before the first request, in every environment; Phase 33 decides the step for production" (reversible technical — decided autonomously: it is one start-up step, which a setting or a one-time command can replace)

[auto] [Database access layer] — Q: "How is 'cannot make or open the file' reported?" → Selected: "The start fails with an exit code other than zero, after one error log line that names the full path of the file; no path and no exception text reaches an HTTP client; an integration test proves it with a path that cannot be made" (reversible technical — decided autonomously: it is local to the start-up code of DAL and one log message)

[auto] [Database access layer] — Q: "What does the first database dependency add to monitoring?" → Selected: "DAL registers the first health check, written by hand with no extra package and tagged critical, and /health starts to read the tags, as the code architecture doc already says" (reversible technical — decided autonomously: the doc already states this behaviour)

[auto] [First screen] — Q: "What does the status route answer?" → Selected: "200 with one status enum of the HTTP contract, ready or not ready; no engine name, file path, version or migration name leaves the server" (reversible technical — decided autonomously: it is one route with one caller)

[auto] [First screen] — Q: "What happens to the sample screen, the sample feature and the fake contract?" → Selected: "They are removed with their tests and mocks, as the frontend docs already say for the first real feature" (reversible technical — decided autonomously: the docs call them placeholders)

[auto] [Interface languages] — Q: "Where are the translation files, and how do later phases add texts?" → Selected: "src/shared/i18n/locales/<language>/<namespace>.json: one folder per language (en, es), one namespace per feature plus common; keys are typed from the English files; a new text goes into every language in the same change" (reversible technical — decided autonomously: files and keys can be moved by a script while the texts are few)

[auto] [Interface languages] — Q: "Are the language files bundled or loaded on demand?" → Selected: "Bundled with the app for now" (reversible technical — decided autonomously: the loading is one place in the i18n module)

[auto] [Interface languages] — Q: "Which check fails on a text outside the translation files?" → Selected: "A local ESLint rule in tooling/eslint-rules, run by pnpm run lint: it fails on literal text in JSX and in the attributes a user reads; it gets a matrix row and a known-bad proof" (reversible technical — decided autonomously: a rule is one file with its tests)

[auto] [Interface languages] — Q: "Which check fails on a text that is missing in one language?" → Selected: "A Node check, pnpm run check:translations, part of check:static: every language has the same files and the same keys, no empty text and the same placeholders; it gets a matrix row and a proof" (reversible technical — decided autonomously: a check is one script with its tests)

[auto] [Interface languages] — Q: "Where is the choice kept?" → Selected: "In localStorage under one key, written when the user switches; a missing or unknown value falls back to detection" (reversible technical — decided autonomously: it is one key in one module, and the account takes it over in Phase 2)

[auto] [Tests and CI] — Q: "How does each backend test run get a clean database?" → Selected: "Each ResumeApiFactory host gets its own new SQLite file in the temp folder through UseSetting; the host makes and migrates it at its start; the factory closes the pooled connections and deletes the file; no EF Core in-memory provider and no in-memory SQLite; test classes stay parallel" (reversible technical — decided autonomously: it is local to the test factory)

[auto] [Tests and CI] — Q: "How are record 0002 and the testing doc changed?" → Selected: "Record 0002 keeps the status Accepted and gets a note that 0003 replaces its persistence paragraph and its Docker consequence; the section of the testing doc is rewritten to describe the harness that is built" (reversible technical — decided autonomously: it is documentation)

[auto] [Tests and CI] — Q: "What do the component tests use?" → Selected: "MSW, with the mocks that orval generates from the published contract, as today" (reversible technical — decided autonomously: only the contract file changes)

[auto] [Tests and CI] — Q: "What do the e2e tests run against?" → Selected: "A backend and a dev server that Playwright starts itself, on ports of their own, with a new SQLite file per run; never the developer's running servers or database; readiness is asked on the app's own status route; the loading and failed states are proved in component tests" (reversible technical — decided autonomously: it is Playwright configuration)

[auto] [Tests and CI] — Q: "What does CI need?" → Selected: "The e2e job adds the existing setup-dotnet action before the tests; no job uses Docker or a service container, and a workflow test fails when one does" (reversible technical — decided autonomously: it is one workflow step and one test)

[auto] [Tests and CI] — Q: "Which proof belongs to which success criterion?" → Selected: "1: the CI e2e job does the documented start on a fresh checkout, and the steps are walked once by hand at the end; 2: backend integration tests for ready, not ready and a file that cannot be made, plus an e2e test that sees ready from the real backend; 3: an e2e test on Chromium, Firefox and WebKit that switches, reloads and still reads Spanish; 4: known-bad samples that fail the lint rule and the translation check, with clean controls; 5: the integration tests themselves and the workflow test" (reversible technical — decided autonomously: tests can be added or moved without touching the product)

[auto] [Rules that change and the UI foundation] — Q: "How does the frontend get the API contract?" → Selected: "The backend serves its OpenAPI 3.1 document in the Development environment only; one documented command writes it into contract/, formatted by Prettier; a backend integration test compares the committed copy with the served document as JSON values; the build writes no file" (reversible technical — decided autonomously: the flow is one test, one command and docs, and build-time generation can replace it)

[auto] [Rules that change and the UI foundation] — Q: "Which decision records are written?" → Selected: "Backend 0003 (database tests on SQLite) and 0004 (migration files are the only generated code); frontend 0002 (real backend in development and e2e) and 0003 (interface translations); one repository-wide record for the one address, the /api shape, the contract flow and where each kind of text lives" (reversible technical — decided autonomously: a record is a document, and a later record can supersede it)

## Claude's Discretion

No question was handed over by the owner. The plan may choose these freely, inside the decisions above:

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
