# Phase 2: Accounts - Research

**Researched:** 2026-12-30
**Domain:** ASP.NET Core Identity and Data Protection on EF Core 10 (SQLite), cookie sessions, a stored e-mail queue, the HTTP error contract, React account screens and their browser tests
**Confidence:** HIGH for the backend, the contract flow and the cookie behaviour in Chromium and WebKit (built and run in a scratch copy); MEDIUM for Firefox (documentation only; it does not start on this machine) and for the React screens (types, lint, the generated client and two component test files were run; no screen was built)

**How to read the tags.** `[VERIFIED: spike]` means the claim was run in this session in a scratch copy of the repository, outside the repository, with the repository's own analyzers, banned lists, lock settings, TypeScript and ESLint configuration. `[VERIFIED: path:lines]` means the file was opened in this session and the value is quoted beside the claim. `[CITED: url]` is official documentation read in this session. `[ASSUMED]` is not checked in this session and needs care. Names in code examples that are not quoted from the repository (cookie name, header name, enum members, settings) are proposals; the plan may rename them.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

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
- Abuse limits use the rate limiter that ships with ASP.NET Core, with no new package: sign-up, sign-in, send-again and forgot-password are limited per client address, with the numbers in configuration. Identity's lockout stops sign-in for an account after 5 failed tries, for 5 minutes, also from configuration. The answer is `429` with `Retry-After`. The browser tests and the integration tests set their own limits by settings. (run default, see QUESTIONS.md)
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

### Discretion Areas (the section of CONTEXT.md that lists what the plan may choose freely)
The plan may choose these freely, inside the decisions above:
- The names: the ports and their DTOs, the route constants, the operation names and tags, the contract enums and their values, the cookie, the custom header, the settings, the translation namespaces and keys, the new project of the mail catcher.
- The exact shape of the account port and how the account, its consent rows and the queue row are saved in one transaction.
- The numbers of the rate limits, the delays and the number of tries of the queue, and the poll interval, as configuration with sensible defaults.
- How the Identity tables and the key table are mapped inside the one context, and which base class the context gets.
- The layout and the CSS of the forms, the header links and the two document pages, with the existing tokens and `shared/ui`.
- Whether the browser tests share one signed-up account per file or make a new one per test.
- Which records are split or joined, and their file names, inside the documentation rules.

### Deferred Ideas (OUT OF SCOPE)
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
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| ACCT-01 | User can sign up with an e-mail address and a password | Patterns 1, 2, 3 (Identity in DAL, one transaction for account, consent and queue row), Pattern 8 (error shape), Pitfalls 4, 8, 9 |
| ACCT-02 | User receives a verification e-mail after sign-up and can verify the address through its link | Patterns 5 and 6 (queue and worker, mail catcher), Pitfalls 5, 6, 7 (token facts) |
| ACCT-03 | User can sign in and stays signed in when the browser is closed and opened again | Pattern 4 (cookie, stamp check), cookie measurements in Chromium and WebKit, Pitfalls 1, 2, 3 |
| ACCT-04 | User can sign out from any page | Pattern 4 (sign-out answer, `401` problem), Pattern 10 (session query and guards) |
| ACCT-05 | User can reset a forgotten password through a link sent by e-mail | Pattern 1 (reset token provider), Pitfalls 5, 6 (the reset link is spent, the stamp changes) |
| ACCT-08 | User can read the terms of service and the privacy policy, and accepts them at sign-up | Pattern 3 (consent rows in the sign-up transaction), Pattern 10 (pages and form) |
</phase_requirements>

## Summary

Everything the context file asked to be measured was measured in a scratch copy with the repository's own rules, and all seven points hold. Both new packages exist at `10.0.16`, restore in locked mode after one forced evaluation, and change exactly three lock files. Identity's stores and the Data Protection key store work on the existing `ResumeDbContext`; the scaffolded migration breaks no architecture test and no existing integration test; the account entity that derives from Identity's user type builds under every analyzer. A model-wide converter to UTC ticks makes compare, sort, minimum, `ExecuteUpdate` and `ExecuteDelete` on times correct on SQLite, where the plain column fails. The conditional update takes each queue row exactly once under contention. The rate limiter, the header check, the `401` problem, the cookie attributes and the stamp check at an interval all work with constructor injection only, so no banned API is needed in API or DAL; the worker in Application needs the one recorded suppression that record 0001 describes.

Five findings change how the phase must be built. (1) The order of the registrations in `Program.cs` matters: with `AddApi` first, Data Protection reads its key table before the migrator made it, and a fresh database logs three errors; `AddDal` must come first. (2) Identity ignores the injected `TimeProvider` for token lifetimes and lockout, while cookie authentication honours it; lifetime tests need short lifetimes by settings and real waiting. (3) The published document marks nullable members of an answer as required although the JSON contract leaves nulls out, so the generated Zod schemas reject real bodies, the problem body with field errors included; a fourth schema transformer fixes it. (4) The generated client does not type-check for a route with an empty answer until the mutator's option type is widened by one line. (5) WebKit stores a `Secure` cookie from `http://localhost` and never sends it back, so the Development setting "follows the request" is required for the local run and for the browser tests; Chromium accepts both.

OWASP names **220,000** iterations for PBKDF2-HMAC-SHA512 on the day of this research; Identity's default is 100,000. On this machine one hash or check takes about 0.05 s at 100,000 and 0.105 s at 210,000.

**Primary recommendation:** Build in this order: the two pins and the one migration with all four tables and the time convention; then the DAL account adapter and the queue; then Application use cases and the worker; then API (cookie, header check, limiter, error shape, nine routes) with `AddDal` first in `Program.cs`; then the contract copy and the generated client; then the app. Keep one migration for the whole phase.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Account storage, password hash, lockout count, link tokens | Database / Storage (DAL, Identity behind a port of `DAL.Abstractions`) | — | Locked: Identity and EF Core stay inside DAL |
| Sign-up, sign-in, verify, reset rules; consent version check; no-enumeration answers | API / Backend (Application) | — | Use cases and their rules live in Application |
| Session cookie, stamp check, `401`, header check, rate limits, problem shape | API / Backend (API project) | Application port for the stamp | The HTTP layer owns the cookie and the middleware |
| Data Protection keys | Database / Storage (DAL) | — | The key store is an EF Core package |
| E-mail queue (table, take, retry, park) | Database / Storage (DAL port) | API / Backend (Application worker) | The rows are stored; the worker is a hosted service of Application |
| E-mail texts and link building | API / Backend (Application) | — | Embedded JSON files; one public-address setting |
| Writing an e-mail to a file | API / Backend (`Integration.<name>`) | — | The adapter behind the mail port |
| Forms, client-side checks, texts for codes, guards, header links | Browser / Client | — | The server sends codes only |
| The custom request header, credentials | Browser / Client (api module transport) | — | One place adds it to every call |
| `/api/` forward in development | Frontend dev server | — | Unchanged from Phase 1; the cookie passes through it |

## Standard Stack

### Core

| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `[10.0.16]` | User store, password hasher, lockout, token providers on EF Core | Locked decision; the version equals the pinned EF Core; published 2026-12-08 `[VERIFIED: nuget.org registration and nuspec]` |
| `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` | `[10.0.16]` | Key ring in the database (`PersistKeysToDbContext`) | Locked decision; not part of the shared framework `[CITED: learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-storage-providers]` |

Both have `10.0.0` to `10.0.16` and `11.0.x` on nuget.org; `10.0.16` is the latest `10.0` patch `[VERIFIED: nuget.org flat-container index]`. Their nuspec files depend on `Microsoft.Extensions.Identity.Stores 10.0.16` with `Microsoft.EntityFrameworkCore.Relational 10.0.16`, and on `Microsoft.AspNetCore.DataProtection 10.0.16` with `Microsoft.EntityFrameworkCore 10.0.16` `[VERIFIED: nuspec]`.

### Supporting (shared framework, no new pin)

| Library | Purpose | When to Use |
|---------|---------|-------------|
| `Microsoft.AspNetCore.Authentication.Cookies` | The session cookie | API project |
| `Microsoft.AspNetCore.RateLimiting`, `System.Threading.RateLimiting` | Per-address limits | API project |
| `Microsoft.AspNetCore.Identity` core (`UserManager`, `PasswordHasher`, `DataProtectorTokenProvider`) | Inside DAL only | DAL takes it through the framework reference it already has |
| `Microsoft.AspNetCore.WebUtilities` (`WebEncoders`) | URL-safe form of a token `[ASSUMED]` | DAL adapter |

### What the two pins change

- `Directory.Packages.props`: two `PackageVersion` entries with `[10.0.16]`.
- `ResumeConstructor.Core.DAL.csproj`: two `PackageReference` entries.
- Lock files: after the pins, `dotnet restore --locked-mode` fails with `NU1004` for DAL, CompositionRoot and IntegrationTests; `dotnet restore ResumeConstructor.Core.slnx --force-evaluate` rewrites exactly those three (DAL: two `Direct` entries, 18 lines; the other two: two `CentralTransitive` entries each, 20 lines), and the locked restore and the Release build then pass. No other package appears `[VERIFIED: spike]`.
- Each new project (`Integration.Abstractions`, `Integration.<name>`) gets its own `packages.lock.json`, and a project reference to it changes the lock file of every project that references it, CompositionRoot and IntegrationTests at least `[ASSUMED: lock files list project references; seen for the existing projects]`. So the pins, the new projects and the solution file belong to plans that do not run in the same wave.
- The frontend gets no new dependency (locked).

### Alternatives Considered

| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| UTC ticks in an `INTEGER` column | UTC `DateTime` in a `TEXT` column | Also correct on SQLite `[VERIFIED: spike]`, and readable in a database tool, but it puts the `DateTime` type into the model, which the Time rule makes a review item. Ticks keep `DateTimeOffset` everywhere. |
| UTC ticks | The built-in `DateTimeOffsetToBinaryConverter` or `DateTimeOffsetToStringConverter` | Both translate and both give wrong order and wrong `<=` results with mixed offsets; the binary one also loses precision `[VERIFIED: spike]`. Do not use. |
| `Guid` keys as `TEXT` (the provider's default) | A converter to bytes | Not needed; the default worked for keys, foreign keys and lookups `[VERIFIED: spike]`. |

**Installation (from `src/backend/resume-constructor-core/`):** edit `Directory.Packages.props` and the DAL project file, then `dotnet restore ResumeConstructor.Core.slnx --force-evaluate`.

## Package Legitimacy Audit

The legitimacy command of the planning tool accepts npm, PyPI and crates only (`Usage: … --ecosystem <npm|pypi|crates>`), so the two NuGet packages were checked by hand against nuget.org.

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | NuGet | `10.0.0` to `10.0.16` listed; this patch published 2026-12-08 | not read | `github.com/dotnet/dotnet` (nuspec `repository`, authors `Microsoft`, MIT) | OK | Approved; named by the locked decision and by the official docs |
| `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` | NuGet | same train, 2026-12-08 | not read | `github.com/dotnet/dotnet` (authors `Microsoft`, MIT) | OK | Approved; named by the locked decision and by the official docs |

**Packages removed due to [SLOP] verdict:** none. **Packages flagged as suspicious [SUS]:** none. No install script concept applies to NuGet packages restored in locked mode.

## Architecture Patterns

### System Architecture Diagram

```
Browser (one origin, http://localhost:5173 in development)
   |  every call: custom header + session cookie (same-origin)
   v
Vite dev server --/api/--> ASP.NET Core host
                              |
   exception handler -> status-code pages -> routing -> request log
        -> rate limiter (named policy per route, partition = connection address) --429 + Retry-After--> problem body
        -> header check (non-GET under /api/)                                   --400--> problem body with code
        -> cookie authentication (stamp check at an interval through an Application port)
        -> authorization                                                          --401--> problem body with code
        -> endpoint (API)  -- DTO -->  use case (Application)
                                          |  checks rules, compares document versions, never says whether an address exists
                                          v
                                   account port (DAL.Abstractions)
                                          |
                                   DAL adapter: UserManager + ResumeDbContext, ONE transaction:
                                   account + consent rows + queue row
                                          |
                                   SQLite file (account, account_consent, outbox_message, data_protection_key)
                                          ^
   outbox worker (hosted service, Application) --poll / signal--> queue port: find due, take by conditional update
        -> account port: make the token now -> build the link from the public-address setting
        -> e-mail text (embedded JSON, account's language) -> mail port (Integration.Abstractions)
        -> local catcher (Integration.<name>): one UTF-8 file per e-mail in the mail folder
        -> sent: delete the row | failed: later due time, more tries | too many tries: parked
   Tests and the developer read the files of the mail folder and follow the link.
```

### Recommended Project Structure

```
src/backend/resume-constructor-core/
├── ResumeConstructor.Core.API.Abstractions/Account/      # *RequestDto, *ResponseDto, SessionState
├── ResumeConstructor.Core.API.Abstractions/Problems/     # ProblemCode, FieldErrorCode, FieldErrorResponseDto
├── ResumeConstructor.Core.API/Account/                   # nine endpoints, cookie events, session writer
├── ResumeConstructor.Core.API/Protection/                # header middleware, limiter policies, options
├── ResumeConstructor.Core.Application.Abstractions/Account/  # use-case ports and their DTOs
├── ResumeConstructor.Core.Application/Account/           # use cases, rules
├── ResumeConstructor.Core.Application/Mail/              # texts (embedded JSON), link builder, worker
├── ResumeConstructor.Core.DAL.Abstractions/Account/      # account port, queue port, their DTOs
├── ResumeConstructor.Core.DAL/Accounts/                  # Account (Identity user), AccountConsent, adapter, reset token provider
├── ResumeConstructor.Core.DAL/Outbox/                    # OutboxMessage, queue adapter
├── ResumeConstructor.Core.DAL/Persistence/               # context, UtcTicksConverter, one new migration
├── ResumeConstructor.Core.Integration.Abstractions/      # mail port, mail DTO (new project)
└── ResumeConstructor.Core.Integration.<name>/            # local catcher, its options, health check (new project)
src/frontend/user-app/src/
├── api/                    # session query, account calls, problem codes in the display state
├── features/account/       # sign-up, sign-in, forgot, reset, verify, account
├── features/legal/         # terms, privacy, the version constant
└── shared/ui/              # text field, password field, checkbox, form error
```

### Pattern 1: Identity core in DAL, with no roles and no sign-in manager

**What:** `AddIdentityCore<Account>` with `AddEntityFrameworkStores<ResumeDbContext>()`, `AddDefaultTokenProviders()` and one own token provider for the reset link. The store that results is `UserOnlyStore<Account, ResumeDbContext, Guid>`; the token providers are `Default, Email, Phone, Authenticator, PasswordReset` `[VERIFIED: spike]`.

**Facts measured:**
- The scoped `ResumeDbContext` that the stores need is resolvable: `AddDbContextFactory` also registers it. So the DAL account adapter is a **scoped** class that takes `UserManager<Account>` and `ResumeDbContext`, and the Application account services are scoped. This differs from the Phase 1 pattern (a singleton that makes a context per call from the factory); the queue adapter can keep the factory pattern. Building a `UserManager` by hand is not an option: its constructor takes an `IServiceProvider`, which is banned outside CompositionRoot.
- `UserManager.GetClaimsAsync` throws ("Cannot create a DbSet for 'IdentityUserClaim<Guid>' because this type is not included in the model"). The adapter must not call claim, login, role or user-token methods.
- A duplicate address gives `DuplicateUserName,DuplicateEmail`; normalized forms are upper case; `FindByEmailAsync` finds another casing. `RequireUniqueEmail` is `false` by default `[CITED: learn.microsoft.com/aspnet/core/security/authentication/identity-configuration]` and must be set to `true`.
- The password rules of Identity are set to length only (`RequiredLength = 12`, every `Require*` `false`); the upper limit of 128 is the product's own check in Application.
- `LockoutEnabled` is `true` for a new user; five `AccessFailedAsync` calls lock and reset the count to 0.

### Pattern 2: The model inside the one context

**What:** `ResumeDbContext : DbContext, IDataProtectionKeyContext` (the base class stays `DbContext`; `IdentityUserContext` is not needed because the account is mapped by hand). `OnModelCreating` maps `Account`, `AccountConsent`, `OutboxMessage` and the library's `DataProtectionKey` with explicit snake_case table, column, key, index and constraint names.

**Facts measured:**
- `dotnet ef migrations add Accounts --project ResumeConstructor.Core.DAL --startup-project ResumeConstructor.Core.DAL --output-dir Migrations --configuration Release` works. The migration creates `account`, `account_consent` (foreign key with cascade), `outbox_message` and `data_protection_key` (`id` integer with `Sqlite:Autoincrement`, `friendly_name`, `xml`).
- Primary-key constraints keep the default names (`PK_account`) unless the mapping says `HasName`; indexes and foreign keys need `HasDatabaseName` and `HasConstraintName` for snake_case.
- `Ignore` on `PhoneNumber`, `PhoneNumberConfirmed` and `TwoFactorEnabled` leaves those columns out, and the store still works for everything this phase uses.
- `ConcurrencyStamp` is mapped as a concurrency token; unique indexes on the normalized user name and the normalized e-mail hold the "one account per address" rule in the database.
- The 35 architecture tests pass with the two packages, the Identity type and the second migration: the scaffolded files break nothing, and the Phase 1 exemption for `Migrations/` is enough. The 94 existing integration tests pass, the migration round trip and "no pending model changes" included.
- One migration for the phase: only one plan per wave may add a migration, and a second migration in the same phase gains nothing.

### Pattern 3: Sign-up in one short transaction

**What:** hash first, then `BeginTransactionAsync` on the scoped context, `UserManager.CreateAsync(account)` (the hash was set before), add the consent rows and the queue row, `SaveChangesAsync`, commit.

**Facts measured:** the sequence works; a failing second insert (`SQLite Error 19`, foreign key) rolls the account back, so no account exists without its queue row. The hash is computed before the transaction opens because SQLite lets one writer in at a time. The id is `Guid.CreateVersion7(timeProvider.GetUtcNow())`, which compiles on .NET 10 `[VERIFIED: spike]`.

### Pattern 4: The session cookie without Identity types above DAL

**What:** `AddAuthentication(scheme).AddCookie(scheme)`; the options are set by `AddOptions<CookieAuthenticationOptions>(scheme).Configure<IOptions<TOptions>>(…)`, so no service provider is touched; the events are a scoped class set through `EventsType`, which takes the Application port and `TimeProvider` by constructor.

**Facts measured:**
- `Set-Cookie` in the test host: `rc_session=…; expires=…; path=/; secure; samesite=lax; httponly` with `CookieSecurePolicy.Always` even over HTTP, and the same without `secure` for `SameAsRequest` over HTTP. The cookie value was 475 characters with two claims.
- Cookie authentication **honours the injected `TimeProvider`**: expiry is the injected now plus 30 days; a request at day 14 does not renew, a request at day 16 renews with a new expiry; 31 days after the last renewal the session is gone. The lifetime test can move the test clock.
- The stamp check: `ValidatePrincipal` returns at once while `now - IssuedUtc` is under the interval; otherwise it asks the port; on the same stamp it sets `ShouldRenew = true`, which re-issues the cookie with a new issue time, so the next check is one interval later (one port call per interval, measured); on another stamp it calls `RejectPrincipal` and `SignOutAsync`, the request continues as a visitor, a protected route answers `401`, and the answer deletes the cookie.
- Without an override, .NET 10 answers a protected minimal-API route with `401` (not `302`) `[CITED: learn.microsoft.com/aspnet/core/security/authentication/cookie]`, but the answer still carries `Location: http://localhost/Account/Login?ReturnUrl=…` `[VERIFIED: spike]`. Override `RedirectToLogin` (set `401`) and `RedirectToAccessDenied` (set `403`) in the events class so no answer names a page.
- The `401` body is `application/problem+json` through the existing status-code pages, with `code` added by `CustomizeProblemDetails`.
- Sign-out answers `Set-Cookie: rc_session=; expires=Thu, 01 Jan 1970 …`.
- A cookie issued by one host is read by a second host on the same database file (same key row, same application name) and is refused by a host with another file. One key row is written at the first start; a second start on the same file reuses it.

### Pattern 5: The stored queue

**What:** `outbox_message` holds id, account id, kind, language, state, attempts, due time, taken time. The worker asks for due rows (`state == Pending && due_at <= now`, ordered by due time), then takes each with a conditional update, and treats "0 rows changed" as "another taker has it".

**Facts measured:**
- `Where(id && state == Pending).ExecuteUpdateAsync(set state, taken_at, attempts + 1)` returns 1 for exactly one taker: 300 rows with 8 threads racing each row gave 300 wins, 2100 losses, no error, every row with one attempt, wins spread over all threads, journal mode `wal`.
- Take-back uses the same shape with `taken_at == <the value read>` in the filter: the first taker gets 1, the second 0.
- A sent row is removed with `ExecuteDeleteAsync`.
- `ExecuteUpdateAsync`, `ExecuteDeleteAsync` and `SetProperty` are not in the banned lists and build in DAL with every analyzer on; `SetProperty` needs its arguments named (`propertyExpression:`, `valueExpression:`) for rule `SCR0001`.
- The race took 295 s for 2400 attempts: SQLite makes writers wait. A test of "one taker" races a few tasks on a few rows, never hundreds.
- The "due" query and the order work only with the time convention of Pattern 7.

### Pattern 6: The worker and the mail port

**What:** a `BackgroundService` registered by Application. It is a singleton, and the account port is scoped, so it opens one scope per pass. That needs `IServiceScopeFactory`, `CreateAsyncScope` and `GetRequiredService`, all banned outside CompositionRoot; record 0001 allows a recorded suppression.

**Facts measured:** the worker builds in Application with `[SuppressMessage("ApiDesign", "RS0030:Do not use banned APIs", Justification = …)]` on the constructor, the field and the method that opens the scope; without the attribute on the method the build fails with `RS0030` on `ServiceProviderServiceExtensions`. `PeriodicTimer(period, timeProvider)` drives the poll from the injected clock.

**Design notes:** the token is made when the row is sent (locked), so a retry makes a fresh token and the row holds no secret. The worker must start after the migrator: register Application after DAL (see Pitfall 1). The catcher writes a file name that sorts by time and cannot collide (for example the version 7 id of the row), writes to a temporary name and renames, and its health check proves the folder is writable.

### Pattern 7: One time convention for the model

**What:** `configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>()` in `ConfigureConventions`. It covers nullable properties and Identity's `LockoutEnd` too. Columns become `INTEGER`.

**Facts measured (one context type per variant, because EF Core caches the model per context type):**

| Variant | `<=` | `OrderBy` | `Min` | `ExecuteUpdate` / `ExecuteDelete` by time | Round trip |
|---------|------|-----------|-------|------------------------------------------|------------|
| No convention (`TEXT`) | `InvalidOperationException`: could not be translated | `NotSupportedException`: "SQLite does not support expressions of type 'DateTimeOffset' in ORDER BY clauses" | `NotSupportedException` | fail | exact, offset kept; `==` works |
| Built-in binary converter | wrong with mixed offsets | wrong | — | — | loses precision |
| Built-in string converter | wrong with mixed offsets | wrong | — | — | exact |
| **UTC ticks (`long`)** | correct | correct | correct | correct | exact ticks, offset becomes `+00:00` |
| UTC `DateTime` | correct | correct | correct | correct | exact; uses `DateTime` |

The official limitation list says the same for the plain column and recommends UTC `[CITED: learn.microsoft.com/ef/core/providers/sqlite/limitations]`. On PostgreSQL the convention is dropped or kept in one place in Phase 33.

### Pattern 8: The error shape and the published document

**What:** endpoints answer with `TypedResults.Problem(statusCode, extensions: { ["code"] = ProblemCode.X, ["errors"] = FieldErrorResponseDto[] })`; `AddProblemDetails(o => o.CustomizeProblemDetails = …)` adds a code by status to the answers the framework writes (`401`, `429`, and the header check writes its own through `IProblemDetailsService`).

**Facts measured:**
- Real bodies: `{"type":…,"title":"Bad Request","status":400,"code":"ValidationFailed","errors":[{"field":"password","code":"TooShort","limit":12},{"field":"email","code":"Required"}],"traceId":…}`; enum values travel as pinned names, a null `limit` is left out.
- In the document, the Phase 1 schema transformer for `ProblemDetails` can add both members with `context.GetOrCreateSchemaAsync(typeof(…))` and register the components with `context.Document.AddComponent(id, componentToRegister)`. The components `ProblemCode`, `FieldErrorResponseDto` and `FieldErrorCode` then exist, and the enum transformer of Phase 1 applies to them (pinned names, no `Unknown`). Inside `ProblemDetails` the two members are written inline, not as `$ref`; the generator inlines them anyway.
- `ProducesProblem(status)` puts `application/problem+json` with `ProblemDetails` on an operation; a `204` route has no content.
- **Nullable members of an answer are listed as `required`** in the document, while the JSON contract leaves nulls out. A fourth schema transformer that removes nullable members of `*ResponseDto` types from `required` makes the generated schemas `nullish`, and every real body then parses. Request DTOs keep their `required` list.
- A JSON body that lacks a required member answers **`500` in Development**, because `RouteHandlerOptions.ThrowOnBadRequest` is `true` there; with `services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false)` it answers `400` as a problem body.
- A form body or `text/plain` with the header answers `415` without any product code.
- `EndpointDataSource` lists every mapped route with its methods; the test "every route that is not a `GET` refuses a call without the header" reads it, so a later route is covered without a change of the test.

### Pattern 9: Limits without tripping the tests

**What:** `AddRateLimiter` with one `IRateLimiterPolicy<string>` class per limited group (constructor takes the options), `RequireRateLimiting(policyName)` on the four routes, `RejectionStatusCode = 429`, and `OnRejected` copies `MetadataName.RetryAfter` into `Retry-After` `[CITED: learn.microsoft.com/aspnet/core/performance/rate-limit]`. `UseRateLimiter` comes after `UseRouting` (required for named policies, same source).

**Facts measured:**
- In the test host `Connection.RemoteIpAddress` is `null`, so every request of one host lands in one partition. Limiter state belongs to the host: a derived host (`WithWebHostBuilder` with `UseSetting`) starts with full permits.
- With two permits: `400`, `400`, then `429` with `Retry-After: 600` and the body `{"title":"Too Many Requests","status":429,"traceId":"…","code":"RateLimited"}` as `application/problem+json`; a route without the policy is not affected.
- With the default numbers a host that many tests share runs out (the tenth call of one test class got `429`). So `ResumeApiFactory` sets generous limits for every host, and the one `429` test lowers them for its own host by a setting.
- In the browser tests every call comes from `127.0.0.1` through the dev server: three engines and every test share one partition. `playwright.config.ts` must set high limits, a low hash count and a mail interval of zero by environment variables.

### Pattern 10: The app side

- **Header and cookie:** `ky.create({ headers: { "<header>": "1" } })` adds the header to a `Request` input for `GET` and `POST`, and the request keeps `credentials: "same-origin"` `[VERIFIED: spike]`. The transport is the one place (`transport.ts:131`, `const client = ky.create({`).
- **Generated client:** orval 8.45.0 makes `signIn(dto): Promise<void>` with `useSignIn` and `sign-in-body.zod.ts` for a `POST`, a `ProblemDetails` schema with `code: zod.optional(zod.enum([...]))` and `errors: zod.optional(zod.array(zod.object({ field, code: zod.enum([...]), limit })))`, and the const objects `ProblemCode`, `FieldErrorCode`, `SessionState` `[VERIFIED: spike]`. A map `Record<ProblemCode, translation key>` therefore fails the type check when a code has no text.
- **Mutator:** the generated call of a route with an empty answer (`httpClient<void>(url, { ...options, method: "POST" })`) does not type-check against `HttpClientOptions<T>` under `exactOptionalPropertyTypes` (`TS2379`). Widening the option to `schema?: ZodMiniType<T> | ZodMiniType` (and the same in `validateBody`, returning `result.data as T`) fixes it; type check, ESLint on the file and the 22 tests of `http-client.test.ts` and `generated-mocks.test.ts` pass `[VERIFIED: spike]`. The mutator already returns `undefined` for an empty body without a schema.
- **Mocks:** `generated-mocks.test.ts` lists the mock modules by hand (`schemaOfMock`, one import per tag). The account mocks pass their schemas once they are added there `[VERIFIED: spike]`; `mock-scenarios.ts` imports the generated MSW module per tag in the same way.
- **Session:** one query for `GET session`, asked once when the app opens and not again on window focus (UI contract); the router guards read it; a `401` on any call marks it stale through the query cache's error callback `[ASSUMED: TanStack Query `QueryCache({ onError })`]`.
- **Links:** the pages read the fragment once, keep it in memory and remove it from the address bar with `history.replaceState` `[ASSUMED]`. The verify page posts by itself when it opens; in development React runs effects twice, so the post must be guarded (a mutation started once per token) and the server must answer a second verification of an already verified address with success (Pitfall 6).
- **Translations:** `resources.ts` lists every namespace by hand in `resources` and in its `satisfies` type; new namespaces (`account`, `legal`) are added there in both languages.

### Anti-Patterns to Avoid

- **`AddIdentity`, `AddDefaultIdentity`, `SignInManager`, `MapIdentityApi`:** they register Identity's own cookie schemes and endpoints; the decision is the core services only.
- **A second context or a second migration chain** for Identity or for the keys.
- **Building a link from the request (`Host`, `Request.Scheme`).** Only the public-address setting.
- **A token in the queue row, in a log line, or in a query string.**
- **Moving the test clock to test a link lifetime or the lockout.** Identity reads the system clock (Pitfall 2).
- **Racing hundreds of writers in a SQLite test.**
- **Asserting cookie attributes through the browser's cookie list in WebKit.** Playwright reports `sameSite=None` for WebKit on this machine although the header said `Lax` `[VERIFIED: spike]`; assert the header in an integration test.
- **Writing the contract by hand** to add `code` and `errors`: the transformers do it, and the copy comes from `contract:write`.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Password hashing and verification | A PBKDF2 call of your own | `IPasswordHasher<Account>` through `UserManager` with `PasswordHasherOptions.IterationCount` | Format marker, salt, constant-time compare, and `SuccessRehashNeeded` when the count was raised `[VERIFIED: spike]` |
| Link tokens | A random value in a table | `GenerateEmailConfirmationTokenAsync`, `GeneratePasswordResetTokenAsync`, own `DataProtectorTokenProvider` subclass for the lifetime | Bound to the account, the purpose and the stamp; nothing stored |
| Failed-try counting and lockout | Counters in Application | `AccessFailedAsync`, `IsLockedOutAsync`, `ResetAccessFailedCountAsync` | Atomic with the user row |
| Session cookie protection | An own signed value | Cookie authentication with Data Protection | Key rotation, sliding expiry, deletion |
| Key storage | A table and a repository of your own | `PersistKeysToDbContext<ResumeDbContext>()` | The package is three lines of setup |
| Rate limiting | A dictionary of counters | `AddRateLimiter` with `IRateLimiterPolicy<string>` | Windows, partitions, `Retry-After` metadata |
| Taking a queue row | `SELECT` then `UPDATE`, or a lock | One conditional `ExecuteUpdateAsync` | Atomic on both databases |
| Problem bodies | Writing JSON by hand in middleware | `IProblemDetailsService`, `TypedResults.Problem`, `CustomizeProblemDetails` | One shape, `traceId` added in one place |
| Client types for codes | Hand-typed unions in the app | The generated `ProblemCode` and `FieldErrorCode` | Rule F-11: nobody types the contract by hand |

**Key insight:** every piece that guards a secret already exists in the shared framework; the product code of this phase is rules, wiring and texts.

## Common Pitfalls

### Pitfall 1: Registration order decides whether the first start logs errors
**What goes wrong:** with `AddApi` before `AddDal` (today's order, `Program.cs:8-10`: `builder.Services.AddApi();`, `builder.Services.AddApplication();`, `builder.Services.AddDal(…)` `[VERIFIED: Program.cs:8-10]`), the hosted services start as `DataProtectionHostedService | HealthCheckPublisher | DatabaseMigrator`, the key ring is read before its table exists, and a fresh database logs three errors (`Microsoft.EntityFrameworkCore.Database.Command` 20102, `Microsoft.EntityFrameworkCore.Query` 10100, `KeyRingProvider` 48). The host still starts.
**Why:** `AddAuthentication` calls `AddDataProtection`, which registers its hosted service; hosted services start in registration order.
**How to avoid:** `AddDal` first in `Program.cs`, and inside `AddDal` the migrator before `AddDataProtection`. Measured order then: `DatabaseMigrator | HealthCheckPublisher | DataProtectionHostedService`, no error. Application (the worker) after DAL.
**Warning signs:** error entries at the start of a test host with a new file. Add a test: a fresh host logs no entry at `Error`.

### Pitfall 2: Identity does not use the injected clock
**What goes wrong:** a test moves the test clock by 32 hours and both link tokens are still valid; `LockoutEnd` is the real time plus the span, and the account is still locked after the test clock moved 6 minutes `[VERIFIED: spike]`. Only `SecurityStampValidator` of Identity takes a `TimeProvider`, and it is not used here.
**How to avoid:** make every duration a `TimeSpan` setting (link lifetimes, lockout span), let the expiry tests set one or two seconds and wait in real time; move the test clock only for the cookie lifetime, the stamp interval and the worker's poll. Record the exception in the Time section of the code architecture doc and in record 0005.

### Pitfall 3: WebKit stores a `Secure` cookie from `http://localhost` and never sends it
**What goes wrong:** with `Secure` always, sign-in answers `204`, the cookie is in WebKit's store, and the next call is signed out. Chromium sends it. `[VERIFIED: spike, through the dev server's /api/ forward]` Firefox is documented to treat localhost as an exception `[CITED: developer.mozilla.org/docs/Web/HTTP/Reference/Headers/Set-Cookie]`, not measured.
**How to avoid:** the Development settings file sets "follows the request"; the browser tests run the backend in Development (`playwright.config.ts:28`, `ASPNETCORE_ENVIRONMENT: "Development"` `[VERIFIED: playwright.config.ts:26-29]`), so they get that setting. Without `Secure`, Chromium and WebKit both keep the cookie across a browser restart with the same profile and across a new context with the kept storage state `[VERIFIED: spike]`.

### Pitfall 4: A required-but-nullable member breaks every generated schema
**What goes wrong:** `SessionResponseDto.safeParse({ state: "SignedOut" })` is `false`, and `ProblemDetails.safeParse` of a real field-error body is `false`, so the app would lose `code`, `errors` and the trace id `[VERIFIED: spike]`.
**How to avoid:** the fourth schema transformer of Pattern 8, with a document test that no nullable member of an answer is in `required`, and a component test that parses real bodies.

### Pitfall 5: A token is not URL-safe
**What goes wrong:** a verification token was 264 characters and held `+`, `/` and `=` `[VERIFIED: spike]`.
**How to avoid:** the DAL adapter returns the URL-safe Base64 form and decodes it on the way in, so no layer above knows the raw form `[ASSUMED: WebEncoders.Base64UrlEncode/Decode]`. A test follows a real link from a caught e-mail.

### Pitfall 6: The verification link is not spent by use
**What goes wrong:** `ConfirmEmailAsync` succeeds twice with the same token, because verifying does not change the stamp. The reset token is spent: the second use gives `InvalidToken`, and an older verification token dies with it `[VERIFIED: spike]`.
**How to avoid:** accept it: a second verification inside the 24 hours changes nothing and answers success, which also makes the double post of the verify page harmless. The "works once" criterion is about the reset link. Listed for the owner (row 38).

### Pitfall 7: Lockout must not reveal that an account exists
**What goes wrong:** only an existing account can lock, so an answer that differs after five tries tells an attacker the address has an account.
**How to avoid:** the UI contract shows one text, "too many attempts", for the limiter and for a locked account. Answer a locked account with `429`, the same code and a `Retry-After`, and keep the default sign-in limit per address at or under the lockout tries in the same window, so one client sees the same answer at the same try for a known and an unknown address. A locked account's password is not checked. Listed for the owner (row 39).

### Pitfall 8: `500` instead of `400` for a broken body in Development
See Pattern 8: set `ThrowOnBadRequest = false`, and test a body without a required member in the Development host.

### Pitfall 9: The default `401` still carries a login address
See Pattern 4: override both redirect events.

### Pitfall 10: The key ring is stored unencrypted
**What goes wrong:** every fresh database logs warning `XmlKeyManager` 35 ("No XML encryptor configured"), because an explicit key store turns the default encryption at rest off `[VERIFIED: spike]` `[CITED: learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-storage-providers]`.
**How to avoid:** accept it for the local run, state it in record 0005, and decide the key encryption with the production host. A test that asserts "no warning at start" must allow this one. Listed for the owner (row 36).

### Pitfall 11: A route without a declared success answer becomes `Promise<unknown>`
**How to avoid:** every route declares its answer (`Produces<T>()` or `Produces(204)`), and a document test fails on an operation without a `2xx` answer.

### Pitfall 12: A code the copy does not know drops the whole problem
**What goes wrong:** the generated enum refuses an unknown `code`, `readProblem` returns `undefined`, and the trace id is lost `[VERIFIED: spike]`. The UI contract wants the `failed` text **with** the trace id for an unknown code.
**How to avoid:** `readProblem` tries the generated schema, and on failure tries it again without `code` and `errors`, so the trace id survives `[ASSUMED: not built]`. The contract copy is always updated in the same pull request as a new code (the compare test forces it).

### Pitfall 13: The EF Core package test has a gap
**What goes wrong:** `PackageReferenceTests` matches by prefix: `private const string EfCorePrefix = "Microsoft.EntityFrameworkCore";` with `StartsWith` `[VERIFIED: PackageReferenceTests.cs:54, 88-89]`. The two new packages start with `Microsoft.AspNetCore.`, so the test would not catch them in another project.
**How to avoid:** widen the test to any package whose name contains `EntityFrameworkCore` (a stronger check, not a weaker one), with the two names in DAL's `docs/README.md`.

### Pitfall 14: Limits and the mail interval in shared hosts
See Pattern 9. Also: "the same e-mail at most once a minute" makes a second "send again" in one test send nothing; tests set the interval to zero or use another account.

### Pitfall 15: The log holds SQL, and must hold no address
**What goes wrong:** the host logs every SQL command at `Information`. Parameter values are written as `'?'` as long as sensitive data logging is off `[VERIFIED: spike, the key insert logged @p0='?']`.
**How to avoid:** never call `EnableSensitiveDataLogging`; never put an address into a log message template; add a test that runs sign-up, sign-in and reset and asserts that no captured log entry holds the address, the password or a token.

### Pitfall 16: SQLite now, PostgreSQL later
`Guid` keys are `TEXT` and times are `INTEGER` ticks on SQLite; Phase 33 writes the chain again. Keep every name in the mapping, use no SQLite-only function, and keep the take as one conditional update.

## Code Examples

All of these built in the scratch copy with every analyzer as an error, unless marked otherwise.

### The account entity and the converter (DAL)

```csharp
// SCR0008: public properties come before the private constructor.
internal sealed class Account : IdentityUser<Guid>
{
    public Account(Guid id, string email, string language, DateTimeOffset createdAt)
    {
        Id = id;
        UserName = email;
        Email = email;
        Language = language;
        CreatedAt = createdAt;
    }

    public string Language { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    [Obsolete(message: "For EF Core only.")]
    private Account()
    {
        Language = string.Empty;
    }
}

internal sealed class UtcTicksConverter : ValueConverter<DateTimeOffset, long>
{
    public UtcTicksConverter()
            : base(
                    convertToProviderExpression: value => value.UtcTicks,
                    convertFromProviderExpression: ticks => new DateTimeOffset(ticks: ticks, offset: TimeSpan.Zero))
    {
    }
}
```

### The context and the registration (DAL)

```csharp
// ResumeDbContext : DbContext, IDataProtectionKeyContext
public DbSet<DataProtectionKey> DataProtectionKeys
{
    get { return Set<DataProtectionKey>(); }
}

protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
}

// DalRegistration.AddDal, after the migrator's registration
services.AddIdentityCore<Account>(setupAction: ConfigureIdentity)
        .AddEntityFrameworkStores<ResumeDbContext>()
        .AddDefaultTokenProviders()
        .AddTokenProvider<PasswordResetTokenProvider>(providerName: "PasswordReset");
services.AddDataProtection()
        .SetApplicationName(applicationName: "resume-constructor")
        .PersistKeysToDbContext<ResumeDbContext>();

// ConfigureIdentity: User.RequireUniqueEmail = true; Password.RequiredLength = 12; every Password.Require* = false;
// Lockout.MaxFailedAccessAttempts and DefaultLockoutTimeSpan from the options;
// Tokens.PasswordResetTokenProvider = "PasswordReset".
// PasswordResetTokenProvider : DataProtectorTokenProvider<Account>, constructor
//   (IDataProtectionProvider, IOptions<PasswordResetTokenProviderOptions>, ILogger<DataProtectorTokenProvider<Account>>);
// PasswordResetTokenProviderOptions : DataProtectionTokenProviderOptions (its TokenLifespan is the reset lifetime).
// The default provider's lifetime is DataProtectionTokenProviderOptions.TokenLifespan (the verification lifetime).
// PasswordHasherOptions.IterationCount comes from configuration.
```

### Taking a queue row (DAL)

```csharp
int taken = await context.Set<OutboxMessage>()
        .Where(predicate: message => message.Id == id && message.State == OutboxMessage.Pending)
        .ExecuteUpdateAsync(
                setPropertyCalls: setters => setters
                        .SetProperty(
                                propertyExpression: message => message.State,
                                valueExpression: OutboxMessage.Taken)
                        .SetProperty(propertyExpression: message => message.TakenAt, valueExpression: now)
                        .SetProperty(
                                propertyExpression: message => message.Attempts,
                                valueExpression: message => message.Attempts + 1),
                cancellationToken: cancellationToken);
return taken == 1;
```

### The worker's scope (Application)

```csharp
[SuppressMessage(
        category: "ApiDesign",
        checkId: "RS0030:Do not use banned APIs",
        Justification = "A hosted service is a singleton and opens one scope for each unit of work (record 0001).")]
private async Task RunOnceAsync(CancellationToken cancellationToken)
{
    await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
    IOutboxSender sender = scope.ServiceProvider.GetRequiredService<IOutboxSender>();
    await sender.SendDueAsync(cancellationToken: cancellationToken);
}
// The same attribute is needed on the constructor that takes IServiceScopeFactory and on the field that holds it.
// The loop: using var timer = new PeriodicTimer(period: interval, timeProvider: _timeProvider);
```

### Cookie, limiter and header check without a service provider (API)

```csharp
services.AddAuthentication(defaultScheme: Scheme).AddCookie(authenticationScheme: Scheme);
services.AddOptions<CookieAuthenticationOptions>(name: Scheme)
        .Configure<IOptions<SessionOptions>>(configureOptions: ConfigureCookie);
services.AddScoped<SessionEvents>();          // cookie.EventsType = typeof(SessionEvents)
services.AddAuthorization();
services.AddOptions<SessionOptions>().BindConfiguration(
        configSectionPath: "Session",
        configureBinder: binder => binder.BindNonPublicProperties = true);
services.Configure<RouteHandlerOptions>(configureOptions: options => options.ThrowOnBadRequest = false);

// ConfigureCookie: Cookie.Name, Cookie.HttpOnly = true, Cookie.SameSite = SameSiteMode.Lax, Cookie.Path = "/",
// Cookie.SecurePolicy from the setting, ExpireTimeSpan, SlidingExpiration = true.
// Sign-in: HttpContext.SignInAsync(Scheme, principal, new AuthenticationProperties { IsPersistent = true }).

internal sealed class SignInLimitPolicy : IRateLimiterPolicy<string>
{
    // constructor(IOptions<RateLimitOptions>)
    public RateLimitPartition<string> GetPartition(HttpContext httpContext)
    {
        return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "no-address",
                factory: _ => new FixedWindowRateLimiterOptions { PermitLimit = …, Window = …, QueueLimit = 0 });
    }
}
// limiter.AddPolicy<string, SignInLimitPolicy>(policyName: "sign-in"); limiter.RejectionStatusCode = 429;
// limiter.OnRejected: context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter)
//   -> context.HttpContext.Response.Headers.RetryAfter = seconds, rounded up.

// Pipeline (UseApi), measured in this order:
// UseExceptionHandler, UseStatusCodePages, UseRouting, UseHttpLogging, UseExceptionHandler,
// UseRateLimiter, UseMiddleware<RequestHeaderMiddleware>, UseAuthentication, UseAuthorization, endpoints.
// RequestHeaderMiddleware(RequestDelegate next, IProblemDetailsService problems) writes
// ProblemDetails { Status = 400, Extensions["code"] = ProblemCode.RequestHeaderMissing }.
```

### The document transformers (API, `OpenApiContract`)

```csharp
// Inside the ProblemDetails branch of the schema transformer (now async):
OpenApiSchema code = await context.GetOrCreateSchemaAsync(
        type: typeof(ProblemCode), parameterDescription: null, cancellationToken: cancellationToken);
OpenApiSchema error = await context.GetOrCreateSchemaAsync(
        type: typeof(FieldErrorResponseDto), parameterDescription: null, cancellationToken: cancellationToken);
context.Document?.AddComponent(id: nameof(ProblemCode), componentToRegister: code);
context.Document?.AddComponent(id: nameof(FieldErrorResponseDto), componentToRegister: error);
schema.Properties[key: "code"] = new OpenApiSchemaReference(
        referenceId: nameof(ProblemCode), hostDocument: context.Document);
schema.Properties[key: "errors"] = new OpenApiSchema
{
    Type = JsonSchemaType.Array,
    Items = new OpenApiSchemaReference(referenceId: nameof(FieldErrorResponseDto), hostDocument: context.Document),
};

// The fourth schema transformer:
private static Task LeaveNullableMembersOfAnswersOptional(
        OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
{
    if (schema.Required is not null
            && context.JsonTypeInfo.Type.Name.EndsWith(value: "ResponseDto", comparisonType: StringComparison.Ordinal))
    {
        foreach (string name in context.JsonTypeInfo.Properties
                .Where(predicate: property => property.IsGetNullable)
                .Select(selector: property => property.Name))
        {
            schema.Required.Remove(item: name);
        }
    }

    return Task.CompletedTask;
}
```

### The mutator's option type (app, `src/api/http-client.ts`)

```ts
export type HttpClientOptions<T> = RequestInit & {
  schema?: ZodMiniType<T> | ZodMiniType;
};
// validateBody takes the same union and returns `result.data as T`.
```

### Still signed in after the browser closed (e2e)

```ts
const state = await context.storageState();
await context.close();
const second = await browser.newContext({ storageState: state });
// open /account in `second`: still signed in. Measured on Chromium and WebKit without Secure.
```

## Change Inventory: rules, docs, tests and proofs that must follow

Paths are from the repository root; `…/` stands for `src/backend/resume-constructor-core/`.

| File | What changes |
|------|--------------|
| `…/Directory.Packages.props`, `…/ResumeConstructor.Core.DAL/ResumeConstructor.Core.DAL.csproj`, three `packages.lock.json` (DAL, CompositionRoot, IntegrationTests) | The two pins and references |
| `…/ResumeConstructor.Core.slnx`, two new project folders with `docs/README.md` (Responsibility, Allowed dependencies, Rules) and lock files | `Integration.Abstractions`, `Integration.<name>`; `ProjectDocumentationTests` fails until the docs exist |
| `…/ResumeConstructor.Core.CompositionRoot/Program.cs`, its project file, `appsettings.json`, `appsettings.Development.json`, `docs/README.md` | `AddDal` first; the new registrations; the new settings and the local defaults; start refusals outside Development (public address, cookie setting, local catcher) |
| `…/ResumeConstructor.Core.DAL/` (`DalRegistration.cs`, `Persistence/ResumeDbContext.cs`, new `Migrations/*_<name>.cs` with designer and snapshot, `docs/README.md`) | Identity, key store, entities, convention, the two package names in the docs |
| `…/ResumeConstructor.Core.DAL.Abstractions/`, `…Application.Abstractions/`, `…Application/`, `…API/`, `…API.Abstractions/` and each `docs/README.md` | Ports, use cases, worker, embedded texts, endpoints, contract types; Application's project file gains `Integration.Abstractions` and the embedded resources |
| `…/ResumeConstructor.Core.API/ApiRegistration.cs`, `OpenApi/OpenApiContract.cs`, `ApiRoutes` | Pipeline (`app.UseExceptionHandler(); app.UseStatusCodePages(); app.UseRouting(); app.UseHttpLogging(); app.UseExceptionHandler();` `[VERIFIED: ApiRegistration.cs:56-60]` gains four steps), nine routes, transformers |
| `…/ArchitectureTests/Projects/PackageReferenceTests.cs` | Widened as Pitfall 13 says |
| `…/ArchitectureTests/Sources/SourceFileTests.cs` | No change: `EditorConfigFiles_InTheRepository_MarkOnlyTheMigrationsFolderAsGenerated` `[VERIFIED: SourceFileTests.cs:39-45]` stays true; it failed in the scratch copy only for the probe sections added there, which shows it guards the rule |
| `…/ArchitectureTests/Types/ContractTypeTests.cs` | No change: the new types follow `_dtoSuffixes = ["RequestDto", "ResponseDto"]` `[VERIFIED: ContractTypeTests.cs:101]` and "Unknown = 0"; `FieldErrorResponseDto` passed |
| `…/IntegrationTests/Infrastructure/ResumeApiFactory.cs` | Mail folder, public address, low hash count, generous limits, document versions for every host (today it sets the database path only, `ResumeApiFactory.cs:57-59`) |
| `…/IntegrationTests/OpenApi/ApiContractTests.cs` (391 lines, limit 500) | New document tests go into a new test class, not into this file |
| `…/IntegrationTests/Http/ProblemDetailsTests.cs` | Existing answers gain `code` where `CustomizeProblemDetails` adds one; check its exact-body assertions |
| `…/build/BannedSymbols*.txt`, `…/build/README.md` | Optional and stronger: ban `Guid.CreateVersion7()` without an argument (it reads the system clock) with a proof that the entry resolves |
| `src/backend/docs/code-architecture.md` | Layer graph text (the two projects are already rows of the table, lines 12-26); Type rules lines 76-78 ("No entity and no options class exists yet. An entity will have private setters and a constructor that takes every required value; the parameterless constructor an ORM needs is private and marked `[Obsolete]`. An options class will have private setters and be bound with `BindNonPublicProperties`." `[VERIFIED: code-architecture.md:76-78]`) rewritten with the one exemption; Published contract line 125 ("An error answer is described as `ProblemDetails` with the member `traceId`." `[VERIFIED: code-architecture.md:125]`) replaced, plus "a nullable member of an answer is optional" and "every route declares its answer"; Time (the Identity exception); Errors; Health checks (the catcher); a new section on sessions and request protection; Review checklist |
| `src/backend/docs/testing.md` | Mail folder per host, limits, short lifetimes with real waiting, the small race test |
| `src/backend/docs/decisions/0005-….md`, `0006-….md`, `src/backend/AGENTS.md` | Two records (with `Status:`, Context, Decision, Consequences), the projects table, the record list |
| `docs/architecture/decisions/0004-….md` (new) and `docs/architecture/README.md`; `0003-one-address-and-the-api-contract.md` | The error shape and the cross-site rule; 0003 says "An error is a problem body (`ProblemDetails`) with a trace id." (line 48) and "No e-mail exists yet." (line 85) `[VERIFIED: 0003:48, 85]`: a successor record or a status note, as the documentation rules allow |
| `README.md` ("Local data", lines 66-83) and `docs/workflow/verification.md` | Where the caught e-mails are; nothing new to install |
| `.gitignore` | No change: `/.local/` already covers `.local/mail/` `[VERIFIED: .gitignore:3]` |
| `src/frontend/user-app/contract/api.json`, `src/api/generated/**`, `public-dev/mockServiceWorker.js` | Written by `contract:write`, `generate:api`, `generate:worker` |
| `src/frontend/user-app/src/api/` (`transport.ts`, `http-client.ts`, `errors.ts`, `request-display-state.ts`, `index.ts`, `mock-scenarios.ts`, `generated-mocks.test.ts`, their tests) | Header; option type; problem code and field codes in the display state; account calls and the session query; mocks listed by hand |
| `src/frontend/user-app/docs/rules.md` (rule "Request failures go through one typed error family and one display mapper", lines 298-309: "…returns a kind (`failed`, `offline`, `timed-out` or `invalid-response`) and the trace id when the server sent one, and no text") and `docs/rule-matrix.md` row F-14 (line 58) | Rule text, matrix row and proofs change together; `check:matrix` reads the row |
| `src/frontend/user-app/src/app/` (`router.tsx`, `page-header.tsx`, `query-client.ts`), `src/features/account/`, `src/features/legal/`, `src/shared/ui/`, `src/shared/i18n/resources.ts` and `locales/<language>/*.json` | Routes and guards, header links, new parts, new namespaces in both languages |
| `src/frontend/user-app/playwright.config.ts`, `e2e/` (a mail helper, new spec files), `e2e/database-folder.ts` | Mail folder beside the database, public address `http://localhost:5174`, limits, hash count, mail interval |
| `src/frontend/user-app/docs/README.md` | Structure and the first paragraph ("The app's first screen is the start screen at `/`…") |
| `.github/workflows/*`, `WorkflowTests` | No change expected: no new job, tool or path |

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| Cookie authentication redirects an API call to a login page | Known API endpoints answer `401` and `403` | ASP.NET Core 10 `[CITED: learn.microsoft.com/aspnet/core/security/authentication/cookie]` | The status is right by default; the `Location` header is still set, so the events are overridden anyway |
| PBKDF2-HMAC-SHA512 at 210,000 (older OWASP text) | 220,000 `[VERIFIED: OWASP cheat sheet source, line "PBKDF2-HMAC-SHA512: 220,000 iterations"]` | Read on 2026-12-30 | The configuration value; Identity's default is `100000` `[CITED: identity-configuration]` |
| `ExecuteUpdate` with an expression of setters | A setters builder (`Action<UpdateSettersBuilder<T>>`) declared on `EntityFrameworkQueryableExtensions` | EF Core 10 `[VERIFIED: spike]` | Named arguments as in the example |
| Fixed-window `Retry-After` taken from the window length | Computed to the next window boundary | ASP.NET Core 11 only `[CITED: learn.microsoft.com/aspnet/core/performance/rate-limit]` | On 10 the header is the window length (measured `600` for a ten-minute window) |

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | Firefox sends a cookie without `Secure` on `http://localhost` like the other engines, and treats `Secure` on localhost as MDN says | Pitfall 3 | Low: the Development setting sends no `Secure`; CI proves Firefox |
| A2 | `WebEncoders.Base64UrlEncode`/`Decode` is the URL-safe form to use | Pitfall 5 | Low: any URL-safe encoding of the token works |
| A3 | A project reference changes the lock file of the referencing projects | Standard Stack | Low: `--force-evaluate` rewrites whatever changes; plans must list the files |
| A4 | The rate limiter's windows run on the system clock, not on the injected one | Pattern 9 | Low: tests lower permits and never wait for a window |
| A5 | Idle partitions of the limiter are removed by the framework, so many addresses do not grow memory without bound | Security Domain | Medium for production; revisited with the proxy in Phase 33 |
| A6 | The query cache's error callback of TanStack Query is the place to mark the session stale on `401` | Pattern 10 | Low: another hook in the api module does the same |
| A7 | `history.replaceState` removes the fragment without a navigation of the router | Pattern 10 | Low: a component test proves it |
| A8 | The retry of `readProblem` without `code` and `errors` keeps the trace id | Pitfall 12 | Low: a component test proves it |
| A9 | 220,000 iterations cost about 0.11 s here (between the measured 0.105 s at 210,000 and 0.295 s at 600,000) | Summary | Low |
| A10 | The coverage of the new assemblies reaches the gate with the tests listed in the test map | Validation Architecture | Medium: not measured; the worker's retry, park and take-back branches and the catcher's failure branch need tests of their own |

## Open Questions (RESOLVED)

1. **Which iteration count?** RESOLVED: 220,000 in `appsettings.json`, because the locked decision says "the count OWASP names when the phase is planned" and the source text says 220,000 today; test hosts and the browser tests set a low count (for example 1,000). A hash made with a lower count verifies as `SuccessRehashNeeded`; the adapter then stores a new hash at that sign-in.
2. **Scoped or singleton account services?** RESOLVED: scoped, because Identity's store needs the scoped context and a hand-built `UserManager` needs a service provider. The queue adapter stays on the factory.
3. **Which base class for the context?** RESOLVED: `DbContext` with `IDataProtectionKeyContext`; the account is mapped by hand, so no Identity context base class and no unused tables.
4. **Which Identity columns?** RESOLVED: phone and two-factor columns are left out with `Ignore`; a later phase adds them by migration if a second factor comes. Listed for the owner (row 41).
5. **How is a lifetime tested when Identity uses the system clock?** RESOLVED: durations are `TimeSpan` settings; expiry tests use a second or two and wait; the exception is written into the Time rule and record 0005 (row 40).
6. **Is a used verification link an error?** RESOLVED: no; see Pitfall 6 (row 38).
7. **What does a locked account get?** RESOLVED: `429`, the limiter's code and `Retry-After`; see Pitfall 7 (row 39).
8. **Where is "once a minute per e-mail" stored?** RESOLVED: in the database, as the time of the last queued e-mail per account and kind (a sent row is deleted, so the queue cannot answer). Two nullable times on the account, or a small table keyed by account and kind, are both inside the discretion; the simplest is one row per account and kind, written in the transaction that queues the e-mail.
9. **How does sign-in for an unknown address cost one password check?** RESOLVED: the adapter verifies the given password against one fixed hash made at start with the configured count, and discards the result.
10. **One migration or several?** RESOLVED: one, in one early plan, with all tables and the time convention.
11. **Does the phase need a new frontend rule?** RESOLVED: no new row; F-14 changes. The header is one line of the transport with a component test, and the server-side test is the guard.
12. **Do the workflows change?** RESOLVED: no; the browser tests get their new settings from `playwright.config.ts`.
13. **Is the key ring encrypted at rest?** RESOLVED for this phase: no (Pitfall 10); the decision belongs to the production host (row 36).
14. **Where does `code` come from on answers the framework writes?** RESOLVED: `CustomizeProblemDetails` adds a code by status when none is set (`401`, `429`; the plan decides `400`, `404`, `415`, `500`); `code` stays optional in the document.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | Backend build, tests, `dotnet ef` | ✓ | 10.0.404 | — |
| `dotnet-ef` local tool | The migration | ✓ | 10.0.16 (`.config/dotnet-tools.json`) | — |
| Node, pnpm | App checks | ✓ | 24.22.1, 12.15.0 | — |
| Playwright Chromium | Component tests, e2e | ✓ | build 1248 | — |
| Playwright WebKit | e2e | ✓ | build 2370 | — |
| Playwright Firefox | e2e | ✗ (`spawn UNKNOWN` on launch) | build 1555 installed | CI runs it |
| Docker, a database server, a mail program | — | not needed | — | SQLite file, mail files |
| nuget.org | Restore of two packages | ✓ | — | — |

**Missing dependencies with no fallback:** none. **Missing with fallback:** Firefox locally (CI). The frontend proofs that fail on Windows are the ones `docs/workflow/verification.md` names. A developer's existing `.local/data/resume-constructor.db` gets the new migration at its next start; nothing is to be done by hand.

## Validation Architecture

### Test Framework

| Property | Value |
|----------|-------|
| Backend framework | xUnit v3 `[4.0.2]` on Microsoft.Testing.Platform, Shouldly `[4.3.0]`, `Microsoft.AspNetCore.Mvc.Testing [10.0.13]` |
| Frontend framework | Vitest 5.0.5 (projects `tooling` and `component`), Playwright 1.64.1 |
| Backend quick run | `dotnet test --project <TestProject> -c Release --filter-class "*<Class>"` |
| Frontend quick run | `corepack pnpm exec vitest run --project component <path>` |

### Narrowest command per area (while the phase is built)

Backend commands run from `src/backend/resume-constructor-core/`; frontend commands from `src/frontend/user-app/`.

| Area changed | Command |
|--------------|---------|
| Pins, a new project | `dotnet restore ResumeConstructor.Core.slnx --force-evaluate`, then `dotnet build <Project> -c Release --no-restore` |
| One production project | `dotnet build <Project> -c Release` |
| The model or the migration | `dotnet ef migrations has-pending-model-changes --project ResumeConstructor.Core.DAL --startup-project ResumeConstructor.Core.DAL --configuration Release`, then `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*MigrationChainTests"` |
| Time convention, queue | `… --filter-class "*<Queue or time test class>"` |
| Account adapter, use cases, routes | `… --filter-class "*<Account test class>"` |
| Cookie, `401`, header check, limiter | `… --filter-class "*<Session or protection test class>"` |
| Worker and catcher | `… --filter-class "*<Mail test class>"` |
| The document and the copy | `… --filter-class "*ApiContractTests"` and the new document test class |
| Error bodies | `… --filter-class "*ProblemDetailsTests"` |
| Package and project rules | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class "*PackageReferenceTests"`, `"*ProjectDocumentationTests"`, `"*ContractTypeTests"`, `"*SourceFileTests"` |
| Markdown, records, links | `… --filter-class "*DecisionRecordTests"`, `"*MarkdownLinkTests"`, `"*AgentIndexTests"` |
| Contract copy and client | start the backend on a free port, `corepack pnpm run contract:write`, `corepack pnpm run generate:api`, `corepack pnpm run generate:worker`, `corepack pnpm run typecheck` |
| The api module | `corepack pnpm exec vitest run --project component src/api` |
| A screen or a `shared/ui` part | `corepack pnpm exec vitest run --project component <folder>` |
| Lint of changed files | `corepack pnpm exec eslint --max-warnings 0 <paths>` |
| Translations | `corepack pnpm run check:translations` |
| App docs and the matrix | `corepack pnpm run format:check`, `corepack pnpm run check:matrix` |
| One e2e file | `corepack pnpm exec playwright test e2e/<file> --project=chromium` (then `--project=webkit`) |

After a fix, run again only what failed, with `--filter-method "*<Method>"` or the test file.

### Phase Requirements → Test Map

| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| ACCT-01-a | Sign-up stores the account, two consent rows and one queue row; the answer is the same for a new, a known verified and a known unverified address | integration | `--filter-class "*<SignUp tests>"` | ❌ Wave 0 |
| ACCT-01-b | Refusals: no acceptance, old document version (own code), short and long password, bad address; field errors with codes and values | integration | same | ❌ Wave 0 |
| ACCT-01-c | A failure after the account insert leaves no account | integration | same | ❌ Wave 0 |
| ACCT-01-d | The form: no request without the tick; field texts from codes | component | `vitest run --project component src/features/account` | ❌ Wave 0 |
| ACCT-02-a | The worker writes one file per e-mail in the account's language; the link starts with the public address and carries id and token in the fragment | integration | `--filter-class "*<Mail tests>"` | ❌ Wave 0 |
| ACCT-02-b | The link's `POST` verifies; a second use answers success; a broken or expired token gives the one code | integration (short lifetime, real wait) | `--filter-class "*<Verify tests>"` | ❌ Wave 0 |
| ACCT-02-c | Queue: one taker under a small race; take-back after the time-out; retry with a later due time; parked after N tries; sent row deleted; due order | integration | `--filter-class "*<Queue tests>"` | ❌ Wave 0 |
| ACCT-02-d | Sign up, read the caught e-mail, follow the link, see "verified" | e2e | `playwright test e2e/<file> --project=chromium` | ❌ Wave 0 |
| ACCT-03-a | Sign-in sets the cookie with `httponly`, `samesite=lax`, `path=/`, an expiry 30 days ahead, `secure` by the setting; wrong password and unknown address give the same code; unverified gives its code only after the right password; five failures lock | integration | `--filter-class "*<SignIn tests>"` | ❌ Wave 0 |
| ACCT-03-b | Sliding lifetime and the stamp interval on the test clock | integration | `--filter-class "*<Session tests>"` | ❌ Wave 0 |
| ACCT-03-c | A second host on the same file reads the cookie | integration | same | ❌ Wave 0 |
| ACCT-03-d | Sign in, close the context, open a new one with the kept state, still signed in | e2e (three engines in CI) | `playwright test e2e/<file>` | ❌ Wave 0 |
| ACCT-04-a | Sign-out deletes the cookie; `GET session` says signed out; a protected route answers `401` problem with no `Location` | integration | `--filter-class "*<Session tests>"` | ❌ Wave 0 |
| ACCT-04-b | Sign out from the header; `/account` sends to `/sign-in` | e2e | `playwright test e2e/<file>` | ❌ Wave 0 |
| ACCT-05-a | Forgot-password answers the same for any address; the reset sets the password, verifies the address, changes the stamp; the second use fails; an older session gets `401` after the interval | integration | `--filter-class "*<Reset tests>"` | ❌ Wave 0 |
| ACCT-05-b | The whole reset in the browser | e2e | `playwright test e2e/<file>` | ❌ Wave 0 |
| ACCT-08-a | `/terms` and `/privacy` show the draft notice and the version name in both languages | component + e2e | `vitest run --project component src/features/legal` | ❌ Wave 0 |
| PROTECT-a | Every mapped route that is not a `GET` answers `400` with the code without the header | integration | `--filter-class "*<Protection tests>"` | ❌ Wave 0 |
| PROTECT-b | `429` with `Retry-After` and the code on a host with low limits | integration | same | ❌ Wave 0 |
| PROTECT-c | A fresh host logs no error; no captured log entry holds an address, a password or a token after the full flow | integration | `--filter-class "*<Log tests>"` | ❌ Wave 0 |
| PROTECT-d | Outside Development the host refuses to start without the public address, with a cookie setting other than "always", or with the catcher not allowed by name | integration | `--filter-class "*<Startup tests>"` | ❌ Wave 0 |
| TIME-a | A comparison, an order and a minimum on a stored time, with mixed offsets | integration | `--filter-class "*<Time tests>"` | ❌ Wave 0 |
| CONTRACT-a | The copy equals the served document; `ProblemDetails` has `code` and `errors`; no nullable member of an answer is required; every operation has a `2xx` answer | integration | `--filter-class "*ApiContractTests"` and the new class | ✅ extend with a new class |
| CONTRACT-b | Every generated mock passes its schema; real problem bodies parse; an unknown code keeps the trace id | component | `vitest run --project component src/api` | ✅ extend |
| F-14 | The display state carries kind, trace id, problem code and field codes, and no text | component | `vitest run --project component src/api/request-display-state.test.ts` | ✅ change |

### Sampling Rate

- **Per task commit:** the narrowest command of the area.
- **Per wave merge:** the test classes or folders of every area the wave touched; never the full suite.
- **Phase gate (once, at the end, by the caller):**
  1. `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode`
  2. `dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-restore`
  3. `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build`
  4. The coverage measure of `src/backend/docs/testing.md` (90% of lines, 80% of branches)
  5. In `src/frontend/user-app/`: `corepack pnpm install --frozen-lockfile`, `corepack pnpm check` (on Windows the scripts of `check:static` one by one past the known proof failures), `corepack pnpm run test:e2e` (Chromium and WebKit here)
  6. The CI run of the pull request is the final word for Firefox and for the Linux-only proofs.

### Wave 0 Gaps

- [ ] `ResumeApiFactory`: mail folder, public address, low hash count, generous limits, document versions — before any account test
- [ ] A test helper that reads the caught e-mails of a host and returns the link
- [ ] The backend test classes of the map above (all new)
- [ ] `e2e/` mail helper and the settings in `playwright.config.ts`
- [ ] Account mocks in `generated-mocks.test.ts` and `mock-scenarios.ts`
- [ ] No framework install

## Security Domain

### Applicable ASVS Categories (level 1)

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | yes | Identity's hasher (PBKDF2-HMAC-SHA512, 220,000), 12 to 128 characters with no composition rule, lockout, per-address limits, no account enumeration, single-use reset token with a one-hour life |
| V3 Session Management | yes | Cookie authentication: `HttpOnly`, `SameSite=Lax`, `Secure` outside Development, 30 days sliding, stamp check, sign-out deletes the cookie, a reset ends every session |
| V4 Access Control | yes (first protected route) | `RequireAuthorization` with `401` problem bodies; per-user data rules come in Phase 4 |
| V5 Input Validation | yes | Rules in Application by hand, repeated with Zod in the app; JSON only (`415` otherwise); strict JSON settings of Phase 1 |
| V6 Cryptography | yes | Data Protection only; no own cryptography; keys in the database, unencrypted at rest for now (row 36) |
| V7 Errors and Logging | yes | Problem bodies with codes and no text; no address, password, token or link in a log; SQL parameters stay redacted |
| V13 API | yes | Custom header on every state-changing route, with a test over the route list |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Cross-site request with the user's cookie | Tampering | `SameSite=Lax`, JSON-only bodies, the required custom header (a cross-site page cannot set it without a preflight the server never allows) |
| Account enumeration through answers or timing | Information disclosure | Same answers for sign-up, forgot and send-again; one code for wrong address or password; one dummy hash check; slow work in the queue; lockout answered like the limiter |
| Password guessing | Elevation of privilege | Lockout per account, limit per address |
| Stolen or scanned link | Spoofing | Token in the fragment, used by `POST`, short life; reset token spent by the stamp change |
| Link pointing at an attacker's host | Spoofing | Links built from the public-address setting only |
| Session kept after a password change | Elevation of privilege | Stamp in the cookie, checked at an interval |
| Secrets in logs | Information disclosure | A log test over the full flow |
| Many partitions in the limiter (spoofed addresses) | Denial of service | The address of the connection only; noted by the docs as a risk of per-address partitions `[CITED: learn.microsoft.com/aspnet/core/performance/rate-limit]`; revisited with the proxy in Phase 33 |
| Token theft from browser storage | Information disclosure | No token in storage; the cookie is `HttpOnly` (the page's script could not read it, measured) |

## Project Constraints (from AGENTS.md and the indexed docs)

- Rules are enforced by tools; a check is never weakened. An exemption is recorded where its rule names the place (here: record 0005 and the type rules for the account entity; the `[SuppressMessage]` with its justification on the worker).
- Repository docs are tool-neutral and name no AI tool or agent. Use "versions" (v1, v2), never "MVP".
- Every change goes through a feature branch and a pull request; the owner merges.
- Every relative link in a doc points at an existing file with the same casing; every doc is reached from the root index; a decision record is `NNNN-short-name.md` with a `Status:` line and the sections Context, Decision and Consequences.
- Backend: exact pins with locked restore; analyzers as errors (named arguments, 120-character lines, member order); only DAL references an EF Core package; raw SQL and `EnsureCreated` are banned; no service resolution outside CompositionRoot; an implementation project has one public type; every project has `docs/README.md`; tests go through the real host, are named `Method_State_Expected`, and never change the process environment; time comes from the injected `TimeProvider`.
- Frontend: layers app shell, features, shared, api; a module is imported through its `index.ts`; kebab-case files, named exports, TSDoc on every export; screen text only in the translation files, in both languages; the generated client is never edited; every rule has a matrix row with its proof.
- Tests while the phase is built: only what changed. The full suite runs once at the end.

## Questions for the owner (rows for `.planning/QUESTIONS.md`, continuing at 36)

| # | Phase | Kind | Question | Assumed | Cost of change |
|---|-------|------|----------|---------|----------------|
| 36 | 2 | decision | The Data Protection keys are stored in the database without encryption at rest (the framework warns at each first start). Are they to be encrypted with a key of the production host? | Not encrypted on the local run; decided with the production host (Phase 33 or 34) | medium |
| 37 | 2 | decision | The password hash uses 220,000 iterations of PBKDF2-HMAC-SHA512, the count OWASP names on 2026-12-30; a sign-in costs about 0.1 s of processor time on the developer machine. Keep it? | 220,000 in configuration; an older hash is renewed at the next sign-in | small |
| 38 | 2 | decision | A verification link can be used again inside its 24 hours; the second use changes nothing and answers success. Only the reset link is spent by use. Accept? | Yes | small |
| 39 | 2 | decision | A locked account gets the same answer as the rate limit ("too many attempts", `429`), and the default sign-in limit per address equals the lockout tries, so one client cannot tell whether an address has an account. Probing from many addresses can still tell. Accept, or answer a locked account like a wrong password? | Same answer as the rate limit | small |
| 40 | 2 | check | The lifetimes of the links and the lockout time are counted by the library on the system clock, not on the injected clock; this is a recorded exception to the time rule, and its tests wait in real time with short lifetimes. | Accepted and recorded | small |
| 41 | 2 | decision | The account table leaves out the library's phone and second-factor columns; a later version adds them when a second factor is built. | Left out | small |

## Sources

### Primary (HIGH confidence)
- Scratch copy of the repository at `feature/02-accounts`, built and run on this machine: restore, build, `dotnet ef`, 35 architecture tests, 94 integration tests, probe tests through the real host, a stand-alone probe program for the time convention and the queue race, two backends and two dev servers for the cookie probe with Playwright on Chromium and WebKit, orval generation, type check, ESLint and component tests of the api module.
- nuget.org: flat-container version lists, registration (publish dates), nuspec files of both packages.
- Repository files quoted with their lines in the text.

### Secondary (MEDIUM confidence; official pages read in this session)
- https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html and its source file in `OWASP/CheatSheetSeries` — iteration counts
- https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations — query limits, migration lock
- https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-storage-providers — EF Core key store, the encryption-at-rest warning
- https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration — defaults of lockout, password, user and hasher options
- https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie — events class, `ValidatePrincipal`, persistence, the .NET 10 note on API endpoints
- https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit — order, `OnRejected`, partitions, the address risk
- https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Set-Cookie — `Secure` and localhost, `SameSite=Lax`

The planning tool's classifier rates a fetched page as LOW by itself. Every cited claim that a plan step depends on was also measured, except the entries of the Assumptions Log.

### Tertiary (LOW confidence)
- None used.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH — both packages restored, built and run with the repository's rules; lock-file effects measured.
- Architecture: HIGH for the backend patterns (each built under the analyzers and run through the host); MEDIUM for the app patterns (generation, types and two test files run; guards and screens not built).
- Pitfalls: HIGH — each measured pitfall has its failing output in this session; Firefox behaviour is cited only.

**What was not measured:** Firefox; the coverage of the new code; the screens, the router guards and the fragment handling; the fallback of `readProblem`; the URL-safe encoding; lock-file effects of the two new projects; a real e-mail file written by a catcher.

**Research date:** 2026-12-30
**Valid until:** 2027-01-29 for the stack and the patterns; the OWASP count and the package patch are read again if planning starts later than that.
