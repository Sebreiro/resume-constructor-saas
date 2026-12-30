# Resume Constructor

## What This Is

Resume Constructor is a multi-user SaaS for building resumes and CVs. A person keeps all their experience once, in
a library, and composes from it a resume for each desired position (Tech Lead, Architect, …) or for each job
application, with releases, history and AI help. It is for any job seeker, at launch in the EU, the UK, the US and
Canada.

## Core Value

One library, many resumes: a person keeps their experience once and gets a tailored resume per position or per job
in minutes, with no copy-paste and no drift between copies.

## Business Context

- **Customer**: Any job seeker in the EU, the UK, the US and Canada, paying for their own account.
- **Revenue model**: Paid levels. The owner's starting idea is a free level, a cheap paid level for composing
  resumes without AI (bought once, or as a subscription), and a level with AI under fair-use limits, with no
  credits shown. The model is worked out when the plans phase is discussed.
- **Success metric**: Not set yet. It is defined together with the pricing decision.
- **Strategy notes**: `.planning/research/PRICING.md` (competitor prices, three pricing options, AI unit cost).

## Requirements

### Validated

<!-- Inferred from the foundation that is already in this repository (merged 2026-12-24). -->

- ✓ Backend skeleton: one .NET 10 solution with a single ASP.NET Core host, an HTTP layer and a contract project;
  `GET /health` answers — existing
- ✓ Backend code rules enforced by the build and the architecture tests: analyzers, banned APIs, the layer graph
  and the dependency rules — existing
- ✓ Backend behaviour is tested by integration tests that run the real host in process, with a coverage gate —
  existing
- ✓ Frontend skeleton: a React single-page app (TypeScript, Vite, TanStack Router and Query, a client generated
  from an OpenAPI contract, mocked API in development) with one sample screen on a fake contract — existing
- ✓ Frontend code rules enforced by `pnpm check`: lint rules, the rule matrix, component tests with a coverage
  gate, browser tests on three engines — existing
- ✓ CI workflows for the backend and the frontend — existing
- ✓ Docs index tree from the root `AGENTS.md`, checked by tests, and the git workflow (feature branch, pull
  request, the owner merges) — existing

### Active

<!-- The scope of v1, as hypotheses until shipped and validated. REQUIREMENTS.md holds each requirement with its
     ID; this list is the summary by group. -->

**Accounts**

- [ ] Sign-up and sign-in built into the product: e-mail and password with verification and password reset, and
      sign-in with Google
- [ ] Each user's data is private to that user
- [ ] Terms and privacy policy accepted at sign-up; account data export and account deletion

**Experience library**

- [ ] A user keeps their experience once: profile and contacts, an optional photo and personal fields, summaries,
      jobs with roles and bullets, skills in groups, education, spoken languages, projects, certifications and a
      custom section
- [ ] Every item has a stable identity, so a resume refers to an item and never copies it
- [ ] Advanced, opt-in: reusable fragments of bullets, and a computed value for the total years of experience

**Resumes**

- [ ] A resume is a selection from the library: the user ticks, reorders and rewords items for that resume, and the
      library is not changed
- [ ] A resume can be linked to a saved job posting
- [ ] A resume can be derived from another resume: it holds only its differences and receives the parent's later
      changes, also after it was released; it can be detached, and a resume can be copied
- [ ] A user is told when the library text under a per-resume rewording has changed
- [ ] A resume has a market (paper size, date format, "CV" or "resume", photo and personal fields) and a language
      (English or Spanish)
- [ ] One switch gives an anonymized variant, with placeholders for the name and the contacts

**Constructor UI**

- [ ] A composer shows the content of a resume beside a live preview that is the file the download gives
- [ ] One built-in template, a classic one-column layout, with settings: font, colors, spacing and section order
- [ ] The default UI is simple; advanced features appear only when the user switches them on

**Outputs**

- [ ] PDF with extractable text, and an ATS-first DOCX: real heading styles, no tables and no text boxes

**Versioning**

- [ ] A release is made by the user and is a frozen copy of a resume with its built files; it can be opened and
      downloaded again exactly as it was
- [ ] A release has a version `major.minor.patch` and an optional name
- [ ] A user can compare two resumes or two releases at content level
- [ ] Every change to the library and to a resume is recorded, can be looked at and can be undone

**Applications**

- [ ] A user saves job postings, and logs which release went to which application on which date

**Quality checks**

- [ ] Spelling, content lint, a page limit and an ATS text-extraction check on the built files

**AI**

- [ ] From a job posting the AI drafts a resume from the user's library, with a match score and the keywords of
      the posting that the resume does not cover
- [ ] For a target position the AI builds a general resume from the library
- [ ] The AI reviews the wording of bullets and summaries
- [ ] Every AI change is a proposal the user accepts or rejects
- [ ] New content the AI suggests is marked unconfirmed, and a resume with unconfirmed content cannot be released
      or downloaded as a final file
- [ ] A notice and an agreement before the first AI use; fair-use limits, with no credits shown

**Plans and payments**

- [ ] Plans, prices and limits are visible before work starts, and reaching a limit deletes nothing
- [ ] Levels, limits, prices and fair-use limits are configuration, and a level can be bought once or renew
- [ ] A payment emulation stands in for the payment provider first: the user clicks pay, is redirected, and the
      payment succeeds by itself
- [ ] A real payment provider for the EU, the UK, the US and Canada
- [ ] The operator sees which limits users reach, how far they get in the checkout, and the AI usage and cost per
      user

**Languages**

- [ ] The interface is in English and Spanish at launch, and a language is added with translation files only

**Running it**

- [ ] The whole project starts with one docker-compose command, runs on any host that runs Docker, and has
      documented backup and restore

### Out of Scope

**Not in v1, planned for a later version** (REQUIREMENTS.md lists them as v2):

- AI import of an uploaded resume, and the AI interview — the AI features of v1 are tailoring, the target position
  and wording review
- Cover letters — a second document type; after the resume flow is live
- Tags, alternative wordings and rule-based selection, with years of experience per tag — v1 ships the simple
  model plus fragments and one computed value
- Library content in more than one language — v1 has one language per resume; the schema keeps the language slot
- More templates and a two-column layout — v1 has one classic one-column template
- More section kinds (volunteering, awards, publications, courses) — the custom section covers them in v1
- An importer for the library of the owner's CLI tool
- Accessibility to WCAG 2.1 AA, pages that work on a phone, saving while typing with a visible state, and a trash
  with restore — the owner placed all four after v1

**Not planned:**

- A free canvas designer (place and size anything anywhere) — it cannot guarantee an ATS-first DOCX and clean text
  extraction; the designer is settings on templates
- A block layout editor and templates made by users — not chosen; the designer is settings on built-in templates
- A full application pipeline (statuses, notes, contacts, reminders, a board) — the tracker stays a basic log
- LinkedIn import — not chosen
- A public share link of a resume, and plain-text or Markdown outputs — not chosen during questioning
- AI credits shown to the user — the owner wants fair-use limits
- A trial that turns paid by itself, and a paywall that appears only at download — the market's worst complaints
- A browser extension for job postings, auto-apply, a job board and native mobile apps — another product, or high
  cost for little gain
- Reusing the code of the CLI tool — the concepts carry over and are built again in C# and React; no Python runs in
  the product
- Sign-in through a cloud provider's identity service — the product must run on any host

## Context

- **Where the idea comes from.** The owner already uses "CV Constructor", their own private "CV as code" tool: a
  Python command line with Typst templates, YAML files in a git repository, for one person. Its local checkout is
  at `D:\Work\Personal\CV_Resume_constructor`; its `tool/docs/` folder describes the model in detail. This product
  brings that model to the web for many users, with a UI in place of YAML files and git.
- **Concepts that carry over from the CLI tool**, with the names it uses:
  - *Library*: modules of the kinds profile, summary, job (company, roles, bullets), fragment, skills, education
    and language; every item has a full ID; tags come from a declared vocabulary.
  - *Composition*: the content of one CV. It lists modules and filters their items (`tags`, `exclude_tags`, `only`,
    `drop`, `pin`, `max`); untagged items are shown by default and tagged ones only when selected. It can reword
    an item for one CV (an override that records the wording it was written against, so a stale override is
    detected), pick alternative wordings (`prefer`), and build on one parent composition (`extends`, any depth,
    documented merge rules).
  - *Anonymized CV*: the name and the contacts are replaced by built-in placeholders before anything is rendered.
  - *Computed values*: `{{years.<tag>}}` is filled from the dates of the roles.
  - *Manifest*: composition + template + paper size for a release.
  - *Release*: a frozen, rebuildable copy of a CV with a version (`major.minor.patch`), an optional code name, a
    report of what was included and why, and a changelog against the previous release.
  - *Checks*: spelling, content lint, page limit, ATS text extraction, and a facts check that lists every changed
    date, company, title and number.
  - *Tracker*: saved job postings, and a log of which release went to which application.
  - *AI helper*: tailoring to a posting, keyword gap report, phrasing review, experience interview and tag
    suggestions, under rules that keep the AI from changing facts or inventing numbers.
- **What changes for the web.** Many users in place of one. A UI in place of YAML and an editor. A database in
  place of files in git, so edit history, undo and releases are product features. The AI rule is relaxed from
  "never suggests a number" to "may suggest, clearly marked, and blocked from export until confirmed". A derived
  resume may hide what it inherits, which the CLI tool does not allow.
- **What is already in this repository.** The foundation only: the backend answers `GET /health`, and the frontend
  shows one sample screen on a fake contract. The sample screen, the fake contract and the design tokens are
  placeholders until the first real feature. The backend layers Application, Domain, DAL and Integration are
  created by the first feature that needs them. The conventions come from two other repositories of the owner,
  KingdomZombies and LangProj (decision record 0001 in `docs/architecture/decisions/`).
- **Markets.** EU and UK: GDPR, VAT, A4 paper. US and Canada: US Letter paper, US resume conventions, sales tax.
- **Research.** `.planning/research/` holds six files (stack, features, architecture, pitfalls, browser or
  server, market and pricing) and `SUMMARY.md`, which lists where they disagree. In short: no product read has a resume that follows
  a parent, a frozen copy of what was sent, a content compare, or an enforced block on unconfirmed AI content;
  half of the market exports no DOCX; the market's worst complaints are about billing.
- **Lessons from the CLI tool worth keeping.** ATS parsers read a Word file with real heading styles more reliably
  than some PDFs, so DOCX is a first-class output. A release must hold everything needed to give its files again.
- **Open questions, each settled when its phase is discussed.**
  - The pricing model and the prices; the starting free level is the one `PRICING.md` proposes (the whole
    library, 3 resumes, clean PDF, 3 releases, 7 days of history, a small one-time AI allowance).
  - The payment provider (a merchant of record is recommended) and the country the business is established in.
  - The AI provider and the model tier of each AI feature, after the real cost per action is measured.
  - The Spanish variant (Spain or Latin America) and the words on screen for library, release and derived resume.
  - Whether a stale rewording blocks a release or only warns, and whether editing unconfirmed text by hand
    confirms it (research recommends: warns; does not confirm).
  - How long history is kept per level, the minimum age in the terms, and whether anything works before sign-up.
  - Points that need a lawyer or an accountant before launch: the lawful basis for sensitive data in resumes,
    withdrawal rights, price display, US state taxes, and the transparency duties for AI.

## Constraints

- **Tech stack**: .NET 10 backend and a React single-page app — already in the repository, with code rules that
  the build and the checks enforce.
- **Database**: PostgreSQL in the shipped product — the owner's choice. Until the Docker phases the product
  runs on SQLite through Entity Framework Core, because the development machine has no Docker; data access uses
  nothing that only one database has, so the move is a provider switch.
- **Cache**: Redis only if a cache is needed — no component without a need.
- **Deployment**: Docker images, and one docker-compose file that runs the whole project — the host must not
  matter.
- **Sign-in**: Built into the product — so it works on any cloud provider.
- **No Python at run time**: The model of the CLI tool is built again, its rules in TypeScript in the web app
  and its storage in C# — one stack to run and maintain.
- **ATS**: The DOCX uses real Word styles and no tables or text boxes, and the designer changes only template
  settings — so every output stays readable by applicant tracking systems.
- **Where the work runs**: The browser does all it can: it builds a resume from the library, draws the preview,
  builds the PDF and the DOCX, and runs the checks and the compare. The server stores data and files, calls the
  AI, takes payments, and enforces only what it can see in the stored data — the owner's choice, to keep the
  server load low. The rules of the model are written once, in the browser.
- **AI honesty**: Content the AI suggests that the user has not confirmed is blocked from release and export by
  the app, and the server refuses a release whose stored content still holds it — a resume must not state
  something its owner did not approve. A user who changes the code in their own browser can get around a block
  that runs there; this is accepted with the choice above.
- **Privacy**: Resume data is personal data — EU and UK rules apply from launch.
- **Languages**: English and Spanish interface at launch, all texts in translation files — more languages follow.
- **Scope of v1**: A public launch with payments — strangers can sign up, build resumes, use the AI and pay.
- **Build order**: The main features, then the AI features, then the plans with a payment emulation, then the
  real payment provider, and last PostgreSQL, the container images, the docker-compose run and the run on a
  Docker host — the owner's order; the pricing model is tested with the emulation before a payment service is
  connected.
- **Repository rules**: Every change goes through a feature branch and a pull request that the owner merges; rules
  are enforced by tools; docs are tool-neutral; writing says "versions" (v1, v2, …).

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| The audience is any job seeker, not only tech professionals | A broad market | — Pending |
| The model of the CLI tool carries over, built again in C# and React | The model is proven in the owner's own use; one stack for the product | — Pending |
| Simple by default (tick, reorder, reword); advanced features are opt-in | A non-technical user must understand the product, and the power must not be lost | — Pending |
| A derived resume follows its parent, also after a release; a release is the frozen copy; "detach" stops it | Improve a position resume once and every job resume built on it gets the change. Revised during scoping from "until it is released" | — Pending |
| Versioning means releases with numbers and names, compare, and edit history with undo, all in v1 | All four were asked for, and the owner kept them in v1 | — Pending |
| A release is made by an explicit action and numbered `major.minor.patch` with an optional name | As in the CLI tool | — Pending |
| The constructor is a content composer with live preview plus settings on built-in templates | Structured settings keep the output ATS-safe; a free canvas does not | — Pending |
| v1 has one built-in template, a classic one-column layout; more templates and two columns come later | Each template multiplies the test work | — Pending |
| The AI may suggest new content, marked unconfirmed and blocked from export until confirmed | More helpful than a strict "never suggest", and still no unapproved claim leaves the product | — Pending |
| AI in v1 is tailoring with a match score, a resume for a target position and wording review; import and the interview come later | The owner's scope for v1. Revised during scoping from "all four" | — Pending |
| Outputs are PDF and ATS-first DOCX, with an anonymized variant | What the owner sends today | — Pending |
| The tracker is a basic log | It records what was sent; a pipeline is another product | — Pending |
| The library has the six kinds of the CLI tool plus projects, certifications and a custom section | "Any job seeker" needs more than the six, and the custom section covers the rest | — Pending |
| Photo and personal fields are in v1, off by default and set by the market of a resume | Usual on CVs in Spain and other EU markets | — Pending |
| Advanced features in v1 are fragments and a computed value; tags, alternative wordings and rules come later | The owner's scope for v1 | — Pending |
| Interface in English and Spanish at launch, built translatable; one language per resume in v1 | The markets at launch. Multilingual library content comes later; the schema keeps the language slot | — Pending |
| Sign-in is built in: e-mail and password, and Google | Works on any host; adding Google after launch would need account-linking rules | — Pending |
| Accessibility to WCAG 2.1 AA, phone pages, saving while typing and a trash come after v1 | The owner's choice, to keep v1 smaller | — Pending |
| Cover letters and the importer for the CLI library come after v1 | The owner's choice | — Pending |
| Markets at launch are the EU, the UK, the US and Canada | They set the payment provider, the taxes and the privacy rules | — Pending |
| v1 is a public launch with payments | The product must earn money from its first public version | — Pending |
| The build order is main features, AI features, plans with a payment emulation, the real payment provider | The owner's order; the pricing model is tested before a payment service is connected | — Pending |
| The pricing model is worked out at the plans phase; the starting idea is a free level, a paid level without AI and a level with AI under fair use | The owner wants to brainstorm it with the research in hand | — Pending |
| The free level starts from the one the pricing research proposes, and every limit is configuration | The emulation is there to change the numbers and watch what users do | — Pending |
| PostgreSQL; Redis only if needed; Docker with docker-compose | The product must run on any host | — Pending |
| The product is built on SQLite through Entity Framework Core and moves to PostgreSQL in the Docker phase | The owner's choice: the development machine has no Docker. Differences between the two databases and the PostgreSQL-only isolation layer are met late | — Pending |
| Docker, docker-compose and the production run are built in the last phases, after the real payment provider | The owner's choice. Until then the product runs locally without Docker; a hosted run and backups exist only at the end | — Pending |
| The browser does all it can (resolve, preview, PDF, DOCX, checks, compare); the server stores, calls the AI, takes payments and enforces what it can see | The owner's choice after the research in `CLIENT-SIDE.md`, to keep server load low. The research recommended keeping file building and the rules on the server; the owner accepts that paid outputs and the block on unconfirmed AI content built in the browser cannot be fully enforced | — Pending |
| The AI provider and the payment provider are chosen when their phases are discussed | Research recommends a provider-neutral port for each | — Pending |
| Codebase mapping was skipped at initialization | The foundation is one day old and its docs tree is kept accurate by tests | — Pending |
| A fifth research file covers market and pricing | The owner asked for market research and pricing suggestions | — Pending |

## Evolution

This document evolves at phase transitions and milestone boundaries.

**After each phase transition** (via `/gsd-transition`):
1. Requirements invalidated? → Move to Out of Scope with reason
2. Requirements validated? → Move to Validated with phase reference
3. New requirements emerged? → Add to Active
4. Decisions to log? → Add to Key Decisions
5. "What This Is" still accurate? → Update if drifted

**After each milestone** (via `/gsd-complete-milestone`):
1. Full review of all sections
2. Core Value check — still the right priority?
3. Audit Out of Scope — reasons still valid?
4. Update Context with current state

---
*Last updated: 2026-12-30 after the decision on where the work runs*
