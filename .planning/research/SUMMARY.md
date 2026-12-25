# Project Research Summary

**Project:** Resume Constructor
**Domain:** Multi-user resume and CV builder SaaS (one experience library, many resumes, releases, AI help, paid
plans) on .NET 10, a React single-page app, PostgreSQL and Docker
**Researched:** 2026-12-25
**Confidence:** MEDIUM

This file joins five research files in this folder: `STACK.md`, `FEATURES.md`, `ARCHITECTURE.md`, `PITFALLS.md`
and `PRICING.md`. It does not repeat them. Where two files disagree, both positions are named in
"Where the research files disagree". Decisions that only the owner can make are in one list, "Decisions for the
owner before requirements are scoped".

A sixth file, `CLIENT-SIDE.md`, was added after this summary, on the owner's question whether most of the work can
run in the browser. It measured the render time and found a browser build of Typst on the server's version, so it
replaces three statements below; each one is marked. Its recommendation: the server builds every file and makes
every decision, and the browser may compile the live preview as a second preview source.

## Executive Summary

Resume Constructor is a resume builder whose core is a data model, not a designer. A person keeps their
experience once in a library. A resume stores only statements about library items (show, hide, order, reword).
One pure function, the resolver, turns library plus resume plus parent chain into a resolved resume. Preview,
export, release, compare, checks, the match score and the AI gate all read that one result. All five files agree
on this shape, and it is proven in the owner's CLI tool. The market research shows the idea of a shared source is
no longer unique (Teal, Simplify, Huntr, Europass), but no product read has a resume that follows a parent, a
frozen copy of what was sent, a content compare, or an enforced "unconfirmed AI content cannot leave" rule. Those
four, plus an ATS-first DOCX, are what the product sells. AI tailoring, a match score, checks and cover letters
are table stakes and do not set it apart.

The recommended build: Typst as a bundled binary for PDF and the live preview (the preview is the real file),
the Open XML SDK for DOCX, EF Core with Npgsql, ASP.NET Core Identity with a cookie session, one PostgreSQL
database for data, files, the job queue and keys, Caddy in front, and no Redis. AI and payments each sit behind
one port. The payment port is implemented first by an emulation that sends signed events to the same webhook
inbox the real provider will use, and by a merchant of record (Stripe Managed Payments, Paddle as the fallback)
in the last phases. Build the model first: library, resumes and resolver, one plain template, releases. Template
settings, AI and plans come after. Isolation per user, the change log, translation files and the backend-owned
contract go into the first slice, because each is cheap there and costly later.

The main risks are: (1) v1 is too large to ship as listed, so a launch line must be drawn before requirements;
(2) the merge rules of "follows the parent" are the hardest design and need a written specification; (3) one
user reading another user's resume, prevented by a user ID in every table, query filters, row-level security and
a generated cross-user test; (4) an AI claim the user never approved reaching an export, prevented by proposals
made of domain commands, a deterministic facts check and a gate in the domain layer; (5) AI cost with no ceiling
and a price set before the cost is measured; (6) a payment emulation that models only "click, success", which
would force a rewrite when the real provider arrives. Pricing research recommends a "Search Pass" (30 or 90
days, no automatic renewal, an AI allowance in credits) over a subscription, with MEDIUM to LOW confidence. The
emulation is the tool to test that choice.

## Key Findings

### Recommended Stack

Details and versions: `STACK.md`. The foundation (.NET 10, React, TanStack, orval, PostgreSQL, Docker) is fixed
and was not researched again. Every version below was read from its registry on 2026-12-25. Stay in the `10.x`
band of Microsoft packages; .NET 11 exists and its packages must not be pulled in.

**Core technologies:**

- **Typst CLI 0.15.1** (bundled static binary): PDF, cover letters and the live preview. Deterministic, takes
  user text as data, Apache-2.0, carries over the owner's template knowledge. Render time, measured later in
  `CLIENT-SIDE.md`: about 57 ms for a two-page resume, with `--ignore-system-fonts`.
- **Server-rendered PDF shown with `pdfjs-dist` 6.5.438**: the only preview that is the downloaded file. This
  summary first ruled Typst in the browser out, because typst.ts was built on Typst 0.14.2. `CLIENT-SIDE.md`
  found release candidate 0.8.0-rc4 on Typst 0.15.1, with the same layout as the server's PDF, and recommends
  it as a second preview source after the server path exists.
- **`DocumentFormat.OpenXml` 3.5.1**: the ATS-first DOCX, written directly so heading styles, tabs and
  numbering are exact. Also reads uploaded DOCX files.
- **EF Core 10.0.16 + Npgsql 10.0.4, PostgreSQL 18.7**: data, `jsonb` release snapshots with a schema version
  and a SHA-256, UUID version 7 keys. Migrations run as a one-shot step, never at app start.
- **ASP.NET Core Identity 10.0.16, cookie session, own endpoints** (not `MapIdentityApi`): built-in sign-in that
  fits the repository's contract rules. Data Protection keys are stored in PostgreSQL.
- **MailKit 5.2.0 over SMTP, Mailpit in the dev profile**: works on any host.
- **Anthropic C# SDK 13.25.0 with `Microsoft.Extensions.AI` 10.11.1, behind the product's own port**:
  structured output as proposals, token usage on every response. The vendor choice is LOW confidence and
  reversible; the three large vendors price their tiers the same.
- **A payment port with two implementations**: `Integration.PaymentEmulation` first, `Stripe.net` 53.3.0 with
  Stripe Managed Payments (merchant of record) last. Paddle is the fallback. Lemon Squeezy is closing.
- **A PostgreSQL outbox and one hosted worker, no job library**: `SELECT … FOR UPDATE SKIP LOCKED`.
- **Frontend additions**: `i18next`, `react-aria-components` (primitives and drag and drop with keyboard
  support), `@tanstack/react-form`, Tiptap with a three-mark schema, `eventsource-parser`.
- **Supporting**: PdfPig 0.1.16 (text extraction, page count), `WeCantSpell.Hunspell` 7.0.1, DiffPlex 1.9.0,
  Caddy 2.11.9 (one origin, automatic TLS), built-in OpenAPI 3.1 written at build time, committed and checked
  in CI.

**Not used:** Redis, MinIO (archived), QuestPDF (revenue-bound licence; kept as the fallback if a process per
render is too slow), headless Chromium, iText (AGPL), event sourcing, tokens in browser storage, a client state
library, an Alpine .NET image (no ICU data).

### Expected Features

Details, competitor tables and sources: `FEATURES.md`.

**Must have (table stakes):**

- Sign-up, sign-in, e-mail verification, password reset; delete account and export data
- The library with the core kinds **and** more section kinds (projects, certifications, volunteering, awards,
  publications, courses, a custom section). These are not in `PROJECT.md` and change the library schema
- Import of an existing resume (PDF, DOCX, pasted text) with a review step; autosave
- Many resumes, rename, duplicate; a resume linked to a saved job posting
- A content editor beside a live preview; a small set of templates with settings
- PDF with a real text layer; A4 and US Letter; a free download with no watermark
- AI: tailoring to a posting with missing keywords, a coverage score, wording review, accept or reject per
  change
- A resume check (spelling, length, lint); saved postings and a basic application log; cover letters
- Prices and limits shown before work starts; cancel inside the account
- Interface language apart from resume language; translated section labels
- WCAG 2.1 AA in the app and a responsive site (neither is in `PROJECT.md`)

**Should have (differentiators):**

- A derived resume that follows its parent (rare: found in no product read)
- A release: a frozen, numbered, named copy that downloads again exactly as sent (rare)
- The application log pointing at the release that was sent
- Compare two resumes or releases by content (rare)
- AI content marked unconfirmed and blocked from release and export, with a facts check (rare)
- ATS-first DOCX (half of the market read exports PDF only)
- A notice when the text under a rewording changed; an "independent copy" beside "derive"
- A market setting per resume: paper, date format, the word "CV" or "resume", label set, optional photo and
  personal fields
- An anonymized variant; the ATS extraction check on the product's own built files
- An honest paywall (the market's worst complaints are about billing, not features)
- Advanced, opt-in: tags, alternative wordings, rules, fragments, computed values (rare, off by default)

**Defer (v2+), as `FEATURES.md` proposes:**

- Fragments and computed values; a share link to a release; a browser extension; an API or MCP server; more
  interface languages; public example pages. Native apps, auto-apply, a recruiter database, a free canvas and a
  full application pipeline are anti-features.

`FEATURES.md` also proposes a middle group "after validation (v1.x)". That group conflicts with `PROJECT.md` and
other files; see the disagreement table.

### Architecture Approach

Details, table shapes, merge rules and anti-patterns: `ARCHITECTURE.md`. One ASP.NET Core host, with the worker
as a hosted service inside it. The layer graph of the foundation is kept. Per-user data is small, so the
Application loads a whole aggregate, the Domain checks every rule in C#, and the DAL saves changed rows.

**Major components:**

1. **Library** — items with stable IDs in one generic `library_item` table (kind, parent, position, a small
   `facts` JSON), texts per language in `library_text`. The language column exists from the first migration.
2. **Resumes** — a sparse set of `resume_entry` rows: pick, position, rewording plus the wording it was written
   against, optional rules. The simple UI and the advanced model are one stored model.
3. **Resolver** — pure stages in Domain: merge chain, select, order, word, compute, anonymize, giving
   `ResolvedResume` and a report. Then layout gives a versioned `RenderView`. Text is spans, never markup.
4. **Rendering and preview** — two renderers read one render view. The preview is cached in process by a hash
   of the render view, template version and renderer version.
5. **Releases** — immutable rows: resolved content, render inputs, statements, version, the stored PDF and DOCX
   bytes, toolchain versions. Download serves stored bytes. Rebuilding is a check, not the download path.
6. **History** — an append-only change log per aggregate, written in the same transaction as the change. Undo
   is a new change. Compare is one diff function over two resolved resumes.
7. **AI** — a run produces a proposal made of the same commands the UI uses. "Unconfirmed" lives on the text
   holder (provenance), is copied onto each resolved unit, and one `ReleaseGate` checks it.
8. **Entitlements and Billing** — features ask "may this user do X". Billing only turns provider messages into
   events. Plans are data in a versioned configuration file. Nothing is granted on the return redirect.
9. **Isolation** — a user ID in every table, EF Core query filters, PostgreSQL row-level security with a
   transaction-local setting, and a two-user test over every route.
10. **Privacy** — every component registers an export contributor and an erase contributor.

Three consequences of the layer graph need a decision record: the render view DTO is a versioned contract in
`Integration.Abstractions`; the user ID enters the DAL only through `BeginForUser(userId)`; and where ASP.NET
Core Identity sits (a port and `Integration.Identity` is recommended).

### Market and pricing

Details, evidence labels and the full tables: `PRICING.md`. This is research for a business decision, not
financial, tax or legal advice.

- **What the market does.** All 14 products read sell an auto-renewing subscription. At least 11 sell a
  quarterly plan. Monthly prices cluster at 22 to 29 (USD or EUR) for builders and 40 to 50 USD for job-search
  suites. Only Novoresume sells a one-time pass. No product sells AI by credits alone.
- **What users and regulators dislike.** A cheap trial that renews at about 25 every 4 weeks, and a paywall met
  only at download. The EU has required an online withdrawal function since 19 June 2026. The UK subscription
  regime is expected in 2027 (sources give January and spring). The US acts under existing law and state rules.
- **How job seekers buy.** The need lasts weeks. US median unemployment was 12.2 weeks in November 2026. Expect
  one to three paid months per customer. Churn is built in.
- **AI cost.** On a mid-tier model one tailoring run costs about 0.07 USD and a typical active month about
  2 USD per paying user. On a small model the same month costs about 0.11 USD. An uncapped heavy user costs
  more than a plan earns, so "unlimited AI" is not safe. Token counts are estimates, not measurements.
- **Recommendation: Option 2, the "Search Pass".** One paid level sold for 30 days (19) or 90 days (39), with
  no automatic renewal, 120 AI credits per 30 days and top-ups of 100 credits for 9. One credit is planned at
  0.025 USD of mid-tier cost. Option 1 is a two-level subscription (15 and 29 a month). Option 3 is a free
  product with paid AI credits only.
- **Proposed free tier.** The whole library, 3 resumes including derived ones, the composer and preview, clean
  PDF, 3 releases, 7 days of history, 2 templates, basic checks, the application log, and 10 one-time AI
  credits after e-mail verification. Paid: unlimited resumes, DOCX, the anonymized variant, compare, full
  history, all templates, the ATS extraction check, the full match report, cover letters, the AI allowance.
- **Six rules to adopt.** No trial that turns paid by itself. Periods in calendar months or days, never "every
  4 weeks". Every limit visible before work starts. Cancel in two clicks. Nothing deleted or locked when a paid
  period ends. AI sold with a stated allowance.
- **Payments and tax.** A merchant of record costs one to two points of revenue more than a plain processor and
  removes tax registration in four regions. Do not sell anything under about 9: the fixed fee eats it.
- **What the emulation must record.** Each limit hit by type, the first limit hit, checkout steps, the paywall
  the user came from, real tokens and cost per action, allowance use, pass life and re-purchase. Limits, credit
  weights, allowances, prices and pass lengths must be changeable without a code change. The emulation shows
  choices, not willingness to pay.
- **Proposed first targets** (assumptions): activation 30%, free to paid 3% in 30 days, gross margin 70% or
  more, AI cost under 3 USD per paying customer per 30 days.

### Critical Pitfalls

All 46 pitfalls with their prevention phase: the mapping table near the end of `PITFALLS.md`. The ten that shape
the roadmap:

1. **Resumes that copy library text (11)** — stable IDs from the first migration; a resume stores selections
   and rewordings only; text is copied in exactly one place, the release.
2. **Live inheritance without written merge rules (12)** — write the rules as a specification before building;
   store a child as differences; forbid cycles; test the resolver with generated cases.
3. **Another user's resume through an ID (36)** — one access layer that always filters by user; a foreign ID
   answers 404; a test generated from the contract calls every endpoint as the wrong user.
4. **An unapproved AI claim reaches an export (17)** — schema-checked proposals on the user's own IDs; a
   deterministic facts check; the gate in the domain layer on the resolved resume, not in the UI.
5. **Preview and download from different engines (5)** — one engine for both, addressed by a content hash.
6. **A release that cannot be produced again, or is not frozen (7, 15)** — store the built bytes; no update
   path in code; a database guard; computed values frozen at release time.
7. **Undo and history designed after the features (16)** — the change log starts with the first library write.
8. **AI cost with no ceiling, and free-tier abuse (21, 32)** — a usage record per call from the first AI
   feature; reserve before the call, settle after; budgets per request, per user and global; no AI before
   e-mail verification.
9. **A payment emulation that models only the happy path (28, 29)** — a fake provider behind the real port,
   with delayed, duplicate and out-of-order signed events, an operator page for every case, and a guard that
   refuses to start it in production.
10. **A first version that is too large, and onboarding that asks for everything (42, 40)** — draw the launch
    line in the requirements; measure time to the first downloadable resume; build templates and the designer
    after the content model.

Also binding on every phase: ATS reading order and glyph extraction (1 to 3), font licences (6), the renderer
and upload parser treated as hostile-input code (10, 35), three separate locales (37), no text built in code
(38), and backups that are restored on a schedule (43).

## Where the research files disagree

Each row names both positions. The last column is this summary's recommendation. Rows marked "owner" also appear
in the owner list below.

| # | Topic | Position A | Position B | Recommendation |
|---|-------|-----------|-----------|----------------|
| 1 | What belongs in v1 | `PROJECT.md` lists everything as Active. `ARCHITECTURE.md` builds everything, including the advanced model (step 10) and compare (step 7). `PRICING.md` sells compare and the anonymized variant as paid features at launch | `FEATURES.md` moves compare, the anonymized variant, the target-role AI, the interview, a second content language and all advanced features to "after validation". `PITFALLS.md` (42) names cover letters, rules, fragments, computed values, the interview and multi-language content as candidates to leave v1 | Owner. Suggested line: keep compare and the anonymized variant in v1 (small once releases and outputs exist, and they carry the paywall). Move the advanced model, the interview and second-language content after launch |
| 2 | Where built files live | `STACK.md` and `ARCHITECTURE.md`: bytes in a PostgreSQL table behind a file port. One backup, one transaction, one erase path, no extra component | `PITFALLS.md` (43 and the performance table): built files in database rows bloat dumps; use a volume or an S3-compatible store with a hash and path in the row | PostgreSQL first, behind the port, with a stated size trigger for the move. Confirm in the platform phase. All three files agree MinIO is not an option |
| 3 | Where AI calls run | `STACK.md`: inside the request, as a stream, because the user is waiting | `ARCHITECTURE.md` and `PITFALLS.md` (22): every run is a durable `AiRun` row executed by the worker; the browser follows it over server-sent events | The worker. A run then survives a reload and a deploy, and metering has one place. Token streaming stays for the interview and cover letters |
| 4 | Where rendering and upload parsing run | `STACK.md`: the Typst binary and PdfPig inside the API image, one process per render. `ARCHITECTURE.md`: a separate render service only at large scale | `PITFALLS.md` (10, 35): a separate container with no network, a read-only file system and resource limits; "render code inside the API process" is a warning sign | Decide in the rendering spike. Typst takes data only and has no network access, which lowers the risk. Upload parsing is the stronger case for a separate worker |
| 5 | Compose files | `STACK.md`: one `compose.yaml` with profiles; separate files drift | `PITFALLS.md` (44): separate development and production files; one file for both is "never acceptable" | One base file plus a production override, and a startup check that refuses development switches (emulation, mail catcher) in production. This also meets `PROJECT.md` ("one docker-compose command") |
| 6 | How history is captured | `STACK.md` and `PITFALLS.md` (16): each command writes its forward and inverse change; do not use an interceptor that records column changes | `ARCHITECTURE.md`: the DAL builds before and after images from tracked changes on save, so no feature can forget | Decide in the library phase, before the first write command. A test that every write endpoint produces a change set is needed either way |
| 7 | How much the payment emulation models | `PRICING.md`: with a pass, the emulation is "click pay, redirect, set the pass end date" | `PITFALLS.md` (28) and `ARCHITECTURE.md`: the full life of a subscription, with renew, failed, past due, refunded and disputed events | Build the port, the signed events, the inbox and refunds and disputes in every case. Build renewal and past-due states only if the owner picks Option 1 or wants the opt-in renewal switch |
| 8 | Model tier and AI cost | `STACK.md`: start tailoring and import on Opus 5.6 (about 0.17 USD per run) and move down only when an evaluation allows | `PRICING.md`: the credit scheme is sized for the mid tier (about 0.07 USD per tailoring run, 3 credits) | Owner. On Opus a tailoring run costs about twice its credit budget, so the allowance or the price must change. Measure real cost in the first AI phase before fixing prices |
| 9 | Number of templates at launch | `FEATURES.md`: 4 to 6 | `PITFALLS.md` (40): two or three, because each multiplies the test matrix. `PRICING.md`: 2 free, more paid | Owner. Three fits both the paywall and the test cost |
| 10 | Order of templates, releases and derived resumes | `ARCHITECTURE.md`: DOCX, settings and a second template (step 6), then releases (7), then derived resumes (9) | `PITFALLS.md` (40): library, resumes and inheritance, one plain template with PDF and DOCX, releases; settings after that. `FEATURES.md`: inheritance is cheaper inside the first resume model | The resolver accepts a chain from its first version. DOCX comes before releases, because a release stores both files. Settings and the gallery come after releases |
| 11 | After a release, does the working resume follow its parent | `PROJECT.md` and `PITFALLS.md` (12): "until it is released" | `ARCHITECTURE.md`: yes, it keeps following; the release is the frozen thing; offer "detach" | Owner |
| 12 | A missing translation of a library text | `ARCHITECTURE.md`: fall back to the primary language and report it | `PITFALLS.md` (37): never fall back; block or flag the build | Fall back in the preview with a visible flag, and treat it as a blocking check at release |
| 13 | Version numbers and when a release is made | `PROJECT.md` and `ARCHITECTURE.md`: `major.minor.patch`, an explicit release | `PITFALLS.md` (41) and `FEATURES.md`: download or "mark as sent" creates the saved version; simple numbers (v1, v2) | Owner. Note the clash with the proposed free limit of 3 releases if every download makes one |
| 14 | Row-level security | `ARCHITECTURE.md`: all three isolation layers with the first table | `PITFALLS.md` (36): query filters first; row-level security is a second layer to decide at planning | With the first table, after a short spike. Adding it to forty tables later is its own project |
| 15 | Smaller points | `STACK.md`: `xmin` as row version; `ToJson()` for typed JSON; DiffPlex on the server; `CultureInfo` for dates | `ARCHITECTURE.md`: a `revision` counter per aggregate; hand-written JSON mapping; word diff in the frontend; month names from label files | Settle each in its phase. Month names from label files is the safer choice: a release must freeze its labels |

## Decisions for the owner before requirements are scoped

**Pricing and plans**

1. **Pricing option.** Option 1 (subscription), Option 2 (Search Pass, recommended) or Option 3 (credits only).
   It decides how much the emulation and the billing states must model.
2. **What is free.** The number of resumes (3 proposed), whether DOCX is paid (proposed: paid and labelled),
   the number of free releases (3), free templates (2), the history window (7 days), and whether derived
   resumes are free (proposed: yes, so the core value is felt before payment).
3. **The free AI trial.** 10 credits once, or a small monthly allowance. Whether the trial covers the first
   import.
4. **Prices and top-ups.** 19 and 39, or another pair. Top-ups for pass holders only, or for everyone.
5. **Model tier per AI feature.** Quality against cost; it sets the size of the allowance (row 8 above).
6. **The success metric.** Proposed: paying customers per month with gross margin at 70 percent or more.
7. **The payment provider family, and where the business is established.** Stripe Managed Payments needs a
   supported country and a review. Choose before the emulation is designed, and apply early.

**Scope of v1**

8. **Section kinds in the library.** Add projects, certifications, volunteering, awards, publications, courses,
   interests, references and a custom section, or keep the six kinds in `PROJECT.md`. Decide before the schema.
9. **Which items move out of v1** (row 1 above): compare, the anonymized variant, the target-role AI, the
   interview, a second content language, tags and alternative wordings, rules, fragments and computed values,
   cover letters.
10. **Photo and personal fields** (date of birth, nationality, work permit) for Spain and other EU markets:
    in v1, later, or never.
11. **The number of templates at launch** (row 9).
12. **Sign-in with Google at launch.** Adding it later needs account-linking rules.
13. **A guest mode** before sign-up, or an account with a verified e-mail before any AI use (recommended).
14. **The minimum age** in the terms (16 is suggested).
15. **The Spanish variant** (Spain first is suggested) and the form of address.
16. **Accessibility and phone use as requirements.** WCAG 2.1 AA and a responsive site are not in `PROJECT.md`.
17. **An importer for the owner's CLI library.** Recommended: later.

**How the model behaves**

18. **After a release, does the working resume keep following its parent?** (row 11)
19. **Does a new library item appear by itself in existing resumes?** Recommended: no in the simple mode, shown
    as "new in your library"; yes when a section uses rules.
20. **May a derived resume hide what it inherits?** Recommended: yes. This differs from the CLI tool.
21. **Does editing an unconfirmed text by hand confirm it?** Recommended: no; confirming stays one explicit
    click per claim.
22. **Does a stale rewording block a release,** or only warn?
23. **When is a release made, and how is it numbered?** (row 13)
24. **How long is history kept,** per plan.
25. **The words on screen.** "Library" or "Your experience"; "release" or "saved version"; "derive" or "based
    on". Competitors already teach "base resume" and "tailored resume".

**Needs a professional, not a decision**

26. A lawyer or an accountant should confirm, before launch: the lawful basis for special category data in
    resumes, the withdrawal right for a pass that is used at once, EU and UK price display, US state tax rules,
    the EU AI Act transparency duties, and whether an EU or UK representative is needed.

## Implications for Roadmap

Twenty phases are suggested. They can be merged where the roadmap wants coarser slices; the order is what
matters. The owner's rule is kept: the payment emulation (phase 12) comes before any real payment, and the real
provider is connected in the last phases (phase 19). Phases 1 to 5 are the first end-to-end slice: sign up, add
one job, make a resume, see the preview, download a PDF.

### Phase 1: Platform spine
**Rationale:** Every later phase uses it, and each part is cheap now and costly later.
**Delivers:** PostgreSQL and Caddy in compose on one origin; the Domain, Application and DAL projects; EF Core
migrations as a one-shot step; the unit of work opened for a user; the OpenAPI document written by the backend
at build time, committed and checked in CI; translation files, the literal-text lint rule and the key-parity
test; secret handling for a public repository; the startup check against development switches.
**Uses:** EF Core, Npgsql, `Microsoft.AspNetCore.OpenApi`, i18next, Caddy, Testcontainers.
**Avoids:** Pitfalls 38, 44, and the groundwork for 36 and 43.

### Phase 2: Accounts and isolation
**Rationale:** Isolation must exist before the first table with user data.
**Delivers:** Sign-up, sign-in, e-mail verification, password reset, sign out everywhere; the cookie session and
the cross-site request check; Data Protection keys in PostgreSQL; the mail port with the outbox worker; rate
limits; a user ID column, query filters and row-level security; the generated two-user test; the minimum age
and terms at sign-up.
**Addresses:** Accounts (table stakes).
**Avoids:** Pitfalls 33, 34, 36, 45, and the verification half of 32.

### Phase 3: Library core
**Rationale:** The core value starts here, and three schema decisions cannot be added cheaply later: the item
kinds, a language slot on every text, and stable IDs.
**Delivers:** Library items of every chosen kind, editors, autosave, partial dates and one display-name field,
archive in place of delete, the change log written on every save, optimistic concurrency, and a one-page data
map of personal data.
**Addresses:** Library (core and extra section kinds).
**Avoids:** Pitfalls 11, 14, 16, 24, 39.

### Phase 4: Resumes and the resolver
**Rationale:** The second half of the core value. The resolver is the type everything else reads.
**Delivers:** A resume as statements about items: tick, reorder, reword with the wording it was written
against; the stale flag; a content language and a market per resume; the resolver as pure stages that already
accept a parent chain; the composer's content pane with reasons and origins.
**Addresses:** Resumes as selections; the stale-rewording notice.
**Avoids:** Pitfalls 11, 13, 37, 41.

### Phase 5: PDF rendering and live preview
**Rationale:** Completes the first slice. The preview path must be fixed before any template work.
**Delivers:** The render view contract at version 1; the Typst renderer behind its port with isolation and
limits; one plain single-column template; the font register with licences and a missing-glyph warning; the
preview by content hash with debounce and cancel; a draft PDF download; extraction fixtures for reading order.
**Uses:** Typst CLI, `pdfjs-dist`, PdfPig.
**Avoids:** Pitfalls 1, 2, 5, 6, 10.

### Phase 6: DOCX output and markets
**Rationale:** Proves that one render view serves two formats before releases start to store both.
**Delivers:** The ATS-first DOCX with real styles and no tables; `OpenXmlValidator` in tests; A4 and US Letter;
date formats and label files per resume language; the market setting.
**Uses:** `DocumentFormat.OpenXml`.
**Avoids:** Pitfalls 1, 3, 6, 37.

### Phase 7: Releases and compare
**Rationale:** The clearest unique feature. The frozen format should settle early, because every later feature
adds to what must be frozen.
**Delivers:** Release as one transaction: resolve, gate, version, render, store rows and bytes; download again
from stored bytes; names; the changelog; compare of two resolved resumes; a database guard and an architecture
test against any update of a release; a deterministic rebuild test.
**Addresses:** Versioning (releases, numbers and names, compare).
**Avoids:** Pitfalls 7, 15.

### Phase 8: Derived resumes
**Rationale:** Needs a stable resolver and a clear meaning of "released". The hardest design in the product.
**Delivers:** The parent link, the written merge rules, the cycle check and depth cap, "detach", an independent
copy beside "derive", origin shown on every item, and the reach of a parent edit shown before saving.
**Addresses:** A derived resume follows its parent (rare).
**Avoids:** Pitfalls 12, 41.

### Phase 9: History and undo
**Rationale:** The data has been recorded since phase 3. This phase is the timeline and the undo rules.
**Delivers:** The history view for the library and each resume, undo of the latest change with a conflict
message, grouped typing, a retention rule, a trash with restore.
**Avoids:** Pitfall 16.

### Phase 10: Template settings and gallery
**Rationale:** The designer comes after the content model, by design.
**Delivers:** Settings as steps on a scale and checked palettes; section order; one or two columns in the PDF
with the ATS warning at the setting; the second and third template; layout rules; a visual regression matrix.
**Avoids:** Pitfalls 8, 40, and the contrast rule of 4.

### Phase 11: Quality checks and the anonymized variant
**Rationale:** Both read the resolved resume and the built files, which now exist.
**Delivers:** Spelling in the resume's language with a personal word list; content lint; the page limit by
market; the ATS extraction check with two extractors against the render view; the anonymized variant applied in
the resolver, with a leak test over text, metadata and links.
**Uses:** `WeCantSpell.Hunspell`, PdfPig.
**Avoids:** Pitfalls 3, 9, 39.

### Phase 12: Plans, entitlements and the payment emulation
**Rationale:** Must exist before AI, because AI is paid and metered. This is the owner's emulation step.
**Delivers:** The Entitlements service (`Check`, `Reserve`, `Settle`); plans as a configuration file; the
usage and credit ledgers; the payment port; `Integration.PaymentEmulation` with its own checkout page and
signed events to the real webhook endpoint; the inbox and worker; an operator page that causes every case;
paywall marks beside each paid control; cancel and withdrawal flows; the measurement events from `PRICING.md`;
a guard that refuses the emulation in production.
**Addresses:** Plans, limits, an honest paywall.
**Avoids:** Pitfalls 28, 29, 30, 31.

### Phase 13: AI foundation and wording review
**Rationale:** Wording review is the smallest full loop of run, proposal, accept and confirm.
**Delivers:** The AI port and vendor project; `AiRun` rows executed by the worker; progress over server-sent
events; proposals as typed commands; provenance and the unconfirmed mark; the facts check; the release and
export gate; a usage record per call; budgets per request, per user and global; an evaluation set; the AI
notice at first use; every screen working with AI switched off.
**Uses:** The Anthropic SDK, `Microsoft.Extensions.AI`, `eventsource-parser`.
**Avoids:** Pitfalls 17, 18, 19, 21, 22, 23, 32.

### Phase 14: Postings, coverage and tailoring
**Rationale:** Needs postings, resumes and the AI loop. Coverage needs no generation and can ship first.
**Delivers:** Saved postings (pasted text first, a guarded link fetch second); requirements read from a
posting; coverage with "do you have this?" questions; tailoring as proposals; the resume for a target role if
it stays in v1.
**Avoids:** Pitfalls 4, 20.

### Phase 15: Import and first-run onboarding
**Rationale:** Import is the first thing a new user does, but it depends on the AI loop and the trial rules.
**Delivers:** Upload limits and hostile-file handling; text extraction; the import as a proposal with a review
step beside the original; paste as a fallback; the three ways in; the first resume made without asking; time to
the first download measured. The interview, if it stays in v1.
**Avoids:** Pitfalls 35, 42.

### Phase 16: Applications log and cover letters
**Rationale:** They read releases, postings and the AI loop.
**Delivers:** The log of which release went where and when; a cover letter per application with the template's
styling and an AI draft.

### Phase 17: Advanced model and a second content language
**Rationale:** Extends the same stored model, after the simple path is complete. The first candidate to leave
v1.
**Delivers:** Tags, alternative wordings, rules mode; then fragments and computed values; the UI for library
texts in a second language with staleness per translation.
**Avoids:** Pitfalls 37, 41.

### Phase 18: Privacy, legal texts and accessibility
**Rationale:** Contributors are added per component as it is built. This phase wires and proves the whole, and
the payment provider's review needs the legal pages.
**Delivers:** Account export and deletion as jobs; the deletion test over the personal-data register; the
privacy notice, terms and refund policy; processor agreements; the breach runbook; a WCAG 2.1 AA pass; Spanish
checked in e-mails, errors, labels and AI output.
**Avoids:** Pitfalls 24, 25, 26.

### Phase 19: Real payment provider
**Rationale:** The owner's rule: last. The adapter swap is small if phase 12 was built to the real shape.
**Delivers:** `Integration.Stripe` (or the fallback) behind the same port; real signatures; daily
reconciliation; tax-inclusive and tax-exclusive price display per market; provider settings for cancellation
and reminders.
**Avoids:** Pitfalls 27, 29, 30.

### Phase 20: Launch hardening
**Rationale:** A public launch on one host needs proof, not hope.
**Delivers:** Off-host encrypted backups of database, files and keys, with a restore drill; alerts; log rules
and rotation; e-mail authentication records and a delivery test; the production compose override; a manual
pass of sample files through real ATS products.
**Avoids:** Pitfalls 3, 43, 44, 45, 46.

### Phase Ordering Rationale

- **Dependencies.** Accounts before any owned table. Library before resumes. The resolver before rendering.
  Both outputs before releases. Releases before the application log and before the meaning of "follows until
  released". Entitlements before AI. The AI loop before every AI feature. Legal pages before the provider's
  review.
- **Cheap now, costly later.** Isolation, the change log, translation files, the contract from the backend, the
  language slot and the render view contract are all inside the first five phases, although the user sees none
  of them.
- **The model before the designer.** One plain template carries the product through releases. Settings and the
  gallery wait until phase 10.
- **Payments.** The emulation in phase 12 exercises the same port, webhook endpoint, inbox and worker that the
  real provider uses in phase 19. Two owner tasks run in parallel from phase 12: choosing the provider family
  and applying for the account.
- **Cut line.** If v1 must shrink, phase 17 goes first, then the interview and the target-role AI inside phases
  14 and 15, then cover letters.

### Research Flags

Phases likely needing deeper research or a spike during planning:

- **Phase 2:** row-level security with EF Core transactions and pooling is a community pattern; where Identity
  sits in the layer graph needs a decision record.
- **Phase 5:** render time per edit, deterministic output, isolation of the binary. A spike before planning.
- **Phase 8:** the merge rules need examples agreed with the owner, and an hour of hands-on use of Teal.
- **Phase 9:** conflict handling and what the timeline shows are product design as much as code.
- **Phase 12:** the billing state model must be drawn from the chosen provider's documentation and the chosen
  pricing option.
- **Phase 13:** provider data terms and retention, whether the `IChatClient` adapter passes structured output
  and cache control through, evaluation design, measured cost per action.
- **Phase 15:** extraction quality from real PDF and DOCX files is unknown.
- **Phase 17:** fallback rules and the AI translation flow.
- **Phase 18:** needs a lawyer, not only research.
- **Phase 19:** eligibility, tax display, and how withdrawal duties split between the provider and the product.

Phases with standard patterns (research can be light):

- **Phase 1, 3, 4, 6, 7:** well-documented libraries, and the model is specified in `ARCHITECTURE.md`.
- **Phase 10, 11, 16, 20:** standard practice, with the checks listed in `PITFALLS.md`.
- **Phase 14:** the link fetch follows the OWASP guidance; the rest reuses phase 13.

## Confidence Assessment

| Area | Confidence | Notes |
|------|------------|-------|
| Stack | MEDIUM | Every version read from its registry and checked against official docs or source. No curated documentation provider was available, so nothing reached HIGH. LOW for the AI vendor, the payment provider until approval, file storage and "no job library" (judgements) |
| Features | MEDIUM | MEDIUM for claims read on vendor pages today; LOW for search extracts and competitor-written reviews. Teal, Zety and Canva could not be opened. No product was used hands-on |
| Architecture | MEDIUM | Framework and database facts read on vendor pages. The model, the merge rules and the change log are reasoned recommendations, grounded in the owner's CLI tool. The row-level security pattern is unproven with EF Core here |
| Pitfalls | MEDIUM | ATS, payment, sign-in and upload points rest on vendor and OWASP pages. Legal points are research notes with moving dates. Several items are the researcher's own knowledge, marked LOW |
| Market and pricing | MEDIUM | Eight vendor price pages read directly; five more cross-checked. Token counts are estimates. LOW to MEDIUM for "pass over subscription": only one competitor sells a pass |

**Overall confidence:** MEDIUM

### Gaps to Address

- **Render time was not measured when this summary was written.** `CLIENT-SIDE.md` measured it since: about
  57 ms a render on one laptop. A Linux server is still to be measured. Spike in phase 5.
- **Real AI cost per action is unknown.** Measure in phase 13 and update credit weights before prices are fixed.
- **Willingness to pay is unknown.** The emulation shows choices and stopping points only.
- **Stripe eligibility depends on the seller's country,** which the research does not know. Apply early.
- **Teal's sync behaviour was read from search extracts only.** Use it by hand before phase 8.
- **Legal points need a professional:** special category data, the withdrawal right for a pass, the UK regime's
  start date, the EU AI Act duties, representatives, US state tax.
- **Licences to check file by file:** bundled fonts and Hunspell dictionaries.
- **Job posting by link will often fail.** Pasted text is the main path; no job board was tested.
- **Import accuracy is unknown.** Plan the review step as if errors are common.
- **No data on phone use, on employed job seekers, or on EU, UK and Canadian search length.**
- **Canada and French:** whether selling to Quebec needs a French interface was not researched.
- **ICU data in the API image** and Spanish screen-reader texts in React Aria: confirm when first used.
- **An off-host backup** is named by `STACK.md` as not covered; it is placed in phase 20.

## Sources

No source reached HIGH: no curated documentation provider was available to any researcher. Full lists with URLs
are at the end of each research file.

### Primary (HIGH confidence)

- None.

### Secondary (MEDIUM confidence)

- NuGet, npm, GitHub releases and Docker Hub — every version, licence and dependency range in `STACK.md`
- Typst source at tag `v0.15.1`, its changelog and PDF reference — flags, determinism, tagged PDF
- Microsoft Learn — Identity for single-page apps, Data Protection keys, anti-forgery, OpenAPI in .NET 10, EF
  Core 10 query filters, HybridCache
- PostgreSQL documentation — row security, `set_config`, the image's data path change in version 18
- Anthropic, OpenAI and Google pricing pages; Anthropic retention and deprecation pages
- Stripe documentation — webhooks, Managed Payments and eligibility; Paddle and Polar pricing pages
- OWASP cheat sheets — password storage, SSRF, file upload, XXE, server-side document rendering
- Greenhouse, Workable, Textkernel and Bullhorn pages on resume parsing
- Vendor pages of Rezi, Resume.io, Kickresume, Enhancv, FlowCV, Novoresume, Huntr, Resume Worded, Careerflow,
  Simplify, Jobscan, Reactive Resume, Europass, LinkedIn Help — features, limits and prices
- UK National Careers Service and Job Bank Canada — resume conventions
- US Bureau of Labor Statistics and Huntr's Q3 2026 report — length of a job search
- Law-firm summaries, cross-checked — the EU withdrawal function, the UK subscription regime, the FTC rule, the
  European Accessibility Act, the EU–US Data Privacy Framework appeal
- The owner's CLI tool documentation — the model, the merge rules and the checks

### Tertiary (LOW confidence)

- Search extracts of Teal's help centre and blog, and third-party figures for Teal, Zety, Enhancv and
  Novoresume prices — need one manual look before they are quoted
- Trustpilot and complaint sites on paywalls and renewals — self-selected
- Vendor-commissioned surveys on AI resumes and hiring managers
- University and blog sources on German and French conventions
- Notes on the EU AI Act dates, US state privacy laws, Canada's privacy and anti-spam rules, and tax display
- One secondary report on the Lemon Squeezy wind-down
- General software and mobile-app benchmarks for activation, conversion and churn

---
*Research completed: 2026-12-25*
*Ready for roadmap: yes, after the owner's decisions listed above*
