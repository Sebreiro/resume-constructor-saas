---
gsd_state_version: "1.0"
current_phase: 6
current_phase_name: Resume selection
status: planning
stopped_at: Phase 5 complete, ready to plan Phase 6
last_updated: "2027-01-02T10:25:54.725Z"
last_activity: 2027-01-02
last_activity_desc: Phase 5 complete, transitioned to Phase 6
state_head: 915ead77dabec7c2082be630766258ec2e406993
progress:
  total_phases: 34
  completed_phases: 5
  total_plans: 122
  completed_plans: 122
  percent: 15
---

# Project State

## Project Reference

See: .planning/PROJECT.md (updated 2026-12-30)

**Core value:** One library, many resumes: a person keeps their experience once and gets a tailored resume per position or per job in minutes, with no copy-paste and no drift between copies.
**Current focus:** Phase 6 — Resume selection

## Current Position

Phase: 6 — Resume selection
Plan: Not started
Status: Ready to plan
Last activity: 2027-01-02 — Phase 5 complete, transitioned to Phase 6

Progress: [██░░░░░░░░] 15%

## Performance Metrics

**Velocity:**
- Total plans completed: 122
- Average duration: - min
- Total execution time: 0.0 hours

**By Phase:**

| Phase | Plans | Total | Avg/Plan |
|-------|-------|-------|----------|
| 1 | 15 | - | - |
| 2 | 35 | - | - |
| 3 | 25 | - | - |
| 4 | 24 | - | - |
| 5 | 23 | - | - |

**Recent Trend:**
- Last 5 plans: -
- Trend: -

*Updated after each plan completion*

## Accumulated Context

### Decisions

Decisions are logged in PROJECT.md Key Decisions table.
Recent decisions affecting current work:

- [Roadmap]: Build order is main features (Phases 1-20), AI (21-25), plans with a payment emulation (26-30), the real payment provider (31-32), then PostgreSQL and Docker (33-34).
- [Roadmap]: Docker, compose and the production run come last, by the owner's choice: PostgreSQL, the containers and the one-command run in Phase 33, the production host and backups in Phase 34. Phases 1 to 32 are built and proved on a local run without Docker: the backend and the web app run directly, with the data in a SQLite database file. Where PROJECT.md says the whole project starts with docker-compose, that holds from Phase 33 on.
- [Roadmap]: SQLite through EF Core until the Docker phases; PostgreSQL arrives with Docker, by the owner's choice; the development machine has no Docker. In Phases 1 to 32 data access goes through EF Core only and uses nothing that only one database has, so the move in Phase 33 is a provider switch and a new set of migrations. It is a schema move, not a data move: there is no user data before the launch. The move is the first step of Phase 33, not a phase of its own. After Phase 33 no SQLite is left, and PostgreSQL is the only data store of the shipped product (OPS-02, Phase 34).
- [Roadmap]: Per-user isolation in Phases 4 to 32 is the owner column, the EF Core query filters and the two-user tests. Row-level security is added in Phase 33 and proved by the two-user tests with the query filters switched off.
- [Roadmap]: The browser does all it can (`CLIENT-SIDE.md`, Option C): one resolver in TypeScript, the preview, the PDF, the DOCX, the checks and the compare. The server stores, calls the AI, takes payments and enforces only what it sees in the stored data. There is no resolver in C#; where PROJECT.md ("built again in C#") or an older research file says otherwise, this holds. A release (Phase 14) is built in the browser and uploaded; the server stores it with a hash and never changes it.
- [Roadmap]: Translation files from Phase 1; per-user isolation and the change log from Phase 4; the first PDF phase is Phase 7, straight after the resolver (Phase 6) and before rewording (8) and derived resumes (9), so the risks of Typst in the browser are met first; levels, limits and prices are configuration, settled when Phase 26 is discussed.

- [Run]: On 2026-12-30 the owner started an autonomous run of Phases 1 to 25: the main features and the AI features. The run leaves out the plan and payment phases (26 to 32) and the PostgreSQL and Docker phases (33 and 34).
- [Run]: No question is asked during the run. A decision the owner would normally take is made with the safest default and recorded in the phase's CONTEXT.md. When it is hard to reverse, or needs something only the owner has (an account, a key, a legal text), it is also listed in `.planning/QUESTIONS.md` with what was assumed meanwhile. A decision that can wait moves to a later phase.
- [Run]: Tests. While a phase is built, run only the tests of what changed, never the full suite. The full test suite runs once, at the end of the phase. After a fix, run again only the tests that failed.
- [Run]: One branch and one pull request per phase: `feature/NN-<short-name>`, opened as a draft with the first commit, marked ready when the phase is finished and CI is green, then merged, by the owner's instruction for this run. Commits carry the plan id (`feat(01-02): …`) or the phase number (`docs(01): …`).
- [Run]: The plans of one wave are built in parallel, each in its own git worktree (`workflow.use_worktrees` is `true` in `.planning/config.json`), by the owner's instruction of 2026-12-30. When that causes problems (a worktree that cannot be removed on Windows, clashing ports, failed merges), the run sets it to `false`, builds the plans one at a time on the phase branch, and records what happened here.

### Pending Todos

None yet.

### Blockers/Concerns

- [Phase 1]: The backend's accepted record 0002 and its testing doc say that the integration tests start PostgreSQL in a container, "never a shared server and never an in-memory substitute", and that this needs Docker. With SQLite first the tests run on SQLite. Whoever does Phase 1 writes a new decision record that replaces that part of record 0002 and brings the testing doc in line with it. The record also says how each test run gets a clean SQLite database, and that the tests move to PostgreSQL in Phase 33.
- [Phases 1-32]: The differences between SQLite and PostgreSQL are found late, in Phase 33, after every feature is built: text comparison and case, date and time types, decimal numbers, concurrency and locking, transactions under load. The rule "nothing that only one database has" lowers this risk and does not remove it. Open: CI runs on Linux and has Docker, so it could run the test suite on PostgreSQL before Phase 33 as an early warning; this is not planned, because the owner placed the move in Phase 33.
- [Phases 1-32]: SQLite allows one writer at a time, which hides concurrency bugs: two saves of one item, a payment event that arrives twice, two requests at a limit, two workers on one job. Phase 33 adds these tests on PostgreSQL. The retry of a beaten library save (`LibraryStore`) knows the conflicts as SQLite reports them: on PostgreSQL two saves that wait for each other end with another exception, and the read of a library in several statements can mix two moments (review of Phase 4, I-07).
- [Phases 4-32]: Row-level security is absent until Phase 33. Until then one missed query filter shows another user's data, and only the two-user tests and the check on owner columns and query filters stand against it. A host set up by hand before Phase 33 would run on SQLite with this one layer. The research advised to add row-level security with the first table; adding it to every table at once in Phase 33 is part of the price.
- [Phase 2]: The terms and the privacy policy need a lawyer before the public launch; the minimum age is not set. Where the sign-in code sits in the layer graph needs a decision record. With no compose run, decide how e-mail is caught on the local run. If e-mails go through a stored job queue, it must work on both databases, with no row locks of PostgreSQL.
- [Phase 3]: The owner creates the Google OAuth client; the account-linking rule is settled in the discussion.
- [Phase 4]: How the change log is captured is decided before the first write. Isolation here is the owner column, the EF Core query filters and the two-user tests, with a check that no stored kind of user data lacks them. The spike on row-level security moves to Phase 33.
- [Phase 7]: Run the Typst WebAssembly spike before this phase is planned. It needs only a fixture resume, so it can run right after Phase 1. It must pass on Chromium, Firefox and WebKit, inside the security policy and the size limit; if it fails, the owner decides again where the files are built.
- [Phase 7]: The browser build of Typst (typst.ts 0.8.0-rc4) is a release candidate of a fork from one maintainer. Every PDF depends on it, and the server has no fallback. Open: pin it, wait for a stable release, or build a module from upstream Typst. The policy exception for WebAssembly: the compiler needs `unsafe-eval`. Allow it for the worker file only, or carry the small patch. The repository has no page security policy yet.
- [Phase 7]: About 9 MB compressed on the first load of the composer; the owner sets the size limit. WebKit and phones are not tested, and a browser that cannot run the compiler gets no preview and no files. Check that each font licence allows serving the font to browsers.
- [Phase 9]: The merge rules need a written specification with examples the owner agrees to.
- [Phase 10]: The JavaScript DOCX writer has no validator: decide how "opens with no repair message" is tested.
- [Phase 12]: The Spanish variant (Spain or Latin America) and the words on screen are not chosen.
- [Phase 14]: Open: does a stale rewording block a release or only warn. Built files live in the database, as plain bytes through EF Core: in SQLite until Phase 33, in PostgreSQL after it. The server cannot tell that an uploaded file matches its frozen content.
- [Phase 16]: Undo rules and conflicts are product design; how long history is kept is not set.
- [Phase 16]: The size of the history of one account has to be bounded there, by size and not only by age. The limit of Phase 4 counts changes (600 in ten minutes) and not what they store: an order writes the whole state of every moved item before and after, so reversing a list of 200 greatest bullets stores about 1.6 MB a call and about 1 GB in ten minutes (calculated in the review of the routes of Phase 4, not measured). Nobody but the developers can reach the product before the production host of Phase 34.
- [Phase 18]: The ATS check runs on files the server never saw. The JavaScript spelling library is not full Hunspell and is not maintained: test it on Spanish.
- [Phase 21]: The AI provider and the model tier are not chosen; measure the real cost per action here. Decide how the AI gets its text: sent by the browser, or read from the stored data.
- [Phase 22]: Limits and blocks that run in the browser (the final download here, paid outputs in Phase 27) are not enforced against a changed client; the owner accepts this. Decide how the server sees unconfirmed content in a release without a resolver.
- [Phase 26]: The pricing model, the prices and the success metric are not set.
- [Phase 28]: The states the emulation models depend on the pricing model. A pricing test with outside users on the emulation needs a host: it can happen only after Phase 34, or on a host set up by hand.
- [Phase 31]: The payment provider and the country of the business are not chosen; apply early. Tax and withdrawal rules need a professional. On the local run the provider's events need its forwarding tool or a tunnel. A provider may ask for a live site before it allows live payments, and that site exists only after Phase 34.
- [Phase 33]: The migrations are made twice: for SQLite in Phases 1 to 32, and from the start for PostgreSQL in Phase 33. From Phase 33 on CI must run the tests on PostgreSQL. Phase 33 needs Docker on the machine that does it, and the development machine has none today: the owner installs it before this phase, or names another machine. After Phase 33 a run with no Docker ends, because SQLite leaves the product. Row-level security with EF Core (the user set for one transaction, the roles, pooled connections) is a community pattern: prove it with a short spike at the start of Phase 33. Phase 33 is the largest phase (the move to PostgreSQL, then the containers); it can be split in two when it is planned.
- [Phases 33-34]: Docker and PostgreSQL come last, so there is no hosted run and no backup until then: nothing is shown to outside users, and data on a host set up by hand has no documented backup. Container problems are found late, after every feature is built: fonts and other static files, file paths, how the web server sends files (compression, cache, the security policy) and Linux-only behaviour; CI already runs the checks on Linux, which catches part of this. HTTPS, real e-mail sending, Google sign-in on the real address and the first payment with real money are proved only in Phase 34.

## Deferred Items

Items acknowledged and deferred at milestone close, most recent first:

| Category | Item | Status | Deferred At | Milestone |
|----------|------|--------|-------------|-----------|
| *(none)* | | | | |

## Session Continuity

Last session: 2026-12-30 01:26
Stopped at: Phase 5 complete, ready to plan Phase 6
Resume file: None
