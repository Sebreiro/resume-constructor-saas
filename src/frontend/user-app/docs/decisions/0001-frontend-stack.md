# 0001 Frontend stack

Status: Accepted

Note, 2026-12-30:
[0002 Development and browser tests use the real backend](0002-dev-and-e2e-use-the-real-backend.md) replaces one
statement of this record: that MSW answers the calls in development and in tests. MSW now answers them in the
component tests only; in development and in the browser tests the calls go to the real backend. The rest of this
record stands, and its text is left as it was written.

## Context

Resume Constructor needs a browser client for a .NET backend. The frontend of the LangProj repository already has a
complete stack for exactly this shape of app, a static single-page app that talks to a .NET API, together with the
rules, the checks and the proofs that keep it consistent. Each part of that stack was chosen there against written
criteria and checked against primary sources. Choosing each part again here would repeat that work and would produce
a second, slightly different set of rules to maintain.

## Decision

The app takes the LangProj frontend stack as one set:

- TypeScript in strict mode, React, and Vite building a static single-page app. There is no server rendering and no
  meta-framework.
- pnpm as the package manager, with exact dependency versions, a frozen lockfile and dependency build scripts off.
- One data chain: the OpenAPI contract in `contract/`, the client, the Zod schemas and the mocks generated from it
  by orval, ky as the transport, TanStack Query for server state, and MSW answering the calls in development and in
  tests. Request failures go through one typed error family.
- TanStack Router with code-based routes and typed search params.
- Client state lives in the URL, in React state and in React context. A state library is added only when state
  shared between features appears, and that gets its own decision record.
- CSS Modules with custom properties for the design tokens.
- Tests in two places: component tests beside the file they test, run by Vitest in a real browser, and whole-app
  tests in `e2e/`, run by Playwright on Chromium, Firefox and WebKit.

The code rules, the rule matrix, the custom lint rules and the tooling proofs come with the stack. The rules that
covered only LangProj's HTML prototype and its devcontainer are not taken, because this repository has neither.

## Consequences

- The app starts with every check of the LangProj frontend already working: `pnpm check` and the three CI jobs.
- The sample screen, the fake contract and the design tokens are placeholders from the source app. They are replaced
  when the first real feature and the product design arrive; the layers and the rules stay.
- A form library is not part of this set. It is chosen in its own decision record when the first form is built.
- A change to one part of the stack is a new decision record here; this repository does not follow later changes in
  LangProj automatically.
