# Phase 6: Resume selection - Context

**Gathered:** 2027-01-02
**Status:** Ready for planning

<domain>
## Phase Boundary

This phase adds the resume: a named selection from the library, and the one resolver that turns the library and the selection into what the resume shows (requirements RES-01, RES-02, RES-11 and RES-12).

- A user creates a resume, names it, renames it and deletes it. The library stays as it is.
- A user ticks the library items the resume shows, and orders the sections and the items inside a section for that resume only.
- A library item that is added later is marked as new in the resumes that exist already, and is not part of them until the user ticks it.
- The composer shows the resolved content of the resume. The browser builds it, at once after a tick or a move, and builds the same again after a reload or in another browser.
- The server stores the selection and resolves nothing.

The phase fixes the stored form of a resume and the form of the resolved resume. Nearly every later phase reads one of the two.

Not in this phase: the PDF and the rendered page (Phase 7), another wording for one resume (Phase 8), derived resumes, detach and copy (Phase 9), the market and the anonymized variant (Phase 11), the language of a resume (Phase 12), the settings of a template (Phase 13), releases (Phase 14), compare (Phase 15), the history screen and undo (Phase 16), job postings (Phase 17), warnings (Phase 18), fragments and computed values (Phase 19), the export (Phase 20), plan limits (Phase 27).

This file was written while Phase 5 was being built. Names of parts that Phase 5 builds are taken from its plans. Check them against the code before planning.

The owner answers no question during this run. The run settled every grey area below by itself. A point that is hard to reverse, or that only the owner can give or confirm, is also listed in `.planning/QUESTIONS.md`.

</domain>

<decisions>
## Implementation Decisions

### What a resume stores
- A resume stores statements about library items by their ids, and never a text, a date or a name of an item. What it shows is always computed from the library of this moment. So an edit in the library reaches every resume that shows the item. — **Reversibility:** one-way — copied texts drift apart, and nobody could tell later which copies were meant to be the same.
- The table `resume` has one row per resume: `account_id`, `id` (a version 7 `Guid` made by the server, never given again), `name`, `version`, `created_at` and `deleted_at`. Later phases add their single values to this row as columns that may be empty: the parent (9), the market and the anonymized variant (11), the language (12), the posting (17). In a derived resume an empty value will mean 'as the parent'. — **Reversibility:** costly — every later phase adds to this row, and its id is in addresses, releases and applications.
- The table `resume_item` has one row for each library item the resume says something about. It has an `id` of its own, `resume_id`, `item_id`, `is_shown` and `position`. A resume has at most one row per item, held by a unique index over owner, resume and item. An item without a row is an item the resume says nothing about. — **Reversibility:** costly — ticks, orders, rewordings, differences to a parent and the change log all hang on this row.
- A tick has three states: `is_shown` is true (the user put the item in), false (the user left it out), or empty (the resume has no word on it). In a resume without a parent, empty is not shown. In a derived resume of Phase 9, empty will mean 'as the parent', and true or false is an own difference. So a difference has the same form as a tick, and Phase 9 adds one column, `parent_id` on `resume`, and no new form. (run default, see QUESTIONS.md) — **Reversibility:** costly — with two states only, 'not ticked' and 'never decided' could not be told apart afterwards, and both the mark for a new item and a derived resume need the difference.
- An order is one whole number per row, `position`, which may be empty. A list (the items of one kind under one parent) has an order of its own in this resume when at least one of its rows has a position. A reorder writes a position for every item of the list, ticked or not. A row can have a position and no word on the tick. In Phase 9 the nearest resume in the chain with an order of its own gives the whole list its order. — **Reversibility:** costly — an order that is kept per pair of items or only for ticked items would have to be rebuilt for derived resumes.
- The order of the sections is stored in two places that count in one sequence: a fixed section has a row in `resume_section` (`id`, `resume_id`, the number of the section, `position`; unique per resume and section), and a custom section has its place in the `position` of its own `resume_item` row, because it is an item. So no column holds either a number or an id. The fixed sections have pinned numbers: summaries 1, work experience 2, education 3, skills 4, languages 5, projects 6, certifications 7. — **Reversibility:** costly — the numbers are stored, and the template settings of Phase 13 and every release read this order.
- The resume is the only owner of its section order. 'Section order' of CON-02 in Phase 13 is the same stored order, shown in another place, and a template stores no second one. (run default, see QUESTIONS.md) — **Reversibility:** costly — two stored orders would need a rule for which one wins.
- The name and the contacts form the head of the resume. It always comes first and has no place in the order. The profile is no item (Phase 4), so its name and location are always shown. Contacts are items: each is ticked and ordered like any other.
- The reference from `resume_item` to `library_item` is a real foreign key that carries the owner: (`account_id`, `item_id`) to (`account_id`, `id`), and (`account_id`, `resume_id`) to `resume` in the same way, both with `DeleteBehavior.NoAction`. Only the key to `account` cascades. So a resume can never name an item of another account, also when a filter was missed. — **Reversibility:** costly — keys and foreign keys of a filled table.
- 'New since the resume was made' is not stored. An item is new in a resume when the resume says nothing about its tick and the item was made after the resume, by `created_at` of both, which the server sets from one clock. — **Reversibility:** reversible — a stored moment 'looked at until' can be added as one column later.
- Each resume has its own counter of changes in a small table `resume_revision` with `account_id`, `resume_id` and `revision`, as `library` has for the library. It is on the list of tables the change log does not record. The number is not a column of `resume`, because the log would then record the resume at every tick.
- Bounds against misuse: 200 resumes that are not deleted in one account, refused with the code for a full list; a name is required, has up to 200 characters and need not be unique. They are technical bounds. The number of resumes in a plan comes in Phase 27. (run default, see QUESTIONS.md)

### What a resume shows: the rules of the resolver
- The resolver is one TypeScript module, `src/shared/resume/`, used through its `index.ts`. It is the only place that knows what a resume shows, in which order, what is new, and what a tick or a move changes. Nothing else in the app or on the server holds one of these rules. — **Reversibility:** costly — preview, PDF, rewordings, derived resumes, releases, compare, checks and proposals all read it.
- The module imports nothing from outside its own folder: no React, no translations, no api module, no library of others. It reads no clock, no random number and no browser object. It declares its input types itself; the types of the generated client fit them by their shape, which the type check proves where the composer calls it. So it also runs in a worker. A new lint rule with a row in the rule matrix and a proof holds this.
- Its main function is `resolveResume(library, resume)`. The input is the answer of `GET /api/library` and the stored resume. The output is a `ResolvedResume`: a plain value that can be written as JSON and read back unchanged, with a number for its format, the head (name, location, contacts) and the sections in their order, each with its kind and its items in their order, and under them the children. A section without a shown item is not in it. — **Reversibility:** costly — Phases 7 to 24 read this form, and from the first release on (Phase 14) it is stored as frozen content, where old formats must stay readable.
- Each resolved item carries its library id and every field a page can print: texts as runs, dates as stored, the level as its step. It carries no title of a fixed section, no word for a level, no formatted date and not the private label of a summary, because those belong to the language, the market and the template. The title of a custom section is the user's text and is in it. A missing value is left out and never null. — **Reversibility:** costly — compare (15), warnings (18) and the AI phases find an item by this id.
- An item is shown when it is ticked and every item it stands under is ticked. Nothing else decides it. (run default, see QUESTIONS.md)
- A job, a skill group and a custom section are headings over a list: when none of their children is shown, they are not in the resolved resume either, as Phase 5 settled for an empty group. Beside a ticked child of a parent that is not ticked, this is the only case where a ticked item is not shown, and the composer says so beside its tick. A role without bullets is shown.
- The first tick of a parent puts in everything under it: when the resume has no word yet on anything under the item, the tick also sets every item under it. When it has a word on at least one of them, only the item itself is ticked. So one press adds a whole job, and a second press after a removal brings back exactly what was there before. (run default, see QUESTIONS.md)
- Taking a parent out leaves the words on its children as they are. The composer keeps showing them under the parent, with a sentence that they are not in the resume while the parent is not ticked. So a wrong press loses no work, which matters because undo comes only in Phase 16.
- Ticking a child ticks the items it stands under too, when they are not ticked. Otherwise the press would show nothing.
- Any number of summaries can be ticked, and all ticked ones are shown. There is no rule 'only one'. (run default, see QUESTIONS.md)
- A list without an order of its own follows the order of the library, also when that order changes later. From the first move in the resume on, the list has its own order, and a move in the library no longer reaches it. Items without a position stand after the ones with a position, in the order of the library. (run default, see QUESTIONS.md)
- Sections without an own order stand in the order of the library page: summaries, work experience, education, skills, languages, projects, certifications, then the custom sections in their library order. A custom section or a kind that is added later stands at the end of an order of its own.
- A new resume says nothing about any item, so it shows the name and the location only. Nothing goes out that the user did not choose, contacts included. (run default, see QUESTIONS.md)
- The same module gives the composer its list of choices (every library item in the order of the resume, with ticked, shown, new, and whether it can move up or down), turns a press into a change (the ids of a tick, the new order of a list), and applies a change to a stored resume. So what the user sees before the answer and after it comes from the same code.
- The resolver is tested with pure tests: one example per rule above, a full library with a full resume whose result is written down, frozen input that must not be changed, the same input in shuffled rows with an equal result, a second call with equal JSON, unknown ids that are ignored, and generated libraries and ticks from a small generator with fixed seeds and no new package. The rules and their examples stand in the docs of the app; Phase 9 adds its merge rules to the same list. That full library and its result are the fixture of Phase 7.

### Changes from elsewhere: the library, tabs and devices
- A library item that a resume shows is edited: the resume shows the new text. Nothing is asked and nothing is marked. A notice comes with rewordings in Phase 8.
- A library item is moved in its list: a resume without an own order of that list follows, one with an own order stays as it is. An item never changes its parent in Phases 4 and 5, so no resume has to follow such a move.
- A library item is deleted: it leaves every resume at once, with everything under it. Its rows in the resumes stay stored and the resolver ignores ids it does not find in the library. So when Phase 16 brings the item back, its tick and its place are back too. (run default, see QUESTIONS.md)
- The delete question of the library gets one general sentence: the item also leaves the resumes that show it. It does not count or name the resumes, because the library page does not read them. The composer shows no gap and no note for a deleted item. (run default, see QUESTIONS.md)
- A library item gets a new child, such as a bullet in a ticked role or a skill in a ticked group: the child is not shown, it is marked as new, and the parent stays as it was.
- The mark 'New' stands at each new item in the composer, and a line above the choices says how many there are. It goes away when the user ticks the item or presses 'Leave out', which stores the tick state false. 'Leave out all new items' does it for all of them in one change. A move of a list does not take the mark away. (run default, see QUESTIONS.md)
- Two tabs or devices change ticks of one resume: each change says 'these items are in' or 'these items are out', carries no version and is applied to what is stored. Ticks of different items both hold, and for the same item the later one holds. No text can be lost by this. The answer is the whole stored resume, so each tab then shows both changes. (run default, see QUESTIONS.md)
- Two tabs reorder one list: an order names the whole list, as in the library. A list that leaves out an item answers `409` with `OrderChanged`, an unknown or deleted id answers `404`; the composer then reads the library and the resume again and says so. Two orders of an unchanged list: the later one holds.
- A rename and a delete of a resume carry the `version` the user saw, as an item of the library. An older one answers `409` with `ItemChanged`. Ticks and orders do not raise the version, so they never stand in the way of a rename.
- A resume that was deleted in another tab answers `404` to everything. The composer says that it no longer exists and links to the list.
- The composer reads the library and the resume again when it opens and when the browser shows the tab again. There is no live channel between tabs; two windows side by side are the known limit, as in Phase 4.

### Storage and routes on the server
- A resume follows every rule of user data without an exception: the owner column and the owner filter, keys that start with the owner, the check on save, the common `404`, `no-store`, no content in a log, the wrong-user test for every route, and a full deletion with the account. A second filter keeps deleted resumes out of every read.
- The change log of Phase 4 records resumes in the same two tables and in the same save: a second scope with the pinned number 2, whose id is the id of the resume, with its own sequence of numbers from `resume_revision`. Recorded are the resume, its item rows and its section rows, as kinds 101, 102 and 103; the actions have numbers from 1010 on by the rule of Phase 4 (ten per kind). One press is one change. — **Reversibility:** costly — history and undo (Phase 16) and the export (Phase 20) read these entries, and entries that were never written cannot be made later.
- The capture and the repeat of a beaten save know only the library today (`ChangeCapture`, `LibraryCounter`, `LibraryStore.IsBeaten`). They are made general over a scope with its counter first, and the library moves onto that form. There is no second copy of the capture and no second log.
- The routes are: `GET /api/resumes` (the list with `libraryId`, and id, name, version and creation time of each resume), `POST /api/resumes` (`libraryId`, `name`), `GET /api/resumes/{resumeId}`, `PUT /api/resumes/{resumeId}` (`version`, `name`), `DELETE /api/resumes/{resumeId}?version=`, `PUT /api/resumes/{resumeId}/items/shown` (`isShown`, `itemIds`), `PUT /api/resumes/{resumeId}/items/order` (`itemIds`, the whole list) and `PUT /api/resumes/{resumeId}/sections/order` (the whole list, each entry a fixed section by its name or a custom section by its id). — **Reversibility:** costly — they are in the published contract, and Phases 8, 9 and 21 to 24 add to them.
- `GET /api/resumes/{resumeId}` and every change but the delete answer the whole stored resume: id, name, version, creation time, revision, the item rows (`itemId`, `isShown`, `position`) and the section rows, with an empty value left out. It holds no text of an item, no computed order and no word such as 'new'. — **Reversibility:** costly — it is one of the two inputs of the resolver.
- The server checks only what it can know without a rule of the resolver: the ids are items of the library of this account that are not deleted, an order names exactly the live items of one list or exactly all sections, and the bounds hold. It accepts a ticked child under a parent that is not ticked. A test proves that it stores exactly what was sent.
- A tick carries at most 500 ids, which fits the body bound of Phase 5. A greater change is cut into several requests by the app.
- The library answer gains `createdAt` for every item of every kind. The resolver needs it for the mark 'New', and no item answer has it today. — **Reversibility:** costly — it is a field of the published contract; adding it breaks no reader.
- The change limit of the library (600 changes in 10 minutes) also counts the changes of resumes, in one count per account. There is no new problem code.

### The list of resumes and the composer
- There are two new pages that need a session: `/resumes` with the list, and `/resumes/{id}` with the composer of one resume. The page header shows 'Resumes' before 'Library'. The composer is a page and no window over another page, so it has an address that can be reloaded and opened in another browser.
- After sign-in the user arrives on `/resumes`, not on the account page any more. This settles row 98 of QUESTIONS.md. A user with an empty library finds there a sentence and a link to the library. (run default, see QUESTIONS.md)
- The list shows each resume with its name and its creation date, the newest first, with 'Rename' and 'Delete' at each. 'New resume' asks for a name only and opens the composer. Rename is a form with 'Save', and the delete question stands in place and says that the library stays as it is.
- In the composer a tick and a move are saved at once, without a 'Save' button. The choices and the content change before the request is sent, because both come from the resolver. A form with typed text, such as the name, keeps its own 'Save' as everywhere. (run default, see QUESTIONS.md)
- Changes of one resume are sent one after another in the order of the presses, and nothing is locked meanwhile. What is shown is the last answer of the server with the changes that are still waiting applied to it. An answer with an older revision than the one shown is ignored.
- One line of text at the top of the composer says 'Saving…' while a change is sent or waits, and 'All changes are saved' after it. It does not disappear while the user scrolls the choices.
- A change that fails goes back, with every change that waited behind it, so the page shows what the server last confirmed or what is still on its way. The same line says that the last changes may not be saved (after no answer in time the server may have stored them) and offers 'Try again', which applies and sends them again; a new press takes them with it. Sending twice does no harm: a tick names its state and an order the whole list. It is announced to a screen reader. After a `404` or a `409` the library and the resume are read again first, and there is no 'Try again'. After a `429` the text of Phase 2 is shown.
- Moving to another page of the app does not stop the sending. Closing or reloading the tab asks first while a change is not saved yet.
- Each choice is a checkbox of the browser whose label is the text of the item, in lists that stand under each other as in the library. 'Move up' and 'Move down' stand at a ticked item and at a section with something in it. A move passes the items that are not shown, so each press changes the content. Focus stays on the pressed button, also when it has become unavailable at the end of the list, and the new place is announced, by the rules of Phase 4. (corrected after the design contract: a jump to the other button would let one more press move the item back) There is no drag and drop. (run default, see QUESTIONS.md)
- From a window width of 960 px on, the choices stand on the left and the content on the right. Below it they stand under each other, the choices first, with a link to the content at the top and one back. Nothing scrolls sideways at 320 px.
- The content is one part that gets a `ResolvedResume` and nothing else, and draws headings, lists and texts of the page. It is a plain view and no imitation of a printed page. Phase 7 puts the rendered page in its place or beside it and reads the same value.
- There is one place in the composer where a change enters and one where a new resolved value comes out, once per change. Phase 7 measures the time between the press and the picture there. This phase builds no measuring.
- A guard test keeps the composer usable with a library of 2,000 items, with the same kind of bound as the one for the library page.
- The composer never changes the library. An item is edited on the library page, and the composer links to it.
- All texts come in English and Spanish as drafts. The draft of the privacy policy names resumes, with a new version name by the rule of Phase 4, and users are not asked to accept it again. (run default, see QUESTIONS.md)

### How the work splits into plans
- The rule of Phase 5 holds: plans of one wave share no file, and five things have one owner in each wave: the contract with the generated client, the migration, the translation files with the privacy text, the lint settings with the rule matrix, and the fixed ports of the browser tests.
- Wave 1 has four plans side by side: the domain of a resume (the resume, its rows, orders, bounds); the resolver module with its tests, its examples, its lint rule and the full fixture (it needs no server and no client); all texts of the phase in both languages with the privacy text; and the move of the parts of the library page that the composer needs to `src/shared`, without a change of behaviour.
- Wave 2 has two plans: the data access (the general capture with its scopes, the tables, the one migration, the state writers, the filled resume of the tests), and the two sides of the composer, choices and content, drawn from the fixture of the resolver without a request.
- Wave 3 has one plan: the use cases and the routes, `createdAt` in the library answer, the change limit, the contract, the generated client and the rows of the walks over all routes. The planner may cut it into use cases and routes.
- Wave 4 has one plan: the api calls and the mocks of a resume, the two routes of the app with empty pages, the header link, and the page after sign-in with its tests.
- Wave 5 has two plans: the list of resumes, and the composer with its sending of changes.
- Wave 6 has one plan with the browser tests of the five success criteria on the real backend, on three engines. Wave 7 has one plan for the docs and the decision records.
- The planner may join or split these plans. The rule about the single owners stays.

### Decided autonomously
- [What a resume stores] Q: "What are the table and column names, and where do the domain classes live?" → Selected: "Tables `resume`, `resume_revision`, `resume_item` and `resume_section`, and a folder `Resumes/` beside `Library/` in each project" — why cheap to undo: a migration renames a table or a column, and no code outside the mapping knows the name
- [What a resume stores] Q: "Is a row removed when it says nothing any more?" → Selected: "No row is removed in this phase, because no action of the user takes a word back; Phase 9 adds 'as the parent again'" — why cheap to undo: a row with two empty values means the same as no row
- [What a resume stores] Q: "How are the states of a resume, a tick and a section written to the change log?" → Selected: "One state writer per kind with every stored field and the format number of Phase 4" — why cheap to undo: a later format number can change the form, and old entries keep theirs
- [What a resume shows: the rules of the resolver] Q: "Does the resolver reuse the types of the generated client or declare its own?" → Selected: "Its own, which the generated types fit by shape" — why cheap to undo: types leave no trace in stored data and can be replaced in one file
- [What a resume shows: the rules of the resolver] Q: "How are random cases made for its tests?" → Selected: "A small generator in the test folder with fixed seeds, no new package" — why cheap to undo: it is test code
- [What a resume shows: the rules of the resolver] Q: "Is the result kept in a cache?" → Selected: "No, it is computed again after each change; React keeps the last value" — why cheap to undo: a cache can be put in front of a pure function at any time
- [Changes from elsewhere: the library, tabs and devices] Q: "What happens when a tick names an item that was deleted meanwhile?" → Selected: "The common 404 and nothing is stored; the composer reads again" — why cheap to undo: the server could skip such an id later without a change of the contract
- [Storage and routes on the server] Q: "Does a change answer the whole resume or only the part that changed?" → Selected: "The whole resume, so that a tab also learns what another tab did" — why cheap to undo: app and server ship together, and the app reads the answer in one place
- [Storage and routes on the server] Q: "Do the filter and the setting of the change limit keep the word 'library' in their names?" → Selected: "They get a name that covers the library and the resumes" — why cheap to undo: it is a name in the code and in the settings file, and nothing is deployed yet
- [Storage and routes on the server] Q: "How do the walks over all routes learn the new routes?" → Selected: "One row per route in the sample table of Phase 4 and its tables of lists; a route without a row already fails a test" — why cheap to undo: it is test data
- [The list of resumes and the composer] Q: "How does a return address name one resume after a sign-in?" → Selected: "The list of allowed paths gets one pattern, `/resumes/` with a lower-case id of hexadecimal digits and hyphens and nothing after it; every other path is still compared by equality, and the comment, the docs and the tests change openly" — why cheap to undo: without the pattern the user arrives on the list instead
- [The list of resumes and the composer] Q: "How are changes sent one after another?" → Selected: "With the queue that the query library offers for changes of one scope, if research confirms that it holds after the page is left; else a small queue in the api module" — why cheap to undo: it is one hook behind the composer
- [The list of resumes and the composer] Q: "Where can a resume be renamed?" → Selected: "In the list; the composer shows the name as its title with a link to the list" — why cheap to undo: the same form can be shown in the composer too
- [The list of resumes and the composer] Q: "Which files does the composer live in?" → Selected: "A feature folder `src/features/resumes`, which imports nothing from `src/features/library`" — why cheap to undo: files move without a change of behaviour
- [The list of resumes and the composer] Q: "Are long parts of the choices folded?" → Selected: "No, all sections are open, as on the library page" — why cheap to undo: it is the display of one list
- [How the work splits into plans] Q: "Which decision records are written?" → Selected: "One in the backend for the stored form of a resume and the second scope of the change log, one in the app for the resolver and its output, each with the next free number" — why cheap to undo: a record can be replaced by a later one
- [How the work splits into plans] Q: "Which proof belongs to which success criterion?" → Selected: "For 1 to 4 browser tests on the real backend with a reload and a look at the library; for 5 the pure tests, a composer test that holds the answer back and sees the content already changed, and a browser test on three engines that compares the content before the answer, after it, after a reload and in a second browser" — why cheap to undo: tests can be added or moved at any time

### Claude's Discretion
- The names of classes, files, types, functions and translation keys, within the rules of the repository docs.
- The exact sentences of the screens in both languages, as drafts.
- The width of the composer page, the spacing, and the look of the choices, the mark 'New' and the saving line, within the design of Phases 2, 4 and 5.
- How much of an item its choice shows, as long as the user can tell two items apart.
- Whether the links to the sections of the library page are used in the composer too.
- The exact form of the order request for sections, as long as it names every section once.
- The number of plans and waves, as long as the single owners are kept.

</decisions>

<code_context>
## Existing Code Insights

### Reusable Assets
- `IOwnedEntity`, `OwnerCheck`, `OwnedContexts.OpenAsync` and the filters `owner` and `deleted` (DAL): a table of resumes is owned as a table of the library is.
- `LibraryList` and `ValueReader` (Domain, `Library/`): the check that an order names the whole list, and the check of a required text with a bound. Use them for the name and for an order; move them if the name of their folder gets in the way.
- `ChangeCapture`, `ChangeStamp`, `StateWriters` and the tables `change_set` and `change_entry` (DAL, `ChangeLog/`): built for more than one scope in their form, tied to the library in their code. `LibraryCounter` and `LibraryStore` show how a beaten save is repeated up to five times.
- `LibraryChangeRunner` (Application) and the outcomes of Phase 4: not found, changed, order changed, list full. A change may run several times, so ids are made before it.
- `LibraryEndpoints` with its group, its limit and `no-store`, and the one declaration of the routes of a kind from plan 23 of Phase 5: the form for the group of resumes.
- `RouteSamples`, `WrongUserTests`, `OwnedModelCheck`, `ChangeLogTests`, `LibrarySecretLogTests`, `LibraryFiller`: the walks that fail until a new route or table is added to them.
- `sentCall`, `readPageLibrary`, `userDataKey` and the library query (app, `src/api/`): calls that stop when the session changes, and data that is dropped with the account.
- `FormattedText` and `TextRun` (app, `src/shared/formatted-text`): the content draws runs with them.
- `use-list-moves`, `use-item-order`, `item-actions`, `announcement-region`, `answer-in-sight`, `use-leaving-guard`, `library-load`, `date-texts`, `partial-date`, `library-runs`, `contact-kinds`, and from Phase 5 `language-levels`, `web-link` and the list part (app, `src/features/library/`): the behaviour the composer needs again. A feature may not import another, so what both use moves to `src/shared`. What knows the page of the library by type is split first.

### Established Patterns
- Layers of the app: app shell, then features, then shared, then api; each module is used through its `index.ts`. The lint settings have three ban blocks, and a new ban is added to all three, with a row in the rule matrix and a proof. The last rule seen was F-41.
- Layers of the backend with one mapping class per table, one state writer per kind and one use-case class per subject. A type has at most 20 methods, 15 fields and 500 lines, and a member at most 60 lines.
- No raw SQL, no feature of one database, no bulk write and no switched-off filter. One migration per phase.
- Numbers of kinds, actions and scopes are stored and pinned by a test. A number is only added.
- No place of an order is in the library answer, the lists come in their order. The answer of a resume does show positions, because the resolver must know which items have a place of their own.
- A new owned table is found by tests until it is mapped, filled and deleted with the account; a new route is found until it has a sample.

### Integration Points
- `ResumeDbContext`, `DalRegistration` and a new migration with four tables.
- `LibraryResponseDto` and the answers of all kinds: `createdAt`. It changes the exact JSON in `LibraryReadTests` and `WrongUserTests`, the contract, the client and every typed library of the app tests.
- `src/app/router.tsx`, `src/app/account-nav.tsx` and `src/app/return-path.ts`: two pages, one link, the page after sign-in and the pattern for one resume. Several browser tests expect `/account` after a sign-in (`e2e/account.ts`, the Google specs).
- The delete question of the library and its texts: one sentence about resumes.
- The privacy text and its version name, which stands in about eight places.
- Phase 7 reads `ResolvedResume` and the fixture. Phase 8 adds its wording beside the row of `resume_item` or as columns of it. Phase 9 adds `parent_id` and the merge in the resolver. Phase 13 shows the same section order.
- Phase 19 lets one bullet stand in several roles. A row then needs to say where it stands. The row has an id of its own, so Phase 19 can add that column and widen the unique index without changing stored rows. The resolver's ids are unique in one resolved resume until then.

</code_context>

<specifics>
## Specific Ideas

- Tests while the phase is built: run only the tests of what changed, never the full suite. The full test suite runs once, at the end of the phase. After a fix, run again only the tests that failed.
- The phase is built and proved on a local run with no Docker, no container and no database server.
- Use "versions" (v1, v2), never "MVP", in every text. Repository docs name no AI tool or agent.
- The words of the screens are plain: a resume 'shows' an item, an item is 'ticked', 'left out' or 'new'. Words such as composition, override, statement or resolver never appear on a screen.
- A short line on the list page can say the idea of the product: the experience stays whole in the library, and a resume is a selection from it.
- The example data of tests and docs is invented. No real resume is read or copied into the repository.
- The rules of the resolver are written as a table of cases with an example for each, and the examples run as its tests. Phase 9 asks for the same form for its merge rules.

</specifics>

<deferred>
## Deferred Ideas

- The rendered page beside the composer and the time from a change to the picture: Phase 7.
- Another wording for one resume and the notice that the library text changed: Phase 8.
- The parent of a resume, the merge rules, 'as the parent again', detach, and an independent copy: Phase 9.
- Hiding a whole section by one setting, or another title for a fixed section: not asked for by a requirement; the title of a section comes with the language in Phase 12.
- The section order among the settings of a template: Phase 13, on the order stored here.
- Undo of a tick or a move, the history of a resume, and bringing back a deleted resume: Phase 16. The change log records them from now on.
- The names of the resumes that show an item, before it is deleted in the library: after this phase, when users ask for it; it needs one more read.
- A note in a resume for an item that was deleted in the library: Phase 16, together with bringing it back.
- A warning about a ticked item that is not shown, a resume without contacts, or two summaries: Phase 18.
- One bullet in several roles, and a tick that names the role: Phase 19.
- How the export file writes the statements of a resume: Phase 20.
- Limits of a plan on the number of resumes: Phase 27.
- 'Tick everything in this section' and folding of sections: when users ask for it; the route takes many ids already.
- The number of new items of each resume in the list: it needs the library and every resume on the list page.
- Drag and drop: only when the buttons prove too slow.
- A live update between two open windows.

</deferred>

<corrections>
## Corrected after the research

These points overrule older sentences of this file. The facts behind them are in `06-RESEARCH.md`.

- `createdAt` of every item comes with plan 13 of Phase 5. No plan of this phase adds it.
- The queue that sends changes is an own small one in `src/api/`. The queue of the query library sends the next change after a failure and keeps the waiting changes of a user who is gone. Dropping the data of a user drops this queue too. The queue declares the form of a change itself and does not know the resolver; the composer applies the changes, and the type check proves that both forms fit.
- The ban for the folder of the resolver is a fourth ban block of the lint settings, for that folder only, with all old bans in it.
- `use-list-moves`, `use-item-order` and `item-actions` stay with the library page: they lock a list and put a failure under the item, which the composer must not do.
- A press with up to 500 ids is one change and one entry of the change log. A greater press is several.
- The check of a list of ids gets its bound as an argument: today it refuses more than 200, a tick takes 500 and an order of the sections 207.
- The general capture, counter and repeat are a plan of their own in the first wave, before the tables and the migration.
- An answer with an older revision is ignored, one with an equal revision is not: a change that changes nothing raises nothing.
- While the composer is open the browser's own keeping of the scroll position is switched off (`overflow-anchor: none` on the root), because Chromium and WebKit would move the page a second time beside the correction of the design contract.
- The numbers of the actions, stored and pinned: 1010 resume created, 1011 renamed, 1012 deleted, 1020 items ticked, 1021 items left out, 1022 items ordered, 1030 sections ordered. — **Reversibility:** costly — they are stored in the change log.
- Two requests that create a resume at the same moment can reach 201 resumes. That is accepted and written down, because 200 is a technical bound.
- An order of items that names own sections answers `404`; their order is the order of the sections.
- The setting of the change limit is called `RateLimits:ContentChange`. (run default)

</corrections>
