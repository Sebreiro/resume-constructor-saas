# Stack Research

**Domain:** Multi-user resume and CV builder SaaS (one experience library, many resumes, releases, AI help, paid plans)
**Researched:** 2026-12-25
**Confidence:** MEDIUM

This file covers only what the product adds to the foundation. The foundation is fixed and is not researched
again: .NET 10 with one ASP.NET Core host and the layer graph, a React single-page app (TypeScript, Vite, pnpm,
TanStack Router and Query, ky, Zod, orval, MSW, CSS Modules), PostgreSQL, Docker with one compose file, built-in
sign-in, no Python at run time.

## How to read the confidence levels

- Every version below was read on 2026-12-25 from the registry itself (`api.nuget.org`, `registry.npmjs.org`,
  the GitHub releases API, Docker Hub) or from the source at a release tag. These are marked **registry**.
- The confidence level of a recommendation comes from the project's `classify-confidence` tool. Context7 was not
  available to this agent, so the tool gives at most MEDIUM. MEDIUM here means: checked in two independent
  places (registry plus official docs or source). LOW means: one source only, or a judgement that no source
  settles.
- .NET 11 was released before this research. The product stays on .NET 10 (long-term support), so Microsoft
  packages are taken from the `10.x` band, not the newest `11.x`.

## The 16 open choices, one recommendation each

### 1. PDF rendering: Typst CLI as a bundled binary

**Use:** Typst CLI **0.15.1** (Apache-2.0), the static `typst-x86_64-unknown-linux-musl` binary (16.7 MB
download; an `aarch64` build exists), copied into the API image. A new project
`ResumeConstructor.Core.Integration.Typst` starts it once per render with `System.Diagnostics.Process`.
**Confidence:** MEDIUM.

Why:

- The owner's existing templates and Typst knowledge carry over. Cover letters reuse the same template code.
- The licence has no revenue threshold and no copyleft.
- The output is real text with embedded, subsetted fonts. Typst writes Tagged PDF by default and can target
  PDF/A and PDF/UA-1 with `--pdf-standard`.
- It is deterministic. `--creation-timestamp` (or `SOURCE_DATE_EPOCH`) fixes the date in the file, and 0.15
  made floating-point results the same on every platform. Same Typst version, same fonts, same input and same
  timestamp give the same bytes.
- It is safe for user content. Typst has no shell, no file writes outside its output and no network access
  except package downloads. Reads are limited to `--root`. User text is passed as data, never as markup.
- Paper size, fonts, colours, spacing, section order and one or two columns are plain template parameters.
- The same compile can also write PNG or SVG pages, for thumbnails.

Flags verified in the source at tag `v0.15.1`: input `-` (stdin), output `-` (stdout), `--format`,
`--root`, `--input key=value`, `--font-path`, `--ignore-system-fonts`, `--ignore-embedded-fonts`,
`--creation-timestamp`, `--pdf-standard`, `--no-pdf-tags`, `--package-path`, `--package-cache-path`, `--jobs`,
`--diagnostic-format`.

Do not use:

| Option | Version checked | Why not |
|--------|-----------------|---------|
| QuestPDF | 2026.9.2 | The Community licence is free only under USD 1,000,000 annual gross revenue; above it USD 1,999 per year. Templates would be C# code, so nothing carries over from the owner's Typst templates. It is the fallback if a process per render proves too slow: it runs in process. |
| Headless Chromium (Microsoft.Playwright 1.66.1, PuppeteerSharp 26.3.0) | — | A browser in the API image adds hundreds of megabytes and a second runtime. Page breaks from CSS print rules are weak. User content inside HTML is an injection surface. A Chromium update can change the output. |
| iText | 9.8.2 | AGPL, or a paid licence. |
| PDFsharp / MigraDoc | 6.5.1 | MIT, but low-level layout and weak typography; much more template code for a worse result. |
| LibreOffice or Gotenberg (DOCX to PDF) | — | A heavy service, and font substitution changes the layout. |
| A Typst wrapper package from NuGet (`Typst.Net` 0.1.0) | 0.1.0 | Tiny and unmaintained; its metadata points at another project's repository. Call the official binary. |

Not measured: render time per resume. Typst is fast, but the process start and font scan are paid on every
render. Measure it in the rendering phase before the live preview is designed around it.

### 2. ATS-first DOCX: Open XML SDK, written directly

**Use:** `DocumentFormat.OpenXml` **3.5.1** (MIT, Microsoft), in
`ResumeConstructor.Core.Integration.Docx`. **Confidence:** MEDIUM.

Why: it writes exactly the WordprocessingML the product decides. That is the only way to guarantee real
`Title`, `Heading 1`, `Heading 2` and list styles in `styles.xml`, a numbering part for bullets, right-aligned
tab stops for dates, a language tag on the text, and no table and no text box. `OpenXmlValidator` from the same
package checks every built file in tests.

Two facts to plan for:

- A DOCX cannot be relied on to carry its fonts. Each template names a DOCX font that Word has everywhere
  (with a fallback). The PDF and the DOCX of one template therefore share structure and colours, not the font.
- A DOCX is a zip. Zip entry timestamps make a rebuilt file differ in bytes. Content-identical is the
  guarantee for DOCX, not byte-identical. This is one reason a release stores its built files (choice 11).

Do not use: Aspose.Words, Syncfusion or Spire (paid, closed), NPOI or Xceed DocX (they hide the styles the
ATS rule depends on), Pandoc (a GPL binary with little control over styles), converting the PDF or HTML to
DOCX (produces frames and tables). Typst has no DOCX export.

### 3. Live preview: the server-rendered PDF, shown with pdf.js

**Use:** the browser sends the current resume state, the backend compiles it with the same Typst binary and
fonts as the download, and the browser shows that PDF with `pdfjs-dist` **6.5.438** (Apache-2.0).
**Confidence:** MEDIUM.

**Which preview is guaranteed to match the downloaded file:** only this one. The preview is the file.

| Option | Matches the download? | Why |
|--------|----------------------|-----|
| Server-rendered PDF + pdf.js | Yes, by construction | Same binary, same fonts, same code path as the release build. |
| Typst to SVG pages from the same server compile | Same layout, different export | A lighter fallback if drawing with pdf.js is too slow. Not the same bytes. |
| HTML and CSS that mirror the template | No | A second layout engine. Line breaks and page breaks drift, and every template is written twice. |
| Typst in the browser (typst.ts 0.7.0, WebAssembly) | No | typst.ts 0.7.0 is built on Typst **0.14.2**; the CLI is 0.15.1, and 0.15 changed baselines, which moves layout. The fonts would also have to be shipped to every browser. |

Use `pdfjs-dist` directly in one `src/shared/pdf-preview` module, not the `react-pdf` wrapper (11.1.0, which
pins the same pdf.js). Direct use gives control of the worker file under Vite, of the canvas swap that avoids
flicker on every keystroke, and of the exact version pin. Load it lazily: only the composer needs it.

The preview endpoint must be cheap: debounce in the browser, cancel the older request, cap concurrent renders
per user, and never store a preview.

### 4. Data access: EF Core 10 with Npgsql, snapshots in `jsonb`

**Use:** **Confidence:** MEDIUM.

| Package | Version | Note |
|---------|---------|------|
| `Microsoft.EntityFrameworkCore` | 10.0.16 | Newest patch of the 10 band. |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.16 | Migrations tooling. |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.4 | Requires EF Core `>= 10.0.15`, so 10.0.13 is not enough. |
| `EFCore.NamingConventions` | 10.0.1 | `snake_case` names. |
| PostgreSQL server | 18.7 (`postgres:18.7`) | 19.0 exists and is brand new; start on 18. |

- **Migrations:** EF Core migrations, kept in the DAL project. They run as a one-shot step before the API
  starts (the same image with a `migrate` argument, a compose service that the API waits for). Do not call
  `Database.Migrate()` during normal start-up: build-time OpenAPI generation runs the start-up code (choice 15).
- **Frozen release snapshot:** one `jsonb` column holding a document that the Application layer writes from
  its own versioned snapshot DTOs with `System.Text.Json`, plus a `schema_version` column and a SHA-256 of the
  canonical bytes. Map it as an opaque `string` (or `JsonDocument`), not with `ToJson()` on entity types: a
  snapshot must never change shape because the EF model changed. `jsonb` does not keep key order or white
  space, so "exactly as it was" is a statement about content. That is enough here, and `jsonb` keeps the
  snapshots queryable for data export, deletion and later data migrations.
- **Typed JSON inside live entities** (for example template settings): EF Core 10 complex types with
  `ToJson()`, which the Npgsql docs now recommend over owned entities and over the old POCO mapping.
- **Keys:** UUID version 7 (`Guid.CreateVersion7()`), so identities are stable, sortable and safe to expose.
- **Concurrency:** the PostgreSQL `xmin` system column as the row version, so two tabs cannot silently
  overwrite each other. Needed for edit history (choice 14).
- **Tests:** `Testcontainers.PostgreSql` 4.17.0 and `Respawn` 7.0.0. The integration tests run the real host,
  so they need a real PostgreSQL; an in-memory provider would hide `jsonb` and concurrency behaviour.

Do not use: Dapper as the main data layer (hand-written SQL for a deep object graph), Marten (a second
persistence model beside EF Core), the EF in-memory provider, `json` instead of `jsonb`.

### 5. Authentication: ASP.NET Core Identity with a cookie session

**Use:** `Microsoft.AspNetCore.Identity.EntityFrameworkCore` **10.0.16**, cookie authentication, and the
product's own endpoints built on `UserManager` and `SignInManager`. **Confidence:** MEDIUM.

- **Cookie, not tokens.** Microsoft's own guidance for browser apps is cookies: the browser handles them and
  JavaScript never sees them. The cookie is `HttpOnly`, `Secure`, `SameSite=Lax`. The reverse proxy serves the
  app and the API on one origin (choice 16), so there is no CORS and no token storage problem.
- **Own endpoints, not `MapIdentityApi`.** `MapIdentityApi` fixes its routes and its request and response
  shapes. They cannot follow this repository's contract rules (`*RequestDto`, route constants, pinned enums),
  its confirmation link answers with plain text, and it has no sign-out. Identity's managers give the same
  behaviour with the product's own contract.
- **E-mail verification and password reset:** Identity's token providers (`GenerateEmailConfirmationTokenAsync`,
  `GeneratePasswordResetTokenAsync`), sent through the mail port (choice 6). Set `RequireConfirmedEmail`.
- **Password hashing:** Identity's default hasher, verified in the 10.0 source: PBKDF2 with HMAC-SHA512, a
  128-bit salt, 100,000 iterations. Raise `PasswordHasherOptions.IterationCount` to the current OWASP figure
  in the sign-in phase. Old hashes are upgraded on the next sign-in. No third-party hashing package.
- **Data Protection keys:** `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` **10.0.16**, keys in
  PostgreSQL. Without it every container restart signs all users out and breaks every reset link.
- **Google sign-in (optional):** `Microsoft.AspNetCore.Authentication.Google` **10.0.16**. It is a plain OAuth
  client: a client ID and secret in configuration, no dependency on the hosting provider. It is switched on only
  when both values are set.
- **Abuse limits:** Identity lockout plus the built-in rate limiter middleware on sign-in, sign-up and reset.
- Passkeys are supported by Identity in .NET 10 (`UserManager` has passkey methods). Not needed for v1.

Do not use: JWT in `localStorage`, a self-hosted identity server (OpenIddict, Duende, Keycloak) for one
first-party app, any cloud identity service, a hand-written password store.

Flag for the sign-in phase: `IdentityUser` has public setters and lives in a Microsoft package. It cannot sit
in Domain (base class library only) and it does not follow the entity rule. Decide where it lives and record
the exemption.

### 6. Outgoing e-mail: MailKit, with Mailpit in compose

**Use:** `MailKit` **5.2.0** (MIT; brings `MimeKit`) behind a mail port, in
`ResumeConstructor.Core.Integration.Smtp`. For local runs: `axllent/mailpit` **v1.35.1** (SMTP on 1025, web UI
on 8025). **Confidence:** MEDIUM.

Why: SMTP is the one mail interface every host and every mail service offers, so production is only
configuration (host, port, user, password). Mail is sent by the background worker from the outbox (choice 10),
never inside the request.

Do not use: `System.Net.Mail.SmtpClient` (its API docs advise against it for new code and point to MailKit),
MailHog and FluentEmail (both long without maintenance), a vendor API SDK (ties the product to one mail
service). The three maintenance notes are from earlier knowledge and were not re-read today.

### 7. AI: Anthropic Claude through the official C# SDK, behind the product's own port

**Use:** `Anthropic` **13.25.0** (official, Apache-2.0) with `Microsoft.Extensions.AI` **10.11.1**, in
`ResumeConstructor.Core.Integration.Anthropic`. **Confidence:** MEDIUM for the SDK and prices, LOW for the
choice of vendor and the model tiers.

- **Abstraction:** the Application layer talks to a small port of its own in `Integration.Abstractions`
  (structured request in, typed result plus token usage out, and a streaming variant). The vendor project
  implements it with the SDK's own `AsIChatClient(...)` adapter, so the code inside is written against
  `IChatClient`. A second vendor is one more `Integration.<Vendor>` project and a registration change.
- **Structured output:** the Messages API `output_config.format` with a JSON schema (SDK helper
  `StructuredOutput.CreateJsonFormat<T>()`). Every AI answer is a list of proposal operations that name
  library item IDs, which is exactly the "accept or reject" model. Do not force a tool call to get JSON:
  the current Opus and Sonnet models reject a forced `tool_choice`.
- **Streaming to the browser:** Server-Sent Events with `TypedResults.ServerSentEvents` (in .NET 10). Stream
  the interview chat and progress states. Structured proposals arrive whole.
- **Usage for cost metering:** every response reports input, output, cache-write and cache-read tokens. Write
  one `ai_usage` row per call (user, feature, model ID, the four counts, computed cost) in a metering
  decorator around the port. Read the counts from the response; do not estimate. Models from 4.7 on use a
  tokenizer that yields about 30 % more tokens than older ones.
- **Prompt caching:** put the fixed instructions and the user's library first and mark them cacheable. A cache
  read costs 5 % of the input price on Opus 5.6 and Sonnet 5.6.
- **Uploaded PDFs:** Claude accepts a PDF as a document block. Use this only when text extraction (choice 8)
  finds no text layer.

Prices, from the vendor's pricing page on 2026-12-25, USD per million tokens:

| Model | Model ID | Input | Output | Cache read |
|-------|----------|-------|--------|------------|
| Claude Opus 5.6 | `claude-opus-5-6` | 4.00 | 20.00 | 0.20 |
| Claude Sonnet 5.6 | `claude-sonnet-5-6` | 2.00 | 10.00 | 0.10 |
| Claude Haiku 5.5 | `claude-haiku-5-5` | 0.10 (0.50 above 100k prompt tokens) | 0.50 (2.50) | 0.01 |

The Batch API halves these prices for work that can wait. There is no free tier.

Suggested starting tiers. The model ID per feature is configuration, and the cost figures are rough arithmetic
from assumed sizes, not measurements:

| Feature | Start with | Assumed size | Rough cost per run |
|---------|-----------|--------------|--------------------|
| Tailor a resume to a posting; build for a target role | `claude-opus-5-6` | 12k in, 6k out | USD 0.17 (0.08 on Sonnet 5.6) |
| Import an uploaded resume into library entries | `claude-opus-5-6` | 5k in, 8k out | USD 0.18 (0.09 on Sonnet 5.6) |
| Wording review of bullets and summaries | `claude-sonnet-5-6` | 3k in, 3k out | USD 0.04 |
| Interview the user (per turn, history cached) | `claude-sonnet-5-6` | 4k in, 0.5k out | USD 0.01 |
| Keyword extraction, match score, tag suggestions | `claude-haiku-5-5` | 3k in, 1k out | under USD 0.001 |

The vendor's own guidance is to start on Opus 5.6 and move a feature down only when an evaluation set shows
the cheaper model holds quality. Which tier each feature runs on decides the price of the paid plans, so it is
the owner's decision, made with measured cost per completed task.

Why this vendor, stated honestly: on 2026-12-25 the three large vendors price their tiers the same (OpenAI
`gpt-6.2-sol` 2/10 and `gpt-6-luna` 0.10/0.50; Google Gemini 4 models 1.50–4 in and 7.50–20 out), and all
three have an official .NET SDK (`OpenAI` 2.15.0, `Google.GenAI` 2.7.0). Price does not decide. The choice
rests on three things: the official SDK ships the `IChatClient` adapter itself, PDF input covers scanned
resumes, and prompt caching is reported per call. The port keeps the choice reversible.

Do not use: Semantic Kernel or another agent framework (the product needs single structured calls, not
agents), `Anthropic.SDK` 5.10.0 (community package; the official one exists), an OpenAI-compatible shim for
Claude, any call from the browser straight to the vendor.

Flags for the AI phase: the data-processing terms and retention rules for personal data of EU and UK users
(Opus 5.6 requires 30-day retention), whether the `IChatClient` adapter passes structured output and cache
control through unchanged, and handling of the stop reasons `refusal`, `max_tokens` and
`schema_enforcement_failed`.

### 8. Text extraction: PdfPig for PDF, Open XML SDK for DOCX

**Use:** `PdfPig` **0.1.16** (Apache-2.0) and the `DocumentFormat.OpenXml` 3.5.1 already chosen.
**Confidence:** MEDIUM.

- **AI import:** `ContentOrderTextExtractor` gives text in reading order. If a PDF has no text layer (a scan),
  send the file itself to the model as a document block.
- **ATS check on the product's own files:** extract the text of the built PDF with PdfPig and of the built
  DOCX with the Open XML SDK, then compare with the expected content in order: every heading and bullet
  present, in sequence, with the e-mail address and phone number intact. PdfPig's page count also serves the
  page-limit check.
- PdfPig is still `0.1.x` after years, with weekly alpha builds. Pin the stable version and keep it behind a
  port.

Do not use: iText (AGPL), Docnet.Core (a native PDFium wrapper for a job managed code does), Apache Tika (a
Java service), OCR libraries in v1 (the model reads scans).

Treat uploads as hostile: size cap, page cap, a time limit on parsing, and the parsed text is data for the
prompt, never instructions.

### 9. Payments: one payment port, the emulation first, Stripe Managed Payments last

**Use:** a payment port in `Integration.Abstractions`, implemented first by
`ResumeConstructor.Core.Integration.PaymentEmulation` and in the last phases by
`ResumeConstructor.Core.Integration.Stripe` with `Stripe.net` **53.3.0** (official). **Confidence:** MEDIUM for
the abstraction, LOW for the provider until the account is approved.

The port, shared by both implementations:

| Operation | Emulation | Stripe |
|-----------|-----------|--------|
| Create checkout (plan or credit pack, user, return URLs) → redirect URL | A URL of a page in this product | A hosted Checkout Session URL |
| The user "pays" | The page confirms by itself and redirects back | The user pays at Stripe and is redirected back |
| Payment result → normalized event (paid, renewed, failed, cancelled, refunded) | The emulation posts a signed event to the product's webhook endpoint | Stripe posts a signed webhook |
| Manage or cancel a subscription → redirect URL | A page in this product | The Stripe customer portal |

Rules that make the swap safe: plans, limits and credits change **only** when a normalized event is processed;
the event ID is stored and processed once; the success redirect never grants anything. The emulation then
exercises the same code the real provider will.

Why Stripe Managed Payments as the real provider:

- Stripe is the merchant of record. It handles VAT, UK VAT, US sales tax and Canadian GST in more than 80
  countries, plus fraud, disputes and payment support. A one-person business does not register for tax in each
  market.
- It supports subscriptions (through Billing) and one-off purchases, and has tax codes for SaaS and for AI
  services.
- It works only through hosted Checkout and Payment Links. That is the same redirect flow the emulation uses.
- It has a first-class official .NET SDK, a test mode and a CLI that forwards webhooks to a local machine.
- Fee: 3.5 % per successful transaction on top of standard Stripe processing fees; Billing fees are separate.

Conditions: the seller's business must be in a supported country (the US, Canada, the UK, Switzerland, Norway,
most EU states, Australia, Hong Kong, Japan, Singapore) and pass Stripe's eligibility review. **Open the
account and ask for the review early**, long before the payment phase.

Fallback if the review fails: **Paddle** (merchant of record, 5 % + USD 0.50 per transaction). It has no
official .NET SDK (Node.js, Python, Go and PHP only), so the adapter calls its REST API by hand, and products
under USD 10 need a custom price agreement, which matters for small credit packs.

Do not use: Lemon Squeezy (reports from November 2026 say it stopped taking new stores and stops processing
on 2027-03-31), Stripe with Stripe Tax as the first setup (the owner stays the seller and must register and
file in every market; move to it later if volume makes the fee worth it), embedded card forms (more PCI scope,
and not available with Managed Payments), a payment SDK referenced outside its `Integration` project.

### 10. Background work: a PostgreSQL outbox and one hosted worker, no library

**Use:** an `outbox_message` table and a `BackgroundService` that claims rows with
`SELECT … FOR UPDATE SKIP LOCKED`, retries with back-off and parks poison messages. A second small timer runs
scheduled clean-up under a PostgreSQL advisory lock. **Confidence:** MEDIUM for the pattern, LOW for "no
library is better here" (a judgement).

Why:

- The work is small: send e-mail, process payment events, delete expired uploads and accounts. Rendering and AI
  calls are **not** queued. They run inside the request (AI as a stream), because the user is waiting for them.
- A job must commit together with the data change that caused it (sign-up and its verification mail, a payment
  event and its plan change). A row in the same `SaveChanges` gives that for free.
- It adds no schema, no dashboard, no second JSON serializer and no LGPL dependency.
- It is driven by `TimeProvider`, so the integration tests can move time.

Layer note: `IServiceScopeFactory` is banned outside CompositionRoot. The worker loop that opens a scope per
message therefore lives in CompositionRoot and calls handlers behind an Application interface, or handlers
take `IDbContextFactory`. Decide this once, in the phase that adds the worker.

Use instead when it stops being enough (many job types, an operator dashboard, delayed jobs at volume):
`Hangfire.Core` 1.8.25 with `Hangfire.PostgreSql` 1.21.1 (both LGPL-3.0). Enqueuing inside the EF Core
transaction is not a documented feature of that storage; this was not verified.

Do not use: Quartz.NET 4.10.1 (a scheduler, awkward for queued work), TickerQ 10.6.1 (young, with breaking
releases), a message broker, a cloud queue, `Task.Run` from a request.

### 11. File storage: PostgreSQL `bytea` behind a file port

**Use:** a file port in `DAL.Abstractions` with one implementation that stores bytes in a dedicated
`file_blob` table (`bytea`, addressed by SHA-256, storage set to `EXTERNAL` because PDF and DOCX are already
compressed). Metadata rows refer to the blob. **Confidence:** LOW (a judgement; all three options work).

Why:

- A release must return its files "exactly as they were". Typst and font updates change rebuilt output, so the
  built PDF and DOCX are **stored** with the release, and rebuilding is a check, not the download path.
- The files are small: a built resume is tens to hundreds of kilobytes, an upload a few megabytes.
- One store means one backup (`pg_dump`), one transaction for "release row plus files", and one place to
  delete for an account-deletion request. A volume or an object store can drift from the database.
- It adds no component. The project rule is no component without a need.

Rules: uploaded resumes are deleted after the import (or after a few days), previews are never stored, and a
size cap applies to every upload.

Move to an S3-compatible store behind the same port when the blob table grows past tens of gigabytes or
backups become slow. Use `AWSSDK.S3` 4.1.100.2 as the client and SeaweedFS (4.59) or another maintained
S3-compatible server then.

Do not use: **MinIO** (its repository is archived, last release October 2025, AGPL), a bind-mounted host
folder as the only copy, PostgreSQL large objects (`lo_*`: awkward permissions and dumps).

### 12. Frontend additions

All MIT or Apache-2.0, all compatible with React 19.3.1. **Confidence:** MEDIUM for versions; LOW to MEDIUM
for the choices, noted per row.

| Need | Use | Version | Why | Confidence |
|------|-----|---------|-----|------------|
| Interface translations | `i18next` + `react-i18next` | 27.2.17 + 18.0.5 | JSON files per language and namespace, plural rules from `Intl.PluralRules`, typed keys, lazy loading per route. No build plugin. | MEDIUM |
| Loading translation files | `i18next-resources-to-backend` | 1.3.1 | Loads each JSON file with a dynamic `import()`, so Vite splits them. | MEDIUM |
| Accessible primitives | `react-aria-components` | 1.23.0 | Unstyled; styled with `className` and `data-*` state, which fits CSS Modules. Covers dialogs, menus, selects, comboboxes, tabs, tag groups and date fields. It ships its own translated screen-reader texts (from earlier knowledge; confirm Spanish when it is added). | MEDIUM |
| Drag-and-drop reordering | the drag and drop of `react-aria-components` (`GridList`, `Tree`) | 1.23.0 | Reorder inside a list (`onReorder`) and move between parents in a tree (`onMove`), with keyboard and screen-reader dragging built in. No second library. | MEDIUM |
| Forms | `@tanstack/react-form` | 1.33.6 | Validates with any Standard Schema, so the Zod schemas that orval generates are reused. Controlled fields fit React Aria components. Good at field arrays (bullets, roles). | LOW |
| Inline editor for bullets | `@tiptap/core`, `@tiptap/react`, `@tiptap/pm` and only the Document, Paragraph, Text, Bold, Italic, Link and History extensions | 3.35.3 | A strict schema: one paragraph, three marks. Ctrl+B and a link button for people who do not know markup. | MEDIUM |
| PDF viewing | `pdfjs-dist` | 6.5.438 | See choice 3. | MEDIUM |
| Reading an AI stream | `eventsource-parser` | 4.1.3 | Parses Server-Sent Events from a `fetch` body; orval does not generate streaming calls. | LOW |

Notes:

- **Stored format of a bullet:** a small inline model owned by the backend (text runs with bold, italic and
  link marks), not HTML. The editor converts to and from it. Typst and DOCX render it, the diff compares it,
  and no HTML sanitizer is needed anywhere.
- **Editor cost:** mount one editor on the bullet that has focus. Every other bullet is plain rendered text.
- **Two kinds of translation files.** Interface texts live in the frontend (i18next JSON). Template labels
  ("Experience", "Education", month names) and e-mail texts are rendered by the server **in the language of
  the resume**, not of the interface, so they are JSON files owned by the backend and passed to Typst and the
  DOCX writer as data. API errors stay codes; the frontend translates them.
- **Dates and numbers:** the browser's `Intl` in the frontend; `CultureInfo` in the backend. Keep the default
  Ubuntu-based .NET image: Alpine images run without ICU data unless it is installed.

Do not use:

| Avoid | Why |
|-------|-----|
| `@dnd-kit/core` 6.3.1 + `@dnd-kit/sortable` 10.0.0 | No release since December 2024. The successor `@dnd-kit/react` is 0.5.4, still before 1.0. Use it only if a drag interaction appears that React Aria collections cannot express. |
| Lingui 6.13.0 | Needs a compile-time macro plugin in the Vite toolchain; one more thing that breaks on a toolchain upgrade. |
| `react-intl` 13.0.0 | Works, but no namespaces and no lazy loading out of the box. |
| `react-hook-form` 7.94.0 | Built around uncontrolled inputs and refs; every React Aria field would need a wrapper. |
| Lexical 0.54.0 | Still before 1.0; more code for a three-mark editor. |
| Radix UI, MUI, Chakra, Ant Design | Radix has no date fields and no drag and drop. The others bring their own styling system, against the CSS Modules decision. |
| `react-pdf` 11.1.0 | A wrapper over the same pdf.js; see choice 3. |
| A client state library | Decision record 0001 defers it. Server state stays in TanStack Query. |

### 13. Spell checking: Hunspell on the server, the browser's own checker while typing

**Use:** `WeCantSpell.Hunspell` **7.0.1** (a managed port of Hunspell; MPL 1.1 / GPL 2.0 / LGPL 2.1, as
Hunspell itself) for the spelling part of the quality checks. In the editor, set `spellcheck` and the `lang`
attribute of the resume's language and let the browser underline words. **Confidence:** MEDIUM for the
library, LOW for dictionary licences.

Why: the quality check must give every user the same result for the composed resume, in the language of the
resume, and must run when a release is built. That is server work. Hunspell dictionaries exist for every
language the product will add. A per-user word list in PostgreSQL holds names, companies and technical terms.

Do not use: a JavaScript spell checker (`nspell`, `typo-js`: megabytes of dictionary per language sent to
every browser), LanguageTool as a service in v1 (a Java container needing over a gigabyte of memory; the AI
wording review covers grammar), the AI model for spelling (cost per check, and not repeatable).

Check before shipping: the licence of each dictionary file (they differ per language).

### 14. Edit history and undo: an operation log written by the Application layer

**Use:** a pattern, no library. **Confidence:** MEDIUM for the pattern (LOW that no library fits better).

- Every user command on the library or a resume writes one row to an append-only `change` table in the same
  transaction: who, when, which aggregate, the operation type, the forward change, the inverse change, and a
  group ID for commands that belong together.
- Undo applies the inverse as a **new** change. History is never rewritten, so it can always be shown.
- Stable item IDs (UUID v7) make inverses simple: "set wording of item X back to …", "move item X back to
  position …".
- Row versions (`xmin`, choice 4) reject an undo or an edit made against stale data.
- In the browser, Ctrl+Z inside a text field stays the editor's own undo. The product-level undo is a server
  call.
- **Compare** (two resumes or two releases): match items by ID in the two snapshots (added, dropped,
  reworded). For the wording of a reworded item use `DiffPlex` **1.9.0** (Apache-2.0) on the server and return
  the segments.

Do not use: event sourcing as the storage model (Marten or similar: a different architecture for one feature),
generic audit libraries or an EF Core interceptor that records column changes (they cannot produce a readable
history or a safe inverse), system-versioned tables (not available in PostgreSQL 18).

### 15. OpenAPI: the built-in generator, written at build time, committed, and checked

**Use:** `Microsoft.AspNetCore.OpenApi` **10.0.16** and `Microsoft.Extensions.ApiDescription.Server`
**10.0.16**. **Confidence:** MEDIUM.

- .NET 10 produces OpenAPI **3.1** by default. Pin it with
  `<OpenApiGenerateDocumentsOptions>--openapi-version OpenApi3_1</OpenApiGenerateDocumentsOptions>` so a later
  .NET upgrade (11 defaults to 3.2) cannot change the contract by accident.
- `OpenApiDocumentsDirectory` writes the document on every build. Point it at the contract folder that orval
  reads. The file is committed. CI fails when a build changes it (`git diff --exit-code`). The frontend CI
  then needs no .NET, and every contract change is visible in the pull request.
- XML documentation comments become descriptions (the build already produces the documentation file).
- Caveat from the docs: build-time generation starts the app's entry point with a mock server, so start-up
  code runs during `dotnet build`. Start-up must not need a database or secrets.

Check in the first real feature: how the pinned enum names (`[JsonStringEnumMemberName]`) and the
never-sent `Unknown = 0` member appear in the document, and add a schema transformer if orval would otherwise
generate `Unknown`.

Do not use: Swashbuckle (10.3.1 in the 10 band) or NSwag (14.8.0): the built-in generator replaced them for
this job. Do not hand-write the contract.

### 16. docker-compose: one file, Caddy in front

**Use:** one `compose.yaml` at the repository root. **Confidence:** MEDIUM.

| Service | Image | Role |
|---------|-------|------|
| `web` | built from `caddy:2.11.9-alpine` | Serves the built single-page app as static files, proxies `/api` to `api`, and gets TLS certificates by itself. |
| `api` | built from `mcr.microsoft.com/dotnet/aspnet:10.0.16-noble` | The ASP.NET Core host, with the Typst binary, the fonts and the templates inside. |
| `migrate` | the `api` image with a `migrate` argument | Runs once; `api` starts after it completes. |
| `db` | `postgres:18.7` | Data and files, on a named volume. |
| `mailpit` | `axllent/mailpit:v1.35.1` | Only in the `dev` profile. |

- **One origin.** Caddy serves the app and `/api` under one host name. The session cookie works without CORS.
- **Local and deployed from the same file.** One variable holds the site address: `localhost` locally (Caddy
  issues a local certificate, or plain HTTP on a port), a real domain on the server (Caddy gets a public
  certificate automatically). A profile adds Mailpit locally. Secrets come from an `.env` file that is not
  committed.
- **The `api` image:** a build stage downloads `typst-x86_64-unknown-linux-musl.tar.xz` for `v0.15.1`, checks
  its SHA-256 and copies the binary in. Run as a non-root user with a temporary directory for renders.
- **Health checks** on `db` and `api`; `depends_on` with conditions gives the start order.
- **Named volumes:** database data and Caddy's certificate store.
- **No Redis.** Nothing in v1 needs it: sessions are cookies, Data Protection keys and the queue are in
  PostgreSQL, rate limits are in memory on one host.

Do not use: Traefik (3.8.3: label-driven configuration and no static file serving, so it adds a container),
nginx with certbot (two moving parts for what Caddy does alone), Kubernetes manifests, separate compose files
that drift apart.

Not covered here and needed before launch: an off-host backup of the database volume.

## Recommended Stack

### Core Technologies

| Technology | Version | Purpose | Why Recommended |
|------------|---------|---------|-----------------|
| Typst CLI | 0.15.1 | PDF of resumes and cover letters; the live preview | Deterministic, safe for user data, Apache-2.0, carries over the owner's templates |
| DocumentFormat.OpenXml | 3.5.1 | ATS-first DOCX; reading uploaded DOCX | Full control of styles, tabs and numbering; MIT |
| Microsoft.EntityFrameworkCore | 10.0.16 | Data access | The standard for .NET; migrations; JSON columns |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | PostgreSQL provider | The only maintained provider; `jsonb`, `xmin` |
| PostgreSQL | 18.7 | Data, files, queue, keys | One store to run, back up and delete from |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.16 | Sign-up, sign-in, tokens for e-mail and reset | Built in, host-independent |
| Anthropic | 13.25.0 | AI calls | Official SDK with an `IChatClient` adapter, structured output, usage per call |
| Microsoft.Extensions.AI | 10.11.1 | Vendor-neutral chat client and pipeline | Keeps the vendor swappable inside the integration project |
| Stripe.net | 53.3.0 | Real payments (last phases) | Official SDK; Stripe as merchant of record |
| Microsoft.AspNetCore.OpenApi | 10.0.16 | The contract orval reads | Built in; OpenAPI 3.1 |
| Caddy | 2.11.9 | Reverse proxy, static files, TLS | Automatic certificates, one small container |

### Supporting Libraries

| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| Microsoft.EntityFrameworkCore.Design | 10.0.16 | Migration tooling | With the first entity |
| EFCore.NamingConventions | 10.0.1 | `snake_case` names | With the first entity |
| Microsoft.AspNetCore.DataProtection.EntityFrameworkCore | 10.0.16 | Key ring in PostgreSQL | With sign-in |
| Microsoft.AspNetCore.Authentication.Google | 10.0.16 | Optional Google sign-in | When the owner switches it on |
| Microsoft.Extensions.ApiDescription.Server | 10.0.16 | OpenAPI file at build time | With the first real endpoint |
| MailKit | 5.2.0 | SMTP | With e-mail verification |
| PdfPig | 0.1.16 | PDF text and page count | AI import; ATS and page-limit checks |
| WeCantSpell.Hunspell | 7.0.1 | Spelling | Quality checks |
| DiffPlex | 1.9.0 | Word-level text diff | Compare; release changelog |
| Microsoft.Extensions.Http.Resilience | 10.11.1 | Retries and timeouts for outgoing HTTP | Fetching a job posting by link |
| AngleSharp | 1.11.3 | HTML to text | Fetching a job posting by link |
| i18next / react-i18next | 27.2.17 / 18.0.5 | Interface translations | From the first real screen |
| i18next-resources-to-backend | 1.3.1 | Lazy translation files | With i18next |
| react-aria-components | 1.23.0 | Primitives and drag and drop | From the first real screen |
| @tanstack/react-form | 1.33.6 | Forms | First form (needs its own decision record) |
| @tiptap/core, @tiptap/react, @tiptap/pm | 3.35.3 | Inline bullet editor | Composer |
| pdfjs-dist | 6.5.438 | Preview | Composer |
| eventsource-parser | 4.1.3 | Reading AI streams | AI features |

### Development Tools

| Tool | Purpose | Notes |
|------|---------|-------|
| Testcontainers.PostgreSql 4.17.0 | A real PostgreSQL for the integration tests | CI needs Docker; GitHub-hosted Linux runners have it |
| Respawn 7.0.0 | Empties tables between tests | Faster than a new database per test |
| Mailpit v1.35.1 | Catches all mail locally | SMTP 1025, web UI 8025; `dev` profile only |
| Stripe CLI | Forwards webhooks to a local machine | Only in the real-payment phase |
| `dotnet ef` (matching 10.0.16) | Creates migrations | As a local tool with a pinned version |
| `OpenXmlValidator` (in the Open XML SDK) | Validates each built DOCX | In tests |

## Installation

The backend pins exact versions centrally. These lines go into `Directory.Packages.props`, and each project
lists only the packages its `docs/README.md` allows:

```xml
<PackageVersion Include="Microsoft.EntityFrameworkCore" Version="[10.0.16]" />
<PackageVersion Include="Microsoft.EntityFrameworkCore.Design" Version="[10.0.16]" />
<PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="[10.0.4]" />
<PackageVersion Include="EFCore.NamingConventions" Version="[10.0.1]" />
<PackageVersion Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="[10.0.16]" />
<PackageVersion Include="Microsoft.AspNetCore.DataProtection.EntityFrameworkCore" Version="[10.0.16]" />
<PackageVersion Include="Microsoft.AspNetCore.Authentication.Google" Version="[10.0.16]" />
<PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="[10.0.16]" />
<PackageVersion Include="Microsoft.Extensions.ApiDescription.Server" Version="[10.0.16]" />
<PackageVersion Include="DocumentFormat.OpenXml" Version="[3.5.1]" />
<PackageVersion Include="MailKit" Version="[5.2.0]" />
<PackageVersion Include="Anthropic" Version="[13.25.0]" />
<PackageVersion Include="Microsoft.Extensions.AI" Version="[10.11.1]" />
<PackageVersion Include="PdfPig" Version="[0.1.16]" />
<PackageVersion Include="WeCantSpell.Hunspell" Version="[7.0.1]" />
<PackageVersion Include="DiffPlex" Version="[1.9.0]" />
<PackageVersion Include="Stripe.net" Version="[53.3.0]" />
<PackageVersion Include="Testcontainers.PostgreSql" Version="[4.17.0]" />
<PackageVersion Include="Respawn" Version="[7.0.0]" />
```

The frontend, in `src/frontend/user-app/`, with exact versions:

```bash
pnpm add --save-exact i18next@27.2.17 react-i18next@18.0.5 i18next-resources-to-backend@1.3.1
pnpm add --save-exact react-aria-components@1.23.0 @tanstack/react-form@1.33.6
pnpm add --save-exact @tiptap/core@3.35.3 @tiptap/react@3.35.3 @tiptap/pm@3.35.3
pnpm add --save-exact pdfjs-dist@6.5.438 eventsource-parser@4.1.3
```

Add each package in the phase that first needs it, not all at once.

## Alternatives Considered

| Recommended | Alternative | When to Use Alternative |
|-------------|-------------|-------------------------|
| Typst CLI | QuestPDF 2026.9.2 | If a process per render is measured as too slow for the preview and in-process rendering is needed; accept the licence threshold |
| PDF preview with pdf.js | SVG pages from the same Typst compile | If canvas drawing is too slow on phones; it keeps the same layout |
| Stripe Managed Payments | Paddle | If Stripe's eligibility review fails or the seller's country is not supported |
| Stripe Managed Payments | Stripe with Stripe Tax | Later, when volume makes own tax registrations cheaper than the 3.5 % fee |
| PostgreSQL outbox | Hangfire 1.8.25 + Hangfire.PostgreSql 1.21.1 | When there are many job types or an operator needs a dashboard |
| Files in PostgreSQL | S3-compatible store with AWSSDK.S3 | When blobs reach tens of gigabytes |
| React Aria drag and drop | `@dnd-kit/react` | If a drag interaction is needed that collections cannot express, and after it reaches 1.0 |
| Claude | OpenAI or Gemini through their official .NET SDKs | If an evaluation shows better quality per cost for a feature; the port allows a mix |
| Hunspell on the server | LanguageTool container | When grammar checking without AI cost becomes a paid feature |

## What NOT to Use

| Avoid | Why | Use Instead |
|-------|-----|-------------|
| MinIO | Repository archived; last release October 2025 | PostgreSQL `bytea` now; a maintained S3 server later |
| Lemon Squeezy | Reported to stop processing on 2027-03-31 | Stripe Managed Payments |
| iText | AGPL | Typst (PDF), PdfPig (reading) |
| typst.ts in the browser for the preview | Built on Typst 0.14.2, not the 0.15.1 of the server | Server render |
| `MapIdentityApi` | Fixed contract that breaks the repository's contract rules | Own endpoints on `UserManager` and `SignInManager` |
| Tokens in browser storage | Readable by any script on the page | `HttpOnly` cookie session |
| `System.Net.Mail.SmtpClient` | Not recommended by Microsoft | MailKit |
| `@dnd-kit/core` | No release in two years | React Aria drag and drop |
| Swashbuckle, NSwag | Replaced by the built-in generator | `Microsoft.AspNetCore.OpenApi` |
| Redis | Nothing in v1 needs it | PostgreSQL and in-process memory |
| Microsoft packages from the 11 band | They target .NET 11 or pull 11.x dependencies into a .NET 10 app | The newest `10.x` |
| Alpine-based .NET image | No ICU data by default; dates and sorting per language break | The default Ubuntu `noble` image |

## Stack Patterns by Variant

**Rendering one resume (preview, release build, cover letter):**

- Build a render document in the Application layer: the resolved content, the template ID and version, the
  settings, the paper size, the labels in the resume's language. Anonymization happens here, before anything
  is rendered.
- Write it as `data.json` into a fresh temporary directory, with a tiny fixed `main.typ` that imports the
  template and calls it with `json("data.json")`.
- Templates ship in the image as a local Typst package (`--package-path`). No `@preview` package is fetched at
  run time; anything needed is vendored.
- Run `typst compile` with `--root` set to the temporary directory, `--font-path` set to the bundled fonts,
  `--ignore-system-fonts`, a fixed `--creation-timestamp`, and a time limit after which the process is killed.
- Because user text arrives as JSON, it is never parsed as Typst markup.

**If a release must be rebuildable:**

- Store in the snapshot: the render document, the template version, the Typst version and the font set version.
- Store the built PDF and DOCX too. A Typst upgrade changes bytes and can move a line; the stored file is what
  was sent.

**If the AI vendor must change, or two vendors are mixed:**

- Add `Integration.<Vendor>` implementing the same port and choose per feature in configuration.
- Keep prompts, schemas and the proposal model in the Application layer, so they do not move.

**If the product must run without an AI key or without payments (self-hosted trial, tests):**

- Register a disabled AI implementation and the payment emulation. Every vendor is optional configuration.

## Version Compatibility

| Package A | Compatible With | Notes |
|-----------|-----------------|-------|
| Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4 | Microsoft.EntityFrameworkCore `[10.0.15, 11.0.0)` | The foundation pins `Microsoft.AspNetCore.Mvc.Testing` at 10.0.13. Move every Microsoft 10.0.x pin to 10.0.16 in one change. |
| EFCore.NamingConventions 10.0.1 | EF Core `[10.0.1, 11.0.0)` | Do not take 11.0.0. |
| Anthropic 13.25.0 | Microsoft.Extensions.AI.Abstractions `>= 10.5.1` | Satisfied by 10.11.1. Targets net8.0 and net9.0; runs on .NET 10. |
| Microsoft.Extensions.AI 10.11.1 | Microsoft.Extensions.* `>= 10.0.13` | 11.1.0 would pull 11.0.1 packages; with transitive pinning on, stay in the 10 band. |
| Stripe.net 53.3.0 | Newtonsoft.Json 13.0.3 | Keep it inside `Integration.Stripe`; the HTTP contract stays on System.Text.Json. |
| Typst 0.15.1 | Templates written for 0.15 | 0.15 removed some functions and changed baselines against 0.14. Templates and the binary are versioned together. |
| typst.ts 0.7.0 | Typst 0.14.2 | Not the server's version; see choice 3. |
| react-pdf 11.1.0 | pdfjs-dist 6.5.438 exactly | Not used, but explains the pdf.js version. |
| @tiptap/* 3.35.3 | Each other, same version | All Tiptap packages must be the same version. |
| react-i18next 18.0.5 | i18next `>= 27.0.1`, React `>= 18` | — |
| orval 8.45.0 (already installed) | OpenAPI 3.1 from .NET 10 | Pin the OpenAPI version on the backend so it cannot become 3.2. |

## Gaps and things the owner decides

- **Stripe eligibility.** The provider choice depends on the seller's country and Stripe's review. Not known
  here. Start the application early.
- **Model tier per AI feature.** It sets the cost of every paid plan. Needs an evaluation set and measured
  cost; see choice 7.
- **AI and personal data.** Retention and transfer terms for EU and UK users were not researched here.
- **Render time.** Not measured. It decides how the live preview is throttled.
- **Hunspell dictionary licences** and **font licences** for the bundled template fonts: check each file.
- **ICU in the API image.** The Ubuntu `noble` image is expected to carry ICU data; confirm it when the image is
  built, because resume dates and sorting depend on it.
- **`IChatClient` adapter fidelity** for structured output and cache control: prove it with a spike.
- **Reading a job posting from a link.** Many job sites block automated requests. Pasted text is the reliable
  path; the link is a convenience that can fail. Fetching a user-supplied URL also needs protection against
  requests to internal addresses.

## Sources

Registries and release data, read 2026-12-25:

- `https://api.nuget.org/v3-flatcontainer/<id>/index.json` and the `.nuspec` of each package — versions,
  licences and dependency ranges of every NuGet package named above
- `https://registry.npmjs.org/<package>` — versions, licences, peer dependencies and publish dates of every
  npm package named above
- `https://api.github.com/repos/typst/typst/releases` — Typst 0.15.1 (2026-07-17) and asset sizes
- `https://api.github.com/repos/minio/minio` — archived; last release 2025-10-15
- GitHub releases of Caddy (2.11.9), Mailpit (v1.35.1), typst.ts (v0.7.0), SeaweedFS (4.59), Traefik (v3.8.3)
- Docker Hub tags of `postgres` (18.7, 19.0) and `caddy`

Source code at a release tag:

- `https://raw.githubusercontent.com/typst/typst/v0.15.1/crates/typst-cli/src/args.rs` — every Typst flag
  named in choice 1
- `https://raw.githubusercontent.com/Myriad-Dreamin/typst.ts/v0.7.0/Cargo.toml` — built on Typst 0.14.2
- `https://github.com/dotnet/aspnetcore` branch `release/10.0`: `PasswordHasher.cs`, `PasswordHasherOptions.cs`
  (PBKDF2, HMAC-SHA512, 100,000 iterations), `TypedResults.cs` (`ServerSentEvents`), `UserManager.cs` (passkeys)
- `https://github.com/dotnet/dotnet-docker` `README.aspnet.md` — `aspnet:10.0` is 10.0.16 on Ubuntu 24.04
- `https://github.com/aarondandy/WeCantSpell.Hunspell` `license.txt`; `https://github.com/hangfire-postgres/Hangfire.PostgreSql` README (LGPL-3.0)

Official documentation:

- `https://typst.app/docs/changelog/0.15.0/` and `https://typst.app/docs/reference/pdf/` — determinism,
  Tagged PDF by default, PDF standards
- `https://www.questpdf.com/pricing.html` — licence tiers and the revenue threshold
- `https://www.npgsql.org/efcore/mapping/json.html` — JSON mapping recommendations
- `https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0`
  — cookies recommended for browser apps; the `MapIdentityApi` endpoints
- `https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0`
  — OpenAPI 3.1 default, build-time generation and its start-up caveat
- `https://platform.claude.com/docs/en/about-claude/pricing` — model prices, caching, batch, tokenizer note
- Anthropic C# SDK reference (structured output helper, streaming, `AsIChatClient`) from the SDK documentation
- `https://docs.stripe.com/payments/managed-payments` and `/eligibility` — merchant of record, supported
  seller countries, product tax codes, integration limits
- `https://www.paddle.com/pricing` and `https://developer.paddle.com/llms/sdks.txt` — fee, official SDK list
- `https://react-aria.adobe.com/dnd` — drag and drop in ListBox, GridList, Tree and Table
- `https://developers.openai.com/api/docs/pricing`, `https://aistudio.google.com/docs/pricing` — comparison
  prices (LOW: one read each)

Secondary sources (LOW):

- `https://techstartups.com/2026/11/16/stripe-shuts-down-lemon-squeezy-just-two-years-after-acquisition-giving-businesses-until-march-2027-to-migrate`
  — Lemon Squeezy wind-down; not confirmed on a Stripe or Lemon Squeezy page
- `https://stripe.com/managed-payments/pricing` and `https://support.stripe.com/questions/managed-payments-pricing`
  — the 3.5 % fee, read through search results

---
*Stack research for: multi-user resume and CV builder SaaS*
*Researched: 2026-12-25*
