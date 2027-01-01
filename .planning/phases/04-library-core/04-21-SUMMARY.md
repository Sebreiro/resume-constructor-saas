---
phase: 04-library-core
plan: 21
subsystem: docs
tags: [documentation, library, user-data, formatted-text, rule-matrix]

requires:
  - phase: 04-library-core
    provides: the library in the backend and in the app, and the fixes of the phase review
provides:
  - the steps for a further kind of library item, in the backend and in the app, each linked to the other
  - documents of both sides that agree with the code at a7fb6b5
affects: [phase-5, phase-6, phase-7, phase-16]

# 462,202 characters of diff. 387,634 of them are the rule matrix, where three changed cells realign a wide table;
# without that file the diff is 74,568 characters, about 18,600 tokens.
actuals:
  tokens: 115551
  tasks: 2
  commits: 2
plan_head_before: a7fb6b59337a067b0be09656ea1091649d2e5845
plan_head_after: 88cd367965eb9de1953654dbde09610b4ffb61e4

tech-stack:
  added: []
  patterns: []

key-files:
  created: []
  modified:
    - src/backend/docs/user-data.md
    - src/backend/docs/code-architecture.md
    - src/backend/docs/testing.md
    - src/backend/docs/decisions/0008-user-data-belongs-to-one-account.md
    - src/backend/AGENTS.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/frontend/AGENTS.md
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md
    - src/frontend/user-app/docs/decisions/0004-formatted-text.md
    - docs/workflow/verification.md
    - docs/architecture/repository-layout.md

key-decisions:
  - "The steps for a further kind of item stand in two lists, one for each side, because a doc lives at the level it describes"
  - "Small corrections of the records 0004 and 0008 were made in place; no decision changed"

patterns-established: []

requirements-completed: [LIB-01, LIB-03, LIB-04, ACCT-07]

coverage:
  - id: D1
    description: "The documents of the backend agree with the code and hold the steps for a further kind of item"
    requirement: ACCT-07
    verification:
      - kind: other
        ref: "dotnet test ArchitectureTests --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation"
        status: pass
    human_judgment: true
    rationale: "The tests check links and the index, not whether a sentence is true"
  - id: D2
    description: "The documents of the app agree with the code, every rule has its row, and every named proof exists"
    requirement: LIB-03
    verification:
      - kind: other
        ref: "pnpm exec prettier --check docs; pnpm run check:matrix"
        status: pass
    human_judgment: true
    rationale: "The checks find a missing row or proof, not a wrong sentence"

completed: 2027-01-01
status: complete
---

# Phase 4 Plan 21: Documents of the phase Summary

**The documents of the backend, the app and the repository say what the library code does now, and two linked lists give
the steps for a further kind of library item.**

## Commits

| Task | Commit | What |
|------|--------|------|
| 1 | `d75dec4` | The documents of the backend |
| 2 | `88cd367` | The documents of the app and of the repository |

## Corrected, by document

### Backend

- `docs/user-data.md`: had no steps for a further kind of item; they are added. The rule for the numbers of
  `ChangedItemKind` was missing.
- `docs/code-architecture.md`: two rules were called review items that tests enforce: a route that changes the library
  stands in the limited group (`ChangeLogRouteTests`, `LibraryChangeLimitTests`), and a new route requires a session
  (`WrongUserTests`). The review checklist said the same.
- `docs/testing.md`: the folder `Domain/` was missing, one of the "three walks" had no name, `LibraryChangeLimitTests`
  was described twice, and the use cases of the library were missing from the types that are loaded by name.
- `docs/decisions/0008-…`: said that the tables and the library routes come later; they exist. The second test walks every
  route that needs a session, not only the library routes.
- `AGENTS.md`: the line of "User data" now names the steps.
- API `docs/README.md`: named no changes of contacts, jobs, roles and bullets, no limit for each account, and not
  `RoleEndpoints` and `BulletEndpoints`.
- DAL `docs/README.md`: `OutboxStore` and `AccountMailQueue` were missing.
- Domain `docs/README.md`: has the link to the steps.
- IntegrationTests `docs/README.md`: `ItemRuleTests` and `UserLibraryTests` were missing.

### App

- `docs/README.md`:
  - The guard of a signed-in page is `behindSession`, and it asks the session anew at each opening. The page said
    `RequireSession` and that the session is asked once.
  - The header keeps its items while the session is asked anew (`shown-session.ts`): missing.
  - The defaults of every request (`request-defaults.ts`): missing.
  - A text typed during a save stays, and the form becomes the one of the stored item. The page said that the form closes.
  - `open-form.tsx` draws the one open form and `form-place.tsx` holds its place. The page said that an item and an add
    button hold the form.
  - `use-item-send.ts` and `use-form-voice.ts`: missing. A form gives two calls to `useItemSave`, not one.
  - The test files of a kind call `formCases`, not `itemFormCases`. The shared cases cover typing during a save too.
  - `composing-key.ts`, `editor-schema.ts` and `join-blocks.ts`: missing. The canonical form is also what is sent.
  - The test on the prefix of user data lists both sides, so a new query fails it until it is listed.
  - The mock refuses an older version by itself, and `endConnectionWithTheAnswer`: missing. So was `readPageLibrary`.
  - The variable `COMPONENT_BROWSER` and the steps for a further kind of item: missing.
- `docs/rules.md`: the rule on translations did not name the keys of plural forms. One line was too long.
- `docs/rule-matrix.md`: F-37 said that no text uses plural forms; four do. F-14 did not name the library among the parts
  that show a failed request.
- `docs/decisions/0004-…`: said that the canonical form only tells whether a text was changed, and that CI proves the
  editor in the browser tests of Firefox alone. The browser tests run it on all three engines, and the component tests of
  CI run on Chromium only.
- `src/frontend/AGENTS.md`: names the steps.

### Repository

- `docs/workflow/verification.md`: one line was too long; nothing was wrong.
- `docs/architecture/repository-layout.md`: the tree lacked the user data doc of the backend and the folder `contract` of
  the app.

## Looked up and right

- **Backend counts:** 17 account routes, 18 library routes, 11 tables (six exceptions and five owned), 3 tables that are
  not recorded, 21 entries of banned EF Core calls, 6 isolation entries, 8 exemptions for bulk writes, 5 tries of a save,
  200 items in a list and 2,000 in a library, 600 changes in ten minutes, 9 limits for each address.
- **Backend rules:** the pipeline and its order, the order of the checks of a save, the numbers of `LibraryItemKind` and
  `ChangeAction`, the event ids of the log. No document describes a way around the owner filter as allowed.
- **Backend documents with nothing to change:** record 0009, `build/README.md`, and the docs of Application,
  Application.Abstractions, DAL.Abstractions and API.Abstractions.
- **App:** the two halves of the rule for user data, the frame of a form and the three parts that act on a stored item, the
  refusals of a save, the moves and the delete, the twenty browser specs, the steps in `e2e/library.ts` and
  `e2e/account.ts`, the shared form parts, the commands, the CI jobs.
- **Rules:** F-38 to F-41 and FX-34 to FX-39 against `eslint.config.ts` and `vitest.config.ts`.
- **Record 0004:** eight packages at `3.35.1`, the closed schema, the link rule, the load of the editor.
- **Root `README.md`:** nothing to change. The browser tests open the built app everywhere they are described.

## Decisions Made

- Each side has its own list of steps, because a doc lives at the level it describes. They link to each other.
- The steps stay at the names of files and functions. What a part does is said once, in the structure section.
- The plan names the root `README.md` and `docs/README.md` files among its files; those without a wrong sentence were left
  alone.

## Deviations from Plan

None in the code. Documents outside the list of task 2: `src/backend/docs/user-data.md` got the link to the steps of the
app, which did not exist before.

## Defects of the code, not changed

All are comments or known behaviour; no wrong behaviour was found.

1. `src/backend/resume-constructor-core/Directory.Build.props:27`: the comment says that only the integration tests reach
   internal types. `ResumeConstructor.Core.Domain.csproj:4` opens those of Domain to DAL too.
2. `…IntegrationTests/Infrastructure/TestAccounts.cs:36` and `…IntegrationTests/Account/SignUpRulesTests.cs:275`: the
   comments say that the privacy policy changed when Google sign-in arrived. It changed again with the library.
3. `src/frontend/user-app/src/features/library/use-item-save.ts:474`: the comment states that a second press on "Save",
   before the read that follows a failed add has ended, can store the item twice. It is known, and no document promised
   otherwise.

## What could not be checked

- No test reads a sentence. The checks prove the links, the index, the matrix and the names of its proofs; the rest was
  compared by reading.
- The link test does not check the anchor of a link to another document. The new anchors were compared with their headings
  by hand.
- The steps for a further kind of item were written from the code of the five kinds. No new kind was built with them.
- No server, no browser and no component test was run, as the task asked.

## Known Stubs

None.

## For the owner

Open points of this phase in `.planning/QUESTIONS.md` that the documents describe as they are now: the final wording of the
privacy policy and of the library screens (row 100), how long the history of changes is kept (row 93), and the page that
opens after the sign-in (row 98).

## Self-Check: PASSED

The sixteen documents exist, both commits are on the branch, and the working tree was clean before this file.
