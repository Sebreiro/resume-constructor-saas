# Phase 4: Library core - Research

**Researched:** 2027-01-01
**Domain:** owned data and change log on EF Core 10 with SQLite; a closed rich-text field in React 19; the published contract
**Confidence:** HIGH for the backend and the contract (measured), HIGH for the editor on Chromium and WebKit, MEDIUM for the editor on Firefox (CI has to prove it)

"Measured" below means: run on 2027-01-01 on this machine in a scratch clone of the branch or in a small project with
the same package versions. The scratch copy is deleted; the code that matters is repeated here.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

### Ownership and isolation
- Every table that holds user data has the column `account_id` (the account's `Guid`, never null), also the tables of child rows and of the change log. It is a foreign key to `account`, and the rows are deleted with the account. The name follows the tables of Phases 2 and 3; the research calls it `user_id`. — **Reversibility:** one-way — every later table, the export and deletion of Phase 20 and the row-level security policies of Phase 33 read this one column.
- A foreign key between two user-owned rows carries the owner too: (`account_id`, `parent_id`) points at (`account_id`, `id`). So the database itself refuses a row that points at another account's row, also when a query filter was missed. Phase 6 points from a resume at a library item in the same way. — **Reversibility:** costly — the keys and the foreign keys of every later user-owned table follow it.
- An owned entity implements one interface, and the context itself puts the query filter on every entity that implements it, as a named filter of EF Core 10 called `owner`. No mapping class writes the filter, so none can forget it. The filter compares `account_id` with the owner the context was opened for. A context opened with no owner reads no owned row and saves none. — **Reversibility:** costly — every query of every later phase passes through this filter, and Phase 33 proves row-level security with exactly this filter switched off.
- The owner is passed on openly: API reads the account id from the session cookie, every use case and every port that touches user data takes it as an argument, and one type in DAL opens a context for an owner. There is no ambient 'current user' service. So a background job names its owner the same way, and Phase 33 has one place to set the owner of a transaction. Contexts are not pooled, because a pooled one could carry an owner over. — **Reversibility:** costly — every port and use case of the later phases has this shape.
- On save the context throws when a new, changed or deleted owned row belongs to another account than the owner of the context, and when `account_id` of a stored row changes.
- The check of success criterion 4 is an integration test that walks the EF Core model. Every mapped table is either owned (the column `account_id`, not null, the foreign key to `account` with the delete rule, and the filter `owner`) or on a short list in the test, each entry with its reason. Today the list holds the six tables of Phases 2 and 3 (`account`, `account_consent`, `account_mail_stamp`, `account_login`, `outbox_message`, `data_protection_key`), which are read before a user is known or by a worker. A sample model with a missing column and one with a missing filter prove that the check fails. Nothing of the library may be put on the list.
- The banned-API list of the production projects grows, openly, in `BannedSymbols.Layers.txt` and its docs. Both forms of `IgnoreQueryFilters` are banned, because they switch the isolation off. `ExecuteUpdate`, `ExecuteDelete` and their async forms are banned, because they write without the change log and without the owner check on save. The eight uses that exist in the e-mail queue and the account stores touch no user-owned table; each gets a recorded suppression with that reason. Tests keep both, because they look at the rows of every owner and at marked rows, and 17 tests use bulk writes today to set up a case. No existing entry is weakened.
- A request for an item that does not exist, is deleted or belongs to another account gets one and the same answer: `404` as a problem body with one new problem code. The same holds for an id inside a request body, such as an id in an order list. The body is checked before the item is looked up, so a wrong body answers `400` for every id alike, and no answer tells that an id exists.
- The wrong-user test reads the mapped routes of the host, as `RequestHeaderTests` does. For every route under `/api/` that needs a session it calls the route as a second user with the ids of the first user, in the address and in the body, and expects `404` and unchanged rows of the first user. `GET /api/library` takes no id and must show only the second user's own data; it is the only such route. A new route with no entry in the test's table of sample bodies fails the test, so no later route is forgotten.
- The web app drops every cached answer that holds user data when the session ends and when another account signs in, whatever way the session ended. Today the sign-out replaces only the session answer in the query cache, which was enough while the cache held nothing else. Every answer with user data carries `Cache-Control: no-store`.

### Library items: identity, kinds and order
- The identity of an item is a version 7 `Guid`, made by the server from the injected `TimeProvider`, as the account id is. A client never chooses it. It never changes when the item is edited or moved, it is never used for another item, and an undo of a delete (Phase 16) brings the item back under the same id. — **Reversibility:** one-way — resumes (Phase 6), rewordings (Phase 8), derived resumes (Phase 9), releases, the compare and the change log all refer to an item by this id.
- Everything a resume can later tick is one kind of item in one table, `library_item`: contact, job, role and bullet now, the other kinds in Phase 5. EF Core maps it as one class hierarchy in one table. The shared columns are `id`, `account_id`, `kind`, `parent_id`, `position`, `version`, `created_at` and `deleted_at`; the fields of a kind are typed columns of the same table. A resume therefore points at any kind with one real foreign key, and one filter and one change log cover every kind. The fields are not one JSON document, because raw SQL is banned in migrations, so a stored document could not be reshaped after the launch. — **Reversibility:** costly — every later kind, the selection of a resume and the change log build on this table.
- The tree: a contact and a job have no parent, the parent of a role is a job, and the parent of a bullet is a role. The server refuses any other parent. Moving a role to another job, or a bullet to another role, is not built; it would change `parent_id` and never the id.
- The order of a list (the items of one kind under one parent) is a whole number, `position`, on each item. A list is read by `position` and then by `id`. A new item goes to the end. A reorder sends the ids of the whole list in the new order, and the server rewrites only the positions that change. Text keys between two items are not used, because SQLite and PostgreSQL sort text differently. There is no unique index on the position, because swapping two rows would break it half-way. — **Reversibility:** costly — every later list of the library and of a resume, and the undo of a move, use the same form.
- The library order is the user's own order; a resume keeps an order of its own from Phase 6 on. The library is never sorted by date by itself. (run default, see QUESTIONS.md)
- Deleting an item marks it and everything under it with one moment in `deleted_at`, in one change. A second named query filter, `deleted`, keeps marked rows out of every read. The rows stay until the account is deleted, or until Phase 16 sets how long history is kept. So no reference from a resume breaks, and an undo is exact. No foreign key between items deletes rows by itself. (run default, see QUESTIONS.md) — **Reversibility:** costly — Phase 6 decides on it what a resume shows for a deleted item, and Phase 16 builds the undo of a delete on it.
- The profile is not an item, because a resume always has it: a table `profile` with one row per account, whose key is `account_id`. It holds the full name, as one field with no split into first and last name, and the location as free text. The name is required and the location is not. Phase 11 adds the photo and the personal fields to it.
- Contacts are items in one list: a type (`Email`, `Phone`, `LinkedIn`, `GitHub`, `Website`, `Other`), a value, and a label that only the type `Other` has and needs. Several contacts of one type are allowed. So a resume can later leave out the phone number, and the anonymized variant of Phase 11 knows what each contact is. An e-mail contact is checked as the sign-up address is, a phone number only by its length, and the other types as link addresses. (run default, see QUESTIONS.md) — **Reversibility:** costly — stored rows and the contract; fixed columns for e-mail and phone could not be ticked by a resume.
- A job has a company (required) and a one-line description (optional). A role has a title and a start (required), an end and a location (both optional). A job always has at least one role: it is made together with its first role in one save, and the server refuses to delete the last role with a problem code of its own. (run default, see QUESTIONS.md)
- The dates of a role are not moments: each is a text `YYYY-MM` or `YYYY`, in the contract and in the database, with no day and no time zone. A missing end means that the role is current. The year lies between 1900 and 2100, and an end before its start is refused, compared by year only when one of the two has no month. A future date is accepted; Phase 18 warns about it. — **Reversibility:** costly — stored values and the contract; the computed years of Phase 19, the date formats of Phase 11 and the date checks of Phase 18 read this form.
- The Domain project is created now, as Phases 1 and 2 foresaw for the first domain type. It holds the library items, the profile, the formatted text, the partial date and the rules the server checks (limits, parents, dates, link addresses), and it uses the base class library only. DAL maps these classes, and the ports of `DAL.Abstractions` may take and return them, as the layer graph allows. What a resume prints is not decided there: the resolver stays in the browser. — **Reversibility:** costly — every later kind of item is added in this shape, through four projects.
- The language slot that PROJECT.md asks for is one nullable column `language` on `library_item` and on `profile`. It stays empty in v1 and appears in no answer and on no screen. Texts in a second language (a later version) become rows of a table of their own that name the item and a language, so nothing of the identity, the order or the selection changes then.
- Bounds against misuse, as constants of Domain with a copy in the app: 200 characters for a name, a company, a title, a location and a label; 300 for the description of a job; 50 for a phone number; 1,000 for a link address; 2,000 for the text of a bullet; 200 items in one list and 2,000 items in one library, deleted ones not counted. A full list or library is refused with a problem code of its own. These are technical bounds and no plan limits. (run default, see QUESTIONS.md)

### Bold text and links in a bullet
- A bullet is stored as a list of runs, not as HTML and not as Markdown. A run has a text, a flag for bold and an optional link address. The contract carries the list as typed objects, and the database holds it as JSON in one plain text column, written and read by hand in DAL. So no reader needs a parser, no character needs an escape, and the preview, the PDF, the DOCX, the compare and the AI read one form. — **Reversibility:** costly — the stored text of every bullet, later also of summaries and rewordings, and the contract. New marks or a computed value (Phase 19) are added as new members of a run.
- There is one canonical form, which the server makes before it stores: neighbours with the same marks are joined, empty runs are dropped, blanks at both ends are removed, and white space inside is single spaces. A bullet is one paragraph: a line break becomes a space. Two bullets that look the same are therefore stored the same, which the notice of Phase 8 and the compare of Phase 15 need. The app shows what the server answered, not what it sent.
- A text of the library never holds a control character, U+0000 or half of a surrogate pair; the server refuses it with a field error. PostgreSQL cannot store the last two.
- A link address is stored only when it is an absolute address with the scheme `https`, `http` or `mailto`, with a host (or an address for `mailto`), no user name or password in it, no white space and no control character. Everything else, such as `javascript:` and `data:`, is refused. A contact link allows `https` and `http` only. The server is the authority, with one rule in Domain. The app adds `https://` to an address typed without a scheme, before it checks. — **Reversibility:** costly — later outputs (PDF, DOCX) print these addresses as live links and trust the stored form.
- The app shows runs as React elements: text, `strong` and a link. Before it makes a link it checks the scheme of the stored address again, and shows plain text when the check fails. Links open in a new tab with `noopener noreferrer`.
- A new frontend rule, with its matrix row and its proof, forbids raw HTML in the app: no `dangerouslySetInnerHTML` and no assignment to `innerHTML` or `outerHTML` in `src/`. No rule of today covers it, and from this phase on the app shows text that users typed.
- Bullets are edited in a small text editor with a 'Bold' button, a 'Link' button and the usual keys, built on Tiptap with a closed schema: one paragraph, bold and link, and the editor's own undo. A paste keeps only text, bold and allowed links. The user sees no markup signs. Every Tiptap package is pinned to the same exact version, `3.35.1`, the newest one older than thirty days. Only one shared module of the app imports it, kept so by lint, and turns its document into runs and back. (run default, see QUESTIONS.md) — **Reversibility:** costly — a new dependency of the app that Phase 5 (summaries) and Phase 8 (rewording) use too; the stored form does not depend on it.
- Before the editor is built, the first plan that needs it proves the package: its type files pass with `skipLibCheck` off, it writes no inline style element (its own style injection is switched off, because Phase 7 adds a page security policy), and it works on Chromium, Firefox and WebKit. If it fails, the ProseMirror packages under it are used directly; if they fail too, a plain text field with the two buttons. Neither changes the stored form.

### Saving: the change log and two tabs
- One action of the user is one request, one transaction and one change set. A save writes the changed rows and the change set together, or nothing.
- The change log is two append-only tables, both owned. `change_set` has one row per save: its scope (the library now, a resume from Phase 6 on), the id of the scope (the account id for the library, the resume id later), its number inside the scope, the action as a stable code (for example 'bullet edited' or 'jobs reordered') and the time. `change_entry` has one row per touched item: the change set, the kind and the id of the item, and its state before and after as JSON text. 'Before' is empty for a new item and 'after' for a deleted one. — **Reversibility:** costly — Phase 6 writes resume changes into the same tables, Phase 16 shows and undoes them, Phase 20 exports them, and an entry that was not written can never be made later.
- A state holds every stored field of the item, with its parent, its position, its version and a number for the format of the state, so it can be put back without reading any other row. A move records each item whose position changed. A delete records the item and everything under it.
- The states are captured in one place: when a context saves, it compares the tracked rows of every recorded entity with what was read and writes the entries itself. The use case gives only the action code. A save that changes a recorded row without an action code throws. So no feature can forget the log and none writes it by hand. This settles the open point of the research between 'the command writes its inverse' and 'the data layer builds the images'. — **Reversibility:** costly — every later write of the library and of resumes goes through this one way of saving.
- The model check of the isolation covers the log too: every owned table is either recorded or on a second short list with its reason; today that list holds the tables of the log itself and the counter row of a library.
- No code changes or deletes a row of the log: its entities have no method for it, and the context throws on a changed or deleted log row. Only the deletion of the account removes them.
- A library has one counter row, in the table `library`, with the key `account_id` and a `revision`. Every save raises the revision by one on the value it read, and the change set takes the new value as its number. So the changes of one library have a strict order that does not depend on a clock, and two saves at the same moment cannot both hold. The one that loses is done again on the fresh state, a fixed number of times, as the account stores of Phase 2 do. The row is made with the first change, never at sign-up, because an unverified account holds no user data. A resume gets a revision of its own in Phase 6.
- A save that changes nothing writes no change set, raises no number and answers as a success.
- Nothing of the log is shown in this phase, and nothing is removed from it. How long history is kept is decided in Phase 16. (run default, see QUESTIONS.md)
- Two tabs: every item and the profile have a `version`, a whole number that the server raises when the item's own fields change, and not when the item moves. An edit and a delete carry the version the user saw. When it is not the stored one, nothing is saved and the answer is `409` with a problem code of its own. The form keeps what was typed, says that the item was changed in another tab or on another device, and offers two actions: take the saved text, or save mine over it. The app never picks by itself. (run default, see QUESTIONS.md) — **Reversibility:** costly — the contract of every later edit has this member, and Phase 16 refuses an undo by the same number.
- The first save of a profile carries no version, because the user saw none: `version` of `PUT profile` is optional. When it is left out and a profile exists already, the answer is the `409` of a changed item, and when it is given and no profile exists, the answer is the same `409`. So a profile that was made in another tab meanwhile is never overwritten unseen.
- Foreign keys between two user-owned rows use `DeleteBehavior.NoAction`, and only the key to `account` cascades. With `Restrict` SQLite refuses the deletion of an account that has a library. A test deletes an account with a full library and finds no row left.
- A reorder carries no version. It must name exactly the items of the stored list. An id that is unknown, deleted or of another account answers the common `404`; a list that leaves out an item, because one was added in between, answers `409` with a code of its own. The app does the same after both: it loads the list again and says so. Two reorders of an unchanged list: the later one holds, because no text is lost and both are in the log.
- An edit of an item that was deleted in another tab answers the common `404`; the form keeps the typed text and says that the item is no longer in the library.

### Routes and screens
- `GET /api/library` answers the whole library of the signed-in user in one answer: the profile (left out while there is none), the contacts, and the jobs with their roles and bullets, each list in its order and each item with its id and version. There is no route that reads one item. — **Reversibility:** costly — the resolver of Phase 6 builds every resume from this answer.
- Changes are one route per kind and action, under `/api/library/`: `PUT profile`; `POST contacts`, `PUT` and `DELETE contacts/{contactId}`, `PUT contacts/order`; `POST jobs`, `PUT` and `DELETE jobs/{jobId}`, `PUT jobs/order`; `POST jobs/{jobId}/roles`, `PUT jobs/{jobId}/roles/order`, `PUT` and `DELETE roles/{roleId}`; `POST roles/{roleId}/bullets`, `PUT roles/{roleId}/bullets/order`, `PUT` and `DELETE bullets/{bulletId}`. An add and an edit answer `200` with the stored item; a delete and a reorder answer `204`. A delete carries the version in the query of its address. An id that is no `Guid` is an unknown path. — **Reversibility:** costly — the published contract and the generated client; Phase 5 adds its kinds in the same shape.
- The answer of `GET /api/library` names the library by an id, `libraryId`, which is the account id, as the scope id of the change log is. The three routes that name no stored item, `PUT profile`, `POST contacts` and `POST jobs`, carry it in the body, and the server answers the common `404` and stores nothing when it is not the library of the session. So a form that was opened for one account can never save into another one, when another tab of the same browser signed in to a different account meanwhile; the version of the profile alone would not stop it, because two accounts can have the same number. Every other changing route names an item or a parent of the account and has this answer already. The app asks the session again after such an answer, and the rule for another account drops the page and loads the library of the account that is signed in. — **Reversibility:** costly — the published contract; Phase 5 and Phase 6 give their adds the same member.
- Every changing route of the library takes one shared limit, counted per account and not per address: 600 changes in 10 minutes, set by `RateLimits:LibraryChange`. Each change writes a change record that is kept, so without a limit one signed-in account could fill the database without end; a person who types cannot reach the number. The answer is the `429` of the other limits and the app shows its Phase 2 text. `GET /api/library` has no limit. The limit is applied after the session is known, on the group of changing routes: the limiter of the address limits runs before the sign-in of a request is read, and a policy placed there would count all accounts together and lock everyone out at once. The address limits keep their place. — **Reversibility:** reversible — one setting and one policy.
- An edit sends every own field of the item, not a part of it. A field error names a nested member by its path with dots, such as `role.title` for the first role of a new job; the published-contract rule gets that sentence.
- Every request of this phase fits the body limit of 16384 bytes, so the limit does not change: one item per request, and a bullet has at most 80 runs and at most 4,000 characters in its text and link addresses together. More is a field error.
- The library is one page, `/library`, which needs a session and is listed in `returnPaths`. It has a part for the profile with the contacts and a part for the work experience. The page header shows a link 'Library' to a signed-in user. After sign-in the user still arrives on the account page; that is decided again in Phase 6, when the list of resumes exists. (run default, see QUESTIONS.md)
- Each item is shown as text with its actions, and is edited in place in a small form of its own with 'Save' and 'Cancel'. Nothing is saved while typing; the owner placed that after v1.
- A list is reordered with the buttons 'Move up' and 'Move down' on each item. They work with the keyboard, by touch and on every browser, and need no dependency. Focus stays on the moved item, and the new place is announced. Drag and drop is not built. (run default, see QUESTIONS.md)
- A delete asks for a confirmation in place, in the item itself, and says what goes with it ('this job with 2 roles and 9 bullets'), because there is no undo on screen before Phase 16.
- Month and year are entered with a list of months (with an empty choice) and a field for the year; 'I work here now' stands for no end. The browser's own month field is not used, because not every browser has a picker for it.
- No form library and no component library is added, which settles open question 35 for this phase: each form holds one item with at most seven fields, and the parts of Phase 2 serve it. (run default, see QUESTIONS.md)
- The draft privacy policy states the new facts in both languages: the product stores the profile, the contacts and the work history a user enters, and keeps earlier and deleted wordings as the history of changes until the account is deleted. Its version name changes in the backend setting and in the app's constant together.
- No content of a library reaches a log: no name, no contact, no text of an item. A log line names an account and an item by their ids.
- Every screen text of this phase is in the translation files in English and Spanish, as drafts, under the rules of Phase 1.

### Decided autonomously
- [Ownership and isolation] Q: "Where do the filter and the check on save live?" → Selected: "In the context, set up once for every entity that implements the owner interface; the type that opens a context for an owner is the only way to get one for user data" — it is local to the persistence folder of DAL
- [Ownership and isolation] Q: "How does the web app drop the data of the last user?" → Selected: "Every query that holds user data has a key under one common prefix, and one rule beside the query client removes them when the session answer turns to signed out or to another account" — it is one rule in the app shell
- [Ownership and isolation] Q: "What does a library route answer when the account of the session is gone?" → Selected: "401 with the code NotSignedIn and the end of the session, as every route that needs a session does; the read asks for it too and does not answer an empty library" — it is an existing rule applied to new routes
- [Library items: identity, kinds and order] Q: "How are the numbers of an enum stored?" → Selected: "As whole numbers with pinned values, as the document kinds of Phase 2 are; a value is only added" — Phase 33 makes the schema again before any user exists
- [Library items: identity, kinds and order] Q: "How does a use case change the library?" → Selected: "It loads the library of the owner, applies one change through the domain classes, which check the rules, and saves; a library is at most 2,000 small rows" — the loading is inside the store and can be narrowed without a change of a port
- [Bold text and links in a bullet] Q: "Where does the code for formatted text live in the app?" → Selected: "In a shared module of its own, with the display of runs, the editor and the change between the two, because Phases 5, 6 and 8 use it" — a module can be moved
- [Saving: the change log and two tabs] Q: "How are the states written and read?" → Selected: "By hand-written mapping to a JSON text with a format number, in one class per kind, with System.Text.Json; no entity is serialized directly" — a new format gets a new number and a reader, and old rows stay as they are
- [Saving: the change log and two tabs] Q: "How does the app show a change?" → Selected: "After a successful call it asks the library again and shows the answer; a reorder shows the new order at once and goes back when the call fails" — it is local to the calls of the api module
- [Saving: the change log and two tabs] Q: "What happens to an open form when the library is loaded again?" → Selected: "The form keeps its typed values and the version it was opened with" — it is local to the form
- [Routes and screens] Q: "How do the forms of two features share their code?" → Selected: "The parts of Phase 2 that are not about accounts (running a request of a form, the error lines, the texts of a field error) move from the account feature into a shared module, because one feature may not import another and the duplication check fails on a copy" — files can be moved
- [Routes and screens] Q: "Where does the new app code live?" → Selected: "A feature folder src/features/library, the calls and the library query in the api module, one new translation namespace" — folders can be moved
- [Routes and screens] Q: "Which decision records are written?" → Selected: "Backend 0008 (ownership and isolation) and 0009 (library items, the change log and versions); frontend 0004 (formatted text: runs, the editor, no raw HTML)" — a record is a document, and a later record can supersede it
- [Routes and screens] Q: "Which proof belongs to which success criterion?" → Selected: "1, 2 and 3: a browser test each on the real backend that adds, edits, reorders, deletes, reloads and reads the same again, with bold text and a link for the bullets; 4: the wrong-user test over every route, the model check with its two bad samples, a test that a context without an owner reads nothing, and a browser test in which a second user signs in on the same browser and sees an empty library; 5: a test over every changing route of the library that finds exactly one change set with the right states, a test that a failed log write stores nothing at all, and tests that an id stays the same after an edit and a move" — tests can be added or moved without touching the product

### Claude's Discretion

The plan may choose these freely, inside the decisions above:
- The names: the owner interface, the types that open a context and that save, the ports, the use cases, the DTOs, the operation names and the tag, the new problem codes, the action codes, the translation keys, the shared modules of the app.
- How the use cases and stores are split by kind, inside the limits of members per type.
- Whether the capture on save is an override of the context or an interceptor of EF Core.
- The columns of the two log tables beyond the ones named, their indexes, and the index that serves the read of a library.
- How many times a save is done again after it lost against another one.
- The Tiptap packages that the closed schema needs, and whether the editor is loaded only with the library page.
- The layout and the CSS of the library page, with the existing tokens and `shared/ui`; which new parts `shared/ui` gets (a select field, a text area, a small button row).
- Whether leaving the page with unsaved text asks first.
- The wording of the draft texts, and the new version name of the privacy policy.
- Which docs are split or joined, and the file names of the records, inside the documentation rules.

### Deferred Ideas (OUT OF SCOPE)

- Summaries, skills, education, spoken languages, projects, certifications and the custom section: Phase 5, in the same table, routes and editor.
- What a resume shows for a library item that was deleted, 'used in these resumes' before a delete, and the mark for a new item (`created_at` is stored for it): Phase 6.
- The page a user reaches after sign-in: Phase 6.
- Drag and drop for lists, and a component library for it: when the composer of Phase 6 needs it, or when the owner asks; the order routes stay the same.
- Moving a bullet to another role and a role to another job: not in the requirements of v1.
- Photo and personal fields: Phase 11.
- The history screen, undo, the source of a change (the user, an undo, the AI) in the change set, how long history is kept, and removing deleted items for good: Phase 16. Phases 21 and later add the AI as a source.
- Warnings about future dates, gaps and long bullets: Phase 18.
- Computed values inside a text, as a new member of a run: Phase 19.
- The export and the deletion of every owned table: Phase 20; its check can walk the same model as the isolation check.
- Row-level security on `account_id`, the same tests with the filter `owner` switched off, and two saves at the same moment: Phase 33.
- A page security policy: Phase 7.
- Saving while typing, a trash with restore, texts in more than one language, and accessibility to WCAG 2.1 AA: after v1.
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| LIB-01 | User can enter and edit a profile: name, location and contacts (e-mail, phone, and links) | Table `profile` and the kind `contact` of `library_item` (Pattern 1, 2); `PUT profile` with a nullable `version` (Open Question 1); contract shapes (Pattern 6) |
| LIB-03 | User can add, edit, reorder and delete jobs; a job has a company, an optional description and roles | One hierarchy in one table with a self-reference (Pattern 2); save with retry (Pattern 4); order route, nested request (Pattern 6) |
| LIB-04 | User can add, edit, reorder and delete the bullets of a role, with bold text and links | Runs as JSON in a text column (Pattern 5); editor with a closed schema (Pattern 7); display without raw HTML (Pattern 8) |
| ACCT-07 | User can see and change only their own data; another user's item answers "not found" | Filter `owner` from the context instance (Pattern 1); composite foreign keys (Pattern 2); wrong-user test and model check (Validation Architecture); `libraryId` (Pattern 6) |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

`CLAUDE.md` imports `AGENTS.md`. The directives that bind this phase:

- Rules are enforced by tools. Never weaken a check; fix the code or record an exemption with its reason where the rule says.
- Repository docs are tool-neutral and name no AI tool. Use "versions" (v1, v2), never "MVP".
- Every change follows the git workflow: feature branch, pull request, the owner merges.
- Every relative link points at an existing file with the same casing; every doc is reached by links from `AGENTS.md`;
  each `CLAUDE.md` is the one line `@AGENTS.md`; a decision record is `NNNN-short-name.md` with `Status:`, Context,
  Decision and Consequences.
- Backend: only DAL references EF Core; raw SQL and `EnsureCreated` are a build error; consumers reference only
  `.Abstractions` projects and Domain; no service location outside CompositionRoot; every argument named; 60-line bodies,
  500-line files, 20 methods and 15 fields per type; 120 columns; no comments in bodies; implicit usings are off.
- Frontend: `pnpm check` rules F-01 to F-38; features do not import each other; a module is imported through `index.ts`;
  screen text only from the translation files, English and Spanish; no `default` export; at most 3 optional own props.
- Coverage gates stay: backend 90% lines and 80% branches, components 90% lines and 80% branches.

## Summary

Every risky point of the phase was measured and holds, with four results that change how the plans must be written.
(1) The foreign keys between items, and from a change entry to its change set, must use `DeleteBehavior.NoAction`.
With `Restrict`, which reads like the natural choice for "no foreign key between items deletes rows by itself", SQLite
refuses to delete an account that has a library, and the existing removal of an unverified account would break in the
same way. (2) Two saves at the same moment show up as a plain `DbUpdateException` (a unique violation on the number of
the change set) and not as `DbUpdateConcurrencyException`, so the retry catches the base type. (3) A `null` inside a
list of a request body passes the JSON contract and reaches the handler, where it caused a 500. (4) A Tiptap schema
with one paragraph silently drops everything after the first block of a paste; a function of ten lines fixes it.

EF Core 10 named filters do what the decisions need: one loop in `OnModelCreating` gives every owned root the filter
`owner`, the owner is a parameter of each query, one cached model serves all accounts, and a context with no owner gets
`WHERE 0`. Tiptap 3.35.1 passes the type check with `skipLibCheck: false`, writes no `<style>` element and no `style`
attribute of its own with `injectCSS: false`, and works on Chromium and WebKit, also under a strict content security
policy. Eight packages are enough, and the extension for links is not one of them. Loaded lazily it costs about 98 kB
gzip in a chunk of its own, so the start of the app does not grow.

The contract needs no new mechanism. Nested objects, lists of runs, dates as text and a version in the query of a
`DELETE` come out of the published document and the generated client as typed members.

**Primary recommendation:** build in this order: Domain, owned context with its model check and bans, change log with the
retrying save, then routes, then the app; use `NoAction` for every foreign key that does not point at `account`.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Isolation by owner | Database / Storage (DAL context, keys) | API (reads the account id from the cookie) | One place for every query; the API only passes the id on |
| Rules of an item (limits, parents, dates, links, canonical runs) | API / Backend (Domain) | Browser (same limits for quick feedback) | The server is the authority |
| Change log and revision | Database / Storage (DAL, on save) | Application gives the action code | No feature can forget it |
| Order of a list | API / Backend | Browser shows the new order at once | The server compares the ids with the stored list |
| Two tabs (version, 409) | API / Backend | Browser keeps the typed text and asks | The browser cannot know the stored version |
| Formatted text editing and paste cleaning | Browser | API cleans and checks again | A paste is a browser event; the stored form is the server's |
| Dropping the data of the last user | Browser (app shell, query client) | API sends `no-store` | The cache lives in the browser |
| What a resume prints | Browser (Phase 6) | — | Not in this phase |

## Standard Stack

### Core

| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| `Microsoft.EntityFrameworkCore.Sqlite` | 10.0.16 (already pinned) | Named query filters, composite keys, hierarchy in one table | In the repository; named filters arrived with EF Core 10 [CITED: learn.microsoft.com/en-us/ef/core/querying/filters] |
| `@tiptap/core` | 3.35.1 | The editor | Locked; published 2026-11-27 [VERIFIED: npm registry] |
| `@tiptap/pm` | 3.35.1 | ProseMirror, one shared copy; the paste function needs `@tiptap/pm/model` | Peer of every Tiptap package [VERIFIED: npm registry] |
| `@tiptap/react` | 3.35.1 | `useEditor`, `useEditorState`, `EditorContent` | Peer range of React includes `^19.0.0` [VERIFIED: npm registry] |
| `@tiptap/extension-document` | 3.35.1 | Root node, narrowed to one paragraph | Needed by the schema |
| `@tiptap/extension-paragraph` | 3.35.1 | The one block | Needed by the schema |
| `@tiptap/extension-text` | 3.35.1 | Text | Needed by the schema |
| `@tiptap/extension-bold` | 3.35.1 | Bold and its keys | Needed by the schema |
| `@tiptap/extensions` | 3.35.1 | Undo, imported from `@tiptap/extensions/undo-redo` | The package of undo in version 3; the subpath is about 5 kB gzip smaller than the root import (measured) |

No new NuGet package. Domain references nothing.

### Supporting

Nothing else. No package for drag and drop, forms, dates or HTML cleaning.

### Alternatives Considered

| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| A link mark of about 20 lines | `@tiptap/extension-link` 3.35.1 | It adds `linkifyjs`, 13 kB gzip (measured), and the attributes `target`, `rel`, `class` and `title`. Its built-in check also allows `ftp`, `tel`, `sms`, `cid` and `xmpp`, and it links while typing and on a click unless each option is switched off. The closed schema wants one attribute, `href`, and three schemes. Use the own mark |
| The separate packages | `@tiptap/starter-kit` | Brings 24 packages for headings, lists and code that the schema forbids |
| Tiptap | The ProseMirror packages directly (locked fallback) | 64 kB gzip instead of 97 kB (measured), but the React mount is then written by hand. Not needed: the proof passed |
| Override of `SaveChanges` | `SaveChangesInterceptor` | See Pattern 3 |

**Installation** (from `src/frontend/user-app/`, run once by one plan):

```bash
pnpm add --config.minimumReleaseAge=43200 @tiptap/core@3.35.1 @tiptap/pm@3.35.1 @tiptap/react@3.35.1 \
  @tiptap/extension-document@3.35.1 @tiptap/extension-paragraph@3.35.1 @tiptap/extension-text@3.35.1 \
  @tiptap/extension-bold@3.35.1 @tiptap/extensions@3.35.1
```

What changes: `package.json` gets 8 exact entries under `dependencies`. `pnpm-lock.yaml` gets about 30 packages. The
measured run also had `@tiptap/extension-link`: 33 packages and 335 lines. The ProseMirror packages are ranges inside
`@tiptap/pm`, so only the lock file pins them. The flag asks for versions older than 30 days and gave `prosemirror-view`
1.44.0 and `prosemirror-model` 1.25.13; without it pnpm may take `prosemirror-view` 1.46.0, which is 5 days old. Give the
age only on the command line: `check:toolchain` refuses `minimumReleaseAge` in `pnpm-workspace.yaml` [VERIFIED:
src/frontend/user-app/tooling/toolchain.ts:129, "pnpm-workspace.yaml sets minimumReleaseAge; the release age keeps its
default"]. After the install `check:toolchain` passed. No package has an install script, so `allowBuilds` stays as it is.
The Tiptap packages are MIT. Two menu extensions and
`@floating-ui/dom` come along as optional parts of `@tiptap/react`; they are never imported and not in the bundle.
`pnpm peers check` reports one old finding about `typescript`, none about Tiptap.

## Package Legitimacy Audit

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| `@tiptap/core` | npm | 6 yrs | 40.9M/wk | github.com/ueberdosis/tiptap | SUS (too-new) | Approved at 3.35.1 |
| `@tiptap/pm` | npm | 3.9 yrs | 40.8M/wk | same | SUS (too-new) | Approved at 3.35.1 |
| `@tiptap/react` | npm | 5.8 yrs | 33.4M/wk | same | SUS (too-new) | Approved at 3.35.1 |
| `@tiptap/extension-document` | npm | 6 yrs | 38.8M/wk | same | SUS (too-new) | Approved at 3.35.1 |
| `@tiptap/extension-paragraph` | npm | 6 yrs | 39.3M/wk | same | SUS (too-new) | Approved at 3.35.1 |
| `@tiptap/extension-text` | npm | 6 yrs | 39.9M/wk | same | SUS (too-new) | Approved at 3.35.1 |
| `@tiptap/extension-bold` | npm | 6 yrs | 39.0M/wk | same | SUS (too-new) | Approved at 3.35.1 |
| `@tiptap/extensions` | npm | 2 yrs | 35.9M/wk | same | SUS (too-new) | Approved at 3.35.1 |

The one reason of each `SUS` is the newest version, 3.35.4, which was published on 2026-12-31. The check looks at the
newest version and not at the pinned one. Version 3.35.1 is 35 days old, and no package has a `postinstall` or `install`
script (`npm view`). The run is unattended and CONTEXT.md locks the version, so the checkpoint for a person is replaced
by an automated check in the plan that installs: the eight versions in `package.json` are `3.35.1`, and
`pnpm install --frozen-lockfile` passes.

**Packages removed due to [SLOP] verdict:** none
**Packages flagged as suspicious [SUS]:** the eight above, for the reason given

## Architecture Patterns

### System Architecture Diagram

```
 Browser                                              Server
 ┌─────────────────────────────┐   X-RC-Request: 1   ┌──────────────────────────────────────────┐
 │ /library (RequireSession)   │   session cookie     │ header check -> session (401) -> route    │
 │  forms, editor, move buttons│ ───────────────────> │ {id:guid} no Guid: 404 without a code     │
 │  typed values + version     │                      │ body does not bind: 400 without a code    │
 └──────┬──────────────▲───────┘                      └───────────────┬──────────────────────────┘
        │ calls        │ GET /api/library again                       │ account id as an argument
 ┌──────▼──────────────┴───────┐                      ┌───────────────▼──────────────────────────┐
 │ api module: library query   │ <─────────────────── │ use case: Domain checks the body          │
 │ key prefix "user data"      │  200 item / 204      │   broken rule        -> 400 field errors  │
 └──────▲──────────────────────┘  400 404 409         │   libraryId foreign  -> 404 (common code) │
        │ removed when the session ends               └───────────────┬──────────────────────────┘
        │ or another account signs in                                 │ change function, action code
 ┌──────┴──────────────────────┐                      ┌───────────────▼──────────────────────────┐
 │ rule beside the query client│                      │ store: up to 5 tries, new context per try │
 └─────────────────────────────┘                      │  open for owner -> load -> apply change   │
                                                      │   item or parent missing -> 404           │
                                                      │   version or id list differs -> 409       │
                                                      │  save: owner check, states, revision + 1  │
                                                      └───────────────┬──────────────────────────┘
                                                                      │ one transaction
                                                      ┌───────────────▼──────────────────────────┐
                                                      │ library_item / profile  (changed rows)    │
                                                      │ library.revision        (n -> n + 1)      │
                                                      │ change_set (number n+1) + change_entry    │
                                                      └──────────────────────────────────────────┘
```

### Recommended Project Structure

```
ResumeConstructor.Core.Domain/            # new, references nothing
├── Library/                              # LibraryItem and its kinds, Profile, limits, parent rules
├── Text/                                 # FormattedText, TextRun, canonical form, link address rule
├── Dates/                                # PartialDate
└── docs/README.md
ResumeConstructor.Core.DAL/
├── Persistence/                          # ResumeDbContext, owner filter, owned context opener
├── Library/                              # mappings, library store, library counter
├── ChangeLog/                            # ChangeSet, ChangeEntry, mappings, capture, one state writer per kind
└── Migrations/
ResumeConstructor.Core.API/Library/       # LibraryEndpoints, one class per route
ResumeConstructor.Core.API.Abstractions/Library/

src/frontend/user-app/src/
├── shared/formatted-text/                # display, editor, paste, runs <-> document; the only Tiptap importer
├── shared/forms/                         # the general parts of the account forms
├── features/library/
└── api/                                  # library query, library calls, user-data rule
```

### Pattern 1: One loop gives every owned entity the filter `owner`

**What:** `OnModelCreating` applies the mapping classes and then sets the filter on each root type that implements the
owner interface.
**When to use:** once, in `ResumeDbContext`. No mapping class writes this filter.

```csharp
// Measured with EF Core 10.0.16 on SQLite.
foreach (IMutableEntityType owned in modelBuilder.Model.GetEntityTypes()
        .Where(type => type.BaseType is null && typeof(IOwnedEntity).IsAssignableFrom(c: type.ClrType))
        .ToList())
{
    ParameterExpression row = Expression.Parameter(type: owned.ClrType, name: "row");
    BinaryExpression isOwn = Expression.Equal(
            left: Expression.Convert(
                    expression: Expression.Property(expression: row, propertyName: nameof(IOwnedEntity.AccountId)),
                    type: typeof(Guid?)),
            right: Expression.Property(
                    expression: Expression.Constant(value: this), propertyName: nameof(OwnerId)));
    owned.SetQueryFilter(filterKey: "owner", filter: Expression.Lambda(body: isOwn, parameters: row));
}
```

Measured facts:

- The SQL is `WHERE "l"."DeletedAt" IS NULL AND "l"."AccountId" = @ef_filter__Owner`. The owner is a parameter, read from
  the context that runs the query. The model was built once for contexts of two owners, and each saw only its own rows.
- `OwnerId` is a `Guid?`. With no owner the whole condition becomes `WHERE 0`: no row, no error.
- Both filters act at once. `IgnoreQueryFilters(["deleted"])` keeps `owner` active.
- The filter also holds for `Set<Job>()`, for `Include` and for `Find` with the key of another account (`null`).
- A filter on a derived class throws when the model is built: "A filter may only be applied to the root entity type
  'LibraryItem'". A named and an unnamed filter on one entity throw too. The same name set twice replaces the first
  without a word, so no mapping class may use the name `owner`.
- The model check reads `GetDeclaredQueryFilters()`, whose items have `Key`, or `FindDeclaredQueryFilter("owner")`, on the
  root. A derived type has none of its own; the check starts from the types with `BaseType is null`.

**Opening a context:** one internal type in DAL takes `IDbContextFactory<ResumeDbContext>`, creates a context and sets the
owner once through an internal method. It refuses `Guid.Empty`. The registration stays `AddDbContextFactory` (not pooled).
The contexts of Identity and of the existing stores have no owner and so read no library row, which is the wanted default.

### Pattern 2: Keys, self-reference and delete rules

**What:** the primary key of an owned table with an `id` is (`account_id`, `id`); every other owned row is referenced by
both columns. One table holds the hierarchy, with the discriminator column `kind` as a whole number.

```csharp
builder.ToTable(name: "library_item");
builder.HasKey(item => new { item.AccountId, item.Id }).HasName(name: "pk_library_item");
builder.Property(item => item.Id).HasColumnName(name: "id").ValueGeneratedNever();
builder.HasDiscriminator<int>(name: "kind").HasValue<Contact>(1).HasValue<Job>(2).HasValue<Role>(3).HasValue<Bullet>(4);
builder.HasOne<Account>().WithMany().HasForeignKey(item => item.AccountId)
        .HasConstraintName(name: "fk_library_item_account_account_id").OnDelete(DeleteBehavior.Cascade);
builder.HasOne<LibraryItem>().WithMany().HasForeignKey(item => new { item.AccountId, item.ParentId })
        .HasConstraintName(name: "fk_library_item_library_item_parent_id").OnDelete(DeleteBehavior.NoAction);
builder.HasQueryFilter(filterKey: "deleted", filter: item => item.DeletedAt == null);
```

What each delete rule does when the account is deleted (measured, an account with a job, a role, a bullet and a log):

| `OnDelete` of the parent and change-set keys | SQL | Delete the account | Delete a parent row alone |
|------|------|------|------|
| `Restrict` | `ON DELETE RESTRICT` | **fails**: `FOREIGN KEY constraint failed` | refused |
| `NoAction` (use this) | no clause | works, 0 rows left in every table | refused |
| `ClientNoAction`, `ClientCascade` | no clause | works | refused |
| `Cascade` | `ON DELETE CASCADE` | works | deletes the children: against the decision |

SQLite processes `RESTRICT` at once, "not at the end of the current statement as it would with an immediate constraint"
[CITED: sqlite.org/foreignkeys.html].

More measured facts:

- A row whose parent belongs to another account is refused by the database: `SQLite Error 19: 'FOREIGN KEY constraint failed'`.
- A parent of NULL is accepted, because a NULL in a composite child key needs no parent [CITED: sqlite.org/foreignkeys.html].
- Parents and children added in any order in one save are inserted in the right order.
- Marking a whole tree as deleted saves without an error; later reads find no row of it.
- The database does not check the kind of a parent. Domain must refuse a bullet under a job.
- `AccountId` is part of the key, so EF Core itself refuses a changed value when it detects changes. Keep the owner check
  on save too, for added rows.
- `dotnet ef migrations add` scaffolds all this as `CreateTable` and `CreateIndex` only, with `principalColumns:
  new[] { "account_id", "id" }` and no SQL. The build reported nothing in `Migrations/`, `has-pending-model-changes` was
  clean, and `MigrationChainTests`, `RawSqlBanTests`, `TimeConventionTests` and `AccountRestartStoreTests` passed with it
  (23 of 23).
- The fields of a kind are nullable columns even when the class requires them, because other kinds share the table.
  Domain guarantees them. Two kinds can share a column only when both mappings name it on purpose; give each field its
  own clear name now (`company`, `job_description`, `role_title`, and so on), because Phase 5 adds more kinds.

### Pattern 3: The log is written inside `SaveChanges` of the context

**What:** override `SaveChanges(bool)` and `SaveChangesAsync(bool, CancellationToken)`; the other overloads call these.
Both run the same steps before `base`: detect changes, check the owner of every owned row, refuse a changed or deleted
log row, collect the recorded rows, require an action code, raise the revision, add the change set and its entries.
**Why the override and not an interceptor:** an interceptor is attached by options, and a context built without them
would save without a log. The context is `internal sealed`, so an override cannot be left out.

Measured facts:

- The changed rows, the revision and the log rows are written in the transaction that `SaveChanges` starts by itself.
- **A failed log write stores nothing.** With a trigger that aborts each insert into `change_entry`, the save threw
  `DbUpdateException`, and the text, the revision and the count of change sets were as before. A test may not use a
  trigger, because raw SQL is banned in tests too. Use a `DbCommandInterceptor` in the test host that throws on the command that
  inserts into `change_entry`, added with `services.ConfigureDbContext`, as `WriteSeam` does [ASSUMED: this form of the
  failure was not run; the rollback itself was].
- A save with no real change returns 0 and writes no set. That holds only when the use case does not raise `version`
  first: an edit method of Domain compares the canonical values and says whether anything changed.
- "Before" comes from the original values: `entry.OriginalValues.ToObject()` gives a real domain object of the right
  kind, also with private setters, an `[Obsolete]` private constructor and a converted text column. So one writer per
  kind, `object -> JSON`, serves "before" and "after". The copy is not tracked.
- After a failed save the context still holds the added log rows and the raised revision. **Never save the same context
  again**; drop it and open a new one.
- A soft delete is a modified row for EF Core. The capture must see `DeletedAt` going from empty to a value and then
  leave "after" empty. An undo (Phase 16) is the same in the other direction.

The action code and the time of the save are given together by the store when it starts a change; the context reads no
clock, because `DateTimeOffset.UtcNow` is banned and the context has no `TimeProvider`.

### Pattern 4: The save that lost is done again

**What:** the store runs the whole use of the library again: new context, fresh read, same change function, save. Five
tries, as `StoreAttempts = 5` of `AccountLoginStore` [VERIFIED: ResumeConstructor.Core.DAL/Accounts/AccountLoginStore.cs:180,
"private const int StoreAttempts = 5;"].

```csharp
for (int attempt = 1; ; attempt++)
{
    await using ResumeDbContext context = await _contexts.OpenAsync(accountId: accountId, cancellationToken: token);
    TResult result = change(await LoadAsync(context: context, cancellationToken: token));
    try
    {
        await context.SaveChangesAsync(cancellationToken: token);
        return result;
    }
    catch (DbUpdateException) when (attempt < StoreAttempts)
    {
        LogBeaten(logger: _logger, attempt: attempt);
    }
}
```

Measured facts:

- The loser gets `DbUpdateException` with `UNIQUE constraint failed: change_set.…, number`, because the insert of the
  change set runs before the update of `library`. The first save of a new library loses in the same way. Mark `revision` as a
  concurrency token all the same: without a unique index that token is the guard, and then the error is
  `DbUpdateConcurrencyException`, which derives from `DbUpdateException`. Catch the base type.
- With a write put between the read and the save, the second try read the fresh state and both changes were kept.
- Eight parallel saves of one library all succeeded; the numbers were 1 to 12 without a gap.
- `SaveChangesAsync` raises `TransactionStartingAsync`, so the existing `WriteSeam` fires before the write without an
  explicit `BeginTransactionAsync`. Read before the transaction; an explicit one around the read would hide the case.

Rules that follow: the change function has no effect outside the loaded objects, because it can run five times; an error
that is no conflict is thrown after the last try and answers 500, as in the account stores; the id of a new item may be
made once, before the loop.

### Pattern 5: Runs in one text column

A value converter in the mapping of the bullet writes the runs by hand with `System.Text.Json` (`Utf8JsonWriter` and
`JsonDocument`, short fixed member names) and reads them back. `FormattedText` is immutable and compares by value.
Measured: a new object with equal runs leaves the row `Unchanged`, and `<b>"é` with an emoji and a link came back as
typed. Give the class `Equals` and `GetHashCode`; without them every edit would count as a change.

### Pattern 6: The contract

What the published document and the generated client hold (measured with a probe of six routes):

| In C# | In the document | In the generated client |
|------|------|------|
| `{jobId:guid}` with `Guid jobId` | path `/api/library/jobs/{jobId}`, `string`, `format: uuid` | `jobId: string` |
| `[FromQuery] int version` on a `DELETE` | query parameter `version`, `required: true`, `integer`, `int32` | `deleteJob(jobId, params: { version })`, sent as `?version=3` |
| `IReadOnlyList<TextRunResponseDto>` | `array` of a `$ref` | `zod.array(zod.object(…))` |
| `string? link` of a `…ResponseDto`, nested too | `["null","string"]`, not required | `zod.nullish(zod.string())` |
| `ProfileResponseDto? profile` | `oneOf: [null, $ref]`, not required | `zod.optional(zod.union([zod.null(), …]))` |
| `string? link` of a request DTO | **required** | must be sent, also as `null` |
| `string? link = null` of a request DTO | not required | may be left out |
| `string start` for `YYYY-MM` | `string`, no format | `zod.string()`; the mock gives random letters |
| `Guid libraryId` | `string`, `format: uuid`, required | `zod.uuid()` |

- **Every nested answer type ends in `ResponseDto`.** The document leaves nullable members out of `required` by that
  suffix [VERIFIED: ResumeConstructor.Core.API/OpenApi/OpenApiContract.cs:48, `private const string ResponseDtoSuffix =
  "ResponseDto";`].
- Give optional request members a default of `null` in the constructor. `GoogleStartRequestDto` does it already.
- Every enum member needs `[JsonStringEnumMemberName]`, `Unknown` too. Without it each answer and the document itself
  failed with 500. Wire names equal the member names (`Email`, `LinkedIn`).
- The app treats `null` and a missing member alike, because the generated type allows both.
- Measured answers for a `DELETE`: with a version 204; with no version or `version=x` 400 without a `code`; with the id
  `1` 404 without a `code`, as for any unknown path.
- Worst case of one bullet against the limit of 16384 bytes (`internal const int MaxBodyBytes = 16 * 1024;`
  [VERIFIED: ResumeConstructor.Core.API/Protection/RequestBodyLimitMiddleware.cs:41]): 4,000 UTF-16 units at no more
  than 3 bytes each, and 80 runs with about 35 bytes of names, make about 14,900 bytes. So count "characters" as
  `string.Length`. An order list of 200 ids is about 7,800 bytes.

**`libraryId` and the order of the checks.** `GET /api/library` answers `libraryId`, the account id. `PUT profile`,
`POST contacts` and `POST jobs` carry it in the body as a required `Guid`. The order for every changing route:

1. request header (400), session (401), route match (404 without a code), binding of the body (400 without a code);
2. the rules of Domain over the whole body (400 `ValidationFailed` with field errors), the same for every id;
3. `libraryId` equals the account id of the session, else the common 404; nothing is opened or stored;
4. inside the store: the item or the parent exists for the owner, else the same 404;
5. the version, or the set of ids of an order, else 409.

Because step 2 comes before step 3, a wrong body with a foreign `libraryId` answers 400 and a correct one 404, so
neither answer tells whether an account exists. Compare in the use case, where the account id already is an argument, and
not in each endpoint. Phase 5 and Phase 6 reuse the same step. A missing or malformed `libraryId` is a binding error.

On the client, a form keeps the `libraryId` of the answer it was opened with and sends that one, never a fresh one from
the cache. A 404 of these routes marks the session answer stale.

**New problem codes** (values 13 and up; 1 to 12 are used, `GoogleSignUpExpired = 12` is the last [VERIFIED:
ResumeConstructor.Core.API.Abstractions/Problems/ProblemCode.cs:20-70]): suggested `NotFound`, `ItemChanged` (409),
`OrderChanged` (409), `LastRole` (409), `ListFull` and `LibraryFull` (409). The field error codes `Required`,
`InvalidEmail`, `TooShort`, `TooLong` and `Invalid` are enough.

**New JSON answers** each need an entry in `schemaOfMock` of `generated-mocks.test.ts`, and the new mock module has to be
added to `mockModules`. The test passes silently while the module is missing (measured), so the plan that adds the routes
checks both. With the entries every mock passed its schema for every seed.

### Pattern 7: The editor

```tsx
// Type check with skipLibCheck: false, ESLint, Chromium 156 and WebKit 27.2: measured.
const LinkMark = Mark.create({
  name: "link",
  inclusive: false,
  addAttributes: () => ({ href: { default: null } }),
  parseHTML: () => [
    {
      tag: "a[href]",
      getAttrs: (element) => {
        const href = element.getAttribute("href") ?? "";
        return isSafeLink(href) ? { href } : false;
      },
    },
  ],
  renderHTML: ({ HTMLAttributes }) => ["a", mergeAttributes(HTMLAttributes, { rel: "noopener noreferrer" }), 0],
});

export const formattedTextExtensions: Extensions = [
  Document.extend({ content: "paragraph" }),
  Paragraph,
  Text,
  Bold,
  LinkMark,
  UndoRedo,
];

const editor = useEditor({
  extensions: formattedTextExtensions,
  content: toDocument(initialRuns),
  injectCSS: false,
  enableInputRules: false,
  enablePasteRules: false,
  editorProps: {
    transformPasted: joinBlocks,
    attributes: { role: "textbox", "aria-multiline": "false", "aria-labelledby": labelId, class: styles["text"] ?? "" },
  },
  onUpdate: ({ editor: changed }) => {
    onChange(toRuns(changed.getJSON()));
  },
});
const isBold = useEditorState({ editor, selector: ({ editor: current }) => current.isActive("bold") });
```

```ts
// Without this function a paste keeps only its first block.
export const joinBlocks = (slice: Slice): Slice => {
  const nodes: Node[] = [];
  slice.content.descendants((node) => {
    if (node.isTextblock && nodes.length > 0) {
      nodes.push(node.type.schema.text(" "));
    }
    if (node.isText) {
      nodes.push(node);
    }
    return true;
  });
  return new Slice(Fragment.fromArray(nodes), 0, 0);
};
```

Measured on both engines, with the page served as a production build under `style-src 'self'` and `script-src 'self'`:

- **Mount:** under React 19 `StrictMode` there is one editor, no error and no warning. Unmounting removes it; showing it
  again mounts it with its start content. `useEditor` makes the editor in the first render; no option is needed in an app
  without server rendering. `content` is read once, so "take the saved text" gives the editor a new React `key`.
- **Style:** 0 `<style>` elements and 0 `style` attributes. With `injectCSS: false` the app's own CSS must set
  `white-space: break-spaces` (or `pre-wrap`), `position: relative` and `overflow-wrap: break-word`; ProseMirror warns in
  the console when `white-space` is missing.
- **Typing:** text after a link is not part of the link. `Ctrl+B` and the button toggle bold. `Enter` and `Shift+Enter` add
  nothing. Undo brings a cleared text back. `Tab` leaves the editor.
- **No sign is interpreted:** `**x** https://a.example` and `<b>x</b>` stay as typed with both rule options off.
- **Paste with `joinBlocks`:** headings, lists and lines become one line with spaces; bold and `https:` links stay;
  italic, `javascript:` links, images and scripts do not, and no script ran. Cells of a table are joined without a space,
  which is accepted.
- Chromium reports two blocked inline items in its console when pasted HTML holds a `style` or an `onerror` attribute and
  a page policy is active. They come from parsing the paste, nothing runs, and today the app has no such policy.
  Phase 7 has to know it.
- The editor sends blanks as typed (`"  two  blanks  "`); the server makes the canonical form.

**Size** (gzip, measured): the app today 166.6 kB in one chunk; editor and its React binding 97 kB more. With
`lazy(() => import("./formatted-text-editor").then(({ FormattedTextEditor }) => ({ default: FormattedTextEditor })))` the
start chunk stays at 163 kB and the editor is a chunk of 98 kB. Do this inside the shared module, behind its `index.ts`.
ESLint and `tsc` accept it. The display of runs must not import Tiptap, so that reading needs no editor.

**Component tests:** add `@tiptap/core`, `@tiptap/extension-bold`, `@tiptap/extension-document`,
`@tiptap/extension-paragraph`, `@tiptap/extension-text`, `@tiptap/extensions/undo-redo`, `@tiptap/pm/model` and
`@tiptap/react` to `optimizeDeps.include` in `vitest.config.ts`. Without them the first run failed with "Vite unexpectedly
reloaded a test"; with them it passed.

**Firefox:** it does not start on this machine (`spawn UNKNOWN`), so nothing is claimed for it. The browser test of the
bullets runs on Firefox in CI and must cover: typing, bold by button and by key, a link, a paste of two blocks, undo, `Tab`
out of the editor, no `<style data-tiptap-style>` element, and the same text after a reload. If it fails there,
CONTEXT.md names the fallback.

### Pattern 8: Runs as React elements

Map each run to text, `strong` and `<a target="_blank" rel="noopener noreferrer">`. Check the scheme with `URL.parse` and
a set of allowed schemes first, and show plain text when it fails. React escapes the text. Use the same `isSafeLink` in the
editor and the display. Contact links use the stricter set (`https:`, `http:`).

### Pattern 9: Dropping the data of the last user

The session answer holds `State`, `Email` and `Language` and no account id [VERIFIED: ResumeConstructor.Core.API.Abstractions/
Account/SessionResponseDto.cs:26-38, "public string? Email { get; private set; }"]. So "another account" is seen from the `email`
of the session answer. Put the rule beside the query client: it follows the session query in the cache, and when the
state turns from signed in, or the e-mail is another one, it cancels and removes every query under the user-data prefix.
Use `removeQueries`, not `invalidateQueries`: a stale answer would stay on the screen. Also key the library page by
`libraryId`, so an open form of the last account is dropped with it. `setSignedOut`, `askSessionAgain` and `markSessionStale` need no
change of their own when the rule watches the cache. Put the query for the ways to sign in under the same prefix.

### Anti-Patterns to Avoid

- **The owner as a value in the model:** a local variable or constructor argument copied into the filter expression is
  stored in the cached model and shows one user's rows to all. Only `Expression.Constant(this)` with a property works.
- **`DeleteBehavior.Restrict` on a key between owned rows:** see Pattern 2.
- **Catching only `DbUpdateConcurrencyException`:** see Pattern 4.
- **Serializing an entity for the log:** a renamed property would change stored states without a new format number.
- **A `content` prop that follows the state:** the editor is the owner of its text while it is open.
- **A second ESLint block for the new import ban:** it replaces the options of `user-app/i18n-imports`, see Pitfall 7.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Filter by owner in each query | `.Where(x => x.AccountId == …)` | Named filter set by the context | One forgotten `Where` is a leak |
| Editing with `contenteditable` | Own selection, undo and paste code | Tiptap with the closed schema | Selection, undo and input methods differ per browser |
| Cleaning pasted HTML | Regular expressions or an own parser | The schema: what it does not name is dropped | Measured against scripts, handlers and `javascript:` links |
| A lock per library | A table of locks or a semaphore | Revision and the unique number, with retry | Works for several hosts and for PostgreSQL |
| Comparing old and new fields | Own copies of the loaded rows | `OriginalValues.ToObject()` of EF Core | It knows what was read |
| Checking an address | Regular expressions | `Uri.TryCreate` on the server, `URL.parse` in the app, plus the rules of CONTEXT.md | Schemes, hosts and user names have many forms |
| Query strings of a `DELETE` | Joining text | The generated `deleteJob(id, { version })` | Typed by the contract |

**Key insight:** the schema of the editor, the filters and the keys each refuse by default. Code that lists what is
forbidden would have to be complete; these only list what is allowed.

## Common Pitfalls

### Pitfall 1: The account can no longer be deleted
**What goes wrong:** deleting an account with a library fails with `FOREIGN KEY constraint failed`.
**Why it happens:** `Restrict` is checked at once, before the cascade from `account` reaches the children.
**How to avoid:** `NoAction` on every foreign key that does not point at `account`. The model check can assert it.
**Warning signs:** `onDelete: ReferentialAction.Restrict` in the new migration. Add a test that deletes an account with a
full tree and a log and finds no row left.

### Pitfall 2: `null` inside a list
**What goes wrong:** `{"runs":[null]}` or `{"ids":[null]}` ends in a 500.
**Why it happens:** `RespectNullableAnnotations` does not cover elements of a collection [CITED:
learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations]. The compiler does not warn.
For a list of `Guid` the element cannot be null and binding answers 400 [ASSUMED]; a list of objects is the real case.
**How to avoid:** check `runs.Any(run => run is null)` before mapping and answer a field error. One test per route with runs.

### Pitfall 3: Characters that the database will refuse later
**What goes wrong:** a text with U+0000 is stored today and breaks on PostgreSQL.
**Why it happens:** the JSON reader accepts `\u0000` (measured: 200). Half of a surrogate pair written as `\ud800` is
refused by the reader itself with a 400 that has no code and no field error (measured).
**How to avoid:** Domain checks every text for control characters, U+0000 and lone surrogates. The HTTP test expects a
field error for U+0000 and plain 400 for a lone surrogate; a test of the use case covers the Domain rule for it.

### Pitfall 4: A version that rises without a change
**What goes wrong:** saving a form with the same text writes a change set.
**How to avoid:** compare canonical values first; raise `version` only when an own field changed. A move changes `position`
only.

### Pitfall 5: The same context saved twice
**What goes wrong:** the retry writes two change sets or a wrong number.
**How to avoid:** a new context for each try. `ChangeTracker.Clear()` is not enough to rely on, because the loaded library
objects are then detached.

### Pitfall 6: The list of a deleted parent
**What goes wrong:** adding a bullet to a deleted role succeeds, because the row still exists for the foreign key.
**How to avoid:** the parent is looked up through the filtered set, so a deleted one is not found and answers 404.

### Pitfall 7: The new lint rules switch the old one off
**What goes wrong:** a new ESLint block for `src/` that sets `no-restricted-imports` or `no-restricted-syntax` replaces
the options of `user-app/i18n-imports`, and i18next may be imported everywhere.
**How to avoid:** change that block: add the Tiptap and ProseMirror names and the selectors for raw HTML to its lists. The
two allowed folders need blocks of their own that repeat the other bans: `src/shared/i18n/**` still bans Tiptap and raw
HTML, `src/shared/formatted-text/**` still bans i18next and raw HTML. The proof `i18n-import` stays green, and each new
ban gets a known-bad sample, also one inside each of the two folders.

### Pitfall 8: Raw HTML has several spellings
**How to avoid:** the selectors cover the JSX attribute `dangerouslySetInnerHTML`, the same name as an object key, and an
assignment to `.innerHTML` and `.outerHTML`, with a dot and with brackets. Ban `insertAdjacentHTML` with them.

### Pitfall 9: The id in the route is no longer `1`
**What goes wrong:** `RequestHeaderTests` fills each parameter with `1`; with `{jobId:guid}` such a path matches no route. The
test still passes, because the header is checked without a route, but it no longer calls the real one.
**How to avoid:** fill a parameter with the constraint `guid` with a Guid.

### Pitfall 10: Test data that looks like a real person
**How to avoid:** `example` domains and invented names in tests and docs, as CONTEXT.md says.

## Code Examples

### The banned entries

Measured: each of the six fails the build with `RS0030`, and they report exactly the eight existing uses and no other.
Each entry takes its message after a semicolon, in the form of the existing lines.

```
M:Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.IgnoreQueryFilters``1(System.Linq.IQueryable{``0})
M:Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.IgnoreQueryFilters``1(System.Linq.IQueryable{``0},System.Collections.Generic.IReadOnlyCollection{System.String})
M:Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ExecuteDelete``1(System.Linq.IQueryable{``0})
M:Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ExecuteDeleteAsync``1(System.Linq.IQueryable{``0},System.Threading.CancellationToken)
M:Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ExecuteUpdate``1(System.Linq.IQueryable{``0},System.Action{Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder{``0}})
M:Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ExecuteUpdateAsync``1(System.Linq.IQueryable{``0},System.Action{Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder{``0}},System.Threading.CancellationToken)
```

The suppression follows `OutboxWorker`: `[SuppressMessage(category: "ApiDesign", checkId: "RS0030:Do not use banned APIs",
Justification = "…")]` on the smallest member. The eight uses sit in `Accounts/AccountMailQueue.cs` (1),
`Accounts/AccountRestartStore.cs` (2) and `Outbox/OutboxStore.cs` (5). Two uses can share a method.

`RawSqlBanTests` reads only `BannedSymbols.txt`. The new proof needs `BannedSymbols.Layers.txt` beside the test assembly
too: one more `Content` line in the project file of IntegrationTests, beside the one for the first list.

### The model check

```csharp
foreach (IEntityType root in model.GetEntityTypes().Where(type => type.BaseType is null))
{
    bool isOwned = typeof(IOwnedEntity).IsAssignableFrom(c: root.ClrType);
    // Not owned: its table must be on the short list, with a reason.
    // Owned: column account_id, not nullable; foreign key to account with DeleteBehavior.Cascade;
    //        root.FindDeclaredQueryFilter(filterKey: "owner") is not null;
    //        every other foreign key starts with account_id and has DeleteBehavior.NoAction;
    //        recorded, or on the second short list (library, change_set, change_entry).
}
```

(The comments stand for the assertions; a body in the repository holds no comments.) The two bad samples are small
`DbContext` classes in the test project: one entity with no `account_id` column, one with the column and no filter. The
check is a function of `IModel`, so the samples and the real model go through the same code.

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| One unnamed filter per entity, joined with `&&` | Several named filters, switched off one by one | EF Core 10 | `deleted` can be lifted without lifting `owner` |
| `ExecuteUpdate` with an expression of `SetPropertyCalls` | `Action<UpdateSettersBuilder<T>>` | EF Core 10 | The ids of the banned entries above differ from older examples (the new signature was read from 10.0.16; the old one is [ASSUMED]) |
| `@tiptap/extension-history` | `UndoRedo` in `@tiptap/extensions` | Tiptap 3 | Older examples name a package that is not needed [ASSUMED for the old name] |
| The editor renders on every transaction | `useEditorState` with a selector | Tiptap 3 | The state of the buttons needs the selector |

**Deprecated/outdated:**
- `.planning/research/*` on row-level security, `jsonb` and `xmin` for this phase: ROADMAP.md and CONTEXT.md win.

## What the phase has to change

### Backend: code and configuration (under `src/backend/resume-constructor-core/`)

| File | Change |
|------|--------|
| `ResumeConstructor.Core.slnx` | The Domain project |
| `ResumeConstructor.Core.Domain/` (new) | Project file, `packages.lock.json`, `docs/README.md` with the required sections |
| `*.csproj` of DAL, DAL.Abstractions, Application, IntegrationTests | Reference to Domain; lock files of every project that reaches it |
| `ResumeConstructor.Core.DAL/Persistence/ResumeDbContext.cs`, `DalRegistration.cs` | Filter, owner, save; the opener and the store |
| `ResumeConstructor.Core.DAL/Migrations/` | One migration with `library`, `profile`, `library_item`, `change_set`, `change_entry`; the snapshot |
| `AccountMailQueue.cs`, `AccountRestartStore.cs`, `OutboxStore.cs` | Eight recorded suppressions |
| `build/BannedSymbols.Layers.txt` | Six entries |
| `ApiRoutes.cs`, `Problems/ProblemCode.cs`, `Library/` in API.Abstractions | Routes, codes, DTOs |
| `ApiRegistration.cs` | `MapLibrary` beside `MapAccount` |
| `ApplicationRegistration.cs`, Application and Application.Abstractions | Use cases, DTOs; Application.Abstractions may not name Domain |
| `CompositionRoot/appsettings.json` | `Documents:PrivacyVersion` |

### Backend: tests that change openly

| Test | Why |
|------|-----|
| `Persistence/RawSqlBanTests.cs` (or a new class beside it), IntegrationTests `.csproj` | Reads the layer list too |
| `Protection/RequestHeaderTests.cs` | A Guid for a `guid` parameter |
| `OpenApi/ProblemDocumentTests.cs` | The list of problem codes and the word "twelve" in its text |
| `OpenApi/ApiContractTests.cs` | Compares the copy; at 391 of 500 lines, so library checks go into a class of their own |
| `Persistence/TimeConventionTests.cs` | `_timeColumns` gets the new time columns |
| `Persistence/MigrationChainTests.cs` | Where it lists tables |
| `Account/AccountStoreTests.cs`, `Account/AccountRestartStoreTests.cs` | `AccountStoreTests` compares the number of entity types in the model with `CountedTables = 6`, so the first new mapping turns it red, and every class of the `library_item` hierarchy counts as one. Change the number and the rows `CountRowsAsync` adds up, in the plan that adds the mappings; the new counts need `IgnoreQueryFilters`. Add that sign-up writes no library row |
| `Hosting/HostSettingsTests.cs`, `Infrastructure/TestAccounts.cs` | Name of the privacy policy |

### Backend: docs

`src/backend/AGENTS.md` (Domain in the table, the sentence "The one layer that is not created yet is Domain", records 0008
and 0009) · `src/backend/docs/code-architecture.md` (line 67 "Application exists and Domain does not yet", the published
contract with field paths such as `role.title`, a new section on ownership and the change log, the checklist). The file has
545 lines; put the new part in a doc of its own if it grows too much · `docs/code-style.md` (banned APIs) ·
`docs/testing.md` (wrong-user test, model check) · `docs/decisions/0008-…`, `0009-…` · `build/README.md` (the table, the
section on EF Core entries; the seventeen of the first list stay seventeen) · the `docs/README.md` of DAL ("six
tables"), DAL.Abstractions, Application, Application.Abstractions, API, API.Abstractions, IntegrationTests and
CompositionRoot (row `PrivacyVersion`).

### Frontend (under `src/frontend/user-app/`)

| File | Change |
|------|--------|
| `package.json`, `pnpm-lock.yaml`, `vitest.config.ts` | The editor packages |
| `contract/api.json`, `src/api/generated/**` | Written by the scripts |
| `src/api/index.ts`, `account-calls.ts`, `sign-in-methods-query.ts`, new library query, calls and mock scenarios | User-data prefix, calls |
| `src/api/generated-mocks.test.ts` | Entries and module |
| `src/app/query-client.ts`, `router.tsx`, `return-path.ts`, `account-nav.tsx` with their tests | The user-data rule, `/library`, the link |
| `src/features/account/use-form-request.ts`, `use-error-lines.ts`, `form-texts.ts`, `field-checks.ts` and their tests | General parts move to a shared module; `AccountField`, `AccountPage`, `ProblemKey`, `ProgressKey` and `SuccessKey` become type parameters |
| `src/shared/i18n/resources.ts`, `locales/{en,es}/library.json`, `common.json`, `legal.json` | New namespace, the link, the policy |
| `src/shared/legal/document-versions.ts` | New version name |
| `e2e/sign-up.spec.ts`, `src/api/account-calls.test.ts`, `src/api/http-client.test.ts`, `src/features/legal/legal-screens.test.tsx` | They pin `2026-12-draft-2` |
| `eslint.config.ts`, `tooling/proofs/`, `docs/rules.md`, `docs/rule-matrix.md` | Two rules, rows F-39 (Tiptap only in its module) and F-40 (no raw HTML), known-bad samples; F-38's mechanism cell where its block changes |
| `docs/README.md`, `docs/decisions/0004-…` | Structure, routes, the editor |
| `tsconfig.app.json`, `tsconfig.test.json` | Only if a test helper is added under `src/` |

`docs/workflow/verification.md` needs no change unless a command is added. `README.md` at the root names no table or route.

### Hints for splitting the work

- One plan per wave touches each of: the lock files, the solution file, the migration with its snapshot, `contract/api.json`
  with the generated client, `eslint.config.ts` with the matrix, `package.json`.
- One migration is enough for the phase when Domain and all mappings are done before it. A second one is acceptable; an
  edited one is not.
- Suggested order: (1) Domain; bans with suppressions; shared form parts in the app; editor packages with their proof.
  (2) owned context, mappings, migration, model check. (3) change log and retrying store. (4) use cases. (5) routes by kind,
  then the contract and the client. (6) wrong-user test and the test over every changing route. (7) library calls, user-data
  rule. (8) screens: profile and contacts, jobs and roles, bullets. (9) privacy text, browser tests, docs and records.
- Write the wrong-user test as soon as the first route exists; its table then grows with each route.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | The editor behaves on Firefox as on Chromium and WebKit | Pattern 7 | CI fails on the bullets test; the locked fallback applies |
| A2 | `NoAction` lets a cascade from `account` finish on PostgreSQL too, because it is checked at the end of the statement | Pattern 2 | Found in Phase 33, where the schema is made again |
| A3 | A `null` in a list of `Guid` is refused by binding with 400 | Pitfall 2 | A 500 in place of a 400; one test shows it |
| A4 | The e-mail of an account does not change in v1, so it can stand for the account in the session answer | Pattern 9 | Data of the same user would be loaded once more; no leak |
| A5 | A command interceptor can fail the insert into `change_entry` in a test | Pattern 3 | Another seam is needed for that one test |
| A6 | The names of the new problem codes, and 409 for a full list | Pattern 6 | Names only; free to change before the contract is written |

## Open Questions (RESOLVED)

1. **Which version does the first save of a profile carry?**
   - What we know: an edit carries the version the user saw, and at first there is no profile.
   - What's unclear: CONTEXT.md does not name the value.
   - Recommendation: `int? version = null` in the request. Left out means "I saw none": it creates the profile, and answers
     409 when one exists by now. A number while none is stored answers 409 too.
   - **RESOLVED:** as recommended; the decision is in CONTEXT.md, "Saving: the change log and two tabs". Built by plans 04-10 and 04-13.
2. **Should the counter row `library` be owned and filtered?**
   - What we know: it has `account_id` as its key and is on the second short list, as not recorded.
   - Recommendation: yes, it implements the owner interface like every other table.
   - **RESOLVED:** as recommended. Built by plan 04-09.
3. **How are two accounts with a very large library served?**
   - What we know: each change loads at most 2,000 rows. It was not measured at that size.
   - Recommendation: accept it, as CONTEXT.md does; the loading sits inside the store. The index on (`account_id`,
     `parent_id`) exists through the foreign key, and the primary key starts with `account_id`.
   - **RESOLVED:** accepted for v1; the caps of CONTEXT.md bound the size. Built by plan 04-12.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | Backend | ✓ | 10.0.404 | — |
| `dotnet-ef` (local tool) | The migration | ✓ | 10.0.16 | — |
| Node | Frontend | ✓ | 24.22.1 | — |
| pnpm | Frontend | ✓ | 12.15.0 | — |
| Playwright Chromium | Component and browser tests | ✓ | 156.0.8078.4 | — |
| Playwright WebKit | Browser tests | ✓ | 27.2 | — |
| Playwright Firefox | Browser tests | ✗ (`spawn UNKNOWN`) | — | CI runs it |
| npm registry | Installing the editor | ✓ | — | — |
| Python | Nothing | ✗ | — | Use Node for scripts |
| Docker | Nothing | ✗ | — | Not needed and not allowed |

**Missing dependencies with no fallback:** none
**Missing dependencies with fallback:** Firefox (CI)

## Validation Architecture

### Test Framework

| Property | Value |
|----------|-------|
| Framework | Backend: xunit.v3 4.0.2 on Microsoft.Testing.Platform. Frontend: Vitest 5.0.5 (projects `tooling` and `component`), Playwright 1.64.1 |
| Config file | `global.json`, `Directory.Packages.props`; `src/frontend/user-app/vitest.config.ts`, `playwright.config.ts` |
| Quick run command | `dotnet test --project src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*LibraryModelTests"` |
| Full suite command | See "Phase gate" |

The filter form was run here: `--filter-class` takes several patterns, and four classes with 23 tests took 7 s. Add
`--no-build` when the project is built.

### Phase Requirements → Test Map

Names are suggestions. Every file marked "Wave 0" is written by the plan that builds the behaviour. `IT` stands for
`dotnet test --project src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests -c Release --filter-class`,
`CT` for `pnpm exec vitest run --project component` and `E2E` for
`pnpm exec playwright test --project=chromium --project=webkit`, both in `src/frontend/user-app/`.

| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| ACCT-07 | Every table is owned or on the list; two bad samples fail; keys start with the owner; delete rules | integration | `IT "*OwnedModelTests"` | ❌ Wave 0 |
| ACCT-07 | Two owners in turn on one model; no owner reads and saves nothing; foreign owner on save throws | integration | `IT "*OwnedContextTests"` | ❌ Wave 0 |
| ACCT-07 | Every session route as the wrong user: 404, rows unchanged; a route with no sample body fails; foreign `libraryId` on the three routes; wrong body with a foreign id is 400 | integration | `IT "*WrongUserTests"` | ❌ Wave 0 |
| ACCT-07 | The six bans name existing members | integration | `IT "*BanTests"` | ✅ to extend |
| ACCT-07 | A second user on the same browser sees an empty library | e2e | `E2E e2e/library-isolation.spec.ts` | ❌ Wave 0 |
| ACCT-07 | Cached data goes when the session ends or changes | component | `CT src/app/query-client.test.tsx` | ✅ to extend |
| LIB-01 | Profile and contacts: save, rules, limits, versions | integration | `IT "*ProfileTests" "*ContactTests"` | ❌ Wave 0 |
| LIB-01 | The same on the page, after a reload | e2e | `E2E e2e/library-profile.spec.ts` | ❌ Wave 0 |
| LIB-03 | Jobs and roles: save, order, delete with children, last role, dates | integration | `IT "*JobTests" "*RoleTests" "*LibraryOrderTests"` | ❌ Wave 0 |
| LIB-03 | The same on the page, after a reload | e2e | `E2E e2e/library-jobs.spec.ts` | ❌ Wave 0 |
| LIB-04 | Bullets: canonical form, texts that look like code, link addresses, `null` run, U+0000 | integration | `IT "*BulletTests" "*LinkAddressTests"` | ❌ Wave 0 |
| LIB-04 | Runs to document and back, paste, display with a bad address | component | `CT src/shared/formatted-text` | ❌ Wave 0 |
| LIB-04 | Typing, bold, link, paste, undo, reload | e2e | `E2E e2e/library-bullets.spec.ts` | ❌ Wave 0 |
| Criterion 5 | Every changing route writes one change set with the right states; no change writes none; id stays after an edit and a move | integration | `IT "*ChangeLogRouteTests"` | ❌ Wave 0 |
| Criterion 5 | A failed log write stores nothing; no action code throws; a log row cannot change; a lost save is done again; an account with a library can be deleted | integration | `IT "*ChangeLogTests" "*LibrarySaveTests"` | ❌ Wave 0 |

Decision record 0002 wants behaviour tested through the real host, so Domain gets no test project; its rules are tested
through the routes. Tests of the context use the factory's host, as the existing store tests do.

### Narrowest proof per area

| Area changed | Command |
|------|------|
| Domain, DAL, Application, API | `dotnet build src/backend/resume-constructor-core/<project> -c Release`, then `IT` with the classes of the feature |
| A migration | `IT "*MigrationChainTests" "*TimeConventionTests" "*OwnedModelTests"` |
| The suppressed bulk writes | `IT "*OutboxStoreTests" "*AccountRestartStoreTests"` |
| A project file, a backend doc, any Markdown | `dotnet test --project src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests -c Release` |
| The contract | `pnpm run contract:write`, `pnpm run generate`, `IT "*ApiContractTests" "*ProblemDocumentTests"`, `CT src/api/generated-mocks.test.ts` |
| App code | `pnpm run typecheck`, `pnpm exec eslint --max-warnings 0 <files>`, `CT <test file>` |
| Lint rules | `pnpm exec vitest run --project tooling tooling/proofs/<file>`, `pnpm run check:matrix` |
| Translations | `pnpm run check:translations` |
| Dependencies | `pnpm install --frozen-lockfile`, `pnpm run check:toolchain`, `pnpm run typecheck` |
| A browser test | `E2E <spec>` |

`contract:write` takes the address of the backend as an argument (`node tooling/write-contract.ts http://localhost:<port>`).
Start that backend on a free port with its own `Database__Path` and `MailCatcher__Folder`, and stop it by its id.
Component tests share one browser port, so only one such command runs at a time. `--coverage` is left out while building,
because the thresholds count the whole app.

### Sampling Rate

- **Per task commit:** the one command of the area that changed
- **Per wave merge:** the classes and files of the wave; no full suite
- **After a fix:** only the tests that failed
- **Phase gate (once, by the caller):**
  - `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode`
  - `dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release`
  - `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release`, and the coverage
    commands of `src/backend/docs/testing.md`
  - in `src/frontend/user-app/`: `pnpm run check`, then `pnpm run test:e2e --project=chromium --project=webkit`. On Windows
    `check:static` stops at proofs that need Linux; `docs/workflow/verification.md` says how to run the rest one by one
  - CI: everything, with Firefox

### Wave 0 Gaps

- [ ] A test helper that fills a library for an account and returns its ids, used by the wrong-user test and the log tests
- [ ] A test interceptor that fails the insert into `change_entry`
- [ ] A table of sample bodies per route, shared by the wrong-user test and the test over every changing route
- [ ] `BannedSymbols.Layers.txt` copied beside the test assembly
- [ ] `e2e/library.ts` with the steps the specs share (the duplication check covers tests)
- [ ] Framework install: none; both stacks are in place

## Security Domain

### Applicable ASVS Categories (level 1)

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no change | Sessions of Phases 2 and 3 |
| V3 Session Management | yes | 401 and the end of the session when the account is gone; cached data removed in the browser; `Cache-Control: no-store` |
| V4 Access Control | yes | Filter `owner`, composite keys, owner check on save, one 404, `libraryId`, test over every route |
| V5 Input Validation | yes | Domain rules on the server; strict JSON contract; limits; allowed link schemes; closed editor schema |
| V6 Cryptography | no | Nothing new; ids are version 7 Guids and are no secrets |
| V7 Errors and Logging | yes | No content of a library in a log; only ids |
| V13 API | yes | Request header on every change, body limit, published contract |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Id of another user in the address or the body | Information disclosure, Tampering | Filter, composite foreign key, one 404 for all cases |
| Finding out that an id exists by the kind of error | Information disclosure | Body before lookup; the same answer for missing, deleted and foreign |
| A form of account A saved into account B | Tampering | `libraryId` in the three routes without an item |
| A query that lifts the filter | Information disclosure | `IgnoreQueryFilters` banned in production code |
| Stored script in a text or a link | Tampering, Elevation | Runs as React text; scheme checked on the server and before display; raw HTML banned by lint |
| A pasted document with handlers or scripts | Tampering | Closed schema; measured, nothing ran |
| `target="_blank"` page controls the opener | Tampering | `noopener noreferrer` |
| Very large libraries or lists | Denial of service | Limits per text, list, library and body |
| A change without a trace | Repudiation | The log is written by the context; log rows cannot be changed or deleted |
| The next user of the browser sees old data | Information disclosure | User-data rule beside the query client; `no-store` |
| EF Core parameters or texts in a log | Information disclosure | Keep `EnableSensitiveDataLogging` off; a test with `EveryLogEntry` looks for the typed texts |

An exception of EF Core or SQLite can name columns but not values while sensitive data logging is off [ASSUMED: not
measured with the host's log level]; the test with `EveryLogEntry` has to include a failed save.

## Sources

### Primary (HIGH confidence)
- Measured on 2027-01-01 in a scratch clone: EF Core 10.0.16 with SQLite, `dotnet ef` 10.0.16, the analyzers and tests of
  the repository, Tiptap 3.35.1 with React 19.3.1, orval 8.45.0
- npm registry: versions, publish dates, peer ranges, downloads and install scripts of the Tiptap and ProseMirror packages
- Source of `@tiptap/core`, `@tiptap/react`, `@tiptap/extension-link` and `prosemirror-view` as installed
- The repository: the files named above

### Secondary (MEDIUM confidence)
- [Global query filters, EF Core](https://learn.microsoft.com/en-us/ef/core/querying/filters): named filters, switching off by
  name, the root type only
- [SQLite foreign key support](https://www.sqlite.org/foreignkeys.html): `RESTRICT` is immediate; NULL in a composite key
- [Respect nullable annotations, .NET](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations):
  elements of a collection are not covered
- [Tiptap editor options](https://tiptap.dev/docs/editor/api/editor): `injectCSS`, `enableInputRules`, `enablePasteRules`,
  `editorProps`

### Tertiary (LOW confidence)
- None used without a measurement; what was not measured is in the Assumptions Log

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - installed, type-checked, linted and run
- Architecture: HIGH - every backend pattern was run; the names are suggestions
- Pitfalls: HIGH - pitfalls 1, 2, 3, 5 (the cause) and the paste were seen happening
- Firefox: LOW until CI has run

**Research date:** 2027-01-01
**Valid until:** 2027-01-31; the pinned versions do not move, a newer Tiptap needs a new proof
