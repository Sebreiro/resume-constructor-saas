# Phase 4: Library core - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2027-01-01
**Phase:** 04-library-core
**Areas discussed:** Ownership and isolation, Library items: identity, kinds and order, Bold text and links in a bullet, Saving: the change log and two tabs, Routes and screens

No question was put to the owner: the run decides every grey area by its safest default. Each table shows the options that were weighed for one question.

---

## Ownership and isolation

**Q1: How does a row say whose it is?**

| Option | Description | Selected |
|--------|-------------|----------|
| `account_id` on every table, child tables and the log included, and composite foreign keys between owned rows | One rule for filters, export, deletion and row-level security; the database refuses a mixed parent | ✓ |
| `account_id` on the root tables only | Fewer columns; a child is reached only through its parent, and one direct query by id forgets it | |
| A database or a schema per account | The strongest split; migrations and the operator's views become a project of their own | |

**Q2: How does the query filter learn the owner?**

| Option | Description | Selected |
|--------|-------------|----------|
| The owner is an argument from API down to the type that opens a context; no owner reads nothing | Visible in every signature, works for background jobs, one place for Phase 33 | ✓ |
| An ambient 'current user' service injected into the context | Shorter signatures; a job without a request has no user, and the failure is silent | |
| A `where` on the owner in every query | No machinery; one forgotten line shows another user's data | |

**Q3: What makes a missing owner column or filter fail?**

| Option | Description | Selected |
|--------|-------------|----------|
| A test that walks the EF Core model, with a short list of tables that are not owned and two bad samples | Sees what is really mapped, filters included | ✓ |
| An architecture test over the source files | Needs no host; cannot see a filter that is set in code | |
| A code review rule | Nothing to build; the roadmap asks for a check that fails | |

**Q4: What does a request for another user's item answer?**

| Option | Description | Selected |
|--------|-------------|----------|
| `404`, the same as for an unknown or a deleted item | Tells nothing about other accounts | ✓ |
| `403` | Says that the id exists | |

**User's choice:** decided by the run default
**Notes:** The ways around the filter are closed by banned APIs (`IgnoreQueryFilters`, bulk updates and bulk deletes). Eight existing uses outside the user data get a recorded suppression. The web app must also drop the cached answers of the last user, which no phase needed before.

---

## Library items: identity, kinds and order

**Q1: How are the kinds of items stored?**

| Option | Description | Selected |
|--------|-------------|----------|
| One table for all kinds, one class per kind, typed columns | One foreign key for resumes, one filter, one log; later reshaping by ordinary migrations | ✓ |
| One table with the fields as one JSON text | A new kind needs no migration; a stored document cannot be reshaped later, because raw SQL is banned | |
| One table per kind | The plainest schema; a resume needs one reference per kind, and the rules are repeated ten times | |

**Q2: What is the identity of an item?**

| Option | Description | Selected |
|--------|-------------|----------|
| A version 7 `Guid` made by the server, never changed and never used again | As the account id; sorts by time; cannot be chosen by a client | ✓ |
| A `Guid` made by the client | A repeated request adds no second item; a client can try the ids of others | |
| A counter of the database | Short; tells how many items exist and is easy to guess | |

**Q3: How is the order of a list kept?**

| Option | Description | Selected |
|--------|-------------|----------|
| A whole number per item; a reorder sends the whole list of ids | Easy to check, one request, equal on both databases | ✓ |
| A text key between two neighbours | One row per move; SQLite and PostgreSQL sort text differently | |
| A list of ids on the parent | One row per move; an id in the list can point at nothing | |

**Q4: What does deleting an item do?**

| Option | Description | Selected |
|--------|-------------|----------|
| Mark it and everything under it; the rows stay | References of resumes never break; an undo is exact | ✓ |
| Remove the rows | Less is stored; resumes of Phase 6 would lose what they point at | |
| Refuse while something is under it | No surprise; many clicks to delete one job | |

**Q5: How are contacts stored?**

| Option | Description | Selected |
|--------|-------------|----------|
| As items of one list with a type, a value and a label | A resume can leave one out; several of one type | ✓ |
| E-mail and phone as fields of the profile, links as items | A simpler form; a resume cannot leave out only the phone number | |
| Everything as fields of the profile | The smallest; a fixed number of links | |

**Q6: How are the dates of a role stored?**

| Option | Description | Selected |
|--------|-------------|----------|
| As `YYYY-MM` or `YYYY`; no end means current | No time zone, no invented day, sorts as text | ✓ |
| As a date with the first day of the month | A standard type; a year without a month cannot be told apart | |
| As free text | Any wording; no check and no computed years later | |

**User's choice:** decided by the run default
**Notes:** PROJECT.md asks for a language slot in the schema, which the roadmap does not repeat in this phase; one empty column keeps it. The profile is a table of its own, because a resume never leaves it out. The Domain project is created now.

---

## Bold text and links in a bullet

**Q1: In which form is the text stored?**

| Option | Description | Selected |
|--------|-------------|----------|
| A list of runs: text, bold, link address | No parser, no escape, one form for preview, PDF, DOCX, compare and AI | ✓ |
| Markdown | Short and readable; needs a parser in two languages and escapes for every star in a text | |
| HTML, cleaned on save | Every editor makes it; the cleaning is a security duty for ever | |
| The document of the editor | No change between the two forms; the stored data depends on one library | |

**Q2: Which link addresses are allowed?**

| Option | Description | Selected |
|--------|-------------|----------|
| `https`, `http` and `mailto`, checked by the server and again before display | Covers what a resume links to; no script address | ✓ |
| `https` only | The strictest; some old company sites have no `https` | |
| Everything except a list of bad schemes | Nothing useful is refused; such a list is never complete | |

**Q3: How does the user edit it?**

| Option | Description | Selected |
|--------|-------------|----------|
| A small editor on Tiptap with a closed schema | Bold and links are seen as they print; a well-known library | ✓ |
| A text field with markup signs and two buttons | No dependency; the user reads signs | |
| An editable element written by hand | No dependency; selection and paste differ in every browser | |

**User's choice:** decided by the run default
**Notes:** The newest release of the editor was one day old on 2027-01-01, so the pin is `3.35.1` of 2026-11-27. The first plan that needs the package proves it before the editor is built, and two fallbacks are named. The stored form does not depend on the editor.

---

## Saving: the change log and two tabs

**Q1: What does the change log hold?**

| Option | Description | Selected |
|--------|-------------|----------|
| The state of each touched item before and after, grouped by save | An undo and a display need no other row; works for every kind | ✓ |
| The command and its inverse | Small rows; each action needs a second, hand-written one, and a wrong inverse is found only at an undo | |
| A full copy of the library per save | The simplest undo; grows fast | |

**Q2: Who writes it?**

| Option | Description | Selected |
|--------|-------------|----------|
| The data access layer, on every save, from the tracked rows | No feature can forget it; same transaction | ✓ |
| Each use case | Freer wording; the first forgotten call leaves a hole that cannot be filled | |
| Triggers of the database | Nothing slips through; raw SQL is banned, and two databases need two sets | |

**Q3: What gives the changes their order?**

| Option | Description | Selected |
|--------|-------------|----------|
| A revision per library that every save raises and compares | A strict order without a clock; two saves at one moment cannot both hold | ✓ |
| The time | No extra row; two saves can have one time | |
| A counter of the database | Cheap; the order of ids is not the order of commits on PostgreSQL | |

**Q4: What happens when two tabs edit the same item?**

| Option | Description | Selected |
|--------|-------------|----------|
| The second save is refused by the version of the item, and the user picks | No text is lost silently | ✓ |
| The last save wins | No message; the text of the first tab is gone without a word | |
| One version for the whole library | One number; an edit of one bullet blocks an open form of another | |
| Merge the two texts | No question to the user; wrong merges in a resume are worse than a question | |

**Q5: What about two reorders?**

| Option | Description | Selected |
|--------|-------------|----------|
| The list must hold the same items; then the later one wins | No text is at risk; both are in the log | ✓ |
| Refuse the second one by a version of the list | Stricter; a question to the user for a small matter | |

**User's choice:** decided by the run default
**Notes:** This settles the point that STATE.md names as open before the first write, and the disagreement between the research files. The roadmap builds history and undo in Phase 16.

---

## Routes and screens

**Q1: How does the app read the library?**

| Option | Description | Selected |
|--------|-------------|----------|
| One route with the whole library | What the resolver of Phase 6 needs; one query in the app | ✓ |
| One route per list | Smaller answers; many requests for one page, and parts of different age | |

**Q2: How are changes sent?**

| Option | Description | Selected |
|--------|-------------|----------|
| One route per kind and action | Typed bodies, clear errors, simple to test route by route | ✓ |
| One route for commands of every kind | One place to check; one large body type, weak typing in the generated client | |
| The whole library on every save | One route; over the body limit, and two tabs overwrite each other | |

**Q3: How does the user reorder a list?**

| Option | Description | Selected |
|--------|-------------|----------|
| Buttons 'Move up' and 'Move down' | Keyboard, touch and every browser, no dependency | ✓ |
| Drag and drop with a library | Faster for long lists; a dependency and much more testing | |
| Both | The best comfort; the cost of drag and drop now | |

**Q4: When is an edit saved?**

| Option | Description | Selected |
|--------|-------------|----------|
| With 'Save' in the form of the item | Clear, one change set per decision; the owner put saving while typing after v1 | ✓ |
| While typing | No lost text; out of scope, and a log full of half words | |

**Q5: Is a form library or a component library added (open question 35)?**

| Option | Description | Selected |
|--------|-------------|----------|
| Neither | Each form holds one item with few fields; the parts of Phase 2 serve it | ✓ |
| `@tanstack/react-form` | Helps with long nested forms; there is none | |
| `react-aria-components` | Ready parts for menus, dialogs and drag and drop; none is needed yet | |

**User's choice:** decided by the run default
**Notes:** The page after sign-in stays the account page until resumes exist. The draft privacy policy and its version name change, because the product now stores the content of a library.

---

## Decided autonomously

[auto] [Ownership and isolation] — Q: "Where do the filter and the check on save live?" → Selected: "In the context, set up once for every entity that implements the owner interface; the type that opens a context for an owner is the only way to get one for user data" (reversible technical — decided autonomously: it is local to the persistence folder of DAL)
[auto] [Ownership and isolation] — Q: "How does the web app drop the data of the last user?" → Selected: "Every query that holds user data has a key under one common prefix, and one rule beside the query client removes them when the session answer turns to signed out or to another account" (reversible technical — decided autonomously: it is one rule in the app shell)
[auto] [Ownership and isolation] — Q: "What does a library route answer when the account of the session is gone?" → Selected: "401 with the code NotSignedIn and the end of the session, as every route that needs a session does; the read asks for it too and does not answer an empty library" (reversible technical — decided autonomously: it is an existing rule applied to new routes)
[auto] [Library items: identity, kinds and order] — Q: "How are the numbers of an enum stored?" → Selected: "As whole numbers with pinned values, as the document kinds of Phase 2 are; a value is only added" (reversible technical — decided autonomously: Phase 33 makes the schema again before any user exists)
[auto] [Library items: identity, kinds and order] — Q: "How does a use case change the library?" → Selected: "It loads the library of the owner, applies one change through the domain classes, which check the rules, and saves; a library is at most 2,000 small rows" (reversible technical — decided autonomously: the loading is inside the store and can be narrowed without a change of a port)
[auto] [Bold text and links in a bullet] — Q: "Where does the code for formatted text live in the app?" → Selected: "In a shared module of its own, with the display of runs, the editor and the change between the two, because Phases 5, 6 and 8 use it" (reversible technical — decided autonomously: a module can be moved)
[auto] [Saving: the change log and two tabs] — Q: "How are the states written and read?" → Selected: "By hand-written mapping to a JSON text with a format number, in one class per kind, with System.Text.Json; no entity is serialized directly" (reversible technical — decided autonomously: a new format gets a new number and a reader, and old rows stay as they are)
[auto] [Saving: the change log and two tabs] — Q: "How does the app show a change?" → Selected: "After a successful call it asks the library again and shows the answer; a reorder shows the new order at once and goes back when the call fails" (reversible technical — decided autonomously: it is local to the calls of the api module)
[auto] [Saving: the change log and two tabs] — Q: "What happens to an open form when the library is loaded again?" → Selected: "The form keeps its typed values and the version it was opened with" (reversible technical — decided autonomously: it is local to the form)
[auto] [Routes and screens] — Q: "How do the forms of two features share their code?" → Selected: "The parts of Phase 2 that are not about accounts (running a request of a form, the error lines, the texts of a field error) move from the account feature into a shared module, because one feature may not import another and the duplication check fails on a copy" (reversible technical — decided autonomously: files can be moved)
[auto] [Routes and screens] — Q: "Where does the new app code live?" → Selected: "A feature folder src/features/library, the calls and the library query in the api module, one new translation namespace" (reversible technical — decided autonomously: folders can be moved)
[auto] [Routes and screens] — Q: "Which decision records are written?" → Selected: "Backend 0008 (ownership and isolation) and 0009 (library items, the change log and versions); frontend 0004 (formatted text: runs, the editor, no raw HTML)" (reversible technical — decided autonomously: a record is a document, and a later record can supersede it)
[auto] [Routes and screens] — Q: "Which proof belongs to which success criterion?" → Selected: "A browser test on the real backend for each of 1, 2 and 3; for 4 the wrong-user test over every route, the model check with two bad samples, a test of a context without an owner and a browser test with a second user on the same browser; for 5 a test over every changing route, a test of a failed log write and tests that an id stays the same" (reversible technical — decided autonomously: tests can be added or moved without touching the product)

## Claude's Discretion

- The names of the owner interface, the types that open a context and that save, ports, use cases, DTOs, operations, problem codes, action codes, translation keys and shared modules.
- How use cases and stores are split by kind; whether the capture on save is an override of the context or an interceptor.
- The further columns and the indexes of the log tables, the index for the read of a library, and how often a lost save is done again.
- The Tiptap packages the closed schema needs, and whether the editor is loaded only with the library page.
- Layout and CSS of the library page, and the new parts of `shared/ui`.
- Whether leaving the page with unsaved text asks first.
- The wording of the draft texts and the new version name of the privacy policy; how docs are split.

## Deferred Ideas

- The other library kinds: Phase 5.
- What a resume shows for a deleted item, 'used in these resumes' before a delete, the mark for a new item, the page after sign-in: Phase 6.
- Drag and drop and a component library: when the composer of Phase 6 needs them, or when the owner asks.
- Moving a bullet to another role and a role to another job: not in the requirements of v1.
- Photo and personal fields: Phase 11.
- The history screen, undo, the source of a change, how long history is kept, removing deleted items for good: Phase 16.
- Content warnings: Phase 18. Computed values in a text: Phase 19. Export and deletion: Phase 20.
- Row-level security and two saves at the same moment: Phase 33. A page security policy: Phase 7.
- Saving while typing, a trash, texts in more than one language, accessibility to WCAG 2.1 AA: after v1.
