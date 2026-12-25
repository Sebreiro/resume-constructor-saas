# Architecture Research

**Domain:** Multi-user resume and CV builder SaaS ("Resume Constructor"): one experience library, many resumes
**Researched:** 2026-12-25
**Confidence:** MEDIUM

This file answers one question: how do the product's components fit into the foundation that is already in the
repository? It does not redesign the foundation. The backend layer graph and the frontend module rules are taken
as fixed.

The twelve questions of the research brief map to sections like this:

| # | Question | Section |
|---|----------|---------|
| 1 | Domain model, aggregates, PostgreSQL shape, one stored model | Pattern 1 |
| 2 | Resolution pipeline, preview cache, release freeze | Pattern 2 |
| 3 | Versioning: releases, diff, history and undo | Pattern 3 |
| 4 | AI workflow: proposals, unconfirmed content, runs, metering | Pattern 4 |
| 5 | Plans, limits, paywall, payment behind one interface | Pattern 5 |
| 6 | Multi-user data isolation | Pattern 6 |
| 7 | Rendering and templates | Pattern 7 |
| 8 | Internationalization | Pattern 8 |
| 9 | Files | Pattern 9 |
| 10 | Privacy: export and deletion | Pattern 10 |
| 11 | Fit with the layer graph, frontend feature modules | Recommended Project Structure |
| 12 | Build order and the first end-to-end slice | Suggested Build Order |

How confidence is stated here. The GSD confidence seam rates a finding from a cross-checked web search as MEDIUM
and a finding from a single fetched page as LOW, also when that page is the vendor's own documentation. The
Sources section therefore says for each claim whether it was read on the vendor's own page. Design
recommendations (the model, the merge rules, the change log) are reasoning, not citations. They are marked as
recommendations and the open decisions are listed at the end.

## Standard Architecture

### System Overview

```
┌─────────────────────── Browser: React SPA (src/frontend/user-app) ───────────────────────────┐
│ features: auth · account · library · resumes · composer · templates · releases · history ·   │
│           ai · postings · applications · cover-letters · checks · billing                     │
│ api module: generated client (OpenAPI) + hand-written SSE and file-download helpers           │
└──────────────────────────────────────────┬────────────────────────────────────────────────────┘
                                           │ HTTPS, same origin, sign-in cookie
┌──────────────────────────────────────────▼────────────────────────────────────────────────────┐
│ API (HTTP layer)   endpoints · sign-in cookie · error codes · SSE · webhook endpoint          │
├────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Application (use cases, one folder per component)                                              │
│  Accounts · Library · Resumes · Preview · Releases · History · Compare · Ai · Postings ·      │
│  Applications · CoverLetters · Checks · Entitlements · Billing · Files · Privacy · Jobs        │
├──────────────────────────────────┬─────────────────────────────────────────────────────────────┤
│ Domain (pure C#, no I/O)         │ Ports                                                       │
│  Library model                   │  DAL.Abstractions: repositories, unit of work, change log, │
│  Resume statements, chain merge  │    job queue, webhook inbox, blob store                    │
│  Resolver → ResolvedResume       │  Integration.Abstractions: IPdfRenderer, IDocxRenderer,    │
│  Layout   → RenderView           │    IAiClient, IPaymentGateway, IEmailSender,               │
│  Diff · ReleaseGate · FactsCheck │    IPostingFetcher, ITextExtractor, ISpellChecker          │
│  Proposal · Plan · Subscription  │                                                             │
├──────────────────────────────────┴──────────────┬──────────────────────────────────────────────┤
│ DAL (EF Core + Npgsql)                          │ Integration.<Vendor>                         │
│  query filters · row-level security ·           │  PDF engine · OpenXml · AI provider ·        │
│  change capture · job queue · inbox · blobs     │  PaymentEmulation · payment provider ·       │
│                                                 │  Smtp · Http (posting fetch)                 │
└────────────────────────┬────────────────────────┴───────────────┬──────────────────────────────┘
                         ▼                                        ▼
                PostgreSQL (one database)          AI provider · payment provider · SMTP · job sites
```

Everything runs in one ASP.NET Core host (CompositionRoot), as the foundation requires. The background worker is
a hosted service inside the same host. The same image can later be started a second time as a worker only.
Redis is not in the picture: nothing in v1 needs it.

### Component Responsibilities

| Component | Owns | Asks | Typical implementation |
|-----------|------|------|------------------------|
| Accounts | Sign-up, sign-in, e-mail confirmation, password reset, account settings (interface language, default market) | Files and Privacy for export and deletion | ASP.NET Core Identity stores behind a port, cookie sign-in in the API |
| Library | Library items with stable IDs, their texts per language, tags | History | Aggregate loaded whole per user, rows per item |
| Resumes | A resume as statements about library items: tick, order, rewording, rules, parent link | Library (read), History | Aggregate: resume row and sparse entry rows |
| Resolution | Library + resume + parent chain → `ResolvedResume` and a report | nothing (pure) | Pure functions in Domain |
| Templates | Built-in template definitions, their settings schema, label files | nothing | Versioned files shipped in the image |
| Rendering | `ResolvedResume` + template + settings → `RenderView` → PDF and DOCX bytes | Templates | Layout in Domain, renderers in Integration |
| Preview | Live preview bytes for the composer | Resolution, Rendering | In-process cache keyed by a content hash |
| Releases | Frozen copies with version numbers and names, stored files | Resolution, Rendering, Files, Entitlements, ReleaseGate | Immutable rows with JSONB documents |
| History | Change sets for the library and for each resume, undo | nothing | Append-only tables written in the same transaction as the change |
| Compare | Content diff between two resolved documents | Resolution, Releases | Pure function in Domain |
| Ai | Runs, proposals, prompts, the facts check | Library, Resumes, Postings, Entitlements, Jobs | Background job per run, proposals as typed commands |
| Postings | Saved job postings (pasted or fetched), extracted keywords | Ai (extraction) | Row per posting with the full text |
| Applications | The log: which release went to which posting on which date | Releases, Postings | Plain rows |
| CoverLetters | A letter per application, styled like the resume's template | Rendering, Ai | Same pipeline with a letter view |
| Checks | Spelling, content lint, page limit, ATS text extraction | Resolution, Rendering | Pure checks on `ResolvedResume`, extraction check on built files |
| Entitlements | "May this user do X?", limits, usage ledger, credits | Billing events | One service that features call |
| Billing | Checkout, subscription state, the webhook inbox | Payment gateway port | Emulation first, real provider later |
| Files | Uploaded resumes, release files, export archives | nothing | Metadata rows, bytes behind a port |
| Jobs | Durable background work and its retries | nothing | PostgreSQL table, hosted-service worker |
| Privacy | Account export and deletion across all components | Every component's contributor | A registry of contributors, run as a job |

### Component boundaries

- The Domain knows nothing about storage, HTTP, files or time. The clock value a computation needs (for example
  the date for "years of experience") is an input.
- The resolver is the only code that decides what a resume contains. Preview, export, release, diff, checks, the
  match score and the release gate all read its output. No other component selects or words items.
- A feature asks Entitlements before it starts work. It does not look at plans or subscriptions itself.
- Billing never grants anything. It turns provider messages into billing events. Entitlements reacts to them.
- The AI never writes to the library or to a resume. It produces proposals. The user's acceptance runs the same
  commands that the UI runs.
- A renderer receives data only. It never receives a library item, a user ID or a database connection.
- Every component that stores user data registers one export contributor and one erase contributor with Privacy.

## Recommended Project Structure

### Backend

The layer graph stays as it is. Each project below is created by the first feature that needs it, with its own
`docs/README.md`. Inside each project the code is grouped by component in PascalCase folders, as the repository
rule says.

```
src/backend/resume-constructor-core/
├── ResumeConstructor.Core.Domain/                  # pure model and rules, base class library only
│   ├── Library/         # LibraryItem, ItemText, Tag, Provenance
│   ├── Resumes/         # Resume, ResumeEntry (pick, position, rewording, rule), chain merge, cycle check
│   ├── Resolution/      # Resolver stages, ResolvedResume, ResolutionReport, computed values, anonymizer
│   ├── Rendering/       # TemplateSettings, Labels, Market, Layout → RenderView
│   ├── Releases/        # ReleaseVersion, ReleaseGate
│   ├── History/         # ChangeSet, undo rules
│   ├── Compare/         # ResumeDiff
│   ├── Ai/              # Proposal, ProposalChange, FactsCheck
│   ├── Checks/          # content lint rules
│   └── Billing/         # Plan, Entitlement, Subscription state machine, BillingEvent
├── ResumeConstructor.Core.Application.Abstractions/ # use-case interfaces and application DTOs
├── ResumeConstructor.Core.Application/             # use cases; same component folders; prompts; job handlers
├── ResumeConstructor.Core.DAL.Abstractions/        # repositories, IUnitOfWorkFactory, IChangeLog, IJobQueue,
│                                                   # IBillingInbox, IBlobStore, IUserDataStore
├── ResumeConstructor.Core.DAL/                     # EF Core + Npgsql, migrations, filters, RLS, change capture
├── ResumeConstructor.Core.Integration.Abstractions/ # ports with their own DTOs (it references nothing)
├── ResumeConstructor.Core.Integration.<PdfEngine>/ # IPdfRenderer
├── ResumeConstructor.Core.Integration.OpenXml/     # IDocxRenderer, DOCX text extraction
├── ResumeConstructor.Core.Integration.<AiProvider>/ # IAiClient
├── ResumeConstructor.Core.Integration.PaymentEmulation/ # IPaymentGateway, first implementation
├── ResumeConstructor.Core.Integration.<PaymentProvider>/ # IPaymentGateway, last phases
├── ResumeConstructor.Core.Integration.Identity/    # IAccountStore on ASP.NET Core Identity
├── ResumeConstructor.Core.Integration.Smtp/        # IEmailSender
├── ResumeConstructor.Core.Integration.Http/        # IPostingFetcher with the SSRF guards
├── ResumeConstructor.Core.API/                     # endpoints per component, cookie sign-in, SSE, webhooks
└── ResumeConstructor.Core.API.Abstractions/        # HTTP DTOs, enums, routes
```

What goes where:

| Project | Holds | Does not hold |
|---------|-------|---------------|
| Domain | Entities, value objects, the resolver, layout, diff, gate, facts check, plan rules | Any I/O, any JSON or database type, the current time |
| Application.Abstractions | One interface per use-case group (`ILibraryService`, `IResumeService`, `IPreviewService`, …), application DTOs | Behaviour |
| Application | Use cases: open a unit of work for a user, load aggregates, call Domain, ask Entitlements, save, enqueue jobs. Prompt texts. Job handlers | Database, HTTP or file-system types |
| DAL.Abstractions | Repository interfaces per aggregate, `IUnitOfWorkFactory`, `IChangeLog`, `IJobQueue`, `IBillingInbox`, `IBlobStore` | Behaviour |
| DAL | DbContext, entity mapping, migrations with the RLS policies, query filters, change capture on save, the job and inbox tables | Business rules |
| Integration.Abstractions | Ports and their DTOs. `RenderViewDto` lives here because this project references nothing, not even Domain | Behaviour |
| Integration.<Vendor> | One vendor each. Only the registration class is public | Knowledge of other vendors or of the database |
| API | Endpoints, mapping between HTTP DTOs and application DTOs, the sign-in cookie, error codes | Business rules |

Three consequences of the layer graph that the roadmap should know:

1. **The render view is a versioned contract.** `Integration.Abstractions` may reference nothing, so a renderer
   cannot take a Domain type. The Application maps the Domain `RenderView` to a `RenderViewDto` by hand. That
   DTO carries a contract version number, and a release stores that number.
2. **The user ID enters the DAL in one way only.** The DAL may not reference the Application, so there is no
   ambient "current user" in it. The Application opens a unit of work for a user
   (`IUnitOfWorkFactory.BeginForUser(userId)`). The API and the background worker both go through that call.
3. **Sign-in needs a decision record.** ASP.NET Core Identity brings its own stores and manager types. They are
   infrastructure types, so the Application cannot use them directly. Recommendation: an `IAccountStore` port in
   `Integration.Abstractions`, implemented by `Integration.Identity` with its own small DbContext on an
   `identity` schema of the same database. The API issues the cookie itself after the Application confirms the
   password. The layer graph has no row that says this today, so the first accounts phase records it.

### Frontend

```
src/frontend/user-app/src/
├── app/                    # shell: providers, routes; the only place that composes several features
├── features/
│   ├── auth/               # sign-up, sign-in, e-mail confirmation, password reset
│   ├── account/            # settings, interface language, export and delete account
│   ├── library/            # editors per kind: profile, summaries, jobs/roles/bullets, skills, education, languages
│   ├── resumes/            # list, create, derive from a parent, link to a posting
│   ├── composer/           # tick, reorder, reword; advanced rules; the preview pane
│   ├── templates/          # template picker and the settings panel
│   ├── releases/           # release dialog, list, download, compare two
│   ├── history/            # timeline of changes and undo
│   ├── ai/                 # run progress, proposal review (accept, reject, confirm)
│   ├── postings/           # saved job postings, keyword gaps, match score
│   ├── applications/       # the log of what was sent where
│   ├── cover-letters/      # letter editor with preview
│   ├── checks/             # quality panel
│   └── billing/            # plans, paywall screens, checkout return, the emulated payment page
├── shared/
│   ├── i18n/               # translation loading, locale files, formatters
│   ├── ui/                 # buttons, dialogs, lists with drag and drop
│   ├── pdf-preview/        # the viewer component
│   ├── text-diff/          # word-level diff display
│   └── paywall/            # the gate component that shows why an action is locked
└── api/                    # generated client + hand-written SSE reader and file download
```

### Structure Rationale

- **One component, one folder name in every layer.** `Library/` exists in Domain, Application, DAL and API. A
  feature is found by its name, and a phase touches one folder per project.
- **A frontend feature imports no other feature.** That is an existing rule. The composer screen shows panels of
  four features (composer, templates, ai, checks). The route component in `src/app/` assembles them, and generic
  parts go to `shared/`. Plan this from the first composer phase, or the rule will push code into one large
  feature.
- **SSE and file downloads sit beside the generated client.** OpenAPI does not describe an event stream or a
  binary download well. A small hand-written reader in the api module keeps the rule "a feature reads data only
  through the api module".
- **The contract comes from the backend.** Today the frontend owns a fake contract and nothing compares the two
  sides. ASP.NET Core 10 generates OpenAPI 3.1 documents itself. The first real feature should make the backend
  write the document at build time, copy it to the frontend `contract/` folder, and fail CI when the committed
  file differs.

## Architectural Patterns

### Pattern 1: One stored model: a resume is a sparse set of statements about library items

**What.** The library holds every item once, with a stable ID. A resume never copies an item. It stores only
what it says about an item: "show it", "hide it", "put it here", "word it like this". Everything else is read
from the library, or from the parent resume, at resolution time.

**Aggregates.**

| Aggregate | Root and parts | Loaded how | Concurrency |
|-----------|----------------|------------|-------------|
| Library (one per user) | Items in a tree: profile → contacts; summary; job → roles → bullets; fragment → bullets; skill group → skills; education; language. Texts per language. Tags | Whole, in one query by user. A library is a few hundred rows | `revision` counter on the library row |
| Resume (many per user) | Resume row and its entries. It points at a parent resume, a template and optionally a job posting | Whole, plus its ancestors read-only | `revision` counter on the resume row |
| Release | Immutable. Belongs to one resume | By ID | None: never updated |
| JobPosting, Application, CoverLetter | Simple roots | By ID | Row version |
| AiRun, AiProposal | One run produces at most one proposal | By ID | Status transitions |
| Subscription, credit and usage ledgers | One subscription row per user; ledgers are append-only | By user | Row lock while an event is applied |
| ChangeSet | Append-only, per library or per resume | By aggregate, newest first | None: append-only |

Per-user data is small. That is the main simplification: the Application loads a whole aggregate into memory,
the Domain checks every rule in C#, and the DAL saves the changed rows. No rule lives in SQL.

**PostgreSQL shape.** The rule of thumb: a thing is a row when another row points at it or when it is filtered
or joined; a thing is a JSONB document when it is frozen or when it is a typed payload that is always read
whole.

| Table | Shape | Why |
|-------|-------|-----|
| `library_item` | Row per item: `id`, `user_id`, `kind`, `parent_id`, `position`, `facts jsonb`, provenance, `deleted_at` | Identity and tree are relational, so a resume entry has a real foreign key. Kind-specific facts (dates, contact kind, language level) are a small JSON payload, so twelve kinds do not need twelve tables |
| `library_text` | Row per item, language, field and variant: `text`, provenance | Every printed string is per language. An alternative wording is a variant row keyed by a tag |
| `library_tag`, `library_item_tag` | Rows | The tag vocabulary and its use |
| `resume` | Row: parent, kind (position or application), posting, content language, market, template key and version, `template_settings jsonb`, single values such as `anonymized`, `page_limit`, preferred wording tags | Single values are nullable: null means "follow the parent" |
| `resume_entry` | Row per resume and item, only where the resume says something: `pick`, `position`, `mode`, `rule jsonb`, rewording text, the wording it was written against, provenance | Sparse. The foreign key to `library_item` makes "used in 3 resumes" one query |
| `release` | Row with JSONB documents: resolved content, render inputs, merged statements with the chain, the report | Frozen documents, read whole, never updated |
| `change_set`, `change` | Append-only rows with JSONB before and after images | See Pattern 3 |
| `ai_run`, `ai_proposal` | Rows; the proposal's changes are a JSONB list of typed commands | See Pattern 4 |
| `job_posting` | Row with the full text and a JSONB of extracted keywords | The text is kept because postings disappear |

Soft delete: a library item is marked deleted, not removed, so undo works and a foreign key never dangles. The
resolver skips a deleted item and reports it. Account deletion removes rows for real.

JSONB columns are mapped as plain text with hand-written serialization in the DAL. EF Core 10 can map complex
types to JSON columns, but this was verified only on Microsoft's page, which shows SQL Server. The hand-written
route does not depend on what the PostgreSQL provider supports and fits the repository rule that mapping is
written by hand.

**How the simple UI and the advanced model are one model.**

| UI action | Stored as | Mode |
|-----------|-----------|------|
| Add a job or a skill group to the resume | Entry for that item with `pick = In`, `mode = Manual` | Simple |
| Tick or untick a bullet, a role, a skill | Entry with `pick = In` or `pick = Out` | Simple |
| Drag to reorder | `position` on the entries of that list | Simple |
| Reword for this resume | Rewording text and the wording it was written against | Simple |
| Switch a section to rules | `mode = Rules` and `rule = { tags, excludeTags, max }` on the section's entry | Advanced |
| Pin some items first | `position` on those few items; the rest follow in library order | Advanced, same field |
| Prefer an alternative wording | Preferred tags on the resume | Advanced |
| Tag an item, add an alternative wording | Library tables | Advanced |

One resolver reads all of it. The decision for each item, first matching rule wins:

1. The nearest resume in the chain that states a `pick` for the item decides: `Out` hides it, `In` shows it.
2. The section is in `Manual` mode (the default): the item is hidden.
3. The section is in `Rules` mode: an item with an excluded tag is hidden; an untagged item is shown; an item
   with a selected tag is shown; any other tagged item is hidden.
4. The list is ordered, and `max` keeps the first N.

`Manual` mode is the CLI tool's `only` list, kept per item. `Rules` mode is the CLI tool's filter precedence.
A user who never opens the advanced settings writes only picks, positions and rewordings.

**What "follows the parent" means.** The chain is merged oldest ancestor first, child last.

| Thing | Rule |
|-------|------|
| Ticks | Per item. The nearest resume that states a pick wins. No statement means "as the parent" |
| Order | Per list. The nearest resume that orders a list owns the whole list. Items it does not place (new from the parent or from the library) follow after its items, in the parent's order |
| Rewording | Per item. The nearest rewording wins. It records the wording it was written against: the parent's rewording if there is one, else the library text |
| Single values (template, settings, anonymized, page limit, header contacts, chosen summary) | The nearest value that is set wins |
| Rules of a section | The nearest resume that sets them owns them whole |

- **Stale rewording.** When the wording under a rewording changes (the library text, or a parent's rewording),
  the stored "written against" text no longer matches. The resolver flags the unit as stale and still uses the
  rewording. This one mechanism covers both "the library changed" and "the parent changed".
- **Cycles.** Setting a parent walks up from the new parent and refuses if it reaches the resume itself. The
  depth is capped (8 is plenty). The resolver also keeps a visited set and fails with a clear error instead of
  looping, because two browser tabs can race.
- **Same user, same language.** A parent belongs to the same user. In v1 it has the same content language. A
  rewording stores its language, so a Spanish resume that follows an English parent's ticks and order is a
  later, small extension.
- **Deleting a parent.** Refused while children exist. "Detach" writes the merged statements into the child and
  clears the parent link.
- **Released.** A release is a frozen copy, so nothing reaches it. Whether the working resume keeps following
  its parent after its first release is an open decision (see Open Decisions).

Two deliberate differences from the CLI tool, both because a UI needs "what you see is what applies":
a child may hide anything it inherits (the CLI has no removal), and a section's rules are replaced whole by the
nearest resume (the CLI unions tag lists along the chain).

**More than one language.** Facts are language-neutral and live on the item: dates, structure, tags, contact
kinds. Every printed string is a `library_text` row per language. A library has a primary language. A resume has
one content language. When a text is missing in that language, the resolver falls back to the primary language
and reports "missing translation". The language column exists from the first migration, even if the second
language UI comes much later.

**Anonymized variant.** `anonymized` and its label are single values of the resume, and also an option of the
resolver. So the UI can offer a stored switch and a one-off "download an anonymized copy" with the same code.

**Trade-offs.** Rows per item cost more mapping code than one JSON document per resume, and the generic
`library_item` table moves "a bullet's parent is a role or a fragment" from the database to the Domain. In
return the product gets real foreign keys, simple isolation policies, "where is this used" queries and one
history mechanism for every kind of item.

### Pattern 2: The resolution pipeline: pure stages, one frozen output

**What.** One pipeline turns stored data into files. Each stage is a pure function, so each stage is tested with
plain inputs and outputs.

```
Load       library of the user + resume + ancestors                       Application, through the DAL
Merge      chain → effective statements, each with the resume it came from          Domain
Select     decision per item: in or out, with the reason                            Domain
Order      ordered lists                                                             Domain
Word       text per unit: alternative → rewording; stale flag; unconfirmed flag     Domain
Compute    computed values such as years of experience, as of a given date          Domain
Anonymize  name, contacts and document properties replaced, when switched on        Domain
           ═► ResolvedResume + ResolutionReport   (content only, no formatting)
Layout     ResolvedResume + template settings + labels + market → RenderView        Domain
           (dates formatted, section titles set, sections ordered, units in reading order)
Render     RenderView → PDF bytes; RenderView → DOCX bytes                          Integration
```

`ResolvedResume` is the most important type in the product. It is template-independent. The preview pane, the
diff, the checks, the match score, the release gate and the release itself all read it. Each unit carries where
it came from:

```json
{ "kind": "bullet", "itemId": "0193…", "text": [{ "t": "Cut build time by " }, { "t": "40%" }],
  "wording": "reworded", "stale": false, "unconfirmed": true, "reason": "ticked", "setBy": "parent" }
```

Text is spans, never markup. A renderer prints a span as data, so text a user typed can never become template
code.

**Where it runs.** On the backend, in the request. The stages before Render take milliseconds because one
user's data is small, so the resolved document is computed fresh each time and is not cached. Only rendering is
expensive.

**Live preview.**

1. A write command returns the new revision of the resume.
2. The composer query returns the `ResolvedResume` (for the content pane, with reasons and flags) and a
   `previewHash`.
3. `previewHash` is a SHA-256 over the canonical `RenderView` JSON, the template key and version, the renderer
   version and the format.
4. The frontend asks for `GET /resumes/{id}/preview?h={hash}`, debounced, and cancels a request that is no
   longer the newest.
5. The backend checks ownership, then looks the hash up in an in-process cache. A miss renders once, also when
   several requests arrive together.

The cache is `HybridCache` with only its in-process level, or `IMemoryCache` with a size limit. Microsoft's page
says `HybridCache` works without a distributed cache and still makes concurrent callers wait for one factory
call; its default entry limit is 1 MB, so raise it for PDFs. Redis becomes useful only with more than one web
instance, and even then a preview miss just renders again.

The preview is produced by the same renderer as the export. A preview built another way (for example HTML in
the browser) will differ from the file in page breaks, and page count is a product feature.

A preview that holds unconfirmed AI content is rendered with visible marks on that content. It is never a clean
file, so the preview cannot be used to get around the export gate.

**What a release freezes.**

| Part | Content | Used for |
|------|---------|----------|
| Resolved content | The `ResolvedResume` JSON, with its schema version | Diff, changelog, reading the release |
| Render inputs | Template key and version, the settings values, the label texts as resolved for the language, the market (paper, date format), the render-view contract version | Building the files again |
| Statements | The merged statements, a copy of each ancestor's statements, the report of what was included and why | Explaining the release later |
| Identity | Version `major.minor.patch`, optional name, time, the variant (standard or anonymized) | Listing, file names |
| Files | The PDF and DOCX bytes with size, page count and SHA-256 | Download |
| Toolchain | App version and renderer version | Explaining a different rebuild |

"Download again exactly as it was" is served from the stored bytes. Rebuilding from the frozen inputs is the
second line: it recovers lost files, it can produce a format that did not exist when the release was made, and
it is a test that the freeze is complete. A built-in template is immutable per version. A change to a template
is a new version, and old versions stay in the image. Byte-identical rebuilds are not promised across renderer
versions; a different hash is reported as a warning, as the CLI tool does.

Release is one transaction: resolve, run the gate (no unconfirmed unit, no blocking check), allocate the next
version, render, store the rows and the files.

### Pattern 3: Versioning: an append-only change log per aggregate, plus frozen releases

Four needs were stated: an exact copy of every resume sent, compare, edit history with undo, version numbers
and names. Releases (Pattern 2) cover the first and the last. This pattern covers history, undo and compare.

**The four candidates.**

| Approach | What it is | Good at | Cost for this product | Verdict |
|----------|------------|---------|------------------------|---------|
| Event sourcing | The events are the source of truth; current state is a projection | Full audit, time travel | Every read needs a projection. Event shapes must be upgraded forever. Undo is still a compensating event. The model must be built around a framework | No. Too much machinery for a small team; the product needs undo, not an event store |
| Append-only change log per aggregate | Normal tables hold the current state. Each command also writes a change set with the before and after image of every item it touched | Undo, a readable timeline, grouping by user action | Storage grows; needs a retention rule | **Yes** |
| Snapshot versions | Every save stores a full copy of the aggregate | Simple restore | A library snapshot per keystroke is far too much data; no "what changed" without a diff | Use only where a snapshot is the feature: releases |
| Temporal tables | The database keeps row history | Audit without app code | PostgreSQL has none built in. Its current documentation (version 19) says system time is not supported and can be emulated with triggers or extensions. Row history also has no notion of "one user action" | No |

**Recommended shape.**

```
change_set(id, user_id, aggregate_kind, aggregate_id, seq, created_at,
           actor: user | ai | import | undo, source_id, summary_code, undoes_change_set_id)
change(change_set_id, entity_kind, entity_id, before jsonb, after jsonb)
```

- **One command, one change set.** The Application runs a command, the DAL saves the changed rows, and in the
  same transaction it writes one change set. `before` is null for a new item and `after` is null for a deleted
  one.
- **Captured in one place.** The DAL builds the change rows from the tracked changes of history-tracked
  entities when it saves. A feature cannot forget to record history. An integration test asserts that every
  write endpoint produces a change set.
- **Undo is a new change set.** It writes the `before` images back. History is never rewritten. Undo is allowed
  when each item's current state equals the change set's `after` image. Otherwise the user is shown what
  changed in between. Start with "undo the latest change" per aggregate; selective undo of an older change can
  come later on the same data.
- **Typing is grouped by the client.** The frontend sends a text edit when the user pauses or leaves the field,
  so one edit is one change set.
- **AI changes are ordinary change sets** with `actor = ai` and the proposal's ID. "Undo the AI change" needs no
  special code.
- **Retention.** History is kept for a set time or count (for example 90 days). The limit is a natural plan
  difference. History is personal data and is erased with the account.

**Compare.** The diff runs on two `ResolvedResume` documents, by stable item ID: items added, dropped, reworded
and moved, plus header and summary changes. It does not care where the documents come from, so one function
serves release against release, draft against release and resume against resume. A release's changelog is the
diff against the previous release of the same resume. Word-level text diff inside a reworded item is display
work for the frontend.

**Version numbers.** Per resume. The first release is `1.0.0`; each next release raises the patch part unless
the user asks for a minor or major step. The name is optional. A unique constraint on resume and version, and
allocation inside the release transaction, make two concurrent releases safe.

### Pattern 4: AI output is a proposal made of the same commands the UI uses

**What.** An AI run never changes data. It produces an `AiProposal`: a list of typed changes, each one a
command the Domain already has (tick an item, set an order, reword an item, add a library item, set a text),
with a reason. The user accepts or rejects each change. Accepting runs the commands through the normal use
cases in one change set.

**Why this shape.** The Domain validates AI output exactly as it validates the UI: an item ID that does not
exist in this user's library is rejected, so an invented ID cannot do harm. History and undo work without extra
code. A proposal can be reviewed later, on another device.

**Where "unconfirmed" lives.** On the thing that carries the text, not on the proposal. A proposal is gone
after it is accepted; the claim stays.

| Holder | Field | Set when |
|--------|-------|----------|
| A library item (a new skill, a new bullet) | Provenance: `origin = AiSuggested`, `confirmed_at = null` | An accepted change created the item |
| A library text or alternative wording | The same provenance on the text row | An accepted change wrote text with new facts |
| A rewording in a resume | The same provenance on the entry | An accepted tailoring wrote text with new facts |

The resolver copies the flag onto each unit of the `ResolvedResume`. The gate is one Domain function:
`ReleaseGate.Check(resolved)` fails when any unit is unconfirmed. Release and every export call it. The check
runs on what will be printed, so an unconfirmed item that a resume does not include does not block that resume.
Confirming is a normal command and appears in history.

**Who decides that content is new.** Two signals, the stricter one wins.

1. The Domain's facts check compares the proposed text with the wording it replaces and lists every number,
   date and name that is new. The CLI tool has this check already. It is deterministic and tested.
2. The model labels its own changes in its structured output. This is a hint only.

A new library item made by the AI is always unconfirmed. A rewording with no new fact is confirmed by accepting
it.

**Job postings.** A posting is saved with its full text at the time it is saved, the source (pasted or link),
the URL and a hash. Fetching a link is server-side, so it needs the SSRF guards that OWASP describes: resolve
the name once, refuse private, loopback and link-local addresses, connect to the checked address, do not follow
redirects without the same checks, and cap size and time. Many job sites block automated fetching, so pasting
is the path that always works. Posting text and uploaded resume text are untrusted input to the model. Because
the model can only emit commands that the Domain validates, an instruction hidden in a posting cannot reach
data it should not.

**How AI calls run.**

- Every AI call is an `AiRun` row: kind, status, inputs, model, tokens, cost, error, and the proposal it made.
- A run is executed by the background worker (see the Jobs component). The request that starts a run returns
  the run ID at once.
- The browser follows a run over server-sent events at `GET /ai/runs/{id}/events`. ASP.NET Core 10 has
  `TypedResults.ServerSentEvents` for this. A plain `GET /ai/runs/{id}` is the fallback and what a reload uses.
  Because the run is a durable row, closing the tab loses nothing.
- Token-by-token streaming is used only where the user watches text being written (a cover letter, the
  interview). A tailoring run streams progress steps, not tokens.
- The worker and the web endpoint share one process in v1, so events pass through an in-process channel. With
  more than one instance, PostgreSQL `LISTEN/NOTIFY` carries them. No Redis.
- The model's output is requested as structured output against a schema. A refusal or an output that fails the
  schema ends the run as failed, with a code the UI can explain, and it does not charge the user.
- An uploaded PDF or DOCX is turned into text by `ITextExtractor` first. Some providers also accept a PDF
  directly; that stays an implementation detail of the vendor project.

`IAiClient` is a port in `Integration.Abstractions` with its own DTOs. The vendor project may build on
Microsoft.Extensions.AI's `IChatClient` or on the vendor's SDK. Which provider and which models is a stack
decision; the provider's data-retention terms matter for the privacy rules.

**Metering.** Every provider response reports its token counts (input, output and cached input). The port
returns them with each call.

```
before a run:  Entitlements.Reserve(user, meter = ai, estimate)      → refused, or a reservation
after a call:  usage_event(user, run, step, model, tokens in/out/cached, cost) appended, unique per run step
after the run: Entitlements.Settle(reservation, actual)
```

The reservation stops a user from starting ten runs at once on the last credit. Cost is computed when the event
is written, from a versioned price table in configuration, and stored. So a later price change does not rewrite
the past, and the operator's "cost per user" view is a sum over one table.

### Pattern 5: Entitlements is a component features ask; payment is a port with two implementations

**Entitlements.** One service answers every "may this user do X?".

```csharp
// Sketch of the application-level interface
Task<EntitlementDecisionDto> CheckAsync(Guid userId, string featureKey, CancellationToken ct);
Task<ReservationDto> ReserveAsync(Guid userId, string meterKey, long amount, CancellationToken ct);
Task SettleAsync(Guid reservationId, long actualAmount, CancellationToken ct);
```

- A decision is allowed or refused with a reason code, the limit, the amount used and the reset time. The API
  returns the code; the frontend's paywall component translates it.
- Plans are data: a versioned configuration file that maps a plan to feature keys and limits. Changing what is
  paid is a configuration change, which matters because the pricing model is not decided yet.
- A use case asks at its start, in the Application layer. The Domain and the API do not know about plans.
- The frontend reads `GET /me/entitlements` to draw locks and counters. The server stays the authority.
- State: one `subscription` row per user, an append-only `credit_ledger`, the append-only `usage_event` table.

**Payment behind one interface.**

```csharp
// Sketch of the port in Integration.Abstractions
Task<CheckoutSessionDto> CreateCheckoutAsync(CheckoutRequestDto request, CancellationToken ct);
Task<PortalSessionDto> CreatePortalSessionAsync(string providerCustomerId, CancellationToken ct);
Task CancelSubscriptionAsync(string providerSubscriptionId, CancellationToken ct);
IReadOnlyList<BillingEventDto> ParseWebhook(WebhookMessageDto message);   // verifies the signature first
```

| Implementation | Checkout | Events |
|----------------|----------|--------|
| `Integration.PaymentEmulation` (first) | The checkout URL is a page of the app itself. The user clicks "Pay", and is sent to the return URL | The emulation posts a signed message to the app's own webhook endpoint. A small panel also sends "renew", "payment failed" and "cancel", so the whole life of a subscription is testable without waiting a month |
| `Integration.<PaymentProvider>` (last phases) | The provider's hosted checkout | The provider's webhooks |

The emulation uses the same webhook endpoint, inbox and worker as a real provider. So the tests of plans,
limits and the paywall also test the path that real money will take.

**Events.** The gateway turns provider messages into provider-neutral billing events.

| Event | Effect in Entitlements |
|-------|------------------------|
| `SubscriptionStarted` | Subscription row set to active with plan and period; allowances granted |
| `SubscriptionRenewed` | Period moved forward; allowances reset |
| `SubscriptionCancelled` | Marked to end at the period end, or ended now |
| `PaymentFailed` | Subscription marked past due; a grace rule applies |
| `CreditsPurchased` | One grant row in the credit ledger |
| `Refunded` | Grant reversed or plan ended, by rule |

**Checkout flow.**

```
POST /billing/checkout {plan} → CreateCheckout → redirect URL → provider page (or the emulated page)
   → provider calls the webhook → inbox → worker → Entitlements updated
   → browser returns to /billing/return → frontend polls /me/entitlements until the plan is active
```

Nothing is granted on the return redirect. The redirect can be forged, and it can arrive before the webhook.

**Idempotent webhooks.** Stripe and Paddle both document that the same event can be delivered more than once
and that the order of delivery is not guaranteed. Both advise storing the event ID and answering quickly.

1. Verify the signature on the raw request body.
2. Insert a row into `billing_event_inbox` with a unique key on provider and provider event ID. A conflict means
   "seen before": answer 200 and stop.
3. Commit and answer 200. No business work happens inside the request.
4. The worker applies the event in one transaction: lock the user's subscription row, skip the event if it is
   older than the newest event already applied to that subscription (by the provider's own time, or by fetching
   the subscription's current state from the provider), apply it, mark the inbox row processed.
5. A credit grant has its own unique key on provider and payment ID. So even a logic mistake cannot grant twice.
6. A failing event is retried with a delay. After several failures it is flagged for the operator.

### Pattern 6: Isolation in three layers, with the user ID in every table

Resume data is personal data. One user reading another user's resume is the worst failure this product can
have. The rule "every row belongs to one user" is therefore enforced three times.

**Layer 0: the shape.** Every table that holds user data has `user_id uuid not null`, also child tables such as
`resume_entry` and `change`. That costs a column and makes every policy a plain equality check with no join.

**Layer 1: EF Core query filters.** Every entity that implements a marker interface gets a global query filter
on `user_id`. EF Core 10 has named query filters, so the user filter and the soft-delete filter are separate
and one can be switched off without the other. The value comes from the unit of work that the Application
opened for a user. On save, the DAL refuses an entity whose `user_id` is not that user.

**Layer 2: PostgreSQL row-level security.** The database refuses what the application forgot.

```sql
ALTER TABLE library_item ENABLE ROW LEVEL SECURITY;
ALTER TABLE library_item FORCE ROW LEVEL SECURITY;
CREATE POLICY owner_only ON library_item
  USING      (user_id = nullif(current_setting('app.user_id', true), '')::uuid)
  WITH CHECK (user_id = nullif(current_setting('app.user_id', true), '')::uuid);
```

- Two database roles. Migrations run as the owner. The app connects as a second role that owns nothing and has
  no `BYPASSRLS`. PostgreSQL's documentation says owners, superusers and `BYPASSRLS` roles skip row security;
  `FORCE` covers the owner as well.
- The unit of work starts a transaction and runs `select set_config('app.user_id', @id, true)`. With `true` the
  value lasts for that transaction only, so a pooled connection cannot carry one user's ID to the next request.
  A session-level `SET` must never be used for this.
- With no value set, the policy compares with null and returns no rows. With row security on and no policy at
  all, PostgreSQL denies everything. Both failure modes are closed, not open.
- A few tasks cross users: applying a webhook before the user is known, the operator's usage report, purging an
  account. They use `BeginForSystem(reason)` and a third role. An architecture test keeps the list of callers
  short.
- PostgreSQL warns that unique and foreign-key checks skip row security. So no unique constraint may span users
  on a value a user types: a tag name is unique per user, not globally. IDs are random UUIDs.
- The sign-in tables are outside this scheme, because sign-in looks a user up by e-mail before there is a
  current user. Only the Accounts component reads them.

**Layer 3: tests.**

| Test | Proves |
|------|--------|
| Two-user integration test over every route that takes an ID: user B asks for user A's resource | The answer is 404, never the data and never 403 (which would confirm the ID exists) |
| Architecture test: every entity is user-owned or on a short allow-list | No table is added without the filter |
| Database test: every table with `user_id` has row security enabled and forced | No migration forgets the policy |
| Database test: the app role with no user set reads zero rows | The policy fails closed |
| The same two-user test with the query filters switched off in a test build | Row-level security works alone |

Introduce all three layers with the first table. Adding row-level security to forty tables later is a
migration project of its own.

**Trade-offs.** Row-level security adds a transaction per request, policies in migrations as raw SQL and three
roles. The pattern of setting the user ID from an EF Core unit of work is community practice, not something
Microsoft's EF Core pages describe, so the first phase should prove it with a short spike.

### Pattern 7: Templates are data plus settings; both file formats read one render view

**A built-in template** is a versioned, immutable bundle shipped in the image:

| Part | Content |
|------|---------|
| Identity | Key, version, render-view contract version, the PDF engine version it was written for |
| PDF layout | The engine's template files and the bundled fonts with their licences |
| DOCX style map | Which Word style each unit kind gets: Heading 1 for the name, Heading 2 for section titles, List Bullet for bullets, Normal for the rest |
| Settings schema | What a user may change: font from a fixed list, sizes on a scale, colours, spacing, section order, one or two columns, skills display, date format, paper |
| Defaults | Per market: A4 or US Letter, date format |

**Settings** are values checked against that schema. They are stored on the resume as JSONB and can be inherited
from the parent. The designer is a form generated from the schema. There is no free canvas, and that is what
keeps every output readable by applicant tracking systems.

**One render view, two renderers.**

```csharp
// Sketch of the ports in Integration.Abstractions
Task<RenderedFileDto> RenderPdfAsync(RenderViewDto view, TemplateRefDto template, CancellationToken ct);
Task<RenderedFileDto> RenderDocxAsync(RenderViewDto view, TemplateRefDto template, CancellationToken ct);
```

- The layout stage does all the deciding: dates are already formatted, section titles are already chosen,
  sections are already ordered. The render view also lists every printed line in reading order (`units`).
- The PDF renderer applies the visual layout, including two columns. It writes the main column first, so text
  extraction reads in the right order.
- The DOCX renderer ignores columns. It writes one flow in section order, with real Word styles, no table and
  no text box. It honours fonts, sizes, colours, titles, section order and date format.
- `units` is the ground truth for the ATS check: text extracted from the built PDF and DOCX is compared with
  it.
- A cover letter is a second, small view type rendered with the same template's fonts and colours.

**Anonymized variant.** Applied in the resolver, before layout. The name becomes the label, each listed contact
becomes a fixed placeholder of its kind, and the document author, title and file name use the label. No
template ever sees the real values. Bullet text is not scanned for the name; the UI should say so and offer
rewording.

**What the architecture needs from the PDF engine** (the engine itself is a stack decision): it runs in a Linux
container; it takes data, not markup; fonts are bundled and system fonts are ignored; it is fast enough for a
preview on each pause in typing; it reports the page count; its version is pinned and recorded. The CLI tool
uses Typst, a single binary with no Python. Typst is still before 1.0 and its minor versions change the template
language (0.15 has breaking changes), which is why a template states the engine version it was written for. If
the engine downloads packages at run time, they are vendored and the container has no outbound access for it.

### Pattern 8: Each kind of text has one place

| Text | Lives in | Language chosen by |
|------|----------|--------------------|
| Interface texts | Frontend translation files, `src/shared/i18n/locales/<lang>/` | The user's interface language |
| Messages from the backend | Nowhere as prose. The API returns a code and parameters: error codes, resolver warnings, check results, paywall reasons. The frontend translates | The interface language |
| E-mails | Backend templates per language. The only prose the backend writes | The interface language |
| Template labels: section titles, "Present", month names, date patterns | Backend label files per language, shipped with the templates | The resume's content language |
| Resume content | `library_text` rows per language | The resume's content language |

- **Interface language and content language are different things.** A user with a Spanish interface builds an
  English resume. The label files are keyed by the content language. A user may override a section title in the
  template settings.
- **Market is a third thing.** Paper size, date format and spelling variant belong to the market of the resume
  (`en-US` or `en-GB`), not to the language alone.
- **Month names come from the label files, not from the operating system.** The default Alpine and chiseled
  .NET images ship without ICU and run in invariant globalization mode. Culture data also changes between ICU
  versions. Reading month names from files keeps the output the same in every image, and a release freezes the
  labels it used.
- **Adding a language is adding files.** A lint rule bans literal interface text in components, and a test
  checks that every key exists in every language. Start both with the first screen; retrofitting translation
  keys is slow work.

### Pattern 9: File metadata in rows, bytes behind a port

| File | Lifetime | Stored |
|------|----------|--------|
| Uploaded resume (PDF, DOCX) | Until imported, then deleted unless the user keeps it | Yes |
| Release files | As long as the release | Yes, immutable, with SHA-256 |
| Account export archive | A few days, then expired by a job | Yes |
| Preview bytes | Minutes | No: in-process cache only |
| Draft export | The request | No: built on demand and streamed, after the gate |

- A `stored_file` row holds the owner, kind, content type, size, hash and expiry. It is under the same isolation
  rules as every other table.
- Bytes go through `IBlobStore`. **Recommendation for v1: keep the bytes in PostgreSQL**, in their own table
  that no list query touches, read and written as streams. The files are small (a resume is a few hundred
  kilobytes, an upload is capped at 10 MB). One database then holds everything: one backup, one transaction
  for a release and its files, one cascade for account deletion, row-level security on the bytes, and no extra
  container. This follows the project rule "no component without a need".
- Move the bytes to S3-compatible storage when the database size says so. Every cloud and every self-hosted
  setup has S3-compatible storage, so the "any host" rule holds. Do not plan on MinIO for the self-hosted case:
  its community edition has been in maintenance mode and source-only since late 2025. The move changes one
  implementation and no caller.
- Downloads are streamed through the API after the ownership check. There are no public links.
- An upload is checked for size and real type (PDF or DOCX by content, not by file name) before anything reads
  it.

### Pattern 10: Privacy is a registry of contributors

Every component that stores user data implements two small interfaces:

```csharp
// Sketch
Task ExportAsync(Guid userId, IExportWriter writer, CancellationToken ct);   // adds its JSON and files
Task EraseAsync(Guid userId, CancellationToken ct);                          // removes or anonymizes
```

**Export.** A background job calls every contributor and writes one archive: the library, resumes, releases
with their files, postings, applications, cover letters, AI proposals and runs, history, usage and billing
records, as JSON plus the files. The archive is stored with an expiry, and the user downloads it after signing
in.

**Deletion.**

1. The user confirms with their password. The account is locked and every session is ended.
2. A job cancels the subscription at the payment provider.
3. The job calls every eraser. Content rows are deleted for real, including soft-deleted items, history and
   files. Foreign keys from the user with `on delete cascade` are the safety net.
4. What the law requires to be kept is kept in the smallest form: payment and tax records without resume
   content. The UK regulator's guidance says the right to erasure does not apply to data kept under a legal
   obligation. Usage rows keep their amounts and lose the user link, so cost reports stay correct.
5. The sign-in row is deleted last.
6. Backups cannot be edited. The same guidance asks for the data to be put beyond use and overwritten on the
   normal schedule. So a backup retention period is written down, and a restore replays the list of deleted
   accounts.

Supporting rules: no resume content in request logs (the foundation already logs only method, path, duration
and status); the AI provider is configured not to keep prompts where its terms allow; an architecture test
fails when a table with `user_id` has no contributor.

## Data Flow

### Request Flow

```
User action in a feature
   → api module (generated client)
   → API endpoint: user ID from the cookie, HTTP DTO → application DTO
   → Application use case:
        Entitlements.Check                         (only where the action is limited)
        unit of work for the user: transaction, set_config('app.user_id'), filters
        load aggregate(s)  →  Domain command  →  save changed rows + one change set
        enqueue a job in the same transaction      (only for background work)
   → response: new revision, codes for anything the user must be told
   → TanStack Query invalidates the queries of that aggregate
```

### State Management

The server holds all state. The frontend holds a query cache (TanStack Query) keyed by aggregate and revision,
and local state for what is being typed. An edit is applied in the cache at once and confirmed by the response.
A revision conflict (two tabs) reloads the aggregate and tells the user.

### Key Data Flows

1. **Edit to preview.** Edit → command → new revision → composer query returns `ResolvedResume` and
   `previewHash` → the preview request by hash → cache hit or one render → the viewer shows the PDF.
2. **Library edit to every resume.** One library text changes → nothing is copied → each resume that includes
   the item shows the new text at its next resolution → a resume that reworded the item shows a stale flag.
3. **Parent edit to children.** A parent's tick changes → children with no statement about that item follow at
   their next resolution → released copies do not change.
4. **Release.** Resolve → gate → next version → render both formats → store the frozen documents and the files
   in one transaction → a changelog against the previous release.
5. **Tailor to a posting.** Save the posting → reserve AI allowance → enqueue the run → the worker calls the
   model with the library and the posting → structured output → Domain validation and facts check → proposal
   stored → usage settled → the browser gets the event → the user accepts changes → commands run in one change
   set → new facts stay unconfirmed until confirmed → the gate lets the resume out.
6. **Payment.** Checkout → provider or emulation → webhook → inbox → worker → billing event → Entitlements →
   the frontend sees the plan change.
7. **Account deletion.** Request → lock → job → cancel at the provider → every eraser → sign-in row deleted.

## Suggested Build Order

Dependencies first. An arrow means "must exist before".

```
Platform spine ─► Accounts + isolation ─► Library ─► Resumes + resolver ─► PDF render + preview
                                                                                  │
                        ┌──────────────────────────┬───────────────────────────────┤
                        ▼                          ▼                               ▼
              DOCX + template settings      Releases + compare            History UI + undo
                        │                          │
                        ▼                          ▼
              Languages of content          Derived resumes ─► Advanced model (tags, rules, alternatives)
                                                   │
       Entitlements + payment emulation ◄──────────┘
                        │
                        ▼
       Jobs + postings + AI runs and proposals ─► each AI feature ─► match score, checks, cover letters
                        │
                        ▼
       Privacy export and deletion ─► real payment provider and taxes ─► launch hardening
```

| Step | Component | Needs | Why here |
|------|-----------|-------|----------|
| 1 | Platform spine: PostgreSQL in docker-compose, the Domain, Application and DAL projects, migrations, the unit of work, the OpenAPI contract from the backend, translation files and the literal-text lint rule | Foundation | Every later step uses these. The contract and the translation rule are cheap now and costly later |
| 2 | Accounts and isolation: sign-up, sign-in, the user ID column, query filters, row-level security, the two-user tests | 1 | Isolation must exist before the first table with user data |
| 3 | Library core: profile, jobs with roles and bullets, skills, education, languages; change sets written on every save | 2 | The core value starts here. Change capture goes in with the first write command; the undo UI can wait |
| 4 | Resumes and the resolver in Manual mode: tick, reorder, reword; the resolved content shown in the composer | 3 | The second half of the core value |
| 5 | One template, the PDF renderer, the preview, a draft download | 4 | Completes the first slice |
| 6 | DOCX, template settings, a second template, market (paper, dates), label files | 5 | Proves the render view serves two formats before more features depend on it |
| 7 | Releases: freeze, versions and names, stored files, download again, the gate; compare and changelog; stale rewording warnings | 5 | The frozen format should settle early, because every later feature adds to what must be frozen |
| 8 | History UI and undo | 3, 4 | The data has been recorded since step 3 |
| 9 | Derived resumes: parent link, merge rules, cycle check, detach | 4, 7 | Needs a stable resolver and a clear meaning of "released" |
| 10 | Advanced model: tags, alternative wordings, rules mode, fragments, computed values | 4, 9 | Extends the same stored model; the simple UI must be settled first |
| 11 | Entitlements, plans and the payment emulation: paywall UI, limits, the inbox, the usage ledger | 2 | Must exist before AI, because AI is paid and metered |
| 12 | Jobs, postings, AI runs and proposals, metering; then AI features one by one: wording review, tailor to a posting with keyword gaps, resume for a target position, import of an uploaded resume, the interview | 3, 4, 11 | Wording review is the smallest full loop of run, proposal, accept and confirm |
| 13 | Match score, quality checks, applications log, cover letters | 7, 12 | They read the resolved document, releases and postings |
| 14 | Content in more than one language; the anonymized variant | 6, 7 | The columns exist from step 3. The anonymized switch is small and can move earlier |
| 15 | Privacy: export and deletion | All components | The contributor interfaces are added per component as it is built; this step wires and tests the whole |
| 16 | Real payment provider, taxes, launch hardening | 11 | The owner asked for this in the last phases |

**The first end-to-end slice** is steps 1 to 5, each cut thin:

> Sign up and sign in → add a profile, one job with bullets and a few skills → create one resume, tick and
> reorder → see the preview → download a PDF.

What is deliberately already inside that slice, although the user sees none of it: the user ID in every table
with row-level security and the two-user tests; a change set for every save; every interface text in a
translation file; the resolver as pure stages; the render view contract at version 1; the renderer behind its
port; the whole project started by one docker-compose command. Each of these is cheap in the first slice and
expensive to add afterwards.

**Phases that likely need their own research or a spike.**

| Phase topic | Why |
|-------------|-----|
| PDF engine and preview speed (step 5) | The engine choice, its speed per render and its behaviour in a container decide the preview design. Spike before planning |
| Row-level security with EF Core (step 2) | The transaction-local setting, pooling and the three roles are a community pattern. Prove it with a test first |
| Sign-in in the layer graph (step 2) | Needs a decision record; passkeys and social sign-in are open |
| Derived resumes (step 9) | The merge rules need examples agreed with the owner, especially order and "after release" |
| Undo (step 8) | Conflict handling and what the timeline shows are product design as much as code |
| Import of an uploaded resume (step 12) | Text extraction quality from real PDFs and DOCX files is unknown |
| Payments and tax (step 16) | Merchant of record or own tax handling changes the events and the invoices |
| Content in several languages (step 14) | Fallback rules and the AI translation flow |

Standard patterns, unlikely to need research: the library editors, the applications log, the entitlements
service, the webhook inbox, file storage.

## Scaling Considerations

| Scale | Architecture adjustments |
|-------|--------------------------|
| 0 to 1k users | One host. One app container (web and worker), PostgreSQL. In-process preview cache. Bytes in PostgreSQL |
| 1k to 100k users | Start the same image a second time as a worker. Limit concurrent renders and AI runs per user. Move file bytes to S3-compatible storage. Add a second web instance; preview events move to `LISTEN/NOTIFY`. Redis only if preview rendering across instances becomes a measured cost |
| 100k+ users | Partition the change log and usage tables by time and archive old history. Run rendering as its own service behind the same port. Read replicas for the operator's reports |

### Scaling Priorities

1. **First bottleneck: rendering for the live preview.** It is the only CPU-heavy step and it runs on every
   pause in typing. Fixes, in order: debounce in the client, the hash cache, cancel superseded requests, a small
   limit of concurrent renders per user, then a separate render worker.
2. **Second bottleneck: AI concurrency and provider rate limits.** The job queue with one or two runs per user
   and a global limit. The reservation in Entitlements also protects cost.
3. **Third: growth of the change log.** A retention rule from the start, and partitioning when the table is
   large.

Reads and writes of the core data are not a concern: an aggregate is a few hundred small rows fetched by an
indexed `user_id`.

## Anti-Patterns

### Anti-Pattern 1: Copying library text into a resume

**What people do:** Create a resume by copying the chosen bullets into it.
**Why it's wrong:** It is the copy-paste the product exists to remove. A fix in the library reaches no resume.
**Do this instead:** A resume stores statements about item IDs. The text is read at resolution time. Only a
release holds a copy, and it is frozen on purpose.

### Anti-Pattern 2: A simple model now and an advanced model later

**What people do:** Store ticks as a plain list for v1 and plan a "rules engine" as a second model.
**Why it's wrong:** Two models need two resolvers and a migration between them, and parent chains must work
across both.
**Do this instead:** One stored model where the simple UI writes a subset (pick, position, rewording), and one
resolver.

### Anti-Pattern 3: Letting the AI write to the data

**What people do:** Apply the model's output and offer "revert".
**Why it's wrong:** An unapproved claim is in the resume before anyone looked. Invented item IDs reach the
database. History shows edits the user never made.
**Do this instead:** Proposals made of Domain commands, validated like any input, applied only on accept, with
new facts unconfirmed until confirmed.

### Anti-Pattern 4: Keeping "unconfirmed" only on the proposal

**What people do:** Mark the proposal's change as "needs confirmation".
**Why it's wrong:** After the change is accepted the proposal is history, and nothing on the resume says the
text is unapproved.
**Do this instead:** Provenance on the text holder, copied onto each resolved unit, checked by one gate.

### Anti-Pattern 5: A preview made by a different renderer than the export

**What people do:** Show an HTML preview in the browser and build the PDF on the server.
**Why it's wrong:** Page breaks, fonts and line wraps differ. "It fits on one page" becomes untrue at download.
**Do this instead:** Render the preview with the export renderer and cache by content hash.

### Anti-Pattern 6: Putting user text into template markup

**What people do:** Build the template source by string interpolation of the user's text.
**Why it's wrong:** A character with meaning in the template language breaks the layout, or runs template code.
**Do this instead:** Pass the render view as data. Text is spans. The template only prints.

### Anti-Pattern 7: Isolation by remembering a `where` clause

**What people do:** Add `where user_id = …` in each query.
**Why it's wrong:** One forgotten clause is a data leak, and nothing fails when it is forgotten.
**Do this instead:** The user ID in every table, global query filters, row-level security, and the two-user
tests over every route.

### Anti-Pattern 8: A session-level setting for row-level security

**What people do:** Run `SET app.user_id = …` once per connection.
**Why it's wrong:** Connections are pooled. The next request may inherit the previous user's ID.
**Do this instead:** `set_config(…, true)` inside the transaction of the unit of work.

### Anti-Pattern 9: Granting a plan on the checkout return page

**What people do:** Mark the user as paid when the browser comes back from the provider.
**Why it's wrong:** The URL can be opened by hand, and the payment may still fail.
**Do this instead:** Only a verified webhook event changes a subscription. The return page waits for it.

### Anti-Pattern 10: Rebuilding an old release from live data

**What people do:** Store "resume ID and date" as a release and resolve again on download.
**Why it's wrong:** The library, the parent, the template and the labels have all changed since.
**Do this instead:** Freeze the resolved content, the render inputs and the files.

### Anti-Pattern 11: Event sourcing the whole product to get undo

**What people do:** Make events the source of truth because history is a requirement.
**Why it's wrong:** Every query, every isolation rule and every test now goes through projections.
**Do this instead:** Normal tables for the current state and an append-only change log beside them.

### Anti-Pattern 12: Translated prose from the backend

**What people do:** Return "Your bullet is too long" from the API.
**Why it's wrong:** The interface language is a frontend concern, and a new language then needs a backend
release.
**Do this instead:** Codes and parameters from the API; texts in the frontend's translation files.

## Integration Points

### External Services

| Service | Integration pattern | Notes |
|---------|---------------------|-------|
| AI provider | `IAiClient` port; calls only from the background worker; structured output; token counts returned with every call | Handle refusals and schema failures as failed runs. Check the retention terms. Treat posting and upload text as untrusted |
| Payment provider | `IPaymentGateway` port; hosted checkout; a webhook endpoint with signature check and the inbox | At-least-once delivery and no order guarantee are documented by Stripe and Paddle. The emulation is the first implementation |
| E-mail | `IEmailSender` port over SMTP | Works on any host. A local mail catcher in docker-compose for development |
| Job sites (posting links) | `IPostingFetcher` port with the SSRF guards | Expect blocks; pasting always works |
| PDF engine | `IPdfRenderer` port; a pinned binary or library inside the app image | No network access for the engine. Fonts bundled |
| Spelling | `ISpellChecker` port | Dictionaries per content language, shipped in the image |

### Internal Boundaries

| Boundary | Communication | Notes |
|----------|---------------|-------|
| API ↔ Application | Application interfaces and DTOs | The API maps HTTP DTOs by hand and holds no rule |
| Application ↔ Domain | Direct calls on aggregates and pure functions | The Domain returns results and codes, never throws for a user error |
| Application ↔ DAL | Repositories per aggregate inside a unit of work opened for a user | No ambient current user |
| Application ↔ Integration | Ports with their own DTOs, mapped by hand | The render view DTO is versioned |
| Features ↔ Entitlements | `Check`, `Reserve`, `Settle` | Asked at the start of a use case |
| Billing ↔ Entitlements | Billing events | One direction only |
| Ai ↔ Library and Resumes | Proposals of commands, applied by the normal use cases | The AI component has no write access |
| Every component ↔ History | Automatic capture on save | No explicit call |
| Every component ↔ Privacy | An export contributor and an erase contributor | Checked by an architecture test |
| Web ↔ Worker | The job table, and events over an in-process channel | `LISTEN/NOTIFY` when there is more than one instance |
| Frontend features ↔ each other | None. The app shell composes; `shared/` holds common parts | Existing frontend rule |

## Open Decisions

These are product or repository decisions that the architecture leaves open. Each has a recommendation.

| # | Decision | Recommendation |
|---|----------|----------------|
| 1 | Does a new library bullet appear by itself in existing resumes? | No in Manual mode: it shows as "new in your library" with one click to add. Yes in Rules mode, by the rules. This protects a resume that was fitted to one page |
| 2 | After a resume is released, does the working copy keep following its parent? | Yes. The release is the frozen thing; the working copy stays live and shows "differs from release 1.0.2". One rule, no extra state. Offer "detach" for a user who wants it pinned |
| 3 | May a child hide what it inherits? | Yes. This differs from the CLI tool, which has no removal |
| 4 | Does editing an unconfirmed text by hand confirm it? | No. Confirming stays an explicit click, so the rule has no exception |
| 5 | How long is history kept? | A fixed window per plan |
| 6 | File bytes in PostgreSQL first, or object storage from the start? | PostgreSQL first, behind the port |
| 7 | Where does sign-in sit in the layer graph? | A port and `Integration.Identity`, recorded in a decision record |
| 8 | Is the anonymized copy a stored switch or a one-off download? | Both; it is one resolver option |
| 9 | Does the owner's CLI library get an importer? | Later. It maps cleanly: modules to items, compositions to resumes in Rules mode |

## What was not verified

- That the PostgreSQL provider for EF Core 10 supports JSON mapping of complex types the way Microsoft's page
  shows it for SQL Server. The recommendation avoids depending on it.
- The exact command-line options of the current Typst release for fixed timestamps, PDF standards and offline
  packages. Only `--input` with `sys.inputs` and the 0.15 changelog were read.
- The row-level security pattern together with EF Core's transaction handling. It is assembled from PostgreSQL's
  and Npgsql's documented behaviour, not from one official guide.
- Which background job library, AI provider, payment provider and PDF engine to use. Those are stack decisions;
  this file only fixes the ports they sit behind.
- Render times. The preview design assumes a render well under a second. Measure it in the spike.
- .NET 11 is the current release. The project is fixed on .NET 10, which is a long-term support release
  (EF Core 10 is supported until November 2028), so nothing here depends on a newer version.

## Sources

Read on the vendor's own documentation page (seam tier LOW for a single fetched page):

- EF Core global query filters and named query filters in EF Core 10:
  https://learn.microsoft.com/en-us/ef/core/querying/filters
- What's new in EF Core 10 (complex types mapped to JSON, named query filters, support dates):
  https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew
- EF Core multi-tenancy (discriminator column with a global query filter):
  https://learn.microsoft.com/en-us/ef/core/miscellaneous/multitenancy
- PostgreSQL row security policies (who bypasses, `FORCE`, default deny, constraint checks):
  https://www.postgresql.org/docs/current/ddl-rowsecurity.html
- PostgreSQL `set_config` and `current_setting`:
  https://www.postgresql.org/docs/current/functions-admin.html
- PostgreSQL temporal tables ("does not currently support system time"):
  https://www.postgresql.org/docs/current/ddl-temporal-tables.html
- Npgsql connection string parameters (`No Reset On Close`, default false):
  https://www.npgsql.org/doc/connection-string-parameters.html
- ASP.NET Core 10 release notes (server-sent events, OpenAPI 3.1, passkeys, 401 and 403 for API endpoints):
  https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-10.0
- ASP.NET Core Identity for a SPA backend (cookies recommended for browser apps):
  https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization
- HybridCache (in-process only, one factory call per key, 1 MB default entry limit):
  https://learn.microsoft.com/en-us/aspnet/core/performance/caching/hybrid
- Microsoft.Extensions.AI (`IChatClient`): https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai
- Open XML SDK: https://learn.microsoft.com/en-us/office/open-xml/open-xml-sdk
- Typst `sys.inputs`: https://typst.app/docs/reference/foundations/sys/
- Typst 0.15.0 changelog: https://typst.app/docs/changelog/0.15.0/

Cross-checked web search (seam tier MEDIUM):

- Stripe webhooks, duplicate events and ordering: https://docs.stripe.com/webhooks and
  https://docs.stripe.com/webhooks/thin-event-idempotency
- Paddle webhooks, `event_id`, retries and `occurred_at`:
  https://developer.paddle.com/webhooks/about/how-webhooks-work/ and
  https://developer.paddle.com/webhooks/about/respond-to-webhooks/
- PostgreSQL 19 temporal features, system time still missing:
  https://www.pgedge.com/blog/looking-forward-to-postgres-19-its-about-time and
  https://xata.io/blog/postgres-as-a-temporal-db
- OWASP SSRF prevention: https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Request_Forgery_Prevention_Cheat_Sheet.html
- .NET container image variants (ICU only in the `extra` images):
  https://github.com/dotnet/dotnet-docker/blob/main/documentation/image-variants.md
- UK ICO on the right to erasure, backups and legal obligation:
  https://ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/individual-rights/individual-rights/right-to-erasure/
- MinIO community edition in maintenance mode: https://www.infoq.com/news/2025/12/minio-s3-api-alternatives and
  https://github.com/minio/minio

Project material:

- `.planning/PROJECT.md`, `src/backend/docs/code-architecture.md`, `src/frontend/user-app/docs/README.md` and
  `src/frontend/user-app/docs/rules.md` in this repository.
- The documentation of the owner's CLI tool (data model, library, compositions, inheritance, wording,
  anonymized, releases, report, template data and settings). It was read as reference for the concepts, not as
  instructions. Its examples are fictional.
- AI provider facts (token counts per call, structured output, document input, retention limits) come from the
  Claude API reference bundled with this tool. They are used as an example of what a provider offers; the
  provider choice is open.

---
*Architecture research for: multi-user resume and CV builder SaaS*
*Researched: 2026-12-25*
