---
phase: 03-google-sign-in
plan: 13
subsystem: auth
tags: [dotnet, aspnet-core, openid-connect, sign-up, consent, cookies, data-protection, rate-limiting, openapi, generated-client]

requires:
  - phase: 03-google-sign-in
    provides: Plan 07 - `IAccountRestartStore.CreateLinkedAsync`, which makes a linked account and replaces an unverified account of the address in one transaction
  - phase: 03-google-sign-in
    provides: Plan 09 - `GoogleCookies`, `GoogleFlowOptions` (`Google:SignUpLifetime`), `GoogleSignUpLimitPolicy` and the problem code `GoogleSignUpExpired`
  - phase: 03-google-sign-in
    provides: Plan 11 - the callback that sets the cookie of a pending sign-up, `GoogleCookies.ReadPendingSignUp` / `DeletePendingSignUp`, and the test helper `GoogleFlow`
provides:
  - Route `GET /api/account/google/pending-sign-up` (`GooglePendingSignUpEndpoint`, operation `getGooglePendingSignUp`)
  - Route `POST /api/account/google/sign-up` (`GoogleSignUpEndpoint`, operation `googleSignUp`) under `GoogleSignUpLimitPolicy`
  - Contract types `GooglePendingSignUpState`, `GooglePendingSignUpResponseDto`, `GoogleSignUpRequestDto` and the route constants `ApiRoutes.AccountGooglePendingSignUp`, `ApiRoutes.AccountGoogleSignUp`
  - Port `IGoogleSignUpService.SignUpAsync(GoogleSignUpCommandDto, CancellationToken)` with `GoogleSignUpResultDto` and `GoogleSignUpOutcome` (`Created`, `Invalid`, `DocumentsChanged`, `Expired`), and its use case `GoogleSignUpService`
  - Test helpers `GoogleFlow.ReachConsentPageAsync`, `GoogleFlow.SignUpBody`, `GoogleFlow.AcceptAsync`
  - Test classes `GoogleSignUpTests` and `UnverifiedReplacementTests`
  - The contract copy and the generated client, mocks and schemas of both operations
affects: [03-14 web app page that finishes a Google sign-up, 03-15 link routes, 03-17 connect, 03-25]

tech-stack:
  added: []
  patterns:
    - "Who signs up with Google comes from the protected cookie only; the request type has no member for an address or a subject"
    - "A refusal the visitor can correct (a field rule, a changed document version) keeps the cookie of a pending sign-up; a refusal that ends the sign-up deletes it"
    - "A use case that makes an account from an outside identity checks that the product can keep that identity before anything else, and reports one outcome for every case that ends the sign-up"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GooglePendingSignUpState.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GooglePendingSignUpResponseDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/Account/GoogleSignUpRequestDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/IGoogleSignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleSignUpCommandDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleSignUpOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/Account/GoogleSignUpResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/GoogleSignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GooglePendingSignUpEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/GoogleSignUpEndpoint.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/GoogleSignUpTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Google/UnverifiedReplacementTests.cs
    - src/frontend/user-app/src/api/generated/model/google-pending-sign-up-response-dto.zod.ts
    - src/frontend/user-app/src/api/generated/model/google-pending-sign-up-state.zod.ts
    - src/frontend/user-app/src/api/generated/model/google-sign-up-body.zod.ts
    - src/frontend/user-app/src/api/generated/model/google-sign-up-request-dto.zod.ts
    - src/frontend/user-app/src/api/generated/mocks/model/google-pending-sign-up-response-dto.ts
    - src/frontend/user-app/src/api/generated/mocks/model/google-pending-sign-up-state.ts
    - src/frontend/user-app/src/api/generated/mocks/model/google-sign-up-request-dto.ts
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/AccountEndpoints.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/AccountRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Infrastructure/GoogleFlow.cs
    - src/frontend/user-app/contract/api.json
    - src/frontend/user-app/src/api/generated-mocks.test.ts
    - src/frontend/user-app/src/api/generated/endpoints/account/account.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.faker.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.msw.ts
    - src/frontend/user-app/src/api/generated/mocks/account/account.ts

key-decisions:
  - "A browser without a pending sign-up that can be read and is not too old answers 409 GoogleSignUpExpired at once, whatever the body holds: the route reads the cookie before it asks the use case, because there is nobody to sign up"
  - "Every answer with the code GoogleSignUpExpired deletes the cookie of a pending sign-up; the validation answer and the documents-changed answer keep it, so the visitor corrects the form and sends it again"
  - "GoogleSignUpExpired is also the answer when the store reports that a verified account holds the address or that the Google account is linked, when the subject of the cookie is empty or longer than 255 characters, when the address of the cookie is not an address the product accepts, and when the stamp of the new account cannot be read"
  - "The use case checks who signs up first, then the rules of the fields (every broken one reported), then the version names, and only then calls the store"
  - "The address of the new account is the address of the cookie without the blanks around it, in the letter case Google sent"
  - "A caller who is signed in already is not refused: the new session replaces the old one"
  - "The pending route takes no limit, asks no use case and no stored data, answers the three cases without a usable cookie alike, and sets Cache-Control no-store"
  - "The greatest length of a subject, 255, is a constant of the use case: it is the length the OpenID Connect rules allow and the length a stored link holds"

patterns-established:
  - "A test of a cookie the stand-in cannot produce writes the cookie with the cookie helper of the host and sends it from a client that keeps no cookies"
  - "A theory over named refusals brings the host into each state through one helper and asserts what no refusal may do"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "GET /api/account/google/pending-sign-up answers 200 with the state Pending and the address Google reported after a callback that started a sign-up, and with the state None and no other member without a cookie or with one that is too old; no answer sets, renews or deletes the cookie, and the answer may not be cached"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/GoogleSignUpTests.cs#GetPendingSignUp_AfterACallbackForANewAddress_AnswersPendingWithTheAddress, #GetPendingSignUp_WithoutTheCookie_AnswersNone, #GetPendingSignUp_CookieOlderThanItsLifetime_AnswersNone, #GetPendingSignUp_AnyAnswer_KeepsTheCookie"
        status: pass
  - id: D2
    description: "POST /api/account/google/sign-up with the acceptance answers 204, sets the session cookie and deletes the cookie of a pending sign-up"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignUpTests#PostGoogleSignUp_Accepted_Returns204SetsTheSessionCookieAndDeletesThePendingCookie"
        status: pass
  - id: D3
    description: "The account of a Google sign-up has a verified address from the start, no password, two consents of the current versions with the time of the clock, the language the app sent and one link to the Google account; no e-mail is queued and no mail stamp exists; a later sign-in at Google opens the same account"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignUpTests#PostGoogleSignUp_Accepted_StoresAVerifiedAccountWithoutAPassword, #PostGoogleSignUp_ThenAGoogleSignIn_OpensTheSameAccount, #PostGoogleSignUp_AddressWithBlanksAround_IsStoredTrimmed"
        status: pass
  - id: D4
    description: "Who signs up comes from the cookie alone: a body that names another address or subject is ignored, and the request type has no such member"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignUpTests#PostGoogleSignUp_BodyNamesAnotherAddressOrSubject_IsIgnored"
        status: pass
      - kind: other
        ref: "The published schema GoogleSignUpRequestDto in src/frontend/user-app/contract/api.json holds acceptsDocuments, termsVersion, privacyVersion and language only"
        status: pass
  - id: D5
    description: "A sign-up without the acceptance or with a bad language code answers 400 ValidationFailed with the field errors, and one with another version name answers 409 DocumentsChanged; nothing is made and the cookie of a pending sign-up is kept"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignUpTests#PostGoogleSignUp_WithoutTheAcceptance_Returns400WithRequiredAndMakesNothing, #PostGoogleSignUp_OtherVersionNames_Returns409DocumentsChanged, #PostGoogleSignUp_UnknownLanguage_Returns400ValidationFailed, #PostGoogleSignUp_SeveralBrokenRules_ReportsTheFieldsBeforeTheVersions"
        status: pass
  - id: D6
    description: "A sign-up without a pending sign-up, with one that is too old, a second time after a success, or with a copy of a used cookie answers 409 GoogleSignUpExpired and makes nothing"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignUpTests#PostGoogleSignUp_WithoutThePendingCookie_Returns409GoogleSignUpExpired, #PostGoogleSignUp_PendingCookieOlderThanItsLifetime_Returns409GoogleSignUpExpired, #PostGoogleSignUp_SecondTimeAfterSuccess_Returns409GoogleSignUpExpired, #PostGoogleSignUp_CookieSentAgainAfterSuccess_Returns409GoogleSignUpExpired"
        status: pass
  - id: D7
    description: "When a verified account took the address, or an account was linked to the Google account, since the callback, the sign-up answers 409 GoogleSignUpExpired, deletes the cookie and changes nothing"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignUpTests#PostGoogleSignUp_AddressVerifiedSinceTheCallback_Returns409GoogleSignUpExpiredAndChangesNothing, #PostGoogleSignUp_SubjectLinkedSinceTheCallback_Returns409GoogleSignUpExpired"
        status: pass
  - id: D8
    description: "A pending sign-up whose subject is empty or longer than 255 characters, or whose address is empty or no address, never reaches the store and answers 409 GoogleSignUpExpired; a subject of exactly 255 characters is accepted"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignUpTests#PostGoogleSignUp_IdentityTheStoreCannotHold_Returns409GoogleSignUpExpiredAndMakesNothing, #PostGoogleSignUp_SubjectOfTheGreatestLength_IsAccepted"
        status: pass
  - id: D9
    description: "The sign-up needs the request header, is limited per client address with a Retry-After answer, and no refusal sets a session cookie"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "GoogleSignUpTests#PostGoogleSignUp_WithoutTheRequestHeader_Returns400RequestHeaderMissing, #PostGoogleSignUp_OverTheLimit_Returns429WithRetryAfter, #PostGoogleSignUp_AnyRefusal_SetsNoSessionCookie; Protection/RequestHeaderTests.cs#EveryMappedRoute_NotAGetWithoutTheHeader_Returns400WithTheCode"
        status: pass
  - id: D10
    description: "An account that holds the address without a verified address is deleted whole when the visitor accepts, and a new account with a new id is made; the earlier password and the earlier verification link stop working; nothing is deleted before the acceptance"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Google/UnverifiedReplacementTests.cs#PostGoogleSignUp_UnverifiedAccountOfTheAddress_IsDeletedAndANewAccountIsMade, #PostGoogleSignUp_UnverifiedAccountOfTheAddress_EarlierPasswordAndLinkStopWorking, #Callback_UnverifiedAccountBeforeTheAcceptance_IsStillThere"
        status: pass
  - id: D11
    description: "The contract copy equals the served document, every operation declares a success answer and every error answer is ProblemDetails; the generated client, mocks and schemas hold both operations, and every generated mock passes its schema"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/OpenApi ApiContractTests and ProblemDocumentTests; ResumeConstructor.Core.ArchitectureTests (whole project)"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/generated-mocks.test.ts"
        status: pass
      - kind: other
        ref: "corepack pnpm run typecheck in src/frontend/user-app"
        status: pass

actuals:
  tokens: 39180
  tasks: 3
  commits: 5

plan_head_before: 3c7345f166f8120bbf8fd56a63148ec717bc47b3
plan_head_after: ed9635a19bc4566191a1aab7c132fa1f4111d111

duration: 28min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 13: The sign-up with Google Summary

**Two routes finish a Google sign-up: one tells the page whose sign-up is pending, the other makes a verified
account without a password, with its consents and its link to the Google account, once the visitor accepts the
two documents, and replaces an unverified account of the address whole.**

## Performance

- **Duration:** 28 min
- **Started:** 2027-01-01T01:53:09Z
- **Completed:** 2027-01-01T02:21:08Z
- **Tasks:** 3
- **Commits:** 5 (measured from the recorded base)
- **Files changed:** 31 (12 backend source and test files created, 6 backend files modified, 13 files of the
  contract copy and the generated client)
- **Realized size:** 39180 tokens, as characters of the whole diff divided by four; about 6700 of them are the
  contract copy and generated files

## Accomplishments

- `GET /api/account/google/pending-sign-up` answers `200` with the state `Pending` and the address Google
  reported, or with the state `None`. It only reads the cookie of a pending sign-up: it never sets, renews or
  deletes it, asks no use case and no stored data, and its answer may not be cached.
- `POST /api/account/google/sign-up` carries the acceptance, the two version names and the language. On success
  it makes the account, sets the session cookie as the sign-in route does, deletes the cookie of a pending
  sign-up and answers `204`.
- The account has a verified address from the start, no password, two consents of the current versions, the
  language the app sent and the link to the Google account. No e-mail is sent or queued.
- Who signs up comes from the protected cookie only. `GoogleSignUpRequestDto` has no member for an address or a
  subject, and a body that names one is ignored.
- An account that holds the address without a verified address is deleted whole in the transaction that makes
  the new account; the password of whoever made it and every verification link sent for it stop working.
  Nothing is deleted before the acceptance.
- Every refusal has its code, and none makes or changes an account or sets a session cookie.
- The contract copy, the generated client, the mocks and the schemas hold both operations, and the two project
  documents describe the routes and the use case.

## Task Commits

| Task | Commit | Type | What |
|------|--------|------|------|
| 1 (RED) | `8a5ea1b` | test | Failing tests of the two routes, the `GoogleFlow` helpers and the two route constants the tests call |
| 1 (GREEN) | `1fad836` | feat | The contract types, the port with its types, `GoogleSignUpService`, its registration, the two endpoints and their mapping |
| 2 (RED) | `73492f6` | test | Failing tests of the refusals, and `UnverifiedReplacementTests` |
| 2 (GREEN) | `f2a0db1` | feat | The validation, documents-changed and expired answers, the deletion of the cookie, the check of who signs up, the declared `400` |
| 3 | `ed9635a` | feat | The contract copy, the generated client and mocks, the mock check, the API document and the Application document |

The summary is committed on its own after these five.

## TDD Gate Compliance

Tasks 1 and 2 ran test first. The plan's type is `execute`, so the gate applied per task.

- **Task 1 RED** (`8a5ea1b`): `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release
  --no-build --filter-class "*GoogleSignUpTests"` ended with exit code 2: 9 cases ran and 9 failed. Eight failed
  on the status assertion, `404` instead of `200` or `204`, because neither route was mapped; one failed because
  the account was not made. The evidence check answered `RED_EVIDENCE_OK`, reason `target_test_failed`, for
  `PostGoogleSignUp_Accepted_Returns204SetsTheSessionCookieAndDeletesThePendingCookie`. No build, load or
  fixture fault.
- **Task 1 GREEN** (`1fad836`): the same class passed with `GoogleSignInFlowTests` and `RequestHeaderTests`,
  31 of 31, and `ContractTypeTests` 4 of 4.
- **Task 2 RED** (`73492f6`): `--filter-class "*GoogleSignUpTests" "*UnverifiedReplacementTests"` ended with
  exit code 2: 45 cases ran, 19 failed and 26 passed. Each of the 19 failed on an assertion of a planned
  refusal: the status or the code of a validation or documents-changed answer, the deletion of the cookie on
  an expired answer, and the refusal of a subject or an address the store cannot hold. The evidence check
  answered `RED_EVIDENCE_OK`, reason `target_test_failed`, for
  `PostGoogleSignUp_WithoutTheAcceptance_Returns400WithRequiredAndMakesNothing`.
- **Task 2 GREEN** (`f2a0db1`): the plan's four classes passed, 64 of 64.
- **No refactor commit:** nothing needed one.

Two points a reader should know:

- The RED commit of task 1 holds one production file, `ApiRoutes.cs`, with the two route constants. The tests
  name the routes by these constants, so the test project would not compile without them. No behaviour came
  with them: both routes answered `404`.
- Of the 26 cases that passed at the RED of task 2, 9 are the cases of task 1 and 17 are new cases that were
  green from the start: the three of `UnverifiedReplacementTests`, the eight of
  `PostGoogleSignUp_AnyRefusal_SetsNoSessionCookie`, and the tests of the trimmed address, the subject of the
  greatest length, the missing request header, the two of the missing cookie and the second request after a
  success. The
  behaviour they prove came with task 1: the one store call of `CreateLinkedAsync` replaces an unverified
  account, and the interim route answered every refusal `409` without a session cookie. They are proofs the
  plan asks for, and they hold the behaviour in place; they did not drive new code.

## What the sign-up answers

In the order the outcomes are decided:

| Outcome | Answer | Cookie of a pending sign-up |
|---------|--------|-----------------------------|
| The request has no request header | `400` `RequestHeaderMissing` | Kept |
| The client address is over the limit | `429` `RateLimited` with `Retry-After` | Kept |
| No cookie, one that cannot be read, or one that is too old, whatever the body holds | `409` `GoogleSignUpExpired` | Deleted |
| The subject of the cookie is empty or over 255 characters, or its address is not an address | `409` `GoogleSignUpExpired` | Deleted |
| No acceptance, or a language code of another shape | `400` `ValidationFailed` with every broken field rule | Kept |
| Another version name of either document | `409` `DocumentsChanged` | Kept |
| A verified account holds the address by now, or the Google account is linked by now | `409` `GoogleSignUpExpired` | Deleted |
| Anything else | `204` with the session cookie | Deleted |

## Checks and results

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | Passed, 0 warnings, 0 errors, after every code change |
| Task 1: `GoogleSignUpTests`, `GoogleSignInFlowTests`, `RequestHeaderTests` | Passed, 31 of 31 |
| Task 1: `ContractTypeTests` | Passed, 4 of 4 |
| Task 2: `GoogleSignUpTests`, `UnverifiedReplacementTests`, `SignUpTwiceTests`, `RateLimitTests` | Passed, 64 of 64 |
| Task 3: `ApiContractTests`, `ProblemDocumentTests`, run together with `GoogleSignInFlowTests`, `RequestHeaderTests` and `UnpublishedRouteTests` after the last code change | Passed, 45 of 45 |
| The whole `ArchitectureTests` project, after the last edit of a backend test file and of the documents | Passed, 35 of 35 |
| `corepack pnpm run typecheck` | Passed |
| `corepack pnpm exec vitest run --project component src/api/generated-mocks.test.ts`, run alone | Passed at the first start, 2 of 2 |
| A second run of `generate:api` and `generate:worker` | Changed nothing: the hash over every generated file was the same before and after |
| `prettier --check` and `eslint` on `generated-mocks.test.ts`, `prettier --check` on the contract copy | Passed |
| `corepack pnpm run generate:check` | Could not run on this machine: it ends with `spawnSync pnpm ENOENT`, the machine limit the notes of the run name. The hash comparison above stands in for it |

Not run, by the rules of the run: the whole backend test solution, `pnpm check`, `pnpm check:full` and the
browser tests.

## Decisions Made

- **The cookie is read before the use case is asked.** A browser without a usable pending sign-up answers
  `409` `GoogleSignUpExpired` whatever its body holds. There is nobody to sign up, so a field error first
  would send the visitor to correct a form that cannot be sent.
- **Expired means "start again at Google".** One code covers every case in which the pending sign-up cannot be
  finished: no cookie, an old one, a used one, an address a verified account took, a Google account that was
  linked, and values the product cannot keep. Each such answer deletes the cookie. The next sign-in at Google
  runs the linking rule again and tells what holds now.
- **A refusal the visitor can correct keeps the cookie.** The validation answer and the documents-changed
  answer leave the pending sign-up in place.
- **The order of the checks in the use case:** who signs up, the field rules with every broken one reported,
  the version names, the store.
- **The address** is the address of the cookie without the blanks around it, in Google's letter case.
- **A signed-in caller is not refused.** The new session replaces the old cookie.
- **The pending route takes no limit.** It reads one cookie and touches nothing stored.
- **255** is a constant of the use case, `MaxSubjectLength`, with its reason in its comment.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical check] A pending sign-up the product cannot keep is refused before the store**
- **Found during:** Task 2
- **Issue:** Plan 11 left two checks to this plan: the length of the subject and the shape of the address.
  Without them a cookie with an empty address or one that is no address made the store throw, and the route
  answered `500`; a subject over 255 characters, or an empty one, made an account on the test database, which
  does not enforce the length of the column.
- **Fix:** `GoogleSignUpService` checks first that the subject is not empty and not over 255 characters and
  that the trimmed address keeps `AccountRules.CheckEmail`; otherwise the outcome is `Expired` and the store
  is not called.
- **Files modified:** `GoogleSignUpService.cs`, `IGoogleSignUpService.cs`, `GoogleSignUpTests.cs`
- **Commit:** `f2a0db1` (tests in `73492f6`)

**2. [Rule 1 - Stale documentation] Sentences of the API document that the new routes made wrong**
- **Found during:** Task 3
- **Issue:** The document said that eleven routes are mapped and ten published, that eight take a limit, that
  no route takes `GoogleSignUpLimitPolicy` yet, that a later change reads the cookie of a pending sign-up, and
  that every route but `getSession` is under the request header check.
- **Fix:** The counts are thirteen, twelve and nine; the limit and the cookie sentences say what holds now;
  the header sentence says "every route that is not a `GET`".
- **Files modified:** `ResumeConstructor.Core.API/docs/README.md`
- **Commit:** `ed9635a`

### Notes on the plan's wording

- **More tests than the plan lists.** Added: the trimmed address, several broken rules at once, a copy of a
  used cookie sent again, a Google account linked since the callback, values the store cannot hold, and a
  subject of exactly 255 characters. `PostGoogleSignUp_WithoutThePendingCookie_Returns409GoogleSignUpExpired`
  is a theory over a body with and without the acceptance.
- **One test name is shorter than a natural one** because a line holds 120 characters:
  `PostGoogleSignUp_SubjectLinkedSinceTheCallback_Returns409GoogleSignUpExpired`.
- **Task 1 left the refusals to task 2, as the plan splits them.** Between the two GREEN commits the route
  answered every refusal `409` `GoogleSignUpExpired`.
- **The contract test was red between task 1 and task 3**, as the plan's split implies: the routes were served
  from task 1 on, and the copy was written in task 3.
- **The type of the last commit is `feat`**: it publishes the two operations to the app.

## Files changed outside the plan's list

None. All 31 files are in the plan's list; the generated files fall under
`src/frontend/user-app/src/api/generated/**`.

Two documents outside the list may want a sentence and were left alone, by the rule of the run:

- `src/backend/docs/code-architecture.md`, section "The linking rule": its row on a sign-up that starts does
  not yet say what the acceptance does.
- `README.md`, the row of `/sign-up/google`: correct as it is; no change needed.

## For the owner

Nothing to do.

That a Google sign-up replaces an unverified account of the same address is the default of the run
(`.planning/QUESTIONS.md`, entry 65). The choices this plan took where the context left them open are the
eight under "Decisions Made"; the two a person is most likely to want to look at are that an expired answer
always deletes the cookie, and that a signed-in caller may finish a sign-up and is then signed in as the new
account.

## Notes for later plans

- **Plan 14, the page that finishes a sign-up.** Call `getGooglePendingSignUp` when the page opens. The state
  `None` means there is nothing to finish: send the visitor to the sign-in page. `email` is there only with
  the state `Pending`; the generated schema has it as a string, null or absent.
- **`googleSignUp` answers.** `204`: the browser is signed in, so read the session again. `400`
  `ValidationFailed`: field errors on `acceptsDocuments` (`Required`) and `language` (`Invalid`); the pending
  sign-up is still there. `409` `DocumentsChanged`: show the current versions and let the visitor accept
  again; the pending sign-up is still there. `409` `GoogleSignUpExpired`: the pending sign-up is gone, so the
  only way on is a new sign-in at Google. `429` `RateLimited` carries `Retry-After`.
- **Two codes share `409`.** The page must read `code`, not the status.
- **The generated mock** `getGetGooglePendingSignUpResponseMock` picks the state at random and `email`
  independently of it, so a page test passes the two members it needs.
- **Tests.** `GoogleFlow.ReachConsentPageAsync(client, email, subject)` brings a browser to the pending
  state; `GoogleFlow.AcceptAsync(client, body)` sends the sign-up; `GoogleFlow.SignUpBody(...)` builds a body
  with the current versions by default.
- **The limit.** `RateLimits:GoogleSignUp` counts refused requests too: a test that sends several sign-ups from
  one host may need a host with a higher limit.
- **Plans 15 and 17.** `GoogleSignUpOutcome.Expired` hides which of its reasons applied, on purpose: the answer
  does not tell whether an address has a verified account.

## Known Stubs

None. Nothing in the changed files is a placeholder, and both routes are wired to real data.

## Threat Flags

None. Both routes and the trust boundary of the cookie are in the plan's threat model (T-03-49 to T-03-53),
and each mitigation has its test. No package was installed (T-03-SC).

## Self-Check: PASSED

- The 31 changed files exist in the tree.
- The five task commits `8a5ea1b`, `1fad836`, `73492f6`, `f2a0db1` and `ed9635a` are ancestors of the head.
- The tree was clean before this file was written.
- The one program started for the contract flow, the backend host, was stopped by its own process id, and
  nothing listens on its port.
