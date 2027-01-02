# Roadmap: Resume Constructor

## Overview

Resume Constructor reaches v1, its first public version, in 34 phases. The order is the owner's build order, in
five parts. Phases 1 to 20 build the main features: accounts, the experience library, resumes that select from
it, the PDF and DOCX files, releases, compare, history, the application log, the quality checks, and the
export and deletion of an account. Phases 21 to 25 add the AI features. Phases 26 to 30 add plans and limits
with a payment emulation, which stands in for a payment service. Phases 31 and 32 connect the real payment
provider. Phases 33 and 34 come last, by the owner's choice: they move the data from SQLite to PostgreSQL, put
the product into containers, start it with one docker-compose command, and run it for real users on a Docker
host, with backups. The foundation
that is already in the repository (the backend host, the single-page app, the code rules and CI) is not built
again: a backend layer project is created by the first phase that needs it. Each of the 81 requirements of v1
maps to exactly one phase.

**Where the work runs.** The browser does all it can. This is the owner's choice after the research in
`.planning/research/CLIENT-SIDE.md` (its Option C), made against the recommendation of that research, to keep
the server load low.

- The browser builds a resume from the library with one resolver, draws the live preview, builds the PDF (the
  Typst compiler as WebAssembly, in a Web Worker) and the DOCX (a JavaScript DOCX writer), and runs the checks
  and the compare.
- The rules of the model are written once, in TypeScript, in the browser. The server has no resolver and builds
  no file.
- The server stores data and files in one database, through Entity Framework Core (EF Core): SQLite until
  Phase 33, PostgreSQL from then on. It keeps each user's data apart, writes the change log, calls the AI,
  takes payments and sends e-mail. It enforces only what it can see in the stored data: how many resumes and
  releases a user has, the AI use, and a release whose stored content still holds unconfirmed AI content.
- A block that runs only in the browser (a paid output, the block on a final download of unconfirmed AI
  content) holds for the app as shipped, not against a user who changes the code in their own browser. The
  owner accepts this.

**Risks first.** Building files in the browser is the least proven part of this choice. So the PDF phase is
Phase 7, straight after the first resolver and before rewording and derived resumes. Its first success criteria
prove that the browser build of Typst compiles the fixture resume on Chromium, Firefox and WebKit, inside the
page's security policy and inside a size limit for the first load. If the proof fails, the owner decides again
where the files are built, before more is built on this route.

**Docker and PostgreSQL last.** By the owner's choice, docker-compose, the container images and the run on a
Docker host are the last two phases, after the real payment provider. The development machine has no Docker,
so PostgreSQL arrives together with Docker, in Phase 33; this is the owner's choice too. Phases 1 to 32 are
built and proved on a local run without Docker: the backend and the web app are started directly on the
developer's machine, and the data is in a SQLite database file, which the backend reaches through EF Core. The
backend's tests use SQLite too. Phase 33 switches the EF Core provider to PostgreSQL, and from then on
PostgreSQL is the only database of the product. That is a schema move, not a data move: there is no user data
before the launch, so nothing is copied from SQLite. This order has a price:

- There is no hosted run and no backup before Phase 34. Nothing can be shown to outside users before then,
  unless a host is set up by hand.
- What shows only in Linux containers (fonts and other static files, file paths, how the web server sends
  files) is found in Phase 33, after every feature is built.
- What differs between SQLite and PostgreSQL is found in Phase 33 too: how text is compared and sorted (upper
  and lower case), date and time types, decimal numbers, locking, and transactions under load. SQLite lets one
  writer in at a time, so a fault that needs two writers at the same moment cannot show before then.
- Row-level security, the layer of per-user isolation that only PostgreSQL has, is absent until Phase 33.
  Until then the isolation rests on the owner column, the EF Core query filters and the two-user tests.
- The migrations are made twice: for SQLite while the phases are built, and once more, from the start, for
  PostgreSQL in Phase 33.
- A rule for production, such as "the payment emulation refuses to start", is switched on by the production
  setting of the backend (its environment), never by a container. So it is proved on a local run in its own
  phase, and again on the containers in Phase 34.

**Rules that hold in every phase:**

- Phases 1 to 32 are built and checked on the local run of the first phase: the backend and the web app run
  directly on the developer's machine, and the data is in a SQLite database file. No phase before Phase 33
  needs Docker, a container, an installed PostgreSQL or a hosted run, to be built or to be proved.
- In Phases 1 to 32 the backend reaches the database through EF Core only, and uses nothing that only one
  database has: no raw SQL in the dialect of one database, and no column type and no function that only SQLite
  or only PostgreSQL has. So the move in Phase 33 is a switch of the provider and a new set of migrations, not
  a rewrite.
- Where the research planned on a feature of PostgreSQL, the phase that needs it builds it in a way that works
  on both databases, or names the part that is finished in Phase 33. This holds for the job queue that takes
  its work with row locks, for files stored in the database, for JSON and full-text columns, and for the row
  version and the locks of PostgreSQL.
- Every text a user reads (screens, e-mails, template labels) comes from translation files, in English and in
  Spanish, from the first screen on.
- From the first phase that stores user data (the library core), every stored item belongs to one user, a
  request for another user's item answers "not found", and the server writes every change to the library or to
  a resume to the append-only change log in the same save. In Phases 4 to 32 this isolation is three things:
  an owner column on every stored item, EF Core query filters that every query passes through, and tests that
  ask for one user's items as a second user. Row-level security, the second layer, is added with PostgreSQL in
  Phase 33.
- Everything that prints, compares or checks a resume reads one resolved resume, which one pure resolver builds
  in the browser from the stored library and the stored resume. No rule of the model is written a second time.
- Each kind of work the browser does for a resume (resolving, building a file, a check, the compare) has at
  least one test in the repository's browser tests on Chromium, Firefox and WebKit.
- What the browser needs for this work (the compiler, the template, fonts, dictionaries) comes from the
  product's own address, never from another site. It is loaded only where it is used, and heavy work runs in a
  Web Worker, so the page stays usable.
- The browser builds the files of a release and uploads them with the frozen content. The server stores them
  with a hash, never changes them, and gives them back byte for byte.
- A limit or a block that the server cannot see in the stored data runs in the app only, and the phase that
  adds it says so.
- For an AI feature the server calls the AI. The content the AI needs is sent by the browser with the request,
  as resolved content, or is read by the server from the stored data; this is chosen when each AI phase is
  planned.
- After the account export and deletion phase, every new kind of user data is added to both.
- Levels, limits, prices and fair-use limits are configuration, never code. The pricing model is not fixed.
- The payment emulation and the real payment provider go through the same port and the same events.

## Phases

**Phase Numbering:**
- Integer phases (1, 2, 3): Planned milestone work
- Decimal phases (2.1, 2.2): Urgent insertions (marked with INSERTED)

Decimal phases appear between their surrounding integers in numeric order.

Part 1, the main features:

- [x] **Phase 1: Local run and interface languages** - First screen on the real backend, in English and Spanish (completed 2026-12-30)
- [x] **Phase 2: Accounts** - Sign-up, e-mail verification, sign-in, sign-out and password reset (completed 2026-12-31)
- [x] **Phase 3: Google sign-in** - Sign-up and sign-in with Google; a password, a Google link or both (completed 2027-01-01)
- [x] **Phase 4: Library core** - Profile, jobs, roles and bullets, private to the user, every change recorded (completed 2027-01-02)
- [x] **Phase 5: Library sections** - The other library kinds, from summaries to a custom section (completed 2027-01-02)
- [ ] **Phase 6: Resume selection** - A resume ticks and orders library items; the browser resolves it
- [ ] **Phase 7: PDF and live preview** - The preview beside the composer is the PDF, and the browser builds it
- [ ] **Phase 8: Rewording** - Reword library text for one resume; a notice when the library text changes
- [ ] **Phase 9: Derived resumes** - A resume that follows a parent and holds only its differences
- [ ] **Phase 10: DOCX output** - A browser-built ATS-first DOCX: real heading styles, no tables, no text boxes
- [ ] **Phase 11: Markets and anonymized variant** - Market settings, photo and personal fields, anonymized files
- [ ] **Phase 12: Resume language** - A resume in English or Spanish; a new language by translation files only
- [ ] **Phase 13: Template settings** - Font, colors, spacing and section order of the built-in template
- [ ] **Phase 14: Releases** - A frozen, numbered copy of a resume, built in the browser and kept by the server
- [ ] **Phase 15: Compare** - What differs in content between two resumes or two releases, found by the browser
- [ ] **Phase 16: History and undo** - The history of changes to the library and to a resume, and undo
- [ ] **Phase 17: Job postings and applications** - Saved postings, linked resumes, and the log of what was sent
- [ ] **Phase 18: Quality checks** - Spelling, content warnings, page limit and the ATS check, in the browser
- [ ] **Phase 19: Advanced library** - Opt-in fragments and the computed total years of experience
- [ ] **Phase 20: Account export and deletion** - A user takes all their data away or deletes the account

Part 2, the AI features:

- [ ] **Phase 21: AI wording review** - The first AI use: a notice, then wording proposals to accept or reject
- [ ] **Phase 22: Unconfirmed AI content** - It is marked; the app blocks its download, the server its release
- [ ] **Phase 23: Match score** - A score for a resume against a posting, and the keywords it does not cover
- [ ] **Phase 24: AI-drafted resumes** - A draft for a job posting or for a target position, as proposals
- [ ] **Phase 25: AI fair-use limits** - Limits on AI use, kept by the server, shown when reached; no credits

Part 3, plans and limits with a payment emulation:

- [ ] **Phase 26: Plans and prices** - Plans, prices and limits shown before work starts, all from configuration
- [ ] **Phase 27: Limits by level** - The free level works within limits and loses nothing; AI by level
- [ ] **Phase 28: Checkout with payment emulation** - Click pay, redirect, and the payment succeeds by itself
- [ ] **Phase 29: Renewal and cancel** - The level and the payments in the account; renewal and cancel
- [ ] **Phase 30: Operator views** - Limits reached, steps of the checkout, AI usage and cost per user

Part 4, the real payment provider:

- [ ] **Phase 31: Real payment provider** - A real provider behind the same port; prices and taxes by region
- [ ] **Phase 32: Live payments** - Receipts; with the production setting on, only the real provider runs

Part 5, PostgreSQL, containers and the production host:

- [ ] **Phase 33: PostgreSQL and containers** - The data moves to PostgreSQL; one compose command starts it all
- [ ] **Phase 34: Production host and backups** - The product runs on any Docker host, with backup and restore

## Phase Details

### Phase 1: Local run and interface languages
**Goal**: The first screen of the app talks to the real backend and a real SQLite database, through EF Core,
and speaks English and Spanish. The product runs on the developer's machine with no Docker, no container, no
PostgreSQL and no connection to a database on another machine: the backend and the web app are started
directly, and the SQLite database is one file, kept out of the committed files. The backend's tests use SQLite
too. Every phase up to Phase 32 is built and proved on this local run; PostgreSQL and docker-compose come
together in Phase 33. The backend's accepted decision record 0002 and its testing doc say that the tests start
PostgreSQL in a container, never a substitute, and that this needs Docker. Whoever does this phase writes a
new decision record that replaces that part, and brings the testing doc in line with it.
**Depends on**: Nothing (first phase)
**Requirements**: I18N-01
**Success Criteria** (what must be TRUE):
  1. Developer follows the documented steps on a fresh checkout: starts the backend and the web app directly
     and opens the app at one local address. No step needs Docker, a container, an installed database server
     or a database on another machine. The SQLite database file is made by one of these steps or by the first
     start, with nothing to install.
  2. The first screen talks to the real backend, and through it and EF Core to the real SQLite database, not
     to a mock. When the backend cannot make or open the database file, it says so and names the file.
  3. User switches the interface between English and Spanish on the first screen, and the choice is kept after
     a reload.
  4. Developer who puts a screen text outside the translation files, or leaves a text out of one language, gets
     a failed check.
  5. The backend's tests that need a database run on SQLite through EF Core, each test run on a clean
     database, with no container and no database server, on the developer's machine and in CI. So no check of
     the repository needs Docker. A new decision record, written in this phase, replaces the part of the
     backend's record 0002 and of its testing doc that starts PostgreSQL in a container for the tests, and
     says that the tests move to PostgreSQL in Phase 33.
**Plans**: 15/15 plans complete

Plans:
**Wave 1**
- [x] 01-01-PLAN.md — Status route through every backend layer, on EF Core and a SQLite file (wave 1)
- [x] 01-02-PLAN.md — The `shared/i18n` module and the language switcher (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 01-03-PLAN.md — The import rule F-38 and record 0003 for the interface translations (wave 2)
- [x] 01-04-PLAN.md — Documents of the new backend projects, the generated-code rule with record 0004, EF Core kept inside DAL (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 01-05-PLAN.md — The translation check F-37: every language has every text (wave 3)
- [x] 01-06-PLAN.md — Database start failure: one error line with the path, a non-zero exit, the migration chain (wave 3)
- [x] 01-07-PLAN.md — The backend publishes its OpenAPI document in Development (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 01-08-PLAN.md — CI: path filter, .NET in the e2e job, no containers, rule F-35 (wave 4)
- [x] 01-09-PLAN.md — Database health check and tags, the raw SQL ban, record 0003 for database tests (wave 4)
- [x] 01-10-PLAN.md — The committed contract copy, its write command and the compare test (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 01-11-PLAN.md — Client from the published contract; the sample feature leaves; rules F-11 and F-14 follow (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 01-12-PLAN.md — The start screen with its status line, and the page header (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 01-13-PLAN.md — Dev server and browser tests on the real backend, rules F-12 and F-13 (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 01-14-PLAN.md — The literal-text lint rule F-36 (wave 8)
- [x] 01-15-PLAN.md — Start steps in the root README, walked once on the default ports, and the repository-wide record (wave 8)

**UI hint**: yes

### Phase 2: Accounts
**Goal**: A visitor becomes a user with an e-mail address and a password, and gets back into the account
safely. On the local run the e-mails are caught on the developer's machine, where the developer and the tests
can read them; real sending to an inbox is proved on the production host in Phase 34. If the e-mails are sent
from a stored job queue, the queue is built to work on both databases: it does not take its work with the row
locks of PostgreSQL, as the research planned. That two workers never take the same job is proved on
PostgreSQL in Phase 33.
**Depends on**: Phase 1
**Requirements**: ACCT-01, ACCT-02, ACCT-03, ACCT-04, ACCT-05, ACCT-08
**Success Criteria** (what must be TRUE):
  1. Visitor signs up with an e-mail address and a password, can read the terms of service and the privacy
     policy from the sign-up form, and cannot sign up without accepting them.
  2. User receives a verification e-mail after sign-up, and the link in it verifies the address.
  3. User signs in, closes the browser, opens it again and is still signed in.
  4. User signs out from any page, and the browser can no longer open the pages of the account.
  5. User who forgot the password gets a link by e-mail and sets a new password with it; the link works once.
**Plans**: 35/35 plans complete

Plans:
**Wave 1**
- [x] 02-01-PLAN.md — The account in the model: two pinned packages, the time convention, the table `account`, Identity inside DAL; record 0005 (wave 1)
- [x] 02-02-PLAN.md — Settings of the phase and the test values of the test host (wave 1)
- [x] 02-03-PLAN.md — `shared/ui`: text field, password field and checkbox field (wave 1)
- [x] 02-04-PLAN.md — The 79 texts in two languages, rich text, and the saved-language exports of `shared/i18n` (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 02-05-PLAN.md — Sign-up stores an account through every backend layer; the account helpers of the tests (wave 2)
- [x] 02-06-PLAN.md — `shared/ui`: form message, text link, the waiting button, focus on the page title (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 02-07-PLAN.md — Consent, mail stamps, the queue table and the key ring in the database; Identity's setup (wave 3)
- [x] 02-08-PLAN.md — The mail port and the local mail catcher, as two new projects (wave 3)
- [x] 02-09-PLAN.md — Problem codes and field errors in the contract, the document transformers, the client's fallback (wave 3)
- [x] 02-10-PLAN.md — The two document pages, the footer and the document versions (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 02-11-PLAN.md — The account store: sign-up in one transaction, link tokens, queued e-mails (wave 4)
- [x] 02-12-PLAN.md — The queue store: take one row, take back, retry and park (wave 4)
- [x] 02-13-PLAN.md — Request protection: the header check and the rate limits (wave 4)
- [x] 02-14-PLAN.md — Rule F-14 changes: the client keeps the problem code and the field errors (wave 4)
- [x] 02-15-PLAN.md — Record 0006, the two integration projects in the backend index, the queue tables in the DAL document (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 02-16-PLAN.md — Sign-up complete: rules, consent versions, the known-address answers (wave 5)
- [x] 02-17-PLAN.md — Password check with lockout, and the two link uses, in the account adapter (wave 5)
- [x] 02-18-PLAN.md — The mail worker sends a queued e-mail in the account's language (wave 5)
- [x] 02-19-PLAN.md — Browser test harness: caught e-mails, the run's settings, a guarded second context (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 02-20-PLAN.md — Sign-in and the session cookie (wave 6)
- [x] 02-21-PLAN.md — Mail retries, the send signal and the mail health check (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 02-22-PLAN.md — The session route, sign-out and the account's language (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 02-23-PLAN.md — E-mail verification and sending the e-mail again (wave 8)
- [x] 02-24-PLAN.md — Session lifetime, the stamp check and the start-up refusals (wave 8)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 02-25-PLAN.md — Forgot password and password reset; no secret in the log (wave 9)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 02-26-PLAN.md — The api module: the session query, the account calls and their mocks (wave 10)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 02-27-PLAN.md — The account feature: six routes with their titles, the form helpers, the shared e-mail form and the shared test cases (wave 11)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 02-28-PLAN.md — The sign-up and forgot-password screens with the inbox view (wave 12)
- [x] 02-29-PLAN.md — The sign-in and account screens (wave 12)
- [x] 02-30-PLAN.md — The reset-password and verify-email screens (wave 12)

**Wave 13** *(blocked on Wave 12 completion)*
- [x] 02-31-PLAN.md — The duplication check on the merged screens; guards, the safe return address, the 401 rule and focus after a move (wave 13)

**Wave 14** *(blocked on Wave 13 completion)*
- [x] 02-32-PLAN.md — The header's account items, sign-out and the language of the account (wave 14)

**Wave 15** *(blocked on Wave 14 completion)*
- [x] 02-33-PLAN.md — Browser proofs of success criteria 1 and 2, and the keyboard rules (wave 15)

**Wave 16** *(blocked on Wave 15 completion)*
- [x] 02-34-PLAN.md — The descriptive documents follow the phase (wave 16)
- [x] 02-35-PLAN.md — Browser proofs of success criteria 3, 4 and 5 (wave 16)

**UI hint**: yes

### Phase 3: Google sign-in
**Goal**: A user signs up and signs in with Google, and one account can have a password, a Google link or both.
**Depends on**: Phase 2
**Requirements**: ACCT-06
**Success Criteria** (what must be TRUE):
  1. Visitor signs up with Google, accepts the terms of service and the privacy policy, and has an account
     without a password.
  2. User signs in with Google and reaches the same account every time.
  3. User with a password links Google in the account settings, and a user who came through Google adds a
     password; after that both ways in open the same account.
  4. User removes one way in while the other stays, and cannot remove the last one.
  5. A Google sign-in that carries the e-mail address of an existing account opens that account only when the
     written linking rule allows it, and never when the address of that account is not verified.
**Plans**: 25/25 plans complete

Plans:
**Wave 1**
- [x] 03-01-PLAN.md — The stand-in provider as a new project inside the backend host (wave 1)
- [x] 03-02-PLAN.md — The identity port, the callback's result codes, four problem codes and record 0007 (wave 1)
- [x] 03-03-PLAN.md — The table `account_login`, its migration and the login store (wave 1)
- [x] 03-04-PLAN.md — The `Google` settings, three rate limits and the values of the test hosts (wave 1)
- [x] 03-05-PLAN.md — Web app ground: the texts, the shared parts, the move to the provider and the forwarded path (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 03-06-PLAN.md — The OpenID Connect client as a new project, with its pinned package (wave 2)
- [x] 03-07-PLAN.md — An unverified account is never kept: the second password sign-up and the restart store (wave 2)
- [x] 03-22-PLAN.md — The trace id line everywhere the failed text shows (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 03-08-PLAN.md — The start rules, the warm-up and the health check of the client (wave 3)
- [x] 03-09-PLAN.md — The start route and the flow cookie (wave 3)
- [x] 03-10-PLAN.md — The privacy policy texts and their new version name (wave 3)
- [x] 03-21-PLAN.md — The stand-in's switches, the client's refusals and key rollover (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 03-11-PLAN.md — The callback and the linking rule (wave 4)
- [x] 03-12-PLAN.md — "Continue with Google" on the sign-in and sign-up pages (wave 4)
- [x] 03-25-PLAN.md — The owner's real Google values: user secrets, the root README, tests that read no machine setting (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 03-13-PLAN.md — The Google sign-up routes and the replacement of an unverified account (wave 5)
- [x] 03-14-PLAN.md — The result of a trip on the sign-in page; browser proof of success criterion 5 (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 03-15-PLAN.md — The ways in of an account: reading them, adding and removing the password (wave 6)
- [x] 03-16-PLAN.md — The consent page `/sign-up/google`; browser proofs of success criteria 1 and 2 (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 03-17-PLAN.md — Connecting and disconnecting Google on the server (wave 7)
- [x] 03-18-PLAN.md — The section "Ways to sign in" with the Password row; browser proof of the password half of criterion 3 (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 03-19-PLAN.md — The Google row and the result of a connect; browser proofs of success criteria 3 and 4 (wave 8)
- [x] 03-23-PLAN.md — No secret in the log of the Google flows; the password routes for a Google-only account (wave 8)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 03-24-PLAN.md — Browser proofs of the keyboard rules of the phase (wave 9)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 03-20-PLAN.md — Every document read against the code of the phase (wave 10)

**UI hint**: yes

### Phase 4: Library core
**Goal**: A user keeps a profile and their work experience in a private library, where every item has a stable
identity and every change is recorded. Per-user isolation starts here, in the form it has until Phase 33: an
owner column on every stored item, EF Core query filters that every query passes through, and tests that ask
for one user's items as a second user. Row-level security, the layer that the database itself adds, arrives
with PostgreSQL in Phase 33.
**Depends on**: Phase 2
**Requirements**: LIB-01, LIB-03, LIB-04, ACCT-07
**Success Criteria** (what must be TRUE):
  1. User enters and edits a profile: name, location and contacts (e-mail, phone, and links such as LinkedIn,
     GitHub or a website).
  2. User adds, edits, reorders and deletes jobs; a job has a company, an optional one-line description, and
     one or more roles with a title, dates and a location.
  3. User adds, edits, reorders and deletes the bullets of a role, with bold text and links.
  4. A second user sees none of it: a request for another user's item answers "not found" on every route, and
     a test that calls every route as the wrong user proves it. Until Phase 33 this rests on the owner column
     and the EF Core query filters alone, so a check fails when a stored kind of user data has no owner column
     or no query filter.
  5. Every change to the library is written to the change log in the same save, and an item keeps its identity
     when it is edited or moved. The screen that shows the history comes with the history and undo phase.
**Plans**: 24/24 plans complete

Plans:
**Wave 1**
- [x] 04-01-PLAN.md — The Domain project with the rules for an address, a text, formatted text and a date (wave 1)
- [x] 04-02-PLAN.md — The general parts of the account forms and of the screen tests move to shared modules (wave 1)
- [x] 04-03-PLAN.md — Every text of the phase in both languages, the select field, the red button (wave 1)
- [x] 04-04-PLAN.md — The editor package proved, the core of the formatted text module, two lint rules (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 04-05-PLAN.md — The library as domain classes, with the port of its store (wave 2)
- [x] 04-06-PLAN.md — The ways around the isolation are banned; six problem codes and record 0008 (wave 2)
- [x] 04-07-PLAN.md — The display of formatted text and the bullet field; app record 0004 (wave 2)
- [x] 04-08-PLAN.md — The privacy policy texts and their new version name (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 04-09-PLAN.md — The owned tables, the owner filter, the check on save and the check over the whole model (wave 3)
- [x] 04-10-PLAN.md — The use cases of the library for every kind of item (wave 3)
- [x] 04-11-PLAN.md — The fields of the five library forms, their checks and their texts (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 04-12-PLAN.md — The change log inside the save, the store with its tries, record 0009 (wave 4)
- [x] 04-22-PLAN.md — The limit of library changes for each account (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 04-13-PLAN.md — The library and the profile over HTTP, with the limit and a second user at these routes (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 04-15-PLAN.md — The page `/library` with its link, its query and the rule that drops user data (wave 6)
- [x] 04-23-PLAN.md — The walk over every route: a second user, the change record, the limit (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 04-14-PLAN.md — The routes of contacts and jobs (wave 7)
- [x] 04-17-PLAN.md — The profile on the page, with the frame of every form (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 04-16-PLAN.md — The routes of roles and bullets; no content of a library in a log (wave 8)
- [x] 04-24-PLAN.md — Refused and failed saves, with the conflict of two tabs (wave 8)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 04-18-PLAN.md — Contacts on the page: actions, moves, the delete question; two users on one browser (wave 9)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 04-19-PLAN.md — Jobs, roles and bullets on the page (wave 10)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 04-20-PLAN.md — Browser proofs: the bullet editor, the keyboard, a narrow window, two tabs (wave 11)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 04-21-PLAN.md — Every document read against the code of the phase (wave 12)

**UI hint**: yes

### Phase 5: Library sections
**Goal**: A user keeps the rest of their experience in the library: summaries, skills, education, spoken
languages, projects, certifications and a custom section.
**Depends on**: Phase 4
**Requirements**: LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11
**Success Criteria** (what must be TRUE):
  1. User keeps several summaries, and adds, edits and deletes each one.
  2. User keeps skills in named groups, education entries, and spoken languages with a level.
  3. User adds projects and certifications.
  4. User adds a custom section with a title of their own and items in it.
  5. User reorders the items of every section, and every change is private to the user and recorded, as in the
     library core.
**Plans**: 23/23 plans complete

Plans:
**Wave 1**
- [x] 05-01-PLAN.md — The value rules the new kinds share, general field names, the bound of a request body (wave 1)
- [x] 05-02-PLAN.md — Every text of the phase in both languages, and the draft privacy policy with its new version (wave 1)
- [x] 05-03-PLAN.md — The contract types and the addresses of the nine new kinds (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 05-04-PLAN.md — One general add and edit in the domain and the use cases, on the four existing kinds (wave 2)
- [x] 05-05-PLAN.md — The general form and the table of kinds, on the existing kinds (wave 2)
- [x] 05-23-PLAN.md — One declaration for the routes of a kind, and one table for the walks over them (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 05-06-PLAN.md — The nine new kinds in the domain (wave 3)
- [x] 05-07-PLAN.md — The general list and the card with a list inside, on the existing kinds (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 05-08-PLAN.md — Columns, one migration, the change log of every new kind, a filled test library (wave 4)
- [x] 05-09-PLAN.md — The use cases of the five flat kinds (wave 4)
- [x] 05-10-PLAN.md — The shared date, text and link fields, and error texts by kind and field (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 05-11-PLAN.md — The use cases of groups, skills, own sections and their items (wave 5)
- [x] 05-12-PLAN.md — The links to the sections, an address for each, and the guard of an open form (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 05-13-PLAN.md — The published read answers every new kind, and the app takes the wider answer (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 05-14-PLAN.md — The twenty routes of the flat kinds (wave 7)
- [x] 05-17-PLAN.md — The nine sections on the page, and the guard for a library of 2,000 items (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 05-15-PLAN.md — The sixteen routes of groups, skills, own sections and items (wave 8)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 05-16-PLAN.md — The calls of the app for all new routes, and their mocks (wave 9)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 05-18-PLAN.md — Summaries, languages and certifications on the page (wave 10)
- [x] 05-19-PLAN.md — Education and projects on the page (wave 10)
- [x] 05-20-PLAN.md — Skill groups with skills, and own sections with items (wave 10)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 05-21-PLAN.md — The proofs of the phase in the browser on the real backend (wave 11)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 05-22-PLAN.md — Record 0010, and every document read against the code (wave 12)

**UI hint**: yes

### Phase 6: Resume selection
**Goal**: A user composes a resume as a selection from the library. One pure resolver, written once in
TypeScript, turns the stored library and the stored resume into the resolved resume that every later phase
reads. It runs in the browser; the server stores the selection and resolves nothing.
**Depends on**: Phase 5
**Requirements**: RES-01, RES-02, RES-11, RES-12
**Success Criteria** (what must be TRUE):
  1. User creates a resume, names it, and ticks the library items it shows; the library is not changed.
  2. User reorders the sections of a resume and the items inside a section, and the order holds for that resume
     only.
  3. User renames and deletes a resume, and the library stays as it was.
  4. User who adds a library item later sees it marked as new in existing resumes, and it is not part of a
     resume until the user ticks it there.
  5. User sees in the composer the resolved content of the resume: exactly the ticked items, in the order of
     the resume. The browser builds it and shows it at once after a tick or a move; after a reload, or in
     another browser, the same content is built again from what the server stores.
**Plans**: 20/28 plans executed
**UI hint**: yes

Plans:
**Wave 1**
- [x] 06-01-PLAN.md — The resume in the domain: its rows, its changes, its bounds and its store port (wave 1)
- [x] 06-02-PLAN.md — The change log records a scope with a counter of its own; the library moves onto it (wave 1)
- [x] 06-03-PLAN.md — The one place that knows what a resume shows: types, rules with examples, and `resolveResume` (wave 1)
- [x] 06-04-PLAN.md — Every text of the phase in both languages, and the draft privacy policy with its new version (wave 1)
- [x] 06-05-PLAN.md — How an item reads moves from the library page to `src/shared/library-view` (wave 1)
- [x] 06-06-PLAN.md — The queue that sends the changes of a resume one after another (wave 1)
- [x] 06-07-PLAN.md — One open part, the answer in sight, the conflict block and the waiting part move to `src/shared/page-parts` (wave 1)
- [x] 06-08-PLAN.md — The contract types for resumes and the addresses of the eight routes (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 06-09-PLAN.md — Four tables in one migration, and their place in the change log (wave 2)
- [x] 06-10-PLAN.md — The use cases of a resume, tested on a store in memory (wave 2)
- [x] 06-11-PLAN.md — What the composer offers, and what a press changes before the server answers (wave 2)
- [x] 06-12-PLAN.md — The region "Content" that shows a resolved resume (wave 2)
- [x] 06-13-PLAN.md — The load, the announcements, the guard of an open form and the section links move to `src/shared/page-parts` (wave 2)
- [x] 06-14-PLAN.md — Delete questions of the library name the resumes, and names stand safely in sentences (wave 2)
- [x] 06-15-PLAN.md — A name for the change limit that covers the resumes (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 06-16-PLAN.md — The store of the resumes, with isolation and the repeat of a beaten save on the real database (wave 3)
- [x] 06-17-PLAN.md — The choices: every item of the library as a checkbox with its mark and its move buttons (wave 3)
- [x] 06-18-PLAN.md — The two new addresses, the link in the header and the way back after a sign-in (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 06-19-PLAN.md — The eight routes, in every walk over the routes, and the published contract (wave 4)
- [ ] 06-20-PLAN.md — One composer page from choices and content, with its saving line, focus and announcements (wave 4)
- [ ] 06-26-PLAN.md — Every sign-in leads to the resumes (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [ ] 06-21-PLAN.md — The app joins the routes: queries, calls, the queue with the cache and the session (wave 5)
- [x] 06-27-PLAN.md — The rules of ticks and orders over HTTP, with their bounds and the log (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [ ] 06-22-PLAN.md — The page `/resumes`: list, new, rename, delete (wave 6)
- [ ] 06-23-PLAN.md — The composer joins the stored library and the stored resume (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [ ] 06-24-PLAN.md — The five success criteria in a real browser on the real backend (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [ ] 06-28-PLAN.md — Keyboard, narrow window, two tabs and two users in a real browser (wave 8)

**Wave 9** *(blocked on Wave 8 completion)*
- [ ] 06-25-PLAN.md — Two decision records, and every document read against the code (wave 9)

### Phase 7: PDF and live preview
**Goal**: A user sees the rendered resume beside the composer and downloads it as a PDF, built on the one
built-in template. The browser builds the file with the Typst compiler as WebAssembly, in a Web Worker; the
server builds nothing. This phase comes before rewording and derived resumes, so that the risks of building
files in the browser are met before more is built on it. All of it is proved on the local run: the built web
app is served there with the page's security policy, and the size check measures the compressed files of the
build. That a web server in a container sends the same policy, compresses the files and lets the browser
cache them is proved in Phase 33.
**Depends on**: Phase 6
**Requirements**: CON-01, CON-03, OUT-01
**Success Criteria** (what must be TRUE):
  1. The fixture resume compiles to a PDF in a Web Worker in the repository's browser tests on Chromium,
     Firefox and WebKit, with the compiler, the template and the fonts all served from the app's own address,
     under the page's security policy: the page does not allow `unsafe-eval`, and what the compiler needs
     beyond plain WebAssembly is allowed for the worker file only. This is proved before the rest of the phase
     is built; if it fails, the owner decides again where the files are built.
  2. User can use the composer before the compiler has loaded. The first open downloads the compiler and one
     font family once (about 9 MB compressed), inside a size limit that the owner has agreed and a check
     keeps; later opens take them from the browser's cache. A user whose browser cannot load the compiler is
     told so and can still edit.
  3. User sees a preview of the rendered resume beside the composer, and the preview follows each change with
     no manual refresh and with no file built by the server.
  4. User downloads the resume as a PDF, and it is the very file the preview shows. Its text can be selected,
     and text extracted from it holds the content of the resume in reading order.
  5. Every resume is built on the one built-in template: a classic one-column layout that prints every section
     kind of the library.
**Plans**: TBD
**UI hint**: yes

### Phase 8: Rewording
**Goal**: A user rewords library text for one resume, and is told when the library text under a rewording has
changed. The server stores each rewording with the library wording it was written against; the resolver in the
browser applies the rewording and finds the change.
**Depends on**: Phase 7
**Requirements**: RES-03, RES-04
**Success Criteria** (what must be TRUE):
  1. User rewords a bullet, a summary, a role title or a job description for one resume, and the composer, the
     preview and the PDF show the rewording; the library and every other resume keep the library wording.
  2. User sees which items of a resume are reworded, and can return an item to the library wording.
  3. User is told on the resume when the library text under a rewording has changed since the rewording was
     written.
  4. User sees the old library text, the new library text and the rewording together, and keeps the rewording
     or changes it; the notice then goes away.
**Plans**: TBD
**UI hint**: yes

### Phase 9: Derived resumes
**Goal**: A user builds a resume on another resume: it holds only its own differences and follows its parent.
The server stores the differences and the link to the parent. The merge rules run in the resolver in the
browser and exist nowhere else.
**Depends on**: Phase 8
**Requirements**: RES-05, RES-06
**Success Criteria** (what must be TRUE):
  1. User makes a resume that is derived from another resume, and it shows what its parent shows, in the
     composer, in the preview and in the PDF.
  2. User changes the derived resume (ticks, hides, reorders, rewords); only these differences are stored, and
     the parent is not changed.
  3. User changes the parent later and sees the change in the derived resume, except where the derived resume
     has its own difference; each such case follows merge rules that are written down with examples, and the
     examples run as tests of the resolver.
  4. User sees for every item of a derived resume whether it comes from the parent or from the resume itself.
  5. User detaches a derived resume (it keeps its content and stops following) and makes an independent copy of
     a resume; a resume can never become its own parent, directly or through a chain, and the server refuses
     to store such a link.
**Plans**: TBD
**UI hint**: yes

### Phase 10: DOCX output
**Goal**: A user downloads the same resume as an ATS-first DOCX that applicant tracking systems read well. The
browser builds it with a JavaScript DOCX writer, from the same resolved resume as the PDF; the server builds
nothing.
**Depends on**: Phase 9
**Requirements**: OUT-02
**Success Criteria** (what must be TRUE):
  1. User downloads a resume as a DOCX that the browser builds, with the same content, in the same order, as
     the PDF, on Chromium, Firefox and WebKit.
  2. The DOCX uses real heading styles for the section titles and holds no tables and no text boxes.
  3. The DOCX opens in Microsoft Word and in LibreOffice with no repair message.
  4. Text extracted from the DOCX holds the content of the resume in the right order.
**Plans**: TBD

### Phase 11: Markets and anonymized variant
**Goal**: A user fits a resume to a market, with an optional photo and personal fields, and can switch it to an
anonymized variant. The server stores the photo and the settings. The resolver in the browser applies the
market and puts in the placeholders, before anything is drawn or built.
**Depends on**: Phase 10
**Requirements**: LIB-02, RES-08, RES-10
**Success Criteria** (what must be TRUE):
  1. User adds an optional photo and personal fields (date of birth, nationality, work permit) to the profile.
  2. User sets the market of a resume: paper size (A4 or US Letter), date format, the word "CV" or "resume",
     and whether the photo and the personal fields are printed; the preview, the PDF and the DOCX, all built in
     the browser, follow.
  3. The photo and the personal fields are printed only on a resume whose market setting says so, and they are
     off by default.
  4. User switches a resume to its anonymized variant: placeholders replace the name and the contacts, and the
     photo and the personal fields are left out, in the preview and in both files.
  5. The files of the anonymized variant carry the name and the contacts nowhere: not in the text, not in
     links, and not in the file properties.
**Plans**: TBD
**UI hint**: yes

### Phase 12: Resume language
**Goal**: A user prints a resume in English or Spanish, apart from the interface language, and an operator adds
a language with translation files only. The browser builds the files, so the labels of the template are
translation files of the web app; the texts of the e-mails are translation files of the server.
**Depends on**: Phase 11
**Requirements**: RES-09, I18N-02
**Success Criteria** (what must be TRUE):
  1. User sets the language of a resume (English or Spanish), and its section titles and dates are printed in
     that language in the preview, in the PDF and in the DOCX.
  2. The interface language, the language of a resume and its market are set apart from each other: a user with
     a Spanish interface builds an English resume on US Letter paper.
  3. Operator adds an interface language by adding translation files, with no code change, by one documented
     list of steps for the web app and the server; the interface texts, the template labels and the e-mails
     then appear in it.
  4. A text that is missing in one language fails a check, for interface texts, template labels and e-mails
     alike.
**Plans**: TBD
**UI hint**: yes

### Phase 13: Template settings
**Goal**: A user changes the look of the built-in template with a few safe settings, and the preview and both
files follow. The server stores the settings with the resume; the browser applies them when it builds.
**Depends on**: Phase 12
**Requirements**: CON-02
**Success Criteria** (what must be TRUE):
  1. User changes the font, the colors, the spacing and the section order of a resume, and the preview shows
     the result.
  2. The PDF and the DOCX both follow the settings.
  3. Every setting is a choice from a fixed set (fonts that hold the characters of English and Spanish, color
     pairs that stay readable, steps of spacing), so no choice breaks text extraction.
  4. A font is downloaded only when a resume uses it, from the app's own address, and the composer stays usable
     while it loads; every font offered has a licence that allows serving it to browsers.
  5. The settings are kept with the resume, and the user can return to the defaults.
**Plans**: TBD
**UI hint**: yes

### Phase 14: Releases
**Goal**: A user freezes a resume as a numbered release that keeps its built files and can be downloaded again
exactly as it was. The browser builds the PDF and the DOCX and uploads them with the frozen content. The server
stores them with a hash, never changes them, and gives them back byte for byte. It keeps what it is sent: it
cannot tell that a file matches the frozen content, and the owner accepts this. The files and the frozen
content are kept in the database through EF Core, the files as plain bytes and the content as JSON text, so
the same code works on SQLite and on PostgreSQL. A column type or a way of storing bytes that only PostgreSQL
has is chosen in Phase 33, if it is needed at all.
**Depends on**: Phase 13
**Requirements**: VER-01, VER-02, VER-03, OUT-03
**Success Criteria** (what must be TRUE):
  1. User releases a resume: the browser builds its PDF and DOCX and uploads them with a frozen copy of the
     resolved content, and the server stores all of it as one release.
  2. User opens a release later and downloads the same files, byte for byte, however the library, the resume
     or its parent changed in between; the hash stored with each file proves it.
  3. Every release gets a version `major.minor.patch` from the server: the patch part rises by itself, and the
     user can raise the minor or the major part and give the release an optional name.
  4. A release cannot be edited or replaced, through the app or by a direct request to the server; a change to
     the resume needs a new release. The server takes only a PDF and a DOCX, within a size limit.
  5. Downloaded files, of a resume and of a release, get a name built from the user's name, the company or
     position, the date and the version.
**Plans**: TBD
**UI hint**: yes

### Phase 15: Compare
**Goal**: A user sees what differs between two resumes or between two releases, at content level. The browser
makes the comparison: it resolves the two resumes, or reads the frozen content of the two releases from the
server.
**Depends on**: Phase 14
**Requirements**: VER-04
**Success Criteria** (what must be TRUE):
  1. User picks two resumes and sees the items added, dropped and reworded between them.
  2. User picks two releases and sees the same for them, from their frozen content, also when the library has
     changed since they were released.
  3. For a reworded item the user sees both wordings, with the changed words marked.
  4. A change of the look alone (template settings, paper size) does not show as a difference of content.
**Plans**: TBD
**UI hint**: yes

### Phase 16: History and undo
**Goal**: A user looks at the history of changes to the library and to a resume, and undoes a change. The
history is stored data, so this work stays on the server: it keeps the change log and stores each undo as a new
change. The change log holds the state before and after a change as JSON text, and an undo of data that has
changed since is refused by a version number that the server raises. Neither needs a JSON column or the row
version of PostgreSQL, so both work on SQLite and on PostgreSQL alike.
**Depends on**: Phase 15
**Requirements**: VER-05, VER-06
**Success Criteria** (what must be TRUE):
  1. User looks at the history of changes to the library: what changed and when.
  2. User looks at the history of changes to a resume in the same way.
  3. User undoes a change from the history; the undo is a new entry in the history, and nothing older is lost.
  4. When a change cannot be undone cleanly (the item was changed again or deleted), the user is told why, and
     no data is damaged.
  5. An undo never changes a release.
**Plans**: TBD
**UI hint**: yes

### Phase 17: Job postings and applications
**Goal**: A user saves job postings, links resumes to them, and keeps a log of which release went to which
application.
**Depends on**: Phase 16
**Requirements**: APP-01, APP-02, APP-03, RES-07
**Success Criteria** (what must be TRUE):
  1. User saves a job posting: company, position, the pasted text and an optional link.
  2. User links a resume to a saved posting and sees the link from both sides; the files of that resume carry
     the company in their name.
  3. User logs an application: which release went to which saved posting on which date.
  4. User sees the list of applications and opens, from each one, the release that was sent.
**Plans**: TBD
**UI hint**: yes

### Phase 18: Quality checks
**Goal**: A user sees what is wrong with a resume before sending it: spelling, content, length, and how an
applicant tracking system reads the built files. Every check runs in the browser, on the resolved resume and on
the files the browser built. The server takes no part and never sees a file that is not released.
**Depends on**: Phase 17
**Requirements**: CHK-01, CHK-02, CHK-03, CHK-04
**Success Criteria** (what must be TRUE):
  1. User sees the spelling mistakes of a resume, checked in the language of the resume, and the same list in
     every browser; the dictionary is downloaded from the app's own address only when it is needed.
  2. User sees content warnings on a resume: date gaps and overlaps, future dates, bullets that are too long
     and duplicate bullets.
  3. User is warned when a resume is longer than its page limit; the page count comes from the PDF the browser
     built.
  4. User sees the result of an ATS text-extraction check on the PDF and the DOCX the browser built, the very
     files a download or a release gives: whether the extracted text holds the content of the resume in the
     right order.
  5. Each warning points at the item it is about, so the user can go to it and fix it, and the checks do not
     slow typing in the composer.
**Plans**: TBD
**UI hint**: yes

### Phase 19: Advanced library
**Goal**: A user who switches on advanced features reuses bullets through fragments and prints the total years
of experience as a computed value; everyone else keeps the simple view. The server stores the fragments and
where they are included; the resolver in the browser puts them in and counts the value.
**Depends on**: Phase 18
**Requirements**: LIB-12, LIB-13, LIB-14
**Success Criteria** (what must be TRUE):
  1. Fragments and computed values stay hidden until the user switches on advanced features; switching them off
     again hides them and loses no data.
  2. User groups bullets into a fragment and includes that fragment in several roles; an edit of the fragment
     shows in every role that includes it.
  3. User puts a computed value into a summary or a bullet: the total years of experience, counted from the
     role dates; the composer, the preview and the files print the number.
  4. A release keeps the number it was released with, in its frozen content and in its files, also when the
     role dates change later.
  5. A resume shows the bullets of an included fragment like any other bullets: the user ticks, reorders and
     rewords them.
**Plans**: TBD
**UI hint**: yes

### Phase 20: Account export and deletion
**Goal**: A user takes all the data of their account away, or deletes the account together with its data. Both
are work of the server, on the data and the files it stores. Both find a user's data by the owner column,
through EF Core, so they work on SQLite and on PostgreSQL alike. Where the deletion runs as a job, with no
signed-in user, Phase 33 gives it a way of its own through row-level security.
**Depends on**: Phase 19
**Requirements**: ACCT-09, ACCT-10
**Success Criteria** (what must be TRUE):
  1. User downloads an export of all the data of the account: the library with the photo, the resumes, the
     releases with their frozen content and their files, the saved postings, the application log and the
     history.
  2. The export is in an open, documented format that can be read without the product. A resume is in it as
     its stored selection, and the format says how the selection refers to the library.
  3. User deletes the account after confirming it; after that the sign-in fails, and no data of the user is
     left in the product.
  4. A check fails when a kind of user data is not covered by the export and by the deletion, so a later phase
     cannot add data and forget it.
**Plans**: TBD
**UI hint**: yes

### Phase 21: AI wording review
**Goal**: A user asks the AI to review the wording of bullets and summaries, and gets clearer wording as
proposals that change nothing until they are accepted. The server calls the AI and stores the proposals. The
text under review reaches it in one of two ways, chosen when this phase is planned: the browser sends the
resolved text with the request, or the server reads the stored data.
**Depends on**: Phase 20
**Requirements**: AI-03, AI-05, AI-08
**Success Criteria** (what must be TRUE):
  1. User is told before the first AI use that their data goes to an AI provider, and no AI action runs until
     the user agrees; without the AI every other part of the product still works.
  2. User asks the AI to review the wording of bullets and summaries, and gets clearer wording as proposals.
  3. User accepts or rejects each proposal by itself, and nothing changes before a proposal is accepted; an
     accepted proposal is a normal change that the history shows and an undo takes back.
  4. A review that is running survives a reload of the browser, and its proposals wait for the user.
  5. The server records every AI call with its usage and its cost; the fair-use limits and the operator views
     read this record later.
**Plans**: TBD
**UI hint**: yes

### Phase 22: Unconfirmed AI content
**Goal**: New content the AI suggests is marked as unconfirmed, and a resume that holds it cannot be released
or downloaded as a final file. The mark is stored data. The app blocks the final download, because the browser
builds the files; the server refuses the release. The block on a download holds for the app as shipped, not
against a user who changes the code in their own browser, and the owner accepts this.
**Depends on**: Phase 21
**Requirements**: AI-06, AI-07
**Success Criteria** (what must be TRUE):
  1. User sees new content the AI suggested (a metric, a skill, a claim) marked as unconfirmed wherever the
     resume shows it, in the composer and in the preview.
  2. User confirms or removes each unconfirmed piece by itself.
  3. User cannot release a resume, or download its final PDF and DOCX, in the app while it holds unconfirmed
     content, and is shown which pieces block it; this also holds for a derived resume that gets unconfirmed
     content from its parent.
  4. The server refuses a release whose stored content still holds unconfirmed content, also when the request
     is sent to it directly and not through the app.
  5. A proposal that changes a number, a date, a company or a title is caught as new content, and one that only
     rewords is not; the server sets the mark when it stores the proposal, so the mark does not depend on the
     browser.
**Plans**: TBD
**UI hint**: yes

### Phase 23: Match score
**Goal**: A user sees how well a resume matches a job posting, and which keywords of the posting it does not
cover. The server calls the AI. The score needs the resolved text of the resume, which only the browser can
build: the browser sends it with the request, or does the matching itself with the keywords of the posting.
This is chosen when the phase is planned.
**Depends on**: Phase 22
**Requirements**: AI-02
**Success Criteria** (what must be TRUE):
  1. User picks a resume and a posting (a saved one, or pasted text) and sees a match score.
  2. User sees the keywords of the posting that the resume does not cover.
  3. User changes the resume, and the score and the list of keywords follow the change.
  4. The same resume against the same posting gives the same score when the user asks again.
**Plans**: TBD
**UI hint**: yes

### Phase 24: AI-drafted resumes
**Goal**: The AI drafts a resume from the user's own library, for a job posting or for a target position, as
proposals. The server calls the AI and stores the proposals; an accepted draft is an ordinary resume, which the
browser resolves and builds like any other.
**Depends on**: Phase 23
**Requirements**: AI-01, AI-04
**Success Criteria** (what must be TRUE):
  1. User gives a job posting (a saved one, or pasted text) and gets a resume drafted by the AI from their own
     library, as proposals.
  2. User names a target position and gets a general resume built by the AI from their own library, as
     proposals.
  3. User accepts or rejects each proposal of a draft by itself; what is accepted becomes an ordinary resume
     that the user edits, checks and releases like any other.
  4. A draft uses only items of the user's library; anything else the AI suggests is marked as unconfirmed and
     stays blocked from release and final download until the user confirms it.
  5. A draft for a posting is linked to that posting, and the user sees its match score.
**Plans**: TBD
**UI hint**: yes

### Phase 25: AI fair-use limits
**Goal**: A user works with the AI inside fair-use limits and always knows where they stand, with no credits on
screen. The server counts the AI use and keeps the limits, because every AI call goes through it.
**Depends on**: Phase 24
**Requirements**: AI-09
**Success Criteria** (what must be TRUE):
  1. User uses every AI feature within fair-use limits, and sees no credits and no credit counter.
  2. User who reaches a limit sees that it is reached and when it resets; no AI action starts until then, also
     not by a direct request to the server, and the rest of the product works.
  3. An AI action that fails does not count against the limit.
  4. Operator sets the fair-use limits per user, and a cost ceiling for the whole product, in configuration,
     with no code change.
**Plans**: TBD
**UI hint**: yes

### Phase 26: Plans and prices
**Goal**: Visitors and users see the plans, their prices and their limits before they start work, and the
operator runs all of it from configuration.
**Depends on**: Phase 25
**Requirements**: PLAN-01, PLAN-07
**Success Criteria** (what must be TRUE):
  1. Visitor who is not signed in sees the plans, their prices and what each one includes.
  2. User sees inside the app every limit of their level before it is reached, beside the feature it limits.
  3. Operator changes the levels, their limits, prices and fair-use limits, and whether a level is bought once
     or renews, in the configuration on the server; the plans page and the app follow with no code change, for
     the limits the server keeps and for the ones the app applies.
  4. The configuration can hold the owner's starting idea (a free level, a paid level without AI, a level with
     AI under fair-use limits) and also a level sold for a fixed number of days, so the pricing model can
     change without code.
  5. A configuration with a mistake is refused at start, with a clear message.
**Plans**: TBD
**UI hint**: yes

### Phase 27: Limits by level
**Goal**: Each level allows what the configuration says: the free level has limits that take nothing away, and
the AI belongs to the levels that include it. The server keeps the limits it can see in the stored data: how
many resumes and releases, and the AI use. A limit on something the browser builds (an output, the compare) is
applied by the app only; it holds for the app as shipped, and the owner accepts this.
**Depends on**: Phase 26
**Requirements**: PLAN-02, PLAN-05
**Success Criteria** (what must be TRUE):
  1. User on the free level works within its limits, and on reaching one sees what is needed to go past it.
  2. Reaching a limit deletes nothing and hides nothing: everything the user made stays in the account and
     stays readable.
  3. A limit on how many resumes and releases a user has is kept by the server: a direct request that goes past
     it is refused.
  4. User uses the AI features only on a level that includes AI, apart from what a free trial allows, and the
     server refuses an AI request on another level; there the user sees which level includes them.
  5. When a level leaves out something the browser builds (an output such as the DOCX, or the compare), the app
     shows it locked, with the level that includes it. A change of a limit in the configuration changes what
     the users of that level can do, with no code change.
**Plans**: TBD
**UI hint**: yes

### Phase 28: Checkout with payment emulation
**Goal**: A user buys a paid level in a checkout where a payment emulation stands in for the payment provider,
through the same port and the same events a real provider will use. The server keeps every payment event in an
inbox with a unique key, so one event is taken once on SQLite and on PostgreSQL alike; it does not rely on the
row locks of PostgreSQL, which the research planned for applying an event. SQLite lets one writer in at a
time, so two events that arrive at the same moment are tested for real on PostgreSQL in Phase 33.
**Depends on**: Phase 27
**Requirements**: PLAN-03, PLAN-04
**Success Criteria** (what must be TRUE):
  1. User picks a paid level, sees the price, clicks pay, is redirected to the payment page of the emulation
     and back, and the payment succeeds by itself.
  2. User gets the paid features when the payment event is confirmed, not when the browser returns; a repeated
     or late event changes nothing twice.
  3. When the paid period ends the user keeps all data: resumes over the free limit become read-only, which
     the server keeps by refusing a change to them, and released files stay downloadable.
  4. Operator makes the emulation send the other cases (a failed payment, a refund, a duplicate event, an event
     out of order), and the account ends in the right state each time.
**Plans**: TBD
**UI hint**: yes

### Phase 29: Renewal and cancel
**Goal**: A user sees their level and their payments in the account, and a renewing level renews and is
cancelled there.
**Depends on**: Phase 28
**Requirements**: PLAN-06
**Success Criteria** (what must be TRUE):
  1. User sees in the account their current level and the date it ends or renews.
  2. User sees the list of their payments.
  3. A renewing level renews by itself through the emulation; a failed renewal is shown to the user and loses
     no data.
  4. User cancels a renewing level inside the account in a few clicks; the level stays until the paid period
     ends, and no further payment is taken.
**Plans**: TBD
**UI hint**: yes

### Phase 30: Operator views
**Goal**: The operator sees what users do with the plans: the limits they reach, how far they get in the
checkout, and what the AI costs per user. The server sees only what reaches it. So the app reports to it a
limit that was reached in the browser, and the steps a user takes before the payment. These views read across
users. Until Phase 33 only the code keeps them to the operator; Phase 33 gives them a way of their own through
row-level security.
**Depends on**: Phase 29
**Requirements**: PLAN-08, PLAN-09
**Success Criteria** (what must be TRUE):
  1. Operator sees which limits users reach, how often, and which limit a user reaches first, for the limits
     the server keeps and for the ones the app applies and reports.
  2. Operator sees how far users get in the checkout, step by step, from the plans page or a limit message to
     the confirmed payment.
  3. Operator sees the AI usage and its cost per user, from the server's own record of every AI call.
  4. A number that comes from the app's reports is shown as such and decides nothing: no level, limit or
     payment depends on it.
  5. Only the operator can open these views.
**Plans**: TBD
**UI hint**: yes

### Phase 31: Real payment provider
**Goal**: A user in the EU, the UK, the US or Canada pays through a real payment provider, which takes the
place of the emulation behind the same port. The provider runs in its test mode here. On the local run its
events reach the backend through the provider's own forwarding tool or a tunnel, so this phase needs no
hosted run.
**Depends on**: Phase 30
**Requirements**: PAY-01
**Success Criteria** (what must be TRUE):
  1. User buys a level through the checkout of the real provider, in its test mode, and gets the paid features
     through the same events as with the emulation.
  2. User sees prices and taxes by the rules of their region: the EU, the UK, the US or Canada.
  3. A renewal, a cancel, a failed payment and a refund from the real provider end in the same account states
     as with the emulation.
  4. The change from the emulation to the real provider is a change of configuration: the plans, the limits and
     the account pages work as before.
**Plans**: TBD
**UI hint**: yes

### Phase 32: Live payments
**Goal**: The product is ready to take real payments only: every payment gets a receipt, and with the
production setting of the backend on, the payment emulation cannot run. All of this is proved on a local run,
where the production setting is switched on by hand; it needs no container and no production host. The first
payment with real money is made in Phase 34, on the production host.
**Depends on**: Phase 31
**Requirements**: PAY-02, PAY-03
**Success Criteria** (what must be TRUE):
  1. User receives a receipt for every payment, the first one and each renewal.
  2. With the production setting on, the backend starts only with the real payment provider: it refuses to
     start with the payment emulation switched on, and says why. A test proves this on a local run.
  3. With the production setting on and the real provider in its test mode, a payment goes through on the
     local run from the checkout to the paid level, with its receipt, and its refund ends in the right account
     state.
  4. The payment emulation still works in development and in the tests.
**Plans**: TBD

### Phase 33: PostgreSQL and containers
**Goal**: The product stores its data in PostgreSQL, and a developer starts all of it with one docker-compose
command: the database, the backend and the web app run in Linux containers and answer on one address. This is
the first phase that needs Docker, and PostgreSQL arrives with it, by the owner's choice. The move to
PostgreSQL is not a phase of its own: it is the first step of this phase, and it is finished, with its tests
green, before the images are built. In that step the EF Core provider is switched to PostgreSQL, the
migrations are made again for PostgreSQL, the whole test suite passes on it, and row-level security is added
as the second layer of per-user isolation. Work that has no signed-in user (the purge of a deleted account, a
payment event before its user is known, the operator's views) gets a way of its own through row-level
security. This is a schema move, not a data move: there is no user data before the launch, so nothing is
copied from SQLite. SQLite then leaves the product. A run with no Docker at all ends here: a backend that is
started directly reaches the PostgreSQL container. The second step is the containers. The product runs in them
for the first time, after every feature is built, so this phase also finds and fixes what shows only there:
fonts and other static files, file paths, how the web server sends files, and whatever worked differently on
the developer's machine.
**Depends on**: Phase 32
**Requirements**: OPS-01
**Success Criteria** (what must be TRUE):
  1. The backend stores all its data in PostgreSQL through EF Core: the provider is PostgreSQL, and migrations
     made for PostgreSQL build the whole schema on an empty database. Nothing is copied from SQLite, and no
     SQLite is left in the product: not in the code that runs, not in the tests and not in the images.
  2. The whole test suite of the backend passes on PostgreSQL, which the test run starts in a container, on a
     machine that has Docker and in CI. From this phase on CI runs the tests on PostgreSQL, and a decision
     record says so and replaces the one of Phase 1. No test is removed or weakened for it. Tests that SQLite
     could not run, because it lets one writer in at a time, are added and pass: two saves of one item at the
     same moment, one payment event that arrives twice at the same moment, two requests at a limit, and two
     workers that reach for one job.
  3. Row-level security guards every table that holds user data. The backend connects with a role that cannot
     go around it, and the two-user tests pass again with the EF Core query filters switched off, so the
     database alone refuses another user's row. With no user set, that role reads no row.
  4. Developer runs one docker-compose command on a fresh checkout, on a machine that has Docker and none of
     the other tools, and PostgreSQL, the backend and the web app start in Linux containers and answer on one
     address. The run needs no secret and no account at an outside service: payments go through the emulation,
     and e-mails are caught inside the run. Google sign-in, the AI and the real payment provider are switched
     on by settings.
  5. A walk through the product passes on the compose run on Chromium, Firefox and WebKit, as a test in the
     repository: sign-up with its e-mail, the library, a resume with its preview, the PDF and the DOCX, a
     release, and a payment through the emulation. On that run the composer gets the compiler, the template,
     the fonts and the dictionaries from the product's own address, compressed and kept in the browser's
     cache, under the same security policy as on the local run, and the first load stays inside the agreed
     size limit. CI builds the images and starts the compose run, so a change that breaks the containers fails
     a check.
**Plans**: TBD

### Phase 34: Production host and backups
**Goal**: An operator runs the product for real users on any host that runs Docker, and can back up and restore
all its data. The host runs the web server, the backend and PostgreSQL only, from the images of Phase 33. No
file is built on it, so it needs no document compiler and no process that renders. All data and all release
files are in PostgreSQL, so a backup of PostgreSQL is a backup of the product. The rules for production that
earlier phases proved on a local run are proved again here, on the containers.
**Depends on**: Phase 33
**Requirements**: OPS-02, OPS-03
**Success Criteria** (what must be TRUE):
  1. Operator starts the product on a fresh host that runs Docker by following the documented steps, with HTTPS
     and real e-mail sending; users sign in there with a password and with Google.
  2. The product needs PostgreSQL as its only data store, and no service of one cloud provider. On the host
     the backend connects to it with the application's role, never with the owner of the tables or a
     superuser, so row-level security holds there too.
  3. On the production host, over HTTPS, the preview and both files are built on Chromium, Firefox and WebKit,
     with the compiler, the template, the fonts and the dictionaries served as on the compose run: from the
     product's own address, compressed, kept in the browser's cache, under the same security policy.
  4. The production run refuses to start while a development-only switch is on, and names the switch. This
     holds for the payment emulation too: the run starts only with the real payment provider, and a real
     payment made on the host goes through from the checkout to the paid level, with its receipt, and its
     refund ends in the right account state.
  5. Operator backs up all data, which is all in PostgreSQL, with a documented command and restores it into an
     empty installation with another; after the restore the users sign in and find their library, resumes,
     release files, level and payments as before, and each release file still matches its stored hash.
**Plans**: TBD

## Progress

**Execution Order:**
Phases execute in numeric order: 1 → 2 → 3 → … → 34. A decimal phase runs between its integers.

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Local run and interface languages | 15/15 | Complete    | 2026-12-30 |
| 2. Accounts | 35/35 | Complete    | 2026-12-31 |
| 3. Google sign-in | 25/25 | Complete    | 2027-01-01 |
| 4. Library core | 24/24 | Complete    | 2027-01-02 |
| 5. Library sections | 23/23 | Complete    | 2027-01-02 |
| 6. Resume selection | 20/28 | In Progress | - |
| 7. PDF and live preview | 0/TBD | Not started | - |
| 8. Rewording | 0/TBD | Not started | - |
| 9. Derived resumes | 0/TBD | Not started | - |
| 10. DOCX output | 0/TBD | Not started | - |
| 11. Markets and anonymized variant | 0/TBD | Not started | - |
| 12. Resume language | 0/TBD | Not started | - |
| 13. Template settings | 0/TBD | Not started | - |
| 14. Releases | 0/TBD | Not started | - |
| 15. Compare | 0/TBD | Not started | - |
| 16. History and undo | 0/TBD | Not started | - |
| 17. Job postings and applications | 0/TBD | Not started | - |
| 18. Quality checks | 0/TBD | Not started | - |
| 19. Advanced library | 0/TBD | Not started | - |
| 20. Account export and deletion | 0/TBD | Not started | - |
| 21. AI wording review | 0/TBD | Not started | - |
| 22. Unconfirmed AI content | 0/TBD | Not started | - |
| 23. Match score | 0/TBD | Not started | - |
| 24. AI-drafted resumes | 0/TBD | Not started | - |
| 25. AI fair-use limits | 0/TBD | Not started | - |
| 26. Plans and prices | 0/TBD | Not started | - |
| 27. Limits by level | 0/TBD | Not started | - |
| 28. Checkout with payment emulation | 0/TBD | Not started | - |
| 29. Renewal and cancel | 0/TBD | Not started | - |
| 30. Operator views | 0/TBD | Not started | - |
| 31. Real payment provider | 0/TBD | Not started | - |
| 32. Live payments | 0/TBD | Not started | - |
| 33. PostgreSQL and containers | 0/TBD | Not started | - |
| 34. Production host and backups | 0/TBD | Not started | - |
