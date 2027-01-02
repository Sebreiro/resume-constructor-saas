---
phase: "05"
slug: "library-sections"
status: verified
verdict: SECURED
threats_total: 65
threats_closed: 65
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: "2027-01-02"
---

# Phase 05 — Security

> Per-phase security contract: threat register, accepted risks, and audit trail.

The register holds 64 numbered threats (T-05-01 to T-05-63, and T-05-37a, because plans 13 and 23 both use the number
37) and T-05-SC, the supply chain threat that each of the 23 plans states for itself. T-05-SC counts as one threat; its
rows are listed in their own table. 62 threats have the disposition mitigate (T-05-SC among them), 3 accept, none
transfer. 33 are high, 28 medium, 4 low, and every one is closed. Evidence was read in the code at ASVS level 1: the
control and its proof exist at the cited place. No test suite was run by the audit. The tree read is the branch
`feature/05-library-sections` at commit `c73f7ce`, with the fixes of the three code reviews in it. Where a fix replaced
the control that a plan named, the row cites the control that is there now. A change of the integration tests was still
on its way when the audit ran, so line numbers under `IT/` can move.

Path prefixes: `BE/` is `src/backend/resume-constructor-core/`, `API/` is `BE/ResumeConstructor.Core.API/`, `APIA/`
is `BE/ResumeConstructor.Core.API.Abstractions/`, `APP/` is `BE/ResumeConstructor.Core.Application/`, `DOM/` is
`BE/ResumeConstructor.Core.Domain/`, `DAL/` is `BE/ResumeConstructor.Core.DAL/`, `HOST/` is
`BE/ResumeConstructor.Core.CompositionRoot/`, `IT/` is `BE/ResumeConstructor.Core.IntegrationTests/`, `AT/` is
`BE/ResumeConstructor.Core.ArchitectureTests/`, `FE/` is `src/frontend/user-app/`, `LIB/` is
`FE/src/features/library/`, `FT/` is `FE/src/shared/formatted-text/`, `PH/` is `.planning/phases/05-library-sections/`.
A file name with no folder is in the folder of the file named before it in the same cell.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| browser → library routes | Thirty-six new changing routes, four for each of nine kinds | Session, ids, versions, values |
| request body → domain | Every text, date, level and address of a body is untrusted | Text of the user, link addresses |
| route → use case → library | The account id comes from the session, every other id from the caller | Ids of libraries, items and parents |
| parent → child | A skill stands in a group, an item of an own section in its section | Ids of parents |
| use case → stored rows and change log | Rows of all accounts and of all thirteen kinds share one table | States before and after each change |
| older database → new model | The migration changes a file that holds libraries, up and down | Rows of all accounts |
| database of a later build → this build | The file holds kinds this build may not know | Rows of all accounts |
| library answer → browser | The whole library of one account leaves the server in one answer | The whole library |
| stored text → screen and editor | Names and titles are headings, names of buttons and parts of questions | Text of the user |
| stored address → link on the page | A press opens another site | Address, opener, referrer |
| clipboard → editor | A page of another site is pasted into a text | HTML, links, scripts |
| address bar → page | The name after `#` can be anything | Text of anybody |
| one account → the next one in the same browser | Sign-out, end of a session, another sign-in, late answers | The library, typed text |
| request → log | Every request and every failure leaves log lines | Paths, codes, never content |
| visitor → stored consent | A sign-up records which text was accepted | Version names of the documents |
| documents → later code | A rule that no document names is broken by the next change | Rules for contributors |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation (evidence) | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-05-01 | Denial of service | a body that is too large | medium | mitigate | One bound of 24,576 bytes for every route, `API/Protection/RequestBodyLimitMiddleware.cs:41`, `:28-38`, `:50-63`; tests `IT/Protection/RequestBodyLimitTests.cs:34` (one byte more, with and without a length), `:64` | closed |
| T-05-02 | Tampering | an address with another scheme | high | mitigate | `DOM/Library/ValueReader.cs:118-136` with `DOM/Text/LinkAddress.cs:24-28`, `:80-102`: `http` and `https` with a host and no user name; tests `IT/Domain/TextRuleTests.cs:163`, `:181`, `:188` | closed |
| T-05-03 | Tampering | a text that passes one rule and not the other | medium | mitigate | One place for required and optional texts: `DOM/Library/TextRules.cs:15-29`, `ValueReader.cs:36-49`, `:196-214`; tests `IT/Domain/TextRuleTests.cs:66`, `:84`, `:109`, `:124`, `:133` | closed |
| T-05-04 | Information disclosure | a policy that does not name what is stored | medium | mitigate | `FE/src/shared/i18n/locales/en/legal.json:18` and `FE/src/shared/i18n/locales/es/legal.json:18` name every new kind; test `FE/src/features/legal/legal-screens.test.tsx:217` reads the facts of `:49` in both languages | closed |
| T-05-05 | Repudiation | consent to a text that changed | medium | mitigate | One new name, `2027-01-draft-2`: `HOST/appsettings.json:33`, `FE/src/shared/legal/document-versions.ts:9`; tests `IT/Account/SignUpRulesTests.cs:262`, `:281` (the old name is refused), `FE/tooling/document-versions.test.ts:23` | closed |
| T-05-06 | Tampering | markup in a translated text | low | accept | See R-05-01 | closed |
| T-05-07 | Spoofing | `libraryId` in the body of an add | high | mitigate | It is only compared: `APP/Library/LibraryChangeRunner.cs:92-95`, said at `APIA/Library/AddProjectRequestDto.cs:38-42`; tests `IT/Library/FlatKindUseCaseTests.cs:268`, `GroupedKindUseCaseTests.cs:226`, `IT/Protection/WrongUserTests.cs:277` | closed |
| T-05-08 | Information disclosure | members of the new answers | medium | mitigate | `API/Library/FlatItemResponses.cs:15-85`, `GroupedItemResponses.cs:16-65`: id, version, `createdAt` and the typed fields; tests `IT/Library/LibraryReadTests.cs:51`, `LibraryContractTests.cs:156` | closed |
| T-05-09 | Tampering | a child under a wrong parent | high | mitigate | The parent is looked for by id and kind in the library of the caller: `DOM/Library/UserLibrary.cs:112-121`, `LibraryList.cs:27-31`; tests `IT/Domain/UserLibraryTests.cs:628`, `:651`, `:670`, `:682`, `GroupedItemRuleTests.cs:270`, `IT/Library/GroupedKindUseCaseTests.cs:141` | closed |
| T-05-10 | Denial of service | a library without an end | medium | mitigate | 200 in a list and 2,000 in a library for every kind: `DOM/Library/LibraryLimits.cs:20`, `:23`, `LibraryList.cs:65-76`, `UserLibrary.cs:232-244`; tests `IT/Domain/UserLibraryTests.cs:716`, `:729`, `:741`, `:760`, `IT/Library/FlatKindUseCaseTests.cs:395`, `GroupedKindUseCaseTests.cs:372` | closed |
| T-05-11 | Repudiation | an action whose number changes | medium | mitigate | `DOM/Library/ChangeAction.cs:8-168`; tests `IT/Domain/UserLibraryTests.cs:73`, `:83` | closed |
| T-05-12 | Tampering | an edit over a change of another tab | medium | mitigate | The version goes with every edit: `LIB/use-item-send.ts:90-99`, `:115`; compared at `DOM/Library/UserLibrary.cs:158-169`; shared cases `LIB/item-form-cases.tsx:262`, `:272` | closed |
| T-05-13 | Information disclosure | a typed text on the page of another account | high | mitigate | The session is asked before the page says anything: `LIB/use-item-send.ts:100-104`, `library-screen.tsx:172-197`, `:286`; shared cases `item-form-cases.tsx:189`, `:203`, run for every form by `itemFormCases` (`:601`) | closed |
| T-05-14 | Tampering | the link of a project or a certification | high | mitigate | `DOM/Library/ProjectValues.cs:52`, `CertificationValues.cs:55` use the rule of T-05-02; tests `IT/Domain/FlatItemRuleTests.cs:300`, `IT/Library/ProjectTests.cs:99`, `CertificationTests.cs:83` | closed |
| T-05-15 | Elevation of privilege | a child under a parent of another account | high | mitigate | A child copies the account of its parent: `DOM/Library/Skill.cs:22-23`, `CustomItem.cs:34-35`; the database refuses another one: `DAL/Library/LibraryItemMapping.cs:43-47`; test `IT/Persistence/OwnedSaveTests.cs:258` | closed |
| T-05-16 | Denial of service | lengths and lists | medium | mitigate | `DOM/Library/LibraryLimits.cs:11-23`, `DOM/Text/FormattedText.cs` (2,000 signs, 80 runs); tests `IT/Domain/FlatItemRuleTests.cs:180`, `:332`, `GroupedItemRuleTests.cs:42`, `:78`, `:146`, `:494` | closed |
| T-05-17 | Tampering | a name with markup in a button or a question | medium | mitigate | Names are React text; shared case `LIB/section-cases.tsx:173`, run for every list | closed |
| T-05-18 | Tampering | a deletion or an order of something not seen | medium | mitigate | `LIB/use-item-delete.ts:75`, `use-item-order.ts:91-99`; `DOM/Library/UserLibrary.cs:180-200`, `:212-226`; shared cases `LIB/section-cases.tsx:188`, `:290` | closed |
| T-05-19 | Information disclosure | rows of the new kinds | high | mitigate | `DOM/Library/LibraryItem.cs:11` is owned, so the filter, the check on save and the keys hold: `DAL/Library/LibraryItemMapping.cs:22`, `:43-47`, `DAL/Persistence/OwnerFilter.cs`, `OwnerCheck.cs` (both unchanged); tests `IT/Persistence/OwnedContextTests.cs:39`, `:60`, `:168`, `:287`, `OwnedSaveTests.cs:258`, `OwnedModelTests.cs:32` | closed |
| T-05-20 | Repudiation | a change that leaves no record | high | mitigate | A writer for each of the thirteen kinds: `DAL/ChangeLog/StateWriters.cs:57-73`, `ChangeCapture.cs:33-54`; tests `IT/Library/ChangeLogTests.cs:279`, `:314`, `:383`, `:431` | closed |
| T-05-21 | Tampering | the migration of a filled database | high | mitigate | Up adds 26 nullable columns and nothing else: `DAL/Migrations/20270102010609_LibrarySections.cs:11-203`; down deletes the new kinds first, children before parents (`:213-220`); tests `IT/Persistence/MigrationChainTests.cs:43`, `:77`, `:95`, `:150` | closed |
| T-05-22 | Information disclosure | values in the log of the store | medium | mitigate | Nothing switches the logging of values on, and the store logs only the number of a try: `DAL/Library/LibraryStore.cs:65`, `DAL/Persistence/DalLog.cs:53`; tests `IT/Persistence/OwnedContextTests.cs:168`, `MigrationChainTests.cs:95`, `IT/Library/LibrarySecretLogTests.cs:38`, `:77` | closed |
| T-05-23 | Spoofing | the library id of an add | high | mitigate | Compared with the account of the session before an id is made: `APP/Library/LibraryChangeRunner.cs:92-97`; tests as for T-05-07 | closed |
| T-05-24 | Information disclosure | an answer that tells a foreign id from an unknown one | high | mitigate | Field errors first: `APP/Library/LibraryChangeRunner.cs:87-95`, `:132-135`, `:170-173`; then one answer: `API/Library/LibraryAnswers.cs:136-138`; tests `IT/Library/FlatKindUseCaseTests.cs:240`, `:268`, `:290`, `GroupedKindUseCaseTests.cs:141`, `:167`, `:192`, `IT/Protection/WrongUserTests.cs:277` | closed |
| T-05-25 | Information disclosure | values in the log of the use cases | medium | mitigate | No class of `APP/Library/` takes a logger; tests `IT/Library/FlatKindUseCaseTests.cs:508`, `GroupedKindUseCaseTests.cs:507` | closed |
| T-05-26 | Elevation of privilege | a stored address that runs code when it is pressed | high | mitigate | `LIB/web-link.tsx:72-80` with `FT/safe-link.ts:25-28`; new tab with `noopener noreferrer`: `FE/src/shared/ui/text-link.tsx:24`, `:48`; tests `LIB/web-link.test.tsx:43`, `:55` | closed |
| T-05-27 | Tampering | a paste that brings markup or a link that runs code | high | mitigate | Closed schema `FT/editor-schema.ts:23`, `:41-48`; only that module may import the editor: `FE/eslint.config.ts:109-113`; tests `FT/join-blocks.test.tsx:147`, `:167`, `:176`, `FE/e2e/library-bullets.spec.ts:117` | closed |
| T-05-28 | Tampering | checks in the browser that a caller leaves out | low | accept | See R-05-02 | closed |
| T-05-29 | Elevation of privilege | an add or an order under a parent | high | mitigate | `DOM/Library/UserLibrary.cs:116`, `:215-221`; tests `IT/Library/SkillTests.cs:123`, `CustomSectionTests.cs:221`, `GroupedKindUseCaseTests.cs:141`, `IT/Protection/WrongUserTests.cs:277` | closed |
| T-05-30 | Repudiation | children that stay after their parent | medium | mitigate | One change for the parent and its children: `DOM/Library/LibraryList.cs:99-108`; tests `IT/Library/GroupedKindUseCaseTests.cs:100`, `ChangeLogTests.cs:431`, `SkillTests.cs:110`, `CustomSectionTests.cs:208` | closed |
| T-05-31 | Information disclosure | a read that mixes two libraries | high | mitigate | `DAL/Library/LibraryStore.cs:35-44`, `:129-137`, `APP/Library/LibraryMapping.cs:19-58`; a foreign item throws: `DOM/Library/UserLibrary.cs:21-36`; tests `IT/Library/LibraryUseCaseStoreTests.cs:33`, `IT/Protection/WrongUserTests.cs:353` | closed |
| T-05-32 | Tampering | the name after `#` in the address | medium | mitigate | Only compared with the fixed ids: `LIB/use-section-address.ts:35`, `:168`, `:188`, `library-sections.ts:109-115`; tests `use-section-address.test.tsx:96`, `FE/e2e/library-section-links.spec.ts:184` | closed |
| T-05-33 | Information disclosure | an address that is followed again for the next account | high | mitigate | `LIB/use-section-address.ts:17-30`, `:183-193`; test `use-section-address.test.tsx:209` | closed |
| T-05-34 | Denial of service | typed text that is lost by a move | medium | mitigate | `LIB/use-leaving-guard.ts:23-26`; tests `use-leaving-guard.test.tsx:202`, `:223`, `:248`, `:283`, `FE/e2e/library-section-links.spec.ts:93`, `:155` | closed |
| T-05-35 | Information disclosure | `GET /api/library` | high | mitigate | The id comes from the session only: `API/Library/LibraryAnswers.cs:71`, `DAL/Library/LibraryStore.cs:35-44`; tests `IT/Protection/WrongUserTests.cs:322`, `:353`, where a second user gets nine empty new lists (`:390-394`) | closed |
| T-05-36 | Information disclosure | a member that is added to the answer | medium | mitigate | `API/Library/LibraryResponses.cs:22-36`; the whole JSON is compared: `IT/Library/LibraryReadTests.cs:28`, `:51` | closed |
| T-05-37 | Elevation of privilege | `KindRoutes`, a new way to declare routes | high | mitigate | It maps inside the group with session, header check and limit: `API/Library/KindRoutes.cs:55-65`, `LibraryEndpoints.cs:25-63`; tests `IT/Protection/WrongUserTests.cs:69`, `:110`, `LibraryChangeLimitTests.cs:348` | closed |
| T-05-37a | Information disclosure | `createdAt` of an item | low | accept | See R-05-03 | closed |
| T-05-38 | Information disclosure | twenty new routes of the flat kinds | high | mitigate | A row for each in `IT/Protection/RouteSamples.cs:294-384`; tests `WrongUserTests.cs:131`, `:143`, `:164`, `:277` compare answers and stored rows | closed |
| T-05-39 | Spoofing | a call without a session or from another site | high | mitigate | `API/Library/LibraryEndpoints.cs:29`, `API/Protection/RequestHeaderMiddleware.cs:35-61`; tests `IT/Protection/WrongUserTests.cs:110`, `RequestHeaderTests.cs:40` | closed |
| T-05-40 | Denial of service | many changes and large bodies | medium | mitigate | Limit per account `API/Library/LibraryEndpoints.cs:46-48`, body bound `API/Protection/RequestBodyLimitMiddleware.cs:41`; tests `IT/Protection/LibraryChangeLimitTests.cs:348`, `:381`; the greatest item passes: `IT/Library/ProjectTests.cs:110`, `EducationTests.cs:114`, `SummaryTests.cs:136` | closed |
| T-05-41 | Information disclosure | typed values of the flat kinds in a log | high | mitigate | The request log has no query and no body: `API/ApiRegistration.cs:156-163`; a refused level is not repeated: `API/Json/ExactStringEnumConverter.cs:68-73`; tests `IT/Library/LibrarySecretLogTests.cs:38`, `:77` with the steps `:606-773`; a route without a step fails (`:222-231`) | closed |
| T-05-42 | Repudiation | a route that records another action | medium | mitigate | `IT/Library/ChangeLogRouteTests.cs:50`, `:79`, `:96` expect the action of each route | closed |
| T-05-43 | Elevation of privilege | the sixteen routes of groups and own sections | high | mitigate | The control of T-05-29; rows `IT/Protection/RouteSamples.cs:385-446`; tests `WrongUserTests.cs:277`, `IT/Library/SkillTests.cs:123`, `CustomSectionTests.cs:221` | closed |
| T-05-44 | Information disclosure | typed values of groups and own sections in a log | high | mitigate | The controls of T-05-41; steps `IT/Library/LibrarySecretLogTests.cs:775-871`, orders `:352-395`, deletions `:957-990` | closed |
| T-05-45 | Denial of service | many small adds | medium | mitigate | The controls of T-05-10 and T-05-40; tests `IT/Domain/GroupedItemRuleTests.cs:494`, `UserLibraryTests.cs:760`, `IT/Protection/LibraryChangeLimitTests.cs:348` | closed |
| T-05-46 | Repudiation | the deletion of a parent in the change log | medium | mitigate | `DOM/Library/LibraryList.cs:99-108`; tests `IT/Library/ChangeLogRouteTests.cs:50`, `ChangeLogTests.cs:431` | closed |
| T-05-47 | Tampering | an answer that does not fit the contract | medium | mitigate | Each answer is checked by its schema: `FE/src/api/http-client.ts:64-81`, `:123`; tests `generated-mocks.test.ts:76`, `:80`, `library-mock-scenarios.test.ts:67`, `:97` | closed |
| T-05-48 | Information disclosure | a library of another account in the cache | high | mitigate | Every read has a key under the key of user data: `FE/src/api/library-query.ts:27`, `library-calls.ts:189-196`, `:217-244`, `library-call.ts:30-43`; dropped with its running requests by `user-data.ts:22-25`, `FE/src/app/user-data-rule.ts:40-52`; tests `user-data-rule.test.tsx:222`, `:231`, `:240`, `FE/src/api/user-data.test.ts:47`, `library-calls.test.tsx:172`, `:368`, `:388` | closed |
| T-05-49 | Tampering | a change that is sent twice | medium | mitigate | `FE/src/api/sent-once.ts:6`, used at `library-call.ts:74` by all 36 calls; tests `library-item-calls.test.tsx:375`, `:404` compare the sent requests | closed |
| T-05-50 | Denial of service | a page with 2,000 items | medium | mitigate | The bound of T-05-10; test `LIB/large-library.test.tsx:89` opens a form on 2,000 bullets and on 2,000 skills in less than 2 seconds (`:18`) | closed |
| T-05-51 | Information disclosure | the sections of another account | high | mitigate | The page is keyed by the id of the library: `LIB/library-screen.tsx:286`, `:172-197`; tests `library-screen.test.tsx:105`, `FE/e2e/library-isolation.spec.ts:102`, `:133` | closed |
| T-05-52 | Elevation of privilege | the links of a certification and of a summary | high | mitigate | `LIB/certification-view.tsx:43`, `FT/formatted-text.tsx:33`, `:74`; tests `LIB/certifications-section.test.tsx:144`, `summaries-section.test.tsx:186` | closed |
| T-05-53 | Tampering | label, name and issuer with markup | medium | mitigate | React text; tests `LIB/certifications-section.test.tsx:103`, `summaries-section.test.tsx:86`, `:186`, `languages-section.test.tsx:87`, `section-cases.tsx:173` | closed |
| T-05-54 | Information disclosure | a form of another account: summary, certification, language | high | mitigate | The controls of T-05-13 and T-05-23; shared cases called at `LIB/summaries-section.test.tsx:49`, `certifications-section.test.tsx:60`, `languages-section.test.tsx:41` | closed |
| T-05-55 | Elevation of privilege | the links of a project and of both texts | high | mitigate | `LIB/project-view.tsx:25` and the control of T-05-52; tests `projects-section.test.tsx:128`, `:147`, `education-section.test.tsx:345` | closed |
| T-05-56 | Tampering | a paste into details or a description | high | mitigate | The control of T-05-27 through `LIB/text-part.tsx`; tests `education-section.test.tsx:293`, `projects-section.test.tsx:240`, `text-part.test.tsx:234` | closed |
| T-05-57 | Information disclosure | a form of another account: project, education | high | mitigate | The controls of T-05-13 and T-05-23; shared cases called at `LIB/projects-section.test.tsx:64`, `education-section.test.tsx:58` | closed |
| T-05-58 | Tampering | a title that is read as markup or as a placeholder | medium | mitigate | React text and placeholders only; tests `LIB/own-sections-section.test.tsx:84`, `own-item-form.test.tsx:93`, `skills-section.test.tsx:79`, `skill-form.test.tsx:80`, `section-cases.tsx:173`, `use-item-delete.test.tsx:160` | closed |
| T-05-59 | Repudiation | many items deleted by one press | medium | mitigate | The question counts them: `LIB/skills-section.tsx:54-57`, `own-sections-section.tsx:52-55`; tests `skills-section.test.tsx:145`, `own-sections-section.test.tsx:192`; the log keeps every state: `IT/Library/ChangeLogTests.cs:431` | closed |
| T-05-60 | Information disclosure | a form of another account: groups, skills, own sections and their items | high | mitigate | The controls of T-05-13 and T-05-23; shared cases called at `LIB/skills-section.test.tsx:48`, `skill-form.test.tsx:36`, `own-sections-section.test.tsx:53`, `own-item-form.test.tsx:61`; two accounts in one browser: `FE/e2e/library-two-tabs.spec.ts:458` | closed |
| T-05-61 | Information disclosure | the sections of the user before | high | mitigate | The controls of T-05-48 and T-05-51; tests `FE/e2e/library-isolation.spec.ts:102`, `:133` watch every text of the page for a word of the first user in every section (`:72-86`) | closed |
| T-05-62 | Tampering | stored links as the browsers show them | medium | mitigate | `FE/e2e/library-sections.spec.ts:22`, `:322-332`, `:362` read address, `target` and `rel`, also after a reload; browsers in `FE/playwright.config.ts:120-129` | closed |
| T-05-63 | Repudiation | a rule that no document names | low | mitigate | `src/backend/docs/decisions/0010-library-kinds-parents-levels-and-dates.md`, linked at `src/backend/AGENTS.md:74`; tests `AT/Documentation/MarkdownLinkTests.cs:19`, `DecisionRecordTests.cs:21` | closed |
| T-05-SC | Tampering | package installs of the 23 plans | high | mitigate | No plan added a package, see the table below | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

### T-05-SC by plan

| Plan | Declared mitigation | Evidence | Status |
|------|---------------------|----------|--------|
| 01 to 23 | No package | The difference between `main` and `c73f7ce` holds no change of a package file, a lock file, a project file, a build file, the workspace file of the package manager or a workflow. So no package is new, none has another version, and the rule on the minimum age had nothing to check. The fixes of the three reviews are in that difference too | closed |

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| R-05-01 | T-05-06 | The texts of the app are plain strings that React escapes, and a name a user typed enters them only as a placeholder (`PH/05-02-PLAN.md:263`). Low severity | The threat register of plan 05-02 (autonomous run); the owner has not signed it off | 2027-01-02 |
| R-05-02 | T-05-28 | A caller can leave out every check that the browser makes. The server checks each value again and is the only guard (`PH/05-10-PLAN.md:284`). Low severity | The threat register of plan 05-10 (autonomous run); the owner has not signed it off | 2027-01-02 |
| R-05-03 | T-05-37a | The time an item was made is the owner's own data and reaches the owner only (`PH/05-13-PLAN.md:244`). Low severity | The threat register of plan 05-13 (autonomous run); the owner has not signed it off | 2027-01-02 |
| R-05-04 | none, review point IN-01 | The typed text of a request that runs stays in the memory of the page after a sign-out until the request ends, at most the time limit of a request. Nothing shows it, and it leaves at once then (`FE/src/api/sent-once.ts:6`, `PH/05-REVIEW-FRONTEND-ENGINE.md:87-92`). Low severity | The review of the web app (autonomous run); the owner has not signed it off | 2027-01-02 |

*Accepted risks do not resurface in future audit runs.*

---

## Unregistered Flags

None of the summaries has a section "Threat Flags". The list below comes from the audit itself. None is high, and none
counts toward `threats_open`. The findings U-04-01 and U-04-03 to U-04-07 of `04-SECURITY.md` still stand. U-04-01
weighs a little more now: a project can be greater than a bullet, so one order can write more into the change log.

| ID | Finding | Where | Suggested severity | State |
|----|---------|-------|--------------------|-------|
| U-05-01 | A build that finds a database of a later build applies nothing and says that it is not ready, but its library routes still read and write. Only the one who runs the product can keep requests away from it | `DAL/Persistence/DatabaseMigrator.cs:44-51`, `DatabaseStatusReader.cs:48-52` | low | Open; row 172 of `.planning/QUESTIONS.md` asks the owner about the readiness only. Settle it with the first deployment, where the readiness has to decide about traffic |
| U-05-02 | The log test does not look for dates and for the levels that the contract names. It continues U-04-08 | `IT/Library/LibrarySecretLogTests.cs:188`, `:288-298` | low | Informational; the class gives the reason. The controls of T-05-41 hold for these values too |
| U-05-03 | The way down of the migration deletes every item of the nine new kinds for good, and the change log gets no entry for it. Earlier entries stay | `DAL/Migrations/20270102010609_LibrarySections.cs:213-220` | low | Decided in the review of the backend: without it no build can read such a library. Only a person who runs the way down by hand gets there; make a copy of the file first |
| U-05-04 | `readStoredLibrary` asks whether the query of the page is still active, and not whether it is still the one in the cache, as `readPageLibrary` does | `FE/src/api/library-calls.ts:232`, `library-call.ts:38` | low | Informational, no way to use it was found: a sign-out cancels the read before it can write (T-05-48). The same comparison as in `readPageLibrary` would make it hold by itself |

---

## Notes from the audit

- **Separation of users.** The nine kinds are rows of the one table that has the filter, the check on save and the keys
  with the owner. The classes that do this did not change. All 36 new routes are in the walk with foreign, deleted and
  unknown ids. No product code lifts the filter, runs raw SQL or opens a raw connection; the eight bulk writes are
  those of Phase 4, on the tables of accounts and of the e-mail queue.
- **Late answers.** A library is read under two keys, and both start with the key of user data. When the session names
  nobody or another account, both are dropped and their running requests are cancelled. The two tests of the last fixes
  cover a page that was left (`FE/src/api/library-calls.test.tsx:368`) and data that was dropped during the read
  (`:388`).
- **Links.** The link of a project, a certification or a contact is `http` or `https` with a host and no user name. A
  link inside a text may also be `mailto` for one person. The server and the page have the same rules, and the page
  checks a stored address again each time it draws it. Every link to another site has `noopener noreferrer`.
- **Logs.** The log test sends an invented text in every member of every new body, accepted and refused, lets a save
  fail, and searches every entry of every level. A new route without such a step fails the test.
- **A database of a later build.** The start applies no migration to it, and the log line holds only the name of the
  migration. Tests: `IT/Persistence/DatabaseStartupTests.cs:129`, `IT/Health/HealthEndpointTests.cs:157`,
  `IT/ServiceStatus/ServiceStatusEndpointTests.cs:71`, `:170`. A build from before this phase does not have this check
  and cannot get it any more; the README says what to do.
- **Controls that a review fix replaced.** The way down deletes the new kinds before it drops their columns. The
  database status knows a migration that the build does not know. `readStoredLibrary` gives nothing to a page that was
  left.
- **Not proved by reading.** No suite was run, so each row says that a test exists and what it checks, not that it
  passes. The time of T-05-50 depends on the machine. That an older build fails for an account with a new kind is
  taken from the review, which did not run it either. A paste is tested on the shared field and in the form of a bullet.
  The new forms use that field (T-05-56), and no test pastes into one of them.

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2027-01-02 | 65 | 65 | 0 | Phase security audit (ASVS level 1, block on high), tree `c73f7ce` |

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2027-01-02
