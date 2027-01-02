---
phase: 05-library-sections
plan: 22
subsystem: docs
tags: [documentation, decision-record, library, health-check]

requires:
  - phase: 05-library-sections
    provides: "Plans 1 to 21: the nine later kinds in the backend and in the app, with their tests"
provides:
  - "Decision record 0010: the kinds, their parents, the levels of a language, missing dates and the bound of a body"
  - "The steps for a new kind in user-data.md and in the app README, checked against the kinds of this phase"
  - "The documented rule that a build is not ready on a database with a migration it does not know"
affects: [05-library-sections, 06-composer, 16-history]

actuals:
  tokens: 14512
  tasks: 2
  commits: 4
plan_head_before: 2726adaad281f1557a8561c0a0e7bf56adb9c284
plan_head_after: 91bf2c06a8d6379405862d787e1ecd09166d7dff

tech-stack:
  added: []
  patterns: []

key-files:
  created:
    - src/backend/docs/decisions/0010-library-kinds-parents-levels-and-dates.md
  modified:
    - README.md
    - docs/architecture/decisions/0004-error-codes-and-request-protection.md
    - src/backend/AGENTS.md
    - src/backend/docs/code-architecture.md
    - src/backend/docs/user-data.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/LibraryItem.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "Record 0010 holds the decisions of this phase, and record 0009 stays as it is"
  - "The models of a new kind in the steps are Certification (flat), SkillGroup (with items under it) and Skill (under another item)"

patterns-established: []

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "Record 0010 exists, has its sections and is reached from AGENTS.md"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.ArchitectureTests: DecisionRecordTests, AgentIndexTests, MarkdownLinkTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "The steps for a new kind name the files that the certification and the skills needed"
    verification:
      - kind: other
        ref: "git grep for certification and skill in src, compared by hand with the steps"
        status: pass
    human_judgment: true
    rationale: "No test checks that the steps are complete"
  - id: D3
    description: "The documents on a database of a newer build agree with the code"
    verification: []
    human_judgment: true
    rationale: "The code is changed in another worktree; compare the documents with it after the merge"

duration: 8min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 22: Documents of the thirteen kinds Summary

**Record 0010 states the kinds, parents, levels, missing dates and body bound of the library, and the documents of the
backend and of the app now describe thirteen kinds and every file a new kind needs.**

The requirements above are copied from the plan. Their ticks wait for the end of the phase.

## Performance

- **Duration:** 8 min
- **Tasks:** 2 of 2
- **Files:** 11 changed, 1 of them new

## Task Commits

| Task | Commit | Subject |
|------|--------|---------|
| 1 | `71a04ed` | docs: record 0010 on the kinds, parents, levels and dates of the library |
| 2 | `c65987a` | docs: the steps for a new kind name every file, and the tests of all kinds are listed |
| 2 | `f9a4698` | docs: a build is not ready on a database with a migration it does not know |
| 2 | `91bf2c0` | docs: the lines of the health check rule keep to 120 characters |

## Corrections

| Document | What was wrong or missing |
|----------|---------------------------|
| `user-data.md` | It listed four kinds of item, and it named a certificate as a kind still to come |
| `user-data.md` | The steps lacked the mapping and response classes of the later kinds, the enum of a fixed list, `LibraryBodies`, the whole-library tests and `EditOfTheNewItem` |
| `user-data.md` | The review list lacked `FlatItemRuleTests`, `GroupedItemRuleTests`, `FlatKindUseCaseTests`, `GroupedKindUseCaseTests`, `SectionProofs` and `GroupProofs` |
| README of the integration tests | It lacked `TextRuleTests`, the two rule test classes and the two use case test classes of the later kinds |
| App README | It did not say that the page may stand one pixel off after a form closes, nor how a browser test selects with the keyboard |
| App README, steps | They lacked seven files: `library-mock-scenarios.test.ts`, `sectionLists`, `library-screen.test.tsx`, `section-links.test.tsx`, `locales.test.ts`, and the text and the version of the privacy policy |
| Root README | The walk and the table of pages named only the profile, the contacts and the jobs |
| Root README, DAL, DAL.Abstractions, `code-architecture.md` | They did not say what a build does with a database of a newer one |
| `LibraryItem.ParentId` | Its comment described only a role and a bullet |

Read against the code and left as they are: the READMEs of Domain, API, API.Abstractions, Application,
Application.Abstractions and CompositionRoot, `testing.md`, the frontend `AGENTS.md` and the rule matrix.

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors |
| `ResumeConstructor.Core.ArchitectureTests` after the last commit | 36 of 36 passed |
| `prettier --check docs`, `format:check`, `check:matrix` in the app | each passed |
| Search for 16384 and 16,384 in the documents | one line, in record 0010, about the earlier bound |
| Search for "contacts, jobs, roles and bullets" | record 0008 only |
| Record 0009 against the base | unchanged |

## Deviations from Plan

1. **Root `README.md` changed, outside the plan's list.** The dispatch asked for the sentence on older builds where a
   person who runs the app looks, and two of its sentences broke the must-have on what the library holds.
2. **The comment of `LibraryItem.ParentId` changed.** The dispatch allowed this one comment. No code changed.
3. **The rule on a database of a newer build was added during the work,** at the coordinator's request. It also touched
   `code-architecture.md` and the README of DAL.Abstractions, which said when the database is ready.

## Issues

- **The documents are ahead of the code on one point.** In this worktree `DatabaseStatusReader` asks only for missing
  migrations. The sentences on an unknown migration become true when the other worktree is merged. Its doc comment and the
  one of `IDatabaseStatusReader` need the same rule.
- The DAL README says that an unknown migration has a log line of its own, and gives no event id, because the id was not
  known here. Add it after the merge.
- Three lines of 121 to 124 characters were there before this plan: two in `code-architecture.md` and one in the DAL
  README. No check counts them.

## Known Stubs

None.

## Notes for later plans

- A build of the web app that does not know a level of a language cannot read a library that holds it. Record 0010 says
  that the web app comes first when a level is added.
- No test notices a new kind that the privacy policy does not name. The app README now has a step for it.

## For the owner

Nothing.

## Self-Check: PASSED

The created file exists, and the four commits are in the history of this branch.
