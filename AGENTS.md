# Resume Constructor — Agent Guide

Resume Constructor is a SaaS for building resumes. This repository holds all of it: a .NET 10 backend and a React
single-page app.

This file is the entry point for AI agents and contributors, and the index of the repository docs. Keep it short.
Do not load every linked doc: open only the docs the current task needs.

## Where things are

| Need | Read |
|------|------|
| What each top-level folder holds, and how to build and run | [README.md](README.md) |
| Where a new project, folder or doc goes | [docs/architecture/repository-layout.md](docs/architecture/repository-layout.md) |
| Repository-wide decisions, and where the conventions came from | [docs/architecture/README.md](docs/architecture/README.md) |
| Backend: projects, dependency rules, code rules, tests | [src/backend/AGENTS.md](src/backend/AGENTS.md) |
| Frontend app: structure, rules, commands | [src/frontend/AGENTS.md](src/frontend/AGENTS.md) |
| Branches, commits, pull requests, versions | [docs/workflow/git-workflow.md](docs/workflow/git-workflow.md) |
| How docs are written and linked | [docs/workflow/documentation.md](docs/workflow/documentation.md) |
| The checks to run before a pull request, and what CI runs | [docs/workflow/verification.md](docs/workflow/verification.md) |
| How work is planned and started with GSD | [docs/workflow/gsd.md](docs/workflow/gsd.md) |
| Node for GSD after cloning | [tools/node-setup/README.md](tools/node-setup/README.md) |

## Hard rules

- Rules are enforced by tools. Backend code rules fail the build or the architecture tests, and frontend code rules
  fail `pnpm check`. Read the [backend index](src/backend/AGENTS.md) or the [frontend index](src/frontend/AGENTS.md)
  before changing code there.
- Never weaken a check to make it pass. Fix the code, or record an exemption with its reason at the place the rule
  names for it.
- Repository docs are tool-neutral. Every repository behaviour (branches, pull requests, checks, conventions) is
  documented in the root docs or in a project's own `docs/` as rules for whoever does the work. A tool doc, such as
  the GSD doc, describes only the tool.
- Every change follows the [git workflow](docs/workflow/git-workflow.md): a feature branch, a pull request, and
  the repository owner merges.
- Use "versions" (v1, v2, …) in all writing, never "MVP".

## Docs rules

The backend's architecture tests check these on every test run and in CI. The
[documentation rules](docs/workflow/documentation.md) explain each one.

- Every relative link points at a file or folder that exists, with the same casing.
- Each `CLAUDE.md` is the single line `@AGENTS.md`, beside its `AGENTS.md`. An `AGENTS.md` uses plain Markdown
  links and never an `@` import, so a reader loads only the docs it follows.
- Every doc is reached from this file by links: a new doc is linked from the nearest `AGENTS.md` or from a doc
  linked there.
- A decision record is `NNNN-short-name.md` in a `decisions/` folder, with a `Status:` line and the sections
  Context, Decision and Consequences.
