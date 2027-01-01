---
phase: 03-google-sign-in
plan: 05
subsystem: ui
tags: [react, i18n, vitest, vite, dev-server, css-modules, google-sign-in]

# Dependency graph
requires:
  - phase: 02-accounts
    provides: the account texts, PasswordField, Button, useFormRequest, the api module's index, the dev server forward of /api/
provides:
  - The 33 new texts of the design contract (rows 80 to 112) and the changed verified text (row 54), in English and Spanish
  - A shown password with auto-capitalization, auto-correction and the spelling check off, in every password field
  - A shared button whose label stays on one line
  - leaveForProvider, the one function that assigns the window's location, with useLeaveForProvider and LeaveForProviderContext
  - The answer to assumption A4 - a component test stands in for the helper through the context, not through a replaced module
  - useFormRequest(page, progressKey?) with the exported type ProgressKey
  - The dev server forward of /dev/google-stand-in/, pinned by a tooling test
  - Amendment notes in records 0003 (repository) and 0002 (web app)
affects: [03-10, 03-12, 03-14, 03-16, 03-18, 03-19, 03-22]

# Actuals - chars/4 over the realized diff (49,974 characters)
actuals:
  tokens: 12500
  tasks: 3
  commits: 7
plan_head_before: ad21086d09b2b15c3d9f48e020edeb3aa6163dcd
plan_head_after: 6948a24b03603b14a3d467ff5462d2909c142e74

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A function a component test must not really run reaches the screens through a React context of the api module whose default value is the real function"
    - "A hook keeps the key of a text, never the text, so a message follows a language change"
    - "A setting of the dev server is pinned by a tooling test that imports vite.config.ts"

key-files:
  created:
    - src/frontend/user-app/src/api/leave-for-provider.ts
    - src/frontend/user-app/src/api/leave-for-provider.test.tsx
    - src/frontend/user-app/tooling/dev-server-forward.test.ts
  modified:
    - src/frontend/user-app/src/shared/i18n/locales/en/account.json
    - src/frontend/user-app/src/shared/i18n/locales/es/account.json
    - src/frontend/user-app/src/shared/ui/password-field.tsx
    - src/frontend/user-app/src/shared/ui/button.module.css
    - src/frontend/user-app/src/features/account/use-form-request.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/vite.config.ts
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/decisions/0002-dev-and-e2e-use-the-real-backend.md
    - src/frontend/AGENTS.md
    - docs/architecture/decisions/0003-one-address-and-the-api-contract.md

key-decisions:
  - "Assumption A4 is false here: replacing the helper's module with the test runner's module mock does not take effect, because the setup file of the component tests loads the api module before any test file. The fallback of the plan holds: a screen reads the function from useLeaveForProvider, and a test wraps the screen in LeaveForProviderContext with a stand-in."
  - "The progress key of useFormRequest is the exported union ProgressKey (form.sending, google.opening), in the manner of ProblemKey and FieldErrorKey; a form that needs another progress text adds its key to the union."
  - "The two amendment notes name the backend's record 0007 in plain words, without a link: that record is written by plan 02 of the same wave, and a link to a file that is not in this tree breaks the link rule."
  - "The guards of a shown password are passed after the screen's own props, so a screen cannot switch them back on for a shown password; a hidden password passes the screen's props unchanged."

patterns-established:
  - "Leaving the app: const leaveForProvider = useLeaveForProvider() in a screen; <LeaveForProviderContext value={standIn}> around the screen in a component test"
  - "RED evidence of a component test: the JUnit reporter, because a multi-line assertion message makes the TAP report unreadable for the evidence check"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The 33 new texts (rows 80 to 112) are in the account translation files in English and in Spanish, under the keys of the plan's table"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "corepack pnpm run check:translations"
        status: pass
    human_judgment: true
    rationale: "The texts were copied from the design contract's table by a script and both languages hold the same keys, but no committed test compares each text with the contract character for character, and the wording is a draft that waits for the owner."
  - id: D2
    description: "The verified text of the e-mail verification page has its third sentence in both languages, is at most 560 px wide and wraps"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/verify-email-screen.test.tsx#verified: the green dot, the message and the link to sign-in"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/verify-email-screen.test.tsx#the verified text follows the language"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/verify-email-screen.test.tsx#in a wide window the verified text is at most 560 px wide and wraps"
        status: pass
    human_judgment: false
  - id: D3
    description: "A password shown as text carries autocapitalize none, autocorrect off and spellcheck false; a hidden one carries none"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/shared/ui/password-field.test.tsx#a shown password carries the three guards against the keyboard, and a hidden one carries none"
        status: pass
    human_judgment: false
  - id: D4
    description: "The label of every shared button stays on one line"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/shared/ui/button.test.tsx#the label of a button stays on one line, in every variant"
        status: pass
    human_judgment: false
  - id: D5
    description: "One function moves the browser to the provider's address, and a component test stands in for it without the test page being unloaded"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/api/leave-for-provider.test.tsx#the helper assigns the window's location"
        status: pass
      - kind: automated_ui
        ref: "src/api/leave-for-provider.test.tsx#with no stand-in a screen gets the helper itself"
        status: pass
      - kind: automated_ui
        ref: "src/api/leave-for-provider.test.tsx#a component test stands in for the helper: the stand-in gets the address and the page stays"
        status: pass
    human_judgment: false
  - id: D6
    description: "An account form can show a progress text of its own while its request runs; without one it shows the sending text as before"
    requirement: ACCT-06
    verification:
      - kind: automated_ui
        ref: "src/features/account/use-form-request.test.tsx#a form that names a progress text of its own shows it while its call runs"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/use-form-request.test.tsx#a progress text of the form's own follows the language"
        status: pass
      - kind: automated_ui
        ref: "src/features/account/use-form-request.test.tsx#the sending text and a problem follow the language"
        status: pass
    human_judgment: false
  - id: D7
    description: "The dev server forwards /dev/google-stand-in/ to the backend as it forwards /api/, with no rewrite, and forwards nothing else"
    requirement: ACCT-06
    verification:
      - kind: unit
        ref: "tooling/dev-server-forward.test.ts#the dev server forwards exactly the product's routes and the stand-in's path"
        status: pass
      - kind: unit
        ref: "tooling/dev-server-forward.test.ts#each forwarded path goes to the backend as it came: one target, no changed origin and no rewrite"
        status: pass
      - kind: unit
        ref: "tooling/dev-server-forward.test.ts#the forward is a setting of the dev server only"
        status: pass
    human_judgment: false
  - id: D8
    description: "Records 0003 and 0002 carry an amendment note, and the app document, the frontend index and the comment of the browser test guard name both forwarded paths"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation (7 of 7)"
        status: pass
      - kind: other
        ref: "corepack pnpm exec prettier --check docs"
        status: pass
    human_judgment: false

# Metrics
duration: 24min
completed: 2026-12-31
status: complete
---

# Phase 3 Plan 05: The web app's ground for Google sign-in Summary

**The 33 texts of the phase in English and Spanish, a shown password the keyboard leaves alone, one-line button labels, the one function that leaves for the provider with a context a component test stands in through, a progress text of a form's own, and the dev server's second forwarded path with its documents**

## Performance

- **Duration:** 24 min
- **Started:** 2026-12-31T23:12:17Z
- **Completed:** 2026-12-31T23:36:17Z
- **Tasks:** 3
- **Files modified:** 21 (3 created, 18 changed), all of them files the plan lists

## Accomplishments

- Both `account.json` files hold the 33 new texts under the keys of the plan's table (`google.*`, `googleResult.*`,
  `googleSignUp.*`, `waysIn.*`, three new `problem.*` keys), and `verify.verified` is the text of row 54.
- `PasswordField` passes `autoCapitalize="none"`, `autoCorrect="off"` and `spellCheck={false}` only while the
  password is shown. The shared `Button` has `white-space: nowrap` on its base class.
- `src/api/leave-for-provider.ts` is the only file of `src` that assigns the window's location. It exports
  `leaveForProvider`, the type `LeaveForProvider`, `LeaveForProviderContext` and `useLeaveForProvider`, all through
  the api module's index.
- `useFormRequest(page, progressKey?)` shows the text of its key while a call runs. The default is `form.sending`,
  and every existing caller is unchanged.
- The dev server forwards `/dev/google-stand-in/` to the backend. `tooling/dev-server-forward.test.ts` pins the list
  of forwarded paths to exactly two, each with the one target and nothing else.
- Records 0003 and 0002 carry an amendment note; the app document, the frontend index and the comment of the browser
  test guard name both paths.

## How a component test intercepts the move to the provider

The plan's first choice does not hold. The fallback of the plan was built in Task 2.

**What was measured.** With `vi.mock(import("./leave-for-provider"), () => ({ leaveForProvider: vi.fn() }))` in the
test file, the function a component reaches through `@/api` is still the real one:

```
FAIL  src/api/leave-for-provider.test.tsx > a component test stands in for the helper: the stand-in gets the address and the page stays
AssertionError: expected false to be true // Object.is equality
  58|   expect(vi.isMockFunction(leaveForProvider)).toBe(true);
```

Three probes, removed again, narrowed the cause:

| Probe | Result |
|-------|--------|
| The helper's module replaced, the helper imported directly from `./leave-for-provider` and through `@/api` | Both are the real function |
| The index `@/api` replaced with a partial stand-in, the helper read in the test and in a second module | Both are the real function |
| A new module the setup file does not load, replaced and imported directly | The stand-in: the replacement works |

So the module mock of the test runner works in this repository, but not for a module of the api module:
`tooling/vitest-browser-setup.ts` imports `@/api` (the mock worker) before any test file, the page keeps that module,
and a later replacement has nothing to replace.

**The way that holds.** A screen never calls `leaveForProvider` by name. It reads the function from the hook, and a
test passes a stand-in through the context:

```tsx
// a screen
const leaveForProvider = useLeaveForProvider();
// ...
leaveForProvider(address);

// its component test
const standIn = vi.fn<LeaveForProvider>();
await render(
  <LeaveForProviderContext value={standIn}>
    <Screen />
  </LeaveForProviderContext>,
);
expect(standIn).toHaveBeenCalledExactlyOnceWith(address);
```

The test output of the proof, on the final tree:

```
Test Files  2 passed (2)
     Tests  30 passed (30)
```

(`src/api/leave-for-provider.test.tsx`, 3 tests, and `src/features/account/use-form-request.test.tsx`, 27 tests.)
With no provider the hook gives `leaveForProvider` itself, so the app needs no provider.

## Task Commits

Each task was built test first and committed in two steps:

1. **Task 1: The texts in both languages and the two shared parts**
   - `8b72898` test: failing tests for the shown-password guards, the one-line button label and the new verified text
   - `3a095bb` feat: the texts, the password guards, the button rule, the verified text in the browser steps
2. **Task 2: The helper that leaves for the provider, and the progress text of a request**
   - `9e4cc0d` test: failing tests for the helper and the progress text
   - `2557b68` test: a repeated block taken out of the password field test of Task 1 (found by the duplication check)
   - `09becb0` feat: the helper, the context that carries it, the progress key of the hook
3. **Task 3: The dev server forwards the stand-in's path, and the documents say so**
   - `63a30b8` test: a failing test that pins the forwarded paths
   - `6948a24` feat: the second forwarded path and the amended documents

## RED evidence

Each record was accepted by the evidence check (`RED_EVIDENCE_OK`, `target_test_failed`).

| Task | Target test | Failed with | Other failures of the same run |
|------|-------------|-------------|--------------------------------|
| 1 | `password-field.test.tsx` › a shown password carries the three guards… | no `autocapitalize` attribute on the shown input | 11, all planned: the computed `white-space` was `normal`; ten tests of the verification page still saw the two-sentence text. 39 passed |
| 2 | `use-form-request.test.tsx` › a form that names a progress text of its own… | the status element held "Sending…" | 1, planned: the Spanish text. The 25 existing tests passed |
| 3 | `dev-server-forward.test.ts` › the dev server forwards exactly… | the proxy had the one key `/api/` | 1, planned: no entry for the stand-in's path. 1 passed |

The first run of Task 1 used the TAP reporter and was refused as a malformed report, because the assertion messages
of the browser runner span several lines; the same run was repeated with the JUnit reporter, which the check
accepted. The records are in `.gsd/tdd-evidence/03-05/`, which is ignored and leaves with the worktree.

One part has no accepted evidence: the three tests of the context way in `leave-for-provider.test.tsx`. They were
written before the context, and their first run ended as a failed import of the test file (the index did not yet
export the names), which is a load failure and not an assertion failure. Their task has accepted evidence from the
hook's test.

## Files Created/Modified

- `src/frontend/user-app/src/api/leave-for-provider.ts` - the helper, its type, the context and the hook (created)
- `src/frontend/user-app/src/api/leave-for-provider.test.tsx` - the helper assigns the location; the hook's default; the interception proof (created)
- `src/frontend/user-app/tooling/dev-server-forward.test.ts` - the pinned list of forwarded paths (created)
- `src/frontend/user-app/src/api/index.ts` - exports the four names of the helper's module
- `src/frontend/user-app/src/shared/i18n/locales/en/account.json`, `es/account.json` - 33 new texts and the changed `verify.verified`
- `src/frontend/user-app/src/shared/ui/password-field.tsx`, `password-field.test.tsx` - the guards of a shown password
- `src/frontend/user-app/src/shared/ui/button.module.css`, `button.test.tsx` - `white-space: nowrap`
- `src/frontend/user-app/src/features/account/use-form-request.ts`, `use-form-request.test.tsx` - the progress key
- `src/frontend/user-app/src/features/account/verify-email-screen.test.tsx` - the new verified text, in Spanish too, and its width
- `src/frontend/user-app/e2e/account.ts`, `e2e/sign-up.spec.ts` - the verified text the browser steps wait for
- `src/frontend/user-app/e2e/fixtures.ts` - the comment of the guard names both forwarded prefixes
- `src/frontend/user-app/vite.config.ts` - the second key of the proxy
- `src/frontend/user-app/docs/README.md` - both forwarded paths, and the helper with the way a test stands in for it
- `src/frontend/user-app/docs/decisions/0002-dev-and-e2e-use-the-real-backend.md` - amendment note
- `src/frontend/AGENTS.md` - both forwarded paths
- `docs/architecture/decisions/0003-one-address-and-the-api-contract.md` - amendment note

## Decisions Made

- **The context way** (above). `leaveForProvider` stays exported from the index, as the plan's link asks, and its
  summary says that a screen reads it from the hook.
- **`ProgressKey`** is a union of two keys, exported from `use-form-request.ts`. It follows `ProblemKey` and
  `FieldErrorKey` of the feature; only the shared i18n module may import the translation library, so the key type is
  not taken from it.
- **Record 0007 without a link** in the two amendment notes (see the deviations).
- **`white-space: nowrap`** is on the base class of `Button`. The modules of the screens keep their own rule, as the
  plan chose.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A repeated block in the test of the shown-password guards**
- **Found during:** Task 2, by `pnpm run duplication` (Task 1's own checks do not include it)
- **Issue:** the test of Task 1 checked a hidden password twice with the same eight lines, which the duplication
  check counts as a clone
- **Fix:** the check moved into the helper `expectHiddenWithNoGuard`
- **Files modified:** `src/frontend/user-app/src/shared/ui/password-field.test.tsx`
- **Verification:** duplication 0 clones; the six tests of the file pass
- **Committed in:** `2557b68`

### The fallback of the plan

**2. The interception goes through a context**
- **Found during:** Task 2
- **Issue:** the first choice of the plan (a replaced module) does not take effect; the measurement is above
- **Fix:** the fallback the plan names, built in the same task. The test file of the RED commit `9e4cc0d` was
  rewritten for it in `09becb0`: no module replacement and no `vi.importActual`, since the real helper is reachable
  by its name
- **Files modified:** `leave-for-provider.ts`, `leave-for-provider.test.tsx`, `index.ts`

### Other differences

**3. The backend's record 0007 is named without a link.** The plan asks the two notes to refer to it. It is written
by plan 02 of the same wave and is not in this tree, so a relative link would fail the link rule of the
Documentation tests here. The notes name it in words: "the backend's record 0007, Google sign-in through an identity
port". After the wave is merged a link can be added to both notes.

**4. Tests beyond the behaviour list.** The verified text in Spanish, and its width in a wide window (the truth E10
of the plan); `preview` is unset in the dev server's configuration (threat T-03-16).

**5. The app document also describes the helper** (`docs/README.md`, a file of the plan's list): which file holds
it, and how a component test stands in for it.

**6. Two narrow checks beyond the plan's list**, both of what changed: `pnpm run check:matrix` (it reads the web
app's decision records; passed) and four test files of screens that use the shared button at narrow widths
(`sign-up-screen`, `inbox-view`, `account-screen`, `src/features/start`: 99 of 99 passed).

**7. The cross-phase defect ledger was not written.** It is one shared file, and five plans of this wave are built
at the same time; the deviations are recorded here.

---

**Total deviations:** 1 auto-fixed (Rule 1), 1 declared fallback, 5 smaller differences.
**Impact on plan:** the context way changes what plans 12 and 18 write in a screen (the hook instead of the name);
nothing else changes for later plans.

## Checks run, on the final tree

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm run check:translations` | pass |
| `eslint --max-warnings 0` on `src/shared/ui`, `src/features/account`, `src/api`, `e2e`, `vite.config.ts`, `tooling/dev-server-forward.test.ts` | pass |
| `corepack pnpm run duplication` | 0 clones |
| `prettier --check docs` and the changed files | pass |
| Component tests: `src/shared/ui` and `verify-email-screen.test.tsx` | 85 of 85 |
| Component tests: `leave-for-provider.test.tsx` and `use-form-request.test.tsx` | 30 of 30 |
| Tooling test: `dev-server-forward.test.ts` | 3 of 3 |
| Backend architecture tests, namespace `Documentation` | 7 of 7 |
| `package.json` and `pnpm-lock.yaml` | unchanged |
| Assignments of the window's location in `src` | one, in `leave-for-provider.ts` |

Not run in this plan: the browser tests. `e2e/account.ts` and `e2e/sign-up.spec.ts` now wait for the new verified
text; the plan that owns the browser ports runs them.

## Issues Encountered

- The TAP report of a failed browser assertion is refused by the evidence check (multi-line messages). The JUnit
  reporter works: `--reporter=junit --outputFile=<file>`, with the test's name as the target.
- No component run failed to start on the shared browser port.

## For the owner

- The texts are drafts in both languages (`.planning/QUESTIONS.md`, entries 71 and 72).
- "Continue with Google" is a plain button with no logo. Google's guidelines ask for the colour "G" logo on a custom
  button; that is the owner's decision before the real client is shown to the public (entry 71).

## User Setup Required

None - no external service configuration required.

## Notes for later plans

- **Plans 12, 18, 19:** import `useLeaveForProvider` from `@/api` and name the local variable `leaveForProvider`
  (the link patterns of those plans look for that name). Never import `leaveForProvider` itself into a screen: a
  component test could not stand in for it, and the test page would be unloaded.
- **Any component test:** `vi.mock` does not replace a module of `src/api`, nor `@/api` itself. It does replace a
  module the setup file does not load.
- **Plan 12:** `useFormRequest(page, "google.opening")`. A further progress text is one more member of
  `ProgressKey`.
- **Plans 12, 16, 18:** the keys are `google.or`, `google.continue`, `google.opening`; `googleResult.cancelled`,
  `.failed`, `.emailNotVerified`, `.accountExists`, `.googleInUse`, `.connected`; `googleSignUp.title`, `.sentence`,
  `.checking`, `.ended`, `.back`; `waysIn.title`, `.google`, `.passwordSet`, `.passwordNotSet`, `.googleConnected`,
  `.googleNotConnected`, `.removePassword`, `.addPassword`, `.connectGoogle`, `.disconnectGoogle`, `.passwordOnly`,
  `.googleOnly`, `.checking`, `.passwordAdded`, `.passwordRemoved`, `.googleDisconnected`;
  `problem.lastSignInMethod`, `.passwordAlreadySet`, `.googleAlreadyConnected`.
- **Every screen:** a shared button no longer wraps its label; a long Spanish label makes the button wider.
- **Lagging document, outside this plan's list:** the root `README.md` (the table row of `src/frontend/` and the
  section "Start the product") still names `/api/` as the one forwarded path.

## Next Phase Readiness

- The screens of plans 12, 16 and 18 have their texts, the helper and the hook; the browser tests of plans 14, 16
  and 19 reach the stand-in's page through the dev server once plan 01's routes are merged.
- No blocker.

## Self-Check: PASSED

- The three created files and the Spanish translation file exist.
- The seven commits `8b72898`, `3a095bb`, `9e4cc0d`, `2557b68`, `09becb0`, `63a30b8`, `6948a24` are ancestors of
  the branch head; `commits: 7` is measured from the recorded base `ad21086`.
- The acceptance criteria of the three tasks and the plan's verification were run again on the final tree (table
  above).

---
*Phase: 03-google-sign-in*
*Completed: 2026-12-31*
