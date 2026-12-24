# ResumeConstructor.Core.ArchitectureTests

## Responsibility

Tests of the rules that no compiler diagnostic can express. They read the working tree and the contract assembly:

| Folder | What its tests prove |
|--------|----------------------|
| `Documentation/` | Relative links point to existing files with the same casing; each `CLAUDE.md` only imports the `AGENTS.md` beside it; every document is reached from the root `AGENTS.md`; decision records follow the template |
| `Projects/` | Every project is in the solution and has `docs/README.md` with the required sections; a project references only what its document allows; only the host and the tests reference implementation projects |
| `Sources/` | Test methods are named `Method_State_Expected` |
| `Types/` | The classes and enums of the HTTP contract follow the DTO and enum rules |
| `Workflows/` | CI jobs have a timeout, read-only permissions and the pinned runner; actions are pinned to a commit; the frontend entry workflow has its triggers, its path filter and the concurrency rule; the frontend workflows run the package scripts with the pinned toolchain; the Node pin of `tools/node-setup` equals the frontend pin |
| `Infrastructure/` | The helpers the tests share: the repository files, a Markdown document, a solution project |

## Allowed dependencies

- `ResumeConstructor.Core.API.Abstractions`
- any other product project whose types a test inspects, once that test exists

## Rules

- A test reads files; it never changes the working tree and never starts a process.
- Folders that hold tool state or build output are not read: every folder whose name starts with a dot, other
  than `.github`, and the build and package folders. `RepositoryFiles` holds that list.
- A new structure rule gets its test here in the change that states the rule, and the test is named in the doc
  that states the rule.
- Every rule in [code style](../../../docs/code-style.md) and [testing](../../../docs/testing.md) applies.
