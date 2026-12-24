# Resume Constructor

A SaaS for building resumes: a .NET 10 backend and a React single-page app, in one repository.

[AGENTS.md](AGENTS.md) is the index of every doc and holds the rules for every change. Start there.

## Repository map

| Path | What it holds |
|------|---------------|
| `src/backend/` | The backend: the .NET solution in `resume-constructor-core/`, its code rules and its docs |
| `src/frontend/` | The frontend: the browser app in `user-app/`, its checks and its docs |
| `docs/` | Repository-wide docs: architecture and decisions in `architecture/`, working rules in `workflow/` |
| `.github/` | The CI workflows and the local actions they share |
| `tools/node-setup/` | Scripts that give GSD a local Node after cloning |
| `.claude/`, `.codex/` | The GSD planning tool, committed for Claude Code and Codex |
| `global.json` | The pinned .NET SDK and the test runner |
| `.editorconfig` | The text conventions: UTF-8, LF, and four spaces, or two in project, JSON and YAML files and in the frontend app |

## Build and run

You need the .NET SDK named in `global.json`; a newer patch of the same feature band also works. The frontend
needs exactly the Node version in `src/frontend/user-app/.node-version` and the pnpm version in the
`packageManager` field of its `package.json`, and its `check:toolchain` script fails on any other. With that Node
installed, `corepack enable pnpm` provides that pnpm.

Backend, from the repository root:

```sh
dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release
dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release
dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot
```

The API then answers `GET http://localhost:5080/health`.

Frontend, from `src/frontend/user-app/`:

```sh
pnpm install --frozen-lockfile
pnpm dev
pnpm check
```

[Verification](docs/workflow/verification.md) lists every check and what CI runs.
