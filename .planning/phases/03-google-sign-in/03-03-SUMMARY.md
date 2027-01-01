---
phase: 03-google-sign-in
plan: 03
subsystem: database
tags: [dotnet, ef-core, sqlite, aspnet-identity, external-login, migration, concurrency]

requires:
  - phase: 02-accounts
    provides: The account on Identity inside DAL, the user manager, the three account ports and the migration chain
provides:
  - Table `account_login` by the committed migration `AccountLogins` (provider name, subject, account id)
  - Port `IAccountLoginStore` with `SignInMethodsDto`, `LoginChangeResultDto`, `LoginChangeOutcome`, `AccountLoginProviders.Google`
  - Adapter `AccountLoginStore` on Identity's user manager, registered as one scoped port
  - Tests `AccountLoginTableTests`, `AccountLoginStoreTests`, `AccountPasswordStoreTests`
affects: [03-google-sign-in application use cases, session renewal after a change of the ways in, phase 20 account export and deletion]

actuals:
  tokens: 29316
  tasks: 3
  commits: 6

plan_head_before: ad21086d09b2b15c3d9f48e020edeb3aa6163dcd
plan_head_after: cd203487bb98f6a0f6b9748c14e5d39f20eaf512

tech-stack:
  added: []
  patterns:
    - "A change of the ways into an account is a try that is repeated: read the account row, then its links, judge, store on the row version that was read"
    - "A write the user manager does not stamp (add login) is stored with a new security stamp in one transaction"
    - "A row the database refuses because of a concurrent write is a beaten try, answered as an outcome of the port"
    - "A test holds two calls at the start of a transaction with an EF Core transaction interceptor, or at a user validator when the change has no transaction"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/IAccountLoginStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/LoginChangeOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/LoginChangeResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/SignInMethodsDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/AccountLoginProviders.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountLoginMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountLoginStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261231231635_AccountLogins.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261231231635_AccountLogins.Designer.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/AccountLoginTableTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/AccountLoginStoreTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/AccountPasswordStoreTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/ResumeDbContextModelSnapshot.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md

key-decisions:
  - "The link and the new security stamp of AddLoginAsync are stored in one transaction, because the user manager's add of a login does not renew the stamp"
  - "A DbUpdateException in a change is a beaten try: the tracker is cleared, the account is read again, and the retry answers AlreadyLinked or KeyInUse"
  - "A failed try clears the change tracker and reads the account again; a reload of the entity is not enough, because a failed add leaves the new login row tracked"
  - "A way in is a password or a link of Google: RemovePasswordAsync asks for a link of AccountLoginProviders.Google only, and a link of another provider does not count"
  - "The port checks no rule of a password; a password Identity refuses (an empty one) throws InvalidOperationException with Identity's error codes only"
  - "The display name of Identity's login row is not mapped, so the table has exactly three columns"

patterns-established:
  - "ChangeAsync in AccountLoginStore: at most five tries, each reads, judges and stores on one version of the account row"
  - "WriteSeam with HeldTransactionInterceptor (AccountLoginStoreTests) and StoreSeam with HeldUserValidator (AccountPasswordStoreTests) to force two calls onto one read state"

requirements-completed: [ACCT-06]

coverage:
  - id: D1
    description: "The table account_login exists by the committed migration AccountLogins, with the primary key on provider and subject, the unique index on account and provider, and the delete with the account"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/AccountLoginTableTests.cs (4 tests), MigrationChainTests, DatabaseStartupTests"
        status: pass
  - id: D2
    description: "The port finds an account by provider and subject only, never by an address, and tells the ways into an account"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "AccountLoginStoreTests#FindByLoginAsync_* and #GetSignInMethodsAsync_*"
        status: pass
  - id: D3
    description: "Adding and removing a link renews the security stamp; a second link and a subject in use are outcomes; two links at once store one"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "AccountLoginStoreTests#AddLoginAsync_* and #RemoveLoginAsync_*"
        status: pass
  - id: D4
    description: "Adding and removing a password renews the security stamp, and no removal leaves an account without a way in, also when both removals run at once"
    requirement: ACCT-06
    verification:
      - kind: integration
        ref: "AccountPasswordStoreTests (8 tests); RemoveBoth_AtOnceOnAnAccountWithBothWays_KeepsOne passed ten runs in a row"
        status: pass
  - id: D5
    description: "The documents of DAL and DAL.Abstractions describe the table, the mapping, the store and the port"
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation ResumeConstructor.Core.ArchitectureTests.Projects"
        status: pass

duration: 28min
completed: 2026-12-31
status: complete
---

# Phase 3 Plan 03: The stored link to Google and the ways into an account Summary

**Table `account_login` by a scaffolded migration, and the port `IAccountLoginStore` on Identity's user manager:
an account is found by provider and subject only, every change of a way in renews the security stamp, and no
removal leaves an account without a way in, also under two changes at once.**

## Performance

- **Duration:** 28 min
- **Started:** 2026-12-31T23:12:12Z
- **Completed:** 2026-12-31T23:40:00Z
- **Tasks:** 3 of 3
- **Files changed:** 17 (12 created, 5 modified), 2280 lines added, 22 removed
- **Commits:** 6 task commits (measured from the ledger), plus the commit of this summary

## Accomplishments

- The model has a sixth table, `account_login`: provider name, subject and account id, and nothing else from the
  provider. The key is provider with subject, so a subject belongs to one account; a unique index on account with
  provider gives an account one link of a provider; the rows are deleted with the account.
- `IAccountLoginStore` is the port of the links and of the ways in. No type of Identity and no type of EF Core is
  named in it.
- `AccountLoginStore` implements it. Every change is read, judged and stored on one version of the account row
  and is repeated when another request beat it, at most five times.
- Three test classes, 33 tests, prove the table and the port on the real host.

## Task Commits

| Task | Step | Commit | Subject |
|------|------|--------|---------|
| 1 | RED | `bd9a21c` | test(03-03): add failing tests for the table account_login |
| 1 | GREEN | `a9b76b3` | feat(03-03): add the table account_login by a mapping and a scaffolded migration |
| 2 | RED | `ea5bc90` | test(03-03): add failing tests for the login port, with the port and its types |
| 2 | GREEN | `a3fd513` | feat(03-03): implement the login port: find, read the ways in, add and remove a link |
| 3 | RED | `711a270` | test(03-03): add failing tests for the password as a way into an account |
| 3 | GREEN | `cd20348` | feat(03-03): add and remove the password as a way into an account |

## TDD Gate Compliance

Each task ran RED before GREEN, and each RED run was classified `RED_EVIDENCE_OK` (`target_test_failed`) by the
evidence check before the implementation was written. No refactor commit was needed.

| Task | RED run | What failed | GREEN run |
|------|---------|-------------|-----------|
| 1 | 4 of 4 failed | The model had no entity for the login row (`entity should not be null`) | 17 of 17 passed with `MigrationChainTests` and `DatabaseStartupTests` |
| 2 | 21 of 21 failed | The port had no implementation: the host had no service for `IAccountLoginStore` | 21 of 21 passed |
| 3 | 8 of 8 failed | The two password members answered `Unknown`; the race test timed out at its gate | 29 of 29 passed with `AccountLoginStoreTests` |

The RED run of Task 2 fails on an exception of the service provider and not on an assertion: the test needs the
port interface to compile, so the interface and its types are part of the RED commit and the adapter with its
registration is the GREEN commit.

## What the port answers

| Member | Answer |
|--------|--------|
| `FindByLoginAsync(provider, providerKey)` | `AccountDto`, or nothing. The subject is compared exactly |
| `GetSignInMethodsAsync(accountId, provider)` | `SignInMethodsDto(HasPassword, HasLogin)`, or nothing for an unknown id |
| `AddLoginAsync(accountId, provider, providerKey)` | `Done`, `AlreadyLinked`, `KeyInUse`, `AccountMissing` |
| `RemoveLoginAsync(accountId, provider)` | `Done`, `NotLinked`, `WouldLeaveNoWayIn`, `AccountMissing` |
| `AddPasswordAsync(accountId, password)` | `Done`, `PasswordAlreadySet`, `AccountMissing` |
| `RemovePasswordAsync(accountId)` | `Done`, `PasswordNotSet`, `WouldLeaveNoWayIn`, `AccountMissing` |

`Done` comes with the security stamp the account has after the change. Every other outcome comes with no stamp
and stores nothing.

## Checks and results

| Check | Result |
|-------|--------|
| `dotnet build ResumeConstructor.Core.slnx -c Release` | Passed, 0 warnings, 0 errors |
| Task 1 verify: `AccountLoginTableTests`, `MigrationChainTests`, `DatabaseStartupTests` | Passed, 17 of 17 |
| Task 2 verify: `AccountLoginStoreTests` | Passed, 21 of 21 |
| Task 3 verify: `AccountPasswordStoreTests`, `AccountLoginStoreTests` | Passed, 29 of 29 |
| Task 3 verify: ArchitectureTests, namespaces Documentation and Projects | Passed, 15 of 15 |
| All five test classes of the plan in one run | Passed, 46 of 46 |
| The three race tests, ten runs in a row | Passed, 10 of 10 runs |
| `AccountStoreTests` and `TimeConventionTests` (side-effect check, not named by the plan) | **Failed, 8 of 30**: see "Red check outside the plan's file list" |

The race tests were checked against a changed adapter, which was restored afterwards: with one try instead of
five, `AddLoginAsync_TwoSubjectsAtOnceForOneAccount_StoresOneLink` and
`RemoveBoth_AtOnceOnAnAccountWithBothWays_KeepsOne` fail with `ConcurrencyFailure`; without the handling of the
refused row, `AddLoginAsync_LinkStoredAfterTheAccountWasRead_AnswersAlreadyLinked` fails with the unique index
error. So each gate does force the two calls onto one read state.

The full test suite, `pnpm check` and the end-to-end tests were not run, as the rules of the run state.

## Decisions Made

- **One transaction for a new link.** The user manager's add of a login stores the link without a new security
  stamp. The adapter opens a transaction, adds the link, renews the stamp and commits, so a link is never stored
  without a new stamp.
- **A refused row is a beaten try.** When the primary key or the unique index refuses a link that another request
  stored in between, the adapter clears the tracker and tries again; the next try answers `AlreadyLinked` or
  `KeyInUse`. The exception is passed on only when the fifth try is refused too.
- **Clear and read again.** After a try that did not store, the adapter clears the change tracker and finds the
  account again. A reload of the account entity would leave the refused login row tracked.
- **The order of the reads.** The account row is read before its links, so a change that passes its check is
  stored on a row version that is not newer than the links it judged.
- **Google is the other way in.** `RemovePasswordAsync` asks for a link of `AccountLoginProviders.Google`. A link
  of another provider name does not keep the password removable. This is the safest reading while the product has
  one provider; a second provider changes that one line and its test.
- **No rule of a password in the port.** Identity's password rules are turned off in the product, so the caller
  checks a password before the call. A password Identity still refuses, which is only an empty one, throws
  `InvalidOperationException` with the error codes of Identity and nothing of the account or the password.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The migration was scaffolded with DAL as the start-up project**
- **Found during:** Task 1
- **Issue:** The plan names CompositionRoot as the start-up project of `dotnet ef`. That command fails: the
  project does not reference the design-time package, and it may not.
- **Fix:** The command of the earlier phases was used, which is the one the repository's design-time factory is
  made for: `dotnet ef migrations add AccountLogins --project ResumeConstructor.Core.DAL --startup-project
  ResumeConstructor.Core.DAL --output-dir Migrations --configuration Release`. The files are committed as
  scaffolded.
- **Files modified:** the two migration files and the model snapshot
- **Commit:** `a9b76b3`

**2. [Rule 2 - Missing critical] Tests beyond the behaviour list**
- **Found during:** Tasks 2 and 3
- **Added:** `AddLoginAsync_LinkStoredAfterTheAccountWasRead_AnswersAlreadyLinked` (a row the unique index
  refuses is an outcome, not an exception); a theory on `FindByLoginAsync_UnknownSubject_ReturnsNull` for another
  letter case, a blank after the subject and another provider name; `AddLoginAsync_AccountThatHasALink_…` also
  with the same subject again; `AddPasswordAsync_PasswordIdentityRefuses_ThrowsAndStoresNothing`.
- **Why:** The must-have "answered as outcomes, not as exceptions" and threat T-03-11 have a path through the
  database that the listed tests do not reach.
- **Commits:** `ea5bc90`, `711a270`

**3. [Rule 2 - Missing critical] The comment of `AddDal` names the fourth port**
- **Found during:** Task 2
- **Fix:** The summary comment of `DalRegistration.AddDal` said "the three account ports"; it now names the login
  port, and its lines were wrapped again. The registration itself is the one scoped line the plan asks for.
- **Commit:** `a3fd513`

### Notes on the plan's wording

- The port and its four types were committed with the RED commit of Task 2, because the tests do not compile
  without them. Between the two commits of Task 2 the two password members answered `LoginChangeOutcome.Unknown`;
  Task 3 replaced them.
- The race test of Task 2 holds the calls at the start of the transaction and not at a user validator: a
  validator inside the transaction of the first call would keep the second call out of the database.

## Red check outside the plan's file list

**`AccountStoreTests` fails 8 tests since commit `a9b76b3`, and this plan may not fix it.**

`ResumeConstructor.Core.IntegrationTests/Account/AccountStoreTests.cs` is not in the file list of this plan. Its
helper `CountRowsAsync` guards itself with `private const int CountedTables = 5;` and
`context.Model.GetEntityTypes().Count().ShouldBe(expected: CountedTables)`. The model has six entity types now, so
every test that counts the rows fails with `should be 5 but was 6`:
`CreateAsync_ValuesIdentityRefuses_ThrowsAndWritesNothing` (two cases),
`CreateAsync_KnownAddress_AnswersFalseAndWritesNothing`, `CreateAsync_ConsentRowsCannotBeWritten_LeavesNoAccount`,
`CreateAsync_SameNewAddressTwiceAtOnce_MakesOneAccount`, `CreateTokens_AnyAccount_StoreNoToken`,
`QueueMailAsync_WithinTheInterval_AnswersFalseAndWritesNoRow` and
`QueueMailAsync_UnknownAccount_AnswersFalseAndWritesNoRow`.

The guard works as it was meant to: it asks for the new table to be counted. The fix is two lines in that file,
and it weakens nothing: `CountedTables = 6`, and one more element in the array of `CountRowsAsync`,
`await context.Set<IdentityUserLogin<Guid>>().CountAsync(cancellationToken: Token),` with the `using` of
`Microsoft.AspNetCore.Identity` if the file does not have it. `TimeConventionTests` passes unchanged.

## For the owner

Nothing to do. The table holds the provider name, the subject of the provider and the account id, and nothing
else from Google. Phase 20 has to add the table to the account export and to the deletion; the rows already go
with the account row by the foreign key.

## Notes for later plans

- **Use of the port.** A use case that signs a visitor in with Google calls `FindByLoginAsync(provider:
  AccountLoginProviders.Google, providerKey: <subject>)`. It never looks an account up by the address the provider
  sent. After `Done`, the caller writes the returned `SecurityStamp` into its own session, so that session
  survives and every other one ends.
- **`AddPasswordAsync` checks no rule.** The use case checks the password with the rules of the product before the
  call, as sign-up does.
- **`AccountMissing`** is answered by all four changes, so a use case can treat a deleted account as a signed-out
  one.
- **Record 0005** (`src/backend/docs/decisions/0005-accounts-on-identity-inside-dal.md`, not in this plan's list)
  still says that the user manager's methods for external logins fail because the table is not in the model. The
  same record names Phase 3 as the phase that adds it, so the plan that writes the record of this phase can
  correct that sentence.
- **Test helpers.** `WriteSeam` with `HeldTransactionInterceptor` and `StoreSeam` with `HeldUserValidator` are
  private to their test classes. A later plan that needs the same gate can move them to the test
  infrastructure.
- **Migration timestamp.** The migration id is `20261231231635_AccountLogins`. A later plan of this phase that
  adds a migration in another worktree gets a later id, and the model snapshot is the file where two such plans
  meet when they are merged.

## Known Stubs

None. No placeholder, no empty value that reaches a caller, no skipped test.

## Threat Flags

None beyond the plan's threat model. The plan adds no endpoint and no setting; the one new stored surface is the
table `account_login`, which the threat model covers (T-03-08 to T-03-11).

## Self-Check: PASSED

- The twelve created files exist, and the five modified files are in the commits.
- The six task commits `bd9a21c`, `a9b76b3`, `ea5bc90`, `a3fd513`, `711a270`, `cd20348` are ancestors of HEAD.
- `git diff --name-only ad21086..HEAD` lists only files of the plan's file list.
- The working tree was clean before this file was written.
