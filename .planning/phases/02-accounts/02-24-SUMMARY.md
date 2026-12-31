---
phase: 02-accounts
plan: 24
subsystem: auth
tags: [aspnetcore, cookie-authentication, session, security-stamp, sliding-expiration, data-protection, options-validation, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 20: the session scheme (SessionAuthentication, SessionCookieEvents, SessionCookieSetup with the sliding lifetime), SessionOptions with StampCheckInterval bound and checked at the start, the sign-in route"
  - phase: 02-accounts
    provides: "Plan 22: ISessionService.IsStampCurrentAsync, the session route, the language route (the first route that needs a session), SessionAuthentication.TryGetAccountId"
  - phase: 02-accounts
    provides: "Plan 17: IAccountLinkStore.ResetPasswordAsync, which changes the security stamp, and IAccountSignInStore.GetSecurityStampAsync"
  - phase: 02-accounts
    provides: "Plan 21: the mail worker with its signal, so a sign-up on any test host sends its e-mail at once"
provides:
  - "SessionCookieEvents.ValidatePrincipal: the stamp check once the cookie is as old as Session:StampCheckInterval; a current stamp issues the cookie again, an outdated stamp or a missing account rejects the principal and signs the scheme out"
  - "SessionOptionsValidator takes IHostEnvironment: outside Development Session:CookieSecure must be Always, and the failure names the setting"
  - "SessionLifetimeTests (6) and SessionStampTests (6) in IntegrationTests/Session/, SessionStartupTests (5) and FreshHostLogTests (3) in IntegrationTests/Hosting/"
  - "The section Sessions of src/backend/docs/code-architecture.md without 'Not built yet', and the part Session of the API document, with the sliding lifetime, the stamp check with its window and the start refusal"
affects: [02-25, 02-26, 02-27]

actuals:
  tokens: 17502
  tasks: 2
  commits: 5
plan_head_before: 2ccf8c6cb4c1752cd7bf3ad4ed6a68693db91076
plan_head_after: 384ca9d8d9e99f6e59faab615a82226e7c42fc99

tech-stack:
  added: []
  patterns:
    - "The events class of the cookie scheme is scoped and takes its use case, its options and the clock through the constructor; it resolves nothing by hand and writes no log line"
    - "A check that would read the account on every request is paced by the issue time of the cookie: the cookie is issued again after a check that passes, so the next check is one interval later"
    - "An options validator that depends on the environment takes IHostEnvironment through its constructor"
    - "A test of the cookie on a test clock sends the cookie itself (a client without cookie handling), because the cookie store of the test client follows the clock of the test process"
    - "A test of 'this port is not called on every request' wraps the real DAL class (ActivatorUtilities.CreateInstance) in a counting port given through ResumeApiFactory(testServices:)"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Session/SessionLifetimeTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Session/SessionStampTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/SessionStartupTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Hosting/FreshHostLogTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Session/SessionCookieEvents.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Session/SessionOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/docs/code-architecture.md

key-decisions:
  - "The stamp check is due when the cookie is as old as the interval or older (the boundary is inclusive), and also when the cookie has no issue time, which is the safe side"
  - "A principal without the account id or the stamp claim is rejected at the check like an outdated stamp"
  - "The start refusal covers every value other than Always (SameAsRequest and None) in every environment other than Development; its message names the setting and the value it requires, never the value it was given"
  - "The three files that set the registration order (Program.cs, MailRegistration.cs, DalRegistration.cs) are unchanged: a fresh host logs no error with the order that exists"
  - "The tests of the lifetime and of the stamp send the cookie themselves and do not sign in with TestAccounts.SignInAsync, so no answer depends on the clock of the test process"

patterns-established:
  - "Test folder IntegrationTests/Session/ mirrors the production folder API/Session/"
  - "A proof that passes at once is checked once against the fault it guards: the registration order was swapped in the work tree, the three fresh-host tests failed with the three known errors, and the swap was undone before any commit"

requirements-completed: [ACCT-03, ACCT-05]

coverage:
  - id: D1
    description: "A session that is not used ends after Session:Lifetime: 29 days later the visitor is still signed in, 31 days later signed out and the cookie is deleted (T-02-80)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionLifetimeTests.cs#GetSession_TwentyNineDaysLater_IsStillSignedIn"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionLifetimeTests.cs#GetSession_ThirtyOneDaysLaterWithoutUse_IsSignedOut"
        status: pass
    human_judgment: false
  - id: D2
    description: "The lifetime slides: a call in the second half of the lifetime sets the cookie again with an expiry a full lifetime later, and a call in the first half sets no cookie"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionLifetimeTests.cs#GetSession_UsedAfterHalfTheLifetime_RenewsTheCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionLifetimeTests.cs#GetSession_UsedBeforeHalfTheLifetime_SetsNoCookie"
        status: pass
    human_judgment: false
  - id: D3
    description: "A cookie issued by one host is accepted by a second host on the same database and refused by a host on another database (T-02-81)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionLifetimeTests.cs#GetSession_SecondHostOnTheSameDatabase_AcceptsTheCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionLifetimeTests.cs#GetSession_HostOnAnotherDatabase_ReadsAsSignedOut"
        status: pass
    human_judgment: false
  - id: D4
    description: "After the security stamp of an account changed, or its account is gone, a session with the old stamp is refused on its first call at the check interval: it reads as signed out, a route that needs a session answers 401 NotSignedIn, and the answer deletes the cookie (T-02-77; prohibition: an outdated stamp is never accepted after the interval)"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionStampTests.cs#GetSession_StampChangedAfterTheInterval_IsSignedOutAndDeletesTheCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionStampTests.cs#PutLanguage_StampChangedAfterTheInterval_Returns401NotSignedIn"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionStampTests.cs#GetSession_AccountGoneAfterTheInterval_IsSignedOut"
        status: pass
    human_judgment: false
  - id: D5
    description: "A session whose stamp is current is issued again at the check, so the stored stamp is read once in an interval and not on every call; within the interval nothing is read and an older session still works (T-02-78 accepted; prohibition: the check never reads the account on every request)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionStampTests.cs#GetSession_SameStampAfterTheInterval_ReissuesTheCookieOnce"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionStampTests.cs#GetSession_StampChangedWithinTheInterval_IsStillSignedIn"
        status: pass
    human_judgment: false
  - id: D6
    description: "A sign-in with the new password after a stamp change gives a working session, also when the browser still sends the cookie from before the change"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Session/SessionStampTests.cs#PostSignIn_AfterAStampChange_GivesAWorkingSession"
        status: pass
    human_judgment: false
  - id: D7
    description: "A host outside Development refuses to start when Session:CookieSecure is not Always and names the setting; a Development host starts with a cookie that follows the request (T-02-79; prohibition: no host outside Development issues a cookie without Secure)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/SessionStartupTests.cs#CreateClient_ProductionWithCookieSecureSameAsRequest_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/SessionStartupTests.cs#CreateClient_ProductionWithCookieSecureNone_FailsAndNamesTheSetting"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/SessionStartupTests.cs#CreateClient_StagingWithCookieSecureSameAsRequest_Fails"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/SessionStartupTests.cs#CreateClient_ProductionWithCookieSecureAlways_Starts"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/SessionStartupTests.cs#CreateClient_DevelopmentWithCookieSecureSameAsRequest_Starts"
        status: pass
    human_judgment: false
  - id: D8
    description: "A host that starts on a fresh database logs no entry at Error or above; neither does a second start on the same database, nor the first e-mail sent right after a start"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/FreshHostLogTests.cs#Start_FreshDatabase_LogsNoEntryAtErrorOrAbove"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/FreshHostLogTests.cs#Start_SecondStartOnTheSameDatabase_LogsNoEntryAtErrorOrAbove"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/FreshHostLogTests.cs#Start_FreshDatabase_SendsTheFirstMailWithoutAnError"
        status: pass
    human_judgment: false
  - id: D9
    description: "The section Sessions of the architecture doc and the part Session of the API document state the sliding lifetime, the stamp check with the window it leaves and the start refusal, and name SessionLifetimeTests, SessionStampTests and SessionStartupTests"
    requirement: ACCT-03
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation"
        status: pass
    human_judgment: true
    rationale: "The architecture tests check links and the shape of the docs, not whether the wording of a rule is right; a reader has to judge the text"

duration: 22min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 24: The session lifetime, the stamp check and the start refusals Summary

**The session is hardened: `SessionCookieEvents` compares the security stamp of a session with the stored one once
the cookie is as old as `Session:StampCheckInterval`, so a password reset ends every older session within one
interval, and a host outside Development refuses to start unless its session cookie is always `Secure`. Twenty
integration tests prove these two rules, the sliding thirty-day lifetime, the key ring shared by hosts and a first
start without an error.**

## Performance

- **Duration:** 22 min
- **Started:** 2026-12-31T12:04:21Z
- **Completed:** 2026-12-31T12:26:30Z
- **Tasks:** 2 of 2
- **Files changed:** 8 (2 production source files, 4 new test files, 2 docs)

## Accomplishments

- **The stamp check.** `SessionCookieEvents.ValidatePrincipal` returns at once while the cookie is younger than
  the interval. From the interval on it reads the account id and the stamp of the principal through
  `SessionAuthentication` and asks `ISessionService.IsStampCurrentAsync`. A current stamp marks the principal for
  renewal, so the cookie is issued again and the next check is one interval later. An outdated stamp, a missing
  account, a missing claim or a missing principal rejects the principal and signs the scheme out: the answer
  deletes the cookie and the request goes on as a visitor. The class takes the use case, the session options and
  the clock through its constructor and writes no log line.
- **The start refusal.** `SessionOptionsValidator` takes the host environment. Outside Development
  `Session:CookieSecure` must be `Always`; the failure reads "The setting Session:CookieSecure must be Always
  outside the Development environment." The two checks of the times are kept.
- **The lifetime, the sliding and the key ring** needed no production change: the cookie setup of plan 20 already
  gives them. `SessionLifetimeTests` now prove them on the test clock.
- **A clean first start** needed no production change either: `FreshHostLogTests` pass with the registration
  order that exists.
- **Docs.** The section "Sessions" of `src/backend/docs/code-architecture.md` no longer says "Not built yet": it
  states the sliding lifetime, the stamp check, the window it leaves and the start refusal, and names the three
  test classes. The API document states the same three rules in its part "Session".

## Task Commits

1. **Task 1: the stamp check at an interval, the sliding lifetime and the shared key ring** (TDD)
   - `3180510` test(02-24): add failing tests for the stamp check and proofs of the session lifetime
   - `478d141` feat(02-24): check the security stamp of a session at an interval
   - `384ca9d` test(02-24): sign in again while the browser still sends the outdated cookie
2. **Task 2: the start refusal of a cookie that is not Secure, and a fresh host without errors** (TDD)
   - `9076b8e` test(02-24): add failing tests for the start refusal and proofs of a clean first start
   - `101bf65` feat(02-24): refuse a host outside Development whose cookie is not always Secure

## TDD record

The evidence of the RED runs is in `.gsd/tdd-evidence/02-24/` of the worktree (ignored by git): the JUnit reports,
the console output and the records the classifier read.

| Task | RED run | Result | Classifier |
|------|---------|--------|------------|
| 1 | `--filter-class "*SessionLifetimeTests" "*SessionStampTests"` | exit 2; 12 cases, 5 failed, 7 passed | `RED_EVIDENCE_OK`, `target_test_failed` for `SessionStampTests.GetSession_StampChangedAfterTheInterval_IsSignedOutAndDeletesTheCookie` |
| 2 | `--filter-class "*SessionStartupTests" "*FreshHostLogTests"` | exit 2; 8 cases, 3 failed, 5 passed | `RED_EVIDENCE_OK`, `target_test_failed` for `SessionStartupTests.CreateClient_ProductionWithCookieSecureSameAsRequest_FailsAndNamesTheSetting` |

Semantic assessment of the RED runs:

- **Task 1.** The five failures were all on a planned assertion, because no request compared the stamp: the state
  was `SignedIn` where `SignedOut` is planned (two tests), the language route answered `204` where `401` is
  planned, no cookie was set again at the interval, and the stored stamp was read 0 times where 1 is planned.
  Seven tests passed at RED and that is the planned outcome, not a fault of the tests: the six tests of
  `SessionLifetimeTests` prove mechanisms that plan 20 built and no test exercised, and
  `GetSession_StampChangedWithinTheInterval_IsStillSignedIn` proves the window, which exists with and without the
  check.
- **Task 2.** The three failures were all on the planned assertion: the host started where a refusal is planned
  (`should throw OptionsValidationException but did not`). The two tests of a host that starts and the three
  tests of `FreshHostLogTests` passed at RED. Because a proof that passes at once may prove nothing, the
  fresh-host tests were checked once against the fault they guard: with `AddApi` moved before `AddDal` in the
  work tree, all three failed with the three errors of that fault (`Microsoft.EntityFrameworkCore.Database.Command`
  20102, `Microsoft.EntityFrameworkCore.Query` 10100, `KeyRingProvider` 48). The swap was undone with
  `git checkout -- Program.cs` before any commit.
- No RED run failed for a build, discovery or fixture reason. The first try of the classifier for Task 1 named
  the target by its method name only and was refused (`no_target_test_failure`); the report writes the full name
  of a test, the record was given that name, and the same unchanged report was accepted.
- Each GREEN commit follows its RED commit. No refactor commit was needed. The fifth commit, `384ca9d`, changes a
  test only and passed at once (see Deviations, item 5).

## Checks

| Check | Result |
|-------|--------|
| `dotnet restore ResumeConstructor.Core.slnx --locked-mode` | exit 0 |
| Task 1 verify: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*SessionLifetimeTests" "*SessionStampTests" "*SessionTests" "*LanguageTests"` (run again after the last feat commit) | exit 0; 35 of 35 pass |
| `--filter-class "*SessionStampTests"` after commit `384ca9d` changed one test of the class | exit 0; 6 of 6 pass |
| `--filter-class "*SignInTests"` after the stamp check | exit 0; 22 of 22 pass |
| Task 2 verify, part 1: `--filter-class "*SessionStartupTests" "*FreshHostLogTests" "*HostSettingsTests" "*HostProcessTests"` (run again after the last feat commit) | exit 0; 21 of 21 pass |
| Task 2 verify, part 2: `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation` | exit 0; 7 of 7 pass |
| ArchitectureTests, namespaces `Documentation`, `Sources`, `Types` and `Projects` in one run | exit 0; 26 of 26 pass |
| Acceptance: `SessionCookieEvents.cs` has no `using` of `Microsoft.AspNetCore.Identity` and resolves no service by hand | pass (no match for `Microsoft.AspNetCore.Identity`, `GetRequiredService`, `GetService`, `RequestServices`, `IServiceProvider`) |
| Acceptance: no test of `SessionLifetimeTests` and `SessionStampTests` waits in real time | pass (no `Task.Delay`, `Thread.Sleep`, `WaitForAsync`, `CancelAfter` or `TimeProvider.System` in the two files) |
| Acceptance: `FreshHostLogTests` filters no entry by its source or its text | pass (the one filter is `entry.Level >= LogLevel.Error`) |
| Acceptance: the section "Sessions" names the three test classes and holds no "Not built yet" | pass |
| The backend of the browser run still starts | pass: started with `dotnet run --project …CompositionRoot -c Release --no-launch-profile --no-build` and every environment value of `playwright.config.ts` (Development, plain HTTP), on port 5424 with a database file and a mail folder in the scratch space; `GET /api/service-status` answered `200 {"status":"Ready"}`; the log held no entry at Error or above and the one expected warning of the key ring; stopped with `taskkill //PID 18292 //F`, and the port was free afterwards |
| Every build of the runs above | no warning and no error in the final state |

The whole backend suite, `pnpm check`, `pnpm check:full` and the e2e suite were not run, as the rules of the run
say. No contract flow ran: no route, no answer and no contract type changed.

## Files

Changed, production:

- `ResumeConstructor.Core.API/Session/SessionCookieEvents.cs`: the constructor and `ValidatePrincipal`.
- `ResumeConstructor.Core.API/Session/SessionOptionsValidator.cs`: the constructor with the environment and the
  check of `CookieSecure`.

Created, tests:

- `IntegrationTests/Session/SessionLifetimeTests.cs` (6 tests) and `SessionStampTests.cs` (6 tests).
- `IntegrationTests/Hosting/SessionStartupTests.cs` (5 tests) and `FreshHostLogTests.cs` (3 tests).

Changed, docs:

- `src/backend/docs/code-architecture.md`: the section "Sessions".
- `ResumeConstructor.Core.API/docs/README.md`: the part "Session", the rows `Account/` and `Session/` of the
  folder table and one sentence of "Responsibility".

In the plan's list and not changed, as the plan says for tests that pass at once:
`ResumeConstructor.Core.CompositionRoot/Program.cs`, `ResumeConstructor.Core.Application/Mail/MailRegistration.cs`
and `ResumeConstructor.Core.DAL/DalRegistration.cs`.

No file outside the plan's list was changed.

## Decisions Made

- **The boundary of the check is inclusive.** A cookie exactly as old as the interval is checked. The issue time
  of a cookie is kept in whole seconds, so in a running host the check comes up to one second early, never late.
- **A cookie without an issue time is checked on every call.** The scheme always writes the issue time; a cookie
  without one cannot be paced, and checking it is the safe side.
- **The message of the refusal names `Always`.** It is the value the setting must have, not the value it was
  given. The tests assert that the given value (`SameAsRequest`, `None`) is not in the message.
- **Default settings in the tests.** The tests use the lifetime and the interval of `appsettings.json` (thirty
  days, five minutes), as the plan's behaviours are written in those numbers. `HostSettingsTests` pins both
  defaults, so a change of a default fails there first.
- **The second host of the key-ring test gets the same test clock** as the first, so the cookie is as old on
  both.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Stronger proof] The stored stamp is counted, not only inferred**
- **Found during:** Task 1
- **Issue:** The plan proves "the account is asked once per interval" only by which answers set a cookie. The
  prohibition "the stamp check never reads the account on every request" has `verification: test`, and a cookie
  header does not show a read.
- **Fix:** Every host of `SessionStampTests` gets a counting wrapper around the real `AccountSignInStore`. The
  tests assert the number of reads of the stored stamp: 0 within the interval, 1 at the interval, still 1 a
  minute later with the new cookie; 1 for a changed stamp and 1 for a missing account.
- **Files modified:** `IntegrationTests/Session/SessionStampTests.cs`
- **Commit:** `3180510`

**2. [Rule 2 - Stronger proof] A fifth start test for the value `None`**
- **Found during:** Task 2
- **Issue:** The truth says the host refuses every value that is not `Always`. The plan's tests give only
  `SameAsRequest`; `CookieSecurePolicy.None` is a third value.
- **Fix:** `CreateClient_ProductionWithCookieSecureNone_FailsAndNamesTheSetting`. `SessionStartupTests` has five
  tests, not four. Every refusal test also asserts that the error has exactly one failure.
- **Files modified:** `IntegrationTests/Hosting/SessionStartupTests.cs`
- **Commit:** `9076b8e`

**3. [Rule 1 - Test that would depend on the wall clock] The tests send the cookie themselves**
- **Found during:** Task 1
- **Issue:** The plan signs in with `TestAccounts.SignInAsync`, which needs a client that keeps cookies. That
  cookie store drops a cookie by the clock of the test process, while the host writes the expiry by the test
  clock. With a fixed start time of the test clock the tests would fail on the day the real clock passes it.
- **Fix:** Both classes use a client without cookie handling, read the cookie from the `Set-Cookie` header of the
  sign-in and send it in a `Cookie` header. The account is still made with `TestAccounts.CreateVerifiedAsync`.
  This also lets a test choose between the first cookie and the renewed one.
- **Files modified:** `IntegrationTests/Session/SessionLifetimeTests.cs`, `SessionStampTests.cs`
- **Commit:** `3180510`

**4. [Rule 2 - Stronger proof] The renewal test isolates the sliding**
- **Found during:** Task 1
- **Issue:** On a host with the default interval of five minutes the stamp check itself issues the cookie again
  on any call after five minutes, so "the answer sets the cookie again after sixteen days" would pass without
  any sliding.
- **Fix:** `GetSession_UsedAfterHalfTheLifetime_RenewsTheCookie` runs on the host with a stamp check interval of
  forty days, like the test of the first half. It also asserts that the expiry of the new cookie is exactly the
  call plus thirty days, and that thirty-six days after the sign-in the first cookie reads as signed out.
- **Commit:** `3180510`

**5. [Rule 2 - Stronger proof] The sign-in after a stamp change carries the outdated cookie**
- **Found during:** the review of the plan's diff, after Task 2
- **Issue:** A browser that signs in again after a reset still sends its old cookie. On that call the check
  deletes the old cookie and the sign-in sets the new one in the same answer; were the order the other way
  round, nobody could sign in again. The first form of the test sent no cookie with the sign-in.
- **Fix:** `PostSignIn_AfterAStampChange_GivesAWorkingSession` signs in one interval after the change with the
  old cookie in the request and takes the last cookie the answer sets. The test passed at once: the answer holds
  the deletion first and the new session last.
- **Files modified:** `IntegrationTests/Session/SessionStampTests.cs`
- **Commit:** `384ca9d`

**6. [Docs rule] Three stale statements of the API document corrected**
- **Found during:** Task 2
- **Issue:** `ResumeConstructor.Core.API/docs/README.md` is in the plan's list for the three new rules. Its part
  "Session" said "No route needs a session yet, so no test reaches the two events", its row `Account/` named two
  of the five endpoint classes, and "Responsibility" named two of the five account routes. The documentation
  rules say a doc describes what the repository does now.
- **Fix:** The bullet on the events names `LanguageTests` for the `401` and says that no test reaches the `403`.
  The row `Account/` and the sentence of "Responsibility" name the routes that exist on this branch: sign-up,
  sign-in, the session, sign-out and the language.
- **Files modified:** `ResumeConstructor.Core.API/docs/README.md`
- **Commit:** `101bf65`

---

**Total deviations:** 6 (4 stronger proofs, 1 test made independent of the wall clock, 1 docs rule).
**Impact on plan:** No production behaviour beyond the plan. There is one test more than planned: five start
tests in place of four; the twelve session tests and the three fresh-host tests are the planned ones by name. No
check, rule or test was weakened, skipped or disabled.

## Issues Encountered

- **Build errors on the first build of new code**, all fixed in the code: `MA0002` for `ShouldNotBe` on two
  strings (now an ordinal `string.Equals`), `CS8600` for a nullable status text in `FreshHostLogTests`, and
  `SCR0009` for the indentation of a wrapped constant in `SessionOptionsValidator`.
- **The background task of the started host ended with exit code 1.** That is the forced stop by process id, not
  a failure of the host.

## Known Stubs

None. No changed file holds a placeholder, an empty stand-in value or a "to do" note.

## Threat Flags

None. The plan adds no route, no file access and no schema. The threat register is covered as planned:
T-02-77 (the stamp check; D4), T-02-78 (accepted; the window is proved by
`GetSession_StampChangedWithinTheInterval_IsStillSignedIn` and written in both docs), T-02-79 (the start refusal;
D7), T-02-80 (thirty days sliding; D1), T-02-81 (the key ring per database; D3). No package was installed
(T-02-SC).

## User Setup Required

None - no external service configuration required.

## For the owner

- `.planning/QUESTIONS.md`, row 36: the key ring is stored without encryption at rest, and every first start on a
  new database logs one warning of the framework for it. The build keeps it so until the production host is
  chosen. `FreshHostLogTests` look at Error and above only, so this warning does not fail them.
- A production host now needs `Session:CookieSecure` to be `Always` (the default of `appsettings.json`), so it has
  to be reached over HTTPS, directly or behind a proxy that ends TLS. A host in any environment other than
  Development that sets another value does not start.

## Notes for later plans

- **Plan 25 (the reset route) and the browser tests.** A password reset ends the other sessions at their next
  stamp check, not at once: up to `Session:StampCheckInterval` (five minutes) after the reset an older session
  still works. A backend test of "a reset ends every session" moves a `TestClock` by five minutes, as
  `SessionStampTests` does. A browser test cannot move the clock: it needs a short interval, for example the
  environment value `Session__StampCheckInterval: "00:00:01"` among the settings of `playwright.config.ts`, and
  a wait of that length. The session of the browser that did the reset is not special: a reset signs nobody in,
  and its old cookie ends at the check too.
- **With a short interval every call after the interval gets a `Set-Cookie`.** A test that asserts "this answer
  sets no cookie" on a session older than the interval has to use a long interval (`SessionLifetimeTests` uses
  forty days) or a fresh session.
- **A sign-in that carries an outdated cookie answers with two `Set-Cookie` headers** for `rc_session`: the
  deletion first, the new session last. A test that reads the cookie of a sign-in takes the last one.
- **Test hosts and the environment.** `ResumeApiFactory` runs in Development unless told otherwise. A test host
  in Production (or any other environment) starts only with `Session:CookieSecure` = `Always`, which is the
  default; a test that sets `SameAsRequest` there gets an `OptionsValidationException`.
- **A test of the cookie on a test clock sends the cookie by hand**: a client that keeps cookies drops them by
  the clock of the test process, not by the test clock.
- **Docs that lag, outside this plan's list:**
  - `ResumeConstructor.Core.API/Session/SessionOptions.cs`: the class summary says the validator refuses a host
    "whose two times are not positive" and does not name the rule of `CookieSecure`.
  - `ResumeConstructor.Core.API/ApiRegistration.cs`: the doc comment of `AddApi` says the two times of the
    section `Session` are checked at the start and that the events answer `401`; it names neither the start
    refusal nor the stamp check.
  - `ResumeConstructor.Core.CompositionRoot/docs/README.md`, "Settings": the rows of `Session` do not say that
    `CookieSecure` must be `Always` outside Development.
  - `src/backend/docs/testing.md` and the document of `ResumeConstructor.Core.IntegrationTests` do not name the
    test folders `Session/` and `Hosting/` or the four new classes.
  - `ResumeConstructor.Core.API/docs/README.md` names the account routes of this branch only; the routes that
    plan 23 builds in the same wave (e-mail verification and resend) have to be added to "Responsibility" and to
    the row `Account/` after the merge.
- **Test helpers are private copies** again (`Answer`, the send helper, `TempFolder`, the capturing logger of
  `FreshHostLogTests`), because `Infrastructure/` was outside the list. `CapturedLogs` has no query over all
  entries; a plan with that folder in its list can add one and drop the private logger.

## Next Phase Readiness

- The session is complete on the server for plan 25: a reset only has to change the stamp, which
  `IAccountLinkStore.ResetPasswordAsync` already does, and every older session ends within one interval.
- No blocker. ACCT-03 and ACCT-05 are shared with other plans of the phase, so they are left for the pass after
  the wave.

## Self-Check: PASSED

- The eight files of the diff from `2ccf8c6` to the head exist, and every one of them is in the plan's list.
- The five commits `3180510`, `478d141`, `9076b8e`, `101bf65` and `384ca9d` are ancestors of the head.
- `commits: 5` is measured with `git rev-list --count 2ccf8c6cb4c1752cd7bf3ad4ed6a68693db91076..HEAD` before the
  commit of this file; `tokens: 17502` is the character count of that diff divided by four.
- Both verify commands of the plan ran again after the last feat commit and exited 0; the one test class changed
  afterwards ran again and passed.
- The work tree was clean after the last task commit, `Program.cs` shows no difference from the base, and no
  started program is left running (nothing listens on port 5424).

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
