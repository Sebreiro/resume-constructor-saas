# Documentation

The docs form an index tree. A reader starts at the root [AGENTS.md](../../AGENTS.md), follows one link to the
index of an area, and from there one more link to the doc the task needs. Nobody has to read everything, and
nothing is orphaned. These rules apply to every Markdown file outside the folders whose name starts with a dot
(`.claude/`, `.codex/`, `.planning/`) and outside the build output folders. The files under `.github/` are checked
for links but are not part of the tree.

## The tree

| Level | File | What it holds |
|-------|------|---------------|
| Repository | `AGENTS.md` | The entry point: the "Need / Read" table, the hard rules, the docs rules |
| Repository | `README.md` | The repository map and how to build and run |
| Repository | `docs/architecture/`, `docs/workflow/` | Docs about the whole repository |
| Area | `src/backend/AGENTS.md`, `src/frontend/AGENTS.md` | The index of one area: its projects, its rule docs, its commands |
| Area | `src/backend/docs/` | Docs about the whole backend |
| Project | `<project>/docs/README.md` | One project: Responsibility, Allowed dependencies, Rules |

## Rules

- **One entry point.** The root `AGENTS.md` is the index. It stays short: a table of needs and links, and the few
  rules that apply to every change. Detail goes into the linked docs.
- **`CLAUDE.md` is an import.** Each `CLAUDE.md` is the single line `@AGENTS.md` and sits beside the `AGENTS.md`
  it imports. It never holds content of its own, so every tool reads the same text.
- **`AGENTS.md` links, it does not import.** An `AGENTS.md` uses plain Markdown links and never an `@` import, so
  a reader loads only the docs it follows.
- **Every doc is linked.** A new doc is linked from the nearest `AGENTS.md` or from a doc linked there, in the
  change that adds it. A doc that is not reached from the root `AGENTS.md` fails the architecture tests.
- **Links are relative and exact.** A link to a file of the repository is a plain inline link, `[text](path)`,
  with a relative path, forward slashes and the same casing as the file. The link test cannot read other forms (a
  reference-style link, an HTML link, a link around an image, a title in single quotes), so it fails on them.
  Anchors (`#...`) are not checked, so check them when you write the link.
- **A doc lives at the level it describes.** A rule about the whole repository goes in `docs/`; a rule about the
  backend goes in `src/backend/docs/`; a rule about one project goes in that project's `docs/README.md`. Do not
  repeat a rule at two levels: link to it.
- **Every .NET project has `docs/README.md`** with the sections Responsibility, Allowed dependencies and Rules.
  The Allowed dependencies section is checked against the project file.
- **Docs are tool-neutral.** A repository rule is written for whoever does the work. A doc about a tool, such as
  [gsd.md](gsd.md), describes only the tool and states no repository rule. The GSD workflow doc is written by
  hand and stays short; [tools/node-setup](../../tools/node-setup/README.md) covers only installing Node and
  updating GSD.
- **A rule names its check.** A doc that states a rule also names the diagnostic, the test or the script that
  enforces it, or lists the rule as a review item.
- **Wording.** Short sentences in plain English. Say "versions" (v1, v2, …), never "MVP". Describe what the
  repository does now. A rule for code that does not exist yet says so in its heading or its first sentence.
  Plans belong in the planning files, and history belongs in git.

## Decision records

A decision record explains a choice that is not obvious from the code and would otherwise be asked about again.

- It is a file `NNNN-short-name.md` in a `decisions/` folder, numbered from `0001` within that folder.
- It has one `Status:` line under the title that starts with `Proposed`, `Accepted`, `Superseded by NNNN` or
  `Deprecated`, optionally followed by a date, and the sections `## Context`, `## Decision` and
  `## Consequences`, none of them empty.
- It lives at the level it affects: `docs/architecture/decisions/` for the repository,
  `src/backend/docs/decisions/` for the backend, `src/frontend/user-app/docs/decisions/` for the frontend app.
- It is linked from the index of its level.
- A record is not rewritten when the decision changes. A new record supersedes it, and the old one gets the
  status `Superseded by NNNN`. Small corrections are made in place.

## What checks these rules

The backend's `ResumeConstructor.Core.ArchitectureTests` run with every local test run and in the `fast` job of
the backend workflow:

| Rule | Test |
|------|------|
| Links point to existing files with the same casing, and are plain inline links | `MarkdownLinkTests` |
| `CLAUDE.md` is the one-line import; `AGENTS.md` has a `CLAUDE.md` and no `@` import, on a line or in a sentence | `AgentIndexTests` |
| Every doc is reached from the root `AGENTS.md` | `AgentIndexTests` |
| Decision records follow the template and have unique numbers | `DecisionRecordTests` |
| Every .NET project has its doc with the required sections, and references only the projects its doc lists | `ProjectDocumentationTests` |

The frontend's `pnpm run check:matrix` also checks the frontend's decision records and their links from the app's
docs index. The other rules on this page are checked in review.
