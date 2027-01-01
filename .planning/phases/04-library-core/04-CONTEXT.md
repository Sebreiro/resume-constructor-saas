# Phase 4: Library core - Context

**Gathered:** 2027-01-01
**Status:** Ready for planning

<domain>
## Phase Boundary

This phase delivers the first stored user data: a private library with a profile, contacts, jobs, roles and bullets (requirements LIB-01, LIB-03, LIB-04 and ACCT-07).

- A user enters and edits a profile: name, location and contacts (e-mail, phone, and links such as LinkedIn, GitHub or a website).
- A user adds, edits, reorders and deletes jobs. A job has a company, an optional one-line description, and one or more roles with a title, dates and a location.
- A user adds, edits, reorders and deletes the bullets of a role, with bold text and links.
- A second user sees none of it. A request for another user's item answers 'not found' on every route, and a test that calls every route as the wrong user proves it. A check fails when a stored kind of user data has no owner column or no query filter.
- Every change is written to the change log in the same save, and an item keeps its identity when it is edited or moved.

The phase also sets what every later phase inherits: how a row belongs to an account, what an item is, how a list keeps its order, how a change is recorded, how two tabs are handled, and how formatted text is stored.

Not in this phase: the other library kinds (Phase 5), resumes and the selection of items (Phase 6), photo and personal fields (Phase 11), the history screen and undo (Phase 16), content warnings (Phase 18), the export and the deletion of an account (Phase 20), row-level security (Phase 33), saving while typing and a trash (after v1).

The owner answers no question during this run. The run settled every grey area below by itself. A point that is hard to reverse, or that only the owner can give or confirm, is also listed in `.planning/QUESTIONS.md`.

</domain>

<decisions>
## Implementation Decisions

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
- A reorder carries no version. It must name exactly the items of the stored list; when an item was added or deleted in between, the answer is `409` with a code of its own, and the app loads the list again and says so. Two reorders of an unchanged list: the later one holds, because no text is lost and both are in the log.
- An edit of an item that was deleted in another tab answers the common `404`; the form keeps the typed text and says that the item is no longer in the library.

### Routes and screens
- `GET /api/library` answers the whole library of the signed-in user in one answer: the profile (left out while there is none), the contacts, and the jobs with their roles and bullets, each list in its order and each item with its id and version. There is no route that reads one item. — **Reversibility:** costly — the resolver of Phase 6 builds every resume from this answer.
- Changes are one route per kind and action, under `/api/library/`: `PUT profile`; `POST contacts`, `PUT` and `DELETE contacts/{contactId}`, `PUT contacts/order`; `POST jobs`, `PUT` and `DELETE jobs/{jobId}`, `PUT jobs/order`; `POST jobs/{jobId}/roles`, `PUT jobs/{jobId}/roles/order`, `PUT` and `DELETE roles/{roleId}`; `POST roles/{roleId}/bullets`, `PUT roles/{roleId}/bullets/order`, `PUT` and `DELETE bullets/{bulletId}`. An add and an edit answer `200` with the stored item; a delete and a reorder answer `204`. A delete carries the version in the query of its address. An id that is no `Guid` is an unknown path. — **Reversibility:** costly — the published contract and the generated client; Phase 5 adds its kinds in the same shape.
- The answer of `GET /api/library` names the library by an id, `libraryId`, which is the account id, as the scope id of the change log is. The three routes that name no stored item, `PUT profile`, `POST contacts` and `POST jobs`, carry it in the body, and the server answers the common `404` and stores nothing when it is not the library of the session. So a form that was opened for one account can never save into another one, when another tab of the same browser signed in to a different account meanwhile; the version of the profile alone would not stop it, because two accounts can have the same number. Every other changing route names an item or a parent of the account and has this answer already. The app asks the session again after such an answer, and the rule for another account drops the page and loads the library of the account that is signed in. — **Reversibility:** costly — the published contract; Phase 5 and Phase 6 give their adds the same member.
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

</decisions>

<code_context>
## Existing Code Insights

### Reusable Assets
- `ResumeDbContext` (DAL, `Persistence/`): the one context. It applies every mapping class of the assembly, so the filter for owned entities joins `OnModelCreating` there. `UtcTicksConverter` stores every `DateTimeOffset`. `IDbContextFactory<ResumeDbContext>` makes a short-lived context per call.
- `AccountConsentMapping`: the pattern for a mapping class, with every name in snake_case and the foreign key to `account` with its delete rule.
- `AccountLoginStore`, `AccountRestartStore` and `LanguageConcurrentWriteTests`: the pattern 'one try in a transaction, done again when another request beat it'.
- `SessionAuthentication.TryGetAccountId`, `LanguageEndpoint` and `SignInMethodsEndpoint`: the pattern for a route that needs a session, with `RequireAuthorization`, the answers `400`, `401` and `500`, and `no-store`.
- `ProblemResults.Problem` and `ProblemResults.Validation`, `FieldErrorMapping.ToResponse`, `ProblemCode` (values 1 to 12 are used) and `FieldErrorCode` (`Required`, `InvalidEmail`, `TooShort`, `TooLong`, `Invalid`): the error shape.
- `RequestHeaderTests`: reads the mapped routes of the host; it is the model for the wrong-user test and for the test over every changing route.
- `ResumeApiFactory`, `TestAccounts.CreateVerifiedAsync` and `SignInAsync`, `TestClock`, `WriteSeam`, `PairGate`, `EveryLogEntry`: two signed-in users on one host, a save that is beaten or fails, and the proof that no content reaches a log.
- `RawSqlBanTests`: proves that each EF Core entry of `build/BannedSymbols.txt` names a member that exists. It does not read `BannedSymbols.Layers.txt` today; the new entries there need the same proof.
- App: `TextField`, `CheckboxField`, `FormMessage`, `Button`, `PrimaryButton`, `TextLink` and `PageTitle` in `shared/ui`; `useFormRequest`, `use-error-lines.ts`, `form-texts.ts` and `field-checks.ts` in `features/account`, whose general parts move to a shared module; `RequireSession`; `sessionQueryOptions`; `account-nav.tsx`.
- Browser tests: `e2e/account.ts` (`makeVerifiedAccount`, `signIn`), `e2e/fixtures.ts` with the guarded second context.

### Established Patterns
- Only DAL names EF Core. Raw SQL and `EnsureCreated` are banned. The schema changes only by a committed migration, and only one plan of a wave may add one.
- An entity has private setters and a constructor that takes every required value; the constructor for the ORM is private and marked `[Obsolete]`. A class is sealed unless it is made to be inherited, one type per file, every argument named.
- A new project needs its `docs/README.md`, its place in the solution file, the layer graph table and the backend index at once; the architecture tests compare them.
- A response carries codes and values, never a sentence. A contract enum starts with `Unknown = 0` and pins every wire name. A domain enum never leaves the backend.
- Every route under `/api` that is not a `GET` needs the request header; a body over 16384 bytes answers `413`.
- A change of the contract runs `contract:write`, `generate:api` and `generate:worker` in the same or the next wave, and a new JSON answer adds its entry to `schemaOfMock` in `generated-mocks.test.ts`.
- App: features do not import each other, a module is imported through its `index.ts`, screen text comes from the translation files in both languages, function bodies have at most 60 lines, and a copied block of 6 lines fails the duplication check, tests included.
- A new frontend rule comes with its text in `rules.md`, its row in `rule-matrix.md` and a known-bad proof.

### Integration Points
- `ResumeDbContext`, `DalRegistration` and a new migration: the tables `library`, `profile`, `library_item`, `change_set` and `change_entry`.
- The solution file, `src/backend/AGENTS.md`, `code-architecture.md` (layer graph, type rules, published contract, a new section on ownership and the change log), `testing.md` and `build/README.md` (the count of EF Core entries).
- `ApiRoutes`, `ApiRegistration.UseApi` and the new endpoint group beside `MapAccount`; `ApplicationRegistration.AddApplication`.
- `contract/api.json`, the generated client and mocks, and the mock scenarios of the component tests.
- `router.tsx`, `return-path.ts`, `account-nav.tsx`, `query-client.ts` and the sign-out in `account-calls.ts`; `shared/i18n/resources.ts` for the new namespace; `eslint.config.ts` for the two new rules.
- `appsettings.json` (`Documents:PrivacyVersion`), `shared/legal/document-versions.ts` and the two `legal.json` files: the privacy policy.
- Tests that count or list things and change openly: `AccountStoreTests.CountRowsAsync` (tables), `RequestHeaderTests` (a route parameter is filled with `1`), `HostSettingsTests` and the tests that pin the version name of the privacy policy.

</code_context>

<specifics>
## Specific Ideas

- Tests while the phase is built: run only the tests of what changed, never the full suite. The full test suite runs once, at the end of the phase. After a fix, run again only the tests that failed.
- The phase is built and proved on a local run with no Docker, no container and no database server.
- Use "versions" (v1, v2), never "MVP", in every text. Repository docs name no AI tool or agent.
- History and undo are Phase 16 and DOCX is Phase 10 in the roadmap; the change log is built for Phase 16.
- The research files plan row-level security with the first table, a `jsonb` column for the facts of an item, `xmin` as the version and a text table per language. ROADMAP.md and the decisions above win: no feature that only one database has, typed columns, a counted version and one empty language column.
- SQLite lets one writer in at a time, so the rule 'a save that lost is done again' is proved with a seam between the read and the write, as Phase 2 did. Two saves of one item at the same moment are tested for real in Phase 33.
- The filter must read the owner from the context instance. EF Core caches one model for all contexts, so an owner that is written into the model as a value would show one user's data to everyone. A test opens two contexts for two owners in turn and reads both.
- In a table that holds a class hierarchy EF Core takes a query filter on the root class only.
- The identity of a deleted row still counts: a composite foreign key and the filter `deleted` must not make the save of a parent fail.
- A test with texts that look like code (`<b>`, `**x**`, `{{x}}`, quotes, emoji, right-to-left text) proves that a bullet comes back exactly as it was typed.
- A test of link addresses covers mixed case (`JaVaScRiPt:`), leading blanks, control characters inside the scheme, an address with a user name, and an address without a host.
- The example data of tests and docs is invented. No real resume is read or copied into the repository.
- The phase is large. Keep it to about 15 to 20 plans, with ownership, the change log and their checks before the first route.

</specifics>

<deferred>
## Deferred Ideas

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

</deferred>
