# Verification

Run the checks of the area you changed before you open or update a pull request. CI runs the same checks and adds
the backend's coverage gate, which [testing](../../src/backend/docs/testing.md#coverage-gate) shows how to measure
locally. A green local run with the gate, on a working tree with no untracked files, means a green CI run, apart
from what the last section lists.

## Backend

From the repository root. The solution is `src/backend/resume-constructor-core/ResumeConstructor.Core.slnx`.

| Step | Command |
|------|---------|
| Restore exactly the locked packages | `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode` |
| Build; every rule violation is an error | `dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-restore` |
| Run every test project | `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build` |

The tests need no container and no database server. A test that needs a database gets its own SQLite file in the
temp folder of the machine, as [testing](../../src/backend/docs/testing.md) describes.

After a change to package versions, run
`dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --force-evaluate` once and commit
the changed `packages.lock.json` files.

## Frontend

From `src/frontend/user-app/`.

| Step | Command |
|------|---------|
| Install exactly the locked packages | `pnpm install --frozen-lockfile` |
| Download the browsers, once | `pnpm run browsers` |
| Every check except the e2e tests | `pnpm check` |
| Every check and the e2e tests on three engines | `pnpm check:full` |

`pnpm run fix` formats the files and applies the lint fixes that are safe. The
[app docs](../../src/frontend/user-app/docs/README.md#commands) list the single checks.

The e2e tests start the backend and the dev server themselves, on ports 5081 and 5174, with a new SQLite file in
the temp folder. So `pnpm run test:e2e` and `pnpm check:full` need the .NET SDK and both ports free, and they
never use a backend, a dev server or a database that a developer has running.

## A changed HTTP contract

A change to a route, a DTO or an enum of the HTTP contract changes the document the backend publishes. The web app
keeps a committed copy of that document and generates its client from the copy, so the same pull request updates
both:

1. Start the backend, as the [README](../../README.md#start-the-product) says.
2. In `src/frontend/user-app/`, run `pnpm run contract:write`. It writes the published document into
   `contract/api.json`.
3. Run `pnpm run generate` there, and commit the copy with the generated client and mocks.

The backend's integration tests fail when the copy differs from the document the backend serves, and the app's
`generate:check` fails when the committed generated files differ from what the copy gives. The app's rule
[F-11](../../src/frontend/user-app/docs/rules.md#the-generated-client-and-worker-are-committed-and-current) states
the flow.

## Docs

A change that touches only Markdown still runs the backend's architecture tests, because they check the links and
the index tree:

`dotnet test --project src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests -c Release`

A Markdown change under `src/frontend/user-app/` also runs `pnpm run format:check` and `pnpm run check:matrix`
there, because Prettier formats the app's docs and the rule matrix is a tool input.

## What CI runs

| Workflow | Runs on | Jobs |
|----------|---------|------|
| `backend` | Every pull request and every push to `main` | `fast`: build, architecture tests, analyzer tests with their coverage gate. `integration`: integration tests with the coverage gate of the product assemblies |
| `frontend` | A pull request or a push to `main` that changes the app, its workflow and action files, the workflow tests, the backend solution folder, `global.json` or the `setup-dotnet` action | `static`: `pnpm run check:static`. `component`: `pnpm run test:component`. `e2e`: the `setup-dotnet` action builds the backend, then `pnpm run test:e2e` on Chromium, Firefox and WebKit |

The `frontend` workflow also runs on a backend change because its browser tests start the real backend. The
backend tests that need a database use SQLite files in the temp folder of the runner. Every job has a timeout,
read-only permissions and actions pinned to a commit. No job uses a container, Docker or a database server.

## Local runs on Windows

The frontend tooling proofs were written for Linux, where CI runs them. On Windows a few of them fail for reasons
that are not defects of the code under test: they create symbolic links, which need Developer Mode, and they
start `pnpm` as a child process without a shell, which Windows cannot do. `pnpm run check:static` then stops at
`test:tooling` or at `generate:check`. Run the remaining package scripts one by one, or rely on CI for those proofs.
