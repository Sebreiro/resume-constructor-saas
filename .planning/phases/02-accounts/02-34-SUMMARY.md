---
phase: 02-accounts
plan: 34
subsystem: docs
tags: [docs, readme, settings, testing, mail-catcher, verification, e2e, contract]

requires:
  - phase: 02-accounts
    provides: "Plans 02, 07, 13, 16, 18, 20, 24: the settings of the phase and the options classes that read them"
  - phase: 02-accounts
    provides: "Plans 05, 08, 21, 23: the test helpers TestAccounts, CaughtMail, MailLink, TestClock and ScriptedMailSender"
  - phase: 02-accounts
    provides: "Plans 19, 33: the browser test harness, e2e/account.ts and the rule on links and Tab"
  - phase: 02-accounts
    provides: "Plans 25 to 32: the nine account routes, the account pages, the guards and the header's account items"
provides:
  - "README.md: the five steps of the account flow on a local run, the account pages, the folder .local/mail/ and its setting"
  - "CompositionRoot docs: the complete settings table with reader, purpose and what a host outside Development has to be given"
  - "testing.md: the section 'Account tests' (helpers, the test clock, the three times Identity counts) and the mail port in tests"
  - "The documents of Application.Abstractions, API.Abstractions and IntegrationTests: account ports, the nine routes with their contract types, the test folders"
  - "verification.md: the mail folder and the test-only settings of a browser run, the five steps of a changed contract, WebKit's Tab key on Windows"
  - "The app's docs/README.md: the final structure of src/ and e2e/"
affects: [02-35, phase-03]

actuals:
  tokens: 26295
  tasks: 2
  commits: 3
plan_head_before: 0fc378f01b82a2b361ed1a4fd2b57f254ee02d5e
plan_head_after: eb291efd6b429d40d20be39fe239f48ad5a8d2d0

tech-stack:
  added: []
  patterns:
    - "One settings table in the host's document, by section, with a column that says what a host outside Development has to do; the root document links it and repeats only the folders of the local run"
    - "A document names a weak test value only as the value of a test run: the integration tests through UseSetting, the browser tests as environment variables of the one backend they start"

key-files:
  created: []
  modified:
    - README.md
    - docs/workflow/verification.md
    - docs/architecture/repository-layout.md
    - src/backend/docs/testing.md
    - src/backend/docs/code-architecture.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "The settings table gained the row Database:Path and the columns 'What it sets' and 'Outside Development', and a second table of the options classes with what each refuses at the start"
  - "The document of Application.Abstractions names the five use-case ports; the account stores and the queue port live in DAL.Abstractions, whose document already names them"
  - "The rule 'a test never shares a database file with another host' now reads 'with another test': the tests of a restart and of a link lifetime build two hosts on one file on purpose"
  - "The browser run's stamp check interval is not named in any document, because the configuration in this tree does not set it"

patterns-established:
  - "An environment variable of a setting is named beside the setting: the name of the setting with two underscores in place of each colon"

requirements-completed: [ACCT-02, ACCT-03, ACCT-05]

coverage:
  - id: D1
    description: "Every relative link of the changed documents points at an existing file, every document is reached from the root index, and every project document keeps its sections and its dependency list"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release (35 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The app's documents are formatted and the rule matrix names only proofs that exist, with the three second-context proofs added to row F-13"
    verification:
      - kind: other
        ref: "pnpm exec prettier --check docs"
        status: pass
      - kind: other
        ref: "pnpm run check:matrix"
        status: pass
    human_judgment: false
  - id: D3
    description: "The root document lets a developer walk sign-up, verification and sign-in on a local run by reading the caught e-mail in .local/mail/"
    requirement: "ACCT-02"
    verification: []
    human_judgment: true
    rationale: "Whether the five steps are enough for a person who has only the document is a judgement; each statement was checked against the code, and no test reads the prose"
  - id: D4
    description: "The settings table lists every setting of the two settings files with its default, its reader and what a host outside Development has to be given or must not weaken"
    requirement: "ACCT-03"
    verification: []
    human_judgment: true
    rationale: "The table was compared by hand with appsettings.json, appsettings.Development.json and the eight options classes; no test compares the document with them"
  - id: D5
    description: "testing.md, the three project documents, verification.md and the app's document describe the account tests, the contract types, the test folders, the browser run and the app's structure as the code has them"
    requirement: "ACCT-05"
    verification: []
    human_judgment: true
    rationale: "That a description states no behaviour the code lacks is a judgement the plan itself marks as such; the two spec files of the sibling plan are described from its plan, not from code"

duration: 17min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 34: The descriptive documents after the account phase Summary

**The root document walks the account flow on a local run through the caught e-mail in `.local/mail/`, the host's document holds the complete settings table with what a host outside Development has to be given, and the testing, contract, test-project, verification and app documents describe the account code as it is.**

## Performance

- **Duration:** 17 min
- **Started:** 2026-12-31T17:33:25Z
- **Completed:** 2026-12-31T17:50:30Z
- **Tasks:** 2
- **Files modified:** 12 (nine of the plan's list, three outside it)

## Accomplishments

- `README.md`: the section "Walk the account flow" with five steps (start, `/sign-up`, the newest file in `.local/mail/`, its link, sign-in), a table of the account pages, the three numbers a developer meets (mail interval, lockout, limits) with their settings, and how an environment variable names a setting. "Local data" says where the caught e-mails are, what a file holds, that git skips the folder and which setting names another folder or another public address.
- The host's document: the settings table with the row `Database:Path` and two more columns, the list of what a host outside Development has to be given (`Database:Path`, `App:PublicAddress`, the mail adapter with its sender and folder) and must not weaken (`Session:CookieSecure`), and a table of the eight options classes with what each refuses at the start.
- `testing.md`: the section "Account tests" (the values of every test host, `TestAccounts`, `CaughtMail`, `MailLink`, when an e-mail leaves, `TestClock`, the three times Identity counts with a link to record 0005, limits) and the mail port under "Answers of external providers" with `ScriptedMailSender`.
- The documents of `Application.Abstractions` (five ports with their results and outcomes), `API.Abstractions` (the nine account routes with operation names and contract types, the values of the two code enums, `ApiHeaders`) and `IntegrationTests` (a table of what each test folder proves, the shared helpers, the values of a test host).
- `verification.md`: the mail folder and the test-only settings of a browser test run, the contract flow in five named steps, how to name the engines of a local run, and the Tab key of WebKit on Windows.
- The app's `docs/README.md`: the account pages and their parts, `src/shared/ui/`, the request header and the display state of the api module, `e2e/account.ts`, the spec files and the rule on links and Tab.

## Task Commits

1. **Task 1: The root document, the layout, the host's settings and the backend's test documents** - `66689a7` (docs)
2. **Task 2: The verification document and the app's document** - `fe69ffb` (docs)
3. **Documents outside the plan's list** - `eb291ef` (docs)

## Files Created/Modified

- `README.md` - the account walk-through, the account pages, the caught e-mails under "Local data"
- `docs/architecture/repository-layout.md` - the integration projects and the folder `.local/` in the tree, two rules
- `docs/workflow/verification.md` - the browser run's mail folder and settings, the contract flow, Windows notes
- `src/backend/docs/testing.md` - "Account tests", the mail port, the current test folders, the shared-database wording
- `src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md` - the section "Settings"
- `src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md` - the account ports
- `src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md` - the account routes, the code enums, `ApiHeaders`
- `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md` - the folder table, the helpers
- `src/frontend/user-app/docs/README.md` - the final structure of `src/` and `e2e/`
- `src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md` - outside the list: the five account use cases, who notifies the mail worker
- `src/backend/docs/code-architecture.md` - outside the list: the options classes, in place of "no options class exists yet"
- `src/frontend/user-app/docs/rule-matrix.md` - outside the list: three proofs added to row F-13

## Checks

| Check | Result |
|-------|--------|
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release` (whole project) | pass, 35 of 35 |
| The same with `--filter-namespace …Documentation …Projects` (the command of task 1) | pass, 15 of 15 |
| The same with `--filter-namespace …Documentation` (the command of task 2) | pass, 7 of 7 |
| `pnpm exec prettier --check docs` in `src/frontend/user-app` | pass |
| `pnpm run check:matrix` in `src/frontend/user-app` | pass |

No other test project, no `pnpm check` and no browser test was run, and no program was started.

## Decisions Made

- The settings table keeps one row per member and gains the columns "What it sets" and "Outside Development". The base file's two framework sections, `Logging` and `AllowedHosts`, are named in one sentence under the table.
- `Mail:Adapter` is marked as a setting a host outside Development has to be given, with the fact that `LocalCatcher` is the only name a host accepts today.
- The environment variables the root document names are `Database__Path`, `MailCatcher__Folder`, `App__PublicAddress`, and as examples of the naming `Account__MailInterval` and `Mail__PollInterval`. No document tells a reader to lower the hash iteration count or to raise a limit.
- The app's document names `session.spec.ts` and `password-reset.spec.ts` by what the sibling plan says they prove.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Wrong statement] "A test never shares a database file with another host" did not hold**
- **Found during:** Task 1
- **Issue:** `testing.md` and the test project's document said that no test shares a database file with another host. `KeyRingTests`, `SessionLifetimeTests` and the tests of a link lifetime build two hosts on one file on purpose, to prove a restart or a host with other settings.
- **Fix:** The rule now says "the database file of another test", and both documents describe how a test builds a second host on the file of the first.
- **Files modified:** `src/backend/docs/testing.md`, `src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md`
- **Committed in:** `66689a7`

**2. [Rule 1 - Wrong statement] "InternalsVisibleTo gives the tests the internals of every product project" was incomplete**
- **Found during:** Task 1
- **Issue:** The test project references neither `Application` nor `Application.Abstractions`; tests load a type of that layer by its name.
- **Fix:** One sentence in `testing.md` and one rule in the test project's document say so.
- **Committed in:** `66689a7`

### Other differences from the plan's text

- The gap note named the stores `IAccountStore`, `IAccountSignInStore`, `IAccountLinkStore` and `IOutboxStore` for the document of `Application.Abstractions`. They are ports of `DAL.Abstractions`, whose document already names them. The document of `Application.Abstractions` names the five use-case ports that the project holds.
- `ResumeApiFactory.MailPollInterval` is a private constant. The documents state its value, one hour, and not the member.
- Three documents outside the plan's list were changed, as the dispatch allows; they have a commit of their own (`eb291ef`).
- The whole architecture test project was run in addition to the two filtered commands of the plan.

**Total deviations:** 2 auto-fixed (wrong statements in documents of the plan's list). **Impact:** documents only; no code, no code comment and no check changed.

## Wrong or outdated code comments (not changed)

| File | Line | What is wrong | Corrected sentence |
|------|------|---------------|--------------------|
| `ResumeConstructor.Core.IntegrationTests/Protection/RateLimitTests.cs` | 29-31 | "No product route has a limit policy yet, so the limited routes exist only in the tests" — four account routes have a policy | "The limited routes of this class exist only in the tests, so these proofs depend on no account route; the test class of each account route proves the limit of that route." |
| `ResumeConstructor.Core.IntegrationTests/Infrastructure/ThrowingRoute.cs` | 11 | "so the production host still has exactly one route" — the host maps eleven routes | "so the production host maps no route of the tests." |
| `ResumeConstructor.Core.API.Abstractions/ApiHeaders.cs` | 4, 9, 12 | "every request that is not a GET" — the check also lets HEAD and OPTIONS pass and covers only `/api` | "The request header that every request under /api carries unless its method is GET, HEAD or OPTIONS." |
| `ResumeConstructor.Core.API/Session/SessionOptions.cs` | 8 | "refuses a host whose two times are not positive" leaves out the cookie rule | "…refuses a host whose two times are not positive, and a host outside the Development environment whose session cookie is not always Secure." |
| `ResumeConstructor.Core.API/ApiRegistration.cs` | 47-48 | The comment of `AddApi` says only that the two times of `Session` are checked and that `SessionCookieEvents` answers 401 | "…from the section Session, whose two times are checked when the host starts, as is the rule that the cookie is always Secure outside the Development environment, and SessionCookieEvents answers a request without a session with 401 and never with a redirect, and compares the security stamp of a session with the stored one once in Session:StampCheckInterval." |

## Not confirmed against the code

- `e2e/session.spec.ts` and `e2e/password-reset.spec.ts` do not exist in this tree. The app's document describes them from the sibling plan's text.
- The sibling plan sets a short `Session__StampCheckInterval` for the browser run. This tree's `playwright.config.ts` does not, so the lists of the run's own settings in `src/frontend/user-app/docs/README.md` (item `e2e/`) and in `docs/workflow/verification.md` ("Frontend") do not name it. After the merge each list needs the words "a short stamp check interval".
- The sibling plan adds keyboard tests of the header and the footer. The app's document says "the pages with the keyboard alone", which holds either way.
- That the WebKit build on Windows skips links with Tab comes from the notes of the run and from the comment of `tabReachesLinks`; no file of the repository names Windows.

## Notes for later work

- Row F-13 of the rule matrix: only the proofs cell was changed. Its mechanism cell and the rule text in `rules.md` do not name `openGuardedContext`, the only way a test opens a second guarded context.
- `src/backend/AGENTS.md` lists what `testing.md` holds without the account tests; the file is outside this plan.

## Issues Encountered

None.

## User Setup Required

None - no external service configuration required.

## For the owner

Nothing.

## Known Stubs

None.

## Next Phase Readiness

- The documents describe the account phase as built. The two follow-ups above (the stamp check interval of the browser run, the five code comments) are small and independent.

## Self-Check: PASSED

- The twelve changed files exist, and no file that is not Markdown changed.
- The commits `66689a7`, `fe69ffb` and `eb291ef` are ancestors of HEAD.
- The acceptance criteria of both tasks were checked again after the last commit: `.local/mail/` and the five steps are in the root document, every setting of the two settings files is in the host's table, `testing.md` names the five helpers and links record 0005, `verification.md` names the mail folder of a browser run, and the three checks pass.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
