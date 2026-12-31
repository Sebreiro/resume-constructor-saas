# Phase 2: Accounts - Context

**Gathered:** 2026-12-30
**Status:** Ready for planning

<domain>
## Phase Boundary

This phase delivers accounts with an e-mail address and a password (requirements ACCT-01, ACCT-02, ACCT-03, ACCT-04, ACCT-05 and ACCT-08).

- A visitor signs up with an e-mail address and a password. The sign-up form links to the terms of service and the privacy policy, and sign-up is refused until both are accepted.
- The user gets a verification e-mail, and the link in it verifies the address.
- The user signs in and stays signed in after the browser is closed and opened again.
- The user signs out from any page, and the browser can no longer open the pages of the account.
- A user who forgot the password gets a link by e-mail and sets a new password with it. The link works once.
- On the local run the e-mails are caught on the developer's machine, where the developer and the tests read them.

Not in this phase: Google sign-in and account linking (Phase 3), any stored user data other than the account itself, per-user isolation of data (Phase 4), account export and deletion (Phase 20), changing the e-mail address, real sending to an inbox (Phase 34), PostgreSQL and Docker (Phase 33).

The owner answers no question during this run. The run settled every grey area below by itself. A point that is hard to reverse, or that only the owner can give or confirm, is also listed in `.planning/QUESTIONS.md`.

</domain>

<decisions>
## Implementation Decisions

### Where sign-in sits in the backend
- Accounts are built on ASP.NET Core Identity (`Microsoft.AspNetCore.Identity.EntityFrameworkCore`, pinned exactly, a new backend dependency): its user manager stores users, hashes passwords, counts failed sign-ins and makes the link tokens. The product writes its own endpoints; the ready-made endpoint group of Identity is not used. No hand-written password store. — **Reversibility:** costly — the stored account tables, the password hashes and every link token come from this library, and Phase 3 builds Google sign-in on its external-login store.
- Identity lives inside DAL, behind an account port of `DAL.Abstractions` that names no Identity type and no EF Core type. The Identity tables are part of `ResumeDbContext` and of the one migration chain. Application holds the use cases and their rules. API holds the cookie and the endpoints. This keeps the rule 'only DAL references an EF Core package'. The research proposed a project `Integration.Identity` with a context of its own; that is not taken, because it needs EF Core outside DAL and a second migration chain. A new backend decision record, 0005, states where sign-in sits. — **Reversibility:** costly — the port, the account tables and the split of work between API, Application and DAL are used by every later phase that knows who the user is.
- The type rule 'an entity has private setters and a constructor that takes every required value' gets one recorded exemption: the account entity derives from Identity's user type, which has public setters. The exemption is the account entity alone, it is internal to DAL, and record 0005 and the type rules of the code architecture doc name it. Every other entity of this phase follows the rule.
- The id of an account is a `Guid`, made by the application as a version 7 value from the injected `TimeProvider`. — **Reversibility:** one-way — from Phase 4 on every stored item carries this id in its owner column, and the session cookie carries it too.
- The session cookie is plain ASP.NET Core cookie authentication, issued by API after Application confirms the password. The principal holds the account id and the account's security stamp. API checks the stamp against the stored one through an Application port, at an interval from configuration (default five minutes), so a password reset ends every other session. The sign-in manager of Identity and its cookie schemes are not used, so no layer above DAL names an Identity type. — **Reversibility:** costly — every protected route of every later phase reads the user from this cookie.
- The keys of ASP.NET Core Data Protection, which protect the session cookie and the link tokens, are stored in the database through `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` (pinned exactly, a new dependency, in DAL), with a fixed application name. So a restart, another machine and later a container keep sessions and open links valid. — **Reversibility:** costly — a stored table, and every issued cookie and link depends on these keys.

### Session and request protection
- The session is one cookie: `HttpOnly`, `SameSite=Lax`, path `/`. No token is kept in the browser's storage. The cookie is always persistent, with a sliding lifetime of 30 days from configuration; there is no 'remember me' box. (run default, see QUESTIONS.md)
- The cookie is `Secure` by a setting: always, except in the Development settings file, where it follows the request. The local run stays on plain HTTP, because WebKit does not keep a `Secure` cookie on `http://localhost`. A host outside Development refuses to start when the setting is not 'always'.
- Against cross-site requests: `SameSite=Lax`, and every route under `/api/` that changes something accepts only a JSON body and requires one fixed custom request header, which the app's transport adds to every call. A request without the header gets `400`. No anti-forgery token is issued. A new section of the code architecture doc states the rule, and a test proves it for every mapped route that is not a `GET`. — **Reversibility:** costly — every state-changing route and the app's transport follow it; an anti-forgery token later would touch both.
- An API call from a visitor who is not signed in gets `401` as problem details, never a redirect to a page.
- Sign-out deletes the cookie of this browser. A password reset ends every session of the account. 'Sign out everywhere' as a button is not built.
- Abuse limits use the rate limiter that ships with ASP.NET Core, with no new package: sign-up, sign-in, send-again and forgot-password are limited per client address, with the numbers in configuration. Identity's lockout stops sign-in for an account after 5 failed tries, for 5 minutes, also from configuration. A request over a limit answers `429` with `Retry-After`; a locked account answers as a wrong password (changed after code review: a different answer told which addresses have accounts). The two link routes are limited too, an IPv6 client counts by its /64, and a body over 16384 bytes answers `413`. The browser tests and the integration tests set their own limits by settings. (run default, see QUESTIONS.md)
- The same e-mail is not sent to one account more often than once a minute (configuration); a request inside that time gets the usual answer and sends nothing.

### Account rules
- The e-mail address is the sign-in name. It is trimmed, and compared through Identity's normalized form, with a unique index on that form, so no comparison depends on how a database compares text.
- A password has at least 12 characters and at most 128, with no rule about character classes; paste is allowed; the limits are configuration. The hash is Identity's PBKDF2 with HMAC-SHA512, with the iteration count that OWASP names when the phase is planned, set in configuration; test hosts set a low count to stay fast. (run default, see QUESTIONS.md)
- Sign-in is refused until the address is verified. After sign-up the user sees 'check your inbox', with an action that sends the e-mail again. (run default, see QUESTIONS.md)
- No answer tells whether an address has an account. Sign-up answers the same for a new and a known address: a known, verified address gets an e-mail that says an account exists and how to get back in, and a known, unverified address gets the verification e-mail again. Forgot-password and send-again always answer the same. Sign-in has one code for 'wrong address or password'; the code 'address not verified' is given only after the right password. Sign-in for an unknown address still does the work of one password check.
- The link tokens are Identity's tokens. A verification link is valid for 24 hours and a reset link for 1 hour, both from configuration. Opening a link only shows a page: the token is used by a `POST`, so a mail scanner that opens the link does not spend it. A reset changes the security stamp, so the link works once and every older link and session ends.
- A successful reset also marks the address as verified, because the link reached that inbox.
- Neither link signs the user in. After verifying, and after a reset, the user signs in on the sign-in screen. (run default, see QUESTIONS.md)
- Every link is built from one setting, the public address of the app (`http://localhost:5173` in the Development settings), never from the `Host` header of a request. A host outside Development refuses to start without it.
- No password, token, link or e-mail address is written to a log; a log line names an account by its id.

### E-mail: catching, queue and texts
- The mail port is an interface in a new project `Integration.Abstractions`, as the layer graph names it. The one adapter of this phase is a local mail catcher in a new `Integration.<name>` project: it writes each e-mail as one file into a folder from a setting (default `.local/mail/` under the repository root, in the Development settings only). The developer opens the file; the browser tests and the integration tests read the files of a folder of their own. Nothing is installed and no mail program runs. The adapter has a health check tagged `non-critical`. (run default, see QUESTIONS.md)
- The SMTP adapter and its package are not built in this phase: with no provider and no host there is nothing to prove it against. A host outside Development refuses to start with the local catcher unless a setting allows it by name. Phase 34 adds the SMTP adapter behind the same port and proves real sending. (run default, see QUESTIONS.md)
- E-mails are sent from a stored queue: a table in the one database, written in the same transaction as the change that causes the e-mail, so an account never exists without its queued verification e-mail. One hosted worker in the backend process sends the rows. — **Reversibility:** costly — a stored table and a port that every later e-mail and every later background job build on.
- The queue works on both databases: it uses EF Core only. The worker takes a row with a conditional update that succeeds for one taker only, and takes back a row whose taker died after a time-out. A failed send is tried again with a growing delay and is parked after a number of tries from configuration. A sent row is deleted. Delivery is at least once. That two workers never take the same row is proved on PostgreSQL in Phase 33; a test in this phase proves it as far as SQLite can.
- A queue row holds what to send: the kind of e-mail, the account and the language. It holds no token and no link: the worker makes the token when it sends.
- The e-mails of this phase are three: verify your address, reset your password, and 'you already have an account'. Each is plain text with one link, in English and in Spanish, in the account's language. The texts are the backend's own translation files, one file per language with the same keys, embedded in the Application project. The texts are the run's drafts. (run default, see QUESTIONS.md)
- The sender name and the sender address are settings, with a placeholder on the local run.

### Terms, privacy policy and language
- The terms of service and the privacy policy are two public pages of the app, `/terms` and `/privacy`, with stand-in texts in English and Spanish from the translation files. Each page says at its top that the text is a draft and not the final legal text. The owner's lawyer gives the real texts before the public launch. (run default, see QUESTIONS.md)
- The sign-up form has one checkbox, not ticked at first, with a sentence that links to both pages; the links open in a new tab, so the form keeps what was typed. The app refuses to send the form without the tick, and the server refuses a sign-up without the acceptance.
- Each document has a version name, set in the server's configuration and shown on its page. The sign-up request carries the two version names the user saw. The server refuses a sign-up whose names are not the current ones, with a code of its own, and stores for the account one row per document: the kind, the version name and the time. — **Reversibility:** costly — stored rows that are the proof of consent; Phase 3 writes the same rows for a Google sign-up, and Phase 20 adds them to the export.
- No date of birth and no age box is asked at sign-up. The stand-in terms name 16 as the minimum age. (run default, see QUESTIONS.md)
- The account stores the interface language as a language code, not as an enum of the contract, so a new language needs no change of the contract. It is taken from the app at sign-up, and it changes when a signed-in user switches the language. E-mails use it; a code with no e-mail texts falls back to English. After sign-in the app takes the account's language only when this browser has no saved choice.

### Screens and the HTTP contract
- The account routes are under `/api/account/`, each named by its action in kebab-case: `POST sign-up`, `POST verify-email`, `POST resend-verification`, `POST sign-in`, `POST sign-out`, `GET session`, `POST forgot-password`, `POST reset-password` and `PUT language`. `GET /api/account/session` always answers `200`, with the state signed in or signed out and, when signed in, the e-mail address and the language. — **Reversibility:** costly — the published contract, the generated client and Phase 3 build on these addresses.
- The pages of the app are `/sign-up`, `/sign-in`, `/forgot-password`, `/reset-password`, `/verify-email`, `/terms`, `/privacy` and `/account`. The links in e-mails point at `/verify-email` and `/reset-password` and carry the account id and the token in the fragment of the address (after `#`), so no server and no proxy log holds a token. — **Reversibility:** costly — the addresses are in sent e-mails; an old link is dead after its token's lifetime, so a change needs both shapes for that time.
- An error answer stays problem details with `traceId`, and gets two members: `code`, one value of a contract enum of problem codes, and `errors`, a list of field errors, each with the field name, a code of a contract enum and, where a text needs one, a value such as the minimum length. The server sends no sentence. This is the error shape that Phase 1 left to this phase. — **Reversibility:** costly — every later endpoint, the published contract and every form of the app use this shape.
- The 'Published contract' rule 'an error answer is described as ProblemDetails with the member traceId' and the frontend rule F-14 change openly. Why: a form has to show which field failed and why. What replaces them: the contract describes `ProblemDetails` with `traceId`, `code` and `errors`; the display mapper of the app passes on the kind, the trace id, the problem code and the field codes, and still no text of the server; each code has its text in the translation files. The rule texts, the matrix row and the proofs change together.
- `/account` is the first page that needs a session. It shows the e-mail address of the account and nothing else yet. A visitor who opens it is sent to `/sign-in` and comes back to it after sign-in. A signed-in user who opens `/sign-in` or `/sign-up` is sent to `/account`. The start screen at `/` stays public. (run default, see QUESTIONS.md)
- The page header shows 'Sign in' and 'Sign up' to a visitor, and the account link and 'Sign out' to a signed-in user, on every page.
- The forms are built with what the app has: React, Zod for the checks in the browser, and new `shared/ui` parts (text field, password field, checkbox, form error). No form library and no component library is added in this phase. The server checks every rule again and is the authority. (run default, see QUESTIONS.md)
- Every screen text of this phase is in the translation files in English and Spanish, as drafts, under the rules of Phase 1.

### Decided autonomously
- [Where sign-in sits in the backend] Q: "Is a Domain project created now?" → Selected: "No; the account entity is an Identity type inside DAL, the consent and queue entities are internal to DAL, and the ports speak DTOs; Domain comes with the first domain type" — a project is a folder and a solution entry
- [Where sign-in sits in the backend] Q: "Which Identity parts are registered?" → Selected: "The core services with the EF Core stores and the token providers, with no roles; the tables Identity needs for users and tokens now, and the external-login table when Phase 3 needs it" — a later migration adds a table
- [Where sign-in sits in the backend] Q: "How are the tables and columns named?" → Selected: "Explicit snake_case names in the mapping, singular table names (account, account_consent, outbox_message, data_protection_key), with no naming package" — Phase 33 makes the migration chain again, and the names live in the mapping only
- [Where sign-in sits in the backend] Q: "How are times stored so that both databases compare and sort them alike?" → Selected: "One model-wide convention in the context: every DateTimeOffset is stored as a UTC value that EF Core can compare and sort in a query on SQLite and on PostgreSQL; a test proves a comparison and an order" — the convention is one place, and Phase 33 writes the chain again
- [Where sign-in sits in the backend] Q: "How does the user id reach Application?" → Selected: "API reads it from the cookie's principal and passes it as an argument; the per-user unit of work is decided in Phase 4" — no stored user data exists yet
- [Session and request protection] Q: "Is HTTPS needed on the local run?" → Selected: "No; the cookie's Secure flag follows the request in the Development settings only" — it is one setting
- [Session and request protection] Q: "Where are the rate limits and the header check registered?" → Selected: "In the API project, as middleware and endpoint metadata, with the numbers bound from configuration through an options class" — it is local to the HTTP layer
- [Session and request protection] Q: "Which client address do the limits use?" → Selected: "The address of the connection; reading forwarded headers behind a proxy comes with the proxy in Phase 33" — it is one place in the limiter's setup
- [Account rules] Q: "Where are the rules of the account checked?" → Selected: "By hand in Application, with no validation library; the app repeats the simple ones with Zod" — the checks are local functions
- [Account rules] Q: "Is a list of leaked or common passwords checked?" → Selected: "No; it would need a bundled list or a call to another site" — a check can be added in one use case
- [Account rules] Q: "How do the two links get different lifetimes?" → Selected: "A token provider of its own for the reset link, with its own lifetime setting" — it is registration code
- [E-mail: catching, queue and texts] Q: "Where does the worker live, and how does it get scoped services?" → Selected: "A hosted service that the Application layer registers; where it has to open a scope, it records the suppression that backend record 0001 already describes" — it is local to one class
- [E-mail: catching, queue and texts] Q: "How does the worker learn of a new row?" → Selected: "A signal inside the process after the save, plus a poll at an interval from configuration, driven by TimeProvider" — it is local to the worker
- [E-mail: catching, queue and texts] Q: "Which file format does the catcher write?" → Selected: "One UTF-8 file per e-mail that a person can read in a text editor and a test can parse: recipient, sender, subject, language and body" — only the catcher and the test helpers read it
- [E-mail: catching, queue and texts] Q: "How do the tests read the e-mails?" → Selected: "Integration tests give each host a temp mail folder through UseSetting and read its files; the browser tests give the backend a temp folder beside the temp database and read the link from the file" — it is test setup
- [E-mail: catching, queue and texts] Q: "Which format have the e-mail translation files?" → Selected: "JSON files as embedded resources, not .resx, because .resx brings a generated designer file" — the files are read in one class
- [Terms, privacy policy and language] Q: "Where does the app get the version names of the two documents?" → Selected: "From one constant of the app's legal module, shown on the pages and sent at sign-up; a browser test signs up, so a mismatch with the server's setting fails a test" — it is one constant and one setting
- [Screens and the HTTP contract] Q: "How does the app know who is signed in?" → Selected: "One TanStack Query for GET session; the router guards read it; a 401 on any call marks it stale" — it is local to the api module and the router
- [Screens and the HTTP contract] Q: "Where does the account code live in the app?" → Selected: "A feature folder per flow group under src/features/ (account, legal), with the session query and the calls in the api module" — folders can be moved
- [Screens and the HTTP contract] Q: "Which decision records are written?" → Selected: "Backend 0005 (where sign-in sits, the Identity exemption, the cookie and the keys) and 0006 (the stored queue and the mail port); the repository-wide record gets a successor or a new record for the error shape and the cross-site rule" — a record is a document, and a later record can supersede it
- [Screens and the HTTP contract] Q: "Which proof belongs to which success criterion?" → Selected: "1: a browser test that cannot sign up without the tick, opens both documents and signs up, plus integration tests for the refusals; 2: a browser test that reads the caught e-mail and follows its link; 3: a browser test that signs in, closes the browser context, opens a new one with the kept cookies and is still signed in, plus an integration test on the cookie's lifetime; 4: a browser test that signs out and is sent to sign-in from /account, plus a 401 test; 5: a browser test of the reset, and an integration test that the second use of the link fails" — tests can be added or moved without touching the product

### Claude's Discretion
The plan may choose these freely, inside the decisions above:
- The names: the ports and their DTOs, the route constants, the operation names and tags, the contract enums and their values, the cookie, the custom header, the settings, the translation namespaces and keys, the new project of the mail catcher.
- The exact shape of the account port and how the account, its consent rows and the queue row are saved in one transaction.
- The numbers of the rate limits, the delays and the number of tries of the queue, and the poll interval, as configuration with sensible defaults.
- How the Identity tables and the key table are mapped inside the one context, and which base class the context gets.
- The layout and the CSS of the forms, the header links and the two document pages, with the existing tokens and `shared/ui`.
- Whether the browser tests share one signed-up account per file or make a new one per test.
- Which records are split or joined, and their file names, inside the documentation rules.

</decisions>

<code_context>
## Existing Code Insights

### Reusable Assets
- `ResumeDbContext` (DAL, `Persistence/`): the one EF Core context, with no entity yet, and an empty baseline migration. `DalRegistration.AddDal` registers the context factory, the start-up migrator and the database health check.
- `ApiRegistration.AddApi` and `UseApi`, `ApiRoutes`, `JsonContract.Configure`, `OpenApiContract.Configure`: the HTTP layer that the account routes join. `ServiceStatusEndpoint` is the pattern for a route with an operation name and one tag.
- `ServiceStatusService` with `IServiceStatusService`: the pattern for a use case behind an Application port that asks a DAL port.
- `ResumeApiFactory` (`IntegrationTests/Infrastructure/`): the one test host, with its own SQLite file and settings through `UseSetting`; `CapturedLogs` proves log lines.
- `HostingLog` and `DalLog`: source-generated log messages with fixed event ids.
- `Directory.Packages.props` (exact pins; EF Core is at 10.0.16) and `build/BannedSymbols*.txt`.
- Frontend api module: `transport.ts` (ky; only `GET` is retried; `429` with `Retry-After` is understood), `http-client.ts` (the orval mutator with Zod), `errors.ts`, `request-display-state.ts` and `service-status-query.ts` as the pattern for a query.
- `src/app/page-header.tsx` and `root-layout.tsx`: the header that gets the sign-in links, and the page box. `router.tsx`: a code-based route tree with one route.
- `shared/ui`: `Button`, `PrimaryButton` and `PageTitle`. There is no input, checkbox, link or form part yet.
- `shared/i18n`: the translation files `locales/<language>/<namespace>.json`, typed keys, the language switcher and the saved choice in `localStorage`.
- `e2e/fixtures.ts` (the guarded `test`), `e2e/database-folder.ts` (the temp folder of a run) and `playwright.config.ts` (starts the backend on 5081 and the dev server on 5174 with settings as environment variables).
- `pnpm run contract:write`, `generate:api` and `generate:worker`: the flow from the published contract to the client and the mocks.

### Established Patterns
- An implementation project has one public type, its registration class; everything else is internal. An `.Abstractions` project holds interfaces, DTOs, enums and constants only. Only CompositionRoot and the tests reference an implementation project.
- Each project has `docs/README.md` with Responsibility, Allowed dependencies and Rules; `ProjectDocumentationTests` compares it with the project file, and every project is in the solution file.
- Only DAL references an EF Core package (`PackageReferenceTests`). Raw SQL and `EnsureCreated` are banned. The schema changes only through committed migrations, and scaffolded migration files are the only generated code.
- A DAL class takes the context factory and makes a short-lived context per call. Outside CompositionRoot no code resolves services from the provider; a hosted service that opens a scope records a suppression with its reason (record 0001).
- HTTP contract: `*RequestDto` and `*ResponseDto`, sealed, no public setter, one constructor; a contract enum starts with `Unknown = 0` and pins every wire name, which equals the member name. A response carries codes and values, never a sentence.
- An options class has private setters and is bound with `BindNonPublicProperties`. A setting has one home. The Development settings file holds the defaults of the local run; a host outside Development refuses to start without the setting.
- Time is a `DateTimeOffset` from an injected `TimeProvider`. Errors are problem details with no exception text. The request log holds the method, the path, the status and the duration, and no query, header or body.
- A new external dependency comes with a health check that the owning layer registers by hand, tagged `critical` or `non-critical`.
- Backend tests go through the real host, are named `Method_State_Expected`, and never change the environment of the process. The coverage gate is 90% of lines and 80% of branches.
- Frontend: layers app shell, features, shared and api; a module is imported through its `index.ts`; kebab-case files, named exports, TSDoc on every export, exact versions.
- Every frontend rule has a row in `docs/rule-matrix.md` with its mechanism and its proof. Screen text comes from the translation files (lint rule), every language has every text (`check:translations`), and only `shared/i18n` imports the translation library.
- Component tests use MSW with the generated mocks; the browser tests use the real backend and run on Chromium, Firefox and WebKit.

### Integration Points
- `Program.cs` of CompositionRoot: the new registrations (the integration layer, the worker) and their order. `appsettings.json` and `appsettings.Development.json`: the new settings and the local defaults.
- `ResumeDbContext`: the first entities and the first migration with tables. `DalRegistration`: Identity, the key store and the new ports. `DAL/docs/README.md` and `PackageReferenceTests`: the two new packages.
- `ApiRegistration.UseApi`: authentication, the rate limiter and the header check join the middleware order, between routing and the endpoints. `ApiRoutes`: the nine route constants.
- The solution file, the layer graph table of the code architecture doc and the backend index: the two new integration projects with their `docs/README.md`.
- `ResumeApiFactory`: the mail folder, the public address, low hash iterations and the limits of each test host.
- `contract/api.json`, the generated client and mocks: written again after the routes exist.
- `src/api/transport.ts`: the custom header on every call. `request-display-state.ts` with rule F-14: the problem code and the field codes.
- `router.tsx`: the new routes and the guard. `page-header.tsx`: the links and 'Sign out'. `shared/i18n`: the new namespaces, and the language that follows the account.
- `playwright.config.ts`: the mail folder, the public address (`http://localhost:5174`) and the limits of the test backend. `e2e/`: a helper that reads a caught e-mail.
- Docs that must follow: the root `README.md` (where the caught e-mails are), the backend's `code-architecture.md` (layer graph text, type rules, published contract, errors, health checks, a new section on sessions), `testing.md`, the frontend's `docs/README.md`, `rules.md` and `rule-matrix.md`, and the repository-wide record on the contract.

</code_context>

<specifics>
## Specific Ideas

- Tests while the phase is built: run only the tests of what changed, never the full suite. The full test suite runs once, at the end of the phase. After a fix, run again only the tests that failed.
- The phase is built and proved on a local run with no Docker, no container and no database server.
- Use "versions" (v1, v2), never "MVP", in every text. Repository docs name no AI tool or agent.
- The older research files plan PostgreSQL, a mail catcher in a container, a queue that takes rows with `FOR UPDATE SKIP LOCKED` and a project `Integration.Identity`. ROADMAP.md, PROJECT.md and STATE.md win over them.
- Check when the phase is planned that both new packages have a version that matches the pinned EF Core, and that the key store works with the context as DAL registers it. If one does not fit, the plan records what it takes instead, and it is listed in QUESTIONS.md.
- The phase adds no dependency beyond the two named in the decisions, and none to the web app.
- The SQLite provider of EF Core cannot compare or sort a `DateTimeOffset` column in a query. The queue asks 'which rows are due', so the time convention is needed before the first table.
- SQLite lets one writer in at a time. A transaction of a sign-up stays short: no e-mail is sent and no slow work is done inside it. The password hash is computed before the transaction opens.
- The verification page sends its `POST` by itself when it opens; the reset page sends it only with the form. Both read the token from the fragment and then remove it from the address bar.
- A used, expired or broken link shows one text, with a way to ask for a new e-mail. The server gives one code for all three.
- The answers of sign-up, forgot-password and send-again take about the same time for a known and an unknown address: the slow work happens in the queue, not in the request.
- The stand-in documents say plainly, in both languages, that they are drafts. No text claims that a lawyer wrote or checked it.
- The e-mails hold no content of a resume and no password, and say what to do when the reader did not ask for the e-mail.
- A browser that still holds a session cookie after the account's stamp changed gets `401` on its next call after the check interval, and the app sends it to sign-in.

</specifics>

<deferred>
## Deferred Ideas

- Google sign-in, the linking rule, an account without a password, the external-login table, and adding or changing a password in the account settings: Phase 3.
- Per-user isolation, the owner column, the query filters and the per-user unit of work: Phase 4.
- A form library and a component library for accessible widgets, each with its decision record: Phase 4, with the first dense forms.
- The account settings page beyond the e-mail address, and the profile: Phase 3 and Phase 4.
- The general check that every e-mail text exists in every language: Phase 12, as Phase 1 recorded.
- The account's rows (consent, queue, keys) in the export and the deletion, and the clean-up of accounts that were never verified: Phase 20.
- The rule that AI use needs a verified address: it already holds, because sign-in needs one; Phase 21 writes it down.
- The proof on PostgreSQL that two workers never take the same queue row, the sign-in tables under row-level security, forwarded headers behind the proxy for the rate limits, and HTTPS: Phase 33.
- The SMTP adapter with its package, the real mail provider, the sender domain with its records, bounces and complaints, and the delivery test: Phase 34.
- The final legal texts, the minimum age, and asking users to accept a new version of a document: when the owner gives the texts; the stored consent rows allow it.
- E-mails in HTML with the brand: when the owner gives a design.
- Changing the e-mail address, 'sign out everywhere', a list of sessions, a check against leaked passwords, passkeys and a second factor: not in the requirements of v1; a later version or the backlog.

</deferred>
