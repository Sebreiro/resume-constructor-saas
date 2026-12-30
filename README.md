# Resume Constructor

A SaaS for building resumes: a .NET 10 backend and a React single-page app, in one repository.

[AGENTS.md](AGENTS.md) is the index of every doc and holds the rules for every change. Start there.

## Repository map

| Path | What it holds |
|------|---------------|
| `src/backend/` | The backend: the .NET solution in `resume-constructor-core/`, its code rules and its docs. Its one host serves the API under `/api/` and keeps its data in a SQLite file |
| `src/frontend/` | The frontend: the browser app in `user-app/`, its checks and its docs. Its dev server gives the one address the product is opened at, and forwards `/api/` to the backend |
| `docs/` | Repository-wide docs: architecture and decisions in `architecture/`, working rules in `workflow/` |
| `.github/` | The CI workflows and the local actions they share |
| `tools/node-setup/` | Scripts that give GSD a local Node after cloning |
| `.claude/`, `.codex/` | The GSD planning tool, committed for Claude Code and Codex |
| `global.json` | The pinned .NET SDK and the test runner |
| `.editorconfig` | The text conventions: UTF-8, LF, and four spaces, or two in project, JSON and YAML files and in the frontend app |

## Start the product

These steps take a fresh checkout to the open page. You need:

- The .NET SDK named in `global.json`; a newer patch of the same feature band also works.
- Exactly the Node version in `src/frontend/user-app/.node-version`, and the pnpm version in the `packageManager`
  field of the app's `package.json`. With that Node installed, `corepack enable pnpm` provides that pnpm. The
  app's `check:toolchain` script fails on any other version. The Node that the
  [node setup](tools/node-setup/README.md) scripts download serves the planning tool only: it is not put on
  `PATH`.
- No Docker, no container and no database server.

Then:

1. Open two terminals at the repository root.
2. In the first terminal, start the backend:

   ```sh
   dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot
   ```

   The first start restores and builds the backend, and makes the database file (see [Local data](#local-data)).
   The backend then listens on `http://localhost:5080`.
3. In the second terminal, start the web app:

   ```sh
   cd src/frontend/user-app
   pnpm install --frozen-lockfile
   pnpm dev
   ```

   Where `corepack enable pnpm` was not run, write `corepack pnpm` in place of `pnpm`.
4. Open `http://localhost:5173`. The page shows the product name, "Resume Constructor", the language select and
   the line "The service is ready."

`http://localhost:5173` is the one address of the product. The page calls only that address: the dev server
forwards every request under `/api/` to the backend on `http://localhost:5080`. Nobody opens the backend's own
address in a browser. To forward to a backend at another address, set the environment variable `BACKEND_URL`
before `pnpm dev`.

When the page shows that the server failed to answer, the backend is not running or is not on the address the dev
server forwards to. When the page shows stale data, the browser still holds the mock service worker that the dev
server served before it used the real backend: unregister it once in the browser's developer tools.

Stop each program with Ctrl+C in its terminal.

## Local data

- The backend keeps its data in one SQLite file, `.local/data/resume-constructor.db` under the repository root.
  It makes the folder and the file at its first start, and it applies the migrations itself at every start. No
  command sets the database up.
- Git skips the folder `.local/`, so the file is never committed.
- That file is the default of the Development environment only, which is the environment the `dotnet run` step
  above starts the backend in. In any other environment the backend has no default: it does not start until the
  setting names a file, and its error names the setting.
- The setting `Database:Path`, or the environment variable `Database__Path`, names another file. The
  [host's docs](src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md) say how
  a path is resolved.
- When the backend cannot make or open the file, it does not start: it ends with an exit code other than zero, and
  one error line of its log names the full path of the file.
- When a start was killed during a migration, the next start can wait on the migration lock that the killed one
  left in the file, and never begins to listen. Stop the backend and delete the file, with the `-shm` and `-wal`
  files beside it. The next start makes a new one. The file holds only the data of this machine's local run.

## Build and check

Backend, from the repository root:

```sh
dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release
dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release
```

Frontend, from `src/frontend/user-app/`:

```sh
pnpm install --frozen-lockfile
pnpm check
```

[Verification](docs/workflow/verification.md) lists every check and what CI runs.
