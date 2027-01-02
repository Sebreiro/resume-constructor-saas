# 0002 Development and browser tests use the real backend

Status: Accepted, 2026-12-30

Amended by the backend's record
[0007 Google sign-in through an identity port](../../../../backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md):
the dev server forwards a second path, `/dev/google-stand-in/`, to the same backend, in development only. The
backend serves the local stand-in of Google sign-in there, so its page opens on the app's own origin and passes the guard of the browser tests.
`tooling/dev-server-forward.test.ts` pins the two forwarded paths.

## Context

Until now the app had no backend to call. [Record 0001](0001-frontend-stack.md) therefore let the mock worker (MSW)
answer every API call in development and in tests, and the app docs said that `pnpm dev` needs no backend. The
browser tests in `e2e/` ran against the same mocks.

The backend now serves its first product route, `GET /api/service-status`. It reads the SQLite database file through
EF Core, and the first screen of the app shows what it answers. A mocked answer on that screen proves nothing about
the backend, the published contract or the database. The product also has to open at one local address, although two
programs run: the backend and the web app.

## Decision

- **Development.** The dev server (`pnpm dev`, `http://localhost:5173`) forwards every request whose path starts
  with `/api/` to the backend. The target is one setting of the dev server, the environment variable `BACKEND_URL`.
  Its default is `http://localhost:5080`, the address of the backend's launch profile. The page calls only its own
  origin and never the backend's own address.
- **Browser tests.** The tests in `e2e/` start both programs themselves: the backend on port 5081, in the
  Development environment, with a new SQLite file in the temp folder for every run, and the built app on port 5174.
  `vite build` makes it at the start of the run, and `vite preview` serves it with the forwards of the dev server to
  that backend. They never use a program that is already running, so a developer's own backend,
  dev server and database are not touched. The run starts when the status route of that backend answers. Every API
  call of a page goes to the real backend through the app's own origin, and the guard of `e2e/fixtures.ts` still
  fails a test on a request to any other origin.
- **Mock code.** The mock worker runs only in the component tests: their test project serves `public-dev/`, and
  their setup file starts the worker. The app's entry imports no mock code, the dev server and the build have no
  public folder, and the page no longer reads a `mock` search parameter. The mock scenarios stay for the component
  tests, where the checking, not-ready and failed states of a screen are proven.
- **The monitoring route.** Nothing changes: no frontend source file names it, and the app never calls it.

This record replaces two statements. The first is the statement of record 0001 that MSW answers the calls in
development and in tests: MSW now answers them in the component tests only. The second is the statement of the app
docs that `pnpm dev` needs no backend. The rest of record 0001 stands. The rules
[F-12](../rule-matrix.md#f-12) and [F-13](../rule-matrix.md#f-13) carry the changed texts.

## Consequences

- What it costs: `pnpm dev` needs a running backend, and without one the status request of the first screen fails. A
  machine that runs the browser tests needs the .NET SDK, and so does the CI `e2e` job, which builds the backend
  before the tests. The browser tests start more slowly, because the backend starts first; on a developer's machine
  the first start also builds it.
- What it buys: every run of the browser tests exercises the published contract, the production build, the forwards,
  EF Core and a real SQLite file. A contract that the backend and the generated client read differently fails a browser
  test.
- The browser tests opened the app on the dev server at first. Each page load then asked for about 550 single files, and
  on a busy machine the load alone could take most of the time a test has. With the built app the same tests took
  less than half the time (Phase 4: 5.6 and 2.5 minutes for the tests of the library in two engines).
- The browser tests cannot hold or fail a request of the real backend on purpose. The states that need it are
  proven in the component tests, with the mock scenarios.
- Ports 5081 and 5174 must be free when the browser tests start. A taken port fails the run; no running program is
  reused or stopped.
- Every run of the browser tests keeps its database in a temp folder of its own and removes that folder when the run
  ends, after the backend has stopped, so no database file stays on the machine.
- A browser that opened the app while the dev server still served the mock worker can still hold that service
  worker. A developer unregisters it once, in the developer tools of the browser.
- The forward exists in the dev server, and in the server of the browser tests that takes it over. It is not part of
  the production build. How the built app and the
  backend share one address in production is decided with the production run.
