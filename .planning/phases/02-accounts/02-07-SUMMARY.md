---
phase: 02-accounts
plan: 07
subsystem: database
tags: [efcore, sqlite, migrations, aspnet-identity, data-protection, options, integration-tests]

requires:
  - phase: 02-accounts
    provides: "Plan 01: the table account, the time convention UtcTicksConverter, the context that applies every mapping class of the assembly, the two pinned packages"
  - phase: 02-accounts
    provides: "Plan 05: the account store registered in AddDal, the sign-up route and the test helper TestAccounts"
provides:
  - "The tables account_consent, account_mail_stamp, outbox_message and data_protection_key in the committed migration AccountMailAndKeys (20261231021300)"
  - "The entities AccountConsent, AccountMailStamp and OutboxMessage with their mapping classes, the state enum OutboxState, and DataProtectionKeyMapping"
  - "The port enums MailKind and DocumentKind in DAL.Abstractions, stored as integers"
  - "ResumeDbContext implements IDataProtectionKeyContext and names the one entity set DataProtectionKeys"
  - "Data Protection with the application name resume-constructor and its keys in the database, registered after the database migrator"
  - "AccountStoreOptions bound from the section Account with private setters, checked at the start by AccountStoreOptionsValidator"
  - "AccountIdentitySetup: Identity's options, the hasher's options and the options of the two token providers, set in one place from the settings"
  - "The token provider PasswordResetTokenProvider, registered under the name PasswordReset, with its own options type"
  - "Identity's default token providers on the Identity builder"
affects: [02-11, 02-12, 02-15, 02-16, 02-17, 02-18, phase-03-google-sign-in, phase-20, phase-33]

actuals:
  tokens: 21634
  tasks: 2
  commits: 4
plan_head_before: fd5420ac30a1c9b473598e851106c3d6585f409d
plan_head_after: 6406c9871dafd2fda27d3dbda797d18f12a22aaf

tech-stack:
  added: []
  patterns:
    - "A stored enum has explicit numbers; a port enum starts with Unknown = 0, and the internal state enum has no zero value"
    - "A foreign key to account has no navigation property: HasOne<Account>().WithMany() with a named constraint and cascade delete"
    - "An options class has private setters, is bound with BindConfiguration and BindNonPublicProperties, has a validator registered by type, and is checked with ValidateOnStart"
    - "Options of a library are set by one IConfigureOptions class registered once per options type, with no factory delegate"
    - "A test host with settings of its own is the factory's WithWebHostBuilder with UseSetting"

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Account/DocumentKind.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Outbox/MailKind.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountConsent.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountConsentMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountMailStamp.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountMailStampMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountStoreOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountStoreOptionsValidator.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/AccountIdentitySetup.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/PasswordResetTokenProvider.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Accounts/PasswordResetTokenProviderOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Outbox/OutboxMessage.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Outbox/OutboxMessageMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Outbox/OutboxState.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/DataProtectionKeyMapping.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261231021300_AccountMailAndKeys.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/20261231021300_AccountMailAndKeys.Designer.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/TimeConventionTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Persistence/KeyRingTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Account/IdentitySettingsTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/Migrations/ResumeDbContextModelSnapshot.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/DalRegistration.cs

key-decisions:
  - "The constructor of OutboxMessage takes the id, the account, the kind, the language, the creation time and the due time; a new row is pending, was never taken and has no attempt"
  - "OutboxState is Pending = 1, Taken = 2, Parked = 3, with no zero value, so a row whose state was never set is in no state"
  - "account_mail_stamp has a foreign key to account that deletes with it, like the two other account tables; the plan named a key only"
  - "The version column of account_consent has a length of 64 and the language column of outbox_message a length of 16; SQLite ignores both, PostgreSQL will use them"
  - "The options of the reset provider also get the protector name PasswordReset, so a reset token is sealed for another purpose than a verification token"
  - "The validator checks all five values of AccountStoreOptions, so a missing setting stops the start too"

patterns-established:
  - "Queue rows change through conditional updates in the database; the entity has private setters and no method that changes it"
  - "A test that asserts on stored queue rows makes its account with TestAccounts.AddStoredAsync and its rows through a context, and calls no route"

requirements-completed: [ACCT-01, ACCT-02, ACCT-03, ACCT-05, ACCT-08]

coverage:
  - id: D1
    description: "One committed migration, AccountMailAndKeys, makes the four tables account_consent, account_mail_stamp, outbox_message and data_protection_key and changes no column of account; the chain goes down and up again with no pending model change"
    requirement: ACCT-08
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs#Migrate_DownAndUpAgain_RoundTrips"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs#CreateDbContext_AtDesignTime_HasNoPendingModelChanges"
        status: pass
      - kind: other
        ref: "grep of 20261231021300_AccountMailAndKeys.cs: four CreateTable calls, no AlterColumn, AddColumn, DropColumn or RenameColumn"
        status: pass
    human_judgment: false
  - id: D2
    description: "Every DateTimeOffset property of the model has the UTC ticks conversion and an INTEGER column, the seven time columns of the account tables among them; a time written with the offset +03:00 is read back as the same instant with the offset zero"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/TimeConventionTests.cs#Model_EveryDateTimeOffsetProperty_UsesTheUtcTicksConverter"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/TimeConventionTests.cs#SaveChanges_TimeWithAnotherOffset_IsReadBackAsTheSameInstantInUtc"
        status: pass
    human_judgment: false
  - id: D3
    description: "A comparison and an ordering by a time column run in the database on SQLite: the SQL text holds both, and the due rows come back in the order of their instants although their local times are in the reverse order"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/TimeConventionTests.cs#Query_ComparisonAndOrderByTime_RunInTheDatabase"
        status: pass
    human_judgment: false
  - id: D4
    description: "A queue row holds a kind, an account and a language, and has exactly nine columns, none for a token, a link or an address"
    requirement: ACCT-02
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/TimeConventionTests.cs#OutboxMessage_Columns_HoldNoTokenLinkOrAddress"
        status: pass
    human_judgment: false
  - id: D5
    description: "The Data Protection keys are stored in the database under the application name resume-constructor: one key after the first use, a second host on the same database reads what the first protected and makes no second key, and a host on another database cannot read it"
    requirement: ACCT-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/KeyRingTests.cs#Protect_FirstUse_StoresOneKeyInTheDatabase"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/KeyRingTests.cs#Unprotect_SecondHostOnTheSameDatabase_ReadsWhatTheFirstProtected"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Persistence/KeyRingTests.cs#Unprotect_HostOnAnotherDatabase_Fails"
        status: pass
    human_judgment: false
  - id: D6
    description: "A password is hashed with PBKDF2-HMAC-SHA512 in Identity's version 3 format with the iteration count of the setting, and a host whose count is zero does not start and names the setting"
    requirement: ACCT-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/IdentitySettingsTests.cs#PostSignUp_ConfiguredIterations_AreInTheStoredHash"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/IdentitySettingsTests.cs#CreateClient_IterationCountZero_FailsAndNamesTheSetting"
        status: pass
    human_judgment: false
  - id: D7
    description: "The lockout numbers and the lifetimes of the verification link and the reset link come from the section Account, and Identity uses the provider named PasswordReset for the reset link"
    requirement: ACCT-05
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Account/IdentitySettingsTests.cs#Options_AnyHost_TakeLockoutAndLifetimesFromTheSettings"
        status: pass
    human_judgment: false
  - id: D8
    description: "The hosts that start in Production and the real host process still start and stop as before with the key ring and the checked options"
    verification:
      - kind: integration
        ref: "dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class \"*DatabaseStartupTests\" \"*HostProcessTests\" (11 + 2 tests)"
        status: pass
    human_judgment: false
  - id: D9
    description: "No raw SQL, no EnsureCreated and no SQLite-only function is in the model or the migration; there is one context and one migration chain"
    verification:
      - kind: other
        ref: "The build of DAL with the banned-API list passes; the migration file holds only CreateTable, CreateIndex and DropTable calls"
        status: pass
    human_judgment: true
    rationale: "The plan marks the first prohibition as verified by judgment: the banned-API list covers raw SQL through EF Core and EnsureCreated, and a reader of the mapping classes and the migration confirms that no SQL text and no provider function is named"

duration: 21min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 07: Consent, mail stamps, the queue table and the key ring Summary

**The model of the phase is complete in one migration, `AccountMailAndKeys`: the tables `account_consent`, `account_mail_stamp`, `outbox_message` and `data_protection_key`. The time convention is proved over the whole model, the Data Protection keys live in the database under the application name `resume-constructor`, and Identity takes its hash iterations, its lockout and the two link lifetimes from the section `Account` through an options class that is checked when the host starts.**

## Performance

- **Duration:** 21 min
- **Started:** 2026-12-31T02:04:15Z
- **Completed:** 2026-12-31T02:25:25Z
- **Tasks:** 2
- **Files modified:** 23 (20 created, 3 changed)

## Accomplishments

- Three entities follow the entity rule (private setters, one constructor with every required value, a private parameterless constructor marked `[Obsolete]`), each with a mapping class that names the table, every column, the key, the indexes and the foreign key in snake_case.
- The migration `20261231021300_AccountMailAndKeys` is committed as scaffolded. It creates the four tables and two indexes and changes nothing of `account`. Every time column is `INTEGER`.
- `TimeConventionTests` holds the convention for every `DateTimeOffset` of the model, for a time with another offset, and for a comparison and an order that the database itself runs.
- `ResumeDbContext` implements `IDataProtectionKeyContext`. `AddDal` adds Data Protection with `SetApplicationName` and `PersistKeysToDbContext<ResumeDbContext>()` after the migrator. A start of the built host on a new database file showed the order: the three migrations, then the first key; one warning (no key encryption), no error.
- `AccountStoreOptions` binds the section `Account` with private setters. `AccountStoreOptionsValidator` stops a start whose counts or time spans are not positive and names the full setting, never a value.
- `AccountIdentitySetup` sets Identity's options in one place. The inline unique-address setting of plan 01 is gone. Identity hashes with PBKDF2-HMAC-SHA512 and the configured count (1000 on a test host, 220,000 by default).
- `PasswordResetTokenProvider` is registered under the name `PasswordReset` with its own options type, so the reset link has its own lifetime.

## The four tables

Plan 15 writes these into the DAL document.

| Table | What it stores |
|-------|----------------|
| `account_consent` | The proof that an account accepted one version of the terms of service or of the privacy policy: one row per account, document kind and version, with the time of the acceptance. |
| `account_mail_stamp` | When an e-mail of one kind was last queued for an account: one row per account and e-mail kind. It is what holds "the same e-mail not more than once a minute". |
| `outbox_message` | The e-mail queue: one row per e-mail that waits to be sent, with its kind, account, language, state, the times it was queued, is due and was taken, and the number of attempts. No token, no link, no address. |
| `data_protection_key` | The key ring of ASP.NET Core Data Protection: one row per key, as the XML text Data Protection writes. The keys protect the session cookie and the link tokens. |

Names as built:

| Table | Columns | Key, indexes, foreign key |
|-------|---------|---------------------------|
| `account_consent` | `account_id`, `kind`, `version` (64), `accepted_at` | `pk_account_consent` on (`account_id`, `kind`, `version`); `fk_account_consent_account_account_id`, cascade |
| `account_mail_stamp` | `account_id`, `kind`, `last_queued_at` | `pk_account_mail_stamp` on (`account_id`, `kind`); `fk_account_mail_stamp_account_account_id`, cascade |
| `outbox_message` | `id`, `account_id`, `kind`, `language` (16), `state`, `created_at`, `due_at`, `taken_at` (nullable), `attempts` | `pk_outbox_message`; `ix_outbox_message_state_due_at`; `ix_outbox_message_account_id`; `fk_outbox_message_account_account_id`, cascade |
| `data_protection_key` | `id` (autoincrement), `friendly_name`, `xml` | `pk_data_protection_key` |

## Task Commits

Each task was committed atomically, the failing tests first:

1. **Task 1: The rest of the model in one migration, and the time convention proved over all of it** - `575647b` (test, the failing tests) and `f4311b4` (feat, the model and the migration)
2. **Task 2: The key ring in the database and Identity's numbers from the settings** - `40b37df` (test, the failing tests) and `6406c98` (feat, the key ring and the setup)

## TDD record

**Task 1 (RED, GREEN).**

- RED: `TimeConventionTests` (four tests) with the three types the tests compile against: `OutboxMessage`, `OutboxState` and `MailKind`. No mapping and no table existed. Command: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*TimeConventionTests"` with the JUnit report of the test runner written to the ignored evidence folder of the worktree; exit code 2, 4 failed and 0 passed. The evidence check on the report answered `RED_EVIDENCE_OK` (`target_test_failed`).
- Semantic assessment: valid RED. All four tests ran and failed in their bodies for the planned reason: two with "Cannot create a DbSet for 'OutboxMessage' because this type is not included in the model", one with "entity should not be null", one with "columns should contain account_consent.accepted_at". No build, load or fixture fault.
- GREEN: the two other entities, the four mapping classes, the context and the scaffolded migration. `TimeConventionTests` (4), `MigrationChainTests` (2) and `SignUpTests` (2) passed.
- REFACTOR: none.

**Task 2 (RED, GREEN).**

- RED: `KeyRingTests` (three tests) and `IdentitySettingsTests` (three tests) with the one type they compile against, `PasswordResetTokenProviderOptions`. Same command with the two class filters; exit code 2, 6 failed and 0 passed. The evidence check answered `RED_EVIDENCE_OK` for each of the two classes.
- Semantic assessment: valid RED. The three key ring tests failed with "No service for type IDataProtectionProvider has been registered": the host had no Data Protection. The three settings tests failed on the planned assertions: the hash held 100,000 iterations and not 1000, the lockout count was Identity's default and not 3, and the host with a count of zero started. No build, load or fixture fault.
- GREEN: the options class, its validator, the setup, the provider and the registration. The six tests, `DatabaseStartupTests` (11) and `HostProcessTests` (2) passed.
- REFACTOR: none.

## Files Created/Modified

- `ResumeConstructor.Core.DAL.Abstractions/Outbox/MailKind.cs`, `Account/DocumentKind.cs` - the two port enums, each with `Unknown = 0` and explicit numbers
- `ResumeConstructor.Core.DAL/Accounts/AccountConsent.cs`, `AccountConsentMapping.cs` - the consent row and its table
- `ResumeConstructor.Core.DAL/Accounts/AccountMailStamp.cs`, `AccountMailStampMapping.cs` - the mail stamp and its table
- `ResumeConstructor.Core.DAL/Outbox/OutboxMessage.cs`, `OutboxMessageMapping.cs`, `OutboxState.cs` - the queue row, its table and its state
- `ResumeConstructor.Core.DAL/Persistence/DataProtectionKeyMapping.cs` - the key table
- `ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs` - `IDataProtectionKeyContext` and the entity set `DataProtectionKeys`
- `ResumeConstructor.Core.DAL/Migrations/20261231021300_AccountMailAndKeys.cs`, `.Designer.cs`, `ResumeDbContextModelSnapshot.cs` - the scaffolded migration
- `ResumeConstructor.Core.DAL/Accounts/AccountStoreOptions.cs`, `AccountStoreOptionsValidator.cs` - the numbers of the account store and their check
- `ResumeConstructor.Core.DAL/Accounts/AccountIdentitySetup.cs` - Identity's options from the settings
- `ResumeConstructor.Core.DAL/Accounts/PasswordResetTokenProvider.cs`, `PasswordResetTokenProviderOptions.cs` - the provider of the reset link
- `ResumeConstructor.Core.DAL/DalRegistration.cs` - the private methods `AddAccounts` and `AddKeyRing`, the constant of the application name, the summary of `AddDal` (its body has 18 lines)
- `ResumeConstructor.Core.IntegrationTests/Persistence/TimeConventionTests.cs` (4 tests), `KeyRingTests.cs` (3 tests)
- `ResumeConstructor.Core.IntegrationTests/Account/IdentitySettingsTests.cs` (3 tests)

## Decisions Made

- **The constructor of a queue row.** `OutboxMessage(id, accountId, kind, language, createdAt, dueAt)`. The state, the taken time and the attempts are not parameters: a new row is always pending, never taken and without an attempt, so no caller can make another new row. The taker changes those three with a conditional update in the database.
- **The numbers of `OutboxState`.** `Pending = 1`, `Taken = 2`, `Parked = 3`. The enum is internal and has no zero value, so a row whose state was never set is in no state and nobody takes it.
- **The numbers of the port enums.** `MailKind`: `VerifyEmail = 1`, `ResetPassword = 2`, `AccountExists = 3`. `DocumentKind`: `Terms = 1`, `Privacy = 2`. Values are only added.
- **Lengths.** `account_consent.version` 64 characters, `outbox_message.language` 16 characters like `account.language`.
- **The protector of the reset provider.** `AccountIdentitySetup` sets the lifetime of the reset link and also the protector name of its options to `PasswordReset`. With the default both providers would seal their tokens for the same purpose; with a name of its own a reset token and a verification token have separate keys. Like the application name, the name must not change once a reset link has been sent.
- **Identity's rules.** A unique address is required; no character of a user name is refused (`AllowedUserNameCharacters` is empty), because the user name is the address; every password `Require…` flag is off, the required length is 1 and the required number of unique characters is 1; lockout is on for new accounts.
- **What the validator checks.** All five values, not only the iteration count: a count or a time span of zero, which is also what a missing setting gives, stops the start.
- **What the model test asserts.** The list of time properties is not empty, and the seven time columns of the account tables are in it by name, so the test fails when one of those tables leaves the model. Every found property has the converter and an `INTEGER` column.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] `account_mail_stamp` has a foreign key to `account`**
- **Found during:** Task 1 (the mapping)
- **Issue:** The plan gives `account_consent` and `outbox_message` a foreign key that deletes with the account, and names only the key of `account_mail_stamp`. Without the foreign key a stamp could name an account that does not exist, and the deletion of an account (Phase 20) would leave its stamps behind.
- **Fix:** `fk_account_mail_stamp_account_account_id` with cascade delete, like the two other tables.
- **Files modified:** `ResumeConstructor.Core.DAL/Accounts/AccountMailStampMapping.cs`, the scaffolded migration files
- **Verification:** the migration shows the foreign key; `MigrationChainTests` pass.
- **Committed in:** `f4311b4`

**2. [Rule 2 - Missing critical] The index of the foreign key of the queue has a snake_case name**
- **Found during:** Task 1 (the mapping)
- **Issue:** EF Core makes an index for the foreign key column `account_id` of `outbox_message` by itself, with a default name in another casing. The plan names one index only.
- **Fix:** the mapping names it `ix_outbox_message_account_id`. The two other tables need no such index: their key starts with `account_id`.
- **Files modified:** `ResumeConstructor.Core.DAL/Outbox/OutboxMessageMapping.cs`, the scaffolded migration files
- **Verification:** the migration creates the two named indexes.
- **Committed in:** `f4311b4`

### Small additions inside the plan's files

- The protector name of the reset provider (see Decisions Made).
- The second key ring test also asserts that the table still holds one key after the second host started.
- The first time convention test also asserts the kind, the account, the language, the pending state, no taken time and no attempt of the row it reads back.
- Each `test` commit holds the types its tests compile against (`OutboxMessage`, `OutboxState`, `MailKind`; `PasswordResetTokenProviderOptions`), because a test assembly that does not compile is no failing test. Every one of these files is in the plan's list.

---

**Total deviations:** 2 auto-fixed (2 missing critical), 4 small additions
**Impact on plan:** No file outside the plan's list changed. The tables are stricter than the plan and no wider. No scope creep.

## Issues Encountered

- **One analyzer error in the first build of the tests.** `MA0002` asked for a comparer on a string search; the assertion got `StringComparer.Ordinal`. No rule changed.
- **A host started by hand.** To see the start order on a new database, the built host was started once on port 5391 with a database file in a scratch folder. Its process (id 10328, identified by the port, its command line and its start time) was stopped by that id. Nothing listens on the port now.

## Known and bounded

- A sign-up with any password of one character or more now answers `204` and stores an account: Identity checks no password rule any more, and the product's own rules (12 to 128 characters, answer `400`) come with plan 16. Before this plan such a sign-up answered `500`.
- The keys are stored unencrypted, and every start on a new database logs one warning about it (`XmlKeyManager`, event 35). The plan accepts this for the local run (threat T-02-12); a test that asserts on warnings at the start has to allow this one.
- Every host makes one key at its first start, so the table `data_protection_key` of every test host holds one row once the host has started.
- Identity does not use the injected clock for the lockout and the token lifetimes (Pitfall 2 of the research): a test of an expiry sets a short `TimeSpan` setting and waits in real time.
- `ApiContractTests.OpenApiDocument_CommittedCopy_EqualsTheServedDocument` is still red until plan 09, as plan 05 declared. This plan changes no route.

## Checks run

| Check | Result |
|-------|--------|
| Task 1 verify: `TimeConventionTests`, `MigrationChainTests`, `SignUpTests` | 8 passed, 0 failed |
| Task 2 verify: `KeyRingTests`, `IdentitySettingsTests`, `DatabaseStartupTests`, `HostProcessTests` | 19 passed, 0 failed |
| Plan verification on the committed tree: the seven classes above, with `StoredAccountTests` and `HostSettingsTests` (hosts that start with the new registrations) | 41 passed, 0 failed |
| `SourceFileTests` and `TestNameTests` of the architecture tests (the new source files, the migrations folder, the test names; not named by the plan, three seconds) | 7 passed, 0 failed |
| The built host on a new database file, once by hand | the three migrations, then the first key; one warning, no error; `GET /api/service-status` answered `Ready` |
| `git diff --name-only` over the plan's commits | the 23 files of the plan; no lock file, no project file |

The whole backend suite, the Release build of the whole solution and the frontend checks were not run here; the caller runs them once at the end of the phase.

## For the owner

- `.planning/QUESTIONS.md`, row 36 (the keys are not encrypted at rest on the local run) and row 37 (220,000 hash iterations): the build assumes "keep".
- `account_mail_stamp` deletes with its account, like the consent rows and the queue rows. Say so if the stamps or the consent rows have to outlive a deleted account.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- **Plans 11 and 12 (the stores).** An entity is reached with `Set<T>()`; the context names only `DataProtectionKeys`. A queue row is made with `new OutboxMessage(id, accountId, kind, language, createdAt, dueAt)` and is pending. Its state, taken time and attempts change with `ExecuteUpdateAsync`; the entity has no method for it. The due rows are `State == OutboxState.Pending && DueAt <= now`, ordered by `DueAt`; the index `ix_outbox_message_state_due_at` serves it.
- **Plan 15 (the DAL document).** The section "The four tables" above has the lines for the document. The document still says that the Data Protection package is used by no code and that `AddDal` adds no token provider; both changed here.
- **Plan 16.** `AccountStoreOptions` shows the options pattern: private setters, `BindConfiguration` with `BindNonPublicProperties`, a validator registered by type, `ValidateOnStart`. It binds five of the eight values of the section `Account`; `PasswordMinLength`, `PasswordMaxLength` and `MailInterval` have no reader yet. The sentence "no options class exists yet" in the type rules of `code-architecture.md` and the "Settings" section of the host README are outside this plan's list and lag.
- **Plan 17.** `PasswordResetTokenProvider.ProviderName` is `PasswordReset`; `IdentityOptions.Tokens.PasswordResetTokenProvider` names it, so `GeneratePasswordResetTokenAsync` and `ResetPasswordAsync` use it. The verification link uses Identity's default provider.
- **The plan that adds cookie authentication to API.** `AddAuthentication` adds Data Protection too. `Program.cs` calls `AddApi` before `AddDal` today; from that plan on `AddDal` has to come first, or the key ring is read before the migrator has made its table and a new database logs three errors (Pitfall 1 of the research). Today nothing in `AddApi` adds Data Protection, and the measured order is right.
- No other plan of the phase adds a migration after this one.

## Self-Check: PASSED

- The 20 created files exist and the 3 changed files are in the diff of the plan's commits.
- Commits `575647b`, `f4311b4`, `40b37df` and `6406c98` are ancestors of `HEAD`; the count from the recorded base is 4. Each task has its `test` commit before its `feat` commit.
- Every acceptance criterion of both tasks was run again on the committed tree and passed.
- No stub: the scan of the files of the plan found no placeholder text and no empty value that reaches a screen.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
