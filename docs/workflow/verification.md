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

The `frontend` workflow also runs on a backend change because its browser tests start the real backend. Every job
has a timeout, read-only permissions and actions pinned to a commit. No job uses a container or Docker.

## Local runs on Windows

The frontend tooling proofs were written for Linux, where CI runs them. On Windows a few of them fail for reasons
that are not defects of the code under test: they create symbolic links, which need Developer Mode, and they
start `pnpm` as a child process without a shell, which Windows cannot do. `pnpm run check:static` then stops at
`test:tooling` or at `generate:check`. Run the remaining package scripts one by one, or rely on CI for those proofs.
