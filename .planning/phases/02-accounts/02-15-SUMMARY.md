---
phase: 02-accounts
plan: 15
subsystem: docs
tags: [decision-record, docs-index, mail, outbox, data-protection, aspnet-identity, dal]

requires:
  - phase: 02-accounts
    provides: "Plan 07: the tables account_consent, account_mail_stamp, outbox_message and data_protection_key, the key ring in the database, and Identity's numbers from the section Account"
  - phase: 02-accounts
    provides: "Plan 08: the projects Integration.Abstractions (the mail port IMailSender) and Integration.MailCatcher, each with its document"
provides:
  - "Decision record 0006: every e-mail is a row of a stored queue first and leaves through the mail port, by one hosted worker; a row holds no token, no link and no address"
  - "The rows of Integration.Abstractions and Integration.MailCatcher in the table Projects of the backend index, with Domain as the one layer not created yet"
  - "The line of record 0006 in the decision records of the backend index"
  - "The DAL document with the folder Outbox, a section Tables with the five tables, and the rules on the queue row, the key ring and Identity's numbers"
affects: [02-17, 02-18, 02-21, phase-33, phase-34-real-mail]

actuals:
  tokens: 5075
  tasks: 2
  commits: 3
plan_head_before: 4207e9f185390028566fb0112b5f675a34b92ea1
plan_head_after: d9cfcb26627a193b6ffffed80e9f2f287ab3242d

tech-stack:
  added: []
  patterns:
    - "A decision record that covers code not built yet says so in one closing paragraph of its Decision section, which the change that builds the code removes"
    - "A project document lists its tables in a section of its own, each with its mapping class, so a table name in the document is checked against one class"

key-files:
  created:
    - src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md
  modified:
    - src/backend/AGENTS.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md

key-decisions:
  - "Record 0006 is dated 2026-12-30, the day of the decision, like record 0005"
  - "Record 0006 names only the worker as not built yet; it says nothing on whether the code that writes a queue row exists, because that code is built in the same wave"
  - "Record 0006 states that delivery is at least once and that the address is read from the account when a row is sent; both follow from the decisions of the phase and from a row that holds no address"
  - "The DAL document lists the table account beside the four tables of the migration AccountMailAndKeys, so a reader finds every table in one place"
  - "The DAL document names no count of ports and no reader or writer of the queue, so it stays true when the stores of the same wave are merged"

patterns-established:
  - "The index sentence under the table Projects names the layers that are not created yet; today only Domain"

requirements-completed: [ACCT-02, ACCT-05]

coverage:
  - id: D1
    description: "Record 0006 exists as 0006-email-through-a-stored-queue-and-a-mail-port.md with one Status line and the sections Context, Decision and Consequences, and is reached from the backend index"
    requirement: ACCT-02
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Documentation (DecisionRecordTests, MarkdownLinkTests, AgentIndexTests; 7 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The table Projects of the backend index has a row for Integration.Abstractions and one for Integration.MailCatcher, each with a link to its document; the sentence under the table names Domain as the one layer not created yet; record 0006 is in the list of decision records"
    requirement: ACCT-02
    verification:
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Projects ResumeConstructor.Core.ArchitectureTests.Documentation (15 tests)"
        status: pass
      - kind: other
        ref: "grep of src/backend/AGENTS.md: two links to the documents of the integration projects, one link to record 0006, the sentence 'The one layer that is not created yet is Domain', no @ import"
        status: pass
    human_judgment: false
  - id: D3
    description: "The DAL document names the folder Outbox and the tables account_consent, account_mail_stamp, outbox_message and data_protection_key with what each stores; every table name in it is a table name of a mapping class"
    requirement: ACCT-05
    verification:
      - kind: other
        ref: "grep: the snake_case names in the DAL document compared with every ToTable(name:) of the mapping classes of DAL; the four names match, and account is the fifth"
        status: pass
      - kind: other
        ref: "dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-namespace ResumeConstructor.Core.ArchitectureTests.Projects ResumeConstructor.Core.ArchitectureTests.Documentation (ProjectDocumentationTests among them; 15 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "What the three documents say is true of the code, and none of them holds a key, a token, a link of an e-mail or an address of a person"
    verification: []
    human_judgment: true
    rationale: "The tests check the shape of a record, the links and the index. That a sentence of a document matches the code, and that no secret was copied in, is read by a person; the plan marks the prohibition as verified by judgment. A scan of the three files for addresses, link schemes and token-like text found only the local address of the run command that the index already had."

duration: 7min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 15: Record 0006, the integration projects in the backend index, and the tables in the DAL document Summary

**Decision record 0006 states how e-mail leaves the product: a row of the stored queue `outbox_message` first, then through the mail port `IMailSender`, by one hosted worker, with no token, no link and no address at rest. The backend index lists the two integration projects and the record, and the DAL document describes the folder `Outbox/`, the five tables, the key ring in the database and where Identity's numbers come from.**

## Performance

- **Duration:** 7 min
- **Started:** 2026-12-31T02:41:20Z
- **Completed:** 2026-12-31T02:48:16Z
- **Tasks:** 2
- **Files modified:** 3 (1 created, 2 changed), exactly the list of the plan

## Accomplishments

- Record 0006 has the Context (no provider yet, an e-mail and its change can part, a link is a secret, sending runs outside a request), the Decision in seven named points (the port, one adapter used only by name, no SMTP adapter yet, the stored queue, what a row holds, one worker, the scope exemption) and the Consequences.
- The backend index has the rows of `ResumeConstructor.Core.Integration.Abstractions` and `ResumeConstructor.Core.Integration.MailCatcher`, placed before the test projects, each with a link to its document. The sentence under the table names Domain as the one layer that is not created yet. Record 0006 is the sixth line of the decision records.
- The DAL document has the folder `Outbox/` in its folder table and the grown rows of `Accounts/` and `Persistence/`, a section "Tables" with each table, its mapping class and what it stores, and four new rules: Identity's numbers from the section `Account`, the queue row, the key ring, and the order in which `AddDal` adds the key ring.
- Three sentences of the DAL document that plans 05 and 07 made untrue are corrected: the key store is used now, `AddDal` adds the token providers of the two links, and the model has more than the account.

## Task Commits

Each task was committed atomically:

1. **Task 1: Record 0006 and the two integration projects in the backend index** - `f0607bc` (docs), and `0532be8` (docs, one sentence of the record corrected, see Deviations)
2. **Task 2: The DAL document describes the queue tables and the key ring** - `d9cfcb2` (docs)

## Files Created/Modified

- `src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md` - the decision on the mail port and the stored queue
- `src/backend/AGENTS.md` - two rows of the table "Projects", the sentence under it, one line of "Decision records"
- `src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md` - the Responsibility paragraph, the folder table, the new section "Tables", the packages paragraph and the rules

## The names, checked against the code

The plan says that a mapping class wins over the summary of plan 07 where they differ. They do not differ: the
four table names, the columns, the keys, the two indexes and the three foreign keys in the summary of plan 07 are
the names in `AccountConsentMapping`, `AccountMailStampMapping`, `OutboxMessageMapping` and
`DataProtectionKeyMapping`. The names of the settings in the DAL document are the properties of
`AccountStoreOptions`; the application name `resume-constructor` and the provider name `PasswordReset` are the
constants of `DalRegistration` and `PasswordResetTokenProvider`.

One line of the summary of plan 07 was not copied: that `account_mail_stamp` "holds the same e-mail not more than
once a minute". No code reads the setting `Account:MailInterval` in this tree, so the document says only what the
table stores.

## Decisions Made

- **The date of the record.** `Status: Accepted, 2026-12-30`, the day of the decision, as the plan assumes and as record 0005 has it.
- **What the record says is not built.** One closing paragraph of the Decision section says that the worker does not exist yet and that the change that builds it removes the paragraph. The record does not say whether the code that writes a queue row exists: plan 11 builds it in the same wave, so either statement would be untrue in one of the two trees.
- **Two statements beyond the plan's list, both from the decisions of the phase.** Delivery is at least once, so an e-mail must be safe to receive twice; and the address is read from the account when a row is sent, which follows from a row with no address column.
- **"No other code calls the mail port" is a review item.** The record says so, because no test enforces it.
- **The section "Tables" lists five tables.** The plan names the four of the migration `AccountMailAndKeys`; `account` is the first row, so the section is the whole model.
- **No count and no "today" in the DAL document where the same wave adds code.** The Responsibility paragraph names the two ports this tree implements without saying "the two ports", and the row of `Outbox/` names the three types this tree has.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Sentences of the DAL document that were no longer true**
- **Found during:** Task 2
- **Issue:** The document said that the key store package is "pinned and referenced, with no code that uses it yet", that `AddDal` adds "no token provider", that "the context has one entity", and that `IDatabaseStatusReader` is "the one port". Plans 05 and 07 changed all four; the summary of plan 07 handed the first two to this plan.
- **Fix:** The sentences say what the code does now: the key store keeps the key ring, `AddDal` adds Identity's default token providers and `PasswordResetTokenProvider`, the model is the five tables, and `AccountStore` implements the account port.
- **Files modified:** `ResumeConstructor.Core.DAL/docs/README.md`
- **Verification:** each sentence read against `DalRegistration.cs`, `ResumeDbContext.cs` and `AccountStore.cs`; the Projects and Documentation tests pass.
- **Committed in:** `d9cfcb2`

**2. [Rule 1 - Bug] A sentence of record 0006 that the merge of the wave would make untrue**
- **Found during:** Task 2 (reading what plans 11 and 12 build in the same wave)
- **Issue:** The record as first committed said that "the worker and the code that writes a queue row do not exist yet". Plan 11 writes the queue row of a sign-up in this wave, so the sentence would be untrue on the merged tree.
- **Fix:** The paragraph names the worker alone.
- **Files modified:** `src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md`
- **Verification:** the Documentation tests pass.
- **Committed in:** `0532be8`

### Small additions inside the plan's files

- The row `account` in the section "Tables", and the mapping class of each table.
- The mapping rule of the DAL document now names "every foreign key" beside the key and the indexes, as the mapping classes do.
- The time rule of the DAL document names `TimeConventionTests` beside `MigrationChainTests`.
- The rule that `AddDal` adds the key ring after the step that migrates the database, and that the context names one entity set.

---

**Total deviations:** 2 auto-fixed (2 corrections of untrue sentences), 4 small additions
**Impact on plan:** No file outside the plan's list changed. No code and no test changed. No scope creep.

## Issues Encountered

None.

## Checks run

| Check | Result |
|-------|--------|
| Task 1 verify: architecture tests, namespaces `Projects` and `Documentation` | 15 passed, 0 failed |
| Task 2 verify: architecture tests, namespace `Documentation` | 7 passed, 0 failed |
| Plan verification on the committed tree: namespaces `Projects` and `Documentation` | 15 passed, 0 failed |
| Record 0006: one `Status:` line, the three sections, one link from the index | pass |
| The index: two rows with links, the sentence on Domain, no `@` import | pass |
| The DAL document: every snake_case table name against `ToTable(name:)` of the mapping classes | the four names match; `account` is the fifth |
| The three files scanned for an address, a link, a token, a planning file and a tool name | none, but the local address of the run command that the index already had |
| `git diff --name-only` over the plan's commits | the three files of the plan |

The whole backend suite and the frontend checks were not run here; the caller runs them once at the end of the
phase. This plan changes no code and no test, so no integration test ran.

## Files outside the plan's list that now lag

None was changed. These say something that is out of date:

- `src/backend/docs/code-architecture.md`, section "Layer graph": "The domain project and the integration projects do not exist yet." The integration projects exist since plan 08. The type rules of the same file still say "no options class exists yet". Plan 13 is the one plan of this wave that changes the file.
- `ResumeConstructor.Core.DAL/docs/README.md` after the merge of this wave: it will not name what plans 11 and 12 add to DAL (`AccountMailQueue`, `LinkToken`, `OutboxStore`, the queue port). Plan 17 is the next plan that changes this document.

## Not recorded in the shared ledgers

- The requirement gate answers that `ACCT-02` and `ACCT-05` are blocked: other plans of the phase declare them and have no summary yet. Nothing was marked complete; the caller settles shared requirements on the merged tree.
- No entry was added to the cross-phase defect register: the plan leaves no stub, no skipped test and no verify command that did not run, and the register is a shared file that the caller owns in this run.

## For the owner

- The date of record 0006 is 2026-12-30, an assumption the plan flags. Say so if the record should carry another date.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- **Plan 17 (the next change of the DAL document).** The folder table has the rows `Persistence/`, `Accounts/`, `Outbox/` and `Migrations/`; add the new types to the row of their folder. The section "Tables" needs a change only when a table is added. The rule on Identity names the two token providers; the stores of plans 11 and 12 are not in the document yet.
- **Plan 18 (the worker).** Record 0006 ends its Decision section with "The worker does not exist yet"; remove the paragraph in the change that builds the worker. The record asks for one scope per pass with a `[SuppressMessage]` and a justification at those lines, and says that no other code calls the mail port. Application's reference to `Integration.Abstractions` is still to be added, with the list item in Application's document.
- **Phase 34 (the real provider).** The record names it as a second adapter project `Integration.<Vendor>` and a choice by name in the host. When it is built, the row of the catcher in the backend index stays, and the new project gets a row of its own.
- **Whoever creates the Domain project.** The sentence under the table "Projects" of the backend index names Domain as the one layer not created yet; it goes with that change.

## Self-Check: PASSED

- The created file `src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md` exists, and the two changed files are in the diff of the plan's commits.
- The commits `f0607bc`, `0532be8` and `d9cfcb2` are ancestors of `HEAD`; the count from the recorded base is 3.
- Every acceptance criterion of both tasks was run again on the committed tree and passed.
- No stub: the scan of the three files found no placeholder text.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
