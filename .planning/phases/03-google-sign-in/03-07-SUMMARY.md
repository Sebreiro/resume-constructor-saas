---
phase: 03-google-sign-in
plan: 07
subsystem: auth
tags: [dotnet, aspnet-identity, ef-core, sqlite, sign-up, email-verification, account-takeover, concurrency]

requires:
  - phase: 02-accounts
    provides: The password sign-up, the verification link, the reset link, the e-mail queue with its mail interval
  - phase: 03-google-sign-in
    provides: Plan 03 - the table `account_login`, the login port `IAccountLoginStore` and `AccountLoginProviders.Google`
provides:
  - Port `IAccountRestartStore` (`RestartSignUpAsync`, `CreateLinkedAsync`) with `RestartSignUpDto`, `NewLinkedAccountDto` and `LinkedAccountOutcome`
  - Adapter `AccountRestartStore` on Identity's user manager, registered as the fifth scoped account port
  - `SignUpService` restarts the sign-up of an unverified account; no password of an account that two sign-ups touched survives
  - `EmailVerificationService` queues the reset-password e-mail after a verification of an account with no password and no link of Google
  - The account-exists e-mail names the password and Google, in English and in Spanish
  - Tests `AccountRestartStoreTests`, `SignUpTwiceTests`, `PasswordlessSignInTests`; `SignUpKnownAddressTests` changed
affects: [03-13 sign-up with Google (uses CreateLinkedAsync), 03 web app texts of the sign-up and verify pages, phase 20 account export and deletion]

actuals:
  tokens: 54075
  tasks: 3
  commits: 6

plan_head_before: f514e635f0c65049d45b57e5177b4f591d72e22e
plan_head_after: a34d81504af0c2c5d1208e8cd20d616c41a22187

tech-stack:
  added: []
  patterns:
    - "A change of an account that spans several rows is one transaction and one try that is repeated: read, judge on what was read, write on the row version that was read; a beaten try clears the context and is made again"
    - "An unverified account belongs to nobody: a second sign-up restarts it, a sign-up through a provider that vouches for the address replaces it whole"
    - "A use case that cannot learn whether an e-mail was queued notifies the mail worker anyway; a pass that finds no row sends nothing"
    - "A route test reads the n-th caught e-mail of one recipient and moves the test clock between two e-mails"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/IAccountRestartStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/RestartSignUpDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/NewLinkedAccountDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/LinkedAccountOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountRestartStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/AccountRestartStoreTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignUpTwiceTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/PasswordlessSignInTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/EmailVerificationService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/Texts/en.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Mail/Texts/es.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignUpKnownAddressTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md

key-decisions:
  - "A restart removes the password with one call of the user manager's RemovePasswordAsync, which renews the security stamp also when no hash is stored; the language is stored in the same write"
  - "The restart applies the mail interval itself, inside its transaction, with its own copy of the stamp rule, because the mail step of AccountStore opens a transaction of its own and sits outside the plan's file list"
  - "RestartSignUpAsync answers a bool, so SignUpService notifies the mail worker after every restart, also when the interval held the e-mail back"
  - "When the restart answers false, the account was verified in the meantime: SignUpService queues the account-exists e-mail, as for a verified account"
  - "CreateLinkedAsync looks the address up as it is given (the caller trims) and answers AddressTaken for a verified holder and KeyInUse for a subject another account holds; every answer but Created stores nothing"
  - "A try that another request beat, or whose row the database refuses, is made again, at most five times; a fifth refusal is an error"
  - "AccountSignInStore is unchanged: it already answers an account without a password as an unknown address, after one password check"
  - "EmailVerificationService asks the login port for the ways in after a verification and queues the reset e-mail through AccountMailRequest, so the mail interval and the worker signal apply as for every requested e-mail"

patterns-established:
  - "StoreAsync in AccountRestartStore: at most five tries, each in one transaction, committed only for the stored answer"
  - "VerifyingRestartStore (SignUpTwiceTests): a stand-in around a port that makes another request's change just before the call, to force the state a race would give"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The restart port starts the sign-up of an unverified account again in one transaction and never changes a verified account, also one verified after it was read"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountRestartStoreTests.cs#RestartSignUpAsync_* (8 tests)"
        status: pass
  - id: D2
    description: "The restart port makes a verified account with no password, its consents and its link in one transaction, and replaces an unverified account of the address whole"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "AccountRestartStoreTests#CreateLinkedAsync_* (7 test cases); AccountStoreTests pass unchanged (26 tests)"
        status: pass
  - id: D3
    description: "Two sign-ups for one address leave no password, the earlier link stops working, and a resend after the mail interval gives a working link"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "SignUpTwiceTests (6 tests), SignUpKnownAddressTests#PostSignUp_KnownUnverifiedAddress_RemovesTheHashAndRenewsTheStamp"
        status: pass
  - id: D4
    description: "A verification of an account with no way in queues the reset-password e-mail, whose link sets a password that signs in; an account with a password gets none"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "SignUpTwiceTests#PostVerifyEmail_AccountWithoutAWayIn_QueuesTheResetPasswordMail and #PostVerifyEmail_AccountWithAPassword_QueuesNoResetMail"
        status: pass
  - id: D5
    description: "A verified account is unchanged by a second sign-up, also one with only a link of Google, and the answer and the hashing work of a known address stay those of a new one"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "SignUpKnownAddressTests (8 tests), PasswordlessSignInTests#PostSignUp_VerifiedAccountWithOnlyAGoogleLink_Returns204AndQueuesTheAccountExistsMail"
        status: pass
  - id: D6
    description: "A sign-in for an account without a password is answered exactly as for an unknown address, after one password check"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "PasswordlessSignInTests#PostSignIn_AccountWithoutAPassword_* (2 tests), SignInTests pass unchanged"
        status: pass
  - id: D7
    description: "The account-exists e-mail names the password and Google after the sign-in link, in English and in Spanish, with the same placeholders in both text files"
    verification:
      - kind: integration
        ref: "PasswordlessSignInTests#SendMail_AccountExists_SaysPasswordOrGoogle (2 cases), OutboxWorkerTests, OutboxSignalTests"
        status: pass
  - id: D8
    description: "The documents of Application, DAL.Abstractions, DAL and API describe the rule in the present tense"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Projects (15 tests)"
        status: pass

duration: 32min
completed: 2027-01-01
status: complete
---

# Phase 3 Plan 07: No password survives two sign-ups Summary

**A second password sign-up for an unverified address restarts the account through the new port
`IAccountRestartStore`: the stored password is removed, the new one is not stored, the security stamp is new, and
the consents and the language are those of the second sign-up. Whoever then verifies the address gets the
reset-password e-mail and sets the only password. The same port makes the account of a sign-up with Google and
replaces an unverified account of the address whole.**

## Performance

- **Duration:** 32 min
- **Started:** 2026-12-31T23:45:57Z
- **Completed:** 2027-01-01T00:18:00Z
- **Tasks:** 3 of 3
- **Files changed:** 18 (8 created, 10 modified), 2385 lines added, 57 removed
- **Commits:** 6 task commits (measured from the ledger), plus the commit of this summary

## Accomplishments

- The hole of Phase 2 is closed (open question 57, finding M3, U-02-01). A person who signs up with somebody
  else's address cannot keep the account through the password: the next sign-up for that address removes the
  password, and the reader of the mailbox sets a new one by e-mail after the verification.
- `IAccountRestartStore` has two members. `RestartSignUpAsync` starts an unverified sign-up again in one
  transaction. `CreateLinkedAsync` makes a verified account with no password, its consents and its link, and
  deletes an unverified account of the address in the same transaction. No type of Identity and no type of EF
  Core is named in the port.
- `SignUpService` has three branches for a known address: a verified account is unchanged and gets "you already
  have an account"; an unverified account is restarted; an account verified while the request ran is treated as
  verified. The answer stays 204 and the hash is still made before the address is looked up.
- `EmailVerificationService` queues the reset-password e-mail after a verification of an account that has no
  password and no link of Google. The answer of the route is unchanged.
- The account-exists e-mail says, after the sign-in link: "You can sign in with your password or with Google,
  whichever your account has." The Spanish text says the same.
- The four documents (Application, DAL.Abstractions, DAL, API "Account routes") describe the rule.

## Task Commits

| Task | Step | Commit | Subject |
|------|------|--------|---------|
| 1 | RED | `a644e9c` | test(03-07): add failing tests for the restart port, with the port and its types |
| 1 | GREEN | `af06527` | feat(03-07): implement the restart port: restart an unverified sign-up, make a linked account |
| 2 | RED | `9549f5a` | test(03-07): add failing tests for a second sign-up that keeps no password |
| 2 | GREEN | `83cef14` | feat(03-07): a second sign-up for an unverified address keeps no password |
| 3 | RED | `9a41fb6` | test(03-07): add tests for an account without a password on the password routes |
| 3 | GREEN | `a34d815` | feat(03-07): the account-exists e-mail names both ways in, and the documents follow |

No refactor commit was needed.

## TDD Gate Compliance

The plan is of the type `execute`; its three tasks are `tdd="true"`. Each RED run wrote a JUnit report, and
`check tdd-red-evidence` classified each record as `RED_EVIDENCE_OK` (`target_test_failed`).

| Task | RED run | What failed, and why | GREEN run |
|------|---------|----------------------|-----------|
| 1 | 15 of 15 failed, exit 2 | Every test failed on "No service for type IAccountRestartStore has been registered". The tests need the port and its types to compile, so the port is in the RED commit and the failure is the missing adapter, not an assertion | 41 of 41 passed (`AccountRestartStoreTests` 15, `AccountStoreTests` 26) |
| 2 | 6 of 14 failed, exit 2 | Assertions: the hash was still stored, the sign-in with the first password answered 204, the earlier link answered 204, no second or third e-mail came. The 8 tests that passed are the ones that must pass unchanged or that pin the verified branch | 45 of 45 passed (five classes) |
| 3 | 2 of 5 failed, exit 2 | The two cases of `SendMail_AccountExists_SaysPasswordOrGoogle`: the sentence was not in the texts. The other three tests passed at RED: they pin what the sign-in store and the sign-up already do for an account without a password, which is what the plan expects ("change `AccountSignInStore` only when a test shows a difference") | 49 of 49 passed, and 15 of 15 architecture tests |

A mutation check was made for the retry of Task 1 and undone: with one try instead of five,
`RestartSignUpAsync_AccountVerifiedAfterItWasRead_ChangesNothingAndReturnsFalse` and
`RestartSignUpAsync_AccountChangedAfterItWasRead_IsMadeOnTheNewRow` fail with `ConcurrencyFailure`, so both go
through the retry.

## What the port answers

| Member | Answer |
|--------|--------|
| `RestartSignUpAsync` | `true` when the sign-up was started again; `false` when no account has the id or the address is verified, and then nothing is changed. The restart is made also when the mail interval holds the e-mail back |
| `CreateLinkedAsync` | `Created`; `AddressTaken` when a verified account holds the address; `KeyInUse` when another account holds the subject. Every answer but `Created` stores nothing and leaves an unverified account of the address as it was |

`CreateLinkedAsync` gives only the outcome. The caller made the id of the account, so it has it; the security
stamp of the new account is read through `IAccountSignInStore.GetSecurityStampAsync` when a session is made.

## Checks and results

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | 0 warnings, 0 errors (after each task and at the end) |
| Task 1: `--filter-class "*AccountRestartStoreTests" "*AccountStoreTests"` | 41 of 41 passed |
| `AccountRestartStoreTests`, five runs in a row | 15 of 15 each run |
| Task 2: `--filter-class "*SignUpKnownAddressTests" "*SignUpTwiceTests" "*VerifyEmailTests" "*SignUpTests" "*ResendVerificationTests"` | 45 of 45 passed |
| Task 3: `--filter-class "*PasswordlessSignInTests" "*SignInTests" "*OutboxWorkerTests" "*OutboxSignalTests"` | 49 of 49 passed |
| Task 3: ArchitectureTests, namespaces `Documentation` and `Projects` | 15 of 15 passed |
| All test classes the plan names, one run on the final state | 135 of 135 passed |
| No Identity or EF Core type in the four files of the port | none found |
| `AccountRestartStore.cs` size | 356 lines, 14 methods |
| `SignUpService.cs` and `EmailVerificationService.cs` hold no logger | none found |
| Both text files: the new sentence, and the same placeholders per e-mail | yes |

Not run, by the rules of this run: the whole backend suite. The test classes outside the plan's list that reach
the sign-up or the verify route through `TestAccounts.CreateVerifiedAsync` (for example `ForgotPasswordTests`,
`ResetPasswordTests`, `SecretLogTests`, the session and language classes) were not run here. They sign up once
with a password and verify, which this plan does not change; the full run at the end of the phase covers them.

## Decisions Made

- **One call removes the password and renews the stamp.** The plan words it as "remove the hash if there is one,
  renew the stamp". The user manager's `RemovePasswordAsync` does both in one write, also when no hash is
  stored, so one call serves both cases. `RestartSignUpAsync_UnverifiedAccountWithoutAHash_StillRenewsTheStamp`
  proves it.
- **The mail interval is applied inside the restart.** "All in one transaction" rules out the mail step of
  `AccountStore` (`AccountMailQueue.AddUnlessRecentAsync`), which opens its own transaction and whose stamp step
  is private. `AccountMailQueue.cs` is not in the plan's file list, so `AccountRestartStore` has its own copy of
  the rule (`TakeMailStampAsync`).
- **The worker is told after every restart.** The port answers a bool, as the plan's table says, so the use case
  cannot tell whether an e-mail was queued. A notification with nothing queued costs one empty pass.
- **A restart that answers false falls back to the verified branch.** The account was verified between the read
  of the use case and the restart. The owner then gets "you already have an account".
- **The reset e-mail goes through `AccountMailRequest`.** So it is held by the mail interval like every
  requested e-mail, and the worker is told. Neither use case holds a logger.
- **`AccountSignInStore` did not change.** The two sign-in tests of `PasswordlessSignInTests` pass on the store
  as it is.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing proof] Tests beyond the behaviour lists**
- **Found during:** Tasks 1 and 2
- **Issue:** The behaviour lists do not cover the retry of the store, the e-mail after the interval, a failed
  write in the middle of a replacement, or the fallback of the use case when the account is verified in between.
  Each is a rule the threat model leans on (T-03-23).
- **Fix:** Added `RestartSignUpAsync_AfterTheMailInterval_QueuesTheVerificationMailAgain`,
  `RestartSignUpAsync_AccountVerifiedAfterItWasRead_ChangesNothingAndReturnsFalse`,
  `RestartSignUpAsync_AccountChangedAfterItWasRead_IsMadeOnTheNewRow`,
  `CreateLinkedAsync_ConsentRowsCannotBeWritten_KeepsTheUnverifiedAccount` and
  `PostSignUp_AccountVerifiedWhileItSignsUpAgain_ChangesNothingAndQueuesTheAccountExistsMail`.
- **Files modified:** `AccountRestartStoreTests.cs`, `SignUpTwiceTests.cs`
- **Commits:** `a644e9c`, `9549f5a`

**2. [Rule 1 - Wrong statement] The comment of `DalRegistration.AddDal` and a sentence of the DAL document**
- **Found during:** Tasks 1 and 3
- **Issue:** The comment said "the four account ports", and the DAL document said `AccountLoginStore` is the only
  class that calls the login methods of the user manager. `AccountRestartStore` adds a link when it makes a
  linked account, so both statements were wrong after this plan.
- **Fix:** The comment names five ports. The document says `AccountLoginStore` is the only class that finds an
  account by a link and that changes the ways into an account that exists, and names `AccountRestartStore` as
  the one other class that adds a link. Both files are in the plan's list.
- **Commits:** `af06527`, `a34d815`

### Notes on the plan's wording

- `SendMail_AccountExists_SaysPasswordOrGoogle` is one theory with two cases, English and Spanish.
- The theory `CreateLinkedAsync_SameSubjectTwiceAtOnce_MakesOneAccount` has two cases: the other call with the
  same address answers `AddressTaken`, with another address `KeyInUse`.

**Files changed outside the plan's list:** none. `AccountSignInStore.cs` is in the list and is unchanged.

## For the owner

Two consequences of the rule are in `.planning/QUESTIONS.md` and are built as the entries' defaults say; an
answer of the owner can change them.

- **Entry 65 (settles entry 57).** A person who signs up twice before verifying has no password after the
  verification and sets one through the reset-password e-mail that the verification sends. Neither of the two
  passwords they typed works.
- **Entry 76.** Inside the mail interval a second sign-up ends the earlier verification link while no new e-mail
  is sent. The reader of the mailbox uses "send again" after the interval and gets a working link. Somebody who
  keeps signing up with a victim's address can so keep ending the links; the sign-up limit and the mail interval
  bound it (T-03-25, accepted).

The two sentences of the account-exists e-mail are drafts, as every text: English "You can sign in with your
password or with Google, whichever your account has.", Spanish "Puedes iniciar sesión con tu contraseña o con
Google, según lo que tenga tu cuenta."

## Notes for later plans

- **Plan 13 (sign-up with Google)** calls `IAccountRestartStore.CreateLinkedAsync` with an id it makes, the
  trimmed address, the language, the two consents, the time, `AccountLoginProviders.Google` and the subject. It
  gets only the outcome. Two calls at once with one subject and one address answer `Created` and `AddressTaken`;
  with two addresses `Created` and `KeyInUse`. No e-mail is queued for a linked account.
- **The web app** should say on the verify page that an e-mail for setting the password may follow, and the
  sign-up texts should not promise that the typed password is kept when the address was signed up before. The
  answers of the routes are unchanged, so no contract change is needed.
- **A restart does not touch links.** An unverified account has none today: a linked account is verified from
  the start, and a link is added only by a signed-in owner. A later plan that lets an unverified account hold a
  link has to decide what a restart does with it.
- **The mail-interval rule exists twice**, in `AccountMailQueue` and in `AccountRestartStore.TakeMailStampAsync`.
  A later plan may give `AccountMailQueue` a stamp step that takes part in a caller's transaction and remove the
  copy.
- **A refused row is retried.** A `DbUpdateException` inside a change of the restart store is a beaten try and
  is made again, so rows that can never be written throw only after the fifth try.
- **Test helpers are copied.** A gate helper of the kind `WriteSeam`, `PairGate` or
  `HeldTransactionInterceptor` is a private type in four classes (`AccountLinkStoreTests`,
  `AccountLoginStoreTests`, `AccountPasswordStoreTests`, `AccountRestartStoreTests`), and a stand-in around the
  password hasher is a private type in five (`AccountSignInStoreTests`, `AccountStoreTests`,
  `SignInLongValueTests`, `SignUpKnownAddressTests`, `PasswordlessSignInTests`). They are candidates for the
  test infrastructure folder.
- **ACCT-06 is shared** by the plans of this phase; this plan does its part and does not finish the requirement.

## Known Stubs

None. No placeholder, no empty value and no unwired data in the files of this plan.

## Threat Flags

None. The plan adds no route, no table and no file access. The new port is reached only by `SignUpService`; its
two changes are the mitigations of T-03-23, and T-03-24 and T-03-26 are pinned by the tests named in the plan.

## Self-Check: PASSED

- The 8 created files exist, and the 6 task commits are ancestors of HEAD.
- `commits: 6` is `git rev-list --count f514e63..a34d815`.
