---
phase: 01-local-run-and-interface-languages
plan: 12
subsystem: ui
tags: [react, tanstack-query, tanstack-router, i18next, msw, vitest, css-modules, rule-matrix]

# Dependency graph
requires:
  - phase: 01-local-run-and-interface-languages
    provides: "Plan 11: serviceStatusQueryOptions(), the four mock scenarios and the display state as a kind and a trace id; plan 02: the i18n module with initI18n, I18nProvider, useTranslation, setLanguage and LanguageSwitcher; plan 08: the page shell with the main landmark and the page box"
provides:
  - "The feature src/features/start/ with StartScreen: the title, one sentence and one status line with four states"
  - "The start namespace of the translation files in English and Spanish: title, sentence, status.checking, status.ready, status.notReady"
  - "PageHeader in src/app/page-header.tsx: the banner landmark with the product name and the language select, above main on every route"
  - "initI18n() awaited in main.tsx before the first render, and I18nProvider around the router in app.tsx"
  - "The mock scenario loading as a hold that a reset of the scenarios and a stop of the worker release, with three tests of it"
  - "Row F-14 of the rule matrix with the failed-state test of the start screen as a proof"
affects: [01-13, start-screen, page-header, mock-worker, frontend-docs]

# Actuals: chars/4 over the changed lines of the realized diff (60104 characters in 21 paths)
actuals:
  tokens: 15026
  tasks: 3
  commits: 9
plan_head_before: 9c437487759a4e24ef9b3f104fdcec11a365df94
plan_head_after: c3cd502bdb5c02db2d931c4189c0cf5e40038b6b

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A screen remembers the last answer of its query, so its message stays while a later request runs: a query that failed with no data loses its error as soon as it is asked again"
    - "A mock scenario that never answers holds its request in a list; a reset of the scenarios and a stop of the worker release the list, so no test leaves a request the worker's stop waits for"
    - "A test whose title is a proof of the rule matrix and is longer than the line limit puts the title as a string literal on its own line inside test(, with the body in a named function"
    - "A test that renders the whole app empties the app's one query cache before the render, after the screen of the test before it is unmounted"
    - "A long-text truth is proven by geometry in a narrow box: line count from the height and the line height, scrollWidth against clientWidth, and the place of one box against another"

key-files:
  created:
    - src/frontend/user-app/src/features/start/index.ts
    - src/frontend/user-app/src/features/start/start-screen.tsx
    - src/frontend/user-app/src/features/start/start-screen.module.css
    - src/frontend/user-app/src/features/start/start-screen.test.tsx
    - src/frontend/user-app/src/features/start/use-abort-reask.ts
    - src/frontend/user-app/src/shared/i18n/locales/en/start.json
    - src/frontend/user-app/src/shared/i18n/locales/es/start.json
    - src/frontend/user-app/src/app/page-header.tsx
    - src/frontend/user-app/src/app/page-header.module.css
  modified:
    - src/frontend/user-app/src/shared/i18n/resources.ts
    - src/frontend/user-app/src/app/main.tsx
    - src/frontend/user-app/src/app/app.tsx
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/src/app/root-layout.tsx
    - src/frontend/user-app/src/app/app.test.tsx
    - src/frontend/user-app/src/api/mock-scenarios.ts
    - src/frontend/user-app/src/api/mock-worker.ts
    - src/frontend/user-app/src/api/mock-worker.test.ts
    - src/frontend/user-app/docs/rule-matrix.md
    - src/frontend/user-app/docs/README.md
    - .planning/WINDOWS.md

key-decisions:
  - "The mock scenario loading holds its request instead of delaying it for ever; a reset of the scenarios and a stop of the worker answer every held request with the ready body, so the worker can stop"
  - "The start screen keeps its last answer while a later request runs, so Try again leaves the message in place and the line does not jump back to the checking text"
  - "A failed request wins over an earlier answer: a query that holds the ready answer and then fails shows the failure"
  - "The message is the only content of the status or alert region; the node is replaced when its role changes, so a change from a calm state to a failure is a new alert"
  - "The page header has its own CSS module and root-layout.module.css is unchanged: the header is a sibling before main, so the page box keeps its place"
  - "The shell tests empty the app's query cache before each render, not in a hook after each test"

patterns-established:
  - "A feature is a folder under src/features/ with one index.ts; the route tree imports the screen through it"
  - "A screen takes a kind and a trace id from the api module and picks every sentence by key: its own namespace for its own states, common for the request texts"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "The header shows the product name and the language select in the first paint, while the status request is still pending, and it is a banner above main with no heading and no link"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/app.test.tsx#a banner above main holds the product name and the language select while the status is pending"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/app/app.test.tsx#the header is a quiet bar: full width, not sticky, with the product name in 15 px bold on one line"
        status: pass
    human_judgment: true
    rationale: "The tests prove roles, texts, colours and geometry. Whether the header looks right is a judgement for a person."
  - id: D2
    description: "At 320 px the header row wraps in both languages, the product name stays on one line, the select keeps one width in both languages and is not clipped, and the page has no horizontal scroll; at 1280 px the product name starts where the screen title starts"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/app.test.tsx#at 320 px the header wraps in both languages, with the product name on one line and no scroll"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/app/app.test.tsx#at 1280 px the product name lines up with the screen title and the select ends the row"
        status: pass
    human_judgment: false
  - id: D3
    description: "The title and the sentence wrap, the sentence is at most 560 px wide, and nothing is cut off"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#the screen has one h1 with the title, the sentence 8 px under it and the status 24 px lower"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#the title and the sentence wrap in a 320 px window, with no horizontal scroll"
        status: pass
    human_judgment: false
  - id: D4
    description: "While no answer has arrived the status line shows the checking text, and when the backend answers ready it shows the ready text, each in a status region with no button, in English and in Spanish"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#the %s state shows its text in a status region, with no button and no alert (rows checking and ready)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Not ready and each of the four failed kinds show their own text and Try again, with the trace id when the server sent one; the title and the detail of a problem body are never shown"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#the not-ready state shows its text in an alert, with Try again and no trace id"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#the failed state shows its translated text, the trace id and Try again, and no text of the problem body"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#the %s kind shows its own text and Try again, with no trace id (rows offline, timedOut, invalidResponse)"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#a status value outside the contract shows the invalid-response text"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#a trace id with markup is shown as text"
        status: pass
    human_judgment: false
  - id: D6
    description: "A long message wraps, the dot stays beside its first line, and a long trace id breaks inside the id and never widens its box"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#a long message wraps and the dot stays beside its first line"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#a long trace id breaks inside the id and never widens its box"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#the %s scenario draws its 8 px dot, hidden from assistive technology (four rows)"
        status: pass
    human_judgment: true
    rationale: "The truths are proven by geometry in a 160 px box, not by inspection. Whether the status line looks right is a judgement for a person."
  - id: D7
    description: "While its request runs the Try again button is disabled and the current message stays; when the new request fails the failure stays and the button is enabled again; when it succeeds the ready text shows"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#while Try again runs after the %s answer the button is disabled and the message stays (rows failed and not-ready)"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#when the request of Try again fails the failure stays and the button is enabled again"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#when the request of Try again succeeds the ready text shows, with no trace id and no button"
        status: pass
    human_judgment: false
  - id: D8
    description: "The button grows with its label, which stays on one line"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#the Try again button grows with its label and keeps it on one line"
        status: pass
    human_judgment: false
  - id: D9
    description: "An aborted request is not a failure: the screen stays on the checking text and asks again once; when that request is aborted too it shows the failed kind and asks no more"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#an aborted request shows the checking line, not a failure"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#an aborted request is asked again once and shows the answer"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#when the re-ask is aborted too, the screen shows the failed kind and asks no more"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#Try again after the re-ask was aborted too asks again and shows the ready text"
        status: pass
    human_judgment: false
  - id: D10
    description: "The start screen at / shows the product name, one sentence, the language select and one status line, in English and in Spanish, and switching the language changes every text at once with no new request"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/app.test.tsx#the start screen renders at the root route inside the main landmark"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/app/app.test.tsx#choosing Español in the header changes the screen title and the select label at once"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/features/start/start-screen.test.tsx#setLanguage changes every text of a rendered screen at once, with no new request"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/app.spec.ts#the app shell renders into the root element (Chromium only; it runs main.tsx with the awaited initI18n)"
        status: pass
    human_judgment: false
  - id: D11
    description: "The mock scenario loading never answers, and a reset of the scenarios and a stop of the worker release the request it holds"
    requirement: "I18N-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/mock-worker.test.ts#the loading scenario on the page never answers"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/mock-worker.test.ts#a reset of the scenarios answers the request that the loading scenario holds"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/mock-worker.test.ts#a stop of the worker answers the held request and does not wait for it"
        status: pass
    human_judgment: false
  - id: D12
    description: "Row F-14 of the rule matrix names the start screen and has its failed-state test as a proof, and the app docs describe the screen, the header and the shell files"
    verification:
      - kind: other
        ref: "corepack pnpm run check:matrix (exit 0) and corepack pnpm exec prettier --check docs (exit 0)"
        status: pass
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class \"*MarkdownLinkTests\" \"*AgentIndexTests\" \"*ProjectDocumentationTests\" (11 tests, all passed)"
        status: pass
    human_judgment: true
    rationale: "The checks prove that the proof exists and the docs are formatted and linked. Whether the wording of the docs is right is a reading judgement."

# Metrics
duration: 46min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 12: Start screen Summary

**The web app has its first screen: the start screen at `/` reads the service status and shows it in one status line with four states, a page header carries the product name and the language select, and every text comes from the translation files in English and Spanish. The mock scenario `loading` can now be stopped, and has its tests back.**

## Performance

- **Duration:** 46 min
- **Started:** 2026-12-30T17:43:23Z
- **Completed:** 2026-12-30T18:29:00Z
- **Tasks:** 3
- **Files changed:** 21 paths: 9 created, 12 changed

## Accomplishments

- `src/features/start/` holds the start screen in five files. `StartScreen` asks for the service status once
  through `serviceStatusQueryOptions()` and shows the title, one sentence and one status line: checking and
  ready in a `status` region, not ready and a failed request in an `alert` with "Try again", and the trace id
  line when the server sent one. Not ready is an answer, not an error.
- The screen gets a kind and a trace id from `toRequestDisplayState` and picks every sentence by key. Its own
  texts are the new `start` namespace (`locales/en/start.json`, `locales/es/start.json`); the request texts are
  in `common`. No text of a problem body reaches the page.
- `use-abort-reask.ts` is the hook of the removed sample feature, byte for byte (blob `908b5a1` in both places).
- `PageHeader` is the page's `banner`: the product name at the left, the language select at the right, wrapping
  in a narrow window. `RootLayout` renders it above `main` on every route.
- `main.tsx` starts the mock worker in development, then awaits `initI18n()`, then renders. `app.tsx` wraps the
  router in `I18nProvider`. `router.tsx` renders `StartScreen` at `/`.
- The mock scenario `loading` holds its request. A reset of the scenarios and a stop of the worker answer the
  held request with the ready body, so the worker can stop. Three tests prove it, and the open entry of
  `.planning/WINDOWS.md` is marked fixed.
- Row F-14 of the rule matrix names the start screen and has its failed-state test as a proof. The app's
  `docs/README.md` describes the first screen, the header and the shell files.

## Task Commits

Tasks 1 and 2 are test-first, so each has a test commit before its implementation commit. The first two commits
close the gap that plan 11 left, before Task 1, because the tests of the start screen use the `loading`
scenario.

0. **The loading scenario (the gap of plan 11)**
   - `26ab8a7` (test) three tests of the loading scenario; one fails because a reset does not release the request
   - `e7d293c` (fix) the scenario holds its request and releases it on a reset and on a stop; the ledger entry
   - `7cb576c` (refactor) two helpers replace the lines that the two new tests repeated
1. **Task 1: The start screen with its status line**
   - `a5cc01b` (test) 28 tests of the screen against a signature that renders nothing
   - `aca1638` (feat) the texts, the namespace, the hook from history, the screen and its styles
2. **Task 2: The screen on its route under a page header**
   - `37ae4a6` (test) six new shell tests; the two page box tests are unchanged
   - `52e7a19` (test) the shell tests empty the query cache before each render
   - `97bdd6b` (feat) the header, the route, the provider and the start of the translations
3. **Task 3: Row F-14 and the app docs**
   - `c3cd502` (docs) the proof and the scope of row F-14, and two sections of the app docs

## Test-first record

| Step | Target test | Evidence | Assessment |
|------|-------------|----------|------------|
| Gap red | `a reset of the scenarios answers the request that the loading scenario holds` | JUnit report, exit 1, 14 cases: 2 failed, 12 skipped; classifier `RED_EVIDENCE_OK` | The target failed on its assertion: `expected 'waiting' to be 'settled'`. The second failure is the file's stop hook, which follows from the hung stop |
| Gap green | `vitest run --project component src/api` | exit 0, 50 of 50 in 5 files, 2.5 s, no hook timeout | - |
| Task 1 red | `the failed state shows its translated text, the trace id and Try again, and no text of the problem body` | JUnit report, exit 1, 28 collected: 1 failed, 27 skipped by the title filter; `RED_EVIDENCE_OK` | The target failed on its first assertion: no `alert` on the page, because the screen rendered nothing. A run of the whole file: 28 of 28 failed. No load, import or fixture fault |
| Task 1 green | the plan's verify command | exit 0: type check, 28 of 28, translation check passed | - |
| Task 2 red | `the start screen renders at the root route inside the main landmark` | JUnit report, exit 1, 8 collected: 1 failed, 7 skipped; `RED_EVIDENCE_OK` | The target failed on its assertion: `main` held no heading. A run of the whole file: 6 failed, 2 passed (the two page box tests) |
| Task 2 green, first run | the plan's verify command | **failed**: 8 tests, 1 failed, 7 passed | `a banner above main ... while the status is pending` passed alone and failed in the file: it started with the ready answer of the test before it. See "Deviations", item 3 |
| Task 2 green, final | the plan's verify command | exit 0, 8 of 8, run twice | - |

The evidence files are under `.gsd/tdd-evidence/01-12/` of the worktree, which git ignores; this table is the
record that stays.

## Files Created/Modified

- `src/frontend/user-app/src/features/start/start-screen.tsx` - `StartScreen`, the status block, the memory of
  the last answer and the pick of a text by its key
- `src/frontend/user-app/src/features/start/start-screen.module.css` - the sentence, the status block, the dot,
  the trace line and the button
- `src/frontend/user-app/src/features/start/start-screen.test.tsx` - 28 tests: states, languages, "Try again",
  aborts, geometry
- `src/frontend/user-app/src/features/start/use-abort-reask.ts` - the re-ask hook, unchanged from history
- `src/frontend/user-app/src/features/start/index.ts` - the feature's public API
- `src/frontend/user-app/src/shared/i18n/locales/{en,es}/start.json`, `resources.ts` - the `start` namespace
- `src/frontend/user-app/src/app/page-header.tsx`, `page-header.module.css` - the page header
- `src/frontend/user-app/src/app/{main,app,router,root-layout}.tsx` - the wiring of the shell
- `src/frontend/user-app/src/app/app.test.tsx` - 8 tests: the route, the page box, the header
- `src/frontend/user-app/src/api/mock-scenarios.ts`, `mock-worker.ts`, `mock-worker.test.ts` - the hold of the
  loading scenario, its release, and three tests (13 tests in the file)
- `src/frontend/user-app/docs/rule-matrix.md`, `docs/README.md` - row F-14 and the app docs
- `.planning/WINDOWS.md` - entry 1 marked fixed

## Decisions Made

- **The loading scenario is a hold, not an endless delay.** See "Deviations", item 1.
- **The screen remembers its last answer.** TanStack Query sets a query that failed with no data back to
  pending, with no error, as soon as it is asked again. Without a memory the line would jump to the checking
  text while "Try again" runs, and the UI-SPEC says the current message stays. The memory is state derived
  during render, compared by kind and trace id.
- **A failed request wins over an earlier answer.** When a query holds the ready answer and a later request
  fails, the line shows the failure. Showing "ready" beside a request that just failed would be the less safe
  reading.
- **The region holds the message only.** The dot is hidden from assistive technology, and the trace id line and
  the button are outside the region. The message node is replaced when its role changes.
- **The header has its own CSS module.** `root-layout.module.css` is in the plan's file list and did not need a
  change: the header is a sibling before `main`, and the two page box tests pass as they were.
- **A long proof title sits on its own line.** The title of the failed-state test is 104 characters. As a
  string literal on its own line inside `test(`, with the body in a named function, it passes the 120 character
  limit and Prettier, and the matrix check still finds it.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The loading scenario could not be stopped (the gap plan 11 left)**
- **Found during:** before Task 1, on the caller's instruction to close the gap
- **Issue:** a request that the `loading` scenario held made the stop of the mock worker wait until the hook
  timed out after 30 s. The cause: the stop of the MSW worker asks the worker script to close the page's
  client, and the script answers only after every request of that page has settled. A request inside a handler
  that delays for ever never settles, and neither an abort of the fetch nor a cancel of the query ends it. The
  tests of the old sample screen passed by a race: the reset in the after-each hook ran before the request
  reached the handler lookup, so the default handler answered it. A test in a copy of that commit proved it:
  after an immediate reset the screen showed the ready greeting.
- **Fix:** the scenario's handler waits on a promise kept in a list and then answers with the ready body.
  `resetMockScenarios()` and `stopMockWorker()` release the list. No timeout, hook or check was changed.
- **Files modified:** `src/api/mock-scenarios.ts`, `src/api/mock-worker.ts`, `src/api/mock-worker.test.ts`,
  `.planning/WINDOWS.md`. All four are outside the plan's file list.
- **Verification:** `vitest run --project component src/api`: 50 of 50 in 2.5 s; `gsd-tools windows fixed 1`
- **Commits:** `26ab8a7`, `e7d293c`

**2. [Rule 1 - Bug] The duplication check found a clone in the two new loading tests**
- **Found during:** Task 1 (the duplication check, run as a targeted check)
- **Issue:** the two tests of item 1 repeated 8 lines; the check allows none.
- **Fix:** two helpers, `sendHeldRequest` and `expectReleased`. No assertion changed.
- **Files modified:** `src/api/mock-worker.test.ts`
- **Verification:** `pnpm run duplication`: 0 clones; the file's 13 tests pass
- **Commit:** `7cb576c`

**3. [Rule 1 - Bug] A shell test started with the answer of the test before it**
- **Found during:** Task 2, first green run
- **Issue:** `app.test.tsx` emptied the app's one query cache in a hook after each test. The render library
  unmounts a screen only before the next test, so the screen was still mounted; the reset of the language in the
  setup file rendered it again, it asked again, and the cache held the ready answer when the next test started.
  A printout of the cache before the render confirmed it.
- **Fix:** the render helper of the file empties the cache before each render. No assertion changed.
- **Files modified:** `src/app/app.test.tsx`
- **Verification:** the file passes 8 of 8, twice in a row
- **Commit:** `52e7a19`

### Other differences from the plan's text

- **One shell test was replaced.** `the app shell renders the main landmark at the root route` asserted that
  `main` holds no heading. It cannot pass with a screen at `/`, and the plan's behaviour list names its
  successor, `the start screen renders at the root route inside the main landmark`. No row of the rule matrix
  named the old title.
- **`root-layout.module.css` is unchanged**, see "Decisions Made".
- **Commits:** the plan's three tasks have five commits, the gap has three, and one more fixes the shell test.

## Verification

Run on the last commit `c3cd502`, unless the row says otherwise:

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | exit 0 |
| `corepack pnpm exec vitest run --project component --coverage src/features/start src/app src/api src/shared/i18n` | 110 of 110 in 10 files; lines 99.39 %, branches 95.89 % of the files these tests load |
| `corepack pnpm run check:translations` | passed |
| `corepack pnpm run check:matrix` | passed |
| `corepack pnpm exec prettier --check docs`, `corepack pnpm run format:check` | exit 0 each |
| `corepack pnpm run lint` (`eslint --max-warnings 0 .`) | exit 0 |
| `corepack pnpm run duplication` | 0 clones |
| `corepack pnpm run check:file-names`, `check:no-backend-calls`, `check:suppressions` | exit 0 each (on the tree of `97bdd6b`) |
| `corepack pnpm run build`, then `check:dist` | built; `dist/` holds no mock code (on the tree of `97bdd6b`) |
| `playwright test e2e/app.spec.ts --project chromium` | 1 of 1; the dev server it started is gone, port 5173 has no listener |
| Backend documentation tests (three classes of the architecture tests) | 11 of 11 |
| `git ls-files src/frontend/user-app/src/features/start` | 5 lines |
| `use-abort-reask.ts` against its last content in history | no difference |
| `corepack pnpm install --frozen-lockfile` | exit 0, `package.json` and the lockfile unchanged |

Not run, and why:

| Check | Why |
|-------|-----|
| `pnpm check`, `pnpm check:full`, the whole component suite with its coverage thresholds | The caller runs them at the end of the phase |
| `pnpm run test:tooling` | Not changed by this plan; part of it cannot run on this Windows machine |
| `e2e/foreign-origin-guard.spec.ts`, and any e2e test on Firefox and WebKit | Not changed by this plan; the caller runs the e2e suite at the end of the phase |
| The whole backend suite | Not changed by this plan |

## Threat Model

- T-01-30: the screen has no path from a server text to the page. It reads `query.error` only through the
  mapper and picks each sentence by key. The failed-state test asserts, in English and in Spanish, that the
  title and three parts of the detail of the mock problem body are not on the page. A status value outside the
  contract shows the invalid-response text and not the value.
- T-01-34: the trace id reaches the page as a React text node through the one placeholder of
  `request.traceId`. A test with `<img ...>` as the id shows it as text and finds no `img`. A 64 character id in
  a 160 px box wraps to more than two lines and does not widen the box.
- T-01-SC: no package was added. `corepack pnpm install --frozen-lockfile` installed the committed lockfile.

No surface outside the threat model was added: no endpoint, no auth path, no file access. The hold of the
loading scenario exists only in mock code, which the production build does not hold (`check:dist`).

## Issues Encountered

- **Translation keys are still not type-checked in test files.** `tsconfig.test.json` does not include
  `src/**/*.d.ts`. That file is outside this plan's file list, so it is left as it is and reported here. The
  tests of this plan compare against texts written out in the test files, so they do not depend on it.
- Nothing else. No package was installed, no check was weakened, and no commit skipped the hooks.

## Notes for the next plans

- The dev server still answers from the mock worker. `?mock=loading` on the dev page still never answers:
  nothing resets the scenarios there. In tests the held request is answered with the ready body on a reset and
  on a stop.
- `main.tsx` awaits the mock worker in development and then `initI18n()`. `main.tsx` is outside the coverage
  figures; `e2e/app.spec.ts` is the test that runs it.
- A test that renders `App` must empty `queryClient` before the render, as `renderShellAtRoot` in
  `app.test.tsx` does.
- The start screen's texts for a browser test: the `status` region holds exactly the message; the `alert`
  region too; the trace id line is a `p` after the message line; "Try again" is the only button of `main`.

## For the owner

- **The look of the header and of the status line** follows the UI-SPEC and is checked by tests for roles,
  texts, colours and geometry only. Whether it looks right is a judgement for a person; the build assumes the
  UI-SPEC is right.
- **The three long-text truths** (the dot beside the first line, the trace id that breaks anywhere, the button
  that grows with its label) are proven by geometry assertions in a 160 px box, not by inspection.
- **The Spanish texts of the start screen** are the drafts of the UI-SPEC. A reader of Spanish should confirm
  them.
- **The loading scenario now answers when it is released.** It still never answers on its own. This changes
  mock code only.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 13 can point the dev server and the browser tests at the real backend: the screen, the header and the
  texts are in place.
- The requirement `I18N-01` is shared with other plans of the phase, so it is not marked complete in
  `REQUIREMENTS.md` here; the caller settles it after the wave.
- Open: the include of `src/**/*.d.ts` in `tsconfig.test.json`.

## Self-Check: PASSED

- The nine created files exist on disk and in the index.
- The nine commits `26ab8a7`, `e7d293c`, `7cb576c`, `a5cc01b`, `aca1638`, `37ae4a6`, `52e7a19`, `97bdd6b` and
  `c3cd502` are ancestors of `HEAD`.
