---
phase: 03-google-sign-in
plan: 20
subsystem: docs
tags: [documentation, google-sign-in, decision-records, rule-matrix, playwright]
status: complete

# Dependency graph
requires:
  - phase: 03-google-sign-in
    provides: "plans 01 to 19, 21 to 25 and both code review fixes - the finished code the documents describe"
provides:
  - Documents of the repository, the backend, its projects and the web app that describe the finished Google sign-in
  - Record 0007 completed where the build went on from it
  - Question 57 settled and questions 81 to 87 added in .planning/QUESTIONS.md
  - keyboard.spec.ts on the shared keyboard steps of e2e/account.ts
affects: [phase-03-verification, phase-04, phase-20, phase-34]

# Actuals - chars/4 over the realized diff (440,511 characters of git diff base..HEAD). 335,867 of them are
# docs/rule-matrix.md, whose table Prettier aligned again after two cells grew; without it the diff is 104,644.
actuals:
  tokens: 110128
  tasks: 3
  commits: 4
plan_head_before: ddb73cc9895d1c69fe9e3b0ec97324350e4956cc
plan_head_after: 8b8e163265b3bb03084a0c1a2292b10c81d9efbb

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A document names the test class that proves a rule, and the class is looked up in the test project before it is named"

key-files:
  created:
    - .planning/phases/03-google-sign-in/03-20-SUMMARY.md
  modified:
    - README.md
    - docs/architecture/decisions/0003-one-address-and-the-api-contract.md
    - docs/architecture/decisions/0004-error-codes-and-request-protection.md
    - src/backend/docs/code-architecture.md
    - src/backend/docs/testing.md
    - src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.Google/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/ForgotPasswordLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/ResendVerificationLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/SignInLimitPolicy.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/SignUpLimitPolicy.cs
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/rules.md
    - src/frontend/user-app/docs/rule-matrix.md
    - src/frontend/user-app/docs/decisions/0002-dev-and-e2e-use-the-real-backend.md
    - src/frontend/user-app/e2e/keyboard.spec.ts
    - src/frontend/user-app/playwright.config.ts
    - src/frontend/user-app/src/api/mock-worker.ts
    - src/frontend/user-app/src/features/account/try-again-button.tsx
    - .planning/QUESTIONS.md

key-decisions:
  - "The two sentences of record 0004 that later codes and limits made untrue are corrected in place, and its decision is left as it is."
  - "The question about a limited callback of a connect says both halves: the redirect goes to the sign-in page with the code failed, and that page sends a signed-in user on to the account page without a text."
  - "The published contract still does not name the 429 of verifyEmail and resetPassword. The API document no longer promises it, because question 58 holds that as the answer of the run."

patterns-established: []

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The index, the architecture, the testing document, record 0007, the host's document and the document of the integration tests describe the code of Google sign-in"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release (35 of 35: links, records, dependency lists)"
        status: pass
    human_judgment: true
    rationale: "The tests check links, records and dependency lists. That each sentence is true was checked by reading the code beside it."
  - id: D2
    description: "The project documents name the seventeen account routes, the nine use case ports with their outcomes, the three health checks and the tests of the identity client"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release"
        status: pass
    human_judgment: true
    rationale: "No tool compares the tables of these documents with the code"
  - id: D3
    description: "The README, the app document, rules F-13 and F-14 with their rows, and the open questions describe the finished phase"
    requirement: ACCT-06
    verification:
      - kind: other
        ref: "pnpm run check:matrix; pnpm run format:check; pnpm run check:no-backend-calls"
        status: pass
    human_judgment: true
    rationale: "No tool compares the sentences with the code, and the questions are for the owner"
  - id: D4
    description: "keyboard.spec.ts uses the shared steps of e2e/account.ts and proves what it proved before"
    verification:
      - kind: e2e
        ref: "e2e/keyboard.spec.ts (8 tests, each on Chromium and WebKit)"
        status: pass
    human_judgment: false

# Metrics
duration: 11min
completed: 2027-01-01
---

# Phase 3 Plan 20: The documents of the phase Summary

**Every document that describes Google sign-in was read against the code after both review fixes: 14 backend and
repository documents and 4 web app documents corrected, question 57 settled and seven new questions written**

## Performance

- **Duration:** about 11 min
- **Started:** 2027-01-01T06:06:18Z
- **Completed:** 2027-01-01T06:17:00Z
- **Tasks:** 3
- **Files modified:** 27, and this summary

## Task Commits

1. **Task 1: the backend's index, architecture, testing document, record 0007, host and test documents** - `160a259` (docs)
2. **Task 2: the documents of the product projects** - `cca5278` (docs)
3. **Task 3: the README, the web app's documents and the open questions** - `644dd07` (docs)
4. **The allowed extras: the keyboard spec and three comments** - `8b8e163` (test)

## What was corrected, by document

**`src/backend/docs/code-architecture.md`**

- The list of options classes lacked `GoogleFlowOptions`, `GoogleOptions` and `GoogleStandInOptions`.
- The rule on `ProblemResults` lacked its third method, `Unavailable` (`503` without a code).
- "Six limits" and "four entries" are nine limits on seven entries. Added: the shared count of reset-password and
  set-password, and that the two removals take no limit.
- "The route issues the cookie again through `WayInAnswers`" was wrong for the connect: the callback issues it. The
  proofs of the connect and of the disconnect are named.
- The linking rule now says what the acceptance of a sign-up and a connect do to a link.
- The review item "a `GET` changes nothing" names its one exception.

**`src/backend/docs/testing.md`**: the folder `Google/`, the four Google settings of a test host, and the helper
`GoogleFlow` were missing.

**Record 0007**: "the parts below are built by the same phase" became "every part is in the code". Added: the wait of
thirty seconds after a failed first load, a linked account whose address is not verified, the connect, the start
rules that hold in every environment, and the result code of a connect that went well. Corrected: user secrets are
read by a Development host only.

**Records 0003 and 0004 of the repository, record 0002 of the web app**: 0003 and 0002 link record 0007 now. In 0004,
"All eight problem codes" is the first eight, and the limited routes of Google sign-in are named.

**The host's document**: three rows of options classes with what each refuses, every reader of `App:PublicAddress`,
the shared count under `RateLimits:ForgotPassword`, and the start rules outside Development with their test class.

**The document of the integration tests**: "nine account routes" are seventeen, "three account ports" are five, and 26
test classes were not named. The helpers `GoogleFlow`, `StandInPage` and `CapturedLogEntry` were missing.

**API**: "No answer is a redirect" (the callback always is one), "no route of the sign-in writes a log line" (event
`4000` does), "today the one check is `database`" (there are three), where the Google routes are tested, and the
promise about `429`, which the change of the contract did not keep.

**API.Abstractions**: eight routes with their types were missing. "Every account route but the session route answers
`204`" was wrong, and the last four codes are not "before the routes that answer them" any more.

**Application.Abstractions**: "five ports" are nine, with four new rows and the results that carry a security stamp.

**Integration.Abstractions**: that the adapter logs no secret is proved by tests and no longer only a review item.

**Integration.Google**: two sentences about warnings stood under the rule on time; three test classes and the
exemption of the test server were not named.

**Integration.GoogleStandIn**: the test that proves its log rule is named.

**`README.md`**: the map names the second forwarded path, the account page is where ways to sign in are changed, and
the Google limits of a local run are named.

**The app document**: a page the browser kept drops its old answers before it asks again, the browser tests'
backend gets the stand-in's settings, the shared keyboard steps and `google-keyboard.spec.ts` are named.

**`rules.md` and `rule-matrix.md`**: F-14 said that a `problem` carries no trace id; it does, and the text says when
a page shows it. The scope of F-14 named the start screen only. F-13 names both forwarded paths; its rule, proof
and scope are the same.

**No wrong sentence found**: `src/backend/AGENTS.md`, `src/frontend/AGENTS.md`, the documents of Application, DAL and
DAL.Abstractions, and the backend records 0002 and 0005.

## Deviations from Plan

### Files outside the plan's list

- **Comments of four limit policies** (`cca5278`): "the four limits" and "the other three limits" were wrong since the
  Google limits. Comments only; the API project builds with no warning.
- **Comments of three web files, and the keyboard spec** (`8b8e163`): allowed by the dispatch of this plan. The shared
  `stopsThrough` throws on a part with no stop, so the spec is stricter than before.
- **Records 0003 and 0004 of the repository, record 0002 of the web app**: links, and the two sentences named above.

### A step of the plan that was not followed

- The plan names the summaries of the earlier plans as reading. They were not read: the code itself was read in their
  place, with the run's notes, because the review fixes made parts of the summaries old.

**Total deviations:** the files above, and one step replaced. **Impact:** no behaviour of the product changed.

## Findings where the code is at fault

None. No place was found where the code breaks a decision. Two points to know:

- `verifyEmail` and `resetPassword` answer `429`, and the published contract does not name it. That is the answer
  question 58 holds, so nothing is reported as broken; the API document only stopped promising the change.
- The class comment of `RateLimitTests` still says "the four limits". The class tests those four, so it is not
  wrong, and it was left.

## For the owner

New rows of `.planning/QUESTIONS.md`, each a default the phase took without an answer:

- **81**: the framework's request line is closed in code, so no log level setting turns it on.
- **82**: adding a password shares the limit of the reset-password route; removing a way in has no limit.
- **83**: removing a way in that is not there answers `204` and changes nothing.
- **84**: a connect does not ask whether Google verified the address.
- **85**: a connect over the limit ends on the account page without a text.
- **86**: a Google sign-up whose address was taken meanwhile says that the sign-up has ended.
- **87**: the replacement of an unverified account has a port of its own.

Row **57** now says what was built: neither password of a repeated sign-up stays.

## Checks

| Check | Result |
|-------|--------|
| ArchitectureTests, the whole project | 35 of 35 passed |
| Build of the API project, after the comment changes | 0 warnings, 0 errors |
| `pnpm run format:check`, `typecheck`, `check:matrix`, `check:no-backend-calls` | passed |
| eslint on the four web files that changed | passed |
| `e2e/keyboard.spec.ts` on Chromium and WebKit, headless | 16 of 16 passed |

Not run: the integration tests, the component tests and the other browser specs (only comments changed in the
code they cover), and Firefox, which does not start on this machine.

## Known Stubs

None.

## Next Phase Readiness

The documents describe the finished phase. The proof against the real Google client waits for Phase 34.

## Self-Check: PASSED

- This summary and every file of the list exist.
- The commits `160a259`, `cca5278`, `644dd07` and `8b8e163` are in the history of the branch.

---
*Phase: 03-google-sign-in*
*Completed: 2027-01-01*
