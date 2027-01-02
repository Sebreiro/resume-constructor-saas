# Phase 6: Resume selection - Research

**Researched:** 2027-01-02
**Domain:** owned tables and change log on SQLite through EF Core; a pure resolver in TypeScript; a composer in React with its own queue of changes
**Confidence:** HIGH for storage, queue, drawing cost and scrolling (each was tried on the pinned versions); MEDIUM for everything that reads Phase 5 code which was not merged yet

<user_constraints>
## User Constraints (from CONTEXT.md)

Copied from `.planning/phases/06-resume-selection/06-CONTEXT.md`. Only the level of the headings is one deeper.

### Locked Decisions

#### What a resume stores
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

#### What a resume shows: the rules of the resolver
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

#### Changes from elsewhere: the library, tabs and devices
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

#### Storage and routes on the server
- A resume follows every rule of user data without an exception: the owner column and the owner filter, keys that start with the owner, the check on save, the common `404`, `no-store`, no content in a log, the wrong-user test for every route, and a full deletion with the account. A second filter keeps deleted resumes out of every read.
- The change log of Phase 4 records resumes in the same two tables and in the same save: a second scope with the pinned number 2, whose id is the id of the resume, with its own sequence of numbers from `resume_revision`. Recorded are the resume, its item rows and its section rows, as kinds 101, 102 and 103; the actions have numbers from 1010 on by the rule of Phase 4 (ten per kind). One press is one change. — **Reversibility:** costly — history and undo (Phase 16) and the export (Phase 20) read these entries, and entries that were never written cannot be made later.
- The capture and the repeat of a beaten save know only the library today (`ChangeCapture`, `LibraryCounter`, `LibraryStore.IsBeaten`). They are made general over a scope with its counter first, and the library moves onto that form. There is no second copy of the capture and no second log.
- The routes are: `GET /api/resumes` (the list with `libraryId`, and id, name, version and creation time of each resume), `POST /api/resumes` (`libraryId`, `name`), `GET /api/resumes/{resumeId}`, `PUT /api/resumes/{resumeId}` (`version`, `name`), `DELETE /api/resumes/{resumeId}?version=`, `PUT /api/resumes/{resumeId}/items/shown` (`isShown`, `itemIds`), `PUT /api/resumes/{resumeId}/items/order` (`itemIds`, the whole list) and `PUT /api/resumes/{resumeId}/sections/order` (the whole list, each entry a fixed section by its name or a custom section by its id). — **Reversibility:** costly — they are in the published contract, and Phases 8, 9 and 21 to 24 add to them.
- `GET /api/resumes/{resumeId}` and every change but the delete answer the whole stored resume: id, name, version, creation time, revision, the item rows (`itemId`, `isShown`, `position`) and the section rows, with an empty value left out. It holds no text of an item, no computed order and no word such as 'new'. — **Reversibility:** costly — it is one of the two inputs of the resolver.
- The server checks only what it can know without a rule of the resolver: the ids are items of the library of this account that are not deleted, an order names exactly the live items of one list or exactly all sections, and the bounds hold. It accepts a ticked child under a parent that is not ticked. A test proves that it stores exactly what was sent.
- A tick carries at most 500 ids, which fits the body bound of Phase 5. A greater change is cut into several requests by the app.
- The library answer gains `createdAt` for every item of every kind. The resolver needs it for the mark 'New', and no item answer has it today. — **Reversibility:** costly — it is a field of the published contract; adding it breaks no reader.
- The change limit of the library (600 changes in 10 minutes) also counts the changes of resumes, in one count per account. There is no new problem code.

#### The list of resumes and the composer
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

#### How the work splits into plans
- The rule of Phase 5 holds: plans of one wave share no file, and five things have one owner in each wave: the contract with the generated client, the migration, the translation files with the privacy text, the lint settings with the rule matrix, and the fixed ports of the browser tests.
- Wave 1 has four plans side by side: the domain of a resume (the resume, its rows, orders, bounds); the resolver module with its tests, its examples, its lint rule and the full fixture (it needs no server and no client); all texts of the phase in both languages with the privacy text; and the move of the parts of the library page that the composer needs to `src/shared`, without a change of behaviour.
- Wave 2 has two plans: the data access (the general capture with its scopes, the tables, the one migration, the state writers, the filled resume of the tests), and the two sides of the composer, choices and content, drawn from the fixture of the resolver without a request.
- Wave 3 has one plan: the use cases and the routes, `createdAt` in the library answer, the change limit, the contract, the generated client and the rows of the walks over all routes. The planner may cut it into use cases and routes.
- Wave 4 has one plan: the api calls and the mocks of a resume, the two routes of the app with empty pages, the header link, and the page after sign-in with its tests.
- Wave 5 has two plans: the list of resumes, and the composer with its sending of changes.
- Wave 6 has one plan with the browser tests of the five success criteria on the real backend, on three engines. Wave 7 has one plan for the docs and the decision records.
- The planner may join or split these plans. The rule about the single owners stays.

#### Decided autonomously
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

### Deferred Ideas (OUT OF SCOPE)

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
</user_constraints>

## Corrections to the Inputs

What the experiments and the code showed to be different from CONTEXT or UI-SPEC. Each row has the smallest change that keeps the decision.

| # | Input | Finding | Correction |
|---|-------|---------|------------|
| C1 | CONTEXT, "Storage and routes": `createdAt` is added to the library answer in this phase; also wave 3 and "Integration Points" | Plan 05-13 adds it to the answers of all 13 kinds | Leave it out of every plan. The resolver reads it (check against the merged code of 05-13) |
| C2 | CONTEXT, "How are changes sent": the queue of the query library, if it holds | It does not hold. After a failure the next waiting change is sent, and dropping the data of a user leaves the waiting ones in place (experiment, Pattern 3) | Take the fallback that CONTEXT names: a small queue in `src/api/` |
| C3 | CONTEXT, "Established Patterns": a new ban is added to all three ban blocks | The new ban concerns one folder only, and a file may be in one block only | A fourth block for `src/shared/resume/**` with all old bans and the new one. The first block gets the folder in its `ignores` |
| C4 | CONTEXT, "Reusable Assets": `use-list-moves`, `use-item-order` and `item-actions` move to `src/shared` | They hold an order until the library was read again, lock the list while a move runs, put a failure under the item and know the page by type. The composer must do none of this | Leave these three where they are. Move only the parts of Pattern 8 |
| C5 | CONTEXT: "One press is one change", and "Leave out all new items" is one change | A tick carries at most 500 ids, and a library can hold 2,000 items | A press with up to 500 ids is one change. A greater one is several requests and several changes in the log. UI-SPEC says so already |
| C6 | CONTEXT: an order carries the whole list; the runner of the library checks lists of ids | The check of today refuses more than 200 ids. A tick needs 500 and a section order up to 207 entries (7 fixed, 200 own) | The bound becomes an argument of the check |
| C7 | UI-SPEC, "The bar": the page is scrolled by the difference | Chromium and WebKit both move the page by themselves too (scroll anchoring), so the page moves twice | `overflow-anchor: none` on the root while the composer is open, and all corrections by hand (Pattern 7) |
| C8 | UI-SPEC, changed delete question: the new sentence stands in the same paragraph | That paragraph names the `group`. So the accessible name of every delete question changes, and tests that look for it by its exact name fail | Keep the contract, and let one plan own the component and all those tests (Inventory) |
| C9 | CONTEXT, "Dependency": the queue is in the api module and a change is made by the resolver | The api module may import only the generated client | The queue declares the form of a change itself. The form of the resolver fits it by shape; the type check proves it in the composer |

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| RES-01 | User can create a resume, name it, and choose which library items it shows by ticking them | Pattern 1 (tables), Pattern 2 (log), Pattern 4 (resolver), Pattern 3 (queue), Pattern 6 (2,000 choices) |
| RES-02 | User can reorder the sections of a resume and the items inside a section | Pattern 1 (positions in one sequence), Pattern 4 (`changesOf` a move), Pattern 7 (button stays in place) |
| RES-11 | User can rename and delete a resume | Pattern 1 (version, `deleted` filter), Pattern 2 (a deleted resume has no state), Inventory |
| RES-12 | User sees a new library item marked as new in existing resumes, and it is not printed in a resume until the user ticks it there | Pattern 4 (`createdAt` of both, compared as text), the walk of cases |
</phase_requirements>

## Summary

The storage is safe to plan as CONTEXT describes it. In a throwaway copy of the backend, the four tables with owner-carrying keys gave one migration of `CreateTable` and `CreateIndex` only. A filled library came through up, down and up unchanged. The database refuses an item of another account, a deleted account leaves no row, and EF Core logs no warning. The change capture became general over a scope in the same copy with one small interface for a counter. 574 of 577 tests in the library, ownership and migration classes then passed; the three others are lists that have to name the new tables and kinds.

The browser part has one real finding: the query library can send changes of one scope one after another, and that survives leaving the page, but it goes on after a failure and does not know the account. So the phase needs a queue of its own. A version of about 80 lines passed eight cases, the sending of failed changes before a new press included. Drawing is no problem: with 2,000 choices and everything ticked, a press is on the screen after about 20 ms in Chromium and 60 ms in WebKit, when each row is a `memo` with plain values. Nothing has to be left out of the document, and `content-visibility` brings nothing.

The riskiest part is the mass of small places that must learn a new table, route, page or sign-in target. They are listed with paths under "Inventory", and the proposed waves give each of them one owner.

**Primary recommendation:** Make capture and repeat general first, with no change of the schema. Build the queue as a pure module in `src/api/` and the resolver as a pure module in `src/shared/resume/`, both with pure tests, before any screen. Let the composer compute `choices` and `content` from `last answer + waiting changes` in one place.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Which rows are stored, bounds, version, whole-list check | API / Backend (Domain) | Database (unique indexes, foreign keys) | CONTEXT: the server checks only what it can know without a rule of the resolver |
| Ownership of every row | Database / Storage (keys, filters) | Backend (`OwnerCheck`, 404) | A missed filter must still not reach another account |
| Record of each change | Database / Storage (`ChangeCapture` in the save) | — | One place, in the same save |
| What a resume shows, order, "new", what a press means | Browser (`src/shared/resume`) | — | CONTEXT: nothing on the server resolves |
| Sending in order, failure, retry, refusal | Browser (`src/api`) | — | It outlives the page, so it is no part of a screen |
| Stored resume of the moment | Browser (query cache) | Backend | Dropped with the account by `dropUserData` |
| Focus, scrolling, announcements | Browser (feature `resumes`) | — | Only the screen knows its elements |
| Question before the tab closes | Browser (app shell) | `src/api` (`hasUnsaved`) | It holds on every page |
| Page after sign-in, return address | Browser (app shell) | — | The backend keeps any return address up to its bound and decides nothing |

## Standard Stack

Nothing new is installed. Versions are those of `package.json` and `Directory.Packages.props`.

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| Microsoft.EntityFrameworkCore.Sqlite, .Design, `dotnet-ef` | 10.0.16 | Tables, migration | Pinned. [VERIFIED: src/backend/resume-constructor-core/Directory.Packages.props:15-16 `Version="[10.0.16]"`] |
| react, react-dom | 19.3.1 | Screens, `memo`, `useSyncExternalStore` | Pinned [VERIFIED: src/frontend/user-app/package.json] |
| @tanstack/react-query | 5.105.0 | Reads, `replaceEqualDeep` for stable parts | Pinned [VERIFIED: src/frontend/user-app/package.json] |
| @tanstack/react-router | 1.170.46 | `/resumes`, `/resumes/$resumeId` | Pinned [VERIFIED: src/frontend/user-app/package.json] |
| ky, zod/mini, orval, msw | 2.2.0, 4.6.7, 8.45.0, 3.0.3 | Client, schemas, mocks | Pinned [VERIFIED: src/frontend/user-app/package.json] |
| vitest (browser mode), @playwright/test | 5.0.5, 1.64.1 | Tests | Pinned [VERIFIED: src/frontend/user-app/package.json] |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| Own queue | `scope: { id }` of a mutation | Serial, but goes on after a failure; see Pattern 3 |
| All choices in the document | Virtual list | Forbidden by UI-SPEC: search, headings and links must reach each choice |
| `memo` rows | `content-visibility: auto` | No gain measured; estimated heights make links and scroll corrections less exact |

**Installation:** none.

## Package Legitimacy Audit

This phase installs no package, so no check was run. A plan that adds one leaves the scope of CONTEXT ("no new package") and UI-SPEC ("This phase adds no package").

**Packages removed due to [SLOP] verdict:** none
**Packages flagged as suspicious [SUS]:** none

## Architecture Patterns

### System Architecture Diagram

```
 press (tick, move, leave out)
   |
   v
 changesOf(library, shown resume, press) ------------- src/shared/resume (pure)
   |  one or more changes, each with at most 500 ids
   v
 queue of this resume ------------------------------- src/api (outlives the page)
   |            ^                    |
   | first one  | answer             | waiting changes, phase, error
   v            |                    v
 PUT /api/resumes/{id}/...      shown = last answer + waiting changes  <--- query cache: resume, library
   |                                 |
   |                                 +--> choicesOf(library, shown)     --> choices (memo rows)
   |                                 +--> resolveResume(library, shown) --> content (seam for Phase 7)
   |                                 +--> phase, error                  --> bar
   |
   | failure            -> waiting = [], failed = it and all behind it   -> bar with "Try again"
   | 404 / 409          -> all dropped, session + library + resume read again -> "changed elsewhere" or "not found"
   | other account      -> dropUserData drops the cache AND the queue
   v
 route -> use case -> domain Resume (bounds, whole list) -> ResumeStore
            |                                                 |  reads counter, resume, rows, outline of the library
            |                                                 v
            |                               one save: rows + revision + change_set (scope 2) + entries
            |                                                 |
            |                 beaten by another save: again on fresh rows, at most 5 tries
            v
 the whole stored resume with its revision
```

### Recommended Project Structure
```
src/backend/resume-constructor-core/
├── ResumeConstructor.Core.Domain/Resumes/                    # Resume, ResumeItem, ResumeSection, UserResume, bounds
├── ResumeConstructor.Core.DAL/ChangeLog/                     # IChangeCounter; capture over a scope; BeatenSaves (the repeat)
├── ResumeConstructor.Core.DAL/Resumes/                       # ResumeRevision, 4 mappings, 3 state writers, ResumeStore
├── ResumeConstructor.Core.DAL.Abstractions/Resumes/          # IResumeStore
├── ResumeConstructor.Core.Application(.Abstractions)/Resumes/
└── ResumeConstructor.Core.API(.Abstractions)/Resumes/
src/frontend/user-app/src/
├── shared/resume/            # the resolver; flat folder, imports only "./…"
├── shared/library-view/      # parts both features use (name is free); see Pattern 8
├── api/resume-changes.ts     # the queue, pure
├── api/resume-calls.ts, resume-query.ts, resume-mock-*.ts
├── app/unsaved-changes.ts    # the question before the tab closes
└── features/resumes/         # list, composer, choices, content, bar
```

### Pattern 1: The four tables

**What:** one mapping class per table, every key starts with `account_id`, every reference to a resume or an item carries the owner. [VERIFIED: experiment of 2027-01-02, copy of the backend at `705d63a` with EF Core 10.0.16; the copy was deleted]

| Table | Key | Columns beside the key | Indexes | Foreign keys |
|-------|-----|------------------------|---------|--------------|
| `resume` | `account_id`, `id` | `name` TEXT(200), `version` INTEGER, `created_at` INTEGER, `deleted_at` INTEGER NULL | — | account (cascade) |
| `resume_item` | `account_id`, `id` | `resume_id`, `item_id` TEXT, `is_shown` INTEGER NULL, `position` INTEGER NULL | unique (`account_id`, `resume_id`, `item_id`); (`account_id`, `item_id`) | account (cascade); `resume` and `library_item` on two columns (no action) |
| `resume_section` | `account_id`, `id` | `resume_id` TEXT, `section` INTEGER, `position` INTEGER NULL | unique (`account_id`, `resume_id`, `section`) | account (cascade); `resume` (no action) |
| `resume_revision` | `account_id`, `resume_id` | `revision` INTEGER, concurrency token | — | account (cascade); `resume` (no action) |

- Name the second index of `resume_item` by hand as above. EF Core makes an index for the key to `library_item` in any case.
- `ValueGeneratedNever()` on every id, `HasQueryFilter("deleted", …)` on `resume` only. No navigation properties: with plain `HasOne<Resume>().WithMany()` the log of a fresh host stays clean, and `FreshHostLogTests` passed with the new model.
- `OwnedModelCheck` accepts all four tables as they are; only its list `NotRecorded` needs `resume_revision` with a reason.

**The one migration.** The scaffold is four `CreateTable` with the foreign keys inside, then three `CreateIndex`, and `Down` is four `DropTable`. No `AlterColumn`, no `AddForeignKey`, no rebuild of `library_item`. Make that an acceptance check: anything else in the file means that an old mapping changed. Command, from the solution folder (check against the merged code of 05-08 for the name of the migration before it):

```bash
dotnet ef migrations add Resumes --project ResumeConstructor.Core.DAL --startup-project ResumeConstructor.Core.DAL --configuration Release
```

**What a filled database goes through:**

| Step | Result in the experiment |
|------|--------------------------|
| Up on a filled library | One transaction. Items, versions, positions and the change log are the same |
| Down without resumes, up again | The same rows as before |
| Down with resumes, up again | The resumes are gone; their changes in `change_set` (scope 2) stay, because the log has no key to `resume`. Nobody goes back on a database with data, so no code is needed. Say it in the pull request |
| Insert of a row that names an item of another account | `FOREIGN KEY constraint failed`; `DatabaseProvider.IsNamedRowMissing` is true |
| Delete of the account | 0 rows left in all tables. The keys without an action do not stand in the way, because SQLite checks them at the end of the statement |
| 362 new rows with their record in one save | 150 ms; one tick over 362 rows 21 ms |

### Pattern 2: Capture and repeat over a scope

**What:** the log learns that a change belongs to a scope with a counter. The library writes the same bytes as before. [VERIFIED: experiment: with this change `LibrarySaveTests`, `ChangeLogRouteTests`, `OwnedSaveTests`, `OwnedContextTests`, `WrongUserTests` and every class of the library passed]

```csharp
// DAL/ChangeLog/IChangeCounter.cs — LibraryCounter and ResumeRevision implement it, the two scope members explicitly,
// so EF Core maps no new column.
internal interface IChangeCounter : IOwnedEntity
{
    ChangeScope Scope { get; }
    Guid ScopeId { get; }
    int Revision { get; }
    void RaiseRevision();
}
```

| Part today | Becomes |
|------------|---------|
| `enum ChangeScope { Library = 1 }` [VERIFIED: ResumeConstructor.Core.DAL/ChangeLog/ChangeScope.cs: `Library = 1,`] | plus `Resume = 2` |
| `ChangeStamp(scope, action, changedAt)` | plus `scopeId` |
| `RefuseCounterChangedByHand` over `Entries<LibraryCounter>()` | over `Entries<IChangeCounter>()`; read the revision by its name (`Property<int>(propertyName: …)`), as `OwnerCheck` does for an interface |
| `CounterOf` finds the counter of the owner | finds the one with the owner, the scope and the scope id of the stamp. Several counters may be in the context |
| `NewSet` takes the account id as scope id | takes `counter.ScopeId` |
| `StateOf`: `row is LibraryItem { DeletedAt: not null }` | the writer says whether a row is deleted |
| `IStateWriter` | gets `Scope`, `ScopeIdOf(row)` and `IsDeleted(row)`. As default members of the interface they answer for the library, so the 13 writers of the library stay as they are (check against the merged code of 05-08, and that the code rules allow default members; else write them out) |
| new | a recorded row whose writer names another scope or scope id than the stamp is refused: "A Resume is not part of what its change names." Nothing is saved. So one save can never mix two resumes, or a resume and the library |
| `LibraryStore.ChangeAsync`: the loop, `Tries = 5`, `IsBeaten`, the check for a deleted account | one class `BeatenSaves` (name free) that takes "make one try". `IsBeaten` asks for `IChangeCounter or ChangeSet`. Both stores use it |

- **The beaten save.** Two saves that tick the same untouched item, and two that tick different ones, fail the same way: `UNIQUE constraint failed: change_set…` with the one entry `ChangeSet`. The unique index of `resume_item` is never the first to complain, so `IsBeaten` needs no new case. [VERIFIED: experiment]
- **Read order in `ResumeStore`:** the counter of the resume, the resume, its rows, then the outline of the library (`id`, `kind`, `parent_id` of live items). The counter comes first for the reason that stands at `HoldCounterAsync`.
- The counter is made in the save that creates the resume. A resume without its counter is a fault and is not repaired silently.
- A change that changes nothing (a tick that is there already) saves nothing and raises nothing. The answer then has the revision that the app knows. **So the app ignores only an older revision, not an equal one.**
- Three test files build a stamp by hand and need the scope id: `Library/LibrarySaveTests.cs`, `Persistence/OwnedContextTests.cs`, `Persistence/OwnedSaveTests.cs`.
- The text of `DalLog.LibrarySaveBeaten` says "The try 1 to save a library", and a test reads it. Give the resume a line of its own.

**Numbers:** kinds 101 `Resume`, 102 `ResumeItem`, 103 `ResumeSection` in `ChangedItemKind` [VERIFIED: ResumeConstructor.Core.DAL/ChangeLog/ChangedItemKind.cs, last value `Profile = 100,`]. Actions in `ChangeAction` by ten per kind: 1010 created, 1011 renamed, 1012 deleted, 1020 items ticked, 1021 items left out, 1022 items ordered, 1030 sections ordered [ASSUMED: the split inside the tens]. `ChangeAction` lives in `Domain/Library/` and stays there. The comment of the enum speaks of ten times the number of a `LibraryItemKind`; add the rule for 101 to 103. They are no `LibraryItemKind`.

**Two limits to accept and to write down:** two requests that create a resume at the same moment at 199 resumes can both succeed, because a new resume has its own counter. CONTEXT calls 200 a technical bound. And an order that is sent while the library gets an item at the same moment does not name it; the resolver puts it at the end.

### Pattern 3: The queue of changes

**What the query library does** (`@tanstack/query-core` 5.105.0, three changes with one `scope.id`, `retry: false`, `gcTime: 0`, `networkMode: "always"`):

| Case | Output of the experiment | Fits? |
|------|--------------------------|-------|
| All go well | `send 1, ok 1, send 2, ok 2, send 3, ok 3` | yes |
| The second fails | `send 2, failed 2, send 3, ok 3` | **no**: what waited behind the failure must go back and not be sent |
| The page is left | all three are sent; callbacks given to `mutate` are not called | half: the state is not readable any more |
| The data of the user is dropped (`removeQueries`) | `3 mutations left`, all are sent | **no**: changes of the last account would be sent under the next session |
| `mutationCache.clear()` in the middle | nothing more is sent, and the waiting promises never settle | no |
| Offline | the app sets `networkMode: "always"`, so nothing waits for a connection; each call fails at once | like a failure |

[VERIFIED: experiment of 2027-01-02.] The documentation says only that mutations of one scope run in serial and are queued; it says nothing about a failure. [CITED: tanstack.com/query/v5/docs/framework/react/guides/mutations]

**So: a queue in `src/api/resume-changes.ts`.** Pure and generic over the answer. A prototype of about 80 lines passed eight cases: order of presses, failure in the middle, retry, a new press after a failure, `404` with a read, `404` with a failed read, change of account, a press during the read.

State per resume, replaced as a whole at each step so that `useSyncExternalStore` can read it:

| Member | Meaning |
|--------|---------|
| `waiting` | Changes on top of the last answer, in their order; the first one is being sent |
| `failed` | What went back; what "Try again" sends |
| `phase` | `rest`, `sending`, `retrying` ("Try again" stays and waits), `readingAgain`, `failed`, `refused` (`save.changedElsewhere`) |
| `error` | The reason of the bar |
| `needsRead` | The page has to be read before the next change is sent |

| Event | Rule |
|-------|------|
| Press | `waiting = waiting + (failed without what the new one names) + new`. A tick drops its ids from failed ticks; an order drops a failed order that shares an id with it, because one list is one set of ids; a section order drops a failed section order. A change that names nothing any more is dropped. Returns whether failed ones came along (`announce.sentAgain`) |
| Answer | Store it if its revision is not older than the one in the cache, take the first change off, send the next. Phase `rest` only when none waits |
| Failure | `failed = waiting`, `waiting = []`. Nothing is sent again by itself, also after `429` |
| `404`, `409` | Drop everything, phase `readingAgain`, read session, library and resume through the reader the composer attached. No composer is open: `refused` at once, which the list shows as `list.dropped` |
| That read fails | Phase `failed`, `needsRead` stays. "Try again" and a new press read first. What was refused is gone for good |
| A press whose item is gone by then | Send it all the same: it gets its own `404`, and the bar says what the contract wants. No second check in the app |
| Delete of the resume went well or got `404` | `drop(id)`. After a refused or failed delete nothing is dropped (UI-SPEC) |
| Other account, sign-out | `dropAll()`, called **inside `dropUserData`**, which every such way passes already. An answer that comes later is ignored by a number that grows with each drop |
| `hasUnsaved()` | `waiting` or `failed` is not empty. Drives `beforeunload`, set only while it is true |

- Keep the queues in a `WeakMap` by `QueryClient`. So each component test has its own, and nothing has to be reset between tests.
- **The rule for a lost session does not reach the queue.** It hangs on the caches of the query client. The queue calls `markSessionStale` itself when `isSessionLostError(error)`.
- A delete in the prototype left the running call of that resume alive; its late answer was taken for the next change of the same id. Ids are never given again, so no user can meet it. Still give each run a token of its own.
- **A read can be older than an answer.** The query function of the resume compares with the cache: `held !== undefined && held.revision > read.revision ? held : read`.
- Waiting changes on top of an answer that holds them already change nothing: a tick names a state and an order a whole list. So no bookkeeping of "which change is in this answer" is needed.
- "One after another" is per resume. Two resumes may send side by side.
- Function bodies may have 60 lines: split the factory into functions over the state, or write a class.

**Shown state:** `waiting.reduce(applyChange, answer)` with `applyChange` of the resolver. The reference changes once per change; this is the one place of CONTEXT where a new resolved value comes out.

### Pattern 4: The resolver module

```ts
// src/shared/resume/index.ts — types sketched, names free
export const resolveResume: (library: LibraryInput, resume: ResumeInput) => ResolvedResume;
export const choicesOf: (library: LibraryInput, resume: ResumeInput) => ResumeChoices;
export const changesOf: (library: LibraryInput, resume: ResumeInput, press: ResumePress) => readonly ResumeChange[];
export const applyChange: <Resume extends ResumeInput>(resume: Resume, change: ResumeChange) => Resume;

export type ResumeChange =
  | { readonly kind: "shown"; readonly isShown: boolean; readonly itemIds: readonly string[] }
  | { readonly kind: "itemOrder"; readonly itemIds: readonly string[] }
  | { readonly kind: "sectionOrder"; readonly sections: readonly SectionPlace[] };
export type ResumePress =
  | { readonly kind: "tick"; readonly itemId: string; readonly isShown: boolean }
  | { readonly kind: "leaveOutNew" }
  | { readonly kind: "move"; readonly itemId: string; readonly direction: "up" | "down" }
  | { readonly kind: "moveSection"; readonly section: SectionPlace; readonly direction: "up" | "down" };
```

- **Types without the generated client.** The module writes its own interfaces. The generated types fit them by shape when a member that can be missing is `readonly x?: T | null | undefined`, lists are `readonly`, and an enum the module does not decide on is `string`. A member without `null | undefined` is refused, so a wrong form fails the type check at the call. [VERIFIED: experiment with the committed `LibraryResponseDto` and `exactOptionalPropertyTypes`] The module turns null into "left out" in one place.
- Put one test beside the composer that calls `resolveResume` with a `LibraryResponseDto` and a `ResumeResponseDto`, so the proof does not hang on a screen.
- **`createdAt` is compared as text.** The server writes UTC with `+00:00` and cuts zeros at the end of the fraction. `+` sorts before `.` and before every digit, so the order of the texts is the order of the moments. [VERIFIED: tried with 0, 1, 2 and 7 digits] `Date` is not needed, and the lint rule forbids it. Fixtures have to use the same form, not `Z`.
- New means: `isShown` is missing and `item.createdAt > resume.createdAt`.
- A tick of a child **always** names every item above it, also one that is ticked already. Otherwise a failed removal of the parent comes back with the press (UI-SPEC).
- A first tick names the item and everything under it. Ids are cut into groups of 500, parents first.
- A section order names all 7 fixed sections and every own section, also a fixed one that the screen leaves out because the library has nothing for it. Own sections are never ordered through `items/order`.
- `move` counts from the shown items and passes what is not shown; the change still names the whole list.
- `ResolvedResume` has `format: 1`, leaves missing values out, and keeps ids. Do not put "new", "ticked" or a title of a fixed section into it.
- Rows with unknown ids are ignored, but `applyChange` keeps them: they are stored on the server too.
- Put an index of the library (`id` → item, parent) in front of the work. The simple form of the experiment took 1 to 2 ms for 2,000 items.

**The lint rule.** A fourth call of `sourceBlocks` for `src/shared/resume/**/*.{ts,tsx}`. All forms below were tried with the pinned ESLint. [VERIFIED: experiment]

| Forbidden | Rule |
|-----------|------|
| Every import, `import type` and `export … from` but `./…` | `no-restricted-imports`, `patterns: [{ regex: "^(?!\\./)", message }]` |
| `import()` | `no-restricted-syntax`, selector `ImportExpression` |
| `Date`, `crypto`, `performance`, `window`, `document`, `navigator`, `location`, `localStorage`, `fetch`, `console`, `globalThis`, timers | `no-restricted-globals`; a property with such a name stays allowed |
| `Math.random` | `no-restricted-properties` |

- `SourceBan.patterns` has only the form with `group` today; widen the type with `regex`. `no-restricted-globals` and `no-restricted-properties` are used nowhere else in `eslint.config.ts`, so they go into a block of their own without replacing anything.
- The ban holds for the production files only. The tests of the module need `vitest`. `sourceBlocks` adds `testHelpersBan` to production files only; give the function a list of such bans.
- The next free number is F-42, the next exemption FX-40 (check both against the merged code of 05-07).
- Proof: `tooling/proofs/resume-module-imports.test.ts` with `clean` and `known-bad` samples, after the model of `formatted-text-rules.test.ts`.

### Pattern 5: Server routes and checks

| Route | Domain check beyond "the resume exists" |
|-------|------------------------------------------|
| `POST /api/resumes` | `libraryId` is the one of the account (else 404, as for an add to the library); name 1 to 200; fewer than 200 live resumes (`ListFull`) |
| `PUT …/{id}`, `DELETE …/{id}?version=` | version (`ItemChanged`); the same name keeps the version |
| `PUT …/items/shown` | 1 to 500 ids, none twice; each a live item of this account, else 404 and nothing is stored |
| `PUT …/items/order` | none twice; an unknown id 404; not exactly one whole list 409 `OrderChanged`; ids of own sections 404 [ASSUMED: default, CONTEXT leaves it open] |
| `PUT …/sections/order` | each entry names exactly one of section or item id; an unknown own section 404; not exactly all 409 |

- Body of the section order, free by CONTEXT: `{ "sections": [{ "section": "Summaries" }, { "itemId": "…" }] }`.
- Positions start at 1, as in the library.
- The domain gets the outline of the library (`id`, `kind`, `parent_id`) and no texts. That is what "a whole list" needs.
- `ValueReader` and the field errors are tied to `LibraryField`. Add `LibraryField.ResumeName` and its path, or split the reader. The first is smaller [ASSUMED].
- `MaxBodyBytes` is `24 * 1024`. 500 ids take about 19,500 bytes, 207 section entries about 12,000.

### Pattern 6: 2,000 choices

Built app, React 19.3.1, 1280 x 800, everything ticked, so the content holds all 2,000 items too. Time from the press to after the next drawing, median; in brackets the script alone. [VERIFIED: experiment; this machine, not a phone]

| Form | Chromium, jobs | Chromium, skills | Chromium, processor 6 times slower | WebKit, jobs | WebKit, skills |
|------|------|------|------|------|------|
| No `memo` | 31 (23) ms | 40 (32) ms | 257 to 307 ms | 91 (55) ms | 88 (44) ms |
| `memo` on the row of a choice | 18 (9) ms | 32 (17) ms | 134 to 140 ms | 58 (14) ms | 59 (12) ms |
| The same, and equal parts shared for lists and content | 18 (4) ms | 24 (8) ms | 97 to 109 ms | 60 (7) ms | 59 (7) ms |
| The same with `content-visibility: auto` | 25 (6) ms | 19 (7) ms | 83 to 108 ms | 59 (8) ms | 59 (6) ms |

A tick of a parent with 200 children and a move past 200 items cost the same as a single tick.

**Do:**
1. The row of a choice is a `memo` and gets plain values only (texts, booleans, one stable press function). No object that is new each time, and no hook for translations in the row: the list hands over finished texts.
2. `replaceEqualDeep(previous, next)` of the query library on `choices` and on the `ResolvedResume`, then `memo` on an item of the content. It takes 1 to 3 ms and keeps the reference of everything that is the same. The resolved value is plain JSON, which this function needs.
3. No `content-visibility` and no virtual list. The gain is inside the noise.
4. The guard test: 2,000 items, all ticked, one press, both sides changed within 2 seconds, like `large-library.test.tsx` (check against the merged code of 05-17).

### Pattern 7: The bar, and a button that stays in place

[VERIFIED: experiment in the Chromium and WebKit of the pinned Playwright; Firefox does not start on this machine]

| Question | Chromium | WebKit |
|----------|----------|--------|
| The bar grows by 93 px, the page is scrolled by 93, anchoring on | the row moves by −93 | the row moves by −93 |
| The same with `overflow-anchor: none` on the root | 0 | 0 |
| No correction by hand, anchoring on | 0, but 93 at the very top of the page | the same |
| `focus()` on a control under the bar | scrolled to the middle of the window | scrolled to `scroll-padding-top` |
| `#choices`, `scrollIntoView({ block: "nearest" })` | 56 px = bar + 16 | 56 px |
| Shift+Tab to a control under the bar | free of the bar | free of the bar |
| A move down and up, position corrected by hand | moved by 0 px | 0 to 1 px |
| Focus after a move down | stays; `blur` and `focus` are fired | stays; `focus` is fired |
| Enter held down | a click for each repeat | the same |
| The same with `preventDefault()` on a repeated `keydown` | one click | one click |

`overflow-anchor` has been available in all current browsers since September 2026 only, so an older Safari does not anchor at all. [CITED: developer.mozilla.org, overflow-anchor] That is one more reason to switch it off and correct by hand: the same code then does the same everywhere. `scroll-padding-top` has been widely available since 2021. [CITED: developer.mozilla.org, scroll-padding-top]

**Do:**
1. While the composer is mounted, set `overflow-anchor: none` and `scroll-padding-top` on `document.documentElement`, and the height of the bar as a custom property for the sticky content. Take all three back when it leaves.
2. After a change of the text of the bar, in `useLayoutEffect`: measure its height, `window.scrollBy({ top: difference, behavior: "instant" })`, then free the focused control when it lies under the bar. A `ResizeObserver` updates only the padding, for a window that changes its width.
3. For a move: read `getBoundingClientRect().top` of the button at the press, and scroll by the difference in `useLayoutEffect` after the commit. React keeps the focus; do not move it by hand.
4. The same measure keeps "the choice at the top of the window" when an answer of another tab comes. With anchoring off the browser does not do it.
5. Below the sticky bar nothing may have `overflow: hidden` or `auto` between the bar and the page, or it sticks to that box.
6. Ignore a repeated `keydown` of Enter on move buttons, on "Leave out" and on "Try again".

The bar takes part in the flow. A bar that lies over the rows would need no correction, but at the top of the page it would cover the heading under it for good.

### Pattern 8: What moves to `src/shared`

Judged by the imports of today (`features/library/*`).

| File | Move? | Why |
|------|-------|-----|
| `partial-date`, `date-texts` | yes | Know nothing of the page. `partial-date` takes two years from `library-limits`; these two values go along |
| `contact-kinds` | yes, after a split | Imports `contactValueKinds` from `item-values`, which belongs to the forms |
| `library-runs` (`toTextRuns`) | yes | Only api types and `formatted-text` |
| `language-levels`, `web-link`, `dated-text` | yes (check against the merged code of 05-18, 05-10) | Texts and links of an item |
| `<kind>-view.tsx` of 05-18 to 05-20 | only what the content draws with no action row (check against the merged code of 05-18, 05-19, 05-20) | The content has other heading levels |
| `section-links`, `use-section-address` | yes, with the list of sections as a value from outside (check against the merged code of 05-12) | The composer also names own sections and needs `#choices`, `#content` |
| `announcement-region` | yes | It empties at a press on any `button`. The composer needs other rules (UI-SPEC), so "when to empty" becomes an argument |
| `library-load` | yes, as a load block with its texts from outside | Both new pages need it |
| `answer-in-sight`, `conflict-block` | yes | Only React and shared modules |
| `use-open-part`, `use-leaving-guard` | yes, generic over the place | Both know only `LibraryPlace` by type; the list of resumes has one open form or question too |
| `item-form`, `use-item-save`, `delete-question`, `form-place`, `use-library-focus`, `use-list-moves`, `use-item-order`, `item-actions`, `library-rows` | no | Tied to `LibraryPage`. The list of resumes has one form with one field and one question; it takes the hooks of `@/shared/forms` |

The duplication check counts 6 lines or 20 tokens, tests included. When the small form of the list repeats the library, share the piece and do not copy it.

### Pattern 9: The address of one resume

`safeReturnPath` gives a path by equality today, and `<Navigate to={…}>` takes a path of the router. A concrete `/resumes/<id>` is no such path and fails the type check. So the function gives a target. [VERIFIED: type check with the pinned router]

```tsx
export type ReturnTarget =
  | { readonly to: ReturnPath }
  | { readonly to: "/resumes/$resumeId"; readonly params: { readonly resumeId: string } };

const resumePath = /^\/resumes\/([0-9a-f-]+)$/;
// <Navigate {...safeReturnTarget(returnTo)} replace />
```

- The pattern has both anchors, so `/resumes/abc/../x`, `/resumes/a?x`, `/resumes/a#b` and upper-case letters give `/resumes`.
- `return-path.test.ts` compares the list with `router.routesByPath`. It has to know that `/resumes/$resumeId` is covered by the pattern.
- `RequireSession` takes the path of the match, which is the concrete one. Nothing to change there.
- A move from one resume to another keeps the component of the route. Give the composer `key={resumeId}`.
- The backend needs no change: it keeps any return address up to its bound and hands it back.
- **The name of the resume before the read.** Do not put it into the state of the browser history: that outlives the session. Read it once from the cached list while the composer is first drawn; after "New resume" put the new one into the cached list before the move [ASSUMED: the list is still in the cache at the first drawing. Prove it with a test through the real router].

### Anti-Patterns to Avoid
- **A second copy of the capture or of the loop of tries:** CONTEXT forbids it, and the duplication would hide a later fix.
- **Writing a guessed resume into the query cache:** the cache holds answers only. What is shown is computed.
- **A lock while a change is sent:** boxes and buttons always work.
- **A rule of the resolver on the server or in the feature folder**, such as "ticked and parent ticked" in a component.
- **A live region for the saving line.** Only the `alert` and the region speak.
- **An `AbortController` for running changes at a page change:** the sending must go on.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Keep equal parts of two JSON values | A comparison of one's own | `replaceEqualDeep` of `@tanstack/react-query` | Tried; 1 to 3 ms for 2,000 items |
| Subscribe React to the queue | A copy in `useState` with an effect | `useSyncExternalStore` | No lost step between drawing and subscribing |
| Record of a change, number, repeat | Code in the resume store | `ChangeCapture` and the shared loop | One log, one place |
| Ownership of a request | A check in the use case | The owner filter, the keys, the common 404 | Cannot be forgotten |
| Links of formatted text, their scheme | A check in the content | `FormattedText`, `isSafeWebLink` | Checked in Phase 4 |
| Texts of a failed request | New texts | `toRequestDisplayState`, `useProblemProps` | One display mapper (rule of the app) |
| Random libraries in tests | A package | A generator of about ten lines with a fixed seed in the test folder | CONTEXT |

**Key insight:** The one thing to build by hand, the queue, is small because each change says a whole state. Every attempt to make it cleverer (merging waiting changes, skipping a change that an answer holds) adds cases and saves nothing.

## Common Pitfalls

### Pitfall 1: The bound of 200 ids
**What goes wrong:** A first tick of a job with 300 bullets or an order of 207 sections answers 400.
**Why it happens:** `LibraryChangeRunner.CheckIds` uses `LibraryLimits.MaxItemsInList` for every list of ids.
**How to avoid:** The bound is an argument: 200 for an order, 500 for a tick, 207 for the sections.
**Warning signs:** Tests with few ids are green. Add one with 500 and one with 501.

### Pitfall 2: The page moves twice
**What goes wrong:** The row under the pointer jumps when the bar grows.
**Why it happens:** Scroll anchoring and the correction by hand both act, in WebKit too.
**How to avoid:** `overflow-anchor: none` on the root (Pattern 7).
**Warning signs:** The jump is exactly the height the bar grew by.

### Pitfall 3: Changes of the last user
**What goes wrong:** A waiting change is sent after another person has signed in.
**Why it happens:** `dropUserData` cancels and removes queries only.
**How to avoid:** `dropUserData` also drops the queues. Test: hold the first answer, change the session, count the requests.
**Warning signs:** A 404 in the log of the next user.

### Pitfall 4: An equal revision is thrown away
**What goes wrong:** A tick that changed nothing leaves the bar at "Saving…".
**Why it happens:** The answer to a change without an effect has the revision the app knows.
**How to avoid:** Only an older revision is ignored, and the change counts as sent in every case.

### Pitfall 5: A lost session in the queue
**What goes wrong:** The bar says "may not be saved" and the page never goes to the sign-in page.
**Why it happens:** The rule for 401 listens to the caches of the query client.
**How to avoid:** The queue calls `markSessionStale` (Pattern 3).

### Pitfall 6: The delete question of the library
**What goes wrong:** Many tests fail after one added sentence.
**Why it happens:** The paragraph is the accessible name of the group.
**How to avoid:** One plan owns the component and all its tests. Change the helper that builds the name where there is one.

### Pitfall 7: Lists that do not fail by themselves
**What goes wrong:** A route or a column is never walked, and everything is green.
**Why it happens:** `TimeConventionTests` only checks that its list is contained in the model, and it stayed green in the experiment. `RouteSamples.ChangesWithoutAnAction` looks only under the address of the library.
**How to avoid:** The Inventory marks them as "silent". See each of them fail once.

### Pitfall 8: An `await` between press and drawing
**What goes wrong:** The box is ticked only after the answer, or flickers.
**Why it happens:** A controlled checkbox goes back when the state does not change in the same event.
**How to avoid:** `press` changes the state of the queue before it returns, and the sending starts after it.

### Pitfall 9: Component tests that end too early
**What goes wrong:** A test ends between two changes, and the next one is sent into the next test.
**Why it happens:** `callsEnded` waits for running calls. The queue starts the next one after the last has settled.
**How to avoid:** `callsEnded` lets one turn pass and looks again, which was enough for the library. Prove it with a test of three waiting changes; else wait for `hasUnsaved()` to be false.

### Pitfall 10: The rename of the limit setting
**What goes wrong:** The browser tests hit the limit of 600 changes.
**Why it happens:** `playwright.config.ts` sets it by its name as an environment variable, and an unknown name is ignored.
**How to avoid:** Rename it in one commit with every place of the Inventory.

## Inventory: what has to learn something new

Paths are under `src/backend/resume-constructor-core/ResumeConstructor.Core.` (B) or `src/frontend/user-app/` (F). "Silent" means that nothing fails when it is forgotten. The last column is the plan of the wave table.

### New tables and kinds (backend)
| Place | Change | Found by | Plan |
|-------|--------|----------|------|
| B `IntegrationTests/Infrastructure/StoredLibraryRows.cs` | `_tables` and one `LinesOfAsync` per table. Until then about 200 tests fail | every test that reads stored rows | E2 |
| B `IntegrationTests/Persistence/OwnedModelTests.cs` | the recorded list gets `resume`, `resume_item`, `resume_section`; the list of owned tables all four | itself | E2 |
| B `IntegrationTests/Persistence/OwnedModelCheck.cs` | `NotRecorded["resume_revision"]` with a reason | `OwnedModelTests` | E2 |
| B `IntegrationTests/Account/AccountStoreTests.cs` | `CountedEntities` plus 4 (15 today; check against the merged code of 05-08), `CountRowsAsync` | itself | E2 |
| B `IntegrationTests/Persistence/TimeConventionTests.cs` | `resume.created_at`, `resume.deleted_at` | silent | E2 |
| B `IntegrationTests/Library/ChangeLogTests.cs` | two tests walk every `ChangedItemKind`; split them by scope | itself | E2 |
| B `IntegrationTests/Persistence/MigrationChainTests.cs` | a filled library goes down to the migration before and up again | new test | E2 |
| B `IntegrationTests/Infrastructure/` | `ResumeFiller.cs`: two resumes with every state of a row, both orders, one deleted resume | — | E2 |
| B `IntegrationTests/Domain/UserLibraryTests.cs` | `KindAndActions_All_AreThePinnedOnes`: new actions | itself | A |
| B `IntegrationTests/Library/LibrarySaveTests.cs`, `Persistence/OwnedContextTests.cs`, `Persistence/OwnedSaveTests.cs` | the stamp gets the scope id; new cases: two counters in one context, a row of another scope | compiler | E1 |
| B `DAL/DalRegistration.cs` | `IResumeStore` | host tests | E2 |

### New routes (backend)
| Place | Change | Plan |
|-------|--------|------|
| B `API.Abstractions/ApiRoutes.cs`, `API/ApiRegistration.cs` | eight routes | J |
| B `IntegrationTests/Protection/RouteSamples.cs`, `RouteSample.cs` | a row per route, `resumeId` in `IdsOf`; `ChangesWithoutAnAction` also looks under `/api/resumes` (silent) | J |
| B `IntegrationTests/Protection/WrongUserTests.cs` | `_deletions`; ids in the body (`itemIds`, `sections`) of another user; exact JSON of the reads | J |
| B `IntegrationTests/Protection/LibraryChangeLimitTests.cs` | changes of a library and of a resume count together; new name | J |
| B `IntegrationTests/Library/LibraryLists.cs`, `LibraryOrderTests.cs` | the test that every `/order` address has an entry (check against the merged code of 05-14): either entries for the two new orders or a stated exception with tests of their own | J |
| B `IntegrationTests/Library/LibrarySecretLogTests.cs` | a step per changing route, with a name of a resume as the secret (silent) | J |
| B `IntegrationTests/Library/ChangeLogRouteTests.cs` | which action each route records, scope 2 | J |
| B `IntegrationTests/Resumes/` | new: routes, orders, two tabs, "stores exactly what was sent", use cases on a store in memory | I, J |
| B `IntegrationTests/OpenApi/ApiContractTests.cs`, `ArchitectureTests/Types/ContractTypeTests.cs` | operations and types of the contract | J |
| F `contract/api.json`, `src/api/generated/**` | written by the steps of `docs/workflow/verification.md`, no file by hand | J |
| F `src/api/generated-mocks.test.ts` | each new mock passes its schema | J |

### Name of the limit setting
`RateLimits:LibraryChange` becomes a name for both, such as `RateLimits:ContentChange` [ASSUMED name]. All in plan J: B `API/Protection/{RateLimitOptions,RateLimitOptionsValidator,LibraryChangeCount,LibraryChangeLimit}.cs`, B `CompositionRoot/appsettings.json` and its `docs/README.md`, B `IntegrationTests/Hosting/HostSettingsTests.cs`, B `IntegrationTests/Infrastructure/ResumeApiFactory.cs`, B `IntegrationTests/Protection/LibraryChangeLimitTests.cs`, F `playwright.config.ts` (`RateLimits__LibraryChange__PermitLimit`). In plan Q: `src/backend/docs/{testing,user-data,code-architecture}.md` and the README files of the API.

### Pages, header, page after sign-in (app)
| Place | Change | Plan |
|-------|--------|------|
| F `src/app/router.tsx` and its comment (11 → 13 routes), `src/features/resumes/index.ts` | two routes with empty pages | L |
| F `src/app/return-path.ts`, `return-path.test.ts`, `session-guards.tsx`, `session-guards.test.tsx` | Pattern 9; default `/resumes` | L |
| F `src/app/account-nav.tsx`, `account-nav.test.tsx` | "Resumes" first, current on both pages | L |
| F `src/shared/testing/screen-harness.tsx` (`appPaths`) | two paths | L |
| F `src/app/{app,focus-after-move,fresh-after-return,google-result-search,google-sign-up-route,late-answer-focus,no-connection,session-at-opening,sign-out,user-data-rule}.test.tsx` | look at each `/account`: a target after sign-in changes, a page that is opened on purpose stays | L |
| F `src/features/account/{account-pages,account-screen,google-block,ways-in-section}.test.tsx` | the same | L |
| F `e2e/account.ts`, `e2e/{google-keyboard,google-sign-in,google-start,google-ways-in,keyboard,library-profile,library-two-tabs,password-reset,session,sign-up}.spec.ts`, `e2e/library.ts` | the page after sign-in. Connecting Google still ends on `/account` | L |
| F `src/app/query-client.ts`, a new file for the question before the tab closes, `src/api/user-data.ts` | the queue is dropped with the data; `beforeunload` | M |
| F `src/app/user-data-rule.test.tsx` | the waiting changes leave with the account | M |

Files under `src/api/` that hold `/api/account` mean the route of the server and stay.

### Texts
| Place | Change | Plan |
|-------|--------|------|
| F `src/shared/i18n/locales/{en,es}/resumes.json` (new), `common.json`, `library.json`, `legal.json` | 71 new keys (1, 1, 69), 2 changed | C |
| F `src/shared/i18n/resources.ts` | the name `resumes` in four places | C |
| F `src/shared/i18n/locales.test.ts` | the list and the count of the keys of `library`; a list for `resumes`. The file has 462 of 500 lines: put the new list into a second test file | C |
| F `src/shared/legal/document-versions.ts`, `src/features/legal/legal-screens.test.tsx`, `src/api/account-calls.test.ts`, `src/api/http-client.test.ts`, `e2e/sign-up.spec.ts`; B `CompositionRoot/appsettings.json`, `CompositionRoot/docs/README.md`, `IntegrationTests/Hosting/HostSettingsTests.cs`, `IntegrationTests/Infrastructure/TestAccounts.cs` | `2027-01-draft-2` → `2027-01-draft-3` | C |
| F `src/features/library/delete-question.tsx`, its test, `{bullets-list,job-card,role-item,use-item-delete}.test.tsx`, the section tests of 05-18 to 05-20, `e2e/{library-contacts,library-jobs,library-keyboard}.spec.ts` and the specs of 05-21 | the sentence on resumes (check against the merged code of 05-18 to 05-21) | L |

### Lint, mocks, docs
| Place | Change | Plan |
|-------|--------|------|
| F `eslint.config.ts`, `docs/rules.md`, `docs/rule-matrix.md`, `tooling/proofs/resume-module-imports*`, a new doc with the table of cases, linked from `docs/rules.md` | rule F-42 | B |
| F `vitest.config.ts`, `tsconfig.app.json`, `tsconfig.test.json`, `testOnlyFiles` of `eslint.config.ts`, rows FX | only when a shared test file without `.test.` is added, such as the fixture. Let the fixture be read by production code of nobody and name it in all five places, in plan B | B |
| F `src/api/resume-mock-*.ts`, `mock-scenarios.ts`, `index.ts` | a store in the mock: list, one resume, each change, scripted failures; a fixture of 2,000 items | M |
| `src/backend/AGENTS.md`, `src/backend/docs/{user-data,testing,code-architecture}.md`, READMEs of Domain, Application, Application.Abstractions, DAL, DAL.Abstractions, API, API.Abstractions, CompositionRoot, IntegrationTests; decision record `src/backend/docs/decisions/0011-…` (0010 comes with 05-22) | stored form of a resume, scope 2 | Q |
| F `docs/README.md`; decision record `docs/decisions/0005-…`; `src/frontend/AGENTS.md` | resolver and its output, composer, queue | Q |

## Proposed Waves

Letters are names for this document only. Plans of one wave share no file. The last column names the five things of CONTEXT that only one plan of a wave may own.

| Wave | Plan | Content | Owner of |
|------|------|---------|----------|
| 1 | A | Domain: resume, rows, orders, bounds, numbers of actions, `LibraryField` | — |
| 1 | B | Resolver, table of cases, full fixture with its result, lint rule | lint settings and matrix |
| 1 | C | All texts, privacy text and version | texts |
| 1 | D | Parts of the library page to `src/shared` (Pattern 8), no change of behaviour; `docs/README.md` of the app | — |
| 1 | E1 | Capture, counter and repeat over a scope; the library moves onto it; no schema change | — |
| 2 | E2 | Tables, migration, writers, `ResumeStore`, filler (needs A, E1) | migration |
| 2 | F | Choices from the fixture: rows, place for actions, names, sentences (needs B, C, D) | — |
| 2 | G | Content from the fixture: the seam for Phase 7 (needs B, C, D) | — |
| 2 | H | The queue as a pure module with its tests (needs nothing) | — |
| 3 | I | Use cases of resumes, tested on a store in memory (needs E2) | — |
| 3 | N1 | Frame of the composer from given values: bar, links, scrolling, focus, announcements (needs F, G) | — |
| 4 | J | Routes, contract, client, name of the limit, walks (needs I) | contract and client |
| 4 | L | Two routes of the app with empty pages, header, page after sign-in, return address, the sentence in the delete question | browser-test ports |
| 5 | M | Api calls, queries, mocks, the queue joined with the account rule, the question before the tab closes (needs H, J, L) | — |
| 6 | O1 | List of resumes: form, rename, delete, lines about unsaved changes | — |
| 6 | O2 | Composer joined: reads, queue, "not found", guard test with 2,000 items | — |
| 7 | P | Browser tests of the five criteria, keyboard, narrow window, two tabs, isolation | browser-test ports |
| 8 | Q | Docs and two decision records | — |

- E1 in wave 1 takes the riskiest change of old code out of the plan with the migration. This is the difference to the proposal of CONTEXT.
- L needs the texts of C. Its backend is the one of its own tree, so the renamed setting of J does not matter to its browser tests.
- B and D both touch docs of the app: B owns `rules.md` and `rule-matrix.md`, D owns `README.md`.
- O1 and O2 both export from `src/features/resumes/index.ts`, which L made with both names. They only replace the two screen files.
- F, G and N1 need stable names of the resolver. B therefore writes `index.ts` with all types first.

## Code Examples

### A row of the stored state
```csharp
// DAL/Resumes/ResumeItemStateWriter.cs — a missing value is written as null and never left out
json.WriteString(propertyName: "item_id", value: item.ItemId);
if (item.IsShown is bool isShown) { json.WriteBoolean(propertyName: "is_shown", value: isShown); }
else { json.WriteNull(propertyName: "is_shown"); }
```
States that the experiment stored: `{"format":1,"item_id":"…","is_shown":true,"position":0}`, `{"format":1,"section":1,"position":1}`.

### What a new press takes along
```ts
const without = (older: ResumeChange, newer: ResumeChange): readonly ResumeChange[] => {
  if (older.kind !== newer.kind) return [older];
  if (older.kind === "sectionOrder" || newer.kind === "sectionOrder") return [];
  const named = new Set(newer.itemIds);
  if (older.kind === "itemOrder") return older.itemIds.some((id) => named.has(id)) ? [] : [older];
  const itemIds = older.itemIds.filter((id) => !named.has(id));
  return itemIds.length === 0 ? [] : [{ ...older, itemIds }];
};
```

### The bar grows and the rows stay
```tsx
useLayoutEffect(() => {
  const height = barRef.current?.getBoundingClientRect().height ?? 0;
  document.documentElement.style.scrollPaddingTop = `${height + 16}px`;
  if (lastHeightRef.current !== undefined && height !== lastHeightRef.current) {
    window.scrollBy({ top: height - lastHeightRef.current, behavior: "instant" });
  }
  lastHeightRef.current = height;
});
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| "Safari has no scroll anchoring" | It has; all current browsers support `overflow-anchor` | September 2026 (MDN) | A correction by hand without `overflow-anchor: none` now fails in WebKit too |
| `patterns: [{ group }]` in `no-restricted-imports` | `patterns: [{ regex }]` works in the pinned ESLint | — | "Only the own folder" is one line |

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | The split of the action numbers inside 1010, 1020 and 1030 | Pattern 2 | Stored numbers. Fix them in plan A; a test pins them |
| A2 | `items/order` with ids of own sections answers 404 | Pattern 5 | Low: the app never sends it |
| A3 | `LibraryField.ResumeName` in place of a reader of its own | Pattern 5 | Low: a name in the code |
| A4 | `RateLimits:ContentChange` as the name of the setting | Inventory | Low: nothing is deployed |
| A5 | The cached list can be read at the first drawing of the composer | Pattern 9 | The title shows "Resume" for a moment. A test decides |
| A6 | Firefox anchors, pads and fires repeated clicks as the other two do | Pattern 7 | Found by CI in plan P. The code leans on no anchoring, so the risk is small |
| A7 | The code rules allow default members in an internal interface | Pattern 2 | Three members are written out in each writer |
| A8 | Real rows cost a few times more than the rows of the experiment, which have one line and no style of the app | Pattern 6 | The guard test of 2 seconds has room for that |

## Open Questions

1. **A new press that the server will refuse while a read is missing**
   - What we know: the contract wants the press dropped when its item is gone.
   - What's unclear: nothing in the result; only whether the app looks first or the server answers 404.
   - Recommendation: let the server answer. One way through the queue instead of two.
2. **Names of the parts of Phase 5**
   - What we know: 05-01 to 05-04, 05-06 and 05-23 were merged when this was written.
   - What's unclear: the exact names and forms from 05-07 to 05-22.
   - Recommendation: before planning, read the summaries of 05-08, 05-10, 05-12, 05-13, 05-14, 05-16 to 05-21 against every "check against" of this document.
3. **Two resumes at the bound at the same moment**
   - Recommendation: accept 201, and say so in the decision record.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | backend, e2e | ✓ | 10.0.404 | — |
| `dotnet-ef` (local tool, `dotnet tool restore`) | migration | ✓ | 10.0.16 | — |
| Node, pnpm | app | ✓ | 24.22.1, 12.15.0 | — |
| Chromium, WebKit of Playwright | component and browser tests | ✓ | with Playwright 1.64.1 | — |
| Firefox of Playwright | third engine of the browser tests | ✗ on this machine | — | CI runs it |
| Ports 5081 and 5174 | browser tests | one plan per wave | — | — |

**Missing dependencies with no fallback:** none
**Missing dependencies with fallback:** Firefox: a local run uses `--project=chromium --project=webkit`; criterion 5 on three engines is proved in CI

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit v3 on Microsoft.Testing.Platform (backend); vitest 5.0.5 in browser mode, and a tooling project (app); Playwright 1.64.1 |
| Config file | `src/frontend/user-app/vitest.config.ts`, `playwright.config.ts` |
| Quick run command | see the next table |
| Full suite command | see "Phase gate" |

Backend commands run in `src/backend/resume-constructor-core`, app commands in `src/frontend/user-app`. Each worktree sets its own `COMPONENT_PORT`. A filter that matches no test ends with exit code 8.

| Area | Narrowest command that proves a change |
|------|-----------------------------------------|
| Domain | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ResumeRuleTests" "*UserLibraryTests"` |
| General capture (E1) | the same with `"*LibrarySaveTests" "*ChangeLogTests" "*ChangeLogRouteTests" "*OwnedSaveTests" "*OwnedContextTests"` |
| Tables, migration (E2) | `"*OwnedModelTests" "*MigrationChainTests" "*TimeConventionTests" "*AccountStoreTests" "*ResumeSaveTests" "*FreshHostLogTests"` |
| Routes (J) | `"*WrongUserTests" "*LibraryChangeLimitTests" "*ApiContractTests"` and the namespace `"*Resumes*"` |
| Resolver | `corepack pnpm exec vitest run --project component src/shared/resume` |
| Lint rule | `corepack pnpm exec vitest run --project tooling tooling/proofs/resume-module-imports.test.ts && corepack pnpm run check:matrix` |
| Queue | `corepack pnpm exec vitest run --project component src/api/resume-changes.test.ts` |
| Screens | `corepack pnpm exec vitest run --project component src/features/resumes` |
| Moved parts | `corepack pnpm run typecheck && corepack pnpm run duplication`, then the component project once |
| Texts | `corepack pnpm run check:translations`, `vitest run --project component src/shared/i18n src/features/legal` |
| Browser tests | `corepack pnpm exec playwright test --project=chromium --project=webkit --workers=4 e2e/resume-<name>.spec.ts` |
| Docs | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release` |

### Phase Requirements → Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| RES-01 | Create, name, tick; the library is unchanged | e2e | `playwright test e2e/resume-selection.spec.ts` | ❌ plan P |
| RES-01 | The server stores exactly what was sent, and a child under an unticked parent | integration | `--filter-class "*ResumeItemTests"` | ❌ plan J |
| RES-01 | First tick, tick of a child, taking a parent out | unit | `vitest run src/shared/resume` | ❌ plan B |
| RES-02 | Order of items and sections, for this resume only | unit, integration, e2e | the same files and `"*ResumeOrderTests"` | ❌ B, J, P |
| RES-11 | Rename, delete; 409 on an older version; the library stays | integration, e2e | `"*ResumeTests"`, `e2e/resume-list.spec.ts` | ❌ J, P |
| RES-12 | New item marked, not shown, mark leaves with a tick or "Leave out" | unit, e2e | `src/shared/resume`, `e2e/resume-new-items.spec.ts` | ❌ B, P |
| Criterion 5 | The content changes before the answer; the same after the answer, a reload and in a second browser | component, e2e | `vitest run src/features/resumes`, `e2e/resume-content.spec.ts` | ❌ O2, P |
| Queue | Order, failure, retry, refusal, account | unit | `vitest run src/api/resume-changes.test.ts` | ❌ plan H |
| Isolation | Another user gets 404 on each route, also for ids in a body | integration | `"*WrongUserTests"` | ✅ extend |
| Guard | 2,000 items, a press under 2 seconds | component | `vitest run src/features/resumes/large-resume.test.tsx` | ❌ plan O2 |

### Sampling Rate
- **Per task commit:** the command of the area, plus `pnpm run typecheck`, `pnpm run duplication` and lint of the changed files for the app, or the build for the backend (every rule is an error)
- **Per wave merge:** backend build and architecture tests; app type check, duplication and the component project once
- **Phase gate:** `dotnet test --solution ResumeConstructor.Core.slnx -c Release --no-build` and `pnpm check:full`, once; afterwards only what failed. On this machine some tooling proofs fail for reasons of the machine (notes of Phase 5), so the steps of `pnpm check` run one by one

### Wave 0 Gaps
- [ ] `src/shared/resume/` fixture: a full library, a full resume, the written result (plan B)
- [ ] `IntegrationTests/Infrastructure/ResumeFiller.cs` (plan E2)
- [ ] A mock store of resumes with answers that can be held back and failed (plan M)
- [ ] `e2e/resume.ts`: steps to create and open a resume (plan P)

No framework has to be installed.

## Security Domain

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no change | the session of Phase 2 |
| V3 Session Management | yes | changes stop when the account changes; 401 marks the session stale; sign-out is never held |
| V4 Access Control | yes | owner filter, `OwnerCheck`, owner in every key and foreign key, the common 404, `WrongUserTests` over each route and each id in a body |
| V5 Input Validation | yes | bounds in the domain (name 200, 500 ids, whole lists), the body bound, zod on each answer |
| V6 Cryptography | no | — |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| A resume id or item id of another account | Information Disclosure, Tampering | The common 404; the two-column foreign key refuses the row even without a filter (tried) |
| `libraryId` of another account in a create | Tampering | Compared with the account of the session; 404 |
| Waiting changes sent in the session of the next person | Tampering | `dropAll()` inside `dropUserData`; a late answer is ignored |
| A name of a resume that stays visible for the next person | Information Disclosure | Keys under `userDataKey`; no name in the browser history |
| A return address that leads to another site | Spoofing | Anchored pattern with hexadecimal digits and hyphens only; all else by equality |
| A script address in a link of the content | Elevation of Privilege | `FormattedText` and the check of the scheme |
| A flood of ticks | Denial of Service | One count per account for library and resumes, 429; bound of 500 ids and of the body; 200 resumes |
| Names and ids in the log | Information Disclosure | No content in a log line; `LibrarySecretLogTests` gets a step per route |
| A change without a record | Repudiation | The capture refuses a save without an action or with a row of another scope |

## Project Constraints (from CLAUDE.md)

From `CLAUDE.md`, which is `AGENTS.md`, and the docs it links:

- Rules are enforced by tools. Never weaken a check; fix the code or record an exemption with its reason at the place the rule names.
- Repository docs are tool-neutral. They name no tool for planning and nobody's assistant.
- Every change goes through a feature branch and a pull request, and the repository owner merges.
- Use "versions" (v1, v2), never the other word for a first release.
- Each relative link points at something that exists, with the same casing. Every doc is reached from the root guide. Each `CLAUDE.md` is the single line `@AGENTS.md`. A decision record is `NNNN-short-name.md` with `Status:`, Context, Decision and Consequences.
- Backend: every argument is named, no primary constructors, one type per file, XML docs; a type has at most 20 methods, 15 fields and 500 lines, a member 60 lines, a line 120 characters. No raw SQL, no bulk write, no switched-off filter. One scaffolded migration, not edited.
- App: function bodies of at most 60 lines without comments, at most 3 optional props, kebab-case, named exports, TSDoc on each export, one `index.ts` per module, texts only in the translation files, no raw HTML, exact versions of packages.
- A changed contract is brought into the app in the same pull request by the steps of `docs/workflow/verification.md`.

## Sources

### Primary (HIGH confidence)
- Experiments of 2027-01-02 in throwaway copies, all deleted: EF Core 10.0.16 with the backend at `705d63a`; `@tanstack/query-core` 5.105.0; React 19.3.1 in Chromium and WebKit of Playwright 1.64.1; TypeScript 6.0.3 with the router 1.170.46; ESLint 10.13.0
- The repository: `ResumeConstructor.Core.DAL/{ChangeLog,Library,Persistence}`, `Application/Library/LibraryChangeRunner.cs`, the integration tests named above, `src/frontend/user-app/{eslint.config.ts,src/api,src/app,src/features/library}`
- `.planning/phases/05-library-sections/`: the plans 05-06 to 05-22, `05-RESEARCH.md`

### Secondary (MEDIUM confidence)
- https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/overflow-anchor: values, available since September 2026
- https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/scroll-padding-top: widely available since April 2021
- https://tanstack.com/query/v5/docs/framework/react/guides/mutations: scopes of mutations

### Tertiary (LOW confidence)
- None used without a mark in the Assumptions Log

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - nothing new, versions read from the repository
- Architecture: HIGH for storage, queue, drawing and scrolling, which were tried; MEDIUM for the parts of Phase 5 that were not merged
- Pitfalls: HIGH - seen in the experiments or read in the code; Pitfalls 8 and 9 are reasoned from the code

**Research date:** 2027-01-02
**Valid until:** the merge of Phase 5, then check every "check against the merged code" once; the rest 30 days
