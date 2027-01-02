# Phase 5: Library sections - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2027-01-01
**Phase:** 05-library-sections
**Areas discussed:** Kinds, parents and what a resume can tick, Fields, levels, dates and formatted text, Routes and contract, The library page with many sections, How the work splits into plans

No question was put to the owner: the run decides every grey area by its safest default. Each table shows the options that were weighed for one question.

---

## Kinds, parents and what a resume can tick

**Q1: Where are the new kinds stored?**

| Option | Description | Selected |
|--------|-------------|----------|
| As kinds of item in the one table, with their own typed columns | One rule for owner, version, order, deletion and record; a resume points at one table | ✓ |
| A table per kind | Smaller tables; every rule and every pointer of a resume exists once per kind | |
| One general kind with its fields in a JSON column | No migration for a new field; the database checks nothing, and Phase 4 decided for columns | |

**Q2: Is a skill an item of its own?**

| Option | Description | Selected |
|--------|-------------|----------|
| Yes, each skill is an item under a group | A resume can show one skill and leave out another | ✓ |
| No, a group has one text with all its skills | One field to type; a resume can take only the whole group, and splitting the text later is a guess | |
| Yes, and skills may also stand outside a group | More freedom; two lists for one thing, and LIB-06 asks for named groups | |

**Q3: How many custom sections may a user have?**

| Option | Description | Selected |
|--------|-------------|----------|
| Several, each an item with a title and items of its own | Serves volunteering and awards side by side; each has an id a resume can order | ✓ |
| One | The least work; a second topic has no place | |
| Special kinds for volunteering, awards, publications and courses | Better fields; the requirements put them into v2 | |

**Q4: May a group or a custom section be empty?**

| Option | Description | Selected |
|--------|-------------|----------|
| Yes | The user makes the group first and fills it after; no new refusal | ✓ |
| No, it is added with its first child, and the last child stays | The rule of a job and its role; it has no use here, because an empty group does no harm | |

**User's choice:** decided by the run default
**Notes:** Skills as items and the ids of custom sections are the two points that later phases cannot repair, so they exist now. Both are in QUESTIONS.md (101, 105).

---

## Fields, levels, dates and formatted text

**Q1: How is the level of a spoken language stored?**

| Option | Description | Selected |
|--------|-------------|----------|
| The six steps A1 to C2, and 'Native' | Known in Europe, exact, and can be turned into the words of a market | ✓ |
| Five words, such as 'basic' to 'native' | Common in resumes; words mean different things in each market and cannot become steps | |
| Free text | No limit; nothing can translate or check it | |

**Q2: How is the name of a spoken language stored?**

| Option | Description | Selected |
|--------|-------------|----------|
| Free text | It is printed as typed; the library is written in one language in v1 | ✓ |
| A language code from a list | Can be translated; needs a long list with names in every language, and v1 translates no library content | |

**Q3: What do the dates of education, projects and custom items mean?**

| Option | Description | Selected |
|--------|-------------|----------|
| Both optional; a start alone means 'still going on', an end alone means 'finished then' | The same meaning as for a role; a graduation year alone is enough; the form asks when it is not clear | ✓ |
| A start is required, as for a role | One rule for all; many people give only the year of graduation, and an award has no start | |
| A stored flag for 'still going on' | Says more; two fields can contradict each other, and a role has no such flag | |

**Q4: What form do the longer texts have?**

| Option | Description | Selected |
|--------|-------------|----------|
| The formatted text of Phase 4 without a change: one paragraph, bold, links | One form for the display, the editor, the PDF and the export | ✓ |
| Several paragraphs for summaries | Longer summaries; a second form of text, and a summary in a resume is short | |
| Plain text | The least work; research and the later phases expect bold and links in summaries | |

**Q5: Does a project have bullets?**

| Option | Description | Selected |
|--------|-------------|----------|
| No, a text; bullets can come later under the same parent rule | The smallest scope that meets LIB-09, and nothing stored changes later | ✓ |
| Yes, as a role does | Richer; the page, the routes and the resolver get a second home for bullets now | |

**Q6: What happens with the bound of a request body?**

| Option | Description | Selected |
|--------|-------------|----------|
| It rises openly to 24,576 bytes, with a test for the greatest item of each kind | The bounds of the texts stay; the protection stays | ✓ |
| The bounds of text and names are cut for the new kinds | No change of a protection; two sets of bounds, and a user of a script with long signs is refused earlier | |
| Nothing changes | The longest allowed project is refused with an answer the form cannot explain | |

**User's choice:** decided by the run default
**Notes:** Levels and the meaning of a missing end are the hardest to change, because data typed under one meaning cannot be read under another. They are in QUESTIONS.md (102, 103). The other fields are in 104, 105, 106, the bound is in 108.

---

## Routes and contract

**Q1: How does the app read the new sections?**

| Option | Description | Selected |
|--------|-------------|----------|
| The one read of the library answers them too | One answer with one revision; the resolver of Phase 6 needs all of it | ✓ |
| One read per section | Smaller answers; the page can show parts of two different states | |

**Q2: How do the changing routes look?**

| Option | Description | Selected |
|--------|-------------|----------|
| Four routes per kind in the shape of Phase 4 | Typed bodies, one rule for versions and refusals, and the walks over the routes cover them | ✓ |
| One general route for an item of any kind | Few routes; the body has a different form per kind, and the client loses its types | |

**Q3: Where do skills and custom items stand in the addresses?**

| Option | Description | Selected |
|--------|-------------|----------|
| Added and ordered under the parent, edited by their own id | The same as roles and bullets | ✓ |
| Always under the parent | The address repeats what the id already says, and a wrong pair needs a rule of its own | |

**User's choice:** decided by the run default
**Notes:** No new problem code and no new field code is needed.

---

## The library page with many sections

**Q1: How does the page stay usable with nine sections?**

| Option | Description | Selected |
|--------|-------------|----------|
| One page with all sections open and a list of links to them | Everything can be searched and seen; the rules of Phase 4 for focus and open forms hold | ✓ |
| Folded parts | A shorter page; an open form can be hidden, and the browser search can miss folded text | |
| A page or a tab per section | Short pages; each change of page meets the guard of an open form, and Phase 4 decided for one page | |

**Q2: How are several skills added?**

| Option | Description | Selected |
|--------|-------------|----------|
| One at a time, with the focus back on the add button after a save | Uses the form, the refusals and the record as they are | ✓ |
| One line with commas that makes several items | Faster; one save makes several items, and a refusal of one of them needs new rules | |

**Q3: How is the code of the sections shared?**

| Option | Description | Selected |
|--------|-------------|----------|
| One general list part that is told what differs, on top of the parts of Phase 4 | Passes the duplication check; a fix reaches every section | ✓ |
| Each section is written by itself after the pattern of contacts | Simple files; seven copies, which the check refuses | |
| A form made from a description of fields | The least code per kind; a second way to build forms beside the one that exists | |

**Q4: How does the form of a text with an error find its words?**

| Option | Description | Selected |
|--------|-------------|----------|
| By kind and field | The same field name can have a different text for a role and for a section | ✓ |
| By field name, with a longer field name per kind in the contract | No change in the app; the contract carries names only the texts need | |

**User's choice:** decided by the run default
**Notes:** The page is in QUESTIONS.md (108), its texts and the privacy policy are in 110.

---

## How the work splits into plans

**Q1: Along which line is the work cut?**

| Option | Description | Selected |
|--------|-------------|----------|
| The server by layer, the page by section after one plan that prepares the shared files | The enums, the migration, the contract and the texts have one owner in each wave; the sections run side by side | ✓ |
| One plan per kind, from the table to the page | Each plan shows a result; all of them change the same enums, the contract and the translation files | |
| One plan for the server and one for the page | No conflict; each is far too large for one builder | |

**Q2: Who owns the files that exist once?**

| Option | Description | Selected |
|--------|-------------|----------|
| One named plan per wave for the contract with the client, the migration, the texts and the browser tests | No merge of generated files, no busy port | ✓ |
| Each plan changes them, and the caller merges | No order is needed; generated files and the migration do not merge well | |

**User's choice:** decided by the run default
**Notes:** About 14 plans in 8 waves. The planner may join or split them.

---

## Decided autonomously

[auto] [Kinds, parents and what a resume can tick] — Q: "How does the domain class take nine more kinds when it has 17 of the 20 methods a type may have?" → Selected: "One general add and one general edit that take the values of a kind, and the existing kinds move to it" (reversible technical — decided autonomously: internal code behind the use cases)
[auto] [Kinds, parents and what a resume can tick] — Q: "How are the use cases and endpoints cut?" → Selected: "One use-case class and one endpoint class per kind, as in Phase 4; a parent and its child have one each" (reversible technical — decided autonomously: classes can be joined or split without a change of a route)
[auto] [Kinds, parents and what a resume can tick] — Q: "How are the columns named?" → Selected: "By the kind and the field, as in Phase 4, with no column shared by two kinds" (reversible technical — decided autonomously: a migration renames a column)
[auto] [Fields, levels, dates and formatted text] — Q: "How is the state of a new kind written to the change log?" → Selected: "One state writer per kind with the format number of Phase 4, and every stored field is in it" (reversible technical — decided autonomously: a later format number can change the form)
[auto] [Fields, levels, dates and formatted text] — Q: "Which check compares the two dates?" → Selected: "The check of a role is moved to one shared place and used for roles, education, projects, custom items and the two dates of a certification" (reversible technical — decided autonomously: it is one function with its own tests)
[auto] [Fields, levels, dates and formatted text] — Q: "How does the user pick a language level?" → Selected: "A plain select of the browser with seven options and no option chosen at first" (reversible technical — decided autonomously: it is one field of one form)
[auto] [Fields, levels, dates and formatted text] — Q: "Does the app suggest names of languages?" → Selected: "No, a plain text field" (reversible technical — decided autonomously: suggestions can be added to the same field later)
[auto] [Routes and contract] — Q: "Is the contract changed once or in steps?" → Selected: "In two steps, flat kinds first and then the kinds with children, so a fault of the shape is found on the simple kinds" (reversible technical — decided autonomously: it is only the order of the work)
[auto] [Routes and contract] — Q: "How do the walks over all routes learn the new routes?" → Selected: "One row per route in the sample table of Phase 4; a route without a row already fails a test" (reversible technical — decided autonomously: it is test data)
[auto] [The library page with many sections] — Q: "When are the texts written?" → Selected: "All of them in the first wave, by one plan" (reversible technical — decided autonomously: a text can be changed in any later plan that owns the file)
[auto] [The library page with many sections] — Q: "Where do the files of a section live?" → Selected: "In src/features/library, one part file, one form file and one style file per section; the researcher says whether folders are needed" (reversible technical — decided autonomously: files move without a change of behaviour)
[auto] [The library page with many sections] — Q: "How are the links to the sections shown on a narrow screen?" → Selected: "They wrap onto several lines and are not fixed to the top" (reversible technical — decided autonomously: it is a style)
[auto] [The library page with many sections] — Q: "Is a summary shown in full in the list?" → Selected: "Yes, with its label above it when it has one" (reversible technical — decided autonomously: it is the display of one item)
[auto] [How the work splits into plans] — Q: "Which decision record is written?" → Selected: "A new backend record 0010 for the kinds, their parents, the levels and the dates; 0009 stays as it is" (reversible technical — decided autonomously: a record can be replaced by a later one)
[auto] [How the work splits into plans] — Q: "Which proof belongs to which success criterion?" → Selected: "For 1 to 4 a browser test on the real backend that adds, edits, moves and deletes in the section and reads it again after a reload; for 5 the wrong-user test, the change log test and the order test over every new route and list" (reversible technical — decided autonomously: tests can be added or moved at any time)

## Claude's Discretion

- The names of classes, files, columns and translation keys, within the rules of the repository docs.
- The form of the general list part and of the general add and edit, as long as no kind has a copy of the shared logic.
- The exact sentences for empty sections, hints, boxes and delete questions, as drafts in both languages.
- The ids of the sections in the address, as long as they are English, short and stable.
- Spacing, card borders and the look of the links, within the design of Phases 2 and 4.
- The number of plans and waves, as long as the four single owners are kept.

## Deferred Ideas

- How many summaries one resume shows, what a tick of a group or a section does, and the order of sections in a resume: Phase 6.
- What a resume prints for a language level and for dates: Phases 7, 11 and 12.
- Another wording for texts other than a summary, a bullet, a role title and a job description: not in RES-03.
- Bullets under a project.
- Adding several skills from one pasted line.
- Levels of skills, years of experience with a skill, and suggestions of skills or languages.
- Codes for spoken languages.
- A credential number of a certification.
- Kinds of their own for volunteering, awards, publications and courses (LIBX-01, v2).
- Moving an item to another group, section or parent.
- Drag and drop.
- History and undo: Phase 16. Warnings about dates and missing parts: Phase 18. Computed values in a text: Phase 19.
- Photo and personal fields: Phase 11.
