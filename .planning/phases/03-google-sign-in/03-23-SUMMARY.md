---
phase: 03-google-sign-in
plan: 23
subsystem: auth
tags: [dotnet, aspnet-core, google, oidc, logging, secrets, log-filter, integration-tests, password-routes]

requires:
  - phase: 03-google-sign-in
    provides: Plan 11 - the start route, the callback, the flow cookie, the Google stand-in and the test helper `GoogleFlow`
  - phase: 03-google-sign-in
    provides: Plan 13 - the sign-up with Google (`pending-sign-up`, `google/sign-up`) and `GoogleFlow.ReachConsentPageAsync` / `AcceptAsync`
  - phase: 03-google-sign-in
    provides: Plan 15 - the ways to sign in (`sign-in-methods`, `set-password`, `remove-password`)
  - phase: 03-google-sign-in
    provides: Plan 17 - the connect purpose of the start, the connect branch of the callback and `google/unlink`
  - phase: 03-google-sign-in
    provides: Plan 21 - the stand-in's authorize redirect that is written without a result that logs its destination
provides:
  - Host floor `HostLogging.AddRequestLineFloor`, called in `Program.cs` right after the builder is made - the category `Microsoft.AspNetCore.Hosting.Diagnostics` writes nothing below `Warning`, whatever a setting under `Logging:LogLevel` asks for
  - Test class `GoogleSecretLogTests` - every Google route and every ways-in route on a host that is asked for every level, with no secret, no error and no address of an account in the log
  - Test class `GoogleOnlyAccountTests` - the password routes of Phase 2 for an account that has only a Google link
  - Shared test helpers `EveryLogEntry`, `LoggedEntry` and `LoggedSecret` in `Infrastructure/`
  - The sections "Request log" of the architecture document and "Rules" of the host document with the floor and its limit
affects: [03-20 documents, 03-24, deployment-settings, log-settings, phase-34]

actuals:
  tokens: 24256
  tasks: 2
  commits: 3
plan_head_before: 8ca6787badf14fb49e4d695f7ec95f2b93b0574f
plan_head_after: 03634b8edd3e2e2743c015d661d7bf9c849226cc

tech-stack:
  added: []
  patterns:
    - "A log rule that a setting must not undo is added in code after the rules of the configuration, with the longest pattern that fits its category: of two rules the longer category wins, and of two equally long ones the later"
    - "A secrecy test collects its secrets on the way: the value of every cookie an answer sets, and the code, the state value and the nonce of every address a browser is sent to, as written and as decoded"
    - "A secrecy test proves that it saw the flows: the request log line of every route, an entry of the product and an entry below Information"
    - "A Google-only account of a test is made through the real sign-up with Google, never through a store"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Hosting/HostLogging.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleSecretLogTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleOnlyAccountTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/EveryLogEntry.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LoggedEntry.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/LoggedSecret.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Program.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SecretLogTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/docs/code-architecture.md

key-decisions:
  - "The floor names the pattern `<category>*<category>` and not the plain category: a plain rule loses to a setting whose key is a longer pattern with a star, which the run proved; the pattern fits that one category only and is the longest that can fit it"
  - "A level rule under a named log provider still wins over the floor; the plan accepts that (T-03-85), the host document states it, and a test keeps such a rule out of the settings files"
  - "The Google-only account tests passed on their first run: plans 07, 11, 13 and 15 already built the behaviour, and no product file changed for them"
  - "The tests document gets the two classes of this plan and the three helper types; the other classes of `Google/` that the document does not name are left to plan 20, which owns the documents"

patterns-established:
  - "HostLogging is the home of a log rule that is set in code; a settings file is the home of every other log level"
  - "EveryLogEntry is the capture of a secrecy test; CapturedLogs is the capture of a test that reads one named value"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The flows with Google write no secret to a log at any level: no code, state value, nonce, Google subject, client secret, cookie value or password"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleSecretLogTests.cs#GoogleFlows_FromSignUpToDisconnect_LogNoSecret"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleSecretLogTests.cs#GoogleFlows_FromSignUpToDisconnect_LogNoError"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleSecretLogTests.cs#GoogleFlows_LogLines_NameAnAccountByItsId"
        status: pass
    human_judgment: false
  - id: D2
    description: "The request lines of the web host, which hold the query of the callback, cannot be turned on by a level setting; the request log holds the path of a callback without its query"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleSecretLogTests.cs#Host_RequestLineCategorySetToTheLowestLevel_WritesNoLineOfThatCategoryBelowWarning"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleSecretLogTests.cs#Callback_AnyRequest_IsLoggedWithItsPathAndWithoutItsQuery"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleSecretLogTests.cs#SettingsFiles_OfTheHost_HoldNoRuleThatWinsOverTheRequestLineRule"
        status: pass
    human_judgment: false
  - id: D3
    description: "The password routes treat an account that has only a Google link as the context file decides, and no answer tells that the account has no password"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleOnlyAccountTests.cs (seven tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The secrecy test of the account flow of Phase 2 passes with the helper types moved to Infrastructure"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SecretLogTests.cs (two tests)"
        status: pass
    human_judgment: false

duration: 25min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 23: Secret logs of the Google flows and the Google-only account Summary

**One filter rule in code keeps the web host's request lines, which hold the code and the state value of the
callback, out of the log under every level setting, and two test classes prove that the Google flows log no
secret at any level and that the password routes of Phase 2 treat a Google-only account as decided.**

## Performance

- **Duration:** about 25 min
- **Started:** 2027-01-01T04:26:14Z
- **Completed:** 2027-01-01T04:51:00Z
- **Tasks:** 2
- **Files changed:** 11 (6 created, 5 modified)

## Accomplishments

- `HostLogging.AddRequestLineFloor` closes the category `Microsoft.AspNetCore.Hosting.Diagnostics` below
  `Warning` in code. `Program.cs` calls it right after the builder is made, before the layers are registered.
  No other category is silenced, and the request log of the product (method, path, status, duration) is
  unchanged.
- `GoogleSecretLogTests` (nine test cases) runs every flow of the phase on a host asked for `Trace` in the same
  three settings as `SecretLogTests`: a sign-up with Google with the consent, a sign-out, a sign-in with Google,
  a password added and removed, a connect refused as in use, a connect that works, a disconnect, a cancelled
  trip, a callback with a wrong state value and a callback with a code the provider never made. It requires
  the request log line of all eight routes of the phase, of the sign-out and of the two stand-in routes.
- `GoogleOnlyAccountTests` (seven tests) pins the reset link, the password sign-in, the lockout, the password
  sign-up, the verification e-mail and the end of the other sessions for an account made through the real
  sign-up with Google.
- The three helper types of `SecretLogTests` are `EveryLogEntry`, `LoggedEntry` and `LoggedSecret` in
  `Infrastructure/`, unchanged in behaviour; `SecretLogTests` changed in the type names only.
- Three documents: "Request log" of the architecture document, the floor and its limit in the host document,
  the two classes and the three helper types in the tests document.

## Task Commits

1. **Task 1: The password routes for an account that has only a Google link** - `9e0960f` (test)
2. **Task 2: The Google flows log no secret at any level**
   - `c752a76` (test) - the failing secrecy tests and the moved helper types
   - `03634b8` (fix) - the host floor and the three documents

## What the run before the host change found

`GoogleSecretLogTests` ran on the final test file against the host program as at the base commit: 9 cases, 5
failed, 4 passed.

- `GoogleFlows_FromSignUpToDisconnect_LogNoSecret` failed with 14 finds, all in the category
  `Microsoft.AspNetCore.Hosting.Diagnostics` at `Information`, events 1 ("Request starting") and 2 ("Request
  finished"): the state value of an address, the nonce of an address, the code of an address, both Google
  subjects, the wrong state value and the code the provider never made.
- The four rows of `Host_RequestLineCategorySetToTheLowestLevel_WritesNoLineOfThatCategoryBelowWarning` failed:
  entries of that category at `Debug` (event 13) and `Information` (events 1 and 2).
- No secret was found in any other category at any level: not in a log class of the product, not in the
  request log, not in the HTTP client's log, not in a redirect result. No product file but the host needed a
  change.
- `LogNoError`, `NameAnAccountByItsId`, `Callback_AnyRequest_IsLoggedWithItsPathAndWithoutItsQuery` and the
  settings-files test passed before the change: that behaviour was already there.

## Files Created/Modified

- `ResumeConstructor.Core.CompositionRoot/Hosting/HostLogging.cs` - the floor: one filter rule for the request
  line category at `Warning`
- `ResumeConstructor.Core.CompositionRoot/Program.cs` - one line, the call of the floor
- `ResumeConstructor.Core.CompositionRoot/docs/README.md` - two rules (the floor, its limit) and a note at the
  `Logging` section
- `ResumeConstructor.Core.IntegrationTests/Google/GoogleSecretLogTests.cs` - the secrecy proofs of the Google
  flows
- `ResumeConstructor.Core.IntegrationTests/Google/GoogleOnlyAccountTests.cs` - the password routes for a
  Google-only account
- `ResumeConstructor.Core.IntegrationTests/Infrastructure/EveryLogEntry.cs`, `LoggedEntry.cs`,
  `LoggedSecret.cs` - the shared capture of the secrecy tests
- `ResumeConstructor.Core.IntegrationTests/Account/SecretLogTests.cs` - uses the moved types
- `ResumeConstructor.Core.IntegrationTests/docs/README.md` - the `Google/` row and the list of `Infrastructure/`
- `src/backend/docs/code-architecture.md` - "Request log" completed

## Checks

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` (final state) | Passed, 0 warnings, 0 errors |
| `GoogleOnlyAccountTests`, `ResetPasswordTests`, `ForgotPasswordTests` | Passed, 44 of 44 |
| `GoogleSecretLogTests` before the host change | Failed as planned, 5 of 9 (see above) |
| `GoogleSecretLogTests`, `SecretLogTests`, `RequestLoggingTests`, `HostProcessTests` (final state) | Passed, 16 of 16 |
| ArchitectureTests, namespaces `Documentation` and `Projects` | Passed, 15 of 15 |
| ArchitectureTests, the whole project, after the last edit of a test file | Passed, 35 of 35 |

The full suite, `pnpm check` and the browser tests were not run: the rules of the run leave them to the end of
the phase.

## Decisions Made

- **The pattern of the floor.** See the first deviation.
- **The safest default for the limit.** The plan accepts that a level rule under a named log provider wins
  over the floor (T-03-85). The floor was not widened past the plan to close it: that would need a second
  mechanism that rewrites the rules of every provider, and the plan asks for one rule. The limit is stated in
  the host document and in "For the owner", and a test keeps such a rule out of the settings files.
- **Two tests beyond the list of the plan.** `SettingsFiles_OfTheHost_HoldNoRuleThatWinsOverTheRequestLineRule`
  is the test of the plan's first flagged assumption. The flow also sends a callback with a code the provider
  never made, so the one warning of the adapter is part of the proof.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The plain category rule loses to a setting written as a pattern**
- **Found during:** Task 2, the first run after the floor was added
- **Issue:** The plan's rule, the plain category at `Warning`, won over a setting that names the category, but
  not over `Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics*` or
  `Logging:LogLevel:*Microsoft.AspNetCore.Hosting.Diagnostics`: the longer category wins, and both rows of the
  test still found the request lines at `Debug` and `Information`. The plan's claim "a setting for the category
  cannot bring the lines back" did not hold.
- **Fix:** The rule is still one filter rule, and its category is the pattern `<category>*<category>`. It fits
  a category that starts and ends with the name, which is that category alone, and it is the longest pattern
  that can fit the category, so no rule of the configuration is longer; an equally long one loses because the
  code rule is added later. The test has four rows: the name, a star after it, a star before it, and the
  longest pattern. The test was not narrowed.
- **Files modified:** `ResumeConstructor.Core.CompositionRoot/Hosting/HostLogging.cs`
- **Commit:** `03634b8`

**2. [Rule 3 - Blocking] Three rule violations of the first build of the new test class**
- **Found during:** Task 2
- **Issue:** An unused `using`, one line of 122 characters and a `ShouldContain` without a comparer failed the
  build.
- **Fix:** Fixed in the test file before its first commit. No rule was relaxed.
- **Commit:** `c752a76`

### Out of scope, not changed

- The tests document names five classes of `Google/` before this plan and seven after it. The ten other classes
  of the folder (`GoogleStartTests`, `GoogleStartRuleTests`, `GoogleCallbackRefusalTests`,
  `GoogleSignInFlowTests`, `GoogleSignUpTests`, `GoogleConnectTests`, `GoogleUnlinkTests`, `GoogleHealthTests`,
  `LinkingRuleTests`, `UnverifiedReplacementTests`) are not named there. Plan 20 owns the documents.

**Files changed outside the plan's list:** none.

**The defect register was not written:** `.planning/WINDOWS.md` is shared by the plans of the wave. The entry
for the first deviation is in "Next Phase Readiness".

## TDD Gate Compliance

The plan is of the type `execute`; both tasks carry `tdd="true"`.

- **Task 1:** the seven tests passed on their first run, so there is one `test` commit and no `fix` commit. The
  behaviour was built by plans 07, 11, 13 and 15; the tests pin it. No fault was found in those plans.
- **Task 2, RED:** commit `c752a76`. The report of the run (JUnit format) was checked by the planning tool:
  `RED_EVIDENCE_OK`, reason `target_test_failed`, 9 tests, 4 passed, 5 failed. The target,
  `GoogleFlows_FromSignUpToDisconnect_LogNoSecret`, ran and failed on its planned assertion
  (`found.ShouldBeEmpty`) for the planned reason: the request lines of the web host hold the query.
- **Task 2, GREEN:** commit `03634b8`. All nine cases pass.
- No refactor commit.

## Issues Encountered

None that is still open.

## Known Stubs

None.

## For the owner

- **The web host's request lines are closed.** "Request starting" and "Request finished" can no longer be
  turned on by a log level setting, in a settings file, an environment variable or a command-line argument,
  because they hold the query of the callback. The request log of the product is unchanged. If those lines are
  wanted, the query has to be kept out of them another way first.
- **One kind of setting still opens them: a level rule under a named log provider.** This was checked by an
  experiment during the run: `Logging:<provider>:LogLevel:Default` at a level below `Warning` makes that
  provider write the request lines, with the code and the state value of every callback. The likely way to
  hit it in deployment is the environment variable `Logging__Console__LogLevel__Default=Debug` (or
  `Information`). The plan accepts this as a deliberate act of an operator (T-03-85), and the host document
  says so. Whoever sets log levels for a deployed host uses `Logging__LogLevel__...` and never a rule under
  `Logging__Console__...`. Closing it in code is possible and is a decision for a later plan.

## Next Phase Readiness

- **Plan 20 (documents):** the tests document lacks the ten classes of `Google/` listed above. "Request log" of
  the architecture document and the two rules of the host document are written; plan 20 should keep them.
- **Plan 24 and the deployment work (Phase 34):** the deployment document should carry the second item of "For
  the owner". A check at the start of the host that refuses a level rule under a log provider outside
  Development would close T-03-85.
- **Test helpers for later plans:** `EveryLogEntry` (add it to a factory as an `ILoggerProvider` through
  `testServices`), `LoggedEntry.Holds` / `Describe` and `LoggedSecret`. A secrecy test derives its host with the
  three settings of `SecretLogTests` at `Trace`.
- **ACCT-06** is shared with plans that are not built yet (19, 20, 24), so this plan marks nothing in the
  requirements file.
- The entry for the defect register, to be added once after the wave is merged, with the `windows append`
  command of the planning tool:
  - kind: `deviation`; phase: `03`
  - file: `src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/Hosting/HostLogging.cs`
  - description: "Plan 03-23: the floor of the request lines names the pattern category*category instead of
    the plain category, because a setting written as a longer pattern won over the plain rule"

## Self-Check: PASSED

- The six created files and the five modified files exist in the worktree.
- The commits `9e0960f`, `c752a76` and `03634b8` are ancestors of `HEAD`.
