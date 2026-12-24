# 0001 Inherited conventions

Status: Accepted, 2026-12-24

## Context

This repository starts with no code and no conventions. Two other repositories of the same author already have
conventions that were worked out and proven in use: KingdomZombies, a game with a C# code base, and LangProj, a
monorepo with a .NET backend and a React frontend. Writing a third set of rules from nothing would cost time and
would make the three repositories differ for no reason. But the two sources overlap and in places disagree, so
taking "everything from both" is not possible either. This record states which source decides what.

## Decision

Each area has one source.

| Area | Source | What was taken |
|------|--------|----------------|
| C# code style | KingdomZombies | The `.editorconfig` rule set and severities, the three structure rules `SCR0013` to `SCR0015`, the size and complexity limits, namespaces that follow folders. The analyzers of `SCR0001` to `SCR0012` are LangProj's copy of the same rules |
| How C# rules are enforced | KingdomZombies | Rules live in tool settings; no rule matrix; an exemption is recorded where it applies |
| Backend architecture | LangProj | The layer graph, the type rules, the JSON contract, the enum, time and health-check rules |
| Folder structure | LangProj | `src/backend/<service>/` with one solution and a `packages/` folder, `src/frontend/<app>/`, `docs/`, `.github/` |
| Backend tests | LangProj | Behaviour is tested by integration tests through the real host; the names, the single host factory, Shouldly, the coverage gate |
| Frontend | LangProj | The whole app skeleton: the stack, the code rules, the rule matrix, the custom lint rules, the tooling proofs, the CI jobs |
| Documentation | Both | The index tree: `AGENTS.md` as the entry point, `CLAUDE.md` as a one-line import, per-project `docs/README.md`, decision records |
| Git workflow | LangProj | Branch names, commit and pull request titles, the pull request description |

Where the sources disagree, the area's source wins: C# code keeps KingdomZombies' three structure rules
(`SCR0013` to `SCR0015`) although LangProj has none, and the backend has no rule matrix although LangProj has
one.

This repository does the following differently from both sources. Each item is a suggestion of this change and
can be reverted on its own.

1. `SCR0014` allows a partial type when a source generator completes it. KingdomZombies allows `partial` only on
   Godot classes, which would forbid `[LoggerMessage]`, and the logging rule (`CA1848`) is met here with that
   attribute.
2. Resolving services outside the host is a compiler error, through a third banned-API list
   (`BannedSymbols.Layers.txt`). LangProj checks it with an architecture test.
3. The allowed references of a project are the list in the Allowed dependencies section of its own
   `docs/README.md`, and a test compares the project file with it. LangProj checks every project against one
   edge table. The layer graph table of this repository shows the target shape and is kept in step with the
   project documents by review.
4. A layer project is created by the first feature that needs it. LangProj created all of them at once.
5. One documentation check is new: every doc must be reached from the root `AGENTS.md`. The link check also
   fails on a link form it cannot read, where the sources read more forms. Not taken: the check of link anchors
   (KingdomZombies); the checks on the GSD doc and on other agent memory files, the check that a link target is
   tracked by git, and the tests that run the documentation checks on sample docs (LangProj).
6. Folders inside a .NET project are PascalCase and equal to the namespace segment, as in LangProj.
   KingdomZombies uses lower-case feature folders. A test checks the casing, because the compiler's namespace
   rule ignores case.
7. `main` is the only long-lived branch. LangProj has `dev` and `main`.
8. The frontend rules that covered LangProj's HTML prototype and devcontainer were not taken, and the frontend's
   CI rules are proven by a small test class here (`WorkflowTests`) in place of LangProj's larger one.
9. The code rules skip generated code completely, as in LangProj. KingdomZombies still reports six of them
   there, so that hand-written code cannot hide by looking generated. Here a test (`SourceFileTests`) fails when
   a source file of the solution has a generated-code name or header, or an `.editorconfig` marks code as
   generated.
10. Starting work through a GSD command is optional. LangProj makes it a hard rule.
11. LangProj's merge method (squash) and its release steps were not taken. How a pull request is merged is the
    repository owner's choice, and the release flow is defined with the first deployment.
12. `global.json` accepts a newer patch of the pinned SDK, as in LangProj. KingdomZombies accepts only the exact
    SDK.

## Consequences

- A contributor who knows one of the source repositories finds the same rules here in the areas that repository
  decided.
- The analyzer package `Sebreiro.CodeRules.Analyzers` is now a third copy. A change to a rule in one repository
  is not carried to the others automatically.
- The frontend sample screen, its fake API contract and its design tokens came with the skeleton and are
  placeholders until the first real feature.
- Parts of the sources that this repository does not need yet were left out and are added with the work that
  needs them: the database projects and the database test harness, deployment, telemetry and request tracing.
