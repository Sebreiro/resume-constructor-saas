---
phase: 02-accounts
plan: 23
subsystem: auth
tags: [aspnetcore, email-verification, identity-tokens, rate-limiting, outbox, openapi, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 17: IAccountLinkStore.ConfirmEmailAsync (Done or LinkInvalid, usable again within the lifetime, signs nobody in)"
  - phase: 02-accounts
    provides: "Plan 11 and 16: IAccountStore.FindByEmailAsync and QueueMailAsync with the mail stamp per kind, AccountRules.CheckEmail, AccountOptions.MailInterval, FieldErrorMapping, ProblemResults"
  - phase: 02-accounts
    provides: "Plan 13: ResendVerificationLimitPolicy and the request header check; the route constants AccountVerifyEmail and AccountResendVerification"
  - phase: 02-accounts
    provides: "Plan 18 and 21: the mail worker, the link form /verify-email#id=…&token=…, OutboxSignal, CaughtMail"
  - phase: 02-accounts
    provides: "Plan 20 and 22: sign-in with 403 EmailNotVerified, the session route, the contract flow"
provides:
  - "IEmailVerificationService: VerifyAsync(accountId as text, token) and ResendAsync(email), both returning EmailVerificationResultDto (Outcome, Errors) with EmailVerificationOutcome (Unknown, Done, Invalid, LinkInvalid)"
  - "POST /api/account/verify-email, the operation verifyEmail, with VerifyEmailRequestDto (accountId, token): 204, 400 LinkInvalid, 500; no limit; sets no cookie"
  - "POST /api/account/resend-verification, the operation resendVerification, with ResendVerificationRequestDto (email): 204 for every address shaped like one, 400 ValidationFailed with a field error on email, 429 with Retry-After, 500"
  - "The test helper MailLink.Parse(body): the page path, the account id and the token of the one link of a caught e-mail"
  - "contract/api.json and the generated client, schemas and mocks with verifyEmail and resendVerification"
affects: [02-24, 02-25, 02-26, 02-27]

actuals:
  tokens: 21123
  tasks: 3
  commits: 5
plan_head_before: 2ccf8c6cb4c1752cd7bf3ad4ed6a68693db91076
plan_head_after: e228cff12b4b72820fc49af024705c7baea57e4b

tech-stack:
  added: []
  patterns:
    - "A route that takes a link posts the account id as a text: a text that is no id is a wrong link like any other, so the use case, not the binder, gives the one answer"
    - "A use case that answers alike for every address returns one outcome for all of them and does its only different work (the queue row and the signal) without changing the result"
    - "A test follows a link as a user does: sign-up through the route, CaughtMail, MailLink.Parse, then the id and the token to the route of the page"
    - "A theory over wrong inputs builds every wrong input in each case and compares the answer of its own case with the answers of all the others"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/IEmailVerificationService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/EmailVerificationResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/EmailVerificationOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/EmailVerificationService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/VerifyEmailRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/ResendVerificationRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/VerifyEmailEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/ResendVerificationEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/MailLink.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/VerifyEmailTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.msw.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts

key-decisions:
  - "The account id of a verification link is read only in the form with hyphens, the form the product writes into a link; any other text is LinkInvalid"
  - "An outcome of the link port other than Done is LinkInvalid, and an outcome of the use case other than Done answers 400 LinkInvalid: the route fails closed"
  - "Send-again for a verified account queues nothing; the e-mail 'you already have an account' stays with sign-up"
  - "The port IEmailVerificationService got VerifyAsync in Task 1 and ResendAsync in Task 2, so no commit holds a member without its behaviour"

patterns-established:
  - "MailLink.Parse is the one reader of a link of a caught e-mail in the backend tests; the reset tests of a later plan use it for /reset-password"
  - "The two new routes answer with no body, so the generated mocks got no response factory and generated-mocks.test.ts needed no new entry"

requirements-completed: [ACCT-02]

coverage:
  - id: D1
    description: "The link of the caught verification e-mail, posted as account id and token, verifies the address: 204 with no body, and sign-in then works"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/VerifyEmailTests.cs#PostVerifyEmail_LinkOfTheCaughtMail_Returns204AndSignInWorks"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/VerifyEmailTests.cs#Parse_LinkOfACaughtMail_GivesPageIdAndToken"
        status: pass
    human_judgment: false
  - id: D2
    description: "Before the address is verified, sign-in with the right password answers 403 EmailNotVerified"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/VerifyEmailTests.cs#PostSignIn_BeforeTheVerification_Returns403EmailNotVerified"
        status: pass
    human_judgment: false
  - id: D3
    description: "The same link used again within its lifetime answers 204 again"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/VerifyEmailTests.cs#PostVerifyEmail_SameLinkAgain_Returns204Again"
        status: pass
    human_judgment: false
  - id: D4
    description: "A link that is wrong in any of seven ways gets one answer, 400 LinkInvalid, equal but for the trace id, and verifies nothing (T-02-74, T-02-76; prohibition: the answer never tells which part was wrong)"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/VerifyEmailTests.cs#PostVerifyEmail_WrongLink_Returns400LinkInvalid"
        status: pass
    human_judgment: false
  - id: D5
    description: "Verifying an address signs nobody in: no answer of the route sets a cookie and the session still reads signed out (T-02-75; prohibition: a verification link never signs anybody in)"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/VerifyEmailTests.cs#PostVerifyEmail_AnyAnswer_SetsNoCookie"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/VerifyEmailTests.cs#PostVerifyEmail_WithoutTheRequestHeader_Returns400RequestHeaderMissing"
        status: pass
    human_judgment: false
  - id: D6
    description: "Send-again answers 204 for every address shaped like one and tells nothing about it: an unverified account gets a new e-mail whose link verifies, an unknown address and a verified account get nothing (T-02-72; prohibition: no answer tells whether the address has an account or is verified)"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_UnverifiedAccount_Returns204AndSendsANewMail"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_UnknownAddress_Returns204AndSendsNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_VerifiedAccount_Returns204AndSendsNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_ThreeKindsOfAddress_AnswerAlike"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_AddressInAnotherLetterCaseWithSpaces_FindsTheAccount"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_OlderLink_StillVerifies"
        status: pass
    human_judgment: false
  - id: D7
    description: "One account gets the e-mail at most once in Account:MailInterval, and one client address may ask only as often as its limit allows: 429 with Retry-After above it (T-02-73)"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_WithinTheMailInterval_Returns204AndSendsNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_OverTheClientLimit_Returns429WithRetryAfter"
        status: pass
    human_judgment: false
  - id: D8
    description: "An empty address or a text that is no address answers 400 ValidationFailed with one field error on email (Required or InvalidEmail)"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/ResendVerificationTests.cs#PostResend_EmptyOrMalformedAddress_Returns400OnEmail"
        status: pass
    human_judgment: false
  - id: D9
    description: "The published document declares every answer of the two routes, and the committed copy and the generated client match it"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi/ApiContractTests.cs#OpenApiDocument_CommittedCopy_EqualsTheServedDocument"
        status: pass
      - kind: other
        ref: "corepack pnpm run typecheck && corepack pnpm exec vitest run --project component src/api"
        status: pass
    human_judgment: false

duration: 18min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 23: E-mail verification and sending the verification e-mail again Summary

**`POST /api/account/verify-email` takes the account id and the token of the link of the verification e-mail and
answers 204 or the one answer 400 `LinkInvalid`; `POST /api/account/resend-verification` answers 204 for every
address shaped like one and sends a new e-mail only to an account that is not verified, inside the mail interval
and the limit per client address.**

Every check the plan names is green. Nothing of the plan is left open.

## Performance

- **Duration:** 18 min
- **Started:** 2026-12-31T12:03:57Z
- **Completed:** 2026-12-31T12:22:00Z
- **Tasks:** 3 of 3
- **Files changed:** 23 (13 backend source and test files, the contract copy, 9 generated files)

## Accomplishments

- `IEmailVerificationService` with `EmailVerificationService`, scoped and registered in `AddAccount`. `VerifyAsync`
  answers `LinkInvalid` for an empty token or an id that is not a GUID in the form with hyphens without asking the
  port, and otherwise maps `IAccountLinkStore.ConfirmEmailAsync`. `ResendAsync` trims the address, checks it with
  `AccountRules.CheckEmail`, finds the account, and only for an account that is not verified calls
  `QueueMailAsync` with `MailKind.VerifyEmail` and `AccountOptions.MailInterval`; it notifies `OutboxSignal` only
  after the port answered that a row was queued. The class takes `IAccountStore`, `IAccountLinkStore`,
  `AccountOptions` and `OutboxSignal` and nothing else, and it holds no logging call.
- `VerifyEmailEndpoint` (`verifyEmail`, tag `account`): declares 204, 400 and 500, has no limit and sets no cookie.
- `ResendVerificationEndpoint` (`resendVerification`, tag `account`): takes `ResendVerificationLimitPolicy.Name`
  and declares 204, 400, 429 and 500.
- `MailLink.Parse(body)` in the test infrastructure: it finds the one `http` or `https` line of a caught e-mail
  and reads the page path and, from the fragment, the account id and the token; it throws unless the e-mail has
  exactly one link with both values.
- The first backend tests that follow a link as a user does: sign-up through the route, the caught e-mail, its
  link, the route of the page.
- `contract/api.json` and the generated client, schemas and mocks hold the two operations.

## Task Commits

1. **Task 1: Verify an address with the link of the caught e-mail** (TDD)
   - `4e19dcd` test(02-23): add failing tests for the verification of an address by its link
   - `c72c673` feat(02-23): verify an address with the link of the e-mail
2. **Task 2: Send the verification e-mail again** (TDD)
   - `d6d1a6a` test(02-23): add failing tests for sending the verification e-mail again
   - `50c3206` feat(02-23): send the verification e-mail again
3. **Task 3: The copy of the document and the generated client follow the two routes**
   - `e228cff` chore(02-23): write the contract copy and the client for the verification routes

## TDD record

The evidence of the RED runs is in `.gsd/tdd-evidence/02-23/` of the worktree (ignored by git): the JUnit reports,
the console output and the records the classifier read.

| Task | RED run | Result | Classifier |
|------|---------|--------|------------|
| 1 | `--filter-class "*VerifyEmailTests"` | exit 2; 13 cases of 7 methods, 10 failed, each on its status assertion (404 of a route that was not mapped) | `RED_EVIDENCE_OK`, `target_test_failed` |
| 2 | `--filter-class "*ResendVerificationTests"` | exit 2; 14 cases of 9 methods, 14 failed, each on its status assertion (404 where 204 or 400 is planned) | `RED_EVIDENCE_OK`, `target_test_failed` |

Semantic assessment of the RED run of Task 1: three cases passed before any production code, and each for a reason
that is not a defect of the test. `PostSignIn_BeforeTheVerification_Returns403EmailNotVerified` proves behaviour
that sign-in has had since plan 20; the plan lists it here as the "before" half of the verification.
`PostVerifyEmail_WithoutTheRequestHeader_Returns400RequestHeaderMissing` is answered by the header check, which
needs no route. `Parse_LinkOfACaughtMail_GivesPageIdAndToken` tests the helper, which the plan has written first.
The target of the record, `PostVerifyEmail_LinkOfTheCaughtMail_Returns204AndSignInWorks`, failed on the planned
assertion.

No RED run failed for a build, discovery or fixture reason. Each GREEN commit follows its RED commit. No refactor
commit was needed.

## Checks

| Check | Result |
|-------|--------|
| Task 1 verify: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*VerifyEmailTests" "*SignInTests" "*RequestHeaderTests"` | exit 0; 42 of 42 pass |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release` (after Task 1 and again after Task 2) | exit 0; 35 of 35 pass both times |
| Task 2 verify: `--filter-class "*ResendVerificationTests" "*VerifyEmailTests" "*RateLimitTests"` | exit 0; 38 of 38 pass |
| `ApiContractTests`, `ProblemDocumentTests` and `RequestHeaderTests` by hand after Task 2 | exit 2; 25 of 26 pass; the one red test is `OpenApiDocument_CommittedCopy_EqualsTheServedDocument`, as the plan says for the time before Task 3 |
| Task 3 verify, part 1: `--filter-class "*ApiContractTests" "*ProblemDocumentTests"` | exit 0; 19 of 19 pass |
| Task 3 verify, part 2: `corepack pnpm run typecheck` | exit 0 |
| Task 3 verify, part 3: `corepack pnpm exec vitest run --project component src/api` | exit 0; 7 files, 64 of 64 pass |
| `corepack pnpm run generate:check` | did not run: the script starts `pnpm` by name and fails with `spawnSync pnpm ENOENT` in this shell, as in plan 22. Done by hand in its place: `generate:api` and `generate:worker` ran again after the commit and `git status` showed no change |
| All backend test classes of the plan in one run after Task 3: `--filter-class "*VerifyEmailTests" "*ResendVerificationTests" "*SignInTests" "*RequestHeaderTests" "*RateLimitTests" "*ApiContractTests" "*ProblemDocumentTests"` | exit 0; 86 of 86 pass |
| Every build of the runs above | no warning and no error |
| The started host | started on `http://127.0.0.1:5423` (the port was free before) with its database file and mail folder in a new folder of the scratch space; process id 17056, found by the port and checked by its command line; stopped with `taskkill //PID 17056 //F` after the copy was written; nothing listened on the port afterwards |

Acceptance criteria, checked again at the end:

- Task 1: the seven tests of `VerifyEmailTests` (13 cases) pass with `SignInTests` and `RequestHeaderTests`; the
  theory posts all seven wrong links in every case and compares status, media type, header names, member names and
  the body without the trace id; `EmailVerificationService.cs` holds no logging call (the one match of a search
  for `log` is the sentence of the doc comment that says so).
- Task 2: the nine tests of `ResendVerificationTests` (14 cases) pass with `VerifyEmailTests` and `RateLimitTests`;
  the three kinds of address are compared by status, content length, body and set of header names; the route uses
  `ResendVerificationLimitPolicy.Name`.
- Task 3: every test of `ApiContractTests` and `ProblemDocumentTests` passes; `contract/api.json` holds
  `verifyEmail` (204, 400, 500) and `resendVerification` (204, 400, 429, 500); the started process is stopped by
  its id.

The whole backend suite, `pnpm check`, `pnpm check:full` and the e2e suite were not run, as the rules of the run
say.

## Files

Backend, created:

- `Application.Abstractions/Account/IEmailVerificationService.cs`, `EmailVerificationResultDto.cs`,
  `EmailVerificationOutcome.cs`: the port and its types.
- `Application/Account/EmailVerificationService.cs`: the two use cases.
- `API.Abstractions/Account/VerifyEmailRequestDto.cs`, `ResendVerificationRequestDto.cs`: the two bodies.
- `API/Account/VerifyEmailEndpoint.cs`, `ResendVerificationEndpoint.cs`: the two routes.
- `IntegrationTests/Infrastructure/MailLink.cs`: the link helper.
- `IntegrationTests/Account/VerifyEmailTests.cs` (7 tests, 13 cases), `ResendVerificationTests.cs` (9 tests, 14
  cases).

Backend, changed:

- `Application/Account/AccountRegistration.cs`: registers the service.
- `API/Account/AccountEndpoints.cs`: maps the two routes.

Frontend, written by the tools and not by hand:

- `contract/api.json`.
- `src/api/generated/endpoints/account/account.ts`, `mocks/account/account.msw.ts`, `mocks/account/account.ts`
  (changed); `model/verify-email-body.zod.ts`, `model/verify-email-request-dto.zod.ts`,
  `model/resend-verification-body.zod.ts`, `model/resend-verification-request-dto.zod.ts`,
  `mocks/model/verify-email-request-dto.ts`, `mocks/model/resend-verification-request-dto.ts` (new).

No file outside the plan's list was changed.

## Decisions Made

- **The id of a link is read in one form.** `VerifyAsync` accepts the account id only as a GUID with hyphens,
  which is the form `MailLinkBuilder` writes. The plan says "not a GUID"; the stricter reading is the safer
  default, and every other text gets `LinkInvalid` like any wrong link.
- **The route fails closed.** The use case maps every outcome of the link port other than `Done` to `LinkInvalid`,
  and the endpoint answers 400 `LinkInvalid` for every outcome other than `Done`.
- **The tests post plain JSON.** `VerifyEmailTests` and `ResendVerificationTests` build their bodies as JSON
  objects with the member names of the wire (`accountId`, `token`, `email`), not from the request DTOs. So the
  tests compiled before the DTOs existed, which a RED run needs, and they prove the wire names.
- **"Nothing was sent" is proved by the mail stamp.** The tests of a verified account and of the mail interval
  read the stamp of the verification kind, which still holds the time of the sign-up on a test clock. Only the test
  of an unknown address, on a host that made no account, also reads the queue table and the mail folder.
- **Two e-mails to one recipient are ordered by a test clock.** The tests that need the first and the second
  verification e-mail wait for the first, advance the clock by one second and then ask again, because the file
  names of the catcher start with the time of the host's clock.
- **No entry in `generated-mocks.test.ts`.** Both routes answer with no body, so the generator made handlers
  (`getVerifyEmailMockHandler`, `getResendVerificationMockHandler`) and no `…ResponseMock` factory. The test that
  compares the factories with `schemaOfMock` passes unchanged.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The port got `ResendAsync` in Task 2, not in Task 1**

- **Found during:** Task 1
- **Issue:** The plan puts the whole port into Task 1 and says "`ResendAsync` is written in Task 2", and it lists
  `IEmailVerificationService.cs` only under Task 1. A port with both members in Task 1 would need a body for
  `ResendAsync` in the service before its tests exist: either the real one, which skips the RED run of Task 2, or
  a member that throws, which the commit of Task 1 would ship.
- **Fix:** Task 1 declares `VerifyAsync` only, and its service takes only the link port. Task 2 adds `ResendAsync`
  to the port and the three other constructor arguments to the service, after its RED run.
- **Files modified:** `IEmailVerificationService.cs` and `EmailVerificationService.cs` in Task 2 (both are files of
  the plan; the first is listed under Task 1 only)
- **Verification:** both RED runs failed on assertions, and the verify commands of both tasks pass
- **Committed in:** `c72c673` and `50c3206`

**2. [Rule 2 - Stronger proof] The tests of a wrong link and of the header check prove that nothing was verified**

- **Found during:** Task 1
- **Issue:** The planned theory compares answers. An answer of 400 does not prove that the address stayed
  unverified, and the reset token of the same account and the token of another account are the two cases where a
  mistake would verify an address (T-02-74).
- **Fix:** `PostVerifyEmail_WrongLink_Returns400LinkInvalid` reads the two accounts after all seven posts and
  finds neither verified; `PostVerifyEmail_WithoutTheRequestHeader_Returns400RequestHeaderMissing` finds the
  account unverified; `PostVerifyEmail_AnyAnswer_SetsNoCookie` also reads the session route, which answers
  `SignedOut`.
- **Files modified:** `VerifyEmailTests.cs`
- **Committed in:** `4e19dcd`

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 stronger proof)
**Impact on plan:** No behaviour differs from the plan and no file outside its list changed. The port, the routes,
the answers and the test names are the planned ones.

## Issues Encountered

- **`generate:check` cannot run in this shell.** `tooling/check-generated.ts` starts `pnpm` by name and gets
  `ENOENT`, as plan 22 found. It is not a check of this plan; its question was answered by running both
  generators again after the commit, which changed nothing.
- **The background task of the host ends with exit code 1.** That is the stop by `taskkill`, not a failure of the
  host: it served `/openapi/v1.json` with 200 at the first try.

## Known Stubs

None. Both routes do their whole work; no value is hardcoded and no text is a placeholder.

## For the owner

Nothing in this plan needs a person. The three flagged assumptions of the plan are built as written and are for
the owner to confirm with the other open points of the phase:

- After the verification the user signs in by hand; the route signs nobody in.
- Send-again for a verified account sends nothing.
- An older verification link stays valid within its lifetime after a newer e-mail was sent
  (`PostResend_OlderLink_StillVerifies`).

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- The app's verification page and the "send again" action can call `verifyEmail` and `resendVerification` of the
  generated client. A wrong link is the problem code `LinkInvalid`; send-again shows the same text for every
  address and handles `429` with `Retry-After`.
- A later test that needs the link of a caught e-mail uses `MailLink.Parse`; for a reset e-mail the path is
  `/reset-password`. The helper asks for exactly one link, so it does not read the e-mail "you already have an
  account", which has two.
- A test that needs two e-mails to one recipient in order waits for the first, advances a `TestClock` and then
  causes the second; `ResendVerificationTests.WaitForMailsAsync` is a private helper that waits for a number of
  e-mails.
- Lagging docs, not in this plan's list: the API document does not name the two routes; the document of
  `Application.Abstractions` does not name `IEmailVerificationService`; the document of the integration tests does
  not name `MailLink`, `VerifyEmailTests` and `ResendVerificationTests`.
- The mock worker and `mock-scenarios.ts` of the app know none of the account operations yet; the plan that builds
  the verification page adds its scenarios.

## Self-Check: PASSED

- Every file under "key-files" exists in the worktree.
- The five commits `4e19dcd`, `c72c673`, `d6d1a6a`, `50c3206` and `e228cff` are ancestors of `HEAD`.
- `commits: 5` is measured with `git rev-list --count 2ccf8c6cb4c1752cd7bf3ad4ed6a68693db91076..HEAD` before the
  commit of this summary. `tokens: 21123` is the count of characters of the added and removed lines of
  `git diff 2ccf8c6..e228cff`, divided by four.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
