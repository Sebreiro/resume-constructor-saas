# Phase 6: Resume selection - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2027-01-02
**Phase:** 06-resume-selection
**Areas discussed:** What a resume stores, What a resume shows: the rules of the resolver, Changes from elsewhere: the library, tabs and devices, Storage and routes on the server, The list of resumes and the composer, How the work splits into plans

No question was put to the owner: the run decides every grey area by its safest default. Each table shows the options that were weighed for one question.

---

## What a resume stores

**Q1: How does a resume hold its content?**

| Option | Description | Selected |
|--------|-------------|----------|
| Statements about library items by id, no text of an item | One source for every text; the resume is computed each time | ✓ |
| A copy of the chosen items | Easy to read; the copies drift from the library, which the product promises not to do | |
| One JSON document per resume with ids | One row to save; no foreign key, two tabs overwrite each other, and a difference to a parent is hard to read from it | |

**Q2: Which states has a tick?**

| Option | Description | Selected |
|--------|-------------|----------|
| In, left out, or no word yet | Serves the mark 'New' now and 'as the parent' in Phase 9 with the same form | ✓ |
| A row for a ticked item, no row for every other | The smallest table; 'left out' and 'never decided' are the same, so a derived resume could not hide what its parent shows | |
| A row for every item of the library, made with the resume | Simple to read; each new library item would have to be written into each resume | |

**Q3: How is the order of items stored?**

| Option | Description | Selected |
|--------|-------------|----------|
| A whole number per row that may be empty, written for the whole list at a reorder | The rule of the library; empty means 'no order of its own', which a derived resume needs | ✓ |
| One list of ids per list, as JSON | One write per move; no foreign key and one more form in the change log | |
| Text keys between two items | One row per move; SQLite and PostgreSQL sort texts differently (decided in Phase 4) | |

**Q4: Where is the order of the sections?**

| Option | Description | Selected |
|--------|-------------|----------|
| A row per fixed section, and the place of a custom section in its item row, in one sequence | Every row has one clear key and real foreign keys | ✓ |
| One table with a section number or an id of a custom section | One table to read; a key with an empty part is not unique in either database | |
| In the settings of the template (Phase 13) | CON-02 names it there; RES-02 needs it now, and two stored orders would need a rule for which wins | |

**Q5: How is 'new since the resume was made' known?**

| Option | Description | Selected |
|--------|-------------|----------|
| Computed: no word in the resume, and made later than the resume | Nothing to store and nothing to keep up to date | ✓ |
| A stored moment 'looked at until' per resume | One press marks all as seen; one more column and one more route, and it can be added later | |
| A stored list of new items per resume | Exact; the library would have to write into every resume at each add | |

**User's choice:** decided by the run default
**Notes:** The three states of a tick and the order that may be missing are what lets Phase 9 store a difference without a new form.

---

## What a resume shows: the rules of the resolver

**Q1: Where does the resolver stand?**

| Option | Description | Selected |
|--------|-------------|----------|
| In `src/shared/resume`, with no import from outside its folder | Every feature and a worker can use it; a lint rule can hold it | ✓ |
| In the feature of the composer | Next to its first reader; compare, releases and checks could not import it | |
| As a package of its own | The strongest border; the repository has one app and no workspace packages | |

**Q2: What does a tick of a parent do to its children?**

| Option | Description | Selected |
|--------|-------------|----------|
| The first tick takes everything under it, later ticks only the item itself | One press adds a job; a removal and a second press bring back the same choice | ✓ |
| It always takes everything, and a removal always clears everything | The common tree of checkboxes; one wrong press loses a careful choice, and there is no undo until Phase 16 | |
| Only the item itself | The simplest rule; a job with 20 bullets needs more than 20 presses | |

**Q3: What does a ticked job, group or custom section without a shown child show?**

| Option | Description | Selected |
|--------|-------------|----------|
| Nothing, and the composer says so at the tick | As Phase 5 settled for an empty group; no heading over nothing | ✓ |
| Its name alone | Exactly what is ticked; a printed resume with an empty heading looks broken | |

**Q4: Which order has a list that the user never ordered in the resume?**

| Option | Description | Selected |
|--------|-------------|----------|
| The order of the library, also when it changes later | The user orders once in the library; nothing is stored that the user did not do | ✓ |
| The order of the library at the moment the resume was made | No change from outside; each resume stores a full order from the start and a new item has no place | |

**Q5: What does a new resume show?**

| Option | Description | Selected |
|--------|-------------|----------|
| The name and the location only | Nothing goes out that the user did not choose | ✓ |
| Everything in the library | A full page at once; the user has to find what to remove, and contacts go out unasked | |
| The contacts, and nothing else | Fewer presses; a second rule beside 'the user ticks it' | |

**Q6: How many summaries may a resume show?**

| Option | Description | Selected |
|--------|-------------|----------|
| Any number that is ticked | One rule for every kind | ✓ |
| One; a second tick replaces the first | What most people want; a special rule in the resolver, in the screen and in derived resumes | |

**User's choice:** decided by the run default
**Notes:** The rules are few on purpose: an item is shown when it and everything above it is ticked. Warnings about odd choices belong to Phase 18.

---

## Changes from elsewhere: the library, tabs and devices

**Q1: What does a resume show for a library item that was deleted?**

| Option | Description | Selected |
|--------|-------------|----------|
| Nothing; its rows stay stored | The delete in the library means what it says, and an undo brings tick and place back | ✓ |
| A gap with 'removed from the library' and a way to bring it back | Nothing leaves without a word; bringing back does not exist before Phase 16 | |
| The delete is refused while a resume shows the item | No surprise; the user cannot clean up the library | |

**Q2: How does the mark 'New' go away?**

| Option | Description | Selected |
|--------|-------------|----------|
| By a tick or by 'Leave out', for one item or for all new ones | Both are decisions the resume can store already | ✓ |
| When the composer was opened once | No press; the user who looked too briefly never sees the mark again | |
| Only by a tick | The smallest scope; items the user does not want stay marked for ever | |

**Q3: Two tabs change ticks of one resume. What holds?**

| Option | Description | Selected |
|--------|-------------|----------|
| Each change is applied to what is stored, without a version | Ticks of different items both hold; no text can be lost | ✓ |
| The resume has one version and the second change is refused | Strict; quick presses in one tab and two open tabs would be refused all the time | |

**Q4: Two tabs reorder one list. What holds?**

| Option | Description | Selected |
|--------|-------------|----------|
| The rule of the library: the whole list is named, a wrong list is refused, else the later one holds | One behaviour in the product, and it finds faults of the app | ✓ |
| Any part of a list is accepted | No refusal; an app that forgets an item would change the order unseen | |

**User's choice:** decided by the run default
**Notes:** Pitfall 14 of the research asks for a visible state for a deleted item. It is put off to Phase 16, where the item can also be brought back.

---

## Storage and routes on the server

**Q1: How is a resume recorded in the change log?**

| Option | Description | Selected |
|--------|-------------|----------|
| As a second scope of the same two tables, with its own counter | Written in the same save by the same capture, as the roadmap asks | ✓ |
| In the scope of the library | No change of the capture; the history of one resume could not be told apart, and every tick would compete with edits of the library | |
| In a log of its own | Free form; the capture would exist twice | |

**Q2: How are ticks sent?**

| Option | Description | Selected |
|--------|-------------|----------|
| One route that says 'these ids are in' or 'these ids are out' | Repeating it does no harm, and one press with many items is one change | ✓ |
| The whole resume with every tick at each press | One simple route; two tabs overwrite each other | |
| One route per item | Small requests; the first tick of a job would be dozens of changes | |

**Q3: Does the server know the rules of ticks?**

| Option | Description | Selected |
|--------|-------------|----------|
| No, it checks ids, whole lists and bounds | The roadmap: one resolver, no rule written twice | ✓ |
| Yes, it refuses a ticked child under a parent that is not ticked | Tidier rows; the rule would exist in two languages | |

**Q4: How does the app learn when an item was made?**

| Option | Description | Selected |
|--------|-------------|----------|
| `createdAt` in the answer of the library | One more field of a fact that is stored already | ✓ |
| The answer of a resume lists its new items | No change of the library answer; the server would compute a part of the result | |

**User's choice:** decided by the run default
**Notes:** The capture and the repeat of a beaten save are made general first, and the library moves onto that form.

---

## The list of resumes and the composer

**Q1: How is a change in the composer saved?**

| Option | Description | Selected |
|--------|-------------|----------|
| At once, with a line that says whether everything is saved | The content changes at once anyway, and nothing is lost when the tab closes | ✓ |
| With a 'Save' button | The user decides; the page shows something that is not stored, and a reload shows another resume, which criterion 5 rules out | |

**Q2: What does the user see when a change fails?**

| Option | Description | Selected |
|--------|-------------|----------|
| The change and those behind it go back, with one text and 'Try again' | The page never shows something that is neither stored nor on its way | ✓ |
| The change stays on the page with a mark | Nothing jumps back; the page and the store differ for an unknown time | |

**Q3: Which page opens after a sign-in?**

| Option | Description | Selected |
|--------|-------------|----------|
| The list of resumes | The resume is why people come; row 98 left it to this phase | ✓ |
| The account page, as today | No change of tests; a page nobody needs daily | |
| The library | Right for the first day; later the resumes are opened more often | |

**Q4: How are items moved?**

| Option | Description | Selected |
|--------|-------------|----------|
| With 'Move up' and 'Move down', which pass the items that are not shown | Works with keyboard, screen reader and phone; each press changes the content | ✓ |
| With drag and drop beside the buttons | Faster for long lists; a library and two ways to test (row 97) | |

**Q5: How is the page laid out?**

| Option | Description | Selected |
|--------|-------------|----------|
| Choices left and content right from 960 px, one under the other below it | Both in view on a desktop; no hidden part on a phone | ✓ |
| Two tabs, 'Choose' and 'Content' | Short pages on a phone; the user does not see what a tick does | |

**User's choice:** decided by the run default
**Notes:** The content is one part that gets the resolved resume and nothing else, so Phase 7 can put the rendered page there.

---

## How the work splits into plans

**Q1: What is built first?**

| Option | Description | Selected |
|--------|-------------|----------|
| The domain, the resolver, the texts and the move of shared parts, side by side | Four parts with no common file; the resolver needs neither server nor client | ✓ |
| The server first, then the app | A plain order; the app waits for three waves | |
| One thin path through all layers first | Early proof; the single owners (contract, migration, texts) would block the next wave | |

**User's choice:** decided by the run default
**Notes:** The planner may cut differently as long as contract, migration, texts, lint settings and test ports have one owner in each wave.

---

## Decided autonomously

[auto] [What a resume stores] — Q: "What are the table and column names, and where do the domain classes live?" → Selected: "Tables `resume`, `resume_revision`, `resume_item` and `resume_section`, and a folder `Resumes/` beside `Library/` in each project" (reversible technical — decided autonomously: a migration renames a table or a column, and no code outside the mapping knows the name)
[auto] [What a resume stores] — Q: "Is a row removed when it says nothing any more?" → Selected: "No row is removed in this phase, because no action of the user takes a word back; Phase 9 adds 'as the parent again'" (reversible technical — decided autonomously: a row with two empty values means the same as no row)
[auto] [What a resume stores] — Q: "How are the states of a resume, a tick and a section written to the change log?" → Selected: "One state writer per kind with every stored field and the format number of Phase 4" (reversible technical — decided autonomously: a later format number can change the form, and old entries keep theirs)
[auto] [What a resume shows: the rules of the resolver] — Q: "Does the resolver reuse the types of the generated client or declare its own?" → Selected: "Its own, which the generated types fit by shape" (reversible technical — decided autonomously: types leave no trace in stored data and can be replaced in one file)
[auto] [What a resume shows: the rules of the resolver] — Q: "How are random cases made for its tests?" → Selected: "A small generator in the test folder with fixed seeds, no new package" (reversible technical — decided autonomously: it is test code)
[auto] [What a resume shows: the rules of the resolver] — Q: "Is the result kept in a cache?" → Selected: "No, it is computed again after each change; React keeps the last value" (reversible technical — decided autonomously: a cache can be put in front of a pure function at any time)
[auto] [Changes from elsewhere: the library, tabs and devices] — Q: "What happens when a tick names an item that was deleted meanwhile?" → Selected: "The common 404 and nothing is stored; the composer reads again" (reversible technical — decided autonomously: the server could skip such an id later without a change of the contract)
[auto] [Storage and routes on the server] — Q: "Does a change answer the whole resume or only the part that changed?" → Selected: "The whole resume, so that a tab also learns what another tab did" (reversible technical — decided autonomously: app and server ship together, and the app reads the answer in one place)
[auto] [Storage and routes on the server] — Q: "Do the filter and the setting of the change limit keep the word 'library' in their names?" → Selected: "They get a name that covers the library and the resumes" (reversible technical — decided autonomously: it is a name in the code and in the settings file, and nothing is deployed yet)
[auto] [Storage and routes on the server] — Q: "How do the walks over all routes learn the new routes?" → Selected: "One row per route in the sample table of Phase 4 and its tables of lists; a route without a row already fails a test" (reversible technical — decided autonomously: it is test data)
[auto] [The list of resumes and the composer] — Q: "How does a return address name one resume after a sign-in?" → Selected: "The list of allowed paths gets one pattern, `/resumes/` with a lower-case id of hexadecimal digits and hyphens and nothing after it; every other path is still compared by equality, and the comment, the docs and the tests change openly" (reversible technical — decided autonomously: without the pattern the user arrives on the list instead)
[auto] [The list of resumes and the composer] — Q: "How are changes sent one after another?" → Selected: "With the queue that the query library offers for changes of one scope, if research confirms that it holds after the page is left; else a small queue in the api module" (reversible technical — decided autonomously: it is one hook behind the composer)
[auto] [The list of resumes and the composer] — Q: "Where can a resume be renamed?" → Selected: "In the list; the composer shows the name as its title with a link to the list" (reversible technical — decided autonomously: the same form can be shown in the composer too)
[auto] [The list of resumes and the composer] — Q: "Which files does the composer live in?" → Selected: "A feature folder `src/features/resumes`, which imports nothing from `src/features/library`" (reversible technical — decided autonomously: files move without a change of behaviour)
[auto] [The list of resumes and the composer] — Q: "Are long parts of the choices folded?" → Selected: "No, all sections are open, as on the library page" (reversible technical — decided autonomously: it is the display of one list)
[auto] [How the work splits into plans] — Q: "Which decision records are written?" → Selected: "One in the backend for the stored form of a resume and the second scope of the change log, one in the app for the resolver and its output, each with the next free number" (reversible technical — decided autonomously: a record can be replaced by a later one)
[auto] [How the work splits into plans] — Q: "Which proof belongs to which success criterion?" → Selected: "For 1 to 4 browser tests on the real backend with a reload and a look at the library; for 5 the pure tests, a composer test that holds the answer back and sees the content already changed, and a browser test on three engines that compares the content before the answer, after it, after a reload and in a second browser" (reversible technical — decided autonomously: tests can be added or moved at any time)

## Claude's Discretion

- The names of classes, files, types, functions and translation keys, within the rules of the repository docs.
- The exact sentences of the screens in both languages, as drafts.
- The width of the composer page, the spacing, and the look of the choices, the mark 'New' and the saving line, within the design of Phases 2, 4 and 5.
- How much of an item its choice shows, as long as the user can tell two items apart.
- Whether the links to the sections of the library page are used in the composer too.
- The exact form of the order request for sections, as long as it names every section once.
- The number of plans and waves, as long as the single owners are kept.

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
