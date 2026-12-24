# Verification

Run the checks of the area you changed before you open or update a pull request. CI runs the same commands, so a
green local run means a green CI run, apart from what the last section lists.

## Backend

From the repository root. The solution is `src/backend/resume-constructor-core/ResumeConstructor.Core.slnx`.

| Step | Command |
|------|---------|
| Restore exactly the locked packages | `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode` |
| Build; every rule violation is an error | `dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-restore` |
| Run every test project | `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build` |

After a change to package versions, run `dotnet restore --force-evaluate` once and commit the changed
`packages.lock.json` files. [Testing](../../src/backend/docs/testing.md#coverage-gate) shows how to measure the
coverage gate locally.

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

## What CI runs

| Workflow | Runs on | Jobs |
|----------|---------|------|
| `backend` | Every pull request and every push to `main` | `fast`: build, architecture tests, analyzer tests with their coverage gate. `integration`: integration tests with the coverage gate of the product assemblies |
| `frontend` | A pull request or a push to `main` that changes the app or its workflow files | `static`: `pnpm run check:static`. `component`: `pnpm run test:component`. `e2e`: `pnpm run test:e2e` on Chromium, Firefox and WebKit |

Every job has a timeout, read-only permissions and actions pinned to a commit.

## Local runs on Windows

The frontend tooling proofs were written for Linux, where CI runs them. On Windows without Developer Mode a few
of them fail for reasons that are not defects of the code under test: they create symbolic links, and they start
`pnpm` as a child process without a shell. `pnpm run check:static` then stops at `generate:check` or at
`test:tooling`. Run the remaining package scripts one by one, or rely on CI for those proofs.
