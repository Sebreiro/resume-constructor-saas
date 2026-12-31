---
phase: 02-accounts
plan: 11
subsystem: database
tags: [efcore, sqlite, aspnet-identity, transactions, outbox, tokens, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 05: the account store registered in AddDal, the sign-up route, SignUpService and the test helper TestAccounts"
  - phase: 02-accounts
    provides: "Plan 07: the tables account_consent, account_mail_stamp and outbox_message with their entities, the port enums MailKind and DocumentKind, Identity's default token providers and the provider PasswordReset"
provides:
  - "IAccountStore with seven members: CreateAsync, FindByEmailAsync, FindByIdAsync, SetLanguageAsync, QueueMailAsync, CreateEmailVerificationTokenAsync, CreatePasswordResetTokenAsync"
  - "A sign-up that writes the account, one consent row per document, the pending queue row of the verification e-mail and its mail stamp in one transaction, with the password hashed before the transaction opens"
  - "AccountConsentDto and the sixth value Consents of NewAccountDto; SignUpService passes the two consents with the versions of the request"
  - "AccountDto with exactly Id, Email, EmailVerified and Language"
  - "AccountMailQueue: the first e-mail of a new account, and a throttled e-mail that is stored only when the mail stamp of the account and the kind was moved or added"
  - "LinkToken: Encode and TryDecode, the URL-safe form of a token of Identity, for this adapter and for the link adapter of plan 17"
affects: [02-16, 02-17, 02-18, 02-21, 02-22, 02-23, 02-25, phase-33]

actuals:
  tokens: 22630
  tasks: 2
  commits: 4
plan_head_before: 4207e9f185390028566fb0112b5f675a34b92ea1
plan_head_after: 467a7bf756e02055aaa3b5f5d91a4c6d5ae8581d

tech-stack:
  added: []
  patterns:
    - "Slow work (the password hash) is done before a transaction opens; the transaction holds only the inserts"
    - "A call of the store that does not commit clears the change tracker of the scoped context, so a failed call leaves nothing behind for the next call in the same scope"
    - "A throttle is a conditional ExecuteUpdateAsync on a stamp row inside the transaction that writes the row it guards"
    - "A text that comes with a request is decoded with an API that answers a status and never throws"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/AccountConsentDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/AccountDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountMailQueue.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/LinkToken.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/IAccountStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/NewAccountDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/Account/SignUpService.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/SignUpTests.cs

key-decisions:
  - "SetLanguageAsync answers a bool: false when no account has the id, so plan 22 can answer AccountMissing from the port's answer"
  - "QueueMailAsync answers false and writes nothing for an id that has no account"
  - "The language is set through the entry of the change tracker and written by the user manager's update, because the setter of Account.Language is private and Account.cs is not a file of this plan"
  - "A language change that Identity refuses, a concurrency failure included, throws InvalidOperationException with Identity's error codes; the port does not retry"
  - "LinkToken.TryDecode answers false for every text that is not URL-safe Base64 of UTF-8 text and never throws; it accepts no padding and no blank"
  - "The acceptance time of both consents is the time of the sign-up, and the language is stored as the code the request carried, as the plan's flagged assumptions say"
  - "A repeated e-mail inside the interval is dropped silently: the port answers false and nothing is written or logged"

patterns-established:
  - "A test asks the port in a scope of its own (AskAsync), so no test shares tracked entities with the call before it"
  - "A test that needs time to pass gives the host a TestClock it keeps and advances"
  - "A table count before and after a call proves that the call stored nothing"

requirements-completed: [ACCT-01, ACCT-02, ACCT-08]

coverage:
  - id: D1
    description: "A new account, one consent row per document, the queue row of the verification e-mail and its mail stamp are written in one transaction: all of them exist or none"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreateAsync_NewAddress_WritesAccountConsentsQueueRowAndStamp"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreateAsync_ConsentRowsCannotBeWritten_LeavesNoAccount"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreateAsync_KnownAddress_AnswersFalseAndWritesNothing"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreateAsync_SameNewAddressTwiceAtOnce_MakesOneAccount"
        status: pass
    human_judgment: false
  - id: D2
    description: "The password is validated and hashed before the transaction opens; inside it the user manager stores the account with the hash already set"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreateAsync_AnyAddress_HashesThePasswordBeforeTheTransactionOpens"
        status: pass
      - kind: other
        ref: "grep of AccountStore.cs: HashPassword stands before BeginTransactionAsync, and CreateAsync of the user manager takes the account only"
        status: pass
    human_judgment: false
  - id: D3
    description: "A sign-up stores the terms version and the privacy version it carried, each with the time of the acceptance"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/SignUpTests.cs#PostSignUp_NewAddress_StoresTheVersionsOfTheRequest"
        status: pass
    human_judgment: false
  - id: D4
    description: "The port finds an account by its address in any letter case and by its id, and answers with a DTO of four members that holds no hash and no stamp"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#FindByEmailAsync_AnotherLetterCaseAndSpaces_FindsTheAccount"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#FindByEmailAsync_UnknownAddress_ReturnsNull"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#FindByIdAsync_KnownId_ReturnsEmailVerifiedFlagAndLanguage"
        status: pass
    human_judgment: true
  - id: D5
    description: "The language of an account can be changed through the port, with the concurrency stamp honoured"
    requirement: ACCT-08
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#SetLanguageAsync_KnownAccount_ChangesTheStoredLanguage"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#SetLanguageAsync_ChangeIdentityRefuses_ThrowsAndKeepsTheLanguage"
        status: pass
    human_judgment: false
  - id: D6
    description: "A queue row for an account and a kind is written only when the last one of that kind is at least the interval old; the port answers whether it wrote one"
    requirement: ACCT-08
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#QueueMailAsync_WithinTheInterval_AnswersFalseAndWritesNoRow"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#QueueMailAsync_AfterTheInterval_WritesOneRowAndMovesTheStamp"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#QueueMailAsync_AnotherKind_IsNotHeldBackByTheFirstKind"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#QueueMailAsync_ZeroInterval_AlwaysWrites"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#QueueMailAsync_UnknownAccount_AnswersFalseAndWritesNoRow"
        status: pass
    human_judgment: false
  - id: D7
    description: "The port makes a verification token and a reset token in a form that is safe in a URL fragment, and stores no token"
    requirement: ACCT-08
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreateEmailVerificationTokenAsync_KnownAccount_ReturnsAUrlSafeToken"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreatePasswordResetTokenAsync_KnownAccount_ReturnsATokenOfTheResetProvider"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreatePasswordResetTokenAsync_UnknownAccount_ReturnsNull"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#CreateTokens_AnyAccount_StoreNoToken"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs#TryDecode_TextThatIsNoToken_ReturnsFalse"
        status: pass
    human_judgment: false
  - id: D8
    description: "The port and its adapter are scoped, and the port names no Identity type and no EF Core type"
    requirement: ACCT-08
    verification:
      - kind: other
        ref: "grep: no using Microsoft in DAL.Abstractions/Account; DalRegistration.cs has no change and still holds AddScoped<IAccountStore, AccountStore>()"
        status: pass
      - kind: architecture
        ref: "ResumeConstructor.Core.ArchitectureTests: the namespaces Sources, Types and Projects, 19 tests"
        status: pass
    human_judgment: false

duration: 27min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 11: The account store Summary

**The account port now makes an account with its consents and its verification e-mail in one transaction, finds
accounts, changes the language, queues e-mails behind a per-kind interval kept in the mail stamp, and makes the two
link tokens in URL-safe Base64 without storing them.**

## Performance

- **Duration:** 27 min
- **Started:** 2026-12-31T02:40:51Z
- **Completed:** 2026-12-31T03:07:17Z
- **Tasks:** 2 of 2
- **Files changed:** 10 (5 created, 5 modified), all in the plan's list

## Accomplishments

- A sign-up validates and hashes the password first, then opens a transaction and writes the account, one consent
  row per document, the pending queue row of the verification e-mail and the mail stamp. Any failure leaves
  nothing. Two sign-ups of the same new address at the same moment now give one account and one answer `false`;
  before this plan the second one failed on the unique index.
- The port answers questions about accounts with `AccountDto`, which has four members and neither a password hash
  nor a security stamp.
- `QueueMailAsync` is the one throttle for every e-mail later plans queue: one conditional update on the mail
  stamp decides, inside the transaction that writes the queue row.
- `LinkToken` is the only place that knows how a token of Identity is written into a link. Its `TryDecode` is
  ready for the link adapter of plan 17 and never throws for a text of a request.

## Task Commits

1. **Task 1: The sign-up writes the account, the consents and the queue row in one transaction**
   - `f7be593` test: failing tests, with `AccountConsentDto`, the value `Consents` of `NewAccountDto` and the call in
     `SignUpService` the tests compile against
   - `a544619` feat: the transaction in `AccountStore`, `AccountMailQueue.AddFirst`, the port's documentation
2. **Task 2: Lookups, the language, the throttled queue and the link tokens**
   - `88038da` test: failing tests, with the six new port members, `AccountDto` and `LinkToken` as signatures that
     answer nothing
   - `467a7bf` feat: the lookups, `SetLanguageAsync`, `QueueMailAsync` with `AccountMailQueue.AddUnlessRecentAsync`,
     the token members, `LinkToken`

The commit of this summary follows them.

## TDD record

Both tasks ran test first. Each test commit compiles, so every failure is a failed assertion, not a build fault.
The evidence records are in the ignored folder `.gsd/tdd-evidence/02-11/` of the worktree.

| Task | RED run | Evidence check | GREEN run |
|------|---------|----------------|-----------|
| 1 | 8 cases, 5 failed, 3 passed, exit 2 | `RED_EVIDENCE_OK`, target `CreateAsync_NewAddress_WritesAccountConsentsQueueRowAndStamp` | 10 cases, 10 passed, exit 0 |
| 2 | 25 cases, 13 failed, 12 passed, exit 2 | `RED_EVIDENCE_OK`, target `QueueMailAsync_AfterTheInterval_WritesOneRowAndMovesTheStamp` | 26 cases, 26 passed, exit 0 |

What the RED runs do not prove, said plainly:

- **Task 1.** `CreateAsync_AnyAddress_HashesThePasswordBeforeTheTransactionOpens` passed at RED, because the store
  of plan 05 opened no transaction at all. It is a guard for the order from here on, not a test that was seen to
  fail. The two sign-up tests of plan 05 passed too, as they should.
- **Task 2.** Four new tests and one case of the decode test passed against the empty signatures, because they
  prove an absence: `FindByEmailAsync_UnknownAddress_ReturnsNull`,
  `CreatePasswordResetTokenAsync_UnknownAccount_ReturnsNull`,
  `QueueMailAsync_UnknownAccount_AnswersFalseAndWritesNoRow`,
  `QueueMailAsync_WithinTheInterval_AnswersFalseAndWritesNoRow` and the empty text of
  `TryDecode_TextThatIsNoToken_ReturnsFalse`. They are guards too. The within-interval test is given its meaning by
  its two neighbours, which fail unless a row is written after the interval and with an interval of zero.
- **One test was written after the code it covers:** `SetLanguageAsync_ChangeIdentityRefuses_ThrowsAndKeepsTheLanguage`
  was added in the feat commit of task 2, to cover the branch that throws. It was never seen to fail. Its assertion
  that the same scope still reads the stored language is what depends on the change tracker being cleared; this
  was reasoned, not shown by removing the line.

`AccountStoreTests` holds 26 cases; the plan named 15. The eleven more are listed under the deviations.

## Files

Created:

- `ResumeConstructor.Core.DAL.Abstractions/Account/AccountConsentDto.cs`: a document kind and its version.
- `ResumeConstructor.Core.DAL.Abstractions/Account/AccountDto.cs`: `Id`, `Email`, `EmailVerified`, `Language`.
- `ResumeConstructor.Core.DAL/Accounts/AccountMailQueue.cs`: internal and static, takes the context as an
  argument, registered nowhere. `AddFirst` adds a queue row and its stamp and saves nothing;
  `AddUnlessRecentAsync` holds the throttle in a transaction of its own.
- `ResumeConstructor.Core.DAL/Accounts/LinkToken.cs`: internal and static, `Encode` and `TryDecode`, no logging.
- `ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs`: the proofs at the port.

Modified:

- `ResumeConstructor.Core.DAL.Abstractions/Account/IAccountStore.cs`: seven members, no Identity or EF Core type.
- `ResumeConstructor.Core.DAL.Abstractions/Account/NewAccountDto.cs`: the value `Consents`.
- `ResumeConstructor.Core.DAL/Accounts/AccountStore.cs`: 15 methods, the longest body 34 lines.
- `ResumeConstructor.Core.Application/Account/SignUpService.cs`: passes the two consents; it still checks nothing,
  which plan 16 adds.
- `ResumeConstructor.Core.IntegrationTests/Account/SignUpTests.cs`: one test more, and a generic read helper.

`DalRegistration.cs` did not change.

## Decisions Made

- **`SetLanguageAsync` answers a bool.** The plan gave the member without an answer. Plan 22 answers
  `AccountMissing` "when the port finds no account", so the port says whether it found one.
- **`QueueMailAsync` answers false for an id without an account** and writes nothing. The plan did not say; a
  queue row for a missing account would break the foreign key.
- **The language is set through the change tracker's entry.** `Account.Language` has a private setter and
  `Account.cs` is not a file of this plan. The user manager's `UpdateAsync` then writes it, so the concurrency
  stamp is checked and renewed, as the plan asks. A setter method on the entity would read better; that is a change
  of `Account.cs` for a later plan to make if wanted.
- **A refused language change throws.** `InvalidOperationException` with Identity's error codes and nothing of the
  account. The port does not retry a concurrency failure.
- **`TryDecode` accepts only the alphabet.** No padding, no blank, no percent sign, although the framework's
  decoder would skip some of them. A text of a wrong length or with bytes that are no UTF-8 text answers false.
- **Flagged assumptions of the plan, taken as written:** the acceptance time of both documents is the time of the
  sign-up; an e-mail inside the interval is dropped silently; the language is stored as the code the request
  carried.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The framework's decode call throws for a bad text**
- **Found during:** Task 2, the first GREEN run
- **Issue:** `Base64Url.TryDecodeFromChars` answers false only for a buffer that is too small; for a text of an
  impossible length it throws `FormatException`. The case `"a"` of the decode test found it. In plan 17 a link with
  such a token would have become an unhandled exception.
- **Fix:** `Base64Url.DecodeFromChars`, which answers an `OperationStatus`; anything but `Done` is `false`.
- **Files modified:** `LinkToken.cs`
- **Commit:** `467a7bf`

**2. [Rule 2 - Missing critical] A call that fails must not poison the scoped context**
- **Found during:** Task 1 and Task 2
- **Issue:** the context is shared by the whole scope. After a sign-up that rolled back, an e-mail that was held
  back or a language change that was refused, the entities of that call stayed tracked, so the next save in the
  same scope would have tried to write them again.
- **Fix:** `ChangeTracker.Clear()` whenever `CreateAsync` or `AddUnlessRecentAsync` does not commit, and when
  `SetLanguageAsync` is refused. The consent-failure test and the refused-language test assert that the same scope
  works afterwards.
- **Files modified:** `AccountStore.cs`, `AccountMailQueue.cs`, `AccountStoreTests.cs`
- **Commits:** `a544619`, `467a7bf`

### Additions inside the plan's files

- **Tests the plan did not name (11 cases):** `CreateAsync_SameNewAddressTwiceAtOnce_MakesOneAccount`;
  `CreateAsync_ValuesIdentityRefuses_ThrowsAndWritesNothing` (2 cases);
  `QueueMailAsync_UnknownAccount_AnswersFalseAndWritesNoRow`;
  `CreatePasswordResetTokenAsync_KnownAccount_ReturnsATokenOfTheResetProvider`;
  `TryDecode_TextThatIsNoToken_ReturnsFalse` (5 cases);
  `SetLanguageAsync_ChangeIdentityRefuses_ThrowsAndKeepsTheLanguage`. They cover the branches the named tests leave
  open, so the branch share of the coverage gate does not fall because of this plan.
- **The token tests check more than the alphabet:** a decoded token is accepted by the provider it belongs to, and
  a reset token is not accepted by the default provider.
- **The sign-up test sets `Documents:TermsVersion` and `Documents:PrivacyVersion` on its own host**, so the rule of
  plan 16 that a sign-up must carry the current versions will not break it.
- **The message of a refusal names what was refused:** "Identity did not make the account: …" stays as it was, and
  "Identity did not store the language of the account: …" is new.

No file outside the plan's list was changed. No package was installed.

## Issues Encountered

- The option `--report-junit` does not exist in this test platform; the report comes from `--report-xunit-junit`.
- Build errors fixed on the way, each in my own new code: SCR0009 (the indent of a continued line, three times),
  SCR0007 (a line of 129 characters), MA0002 (two string comparisons without a comparer), two missing usings, and
  two calls of a helper whose signature I had changed.
- One extra theory case expected the wrong error codes of Identity for an empty password; the test was corrected.

## Known and bounded

- **Two writes of one account at the same moment.** A language change that meets another write of the same
  account fails Identity's concurrency check and throws. Plan 22 decides whether that is an answer worth its own
  code; today it would be an unhandled exception. No test makes this race.
- **PostgreSQL in Phase 33.** The duplicate check of the sign-up and the first stamp of a kind are safe today
  because SQLite takes its write lock when the transaction begins, so writers go one after the other. PostgreSQL
  does not: two sign-ups of one address will meet at the unique index, and two first e-mails of one kind at the key
  of the stamp. Both need a handler for the violation then. The conditional update of an existing stamp stays
  atomic on both.
- **`TryDecode` does not check that a text is exactly what `Encode` gives.** Whether the framework accepts a last
  character with unused bits set was not tested. Such a text would decode to the same token, which Identity then
  judges, so it grants nothing.
- **The language of a queued e-mail** is read just before the transaction of the queue, not inside it.
- **Coverage was not measured.** The rules of the run forbid the full suite, and the gate is a figure of the full
  suite.

## Checks run

| Check | Result |
|-------|--------|
| Task 1 verify, as the plan gives it: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*AccountStoreTests" "*SignUpTests"` | exit 0; 10 of 10 after task 1, 29 of 29 on the final tree |
| Task 2 verify, as the plan gives it: `… --filter-class "*AccountStoreTests"` | exit 0; 26 of 26 |
| RED evidence check, task 1 and task 2 | `RED_EVIDENCE_OK` twice |
| Neighbour classes `*StoredAccountTests` and `*IdentitySettingsTests` | exit 0; 6 of 6 |
| `CreateAsync_SameNewAddressTwiceAtOnce_MakesOneAccount`, five runs in a row | passed five times |
| Architecture tests, namespaces `Sources`, `Types` and `Projects` | exit 0; 19 of 19 |
| Release build of the integration test project and of the architecture test project, with every analyzer | no error, no warning |
| Acceptance criteria by grep: hash before the transaction; the user manager's create with the account only; `AccountDto` has four properties; `AccountStore` has 15 methods, longest body 34 lines; no logging call in `LinkToken.cs`; `AccountMailQueue` static and registered nowhere; no `IServiceProvider`; no Identity or EF Core using in the port's folder; no claim, login, role or user-token call | all hold |

Not run, by the rules of the run: the full test suite, a build or test of the whole solution, the coverage
measurement, `pnpm check`. The analyzer test project was neither built nor run; nothing in it changed.

## For the owner

Nothing is needed from the owner for this plan.

## User Setup Required

None.

## Next Phase Readiness

- **Plan 16** can call `FindByEmailAsync` and `QueueMailAsync` with `MailKind.AccountExists` or
  `MailKind.VerifyEmail` and the mail interval. `CreateAsync` already answers `false` for a known address.
- **Plan 17** has `LinkToken.TryDecode(text, out token)`: `false` and an empty token for any text that is not a
  link token, never an exception.
- **Plan 18** has `CreateEmailVerificationTokenAsync`, and `QueueMailAsync` works for an account made with
  `TestAccounts.AddStoredAsync`, which has no stamp row: the first e-mail of a kind adds the stamp.
- **Plan 22** has `FindByIdAsync` and `SetLanguageAsync`, which answers `false` for a missing account and throws
  when Identity refuses the change.
- **Plans 21, 23 and 25** queue through `QueueMailAsync`; an interval of zero always queues.
- `STATE.md`, `ROADMAP.md` and `REQUIREMENTS.md` were left to the run that owns them.

## Self-Check: PASSED

- The ten changed files exist in the worktree.
- The commits `f7be593`, `a544619`, `88038da` and `467a7bf` are ancestors of the head.
- The working tree was clean before this summary was written.
