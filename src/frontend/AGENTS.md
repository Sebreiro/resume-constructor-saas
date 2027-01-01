# Frontend — Agent Guide

The frontend is one TypeScript client app, a React single-page app built by Vite. Open only the docs the task
needs. The [root guide](../../AGENTS.md) has the repository-wide rules and the index of every doc.

## What lives here

| Folder      | What it holds                                                   |
| ----------- | --------------------------------------------------------------- |
| `user-app/` | The browser app: its source, its checks, its tests and its docs |

## Docs

- [Frontend web app docs](user-app/docs/README.md): the app's responsibility, its structure, the steps for a further
  kind of library item, its commands, its CI jobs and its decision records.
- [Frontend code rules](user-app/docs/rules.md): every rule of the app's code, each with its enforcement.
- [Frontend rule matrix](user-app/docs/rule-matrix.md): how each rule is enforced and proven, and its exemptions.

Run the app's checks from `user-app/`: `pnpm check` runs every check except the e2e tests, and `pnpm check:full`
adds the e2e tests on Chromium, Firefox and WebKit. The [app docs](user-app/docs/README.md) list every command.

The app runs against the real backend: `pnpm dev` serves it on `http://localhost:5173` and forwards `/api/` to the
backend, so the backend has to run too. It also forwards `/dev/google-stand-in/`, the page of the local stand-in
for Google sign-in, which the backend serves in development only. The
[README](../../README.md#start-the-product) has the steps that start both.
