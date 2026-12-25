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
- **Revenue model**: Paid plans. AI features are paid. The pricing model (subscription, AI allowance, credits) and
  what else sits behind the paywall are decided after market research.
- **Success metric**: Not set yet. It is defined together with the pricing decision.
- **Strategy notes**: None yet.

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

<!-- Hypotheses until shipped and validated. Versions are assigned in REQUIREMENTS.md. -->

**Accounts**

- [ ] A person can sign up and sign in with a sign-in that is built into the product and needs no cloud identity
      service
- [ ] Each user's library, resumes, releases and job postings are private to that user
- [ ] A user can export and delete their account data (EU and UK privacy rules)

**Experience library**

- [ ] A user keeps their experience once: profile and contacts, summaries, jobs with roles and bullets, skills in
      groups, education and spoken languages
- [ ] Every item has a stable identity, so a resume refers to an item and never copies it
- [ ] Advanced, opt-in: tags on items, alternative wordings of a bullet or summary, reusable fragments of bullets,
      and computed values such as years of experience
- [ ] One library can hold its content in more than one language

**Resumes**

- [ ] A resume is a selection from the library: the user ticks, reorders and rewords items for that resume, and the
      library is not changed
- [ ] A user can make a resume for a desired position and a resume for one job application, linked to a saved job
      posting
- [ ] A resume can be derived from another resume and follows its parent: a change to the parent reaches it until
      it is released
- [ ] A user is told when the library text under a per-resume rewording has changed
- [ ] Advanced, opt-in: selection by rules (tags, exclusions, limits, pinned items) instead of ticking each item
- [ ] One switch gives an anonymized variant, with placeholders for the name and the contacts

**Constructor UI**

- [ ] A composer shows the content of a resume beside a live preview of the rendered resume
- [ ] A user picks a built-in template and changes its settings: fonts, colors, spacing, section order and one or
      two columns
- [ ] The default UI is simple; advanced features appear only when the user switches them on

**Outputs**

- [ ] A resume is built as a PDF
- [ ] A resume is built as an ATS-first DOCX: real heading styles, no tables and no text boxes
- [ ] Paper size (A4, US Letter) and date format fit the market of the resume

**Versioning**

- [ ] A release is a frozen copy of a resume as it was sent; it can be opened and downloaded again exactly as it
      was, however the library changes later
- [ ] A release has a version number and an optional name
- [ ] A user can compare two resumes or two releases at content level: items added, dropped and reworded
- [ ] Every change to the library and to a resume is recorded, can be looked at and can be undone

**AI**

- [ ] From a job posting (pasted text or a link) the AI drafts a resume from the user's library, with the keywords
      of the posting that the resume does not cover
- [ ] For a target position the AI selects and orders the library items that fit it into a general resume
- [ ] The AI reviews the wording of bullets and summaries and proposes clearer wording
- [ ] The AI fills the library: it imports an uploaded resume (PDF or DOCX) into library entries, and interviews
      the user about experience that is missing
- [ ] Every AI change is a proposal the user accepts or rejects
- [ ] New content the AI suggests (a metric, a skill) is marked unconfirmed, and a resume with unconfirmed content
      cannot be released or exported until the user confirms or removes it
- [ ] A match score shows how well a resume covers a posting's keywords and requirements

**Quality checks**

- [ ] Spelling, content lint (date gaps and overlaps, long bullets, duplicate bullets), a page limit and an ATS
      text-extraction check on the built files

**Applications**

- [ ] A user saves job postings, and logs which release went to which application on which date

**Cover letters**

- [ ] A user writes a cover letter per application, built with the styling of the resume's template, with AI
      drafting

**Plans and payments**

- [ ] The product has plans, limits and a paywall, and takes payments from customers in the EU, the UK, the US and
      Canada
- [ ] Before a real payment provider is connected, a payment emulation stands in for it: the user clicks pay, is
      redirected, and the payment succeeds by itself, so plans, limits and the paywall are tested without a payment
      service
- [ ] AI features are available on paid terms only, apart from what a free trial allows
- [ ] The operator can see AI usage and its cost per user (needed to price AI; an assumption, not stated by the
      owner)

**Languages**

- [ ] The interface is in English and Spanish at launch
- [ ] Every interface text and every template label comes from translation files, so a language is added without a
      code change

**Running it**

- [ ] The whole project starts with one docker-compose command
- [ ] The product runs on any host that runs Docker and depends on no service of one cloud provider

### Out of Scope

- A free canvas designer (place and size anything anywhere) — it cannot guarantee an ATS-first DOCX and clean text
  extraction; the designer is settings on templates
- A block layout editor and templates made by users — not chosen; the designer is settings on built-in templates
- A full application pipeline (statuses, notes, contacts, reminders, a board) — the tracker stays a basic log
- LinkedIn import — not chosen; an uploaded PDF or DOCX and the AI interview fill the library
- A public share link of a resume, and plain-text or Markdown outputs — not chosen during questioning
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
  "never suggests a number" to "may suggest, clearly marked, and blocked from export until confirmed".
- **What is already in this repository.** The foundation only: the backend answers `GET /health`, and the frontend
  shows one sample screen on a fake contract. The sample screen, the fake contract and the design tokens are
  placeholders until the first real feature. The backend layers Application, Domain, DAL and Integration are
  created by the first feature that needs them. The conventions come from two other repositories of the owner,
  KingdomZombies and LangProj (decision record 0001 in `docs/architecture/decisions/`).
- **Markets.** EU and UK: GDPR, VAT, A4 paper. US and Canada: US Letter paper, US resume conventions, sales tax.
- **Lessons from the CLI tool worth keeping.** ATS parsers read a Word file with real heading styles more reliably
  than some PDFs, so DOCX is a first-class output. A two-column PDF is an ATS risk, so the DOCX stays single-flow.
  A release must hold everything needed to build its files again.
- **Open questions for research.**
  - The pricing model, and what is paid besides AI.
  - The AI provider, and how AI cost per user is limited.
  - The payment provider for the EU, the UK, the US and Canada, including tax handling.
  - How PDF and DOCX are rendered from .NET inside Docker, with a live preview in the browser.
  - How library content in several languages is modelled.
  - Sign-in details: e-mail verification, password reset, and whether sign-in with Google or others is offered.
  - Whether the owner's existing CLI library gets an importer.

## Constraints

- **Tech stack**: .NET 10 backend and a React single-page app — already in the repository, with code rules that
  the build and the checks enforce.
- **Database**: PostgreSQL — the owner's choice.
- **Cache**: Redis only if a cache is needed — no component without a need.
- **Deployment**: Docker images, and one docker-compose file that runs the whole project — the host must not
  matter.
- **Sign-in**: Built into the product — so it works on any cloud provider.
- **No Python at run time**: The model of the CLI tool is built again in C# and React — one stack to run and
  maintain.
- **ATS**: The DOCX uses real Word styles and no tables or text boxes, and the designer changes only template
  settings — so every output stays readable by applicant tracking systems.
- **AI honesty**: Content the AI suggests that the user has not confirmed can never be released or exported — a
  resume must not state something its owner did not approve.
- **Privacy**: Resume data is personal data — EU and UK rules apply from launch.
- **Languages**: English and Spanish interface at launch, all texts in translation files — more languages follow.
- **Scope of v1**: A public launch with payments — strangers can sign up, build resumes, use the AI and pay.
- **Order of payments**: A payment emulation comes first and the real payment provider in the last phases — the
  owner tests the pricing model before a payment service is connected.
- **Repository rules**: Every change goes through a feature branch and a pull request that the owner merges; rules
  are enforced by tools; docs are tool-neutral; writing says "versions" (v1, v2, …).

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| The audience is any job seeker, not only tech professionals | A broad market | — Pending |
| The model of the CLI tool carries over, built again in C# and React | The model is proven in the owner's own use; one stack for the product | — Pending |
| Simple by default (tick, reorder, reword); tags, alternative wordings and rule-based selection are opt-in | A non-technical user must understand the product, and the power must not be lost | — Pending |
| A derived resume follows its parent until it is released | Improve a position resume once and every job resume built on it gets the change | — Pending |
| Versioning means releases with numbers and names, compare, and edit history with undo | All four were asked for | — Pending |
| The constructor is a content composer with live preview plus settings on built-in templates | Structured settings keep the output ATS-safe; a free canvas does not | — Pending |
| The AI may suggest new content, marked unconfirmed and blocked from export until confirmed | More helpful than a strict "never suggest", and still no unapproved claim leaves the product | — Pending |
| AI covers tailoring to a posting, a resume for a target position, wording review and filling the library | All four were asked for | — Pending |
| Outputs are PDF and ATS-first DOCX, with an anonymized variant | What the owner sends today | — Pending |
| The tracker is a basic log | It records what was sent; a pipeline is another product | — Pending |
| Interface in English and Spanish at launch, built translatable; resumes in more than one language | The markets at launch and after it | — Pending |
| Markets at launch are the EU, the UK, the US and Canada | They set the payment provider, the taxes and the privacy rules | — Pending |
| v1 is a public launch with payments | The product must earn money from its first public version | — Pending |
| The pricing model and the paywall are decided after market research; AI is paid | The owner is not sure yet and asked for research and suggestions | — Pending |
| A payment emulation (click, redirect, automatic success) comes before the real payment provider, which is connected in the last phases | The owner wants to test plans, limits and the paywall without a payment service | — Pending |
| PostgreSQL; Redis only if needed; Docker with docker-compose; built-in sign-in | The product must run on any host | — Pending |
| The AI provider and the payment provider come from research | Not decided | — Pending |
| Codebase mapping was skipped at initialization | The foundation is one day old and its docs tree is kept accurate by tests | — Pending |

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
*Last updated: 2026-12-25 after initialization*
