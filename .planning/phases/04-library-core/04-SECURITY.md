---
phase: "04"
slug: "library-core"
status: verified
verdict: SECURED
threats_total: 73
threats_closed: 73
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: "2027-01-01"
---

# Phase 04 — Security

> Per-phase security contract: threat register, accepted risks, and audit trail.

The register holds 72 numbered threats (T-04-01 to T-04-72) and T-04-SC, the supply chain threat that each of the 24
plans states for itself. T-04-SC counts as one threat; its rows are listed in their own table. 72 threats have the
disposition mitigate (T-04-SC among them), 1 accept, none transfer. 41 are high, 25 medium, 7 low, and every one is
closed. Plan 21 (documents) was not merged when the audit ran: T-04-67 is closed on the text that is there now, and it
and the row of plan 21 in the table of T-04-SC need a second look after that merge. Evidence was read in the code at
ASVS level 1: the control and its proof exist at the cited place. No test suite was run by the audit. The tree read is
the branch `feature/04-library-core` at commit `a7fb6b5`, with the fixes of the four code reviews in it. Where a fix
replaced the control that a plan named, the row cites the control that is there now.

Path prefixes: `BE/` is `src/backend/resume-constructor-core/`, `API/` is `BE/ResumeConstructor.Core.API/`, `APIA/`
is `BE/ResumeConstructor.Core.API.Abstractions/`, `APP/` is `BE/ResumeConstructor.Core.Application/`, `DOM/` is
`BE/ResumeConstructor.Core.Domain/`, `DAL/` is `BE/ResumeConstructor.Core.DAL/`, `HOST/` is
`BE/ResumeConstructor.Core.CompositionRoot/`, `IT/` is `BE/ResumeConstructor.Core.IntegrationTests/`, `AT/` is
`BE/ResumeConstructor.Core.ArchitectureTests/`, `FE/` is `src/frontend/user-app/`, `LIB/` is
`FE/src/features/library/`, `FT/` is `FE/src/shared/formatted-text/`, `PH/` is `.planning/phases/04-library-core/`. A
file name with no folder is in the folder of the file named before it in the same cell.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| user text → stored text | Names, titles, descriptions, bullets and addresses are stored and shown again, later in other formats too | Text of the user, link addresses |
| clipboard → editor | A page of another site is pasted into a bullet | HTML, links, scripts |
| stored text → screen and editor | What is stored is drawn on the page and opened in the editor | Runs with bold and links, contact addresses |
| typed name → translated sentence | A name of the user stands inside a sentence of the app | Text of the user |
| stored address → link on the page | A press opens another site | Address, opener, referrer |
| server answer or refusal → browser | Codes, field errors and trace ids | Problem codes, no text of the server |
| browser → library routes | Eighteen routes, one that reads and seventeen that change | Session, ids, versions, values |
| route → use case → library | The account id comes from the session, every other id from the caller | Ids of libraries, items and parents |
| use case → stored rows and change log | Each save writes the items and their record | States before and after each change |
| production code → owned tables | Every query and every save of the data layer | Rows of all accounts |
| a later route or table → data of every user | New code that forgets the owner | Rows of all accounts |
| signed-in account → shared storage | One account writes into the database that all share | Number and size of changes |
| library answer → browser cache | The answer stays in memory while a page reads it | The whole library |
| one account → the next one in the same browser | Sign-out, end of a session, another sign-in | The library, typed text |
| one tab → another tab | Two tabs of one browser edit the same library | Versions, typed text, session |
| request → log | Every request and every failure leaves log lines | Paths, codes, never content |
| visitor → stored consent | A sign-up records which text was accepted | Version names of the documents |
| npm registry → build | New packages of the editor | Package code |
| documents → later code | A wrong sentence about ownership is copied into the next kind of user data | Rules for contributors |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation (evidence) | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-04-01 | Elevation of privilege | `LinkAddress`: a stored `javascript:` or `data:` address | high | mitigate | `DOM/Text/LinkAddress.cs:24-44` allows `http`, `https` and `mailto` only, by the start of the text and by the parsed address (`:80-102`); refused signs `:62-78`; test `IT/Domain/LinkAddressTests.cs:100` | closed |
| T-04-02 | Spoofing | `LinkAddress`: a user name that looks like a host | medium | mitigate | `DOM/Text/LinkAddress.cs:71` (backslash and blanks), `:91`, `:95` (no user name); rows `IT/Domain/LinkAddressTests.cs:67-69`, `:75-76` | closed |
| T-04-03 | Denial of service | `FormattedText`: a text that PostgreSQL cannot store later | medium | mitigate | `DOM/Text/SingleLineText.cs:48-72`, called in `FormattedText.cs:40-43` and `DOM/Library/ValueReader.cs:37-40`; tests `IT/Domain/FormattedTextTests.cs:133`, `LinkAddressTests.cs:108`, `ItemRuleTests.cs:72`, `IT/Library/BulletTests.cs:283` | closed |
| T-04-04 | Information disclosure | `request-problem.ts`: title or detail of a server error on the screen | medium | mitigate | `FE/src/shared/forms/request-problem.ts:75-78`, `:139-154` build a problem from codes and keys only; test `use-form-request.test.tsx:57` refuses with a title and a detail (`:20`) and compares the whole message | closed |
| T-04-05 | Tampering | a second request that starts while one runs | low | mitigate | `FE/src/shared/forms/use-form-request.ts:220-224`; test `use-form-request.test.tsx:110` (the second call at `:122` is never sent) | closed |
| T-04-06 | Tampering | `library.json`: a sentence with a tag around a typed name | medium | mitigate | No tag and no nested key in `FE/src/shared/i18n/locales/en/library.json` and `es/library.json`; `FE/src/shared/i18n/locales.test.ts:246`, `:305` list the only texts with a mark, `:343` finds any other; `LIB/use-item-delete.test.tsx:158`, `job-card.test.tsx:160` show such names as typed | closed |
| T-04-07 | Elevation of privilege | a pasted document with a script, a handler or a `javascript:` link | high | mitigate | `FT/editor-schema.ts:23` checks each link, `:41-48` is a closed schema; tests `join-blocks.test.tsx:141`, `:161`, `:170`, `FE/e2e/library-bullets.spec.ts:117` | closed |
| T-04-08 | Elevation of privilege | a later change that puts a stored text into the page as HTML | high | mitigate | `FE/eslint.config.ts:63-71`, `:114-118`, in all three blocks (`:438`, `:440`, `:443`); proofs `FE/tooling/proofs/formatted-text-rules.test.ts:60`, `:78`, `:82`; no product file under `FE/src` writes HTML today | closed |
| T-04-09 | Tampering | the new lint blocks switch the translation ban off | low | mitigate | One constant for each ban, used by every block: `FE/eslint.config.ts:435-446`; proofs `FE/tooling/proofs/i18n-rules.test.ts:11`, `formatted-text-rules.test.ts:45` | closed |
| T-04-10 | Tampering | a transitive package that is days old enters the lock file | medium | mitigate | Exact pins `FE/package.json:40-47`; `FE/pnpm-lock.yaml` holds `prosemirror-view` 1.44.0 and `prosemirror-model` 1.25.13, the versions that the age of 30 days gives (`PH/04-RESEARCH.md:230-239`); frozen install `.github/actions/setup-frontend/action.yml:22`. The option itself leaves no trace in the tree | closed |
| T-04-11 | Tampering | `UserLibrary`: an id of another list, kind or owner | high | mitigate | `DOM/Library/LibraryList.cs:27-31`, `UserLibrary.cs:31-37`, `:137`, `:151`, `:210`, `:244-247`, `:276`; tests `IT/Domain/UserLibraryTests.cs:94`, `:183`, `:307`, `:533`, `:549` | closed |
| T-04-12 | Tampering | two tabs: an edit over a text the user never saw | high | mitigate | `DOM/Library/UserLibrary.cs:76`, `:215`, `:281`; tests `IT/Domain/UserLibraryTests.cs:165`, `:358`, `:428`, `:442`, `IT/Library/LibrarySaveTests.cs:101` | closed |
| T-04-13 | Denial of service | a library without a bound | medium | mitigate | `DOM/Library/LibraryLimits.cs:11-23`, `LibraryList.cs:65-76`, `DOM/Text/FormattedText.cs:16-22`, `:100-130`; tests `IT/Domain/UserLibraryTests.cs:595`, `:608`, `:620`, `IT/Library/ContactTests.cs:263`, `:292`, `BulletTests.cs:353`, `:418` | closed |
| T-04-14 | Repudiation | an item that is removed without a trace | medium | mitigate | `DOM/Library/LibraryList.cs:99-108` marks the item and everything under it, `UserLibrary.cs:225`; tests `IT/Domain/UserLibraryTests.cs:335`, `:578`, `IT/Library/ChangeLogTests.cs:121`, `:304` | closed |
| T-04-15 | Information disclosure | a query that lifts the filter `owner` | high | mitigate | `BE/build/BannedSymbols.Isolation.txt:1-2`, applied to every production project by `BE/Directory.Build.targets:31-33`; tests `IT/Persistence/IsolationBanTests.cs:22`, `:39`; no product code calls it and no exemption exists | closed |
| T-04-16 | Tampering | a bulk write that skips the owner check and the change log | high | mitigate | `BE/build/BannedSymbols.Isolation.txt:3-6`; eight exemptions, none on a table of the library, held by `AT/Sources/BulkWriteExemptionTests.cs:24`; raw SQL and raw connections `BE/build/BannedSymbols.txt:57-60`, `IT/Persistence/RawSqlBanTests.cs:44` | closed |
| T-04-17 | Information disclosure | a code that says "forbidden" for an item of another user | high | mitigate | `API/Library/LibraryAnswers.cs:136-138` gives the common 404; `APIA/Problems/ProblemCode.cs:16-94` has no such code; test `IT/Protection/WrongUserTests.cs:273` compares it with the answer for an unknown id | closed |
| T-04-18 | Tampering | a ban entry with a wrong documentation id that bans nothing | medium | mitigate | `IT/Persistence/IsolationBanTests.cs:22`, `:39`, `RawSqlBanTests.cs:23`, `:44` find each named member in the library and each overload in the list | closed |
| T-04-19 | Elevation of privilege | `FormattedText`: a stored address that runs code when pressed | high | mitigate | `FT/formatted-text.tsx:33` drops an address that fails `isSafeLink` (`safe-link.ts:47`); tests `formatted-text.test.tsx:98`, `:119` | closed |
| T-04-20 | Elevation of privilege | `FormattedText`: a text that is read as HTML | high | mitigate | `FT/formatted-text.tsx:55`, `:67-80` draw React text; test `formatted-text.test.tsx:137`; the raw HTML rule of T-04-08 | closed |
| T-04-21 | Tampering | a page opened by a link controls the library page | medium | mitigate | `FE/src/shared/ui/text-link.tsx:24`, `:48` (`noopener noreferrer`), used at `FT/formatted-text.tsx:74`; tests `formatted-text.test.tsx:108`, `FE/src/shared/ui/text-link.test.tsx:38` | closed |
| T-04-22 | Repudiation | a consent that names a text without the library | medium | mitigate | The draft policy names the library and the history of changes (`FE/src/shared/i18n/locales/en/legal.json:18`) under a new version: `FE/src/shared/legal/document-versions.ts:9`, `HOST/appsettings.json:33`; test `FE/tooling/document-versions.test.ts:23` | closed |
| T-04-23 | Information disclosure | a query without a condition on the owner | high | mitigate | `DAL/Persistence/OwnerFilter.cs:27-38`, `ResumeDbContext.cs:120-124`; tests `IT/Persistence/OwnedContextTests.cs:38`, `:59`, `OwnedModelTests.cs:75` | closed |
| T-04-24 | Information disclosure | the owner of the first context cached in the model | high | mitigate | `DAL/Persistence/OwnerFilter.cs:40-53` reads the owner from the context of the query; tests `IT/Persistence/OwnedContextTests.cs:38` (two owners, one model), `OwnedModelTests.cs:117` | closed |
| T-04-25 | Tampering | a row written for another account | high | mitigate | `DAL/Persistence/OwnerCheck.cs:25-46`, called by both saves (`ResumeDbContext.cs:44-66`, `:128-134`); keys with the owner `DAL/Library/LibraryItemMapping.cs:33-37`, `DAL/ChangeLog/ChangeEntryMapping.cs:26-30`; tests `IT/Persistence/OwnedSaveTests.cs:39`, `:61`, `:82`, `:107`, `:134`, `:159`, `:225` | closed |
| T-04-26 | Information disclosure | a later table without an owner or a filter | high | mitigate | `IT/Persistence/OwnedModelCheck.cs:52-140`, exceptions with reasons `:20-41`; tests `OwnedModelTests.cs:32`, `:52`, `:91`; broken samples `:150`, `:167`, `:181`, `:195`, `:216` | closed |
| T-04-27 | Denial of service | an account that can no longer be deleted | medium | mitigate | Delete rules `DAL/Library/LibraryItemMapping.cs:32`, `:37`, `DAL/ChangeLog/ChangeEntryMapping.cs:25`, `:30`, `ChangeSetMapping.cs:26`; test `IT/Persistence/OwnedContextTests.cs:196` counts every owned table, the two of the log too | closed |
| T-04-28 | Information disclosure | content of a row in the message of the check | low | mitigate | `DAL/Persistence/OwnerCheck.cs:31-33`, `:48-59` name the type and the ids only; test `IT/Persistence/OwnedSaveTests.cs:258` | closed |
| T-04-29 | Tampering | a form of one account saved into another account | high | mitigate | `APP/Library/LibraryService.cs:49-52`, `ContactService.cs:33-36`, `JobService.cs:45-48`; tests `IT/Library/LibraryUseCaseTests.cs:106`, `ProfileAndContactUseCaseTests.cs:97`, `:175`, `ProfileTests.cs:253`, `ContactTests.cs:238`, `JobTests.cs:231` | closed |
| T-04-30 | Information disclosure | an answer that differs for an id that exists elsewhere | high | mitigate | The values are checked before any id is looked up: `APP/Library/LibraryService.cs:42-52`, `JobService.cs:28-48`, `ContactService.cs:27-36`, `:54-64`, `BulletService.cs:29-33`; tests `IT/Library/LibraryUseCaseTests.cs:122`, `ProfileAndContactUseCaseTests.cs:111`, `:186`, `:305`, `WorkUseCaseTests.cs:183`, `:246`, `:339`, `ProfileTests.cs:277` | closed |
| T-04-31 | Denial of service | a null inside a list that ends in an error of the server | medium | mitigate | `APP/Library/BulletService.cs:100-112`; tests `IT/Library/WorkUseCaseTests.cs:71`, `BulletTests.cs:219`, `:259` | closed |
| T-04-32 | Information disclosure | content of a library in a log | medium | mitigate | No service in `APP/Library` has a logger; tests `IT/Library/WorkUseCaseTests.cs:422`, `LibrarySecretLogTests.cs:38` at every level | closed |
| T-04-33 | Tampering | checks of the browser that a caller leaves out | low | accept | Accepted with its reason in `PH/04-11-PLAN.md:217` and logged below as R-04-01; the server checks are those of T-04-01, T-04-03, T-04-13 and T-04-30 | closed |
| T-04-34 | Information disclosure | a code or a sentence of the server on the screen | low | mitigate | Total maps from codes to texts `LIB/library-texts.ts:58`, `:95`; tests `library-texts.test.ts:119`, `:173` | closed |
| T-04-35 | Repudiation | a change without a record | high | mitigate | `DAL/ChangeLog/ChangeCapture.cs:33-54`, run by `DAL/Persistence/ResumeDbContext.cs:128-134` in the save of the rows (`DAL/Library/LibraryStore.cs:187-189`); tests `IT/Library/LibrarySaveTests.cs:52`, `:352`, `ChangeLogTests.cs:43`, `ChangeLogRouteTests.cs:50`, `:79` | closed |
| T-04-36 | Tampering | a changed or removed row of the log | high | mitigate | `DAL/ChangeLog/ChangeCapture.cs:56-87`, also against a counter changed by hand; tests `IT/Library/LibrarySaveTests.cs:394`, `:439`, `:530`, `:557`; the bans of T-04-16 | closed |
| T-04-37 | Tampering | two saves at once, one lost unseen | high | mitigate | `DAL/Library/LibraryCounterMapping.cs:26-28`, `DAL/ChangeLog/ChangeSetMapping.cs:19-21`, `DAL/Library/LibraryStore.cs:53-99` (five tries, only for a beaten save); tests `IT/Library/LibrarySaveTests.cs:78`, `:267`, `:288`, `IT/Persistence/OwnedSaveTests.cs:280`, `:307` | closed |
| T-04-38 | Information disclosure | states of one user in the log of another | high | mitigate | Both tables of the log are owned (`DAL/ChangeLog/ChangeEntry.cs:10` and `ChangeSet`), with filter, check and keys; tests `IT/Persistence/OwnedModelTests.cs:32`, `:75`, `OwnedContextTests.cs:38`; no product code reads the log yet | closed |
| T-04-39 | Information disclosure | texts of a state in an error or a log line | medium | mitigate | Messages without values `DAL/ChangeLog/ChangeCapture.cs:45-47`, `:63-65`, `:73-75`, `:141-143`, `DAL/Persistence/DalLog.cs:46-50`, `:90-94`, `DatabaseProvider.cs:29-31`, `:64-72`; test `IT/Library/LibrarySecretLogTests.cs:77` with a save that fails | closed |
| T-04-40 | Information disclosure | the first library routes called with the library id of another user | high | mitigate | The account id comes from the session: `API/Library/GetLibraryEndpoint.cs:54-63`, `SaveProfileEndpoint.cs:60-72`; tests `IT/Protection/WrongUserTests.cs:273`, `:348` | closed |
| T-04-41 | Information disclosure | a later route that nobody tested as the wrong user | high | mitigate | `IT/Protection/WrongUserTests.cs:131`, `:143` compare the routes of the host with `RouteSamples.cs`; `:245` proves that a forgotten route is found | closed |
| T-04-42 | Tampering | a form of one account saved into another one of the same browser | high | mitigate | The control of T-04-29; tests `FE/e2e/library-profile.spec.ts:122`, `library-two-tabs.spec.ts:453` | closed |
| T-04-43 | Information disclosure | an answer kept by the browser after the sign-out | medium | mitigate | `Cache-Control: no-store` on the group: `API/Library/LibraryEndpoints.cs:30`, `:56-62`; test `IT/Library/LibraryReadTests.cs:104` | closed |
| T-04-44 | Denial of service | changes without end by one signed-in account | medium | mitigate | One count for all changing routes: `API/Library/LibraryEndpoints.cs:44-54`, `API/Protection/LibraryChangeLimit.cs:30-49`, `LibraryChangeCount.cs:43-56`, 600 in ten minutes (`HOST/appsettings.json:70-73`); tests `IT/Protection/LibraryChangeLimitTests.cs:88`, `:122`, `:348`, `:381`. The volume stays unbounded: U-04-01 | closed |
| T-04-45 | Spoofing | a change sent from another site | medium | mitigate | `API/Protection/RequestHeaderMiddleware.cs:35-61`, in the pipeline at `API/ApiRegistration.cs:126`; test `IT/Protection/RequestHeaderTests.cs:40` walks every mapped route | closed |
| T-04-46 | Information disclosure | an order list with ids of another user | high | mitigate | `DOM/Library/UserLibrary.cs:239-253` answers one result for any id that is not in the list; tests `IT/Library/LibraryOrderTests.cs:113`, `IT/Protection/WrongUserTests.cs:273` | closed |
| T-04-47 | Elevation of privilege | a contact with an address that runs code | high | mitigate | `DOM/Library/ContactValues.cs:89`; tests `IT/Library/ContactTests.cs:175`, `IT/Domain/ItemRuleTests.cs:137` | closed |
| T-04-48 | Tampering | a delete that hits a text the user never saw | medium | mitigate | The version is required: `API/Library/BulletEndpoints.cs:129`, `ContactEndpoints.cs:128`, `JobEndpoints.cs:128`, `RoleEndpoints.cs:135`, compared at `DOM/Library/UserLibrary.cs:215`; tests `IT/Library/ContactTests.cs:458`, `:519`, `JobTests.cs:420`, `RoleTests.cs:427`, `BulletTests.cs:632` | closed |
| T-04-49 | Information disclosure | a cached library shown to the next account | high | mitigate | `FE/src/app/user-data-rule.ts:40-52`, started at `query-client.ts:48`; page key `session-guards.tsx:60`; query key and no kept answer `FE/src/api/library-query.ts:27`, `:30`; tests `FE/src/app/user-data-rule.test.tsx:147`, `:158`, `:168`, `:180`, `:190`, `:299`, `FE/e2e/library-isolation.spec.ts:67`. An open tab that asks nothing: U-04-02 | closed |
| T-04-50 | Information disclosure | a late answer of the last account that arrives after the change | high | mitigate | `FE/src/api/user-data.ts:22-25` cancels and removes; tests `user-data.test.ts:47`, `FE/src/app/user-data-rule.test.tsx:207`, `:216` | closed |
| T-04-51 | Spoofing | `/library` used to send a user elsewhere after the sign-in | low | mitigate | A closed list compared by equality: `FE/src/app/return-path.ts:6-15`, `:37`, used at `session-guards.tsx:102`; test `return-path.test.ts:41` | closed |
| T-04-52 | Elevation of privilege | a stored link that runs code in the app or in a later PDF or DOCX | high | mitigate | `DOM/Text/FormattedText.cs:117-126`, `DOM/Library/BulletRules.cs:15-37`; test `IT/Library/BulletTests.cs:313` | closed |
| T-04-53 | Information disclosure | a name, a contact or a bullet in a log entry | high | mitigate | The request log has no query and no body: `API/ApiRegistration.cs:156-163`; a refused enum text is not in the message: `API/Json/ExactStringEnumConverter.cs:68-73`; tests `IT/Library/LibrarySecretLogTests.cs:38`, `:77`, `:124`, `ExactStringEnumConverterTests.cs:60` | closed |
| T-04-54 | Denial of service | a body or a list that ends in an error of the server | medium | mitigate | `APP/Library/BulletService.cs:102-112`, body of 16 KiB at most `API/Protection/RequestBodyLimitMiddleware.cs:28-41`; tests `IT/Library/BulletTests.cs:219`, `:232`, `:259`, `:353`, `:392` | closed |
| T-04-55 | Information disclosure | "last role" answered for a role of another user | medium | mitigate | The item is looked up first: `DOM/Library/UserLibrary.cs:210-223`; test `IT/Library/RoleTests.cs:399` | closed |
| T-04-56 | Tampering | a save over a text that the user never saw | high | mitigate | `LIB/use-item-send.ts:90-99`, `:115`, `use-item-save.ts:417-440`; tests `conflict-block.test.tsx:110`, `:238`, `:274`, `:306`, `item-form-cases.tsx:243`, `:253` for every kind, `FE/e2e/library-two-tabs.spec.ts:155`, `:195`, `:396` | closed |
| T-04-57 | Information disclosure | a typed text that stays on the screen for the next person | high | mitigate | `FE/src/app/session-guards.tsx:52-62`, `LIB/library-screen.tsx:185-197`, `:283`, `use-leaving-guard.ts:18-23`, `form-place.tsx:79-86`; tests `use-leaving-guard.test.tsx:253`, `:265`, `:306`, `FE/src/app/user-data-rule.test.tsx:190`, `FE/e2e/library-two-tabs.spec.ts:512`, `:542` | closed |
| T-04-58 | Tampering | a name that is read as markup or as a placeholder | medium | mitigate | Names are React text and never a key; tests `LIB/profile-part.test.tsx:405`, `job-card.test.tsx:160` | closed |
| T-04-59 | Elevation of privilege | a stored contact address that runs code when it is pressed | high | mitigate | `LIB/contact-kinds.ts:57-65` with `isSafeWebLink` (`FT/safe-link.ts:25`); tests `LIB/contact-kinds.test.ts:22`, `contacts-part.test.tsx:148` | closed |
| T-04-60 | Information disclosure | the library of the first user in the browser of the second | high | mitigate | The controls of T-04-49 and T-04-50; tests `FE/e2e/library-isolation.spec.ts:67`, `:97` | closed |
| T-04-61 | Information disclosure | the opened site learns the page it came from or can reach it | low | mitigate | `LIB/contact-item.tsx:59` uses `TextLink` with `newTab`, `FE/src/shared/ui/text-link.tsx:24`; tests `text-link.test.tsx:38`, `LIB/contacts-part.test.tsx:131` | closed |
| T-04-62 | Elevation of privilege | a stored link that runs code when a bullet is shown or edited | high | mitigate | `FT/run-document.ts:7`, `formatted-text.tsx:33`; tests `run-document.test.ts:28`, `LIB/bullets-list.test.tsx:36`, `bullet-form.test.tsx:301` | closed |
| T-04-63 | Tampering | a bullet whose markup or placeholder is read as code | medium | mitigate | Runs are mapped as data; tests `LIB/library-runs.test.ts:16`, `FT/canonical-runs.test.ts:79`, `bare-editor.test.tsx:92`, `FE/e2e/library-bullets.spec.ts:148`, `IT/Library/BulletTests.cs:110` | closed |
| T-04-64 | Elevation of privilege | a paste that brings markup or a link that runs code | high | mitigate | The control of T-04-07 in the form of a bullet; test `FE/e2e/library-bullets.spec.ts:117` | closed |
| T-04-65 | Tampering | a form of the first account saved into the second | high | mitigate | The control of T-04-29; tests `FE/e2e/library-two-tabs.spec.ts:453`, `library-profile.spec.ts:122`, `LIB/profile-part.test.tsx:456` | closed |
| T-04-66 | Information disclosure | a typed text that waits for the next person after the end of a session | medium | mitigate | `FE/src/app/session-guards.tsx:57-61` takes the page away; settled calls leave the cache at once (`FE/src/api/sent-once.ts`); test `FE/e2e/library-two-tabs.spec.ts:512` | closed |
| T-04-67 | Information disclosure | a later table without an owner, because a document left the step out | medium | mitigate | `src/backend/docs/user-data.md:23-46` has the steps for a table and names `OwnedModelTests` (`:43`); `:94-111` has those for a route and names `WrongUserTests` and `ChangeLogRouteTests` (`:107`). Both checks exist (T-04-26, T-04-41). Plan 21 edits this page: second look after its merge | closed |
| T-04-68 | Denial of service | one account whose changes lock every other account out | high | mitigate | Counted by account id, after the session is known: `API/Protection/LibraryChangeCount.cs:43-46`, `API/Library/LibraryEndpoints.cs:29`, `:47`, `API/ApiRegistration.cs:127-130`; tests `IT/Protection/LibraryChangeLimitTests.cs:149`, `:170` | closed |
| T-04-69 | Tampering | a setting that switches the limit off | medium | mitigate | `API/Protection/RateLimitOptionsValidator.cs:45-48`, `:67-78`, checked at start `API/ApiRegistration.cs:205-206`; tests `IT/Protection/LibraryChangeLimitTests.cs:43`, `:65` | closed |
| T-04-70 | Information disclosure | a later route under `/api/` that asks for no session by mistake | high | mitigate | `API/Library/LibraryEndpoints.cs:29`; tests `IT/Protection/WrongUserTests.cs:69`, `:93`, `:110`, `:245` | closed |
| T-04-71 | Information disclosure | a route that checks one of its ids and not the other | high | mitigate | `IT/Protection/WrongUserTests.cs:273` makes one call for each id with the others right, and one with all; `:164` compares the named ids with the published contract (`ContractIds.cs`) | closed |
| T-04-72 | Information disclosure | a typed text that stays on the page of another account after a 404 | high | mitigate | The session is asked before the page says anything: `LIB/use-item-send.ts:100-104`, `:118-119`, `library-screen.tsx:183-197`; tests `use-item-save.test.tsx:370`, `item-form-cases.tsx:175` for every kind, `FE/e2e/library-two-tabs.spec.ts:453` | closed |
| T-04-SC | Tampering | package installs of the 24 plans | high | mitigate | One plan added packages, see the table below | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

### T-04-SC by plan

| Plan | Declared mitigation | Evidence | Status |
|------|---------------------|----------|--------|
| 01 | No package | The six backend lock files changed in `06f70f7` only. They gain the new project `Domain` and the three analyzers that every project has; `BE/Directory.Packages.props` did not change | closed |
| 04 | Eight packages from the audit table, exact pins, no install script, frozen install | `FE/package.json:40-47`, eight pins at `3.35.1`, added in `1f571c5`; audit table `PH/04-RESEARCH.md:250-257`; a build script without a decision stops an install (`FE/pnpm-workspace.yaml:6-11`, unchanged); `.github/actions/setup-frontend/action.yml:22`. The audit tool marked all eight as new releases and the run approved them; row 95 of `.planning/QUESTIONS.md` asks the owner | closed |
| 02, 03, 05 to 20, 22 to 24 | No package | No commit of these plans, and none of the review fixes, changes a package file or a lock file | closed |
| 21 | No package | Not merged in the tree read. Confirm at the merge that no package file changes | closed for this tree, second look due |

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| R-04-01 | T-04-33 | A caller can leave out every check that the browser makes. The server checks each value again and is the only guard; the checks of the browser only help the user (`PH/04-11-PLAN.md:217`). Low severity | The threat register of plan 04-11 (autonomous run); the owner has not signed it off | 2027-01-01 |

*Accepted risks do not resurface in future audit runs.*

---

## Unregistered Flags

None of the 23 summaries has a section "Threat Flags"; the summary of plan 02 only confirms its own threats. The list
below comes from the audit itself. None is high, and none counts toward `threats_open`.

| ID | Finding | Where | Suggested severity | State |
|----|---------|-------|--------------------|-------|
| U-04-01 | The limit of changes counts requests and not volume. An order records every item that moved with its whole state, so reversing a list of 200 large bullets writes about 1.6 MB for one call, and one account can write about 1 GB in ten minutes (calculated in the review of the routes, not measured) | `DOM/Library/LibraryList.cs:118-132`, `DAL/ChangeLog/ChangeCapture.cs:131-152`, `API/Protection/LibraryChangeCount.cs:35-46` | medium | Known and left: `PH/04-CONTEXT.md:88` gives the bound to Phase 16; row 93 of `.planning/QUESTIONS.md`. It has to exist before the first deployment |
| U-04-02 | An open tab goes on showing the whole library after the user signed out in another tab, until that tab sends a request. The session and the library are not asked again when a tab gets focus, and no tab tells another one. On a shared computer the next person can read it. The rule on user data works as soon as the tab asks anything | `FE/src/api/session-query.ts:28`, `library-query.ts:31`; `FE/e2e/library-isolation.spec.ts:97` proves the drop only after an action | medium | Fixed after the audit: the session is asked again each time the browser shows the tab (`FE/src/api/session-query.ts`, `refetchOnWindowFocus`); four tests "shown again" in `FE/src/app/session-at-opening.test.tsx`. Two windows side by side stay a known limit |
| U-04-03 | A session that a password reset ended can read and change the library until its next stamp check, at most five minutes. R-02-06 accepted this window when a session gave access to no user content | `API/Session/SessionCookieEvents.cs:50-67`, `:91-95`, `HOST/appsettings.json:19` | low | Open; row 101 of `.planning/QUESTIONS.md` asks the owner |
| U-04-04 | `GET /api/library` has no limit, and each change loads the whole library, up to 2,000 items | `API/Library/LibraryEndpoints.cs:29-54`; `IT/Protection/LibraryChangeLimitTests.cs:194` pins it | low | Decided in `PH/04-CONTEXT.md:87`; look at it again with real load before the first deployment |
| U-04-05 | Two ways around the isolation that the build does not refuse: a connection that DAL makes by hand with the SQLite library, and a call of `SetOwner` outside `OwnedContexts`. No product code does either | `DAL/Persistence/ResumeDbContext.cs:79`, `OwnedContexts.cs:37`; `BE/build/BannedSymbols.txt:57-60` | low | Informational; a ban or an architecture test would close it |
| U-04-06 | Invisible signs and signs that turn the direction of a text are allowed in names and link texts, so a text can look different from what it holds | `DOM/Text/SingleLineText.cs:48-72` | low | Decided in `PH/04-CONTEXT.md:71`; look at it again with the PDF and DOCX outputs |
| U-04-07 | The database file now holds contacts, work history and every earlier or deleted wording in plain text. It leaves only with the account, and no route deletes an account before Phase 20. It makes U-02-02 and the open points on storage at rest weigh more | `DAL/ChangeLog/ChangeEntry.cs:10`; `FE/src/shared/i18n/locales/en/legal.json:18` says so to the user | low | Open; settle with the first deployment (Phase 33) |
| U-04-08 | The log test does not look for the texts of `start` and `end` of a role | `IT/Library/LibrarySecretLogTests.cs:188` | low | Informational; the class gives the reason |

---

## Notes from the audit

- **What waits for plan 21.** T-04-67 and the row of plan 21 in the table of T-04-SC. The steps that T-04-67 asks for
  are in `user-data.md` already; plan 21 adds one list for a new kind of item. Check after its merge that the page
  still names `OwnedModelTests` and `WrongUserTests` and that no package file changed.
- **Separation of users.** Every query of an owned table has the filter, every save has the check, and the keys hold
  the owner. A context without an owner finds nothing and saves no owned row. No product code lifts the filter, runs
  raw SQL or opens a raw connection. The eight bulk writes touch the tables of accounts and of the e-mail queue only.
- **Foreign, deleted and unknown ids.** All three take one path: the item is looked for in the loaded library of the
  caller and is not there. `WrongUserTests` compares the whole answers, without the trace id, for each id of each route
  (`IT/Protection/WrongUserTests.cs:297`, `:476`). All eighteen routes are in the walk.
- **The change log.** It stores every field of an item before and after a change. No route and no other product code
  reads it. The deletion of the account removes it, as `OwnedContextTests` counts; the product has no route for that
  deletion yet.
- **Links.** The server and the page have the same rules: `http` and `https` with a host and no user name, and
  `mailto` for exactly one person (`DOM/Text/LinkAddress.cs:104-131`, `FT/safe-link.ts:9`, `:30`). The page checks a
  stored address again each time it draws or edits it.
- **The browser.** The app stores no user data in the storage of the browser. A page behind the sign-in asks for the
  session each time it opens and shows nothing before the answer (`FE/src/app/session-guards.tsx:77-86`).
- **Controls that a review fix replaced.** The bans of the isolation have a list of their own for all production
  projects, where the plan named the list of the layers. A save is tried again only when another save beat it. The
  counter of a library cannot be changed by hand. Text that is typed during a save stays in the form.
- **Not proved by reading.** No suite was run, so each row says that a test exists and what it checks, not that it
  passes. The release age of the packages is seen only in the versions of the lock file. The numbers of U-04-01 are
  calculated.

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2027-01-01 | 73 | 73 | 0 (T-04-67 and the row of plan 21 in T-04-SC need a second look after its merge) | Phase security audit (ASVS level 1, block on high), tree `a7fb6b5` |

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2027-01-01
