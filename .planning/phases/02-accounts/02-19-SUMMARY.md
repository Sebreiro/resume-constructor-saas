---
phase: 02-accounts
plan: 19
subsystem: testing
tags: [playwright, e2e, mail-catcher, browser-context, foreign-origin-guard, vitest, tooling]

requires:
  - phase: 02-accounts
    provides: "Plan 02: the account settings of the host that a run overrides (App:PublicAddress, Mail:PollInterval, Account:PasswordHashIterations, Account:MailInterval, the four RateLimits entries, MailCatcher:Folder)"
  - phase: 02-accounts
    provides: "Plan 08: the file format and the file names of the local mail catcher"
  - phase: 02-accounts
    provides: "Plan 10: the footer on every page, which the Phase 1 browser tests now run with"
  - phase: 02-accounts
    provides: "Plans 13 and 14: the request header check of the backend and the header the app's transport sends"
provides:
  - "e2e/mail-folder.ts: runMailFolder(), the folder mail inside the database folder of a run"
  - "e2e/caught-mail.ts: readCaughtMails(folder), waitForMail(recipient, { newerThan, timeoutMs }), linkOf(mail), and the types CaughtMail and WaitForMailOptions"
  - "e2e/fixtures.ts: openGuardedContext(browser, options), and installGuard as the one function that guards a context"
  - "playwright.config.ts: nine account settings of the backend of a run, as environment variables"
  - "tooling/e2e-caught-mail.test.ts (12 tests) and three new tests in e2e/foreign-origin-guard.spec.ts"
affects: [02-21, 02-33, 02-35]

actuals:
  tokens: 7711
  tasks: 2
  commits: 6
plan_head_before: 0284f0829208b4caf84d06a70b8012326017f86c
plan_head_after: 79be57aaa9fa48c511dc1775fd7338a9bd093a61

tech-stack:
  added: []
  patterns:
    - "A value that is fit only for a test (a low hash iteration count, a high rate limit) is an environment variable of the backend that playwright.config.ts starts, and is in no settings file"
    - "A browser test opens one more context only with openGuardedContext; the guard of a test is found by the running test, so the function needs no fixture argument"
    - "An e2e helper that is not a spec is a plain module in e2e/ with a tooling test in tooling/"

key-files:
  created:
    - src/frontend/user-app/e2e/mail-folder.ts
    - src/frontend/user-app/e2e/caught-mail.ts
    - src/frontend/user-app/tooling/e2e-caught-mail.test.ts
  modified:
    - src/frontend/user-app/playwright.config.ts
    - src/frontend/user-app/e2e/fixtures.ts
    - src/frontend/user-app/e2e/foreign-origin-guard.spec.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "A caught e-mail carries its file name, and the option newerThan of waitForMail takes a file name: the names sort in sending order, so a later e-mail has a later name"
  - "linkOf throws unless the body holds exactly one link; the account-exists e-mail has two links, so a test of it reads the body itself"
  - "A .txt file that is not an e-mail of the catcher fails the read with an error that names the file, as the backend's test helper does"
  - "openGuardedContext records into the foreignRequests list of the running test; the failure stays where it was, in the page fixture, so a guard proof that takes foreignRequests itself still asserts on the list"
  - "openGuardedContext refuses a test that uses neither page nor foreignRequests, so no context is opened without a guard that somebody reads"
  - "The second context gets the app's origin as its baseURL and nothing else of the project's settings; the caller passes what it needs in the options"

patterns-established:
  - "Waiting for an e-mail in a browser test: waitForMail(address), then linkOf(mail); to step past an e-mail already seen, waitForMail(address, { newerThan: seen.fileName })"
  - "The same browser opened again: const storageState = await context.storageState(); await context.close(); const second = await openGuardedContext(browser, { storageState }); the test closes second itself"

requirements-completed: [ACCT-02, ACCT-03, ACCT-05]

coverage:
  - id: D1
    description: "A browser run starts the backend with nine account settings as environment variables: the app under test as the public address, its own mail folder beside its database file, a poll time of 200 ms, 1000 hash iterations, no wait between e-mails, and four permit limits of 100000; the ports, the command and the three projects are unchanged"
    verification:
      - kind: other
        ref: "node -e import('./playwright.config.ts'): the backend's env printed with 12 variables, the three old ones and the nine new ones; url http://localhost:5081/api/service-status, app command vite --port 5174 --strictPort, projects chromium, firefox, webkit"
        status: pass
      - kind: e2e
        ref: "playwright test --project=chromium --project=webkit: the backend started with the nine variables and answered (20 of 20 pass)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The mail folder of a run is the folder mail inside the run's database folder, so it is removed with that folder"
    requirement: ACCT-02
    verification:
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#the mail folder of a run sits inside its database folder"
        status: pass
      - kind: unit
        ref: "tooling/e2e-database-folder.test.ts (2 tests, unchanged: the run folder is removed with its files)"
        status: pass
    human_judgment: false
  - id: D3
    description: "readCaughtMails reads a file of the catcher's format into recipient, sender name, sender address, subject, language and body, keeps a body with empty lines whole, ignores a file that ends in .part, reads a missing folder as no e-mail, and names a file that is not an e-mail"
    requirement: ACCT-02
    verification:
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#a caught e-mail is read with its headers and its body"
        status: pass
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#a body with empty lines is kept whole"
        status: pass
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#a file that ends in .part is ignored"
        status: pass
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#a missing folder reads as no e-mail"
        status: pass
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#a file that is not an e-mail of the catcher fails the read and is named"
        status: pass
    human_judgment: false
  - id: D4
    description: "waitForMail gives the newest e-mail for a recipient from the run's mail folder, only one newer than a given file name when asked, waits for an e-mail that comes later, never returns an e-mail of another recipient, and fails after its time-out with an error that names the recipient and the folder"
    requirement: ACCT-02
    verification:
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#the newest e-mail for a recipient wins"
        status: pass
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#only an e-mail newer than the given file name is returned"
        status: pass
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#an e-mail that is caught during the wait is returned"
        status: pass
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#an e-mail for another recipient is not returned"
        status: pass
    human_judgment: false
  - id: D5
    description: "linkOf gives the one link of a body with its fragment, and throws for a body with no link or with two"
    requirement: ACCT-05
    verification:
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#the link of a body is found"
        status: pass
      - kind: unit
        ref: "tooling/e2e-caught-mail.test.ts#a body without exactly one link has no link to follow"
        status: pass
    human_judgment: false
  - id: D6
    description: "A context from openGuardedContext is guarded as the test's own context: a request of its page to another origin is aborted and recorded in the foreignRequests of the test; one function, installGuard, guards both"
    verification:
      - kind: e2e
        ref: "e2e/foreign-origin-guard.spec.ts#a second context is guarded too (Chromium and WebKit)"
        status: pass
      - kind: e2e
        ref: "e2e/foreign-origin-guard.spec.ts#the guard records and aborts a request to a foreign origin (Chromium and WebKit, unchanged title)"
        status: pass
      - kind: e2e
        ref: "e2e/foreign-origin-guard.spec.ts#a second context cannot be opened by a test that has no guard (Chromium and WebKit)"
        status: pass
    human_judgment: false
  - id: D7
    description: "A second context starts from the storage state the first one saved: a value of the first context's local storage is present in the second"
    requirement: ACCT-03
    verification:
      - kind: e2e
        ref: "e2e/foreign-origin-guard.spec.ts#a second context starts from a saved storage state (Chromium and WebKit)"
        status: pass
    human_judgment: false
  - id: D8
    description: "The browser tests of Phase 1 pass on the real backend with the new settings, with the request header check of the backend and with the footer on every page; app.spec.ts is unchanged"
    verification:
      - kind: e2e
        ref: "playwright test --project=chromium --project=webkit: app.spec.ts (3), language.spec.ts (3) and foreign-origin-guard.spec.ts (4) on each engine, 20 of 20 pass"
        status: pass
    human_judgment: false
  - id: D9
    description: "The app document names the mail folder of a run, the values that are set only in the test configuration, the reader of caught e-mails and the guarded second context"
    verification:
      - kind: other
        ref: "prettier --check docs/README.md (pass); the text was read after the change, and it adds no link"
        status: pass
    human_judgment: false

duration: 15min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 19: The browser test harness for accounts Summary

**A browser run now starts the backend with its own mail folder and nine fast account settings, `e2e/caught-mail.ts` reads the files of the mail catcher (`waitForMail`, `linkOf`), and `openGuardedContext` opens a second browser context behind the same foreign-origin guard as the first.**

## Performance

- **Duration:** 15 min
- **Started:** 2026-12-31T03:12:14Z
- **Completed:** 2026-12-31T03:27:12Z
- **Tasks:** 2
- **Files modified:** 7 (3 created, 4 changed), all in the plan's list; `e2e/app.spec.ts` of the list did not need a change

## Accomplishments

- `playwright.config.ts` gives the backend it starts nine more environment variables: `App__PublicAddress` (`http://localhost:5174`), `MailCatcher__Folder`, `Mail__PollInterval` (`00:00:00.200`), `Account__PasswordHashIterations` (`1000`), `Account__MailInterval` (`00:00:00`) and the four `RateLimits__<name>__PermitLimit` (`100000`). The environment stays Development; the ports 5081 and 5174, the command and the three projects are as they were.
- `runMailFolder()` is the folder `mail` inside the run's temp folder, which the run already removes when it ends.
- `readCaughtMails(folder)` reads every `*.txt` file of the catcher in file-name order. `waitForMail(recipient, options)` polls the run's folder every 50 ms for at most 15 s and gives the newest e-mail for the recipient, optionally only one newer than a file name. `linkOf(mail)` gives the one link of the body.
- `openGuardedContext(browser, options)` opens one more context with the app's origin as its `baseURL` and the same route that aborts and records foreign requests. Its requests land in the `foreignRequests` of the running test, which the guarded `page` asserts on with the message it had before.
- The specs of Phase 1 pass unchanged on Chromium and WebKit, on the real backend with the header check of plan 13 and the footer of plan 10.

## Task Commits

Each task was committed atomically:

1. **Task 1: The run's settings and the reader of caught e-mails** - `2ecabdc` (test, the failing tests) and `ef502c3` (feat)
2. **Task 2: A guarded second context, and the Phase 1 browser tests on the new run** - `b1f3ffc` (test, the failing tests), `19eec3e` (feat), `39615cf` (test, one proof removed again, see Deviations) and `79be57a` (docs)

## TDD record

**Task 1 (RED, GREEN).**

- RED: `tooling/e2e-caught-mail.test.ts` with `e2e/caught-mail.ts` and `e2e/mail-folder.ts` as signatures that read nothing, so the test file loaded. Command, in `src/frontend/user-app`: `corepack pnpm exec vitest run --project tooling tooling/e2e-caught-mail.test.ts --reporter=junit --outputFile=<the ignored evidence folder>/red-task1.junit.xml`. Exit code 1: 12 tests, 11 failed, 1 passed. The record passed `check tdd-red-evidence` with `RED_EVIDENCE_OK` (`target_test_failed`) for `a caught e-mail is read with its headers and its body`. The TAP report of the same run was refused ("Non-TAP data in report"), because a failed assertion prints a body of several lines; the JUnit report of the same command was accepted.
- Semantic assessment: valid RED. The 11 failures are `AssertionError`s on the planned assertions (no e-mail read, an empty e-mail in place of the newest one, an empty mail folder path, no error for a file that is not an e-mail). No load, syntax or fixture fault. `a missing folder reads as no e-mail` passed at once: a reader that reads nothing agrees with an empty folder.
- GREEN: the two modules were written; the 12 tests pass, with the 2 unchanged tests of `tooling/e2e-database-folder.test.ts`: 14 of 14.
- REFACTOR: none.

**Task 2 (RED, GREEN).**

- RED: the new tests in `e2e/foreign-origin-guard.spec.ts`, with `openGuardedContext` as a signature that opens an unguarded context and drops its options. Command: `PLAYWRIGHT_JUNIT_OUTPUT_NAME=<the ignored evidence folder>/red-task2.junit.xml corepack pnpm exec playwright test e2e/foreign-origin-guard.spec.ts --project=chromium --reporter=junit`. Exit code 1: 5 tests, 4 failed, 1 passed (the existing guard test). The record passed `check tdd-red-evidence` with `RED_EVIDENCE_OK` for `a second context is guarded too`.
- Semantic assessment: valid RED. The backend and the dev server started. The failures were on the planned assertions: the outcome was `answered`, expected `failed`; the saved value was `null`, expected `kept`; a test marked as failing passed, because nothing recorded the request; the call without a guard resolved instead of being refused.
- GREEN: `installGuard` and `openGuardedContext` were written; every spec passed on Chromium and WebKit (22 of 22 at that commit, 20 of 20 after one test was removed).
- REFACTOR: none. The two helpers `openAppDocument` and `askForeignServer` of the spec came with the RED commit; the existing guard test uses them and keeps its title and its assertions.

## Files Created/Modified

- `src/frontend/user-app/e2e/mail-folder.ts` - `runMailFolder()`
- `src/frontend/user-app/e2e/caught-mail.ts` - `readCaughtMails`, `waitForMail`, `linkOf`, `CaughtMail`, `WaitForMailOptions`; it imports Node's standard modules and `./mail-folder.ts` only
- `src/frontend/user-app/tooling/e2e-caught-mail.test.ts` - 12 tests on files in the catcher's format in a temp folder
- `src/frontend/user-app/playwright.config.ts` - the nine settings, with the reason they exist only there
- `src/frontend/user-app/e2e/fixtures.ts` - `installGuard`, the guard of a test kept by the running test, `openGuardedContext`
- `src/frontend/user-app/e2e/foreign-origin-guard.spec.ts` - three new tests and two shared helpers
- `src/frontend/user-app/docs/README.md` - the item `e2e/` of "Structure", and one sentence on the second context under it

## Decisions Made

- **The file name is part of a caught e-mail.** The plan asks for "newer than an optional file name". `CaughtMail.fileName` is what a test passes back as `newerThan`.
- **`linkOf` is strict.** It throws for no link and for more than one, and the error names the subject and the count. A link ends at the next white space; the texts of plan 18 put each link on its own line.
- **A broken file fails loudly.** A `.txt` file without the four header lines and the empty line is an error that names the file, not an e-mail with empty values.
- **Where the failure for a second context happens.** In the `page` fixture, as before, on the one list of the test. A proof that takes `foreignRequests` and no `page` can therefore make a foreign request on purpose and assert on the list, which is how the guard proves itself.
- **No guard, no second context.** `openGuardedContext` finds the guard of the running test through Playwright's `test.info()`. A test that uses neither `page` nor `foreignRequests` has no guard, and the call throws with a text that says what to use.
- **What the second context takes from the project.** Only the `baseURL`. A context from `browser.newContext` does not get the project's `use` values, so without it `page.goto("/")` cannot be resolved. The device values (viewport, user agent) are not copied; the caller's options win over the `baseURL`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] Four more tooling tests than the eight of the plan**
- **Found during:** Task 1
- **Issue:** The eight named tests prove neither the option "newer than", nor that the wait returns an e-mail that comes later, nor what `linkOf` does without exactly one link, nor what a broken file does. Plan 33 builds its steps on the first two.
- **Fix:** Four tests were added: `only an e-mail newer than the given file name is returned`, `an e-mail that is caught during the wait is returned`, `a body without exactly one link has no link to follow`, `a file that is not an e-mail of the catcher fails the read and is named`. The eight tests of the plan are there under the names of its behaviour list.
- **Files modified:** `tooling/e2e-caught-mail.test.ts`
- **Committed in:** `2ecabdc`

**2. [Rule 2 - Missing critical] A third guard test, and the refusal it proves**
- **Found during:** Task 2
- **Issue:** A test that takes only `browser` would open a context whose foreign requests are recorded into a list nobody reads.
- **Fix:** `openGuardedContext` throws for a test without a guard, and the test `a second context cannot be opened by a test that has no guard` proves it.
- **Files modified:** `e2e/fixtures.ts`, `e2e/foreign-origin-guard.spec.ts`
- **Committed in:** `b1f3ffc`, `19eec3e`

**3. [Rule 1 - Bug] A proof marked as an expected failure broke the suppression scan and was removed**
- **Found during:** Task 2, after the GREEN commit
- **Issue:** The RED commit also held a fifth test, `a foreign request of a second context fails a test that uses the guarded page`, written with `test.fail()`. `pnpm run check:suppressions` counts `test.fail()` as a skipped or focused test (rule F-22), and the rule has no exemption for it. The scan was red at the commits `b1f3ffc` and `19eec3e`.
- **Fix:** The test was removed; the rule was not touched and no exemption was added. Before the removal the test was run once on both engines with the JSON reporter: on Chromium and on WebKit it failed in the `page` fixture with "requests to an origin other than the app's" and the address of the foreign server in the list. So the failure was seen, but no committed test asserts it; the committed proof is that the request of a second context lands in the `foreignRequests` list that the `page` fixture asserts on.
- **Files modified:** `e2e/foreign-origin-guard.spec.ts`
- **Verification:** `pnpm run check:suppressions` passes; the guard spec passes on both engines (8 of 8).
- **Committed in:** `39615cf`

**4. [Rule 2 - Missing critical] One sentence on the second context in the app document**
- **Found during:** Task 2
- **Issue:** The plan's text for the document covers the mail folder, the values and the reader. The paragraph that says how an e2e test is guarded did not say how a test opens another context.
- **Fix:** One sentence under "Structure": a test opens one more context only with `openGuardedContext`.
- **Files modified:** `docs/README.md`
- **Committed in:** `79be57a`

---

**Total deviations:** 4 auto-fixed (3 missing critical, 1 bug)
**Impact on plan:** All inside the files of the plan's list. No package, no backend file and no rule was changed.

The deviations were not added to `.planning/WINDOWS.md`: that file is shared, and the caller owns shared files in a wave.

## Issues Encountered

- The RED evidence check refuses a Vitest TAP report whose failure prints a value of several lines. The JUnit reporter of the same command was used for both tasks.
- The temp folder of the machine holds six files named `resume-constructor-e2e-<guid>.db` with `-shm` and `-wal`, dated 2026-12-30 19:39 to 19:41. They are not from this plan's runs (a run makes a folder, not a file, and every run of this plan removed its folder) and were left in place.

## Checks run

| Check | Result |
|-------|--------|
| `corepack pnpm run typecheck` | pass |
| `corepack pnpm exec eslint --max-warnings 0 e2e tooling/e2e-caught-mail.test.ts playwright.config.ts` | pass |
| `corepack pnpm exec vitest run --project tooling tooling/e2e-caught-mail.test.ts tooling/e2e-database-folder.test.ts` | 14 of 14 pass |
| `corepack pnpm exec prettier --check docs/README.md` (and `e2e`, the tooling test, the config) | pass |
| `corepack pnpm exec playwright test --project=chromium --project=webkit` (final tree) | 20 of 20 pass: 10 tests on each engine |
| `pnpm run check:suppressions`, `check:matrix`, `check:no-backend-calls`, `check:file-names` (narrow scans of the changed files) | pass |
| Ports 5081 and 5174 after each run | no listener; no run folder left in the temp folder |

Firefox was not run: it does not launch on this machine, and CI runs the three engines. `pnpm check`, `pnpm check:full` and the backend's tests were not run; the caller runs them once at the end of the phase.

## What the tests of this plan do not prove

- That an e-mail is caught in a browser run. No e-mail is sent in this plan's own run: the worker is plan 18 of the same wave. The reader is proved against files a test writes in the catcher's format, not against a file the backend wrote.
- That the backend with the worker starts with `Mail__PollInterval` of 200 ms. No code reads the setting at this plan's base. If plan 18 or 21 sets a lower bound above 200 ms, the first browser run after the merge fails at the start of the backend, and the value in `playwright.config.ts` has to follow.
- That a test which uses `page` fails for a foreign request of a second context. It was seen once on both engines (deviation 3) and is not a committed test.
- That the weak values are in no settings file is proved only by the diff: this plan changes no backend file.
- Firefox.

## Files outside the plan's list that now lag

None was changed. These could say more after this plan:

- `src/frontend/user-app/docs/rule-matrix.md`, row F-13: the mechanism names the test's own context only, and the proofs cell could name `e2e/foreign-origin-guard.spec.ts::a second context is guarded too`.

## For the owner

- Nothing needs a person. Firefox runs only in CI.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Notes for later plans:

- **Plan 33 (`openMailLink`).** `waitForMail` returns the newest e-mail for the address that is newer than `newerThan`. When two e-mails came since the one a test has seen, it returns the later one and never the one between them; a step that looks for a subject among several can call `readCaughtMails(runMailFolder())` and filter by itself. The recipient is compared exactly, as it was sent. `linkOf` throws for the account-exists e-mail, which has two links.
- **Plan 35 (the second context).** `openGuardedContext(browser, { storageState })` needs a test that uses `page` or `foreignRequests`. The context has the app's `baseURL` and nothing else of the project's settings (no device viewport or user agent). The caller closes it. Closing the test's own `context` before opening the second one works on Chromium and WebKit.
- **A helper that calls the backend directly** (not through the app) must send the request header `X-RC-Request: 1` itself, and must use the app's own origin, or the guard aborts it. This plan added no such helper.
- **Plan 21.** The poll time of 200 ms in `playwright.config.ts` becomes the fallback once the signal sends at once; nothing has to change here.
- **Test modifiers.** `test.fail()`, like `test.skip()` and `test.only()`, is refused by the suppression scan of rule F-22.

## Self-Check: PASSED

- The three created files and the four changed files exist on disk, and `git diff --name-status 0284f08..HEAD` lists these seven files and no other.
- The commits `2ecabdc`, `ef502c3`, `b1f3ffc`, `19eec3e`, `39615cf` and `79be57a` are ancestors of HEAD; the count from the recorded base is 6.
- No file under `src/backend` changed, and neither `package.json` nor `pnpm-lock.yaml`.
- No stub and no placeholder text is in the changed files.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
