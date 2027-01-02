# ResumeConstructor.Core.ArchitectureTests

## Responsibility

Tests of the rules that no compiler diagnostic can express. They read the working tree and the contract assembly:

| Folder | What its tests prove |
|--------|----------------------|
| `Documentation/` | Relative links point to existing files with the same casing and are written in the one form the tests read; each `CLAUDE.md` only imports the `AGENTS.md` beside it, and no `AGENTS.md` imports anything; every document is reached from the root `AGENTS.md`; decision records follow the template |
| `Projects/` | Every project is in the solution and has `docs/README.md` with the required sections; a project references only the projects its document lists; only the host and the tests reference implementation projects; no project file references an assembly by its file, and the shared build files add only the analyzer edge; only the DAL project references an EF Core package, and only the provider class of DAL and the test host factory name the SQLite namespace |
| `Sources/` | Test methods are named `Method_State_Expected`; no source file outside the migrations folder of DAL looks generated or switches a warning off with a pragma; that folder holds only the files EF Core scaffolds, and it is the only place an `.editorconfig` marks as generated code; source folders are PascalCase; `ResumeApiFactory` is the only test host factory; only the eight named methods of DAL have an exemption from the ban on bulk writes |
| `Types/` | The HTTP contract holds only DTOs, enums and constants; a DTO is set only through its one constructor; an enum starts with `Unknown` and pins every name |
| `Workflows/` | The workflow files are written in the plain style the tests read; CI jobs have a timeout, read-only permissions and the pinned runner; actions are pinned to a commit; no workflow and no local action uses a container or names Docker; the frontend entry workflow has its triggers, its path filter and the concurrency rule; the frontend workflows run the package scripts with the pinned toolchain; the e2e workflow sets up .NET before the browser tests; the Node pin of `tools/node-setup` equals the frontend pin |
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
- The tests read text, not parsed C#, Markdown or YAML. A test that cannot read a form fails on it instead of
  skipping it, so an unusual link, test declaration or workflow line is rewritten in the usual form.
- The tests have no tests of their own. Whoever changes one tries it against a deliberate violation.
- Every rule in [code style](../../../docs/code-style.md) and [testing](../../../docs/testing.md) applies.
