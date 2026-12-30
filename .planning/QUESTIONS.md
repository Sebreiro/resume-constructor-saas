# Questions for the owner

The autonomous run of Phases 1 to 25 asks no question while it works. This file is the list the owner reads
afterwards. Each entry says what had to be decided, what the run assumed meanwhile, and what changes if the
owner decides otherwise. An entry stays open until the owner answers it.

How to read an entry:

- **Kind** is `decision` (the owner may want another answer), `input` (something only the owner has: an
  account, a key, a legal text) or `check` (a result that only a person can confirm).
- **Assumed** is what the phase was built with. The reason is in the phase's `CONTEXT.md`.
- **Cost of change** says how much work another answer means: `small` (configuration or one place in the
  code), `medium` (several places), `large` (stored data or a public contract changes).

## Open

| # | Phase | Kind | Question | Assumed meanwhile | Cost of change |
|---|-------|------|----------|-------------------|----------------|
| 1 | 1 | decision | Are the backend's routes `/api/<resource>`, with no version segment? | Yes. The app and the backend ship together; a prefix can be added later | large |
| 2 | 1 | decision | Do committed EF Core migrations for SQLite start in Phase 1, with an empty baseline, applied at every start? | Yes | medium |
| 3 | 1 | check | May the EF Core migration files be the one exemption from the rule "no source file looks generated"? | Yes, only the `Migrations/` folder of the DAL project, with a decision record | medium |
| 4 | 1 | decision | Is `i18next` with `react-i18next` the translation library? | Yes, as the research recommends | medium |
| 5 | 1 | decision | Does the backend publish its API document with the built-in OpenAPI generator of .NET? | Yes; a test compares the committed copy with the served document | small |
| 6 | 1 | decision | Is the interface language kept out of the address (no `/es/` prefix)? | Yes; the choice is kept in the browser's storage | medium |
| 7 | 1 | decision | Does the server send codes and values only, never a sentence, with every text in the app's translation files? | Yes; e-mails are the one place with server-side texts | large |
| 8 | 1 | decision | Which Spanish variant and form of address? | One neutral `es`, informal "tú"; the texts are the run's drafts | small |
| 9 | 1 | input | The design, the brand and the wording of the first screen | A placeholder start screen with the existing styles | small |
| 10 | 1 | check | `pnpm dev` now needs the running backend, and the e2e tests start a real backend. Is that acceptable? | Yes; the mock worker stays only in the component tests | small |
| 11 | 1 | decision | Which versions of the two translation packages are pinned? The newest ones were five days old and the package check flags anything that new. | `i18next` 27.2.10 and `react-i18next` 18.0.3, the newest versions older than 30 days | small |
| 12 | 1 | decision | May the Application and DAL projects use the ASP.NET Core framework reference for service registration, hosted services and health checks, instead of new package pins? | Yes, with a note in each project doc and in the decision record | medium |
| 13 | 1 | check | Outside Development a host with no `Database:Path` refuses to start and names the setting; the path under `.local/data/` is the default in Development only. Is that the wanted rule for later environments? | Yes; Phase 33 sets the real path | small |
| 14 | 1 | check | A start after a migration that was killed waits on the database lock without a log line (the README says to delete the lock row). Should the start give up after a time and say why? | No change in Phase 1; taken up with the first real schema | small |
| 15 | 1 | input | The Spanish and English texts of the start screen, the not-found screen and the error screen are drafts. Final wording, and the Spanish word for "resume" | The drafts in `src/shared/i18n/locales` | small |
| 16 | 1 | check | Frontend rule F-21 ("no test-only exception") now names one recorded exemption, FX-33: the literal-text lint rule does not cover test files. Accept, or apply the rule to test files too? | Accepted with the exemption row | small |
| 17 | 1 | check | Firefox from Playwright does not start on the developer machine (`spawn UNKNOWN`), so the Firefox browser tests are proved by CI only. Worth fixing locally? | CI is the proof for Firefox | small |
| 18 | 1 | check | Three prohibitions of the Phase 1 plans can only be confirmed by a person: no `EnsureCreated` call, no language loader or detector package, no sample or fake-contract file left. The verification and a search both found them kept. Confirm? | Kept; the phase is closed with the verification status "human needed" | small |

## Answered

| # | Phase | Question | Answer | Date |
|---|-------|----------|--------|------|
