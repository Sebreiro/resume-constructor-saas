---
phase: 02-accounts
plan: 17
subsystem: database
tags: [efcore, sqlite, aspnet-identity, lockout, password-hash, tokens, concurrency, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 11: IAccountStore with the two token members, LinkToken with Encode and TryDecode, and the test helper TestAccounts"
  - phase: 02-accounts
    provides: "Plan 07: Identity's default token providers, the provider PasswordReset and the numbers of the section Account (lockout, link lifetimes, hash iterations)"
provides:
  - "IAccountSignInStore: CheckPasswordAsync(email, password, cancellationToken) and GetSecurityStampAsync(accountId, cancellationToken)"
  - "PasswordCheckResultDto (Outcome, AccountId, SecurityStamp, LockedFor) and the enum PasswordCheckOutcome (Unknown, Accepted, Rejected, NotVerified, LockedOut)"
  - "IAccountLinkStore: ConfirmEmailAsync(accountId, token, cancellationToken) and ResetPasswordAsync(accountId, token, newPassword, cancellationToken)"
  - "The enum LinkOutcome (Unknown, Done, LinkInvalid)"
  - "The adapters AccountSignInStore and AccountLinkStore, registered as scoped in AddDal"
  - "The time rule's one exception, written in the section Time of the code architecture, with record 0005 and the two test classes"
affects: [02-20, 02-23, 02-25, phase-33]

actuals:
  tokens: 25039
  tasks: 2
  commits: 4
plan_head_before: 0284f0829208b4caf84d06a70b8012326017f86c
plan_head_after: cec197fe8b8613938ba3904c59d80bc610bac54d

tech-stack:
  added: []
  patterns:
    - "A password is verified with the password hasher, not with the user manager's check, so that storing a stronger hash does not renew the security stamp"
    - "A change of an account that another request beat (Identity's ConcurrencyFailure) is read again and made again, a fixed number of times"
    - "A check that must cost the same for a known and an unknown address verifies against a fixed hash made once per process"
    - "Slow work (the password hash) is done before the write; one write of the user manager stores everything a reset changes"
    - "A condition that guards a write is judged again after a reload, so of two uses of one token only one wins"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/IAccountSignInStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/PasswordCheckResultDto.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/PasswordCheckOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/IAccountLinkStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/LinkOutcome.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountSignInStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountLinkStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md
    - src/backend/docs/code-architecture.md

key-decisions:
  - "Every member of the two ports takes a CancellationToken, like IAccountStore; the plan's tables show none"
  - "The password is verified with the password hasher and a stronger hash is stored by the adapter, because the user manager's own check renews the security stamp on a rehash and would end every session of the account"
  - "A wrong-password count or a reset of the count that another request beat is read again and tried again, five times at most, and then given up without an error, so a busy account never answers differently from an unknown address"
  - "The id, the verified flag and the security stamp of an accepted check are read before any write of the check"
  - "An account without a stored password is checked against the fixed hash and counts as a wrong password"
  - "LockedFor is the stored end of the lock minus the injected clock, never below zero; the end itself is written by Identity on the system clock"
  - "A reset does not call the user manager's ResetPasswordAsync: it judges the token with the provider PasswordReset, hashes the new password before any write, and stores the hash, a new security stamp, the verified flag and the cleared lock in one write of the user manager"
  - "Two uses of one reset token at the same moment set one password: the loser reads the account again, finds the stamp changed and answers LinkInvalid"
  - "A new password that Identity's validators refuse makes ResetPasswordAsync throw InvalidOperationException with Identity's codes and does not spend the token; the rules of a password stay with the caller"
  - "A verification token of an address that is already verified is still judged: within its lifetime it answers Done, older than its lifetime LinkInvalid"

patterns-established:
  - "A test of a lifetime makes and uses the token on a host with a one-second setting, waits 1.5 seconds in real time, and then uses the same token on a host on the same database with the usual setting, which shows that the age was the only thing wrong"
  - "A test of two calls at the same moment holds both at a gate just before the write (a hasher or a user validator added beside the product's) and opens the gate when both arrived"
  - "A concurrency test is checked once by a mutation: with the retry or the second judgement taken out it must fail"

requirements-completed: [ACCT-02, ACCT-03, ACCT-05]

coverage:
  - id: D1
    description: "A password check answers accepted only for a known, verified account with the right password, and then gives the account id and the security stamp; the address is found in any letter case"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_VerifiedAccountRightPassword_IsAcceptedWithIdAndStamp"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_AddressInAnotherLetterCase_IsAccepted"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#GetSecurityStampAsync_KnownAndUnknownAccount_ReturnsTheStampOrNull"
        status: pass
    human_judgment: false
  - id: D2
    description: "A wrong password and an unknown address give the same outcome with no id and no stamp, and an unknown address still costs one password check against a fixed hash (T-02-45)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_WrongPassword_IsRejectedWithoutIdOrStamp"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_UnknownAddress_IsRejectedLikeAWrongPassword"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_AccountWithoutAPassword_IsRejected"
        status: pass
    human_judgment: true
  - id: D3
    description: "The outcome 'not verified' is given only after the right password; a wrong password of an unverified account is rejected"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_UnverifiedAccountRightPassword_IsNotVerified"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_UnverifiedAccountWrongPassword_IsRejected"
        status: pass
    human_judgment: false
  - id: D4
    description: "Five wrong passwords lock the account for the lockout time, also when they come at the same moment; a locked account answers 'locked' with the time left, also for the right password; after the time it accepts the right password again; a right password clears the count (T-02-46)"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_FiveWrongPasswords_LockTheAccount"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_FiveWrongPasswordsAtOnce_LockTheAccount"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_AfterTheLockoutTime_AcceptsTheRightPasswordAgain"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_RightPasswordAfterFourWrong_ClearsTheCount"
        status: pass
    human_judgment: false
  - id: D5
    description: "A hash made with fewer iterations is replaced after a right password, and the security stamp stays"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs#CheckPasswordAsync_HashWithFewerIterations_IsReplaced"
        status: pass
    human_judgment: false
  - id: D6
    description: "A verification token verifies the address of its account within its lifetime, works again within that lifetime, also twice at the same moment, and changes no security stamp"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ConfirmEmailAsync_FreshToken_VerifiesTheAddress"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ConfirmEmailAsync_SameTokenAgain_IsDoneAgain"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ConfirmEmailAsync_SameTokenTwiceAtOnce_IsDoneForBoth"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ConfirmEmailAsync_AnyOutcome_DoesNotChangeTheSecurityStamp"
        status: pass
    human_judgment: false
  - id: D7
    description: "Every link that cannot be used gives the one outcome 'link invalid' and changes nothing: a text that is no token, a changed token, the token of another account, an unknown account, a token of the other kind of link, and a token older than its lifetime (T-02-48, T-02-49)"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ConfirmEmailAsync_BadInput_IsLinkInvalid"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ConfirmEmailAsync_TokenOlderThanItsLifetime_IsLinkInvalid"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_BadInput_IsLinkInvalidAndKeepsThePassword"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_TokenOlderThanItsLifetime_IsLinkInvalid"
        status: pass
    human_judgment: false
  - id: D8
    description: "A reset token sets a new password once: the security stamp changes, the address is marked verified, a lock and the count of wrong passwords are cleared, and a second use of the same token, one after the other or at the same moment, is 'link invalid' (T-02-47)"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_FreshToken_SetsThePasswordAndChangesTheStamp"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_SameTokenAgain_IsLinkInvalid"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_SameTokenTwiceAtOnce_SetsOnePassword"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_UnverifiedAccount_MarksTheAddressVerified"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_LockedAccount_ClearsTheLockout"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_AccountWithWrongPasswords_ClearsTheCount"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs#ResetPasswordAsync_PasswordIdentityRefuses_ThrowsAndKeepsThePassword"
        status: pass
    human_judgment: false
  - id: D9
    description: "The lifetimes of the two links and the lockout time are counted by Identity on the system clock; the time rule names this exception with record 0005, and its tests wait in real time"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.ArchitectureTests, namespace Documentation (links and reachability of the changed docs)"
        status: pass
      - kind: other
        ref: "src/backend/docs/code-architecture.md, section Time"
        status: pass
    human_judgment: true
  - id: D10
    description: "The two ports are scoped and name no Identity type and no EF Core type; the two adapters write no log entry"
    verification:
      - kind: other
        ref: "grep of the five port files for a using of Microsoft.AspNetCore.Identity or Microsoft.EntityFrameworkCore: none; grep of the two adapters for a logger: none"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.ArchitectureTests, namespaces Projects, Sources and Types"
        status: pass
    human_judgment: true

duration: 24min
completed: 2026-12-31
status: complete
---

# Phase 02 Plan 17: The password check with lockout and the two link uses Summary

**Two more account ports of DAL on Identity's user manager: a password check with lockout that answers an unknown
address like a wrong password and never renews the security stamp, and the use of a verification link and of a
single-use reset link, with the time rule's exception for Identity's clock written down.**

## Performance

- **Duration:** 24 min
- **Started:** 2026-12-31T03:12:24Z
- **Completed:** 2026-12-31T03:36:32Z
- **Tasks:** 2 of 2
- **Files changed:** 13 (9 created, 4 modified), all in the plan's list
- **Size:** 1986 lines added, 13 removed. `actuals.tokens` is the added text of the diff, in characters, divided
  by four.

## Accomplishments

- `IAccountSignInStore.CheckPasswordAsync` gives one of four answers. Accepted comes with the account id and the
  security stamp. Rejected is the answer for a wrong password, for an address that has no account and for an
  account without a stored password, and each of them costs one verification of a hash. Not verified is given only
  after the right password. Locked out is given before the password is looked at, with the time the lock still
  lasts.
- Five wrong passwords lock an account, also when they arrive at the same moment. Before the retry was added,
  wrong passwords at the same moment lost counts to each other.
- A right password that was stored with fewer iterations is stored again with the current number, and the
  security stamp stays, so signing in never ends another session.
- `IAccountLinkStore.ConfirmEmailAsync` verifies an address by its token, again and again within the lifetime of
  the token, and changes nothing else of the account.
- `IAccountLinkStore.ResetPasswordAsync` sets a new password once. One write stores the new hash, a new security
  stamp, the verified flag and the cleared lock. Of two uses of one token at the same moment, one sets its
  password and the other is answered "link invalid".
- Every link that cannot be used has the one answer `LinkInvalid`.
- The section "Time" of the code architecture states the exception: Identity counts the two link lifetimes and
  the lockout time on the system clock. The docs of the two DAL projects name the three account ports and what
  each promises.

The three requirements of this plan (ACCT-02, ACCT-03, ACCT-05) are finished for a user only by the plans that
add the use cases and the routes on these ports (20, 23, 25). This plan gives the port level.

## Task Commits

1. **Task 1: The password check with lockout**
   - `655e0b7` test: failing tests, with the port, the DTO, the enum and the adapter as signatures that answer
     nothing, and the scoped registration
   - `a1a6726` feat: the check in `AccountSignInStore`
2. **Task 2: Using a verification link and a reset link, and the time exception written down**
   - `95f9011` test: failing tests, with the port, the enum and the adapter as signatures that answer nothing,
     and the scoped registration
   - `cec197f` feat: `AccountLinkStore`, the documentation of `AddDal`, the section "Time" and the two DAL docs

The commit of this summary follows them.

## TDD record

Both tasks ran test first. Each test commit compiles, so every failure is a failed assertion, not a build fault.
The evidence records are in the ignored folder `.gsd/tdd-evidence/02-17/` of the worktree.

| Task | RED run | Evidence check | GREEN run |
|------|---------|----------------|-----------|
| 1 | 13 cases, 13 failed, exit 2 | `RED_EVIDENCE_OK`, target `CheckPasswordAsync_VerifiedAccountRightPassword_IsAcceptedWithIdAndStamp` | 13 cases, 13 passed, exit 0 |
| 2 | 23 cases, 23 failed, exit 2 | `RED_EVIDENCE_OK`, target `ResetPasswordAsync_SameTokenAgain_IsLinkInvalid` | 23 cases, 23 passed, exit 0 |

What the RED runs do and do not prove, said plainly:

- Every test of both classes was written before the code it covers and was seen to fail. No test was added in a
  feat commit.
- **Task 2, first RED run.** One of the 23 failures was a time-out of the test's own gate and not a failed
  assertion: against the empty adapter no call reached the gate, and the test waited ten seconds. The gate got a
  member that opens it after the two calls, the run was made again, and the recorded run has 23 failed
  assertions.
- **The "bad input" theories** failed at RED because the empty adapter answered `Unknown` and not `LinkInvalid`.
  Their second half, that nothing of the account changed, would pass against an adapter that does nothing; it is
  a guard from here on.
- **The three tests of calls at the same moment** were also checked by a mutation, once each, and the code was
  restored and tested again afterwards:
  - one try instead of five in `AccountSignInStore`: `CheckPasswordAsync_FiveWrongPasswordsAtOnce_LockTheAccount`
    fails;
  - one try instead of five in `AccountLinkStore`: both `SameTokenTwiceAtOnce` tests fail;
  - the reset token not judged again before the write: `ResetPasswordAsync_SameTokenTwiceAtOnce_SetsOnePassword`
    fails.
- The at-once tests passed in every repeated run: the sign-in one five times in a row, the two link ones three
  times in a row.

`AccountSignInStoreTests` holds 13 tests; the plan named 11. `AccountLinkStoreTests` holds 15 tests, 23 cases
with the two theories of five cases each; the plan named 11 tests. The additions are listed under the deviations.

## Files

Created:

- `ResumeConstructor.Core.DAL.Abstractions/Account/IAccountSignInStore.cs`: the sign-in port.
- `ResumeConstructor.Core.DAL.Abstractions/Account/PasswordCheckResultDto.cs`: `Outcome`, `AccountId`,
  `SecurityStamp`, `LockedFor`.
- `ResumeConstructor.Core.DAL.Abstractions/Account/PasswordCheckOutcome.cs`: `Unknown = 0`, `Accepted = 1`,
  `Rejected = 2`, `NotVerified = 3`, `LockedOut = 4`.
- `ResumeConstructor.Core.DAL.Abstractions/Account/IAccountLinkStore.cs`: the link port.
- `ResumeConstructor.Core.DAL.Abstractions/Account/LinkOutcome.cs`: `Unknown = 0`, `Done = 1`, `LinkInvalid = 2`.
- `ResumeConstructor.Core.DAL/Accounts/AccountSignInStore.cs`: the check, the lockout, the stored stronger hash.
- `ResumeConstructor.Core.DAL/Accounts/AccountLinkStore.cs`: the two link uses.
- `ResumeConstructor.Core.IntegrationTests/Account/AccountSignInStoreTests.cs`: 13 tests.
- `ResumeConstructor.Core.IntegrationTests/Account/AccountLinkStoreTests.cs`: 15 tests, 23 cases.

Modified:

- `ResumeConstructor.Core.DAL/DalRegistration.cs`: two scoped registrations in `AddAccounts`, and the
  documentation of `AddDal` names the three account ports.
- `ResumeConstructor.Core.DAL/docs/README.md`: the three adapters and `LinkToken` in the responsibility and the
  folder table; one rule about the adapters and one about Identity's clock.
- `ResumeConstructor.Core.DAL.Abstractions/docs/README.md`: the three account ports in the folder table and what
  each promises.
- `src/backend/docs/code-architecture.md`: the second item of the section "Time".

## Decisions Made

- **A cancellation token on every member.** The plan's tables show the members without one. `IAccountStore` has
  one on every member, and a port without it would be the odd one.
- **Verification with the hasher.** `UserManager.CheckPasswordAsync` stores a stronger hash through a path that
  renews the security stamp. A session is checked against that stamp, so a sign-in after a change of the
  iteration count would end every other session of the account. The adapter verifies with the user manager's
  password hasher and stores the stronger hash itself. The test of the replaced hash asserts that the stamp
  stays.
- **What an accepted check answers** is read before the check writes anything: the id, the verified flag and the
  stamp belong to the state the password was checked against.
- **A count that cannot be stored is given up without an error.** After five tries against other requests the
  adapter answers as if the count had been stored. An error there would answer a busy known address differently
  from an unknown one. Any other refusal of Identity throws `InvalidOperationException` with Identity's codes.
- **`LockedFor`** is the stored end of the lock minus the injected clock, never below zero. Identity writes that
  end on the system clock. Both clocks are the same in the product; a test with a moved test clock would see a
  wrong `LockedFor`, so the tests of this class keep the system clock.
- **A new password that Identity refuses** throws and does not spend the token. With the settings of the product
  Identity checks no rule of a password, so only an empty text is refused. The rules stay with the use case.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Race] Wrong passwords at the same moment lost counts**
- **Found during:** Task 1
- **Issue:** Identity's update fails with `ConcurrencyFailure` when another request changed the account in
  between. Five wrong passwords at the same moment then stored fewer than five counts, and the account was not
  locked.
- **Fix:** A failed count or reset of the count reads the account again and tries again, five times at most.
- **Files modified:** `AccountSignInStore.cs`, `AccountSignInStoreTests.cs`
- **Commits:** `655e0b7` (test), `a1a6726` (fix)

**2. [Rule 1 - Bug] The user manager's password check would end sessions**
- **Found during:** Task 1
- **Issue:** The plan's text says the adapter uses the user manager's "password check" and stores the new hash
  when a rehash is needed. That check does the rehash itself and renews the security stamp with it.
- **Fix:** Verification with the password hasher; the stronger hash is stored by one update that keeps the stamp.
- **Files modified:** `AccountSignInStore.cs`
- **Commit:** `a1a6726`

**3. [Rule 1 - Race, and the rule of CONTEXT.md on hashing] The reset is one write, not a transaction around the user manager's reset**
- **Found during:** Task 2
- **Issue:** The plan's text says: open a transaction, call the user manager's reset, mark the address verified,
  clear the lock, commit. The user manager's reset hashes the new password inside that transaction, and
  CONTEXT.md says a hash is computed before a transaction opens, because the database has one writer. The
  sequence is also several writes of the user manager, each of which can lose against another request.
- **Fix:** The adapter judges the token with the same provider (`PasswordReset`) and the same purpose, hashes the
  new password with no write open, and stores the hash, a new security stamp, the verified flag, no end of a lock
  and a count of zero in one write of the user manager. One write is stored whole or not at all, so no explicit
  transaction is opened. What the port promises is what the plan asked for, and every promise has a test.
- **Files modified:** `AccountLinkStore.cs`
- **Commit:** `cec197f`
- **For a reviewer:** this is the one place where the code does not follow the plan's wording. If the wording is
  wanted literally, the change is inside `AccountLinkStore.ResetPasswordAsync` only; the tests stay as they are.

**4. [Rule 1 - Race] Two uses of one link at the same moment**
- **Found during:** Task 2
- **Issue:** Two posts of one verification link at the same moment gave one success and one error. Two uses of
  one reset token at the same moment must not set two passwords.
- **Fix:** A change that another request beat is read again and made again. Before the write of a reset the token
  is judged again against the account as it is now, so the loser is answered `LinkInvalid`.
- **Files modified:** `AccountLinkStore.cs`, `AccountLinkStoreTests.cs`
- **Commits:** `95f9011` (test), `cec197f` (fix)

### Additions inside the plan's files

Six tests beside the ones the plan named, all in the two test classes of the plan:

- `CheckPasswordAsync_AccountWithoutAPassword_IsRejected`
- `CheckPasswordAsync_FiveWrongPasswordsAtOnce_LockTheAccount`
- `ConfirmEmailAsync_SameTokenTwiceAtOnce_IsDoneForBoth`
- `ResetPasswordAsync_SameTokenTwiceAtOnce_SetsOnePassword`
- `ResetPasswordAsync_AccountWithWrongPasswords_ClearsTheCount`
- `ResetPasswordAsync_PasswordIdentityRefuses_ThrowsAndKeepsThePassword`

Two tests prove more than their name says, on purpose: each lifetime test also uses the too-old token on a host
with the usual lifetime and expects `Done`, and the lockout test proves the lock from the stored end of the lock
before it waits.

The helpers of `AccountSignInStoreTests` (a host on the same database, adding an account, reading an account) are
private to that class, and `AccountLinkStoreTests` has copies of its own. A shared helper file would be a file
outside the plan's list, so none was added.

No file outside the plan's list was changed. No package was installed.

## Issues Encountered

- An analyzer rule (`MA0002`) refused `ShouldNotBe` on two strings without a comparer in the new link tests; the
  two assertions name `StringComparer.Ordinal`.
- A filter with a wildcard in the middle of a method name matches no test (the run ends with exit code 5 and zero
  tests). The mutation checks were made again with filters that end in the full method name.

## Known and bounded

- **Giving up after five tries.** A sign-in that loses five times in a row against other requests on the same
  account stores no count for that one wrong password, and a right password leaves an old count in place. It
  needs more than five requests on one account inside a few milliseconds; the limit per client address of plan 20
  stands in front of it.
- **A reset that loses five times in a row** against other requests on the same account throws
  `InvalidOperationException` with the code `ConcurrencyFailure`. Nothing is stored and the token is not spent.
- **The time of a right link and of a wrong link differs:** a reset with a right token costs one hash, a wrong
  one costs none. The token is the secret here, so the difference tells nothing about an address.
- **The fixed hash of an unknown address** is made once per process with the hasher of the host. Its check costs
  the same as the check of a real hash with the current number of iterations. An account whose hash still has
  the old number of iterations is checked faster until its next right password.
- **Real time in tests.** Three tests wait 1.5 seconds each for a one-second setting. On a very slow machine a
  one-second lockout can end before the test reads it; the lockout test therefore proves the lock from the stored
  end of the lock and not from an answer inside the second.

## Checks run

| Check | Result |
|-------|--------|
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*AccountSignInStoreTests"` (task 1 verify) | exit 0, 13 of 13 passed |
| `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*AccountLinkStoreTests" "*AccountSignInStoreTests" "*AccountStoreTests"` (task 2 verify, on the final code) | exit 0, 62 of 62 passed |
| `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace` Documentation and Projects (task 2 verify) | exit 0, 15 of 15 passed |
| The same project, namespaces Sources and Types (not asked by the plan) | exit 0, 11 of 11 passed |
| The build of the test project in Release, with every code rule as an error | 0 warnings, 0 errors |
| Both RED evidence records | `RED_EVIDENCE_OK` |
| Three mutation checks of the at-once tests | each mutation made its test fail; the code was restored and tested again |
| No `using` of `Microsoft.AspNetCore.Identity` or `Microsoft.EntityFrameworkCore` in the five port files | none found |
| No logger in the two adapters | none found |
| `LinkToken.TryDecode` in `AccountLinkStore.cs`, `IAccountSignInStore` in `DalRegistration.cs`, `0005` in the section "Time" | all found |
| Stub scan of the new product files | nothing found |

Not run, by the rules of this run: the whole solution's tests, the other integration test classes, the frontend
checks. The phase end runs them.

## For the owner

`.planning/QUESTIONS.md` holds three rows this plan builds on. The build assumes "keep" for all three:

- **Row 38:** a verification link works again within its lifetime, and the second use answers success. Built and
  tested so.
- **Row 39:** a locked account is answered like the rate limit. The port gives `LockedOut` with the time left;
  how the route answers it is plan 20.
- **Row 40:** Identity counts the link lifetimes and the lockout time on the system clock. Written as the
  exception of the time rule.

One thing to look at when reviewing: deviation 3 above, the reset as one write.

## User Setup Required

None.

## Next Phase Readiness

For plan 20 (sign-in), plan 23 (e-mail verification) and plan 25 (password reset):

- Both ports are registered as scoped. Every member takes a `CancellationToken` as its last parameter.
- `CheckPasswordAsync` trims the address. `AccountId` and `SecurityStamp` are set only for `Accepted`;
  `LockedFor` is set only for `LockedOut`. `NotVerified` carries no id: a use case that sends the verification
  e-mail again finds the account through `IAccountStore.FindByEmailAsync`.
- `GetSecurityStampAsync` answers `null` for an id that has no account. A session is valid while its stamp equals
  this answer. A sign-in never changes the stamp; a reset always does.
- `ConfirmEmailAsync` and `ResetPasswordAsync` take the token as it came in the link, in the form
  `IAccountStore` gives it. They answer `Done` or `LinkInvalid` and never `Unknown`. Neither signs anybody in.
- `ResetPasswordAsync` checks no rule of a password. The use case checks the rules first; a password Identity
  itself refuses (an empty text) makes the port throw.
- A test of these ports that needs a lifetime or a lockout to pass sets a short time by a setting of the section
  `Account` on a derived host, gives that host the `Database:Path` of the first host, and waits in real time. A
  test clock does not move these times.

## Self-Check: PASSED

- The nine created files and the four modified files exist in the worktree.
- The four commits `655e0b7`, `a1a6726`, `95f9011` and `cec197f` are ancestors of the branch head.
- `commits: 4` is measured from the recorded head before the plan, `0284f08`, to `cec197f`.
