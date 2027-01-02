# Phase 5: Library sections - Context

**Gathered:** 2027-01-01
**Status:** Ready for planning

<domain>
## Phase Boundary

This phase adds every other kind of content a resume needs to the library of Phase 4 (requirements LIB-05 to LIB-11).

- A user keeps several summaries and adds, edits and deletes each of them.
- A user keeps skills in groups they name, education entries, and spoken languages with a level.
- A user keeps projects and certifications.
- A user makes a custom section with a title of their own and adds items to it.
- A user reorders the items of every section. Every change is private to the user and is recorded, by the same rules as in Phase 4.

The phase adds kinds, fields, routes and parts of a page. It adds no new way to own, version, order, delete or record an item: those are the rules of Phase 4, and they hold for each new kind without an exception.

Not in this phase: resumes and the selection of items (Phase 6), the PDF (Phase 7), another wording for one resume (Phase 8), photo and personal fields (Phase 11), the language of a resume (Phase 12), the history screen and undo (Phase 16), content warnings (Phase 18), computed values in a text (Phase 19), the export (Phase 20), the AI review (Phase 21).

This file was written while Phase 4 was still being built (plans 01 to 17, 22 and 23 were done). Names of parts that plans 18, 19, 20, 21 and 24 of Phase 4 build are taken from those plans. Check them against the code before planning.

The owner answers no question during this run. The run settled every grey area below by itself. A point that is hard to reverse, or that only the owner can give or confirm, is also listed in `.planning/QUESTIONS.md`.

</domain>

<decisions>
## Implementation Decisions

### Kinds, parents and what a resume can tick
- Every new kind is a kind of item in the one table `library_item`, as a job or a bullet is. Each item has its own id, version, position, language column and deletion mark, and its own typed columns named after the kind. There is no second table for items and no JSON column for fields. — **Reversibility:** costly — resumes, rewordings, the change log and the export all point at these rows.
- There are nine new kinds with pinned numbers, which are only added and never changed: Summary 5, SkillGroup 6, Skill 7, Education 8, SpokenLanguage 9, Project 10, Certification 11, CustomSection 12, CustomItem 13. `ChangedItemKind` has the same numbers. `ChangeAction` follows the rule of Phase 4: kind times ten, plus 0 for added, 1 for edited, 2 for deleted, 3 for reordered, so 50 to 133. — **Reversibility:** costly — the numbers are stored in every item row and in every entry of the change log.
- Only two new kinds have a parent: a skill stands under a skill group, and a custom item stands under a custom section. All other new kinds stand directly in the library. — **Reversibility:** costly — the parent is stored in each row and is part of the routes and of what a resume points at.
- Each single skill is an item of its own, not a word in a text of its group. So a resume can show one skill and leave out another, which Phase 6 needs. (run default, see QUESTIONS.md) — **Reversibility:** costly — a text of a group could not be split into items later without guessing, and items hold the ids a resume points at.
- A skill always stands in a group. A user who wants no groups makes one group. There is no list of loose skills beside the groups.
- A skill group and a custom section may be empty. Their last child can be deleted, so there is no rule like 'a job keeps one role' and no new problem code. A resume later shows nothing for an empty one.
- The deletion of a group or of a custom section deletes its children in the same change set, as the deletion of a job does.
- A user can have several custom sections. Each is an item with a title, and its id is the name of that section in a resume later. (run default, see QUESTIONS.md) — **Reversibility:** costly — a resume's order of sections will hold these ids.
- An item does not move to another parent in this phase, as a bullet does not move to another role. The user deletes it and adds it again.
- Every item of every kind, parents and children apart, can be ticked by a resume later, because each has its own id. How a tick of a parent acts on its children, and how many summaries one resume shows, is decided in Phase 6.
- Nothing has to be unique. The same skill, language or title twice is accepted, because a user may keep two forms of one thing for two resumes.
- The bounds of Phase 4 stay and now cover all kinds: 200 items in one list, 2,000 items in one library.
- The order inside each list is the user's own, and a new item goes to the end. The order of the sections on the library page is fixed. The order of sections in a resume belongs to the resume (Phase 6).
- The phase has one migration. It only adds nullable columns to `library_item`. It changes no key and no existing column, because SQLite would have to build the table again.

### Fields, levels, dates and formatted text
- A summary has a text (required, formatted) and a label (optional, up to 200 characters). The label is for the user only, to tell several summaries apart; no resume prints it, and the form says so. (run default, see QUESTIONS.md)
- A skill group has a name (required, up to 200). A skill has a name (required, up to 200). A skill has no level and no rating: a bar or a star says nothing to a reader and is lost when a program reads the resume.
- An education entry has a qualification (required, up to 200), an institution (required, up to 200), a location (optional, up to 200), a start and an end (both optional) and a text (optional, formatted). A grade, a thesis or an honour goes into the text. (run default, see QUESTIONS.md)
- A spoken language has a name (required, up to 200) and a level (required). The name is free text and no language code, because the library is written in one language in v1 and the name is printed as it was typed. (run default, see QUESTIONS.md) — **Reversibility:** costly — names in free text cannot be turned into codes without guessing.
- The level of a spoken language is one of seven steps with pinned numbers: A1 1, A2 2, B1 3, B2 4, C1 5, C2 6, Native 7. The contract enum has `Unknown` as 0, which is refused. (run default, see QUESTIONS.md) — **Reversibility:** costly — each step can be turned into a word of any market later, but a word such as 'fluent' cannot be turned back into a step.
- The form shows each level as a word with its code, such as 'Advanced (C1)', in the language of the screens. What a resume prints, the word or the code, is settled in Phases 7, 11 and 12. No printed form is stored.
- A project has a name (required, up to 200), a link (optional), a start and an end (both optional) and a text (optional, formatted). The link follows the rule of a contact link: a web address of at most 1,000 characters.
- A project has no bullets in this phase. A bullet can get a project as its parent later, because the parent is a plain item id; no stored row changes then. (run default, see QUESTIONS.md)
- A certification has a name (required, up to 200), an issuer (optional, up to 200), the date it was issued (optional), the date it expires (optional) and a link (optional, the same rule as a project). An expiry before the issue date is refused. There is no field for a credential number; the link shows the proof. (run default, see QUESTIONS.md)
- A custom section has a title (required, up to 200). A custom item has a title (required, up to 200), a subtitle (optional, up to 200, for an organisation or a place), a start and an end (both optional) and a text (optional, formatted). This one form serves volunteering, awards, publications, courses and anything else. (run default, see QUESTIONS.md) — **Reversibility:** costly — entries typed into general fields do not sort themselves into special kinds later.
- Every date is the `PartialDate` of Phase 4: a year, with a month when the user knows it, from 1900 to 2100. A date in the future is accepted, such as an expected graduation.
- For education, projects and custom items both dates may be missing. No date means no date is known. An end alone means 'finished then', such as a graduation year. A start alone means 'still going on', as for a role. An end before the start is refused, by the same rule as for a role. (run default, see QUESTIONS.md) — **Reversibility:** costly — what a missing end means is stored nowhere else, and resumes, the PDF and the date checks all read it this way.
- The form makes that meaning visible. It has a box such as 'I study here now' or 'I still work on it'. When a start is given, no end is given and the box is not ticked, the form asks for one of the two. The server accepts a start without an end and stores no flag.
- Summaries, education, projects and custom items use the formatted text of Phase 4 without a change: the same runs, one paragraph, bold and links, the same bounds (2,000 characters, 80 runs, 4,000 with the link addresses), the same one canonical form, the same column form, the same field. (run default, see QUESTIONS.md) — **Reversibility:** costly — a second form of text would have to be carried by the display, the editor, the PDF, the rewording, the comparison and the export.
- An optional text is missing when its runs are left out, empty or only white space. It is stored as null, never as an empty list, so there is one form of 'no text'.
- The bound of a request body rises from 16,384 to 24,576 bytes. The greatest text with a name and a link, in signs that take three bytes, is about 18,500 bytes and would be refused today. The number changes openly in the code, in both docs that name it (`src/backend/docs/code-architecture.md`, 'Request protection', and `ResumeConstructor.Core.API/docs/README.md`) and in its test, and a new test sends the greatest allowed item of each kind. (run default, see QUESTIONS.md)

### Routes and contract
- `GET /api/library` stays the one read and answers the whole library. It gains the lists `summaries`, `education`, `skillGroups` (each with `skills`), `spokenLanguages`, `projects`, `certifications` and `customSections` (each with `items`), each in the user's order and never null. — **Reversibility:** costly — every later screen and the resolver of Phase 6 read this answer.
- Each new kind has the four routes of a Phase 4 kind: add, edit, delete with the version in the query, and order. That is 36 routes. — **Reversibility:** costly — the routes are in the published contract and in the generated client.
- The addresses of the root kinds are `/api/library/summaries`, `/education`, `/skill-groups`, `/spoken-languages`, `/projects`, `/certifications` and `/custom-sections`, each with `/{id}` and `/order`. The id has a name of its own in the address, such as `{projectId}`, because the wrong-user test finds ids by name.
- The children are added and ordered under their parent and edited by their own id: `/skill-groups/{skillGroupId}/skills` and `/skills/{skillId}`, `/custom-sections/{customSectionId}/items` and `/custom-items/{customItemId}`.
- An add of a root kind carries `libraryId` in the body, as the add of a job does, so a page of another account is refused.
- The rules of answers stay as they are: 404 for what does not exist or is not the user's, 409 for an older version and for an order that does not match, the same save that changes nothing stores nothing, the same limit on changes in a time. There is no new problem code.
- Every answer of an item of any kind, the four kinds of Phase 4 too, has `createdAt`, the moment the server made it. Phase 6 needs it to mark an item as new in an older resume. It is added here, in plan 13, so that the exact answers and the client change once. (added while the phase was built) — **Reversibility:** costly — it is a field of the published contract; adding it breaks no reader.
- The names of the fields in a body are the plain names, such as `name`, `level`, `issued` and `expires`. A text is `runs`, and its errors stand at `runs` and `runs.link`, as for a bullet. The existing field codes are enough; a level that is missing gets the code `Invalid`. A word that is no level is refused by the JSON contract with 400 and no code, as an unknown type of a contact is (corrected while plan 03 was built).

### The library page with many sections
- The library stays one page, `/library`, with every section open. There are no tabs, no folded parts and no page per section. A user can search the page with the browser, and an item that another item points at is always there. (run default, see QUESTIONS.md)
- Below the title stands a list of links to the sections, as a navigation landmark with its own name. Each section has a stable address on the page, such as `/library#skills`. A link moves the view and the focus to the heading of that section. Phases 6 and 18 can link to a section the same way.
- A link to a section does not leave the page, so an open form with changes stays open and the guard against leaving does not ask.
- The sections stand in this fixed order: profile with contacts, summaries, work experience, education, skills, languages, projects, certifications, the user's own sections. It is the common order of a resume for a person with work experience. (run default, see QUESTIONS.md)
- An empty section shows its heading, one sentence that says what belongs there, and its add button. It is not hidden, so the user sees what the library can hold.
- The flat kinds show one card with their items. Each skill group and each custom section is a card of its own with a heading of the third level, and its items stand inside it.
- Skills are added one at a time in a short form. After a save the focus goes back to 'Add a skill', so the next one needs one key press. Adding several skills from one pasted line is deferred. (run default, see QUESTIONS.md)
- One thing is open at a time on the whole page, as in Phase 4: one form or one delete question.
- The forms, refusals, moves and deletions of Phase 4 are used again and are not written a second time: the save with its conflict block, the form with its buttons, the move buttons, the delete question, the announcement region, the focus rules and the shared test cases of a form. Where a part knows its kinds by name, it is made general before the new sections are built.
- The seven sections share one list part that is told what differs: the texts, the form, the calls and how an item reads. Without it the duplication check fails on the second section.
- The delete question of a skill group and of a custom section names what goes with it and counts it, as the question of a job does.
- The error texts of fields are found by kind and field, not by the field alone. Today `title`, `start`, `end` and `description` already have the texts of a role or a job, and the new kinds use the same names.
- Some texts of Phase 4 name only a bullet, a job or a role, such as the hint under the text field and the answer 'the job or the role this belongs to is gone'. They become general texts or get one form per kind.
- The draft privacy policy names the new data: summaries, education, skills, languages, projects, certifications and the user's own sections. It gets a new version name in the backend setting, in the app and in the tests, in one change. Users are not asked to accept it again, as in Phase 4. (run default, see QUESTIONS.md)
- All texts of the screens are written in English and Spanish as drafts. (run default, see QUESTIONS.md)

### How the work splits into plans
- The work is cut so that plans of one wave share no file. Four things exist once and have one owner in each wave: the contract with the generated client, the migration, the translation files with the privacy text, and the fixed ports of the browser tests.
- Wave 1 has two plans: the domain (kinds, values, rules, bounds, a general add and edit) and all texts of the phase in both languages with the privacy version. The texts are written first because each language has one file that every section needs.
- Wave 2 has two plans: the data access (columns, mappings, state writers, the one migration, the filled library of the tests) and the foundation of the page (texts per kind, the general list part, the links to the sections, dates that may be missing), which is proved on the contacts that already exist.
- Wave 3 has two plans: the use cases and routes of the five flat kinds, with the whole read answer, the body bound, the contract and the generated client; and the field groups of all new forms with their checks, one file per kind, which need no client.
- Wave 4 has one plan: the use cases and routes of skill groups, skills, custom sections and custom items, with the contract and the generated client.
- Wave 5 has one plan: the calls and the mocks for all new routes, and an empty part per section that is already on the page. After it each section has files of its own.
- Wave 6 has four plans side by side, each in its own files: summaries and projects; education and certifications; languages and skills; custom sections. None of them runs the browser tests against the backend.
- Wave 7 has one plan with the browser tests of all success criteria on the real backend. Wave 8 has one plan for the docs and the decision record.
- The planner may join or split these plans. The rule about the four single owners stays.

### Corrected after the research
- The body bound stands in three docs, not two: `docs/architecture/decisions/0004-error-codes-and-request-protection.md` names it too. All three and the test change in one plan.
- The privacy version stands in more places than named below: the research lists all eight. They change in one plan. The new version is `2027-01-draft-2`.
- `src/shared/i18n/locales.test.ts` lists and counts every key of the library texts (131 become 249; Phase 4 added one key after its code review). It belongs to the plan of the texts.
- The plan that widens the library answer also gives the fixtures of `src/api/library-mock-scenarios.ts` their empty lists, or the app does not compile. The other mocks stay with the plan of the calls.
- The field groups of wave 3 use plain request interfaces and a list of levels of their own; the plan of a section assigns them to the generated types.
- `LibraryOrderTests` gets a table of lists first, because the address of a list and its JSON name are no longer one word. The other walks only get rows.
- On the server `LibraryField` gets general names, not one value per kind. The app finds its error texts by kind and field, as decided.
- The page moves view and focus itself on the first load of an address with a section, because the router looks for the section before the library is there.
- The card with a list inside (group with skills, section with items) belongs to the foundation of the page in wave 2, because two plans of wave 6 need it. Dates of a role move to the shared date fields and keep their own texts.
- If the plan of the five flat kinds gets too large, it is cut by layer: all use cases first, the routes after.
- A page with 2,000 items gets one guard test: a form is open within 2 seconds. The foundation also builds the new order of a list only on the press, and the text of a move only when there is one. No paging, no folding, no virtual list.
- Component tests of parallel plans run on ports of their own (`COMPONENT_PORT`), so no plan of wave 6 waits for another.

### Decided autonomously
- [Kinds, parents and what a resume can tick] Q: "How does the domain class take nine more kinds when it has 17 of the 20 methods a type may have?" → Selected: "One general add and one general edit that take the values of a kind, and the existing kinds move to it" — why cheap to undo: it is internal code behind the use cases, and no stored data or route depends on it
- [Kinds, parents and what a resume can tick] Q: "How are the use cases and endpoints cut?" → Selected: "One use-case class and one endpoint class per kind, as in Phase 4; a parent and its child have one each" — why cheap to undo: classes can be joined or split without a change of a route
- [Kinds, parents and what a resume can tick] Q: "How are the columns named?" → Selected: "By the kind and the field, as in Phase 4, with no column shared by two kinds" — why cheap to undo: a migration renames a column, and no code outside the mapping knows the name
- [Fields, levels, dates and formatted text] Q: "How is the state of a new kind written to the change log?" → Selected: "One state writer per kind with the format number of Phase 4, and every stored field is in it" — why cheap to undo: a later format number can change the form, and old entries keep theirs
- [Fields, levels, dates and formatted text] Q: "Which check compares the two dates?" → Selected: "The check of a role is moved to one shared place and used for roles, education, projects, custom items and the two dates of a certification" — why cheap to undo: it is one function with its own tests
- [Fields, levels, dates and formatted text] Q: "How does the user pick a language level?" → Selected: "A plain select of the browser with seven options and no option chosen at first" — why cheap to undo: it is one field of one form
- [Fields, levels, dates and formatted text] Q: "Does the app suggest names of languages?" → Selected: "No, a plain text field" — why cheap to undo: suggestions can be added to the same field later
- [Routes and contract] Q: "Is the contract changed once or in steps?" → Selected: "In two steps, flat kinds first and then the kinds with children, so a fault of the shape is found on the simple kinds" — why cheap to undo: it is only the order of the work
- [Routes and contract] Q: "How do the walks over all routes learn the new routes?" → Selected: "One row per route in the sample table of Phase 4; a route without a row already fails a test" — why cheap to undo: it is test data
- [The library page with many sections] Q: "When are the texts written?" → Selected: "All of them in the first wave, by one plan" — why cheap to undo: a text can be changed in any later plan that owns the file
- [The library page with many sections] Q: "Where do the files of a section live?" → Selected: "In `src/features/library`, one part file, one form file and one style file per section; the researcher says whether folders are needed" — why cheap to undo: files move without a change of behaviour
- [The library page with many sections] Q: "How are the links to the sections shown on a narrow screen?" → Selected: "They wrap onto several lines and are not fixed to the top" — why cheap to undo: it is a style
- [The library page with many sections] Q: "Is a summary shown in full in the list?" → Selected: "Yes, with its label above it when it has one" — why cheap to undo: it is the display of one item
- [How the work splits into plans] Q: "Which decision record is written?" → Selected: "A new backend record 0010 for the kinds, their parents, the levels and the dates; 0009 stays as it is" — why cheap to undo: a record can be replaced by a later one
- [How the work splits into plans] Q: "Which proof belongs to which success criterion?" → Selected: "For 1 to 4 a browser test on the real backend that adds, edits, moves and deletes in the section and reads it again after a reload; for 5 the wrong-user test, the change log test and the order test over every new route and list" — why cheap to undo: tests can be added or moved at any time

### Claude's Discretion
- The names of classes, files, columns and translation keys, within the rules of the repository docs.
- The form of the general list part and of the general add and edit, as long as no kind has a copy of the shared logic.
- The exact sentences for empty sections, hints, boxes and delete questions, as drafts in both languages.
- The ids of the sections in the address, as long as they are English, short and stable.
- Spacing, card borders and the look of the links, within the design of Phases 2 and 4.
- The number of plans and waves, as long as the four single owners are kept.

</decisions>

<code_context>
## Existing Code Insights

### Reusable Assets
- `ResumeConstructor.Core.Domain/Library/`: `LibraryItem`, `LibraryList` (room, find, order, delete with children), `UserLibrary`, `ValueReader` (required, optional and date values), `FormattedText`, `LinkAddress`, `LibraryLimits`, and `PartialDate` in `Dates/` beside it. Each new kind is built from these.
- `RoleValues` holds the check of two dates, `BulletRules` the check of a formatted text, `ContactValues` the check of a link. The first two are tied to one kind and become shared.
- `LibraryChangeRunner` runs a change with the version check, the save and the repeated try. `LibraryAnswers` turns a result into an answer. A new kind writes neither.
- Tests: `LibraryFiller` fills a library of every kind, `LibraryCalls` sends the calls, `RouteSamples` has one row per route. `WrongUserTests`, `ChangeLogRouteTests` and the limit tests walk those rows.
- App, in `src/features/library/`: `use-item-save.ts`, `item-form.tsx`, `use-open-part.ts`, `use-library-focus.ts`, `use-leaving-guard.ts`, `announcement-region.tsx`, `role-fields.tsx` (dates, location), `partial-date.ts`, `library-field-checks.ts`.
- App, planned in Phase 4 and not yet built when this was written: `item-actions.tsx`, `use-item-order.ts`, `use-item-delete.ts`, `delete-question.tsx`, `move-problem.tsx`, the conflict block, and the shared form cases `item-form-cases.tsx`.
- `src/shared/formatted-text/`: the field takes its label from outside and is ready for other kinds. Only its hint text names a bullet.
- `src/backend/docs/user-data.md` lists the steps for a new kind.

### Established Patterns
- A stored enum has pinned numbers, and the contract enum starts with `Unknown` as 0.
- A type has at most 20 methods, 15 fields and 500 lines, a member body at most 60 lines. `UserLibrary` has 17 methods now, so two methods per kind do not fit.
- The change log stores the state of each touched item before and after. A test compares the state with every stored column, so a forgotten field fails.
- The duplication check of the app finds six equal lines, also in tests. Similar sections must share their code.
- A route without a row in `RouteSamples` fails, and an owned table or a kind without its parts fails.
- `contract/api.json` is committed, the client is made from it, and a check compares both with the code.
- The library is read again after each save. An open form keeps what was typed and the version it started with.

### Integration Points
- Enums and switches every kind touches: `LibraryItemKind`, `ChangedItemKind`, `ChangeAction`, `LibraryField`, `LibraryFieldPaths`, `LibraryItemMapping`, `StateWriters`, `LibraryRegistration`. They are the reason one plan does all kinds of one layer.
- Files every route touches: `LibraryDto`, `LibraryMapping`, `LibraryResponseDto`, `LibraryResponses`, `ApiRoutes`, `LibraryEndpoints`, `contract/api.json` and the generated client.
- Files every section of the page touches: `library-screen.tsx`, `use-library-focus.ts`, `library-texts.ts`, `src/api/library-calls.ts`, `src/api/library-mock-scenarios.ts`, `src/api/index.ts` and one `library.json` per language.
- `RequestBodyLimitMiddleware.MaxBodyBytes` with its two docs and `RequestBodyLimitTests`.
- The privacy version stands in `appsettings.json` (`Documents:PrivacyVersion`), in `src/shared/legal/document-versions.ts` and in the test accounts.
- Phase 6 points from a resume at any item by (`account_id`, `id`) and reads the lists of the library answer. Phase 7 prints every kind. Phase 8 rewords a summary by its id.

</code_context>

<specifics>
## Specific Ideas

- Tests while the phase is built: run only the tests of what changed, never the full suite. The full test suite runs once, at the end of the phase. After a fix, run again only the tests that failed.
- The phase is built and proved on a local run with no Docker, no container and no database server.
- Use "versions" (v1, v2), never "MVP", in every text. Repository docs name no AI tool or agent.
- Before planning, compare the names in this file with the code that plans 18, 19, 20, 21 and 24 of Phase 4 really left.
- A new kind is proved by the walks that already exist. A plan adds rows to them and does not write a second walk.
- The page is tried once with a full library of every kind, by keyboard only and at a width of 320 pixels.

</specifics>

<deferred>
## Deferred Ideas

- How many summaries one resume shows, what a tick of a group or a section does, and the order of sections in a resume: Phase 6.
- What a resume prints for a language level and for dates: Phases 7, 11 and 12.
- Another wording for texts other than a summary, a bullet, a role title and a job description: not in RES-03; a later version can add it.
- Bullets under a project.
- Adding several skills from one pasted line.
- Levels of skills, years of experience with a skill, and suggestions of skills or languages.
- Codes for spoken languages.
- A credential number of a certification.
- Kinds of their own for volunteering, awards, publications and courses (LIBX-01, v2). The custom section serves them until then.
- Moving an item to another group, section or parent.
- Drag and drop.
- History and undo: Phase 16. Warnings about dates and missing parts: Phase 18. Computed values in a text: Phase 19.
- Photo and personal fields: Phase 11.

</deferred>
- After the browser proofs of Phase 4: `AddItem` takes `ownerName` (a text), not `ownerNameId` as `04-19-SUMMARY.md` says. After its code review: a form stays open when a field was changed during the save, and an add then becomes an edit; that is a shared case every new kind passes. Waiting for the general form: finding IN-10 of `04-REVIEW-FRONTEND-LIBRARY.md` (a descriptor per kind, built before the kinds).
- The form parts after the last fixes of Phase 4: `open-form.tsx` draws every form, `form-place.tsx` keeps one host element per form, page types are in `library-page.ts`, sending in `use-item-send.ts`, the message in `use-form-voice.ts`. The steps in `04-19-SUMMARY.md` are older than that: the list in the app's `docs/README.md` and in `src/backend/docs/user-data.md` is the right one.
- Browser tests and time: done at the end of Phase 4. An e2e run builds the app and serves the build on port 5174, so a page load is fast and each new spec is cheap. Nothing is left to do for it in Phase 5; a spec names no source file of the dev server.
