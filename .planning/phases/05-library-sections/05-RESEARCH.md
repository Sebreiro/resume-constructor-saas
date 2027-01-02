# Phase 5: Library sections - Research

**Researched:** 2027-01-01
**Domain:** nine more kinds in an existing library: .NET 10 domain, EF Core 10 on SQLite, minimal APIs with a published contract, React 19 page
**Confidence:** HIGH for the code that exists and for the migration, MEDIUM for the page with very many items

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

#### Kinds, parents and what a resume can tick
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

#### Fields, levels, dates and formatted text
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

#### Routes and contract
- `GET /api/library` stays the one read and answers the whole library. It gains the lists `summaries`, `education`, `skillGroups` (each with `skills`), `spokenLanguages`, `projects`, `certifications` and `customSections` (each with `items`), each in the user's order and never null. — **Reversibility:** costly — every later screen and the resolver of Phase 6 read this answer.
- Each new kind has the four routes of a Phase 4 kind: add, edit, delete with the version in the query, and order. That is 36 routes. — **Reversibility:** costly — the routes are in the published contract and in the generated client.
- The addresses of the root kinds are `/api/library/summaries`, `/education`, `/skill-groups`, `/spoken-languages`, `/projects`, `/certifications` and `/custom-sections`, each with `/{id}` and `/order`. The id has a name of its own in the address, such as `{projectId}`, because the wrong-user test finds ids by name.
- The children are added and ordered under their parent and edited by their own id: `/skill-groups/{skillGroupId}/skills` and `/skills/{skillId}`, `/custom-sections/{customSectionId}/items` and `/custom-items/{customItemId}`.
- An add of a root kind carries `libraryId` in the body, as the add of a job does, so a page of another account is refused.
- The rules of answers stay as they are: 404 for what does not exist or is not the user's, 409 for an older version and for an order that does not match, the same save that changes nothing stores nothing, the same limit on changes in a time. There is no new problem code.
- The names of the fields in a body are the plain names, such as `name`, `level`, `issued` and `expires`. A text is `runs`, and its errors stand at `runs` and `runs.link`, as for a bullet. The existing field codes are enough; a level that is missing or not in the list gets the code `Invalid`, as the type of a contact does.

#### The library page with many sections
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

#### How the work splits into plans
- The work is cut so that plans of one wave share no file. Four things exist once and have one owner in each wave: the contract with the generated client, the migration, the translation files with the privacy text, and the fixed ports of the browser tests.
- Wave 1 has two plans: the domain (kinds, values, rules, bounds, a general add and edit) and all texts of the phase in both languages with the privacy version. The texts are written first because each language has one file that every section needs.
- Wave 2 has two plans: the data access (columns, mappings, state writers, the one migration, the filled library of the tests) and the foundation of the page (texts per kind, the general list part, the links to the sections, dates that may be missing), which is proved on the contacts that already exist.
- Wave 3 has two plans: the use cases and routes of the five flat kinds, with the whole read answer, the body bound, the contract and the generated client; and the field groups of all new forms with their checks, one file per kind, which need no client.
- Wave 4 has one plan: the use cases and routes of skill groups, skills, custom sections and custom items, with the contract and the generated client.
- Wave 5 has one plan: the calls and the mocks for all new routes, and an empty part per section that is already on the page. After it each section has files of its own.
- Wave 6 has four plans side by side, each in its own files: summaries and projects; education and certifications; languages and skills; custom sections. None of them runs the browser tests against the backend.
- Wave 7 has one plan with the browser tests of all success criteria on the real backend. Wave 8 has one plan for the docs and the decision record.
- The planner may join or split these plans. The rule about the four single owners stays.

#### Decided autonomously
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

### Deferred Ideas (OUT OF SCOPE)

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
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| LIB-05 | User can keep several summaries | Kind 5 `Summary`, a flat list. Its text is the formatted text of Phase 4, so the rule of a bullet becomes shared ("Pattern 1", "Shared rules") |
| LIB-06 | User can keep skills in named groups | Kinds 6 `SkillGroup` and 7 `Skill`. A child takes its parent as an object, as `Role` does ("Pattern 1"); the list tests need a table of addresses, because the address and the JSON name differ ("Tests, lists and switches") |
| LIB-07 | User can add education entries | Kind 8 `Education`, two dates that may be missing, an optional text ("Shared rules", Pitfalls 5 and 6) |
| LIB-08 | User can add spoken languages with a level | Kind 9 `SpokenLanguage`, a contract enum with `Unknown = 0` ("Code Examples") |
| LIB-09 | User can add projects | Kind 10 `Project`, a link by the rule of a contact link, the raised body bound |
| LIB-10 | User can add certifications | Kind 11 `Certification`, two dates, an expiry before the issue date refused by the shared date rule |
| LIB-11 | User can add a custom section with a title of their own and items in it | Kinds 12 `CustomSection` and 13 `CustomItem`, the second pair of parent and child |
| all | Order, privacy, record (success criterion 5) | One row per route in `RouteSamples`; the walks of Phase 4 prove the rest ("Tests, lists and switches") |
</phase_requirements>

Marks used below: a path with lines was opened and read on 2027-01-01 at commit `965ae3c`. A statement that depends on
plan 19 of Phase 4, which was being built then, says "(check against the merged code of 04-19)". Backend paths start at
`src/backend/resume-constructor-core/`, and a project is named by its last part: `Domain/…` is
`ResumeConstructor.Core.Domain/…`, `IntegrationTests/…` is `ResumeConstructor.Core.IntegrationTests/…`. App paths start
at `src/frontend/user-app/`.

## Summary

The phase adds no mechanism. Owner, version, order, deletion, change log, answers and limits are general already:
`UserLibrary.Delete`, `Order` and `ListOf`, `LibraryChangeRunner`, `LibraryAnswers`, `useItemSave`, `useItemOrder` and
`useItemDelete` know no kind. What names the kinds is a limited set of lists, switches and tests, all listed below. The
work is to make the last kind-bound parts general first, and then to add nine small sets of files.

Three things decide the plan. First, the model and its proofs move together: as soon as a kind is mapped, the change log
tests, the count of entities, the filler of the tests and the migration have to know it, so one plan of the data layer
does all nine kinds at once. Second, the response of the library is a closed type: when it gains seven lists, two
fixtures of the app's mocks stop compiling in the same commit, so the plan that changes the contract also touches
`src/api/library-mock-scenarios.ts`. Third, the duplication check of the app counts import lines: two files that start
with seven equal import lines already fail it (measured), so a kind must import one or two general parts and not eight.

The migration is safe going up. A trial with the repository's versions showed `Up` as plain `ALTER TABLE … ADD … NULL` in one
transaction; the rows of Phase 4 stayed as they were and were read with their versions. Going down is another matter: it
builds the table again outside one transaction, and rows of the new kinds stay behind. It works, but it is a tool for a
developer's own database only.

**Primary recommendation:** build in the eight waves of CONTEXT with the file owners of "Plans that can run side by
side"; give the domain three base classes for values (`ItemValues`, `RootValues`, `ChildValues`), the use cases a general
add and edit in `LibraryChangeRunner`, the endpoints one mapping helper, and the app one `ItemSection` that gets its
calls through one uniform set of four functions per kind.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Rules of a kind: required, lengths, dates, links, text | API / Backend (Domain) | Browser, as a copy for quick errors | The server decides; the browser check only saves a trip |
| Owner, version, order, deletion, record of a change | API / Backend (Domain and DAL) | Database: keys with the owner | Built in Phase 4, used without a change |
| Columns, discriminator, migration | Database / Storage (DAL) | none | One table for all kinds |
| Addresses, codes, bounds of a body, limits | API / Backend (API) | none | Published contract |
| "A start with no end needs the box" | Browser | none | CONTEXT: the server accepts it and stores no flag |
| Section links, focus, one open form | Browser | none | No server part |
| Texts, words of a level, form of a date | Browser (translation files) | none | The server sends codes only |

## Standard Stack

This phase installs nothing. No pin and no lock file changes: `Directory.Packages.props`, every `packages.lock.json`,
`package.json` and `pnpm-lock.yaml` stay as they are. A plan that changes one of them went off its way.

| Library | Version | Used for |
|---------|---------|----------|
| `Microsoft.EntityFrameworkCore.Sqlite`, `.Design` | 10.0.16 | Columns, discriminator, migration [VERIFIED: Directory.Packages.props:15-16, `Version="[10.0.16]"`] |
| `dotnet-ef` (local tool) | 10.0.16 | Scaffolding the one migration [VERIFIED: the tool manifest of the backend, `"version": "10.0.16"`] |
| `@tanstack/react-query`, `@tanstack/react-router` | 5.105.0, 1.170.46 | Calls, section addresses, the guard [VERIFIED: package.json] |
| `@tiptap/*` | 3.35.1 | The formatted text field, unchanged [VERIFIED: package.json] |
| `zod` | 4.6.7 | Generated schemas [VERIFIED: package.json] |
| orval, msw, jscpd, Playwright | 8.45.0, 3.0.3, 5.4.2, 1.64.1 | Generated client, mocks, duplication check, browser tests |

**Alternatives:** none to weigh. CONTEXT fixes one table, one page, one text form and the select of the browser.

## Package Legitimacy Audit

Not needed: the phase installs no package. Removed: none. Suspicious: none.

## Architecture Patterns

### How a change runs

```
Browser                                   Backend                                        SQLite
-------                                   -------                                        ------
/library#skills
  section links ---- view and focus only
  ItemSection / ItemForm (one open form)
      | check of the kind (quick errors)
      | add / edit / delete / order
      v
  calls of the kind (uniform four) --->   request header, body <= 24,576 bytes
                                          session -> account id
                                          LibraryChangeLimit (429)
                                          endpoint of the kind: body -> values
                                          service of the kind: XValues.Check
                                              | broken rule -> 400 with fields
                                              v
                                          LibraryChangeRunner.AddAsync / EditAsync
                                              | ILibraryStore.ChangeAsync  ----------->  load library_item (owner,
                                              v                                          not deleted)
                                          UserLibrary.Add / Edit / Delete / Order
                                              | refused -> 404 / 409
                                              v
                                          save: owner check, ChangeCapture,
                                          StateWriters (one per kind) ------------->     library_item + change_set +
                                              |                                          change_entry, one transaction
  read GET /api/library again  <-----------   200 item / 204
      v
  lists of the nine sections
```

### Recommended structure

```
Domain/Library/            ItemValues.cs RootValues.cs ChildValues.cs; per kind X.cs, XValues.cs; LanguageLevel.cs
                           TextRules.cs (from BulletRules), DateRange check, link check in ValueReader
Application.Abstractions/Library/   per kind IXService.cs XDto.cs XValuesDto.cs
Application/Library/       per kind XService.cs; LibraryMapping split: work, flat kinds, groups and sections
DAL/Library/               LibraryKindMapping split in two files; DAL/ChangeLog/ one XStateWriter.cs per kind
API/Library/               per kind XEndpoints.cs; KindRoutes helper; LibraryResponses split like the mapping
API.Abstractions/Library/  per kind AddXRequestDto EditXRequestDto XResponseDto
src/features/library/      general: item-section.tsx, item-list.tsx, section-links.tsx, date-fields.tsx, text-rules.ts
                           per kind: project-values.ts, project-fields.tsx, projects-section.tsx and their tests
```

**Folders in the app:** not needed. The folder has 64 files today and would hold about 110; the checks look at names and
imports, not at counts. A move into folders would touch every import of plan 19 and gives nothing a prefix does not.

### Pattern 1: one add and one edit, by the type of the values (question 3)

`UserLibrary` has 17 methods of the 20 allowed (`docs/code-style.md:77-89`: 60 lines in a member body, 500 in a type, 20
methods, 15 fields, coupling 95 per type). `Delete<TItem>`, `Order<TItem>`, `ListOf<TItem>` and the private `AddTo` and
`Edit<TItem>` are general already [VERIFIED: Domain/Library/UserLibrary.cs:65-299]. Only the public adds and edits name a
kind. They go away when the values know how to make and to change their item:

```csharp
public abstract class ItemValues<TItem> where TItem : LibraryItem
{
    private protected ItemValues() { }
    internal abstract bool ApplyTo(TItem item);          // calls item.Edit(values: this)
}

public abstract class RootValues<TItem> : ItemValues<TItem> where TItem : LibraryItem
{
    private protected RootValues() { }
    internal abstract TItem Make(ItemSeed seed, Guid accountId, int position);
}

public abstract class ChildValues<TItem, TParent> : ItemValues<TItem>
        where TItem : LibraryItem where TParent : LibraryItem
{
    private protected ChildValues() { }
    internal abstract TItem Make(ItemSeed seed, TParent parent, int position);
}

// UserLibrary
public LibraryChangeResult Add<TItem>(ItemSeed seed, RootValues<TItem> values) where TItem : LibraryItem;
public LibraryChangeResult Add<TItem, TParent>(Guid parentId, ItemSeed seed, ChildValues<TItem, TParent> values)
        where TItem : LibraryItem where TParent : LibraryItem;    // parent missing or of another kind: NotFound
public LibraryChangeResult Edit<TItem>(Guid id, int version, ItemValues<TItem> values) where TItem : LibraryItem;
```

| Values | Base class | Note |
|--------|------------|------|
| `ContactValues`, `SummaryValues`, `SkillGroupValues`, `EducationValues`, `SpokenLanguageValues`, `ProjectValues`, `CertificationValues`, `CustomSectionValues` | `RootValues<X>` | |
| `RoleValues` | `ChildValues<Role, Job>` | |
| `BulletValues` (new, wraps the text) | `ChildValues<Bullet, Role>` | Today a bullet takes a `FormattedText` itself, which cannot carry the two methods |
| `SkillValues`, `CustomItemValues` | `ChildValues<Skill, SkillGroup>`, `ChildValues<CustomItem, CustomSection>` | |
| `JobValues` | `ItemValues<Job>` only | So no one can add a job without its role: it does not compile. `AddJob(jobSeed, jobValues, roleSeed, roleValues)` stays |

`UserLibrary` then has 12 methods (constructor, `ListOf`, `SaveProfile`, two `Add`, `AddJob`, `Edit`, `Delete`, `Order`,
`AddTo`, `Done`, `Refuse`) and never grows with a kind. The shape was compiled and run in a throwaway
project: the compiler finds `TItem` and `TParent` from the values, and the trial gave added, added under its parent, not
found for a parent of another kind, changed, version changed, the same, and not found for values of another kind
[VERIFIED: trial of 2027-01-01, SDK 10.0.404]. An order of the checks to keep: the parent is looked up
before the room, as `AddRole` does today.

**What moves with it, in the same plan:** the services `ContactService`, `JobService`, `RoleService`, `BulletService`
(`Application/Library/`), and in `IntegrationTests/`: `Domain/UserLibraryTests.cs` (about 25 calls),
`Infrastructure/LibraryFiller.cs`, `Library/BulletTests.cs`, `Library/ChangeLogTests.cs`, `Library/ContactTests.cs`,
`Library/LibraryReadTests.cs`, `Library/LibrarySaveTests.cs`, `Library/LibraryUseCaseTests.cs`,
`Library/ProfileAndContactUseCaseTests.cs`, `Persistence/OwnedContextTests.cs`. So the domain plan owns these files in
its wave.

### Pattern 2: shared rules instead of rules of one kind

| Rule today | Where | Becomes |
|------------|-------|---------|
| Two dates: the end is before the start gives `Invalid` on the end | `RoleValues.Check`, lines of `endDate.IsBefore(other: startDate)` | A method of `ValueReader` with the two fields as arguments: role, education, project, custom item, and issued and expires of a certification. With a missing date it refuses nothing |
| A text and its `TextProblem` | `BulletRules.Check` | `TextRules`, required and optional. Optional: runs that are left out, empty or only white space give null, never an empty list |
| A link address | private in `ContactValues` | A method of `ValueReader`: trim, length, `LinkAddress.IsWebAddress` |
| `LibraryField.RoleTitle`, `BulletText`, … | `Domain/Library/LibraryField.cs` | General names, see below |

`LibraryFieldPaths.PathOf` is one switch with 13 arms. One value per kind and field would make about 35 arms and pass the
limit of 25 for cyclomatic complexity (`CA1502`). The field error carries the path and the use case knows the kind, so the
kind is not needed in the enum. General names give 21 arms: `FullName`, `Location`, `ContactType` (`type`), `ContactValue`
(`value`), `Label`, `Company`, `JobDescription` (`description`), `Title`, `Start`, `End`, `Text` (`runs`), `TextLink`
(`runs.link`), `Name`, `Link`, `Level`, `Qualification`, `Institution`, `Issuer`, `Issued`, `Expires`, `Subtitle`. The
enum is stored nowhere, so renaming is free. `Domain/ItemRuleTests.cs` names the old values in 35 lines and
`BulletService.cs` in one.

### Pattern 3: 36 routes without 36 copies (question 4)

What the published document needs per route cannot be shared: a typed body, typed `Results<…>`, and an id parameter with
the name of its route value (`WrongUserTests` finds ids by name). What can be shared:

| Layer | Today per kind | Shared part to add | Left per kind |
|-------|----------------|--------------------|---------------|
| Service | 117 to 137 lines; the two bodies "check, refuse, compare the library id, seed, change" are written in each | `LibraryChangeRunner.AddAsync` and `EditAsync`, which take a `Checked<TValues>` and do these steps. The class has 8 methods plus helpers, two more fit | Four methods of one call each, `Check`, the mapping to the DTO |
| Endpoint | 163 to 179 lines | `KindRoutes` with three patterns, four names and four handlers, and one `Map(app, routes)` that declares 400, 404 and 409 and maps the four | The four typed handlers |
| Answers | `LibraryAnswers.AnswerWithItemAsync`, `AnswerWithoutItemAsync` | nothing, they are general | |
| Tests of routes | One row per route in `RouteSamples` | A small factory per list that makes its four rows from the two ids, the two bodies and the action | One call per kind |
| Order tests | Four lists named in six theories and five switches | One table of lists | One entry |

The backend has no check for copied code (jscpd reads `src` of the app only). So this is a rule of CONTEXT ("no kind has a
copy of the shared logic") that a reviewer checks.

`LibraryEndpoints.MapChanges` gets one line per kind; the limit, 429, 401, 500, the tag and `no-store` come with the
groups [VERIFIED: API/Library/LibraryEndpoints.cs]. Two classes have to be split because of 20 methods per type:
`LibraryResponses` (12 today) and `LibraryMapping` (9 today, 20 with nine kinds and the level both ways).

**The port classes keep their own four methods.** A general base interface `IItemService<TDto, TValues>` looks shorter,
but `InMemoryLibraryStore.AskAsync` of the tests finds a method by reflection on the interface, and `Type.GetMethod` does
not look into inherited interfaces. Nine interfaces of about 50 lines are the cheaper way.

### Pattern 4: the app, a kind as a small set of files (question 5)

General parts, built on the contacts (wave 2) before a second kind exists:

| Part | Takes over from | Is told |
|------|-----------------|---------|
| `ItemSection` | `contacts-part.tsx` | page, place of the add button, items, calls, texts, `nameOf`, the two parts below; `aside` for the second level |
| `ItemRow` | `contact-item.tsx` (row, actions, question, move problem) | item, moves, text part, form part, question |
| The form of an item | `ContactForm` | the definition of the form: fields, `valuesOf`, `isSame`, `requestOf`, `check`, `errorText` |
| `DateFields` with its box | private in `role-fields.tsx`; its year is always `required` | whether it is required, the label of the box, the group line |
| `TextPart`, `useLinkTyped` of the text field | `bullet-form.tsx` (check against the merged code of 04-19) | label, optional or not |
| `LibraryPart` in a file of its own | private in `library-screen.tsx` | the id of the section |
| Field checks: `checkRequiredLine`, `checkOptionalLine`, `checkDate`, `checkLength`, `errorsOf`, the text check | private in `library-field-checks.ts` | exported from one file, so that each kind has its own check file |
| Error texts | `fieldTexts` in `library-texts.ts`, one table by field | each kind brings its own table; `fieldErrorText(texts, field, error, values)` looks only there |

The calls: today each operation is one hook whose arguments follow the route, such as
`editContact({ contactId, data: { version, … } })`. For a general section each kind gets one hook that gives four uniform
functions:

```ts
/** The four calls of one list, whatever the names of its routes are. */
export interface ItemCalls<Item, Request> {
  readonly add: (request: Request) => Promise<LibraryChange<Item>>;
  readonly edit: (id: string, version: number, request: Request) => Promise<LibraryChange<Item>>;
  readonly remove: (id: string, version: number) => Promise<LibraryChange>;
  readonly order: (ids: readonly string[]) => Promise<unknown>;
}
```

So a flat kind is: `project-values.ts` (fields, values, request, check, error texts), `project-fields.tsx` (the inputs),
`projects-section.tsx` (how an item reads, and one `ItemSection`), and a test for each. A skill and a custom item use the
same list inside a card of their parent.

**What the duplication check says** (jscpd 5.4.2 with the settings of the repository, run on two sample files):
[VERIFIED: run on 2027-01-01]

- `.jscpd.json` [VERIFIED: .jscpd.json]: `"path": ["src"]`, `"minLines": 6`, `"minTokens": 20`, `"threshold": 0`, and only
  `**/src/api/generated/**` is ignored. Tests inside `src` count. CSS, the JSON of the texts and `e2e/` do not.
- **Import lines count.** Two sections whose import blocks had seven lines in common failed: "Clone found (tsx) … 7
  lines, 31 tokens". So a section imports few parts, and the general parts bring the rest.
- **Equal structure with other names passes.** Four lines `const add = useAddProject()` … and an `<ItemSection …>` with
  ten properties were no clone between "project" and "certification", because the names are part of the comparison.
- So tables of names (calls, mocks, texts) may repeat, and sequences of the same words may not. In a section test the
  first lines, the set-up and the steps are the same words: they belong in a shared case file, as `item-form-cases.tsx`.

A new helper that only tests import has to be named in both `tsconfig.app.json` (exclude) and `tsconfig.test.json`
(include), as `item-form-cases.tsx` and `library-test-page.tsx` are [VERIFIED: tsconfig.app.json:32-33,
tsconfig.test.json:11-12, `"src/features/library/item-form-cases.tsx"`, `"src/features/library/library-test-page.tsx"`]. A component has at most three optional props of its own (`local/max-optional-props`)
and a function body at most 60 lines.

### Anti-patterns

- **A switch over the kinds in a general part.** Each kind hands in what differs; the general part never asks which one it
  is. The only lists of kinds left in the app are the type `LibraryItemKind` and `rowsOf` in `library-rows.ts`.
- **One generic service or endpoint for "any item" with a JSON body.** The contract would lose its types.
- **A text key built from the kind**, such as `` t(`${kind}.add`) ``. The keys are typed; give finished texts.

## Don't Hand-Roll

| Problem | Don't build | Use instead | Why |
|---------|-------------|-------------|-----|
| Save, refusal, retry, two tabs | A second form logic | `useItemSave`, `LibraryChangeRunner` | Every ending is proved there |
| Order, delete | A second list logic | `useItemOrder`, `useItemDelete`, `UserLibrary.Order`, `Delete` | The same |
| Text with bold and links | Another editor or another stored form | `FormattedTextField`, `FormattedText`, `FormattedTextConverter` | CONTEXT |
| Partial dates | String comparison | `PartialDate` and `partial-date.ts` | 2021 against 2021-03 |
| Plural counts | "s" at the end | `count.skills_one` / `_other` | Spanish |
| Scroll to a section on Back | A scroll listener | The router, plus `scroll-margin-top` | It does it by the element id |
| The migration | A file written by hand | `dotnet ef migrations add` | Record 0004; no raw SQL |
| A walk over the new routes | A new test class per kind | Rows in `RouteSamples` | CONTEXT |

## The migration and an existing library (question 1)

### What was tried

A throwaway project with EF Core and `dotnet-ef` 10.0.16 had the table of Phase 4: the key (`account_id`, `id`), the key to the
parent on both columns without an action, the key to the account with cascade, the index, the filter `deleted`, the
discriminator. It was migrated, filled with a contact, a job, a role and a bullet of version 3, and then migrated on with
seven new kinds. Each step ran on an empty and on a filled database. [VERIFIED: trial of 2027-01-01; the project was deleted]

### The form of the migration

One migration, scaffolded and not edited (record 0004). `Up` is 28 times this and nothing else:

```csharp
migrationBuilder.AddColumn<string>(
    name: "education_start",
    table: "library_item",
    type: "TEXT",
    maxLength: 7,
    nullable: true);
```

- **Every column is nullable without being asked.** EF Core makes each column of a derived kind nullable, also for a required
  property and for the enum of the level (`spoken_language_level`, INTEGER NULL). That a name is never missing is a rule of
  the domain, as for `company` today.
- **The new discriminator values leave no trace** in the migration. They change the model snapshot only.
- **Nothing else may stand in it.** An `AlterColumn`, a `DropForeignKey`, a `CreateIndex` or a `CreateTable` means that the
  mapping of something old changed: fix the mapping, do not keep the migration. Make this an acceptance check of plan S.
- Command, from the solution folder: `dotnet ef migrations add LibrarySections --project ResumeConstructor.Core.DAL
  --startup-project ResumeConstructor.Core.DAL --configuration Release`. If the model changes while S is built, remove the
  migration and scaffold it again; the phase ends with one.

### What an existing library goes through

| Step | SQL (shortened) | Result in the trial |
|------|-----------------|---------------------|
| Up, empty or filled | `BEGIN; ALTER TABLE "library_item" ADD "skill_name" TEXT NULL; … INSERT INTO "__EFMigrationsHistory" …; COMMIT;` | One transaction. All old rows the same, `foreign_key_check` 0, `integrity_check` ok. Contact, job, role and bullet were read with version 3. A group, a skill under it, a language and a summary were then saved |
| Down, empty or filled | `CREATE TABLE "ef_temp_library_item" …; INSERT … SELECT …;` commit; `PRAGMA foreign_keys = 0;` `DROP TABLE "library_item"; ALTER TABLE … RENAME …;` commit; `PRAGMA foreign_keys = 1;` index | Works: both keys and the index are back, `foreign_key_check` 0. EF Core logs the warning `NonTransactionalMigrationOperationWarning`: a stop in the middle leaves a half-way state |
| Down to nothing and up again | | Works, so `Migrate_DownAndUpAgain_RoundTrips` can pass without a change |
| Down with rows of new kinds | | The rows stay, without their texts. A build of Phase 4 then cannot read that library: "Unable to materialize entity instance … No discriminators matched the discriminator value" (tried with a number no kind has) |

The fault of Phase 4, "foreign key mismatch" in a rebuild, does not come back: it arose because the key that the parent
refers to changed in the same rebuild. Here the key stays. No earlier migration of the chain has a `DropColumn` or an
`AlterColumn` [VERIFIED: search over `DAL/Migrations`], so this is the first `Down` that rebuilds a table and the first run
of the chain test that logs this warning.

**So:** nobody goes back on a database with data. The pull request says that an older build cannot read a database that
holds new kinds, and that a developer then deletes the local file. No code is written for it.

**The test to add in S**, in `MigrationChainTests`: fill a library with the kinds of Phase 4 and its profile through `ILibraryStore`,
read `StoredLibraryRows`, migrate down to `20270101110349_Library` and up again with `IMigrator`, as the chain test does, and
compare: the same ids, versions, texts, positions and records. This runs both directions on rows and needs no raw SQL, which
`build/BannedSymbols.txt` bans in every project, the tests too [VERIFIED: build/README.md:8, "Every project"]. Fill
the old kinds only, not with the grown `LibraryFiller`. The trial ran both directions on a filled database; it compared the rows
after the way up, and after the way down only the kinds, the keys and the index.

### Runtime state

| Category | Items found | Action |
|----------|-------------|--------|
| Stored data | Rows of `library_item` and `change_entry` of Phase 4. No value of them changes its meaning: kinds 1 to 4, actions 1 to 43 and the state format 1 stay | None. New rows get new numbers |
| Live service config | None: no hosted run before Phase 34 | None |
| OS-registered state | None | None |
| Secrets and environment variables | None. `Documents:PrivacyVersion` is a setting in `appsettings.json` and no secret | The value changes; accounts keep the version they accepted |
| Build artifacts | The database file of a local run is migrated when the host starts (`DAL/Persistence/DatabaseMigrator.cs`). An older build started on it afterwards meets kinds it does not know | Say so in the pull request |

An account that signed up with the earlier privacy version is not asked again (CONTEXT), and a sign-up form opened before
the update gets `DocumentsChanged`, as in Phase 4.

## Tests, lists and switches that know the kinds (question 2)

"Plan" names the owner in the wave proposal below: **D** domain, **T** texts and privacy, **S** data access, **F** page
foundation, **R1** flat routes, **V** fields and checks, **R2** grouped routes, **C** calls and mocks, **K1** to **K4** the
sections, **E** browser proofs, **W** docs.

### Backend, product code

| File | What it holds | Plan |
|------|---------------|------|
| `Domain/Library/LibraryItemKind.cs` | `Contact = 1, Job = 2, Role = 3, Bullet = 4` [VERIFIED: the file] plus 5 to 13 | D |
| `Domain/Library/ChangeAction.cs` | `ProfileSaved = 1`, `ContactAdded = 10` … `BulletsReordered = 43` [VERIFIED: the file] plus 50 to 133 | D |
| `Domain/Library/LibraryField.cs`, `LibraryLimits.cs`, `UserLibrary.cs`, `RoleValues.cs`, `BulletRules.cs`, `ContactValues.cs`, `JobValues.cs`, `ValueReader.cs` | See the patterns. Comments of `UserLibrary.ListOf` and `Order` name the parents | D |
| `Application/Library/LibraryFieldPaths.cs`, `ContactService.cs`, `JobService.cs`, `RoleService.cs`, `BulletService.cs` | Callers of what D changes | D |
| `DAL/ChangeLog/ChangedItemKind.cs` | `Contact = 1, Job = 2, Role = 3, Bullet = 4, Profile = 100` [VERIFIED: the file] plus 5 to 13 | S |
| `DAL/ChangeLog/StateWriters.cs` and one writer per kind | The list `_writers` | S |
| `DAL/Library/LibraryItemMapping.cs` | `HasDiscriminator(…).HasValue<…>` | S |
| `DAL/Library/LibraryKindMapping.cs` | One `Configure` per kind; 13 fit in 20 methods, two files read better | S |
| `DAL/Migrations/` | The migration and `ResumeDbContextModelSnapshot.cs` | S |
| `Application.Abstractions/Library/LibraryDto.cs`, `Application/Library/LibraryMapping.cs`, `LibraryChangeRunner.cs`, `LibraryRegistration.cs` | The whole library, the mapping, one line per port | R1, then R2 |
| `API.Abstractions/ApiRoutes.cs`, `API.Abstractions/Library/LibraryResponseDto.cs`, `API/Library/LibraryResponses.cs`, `LibraryEndpoints.cs` | Addresses, lists, mapping, one line per kind | R1, then R2 |
| `API/Protection/RequestBodyLimitMiddleware.cs:41` | `internal const int MaxBodyBytes = 16 * 1024;` [VERIFIED: the line] becomes `24 * 1024` | R1 |
| `CompositionRoot/appsettings.json:33` | `"PrivacyVersion": "2027-01-draft"` | T |

R1 puts **all seven lists** into `LibraryDto` and `LibraryResponseDto`, also the two with children (CONTEXT: "with the whole
read answer"). R2 then changes neither type, and the mocks of the app change once.

### Backend, tests

| File (`IntegrationTests/`) | What it names | Plan |
|----------------------------|---------------|------|
| `Domain/UserLibraryTests.cs`, `Domain/ItemRuleTests.cs` | Old add and edit methods, old field names; new: the rules of nine kinds, in files of their own | D |
| The nine other files of "What moves with it" in Pattern 1 | Old add and edit methods | D |
| `Infrastructure/LibraryFiller.cs` | `ItemsOfAFullLibrary = 9`, `Fill`, `Filled` with `BulletIds = ids[7..]`, which has to get an end. Two items per list and a value in every optional field. `Fill` needs a split: a member body of a test has 60 lines at most too | S |
| `Library/ChangeLogTests.cs` | Two tests compare with `Enum.GetValues<ChangedItemKind>()` (lines 251 and 285); `EditOneOfEveryKind` (422-453) has to change every column; the deletion test lists kinds by hand. They fail as soon as a kind is mapped and not filled | S |
| `Account/AccountStoreTests.cs` | `CountedEntities = 15` (line 669) becomes 24, plus a count per kind (833-855) | S |
| `Persistence/OwnedContextTests.cs`, `OwnedSaveTests.cs` | Their own rows. Not forced; add one child of a new parent of another account to `OwnedSaveTests` | S |
| `Persistence/MigrationChainTests.cs` | Runs every `Down` on an empty database, and compares model and migration. No change; add one test that migrates a **filled** library (next section) | S |
| `Infrastructure/LibraryCalls.cs` | Constants `Roles`, `Bullets`, one body builder per kind, `RolesOf`, `BulletsOf` | R1, R2 |
| `Protection/RouteSamples.cs` | Id names, `IdsOf`, one row per route: 20 and 16 | R1, R2 |
| `Protection/WrongUserTests.cs` | `_deletions` (428-438), and the exact JSON of an empty library (line 364) | R1, R2 |
| `Library/LibraryOrderTests.cs` | Six theories with four `InlineData` each and five helpers that switch over the list. The name of a list is used as address and as JSON name, which fails for `skill-groups` and `skillGroups`, `spoken-languages`, `custom-sections`, and for `items` whose delete address is `/custom-items`. Replace the strings by one table: address of the order, JSON path, address of an item | R1, R2 |
| `Library/LibraryReadTests.cs` | The exact JSON of an empty library (line 33), `TurnEveryList`, `TurnedLibrary` | R1 |
| `Library/LibraryUseCaseTests.cs`, `LibraryUseCaseStoreTests.cs` (`ChangesOfTheRun = 22`) | "Lists every kind in its order"; the run over every port | R1, R2 |
| `Library/LibrarySecretLogTests.cs` | Line 222 compares with every changing route of the library; orders (339-346), bodies (368-557), deletions (579-582) | R1, R2 |
| `Library/BulletTests.cs:408` | `ShouldBeInRange(from: 13_500, to: 16_384)` still holds for a bullet. New: the greatest item of each kind with a text, next to `RequestBodyLimitTests` | R1 |
| `Protection/RequestBodyLimitTests.cs:18,80` | A comment with 16384 and `MaxBodyBytes = 16384` | R1 |
| `OpenApi/` | `OpenApiDocument_CommittedCopy_EqualsTheServedDocument` needs the written copy | R1, R2 |
| `Infrastructure/TestAccounts.cs:40`, `Hosting/HostSettingsTests.cs:338` | `"2027-01-draft"` | T |
| New: one test class per kind | What the walks do not prove: the fields, the codes at their paths, null for an empty text, the order of the answer | R1, R2 |
| No change: `Library/ChangeLogRouteTests.cs`, `LibraryChangeLimitTests`, `RequestHeaderTests`, `StoredLibraryRows`, `OwnedModelCheck`, `TimeConventionTests` | They walk the routes or the model | none |

The change log test needs every stored column in the state. An optional text has to be written as JSON null:
`BulletStateWriter` uses `WriteRawValue`, which takes no null.

### App

| File | What it names | Plan |
|------|---------------|------|
| `src/shared/i18n/locales/{en,es}/library.json`, `legal.json` | 118 new keys, 4 changed texts | T |
| `src/shared/i18n/locales.test.ts` | **Lists every key by hand and counts them:** `expect(libraryKeys).toHaveLength(130)` [VERIFIED: the file, last tests] becomes 248. Neither CONTEXT nor the design contract names it | T |
| `src/shared/formatted-text/formatted-text-field.test.tsx:18,137`, `link-part.test.tsx:12` | The words of `format.hint` | T |
| `src/features/library/item-form-cases.tsx:84`, `use-item-save.test.tsx:35`, `library-texts.test.ts:26` | The words of `gone.parent` and `fieldError.bulletTooMixed`. Search the files of plans 19 and 20 for the same words (check against the merged code of 04-19) | T |
| `src/features/legal/legal-screens.test.tsx` (`libraryFacts`, `privacyVersion` line 75), `src/shared/legal/document-versions.ts:9`, `src/api/account-calls.test.ts:117,169`, `src/api/http-client.test.ts:21`, `e2e/sign-up.spec.ts:57` | The policy and its version. `tooling/document-versions.test.ts` compares app and backend and needs no change | T |
| `src/features/library/use-library-focus.ts:7` | `"profile" \| "contact" \| "job" \| "role" \| "bullet"` [VERIFIED: the line] plus nine | F |
| `src/features/library/library-rows.ts` and its test | `rowsOf`, `parentKinds = { role: "job", bullet: "role" }`. The type of the kinds grows in F, the new lists in C, because they exist in the response only after R1 | F, C |
| `src/features/library/library-texts.ts`, `library-field-checks.ts`, `item-values.ts`, `role-fields.tsx`, `date-texts.ts`, `contact-item.tsx`, `contacts-part.tsx`, `move-problem.tsx`, `use-item-order.ts`, `library-screen.tsx`, `use-leaving-guard.ts`, their tests, `work-part.tsx`, `role-form.tsx`, `bullet-form.tsx` (check against the merged code of 04-19) | See Pattern 4 | F |
| `src/app/account-nav.tsx:112`, `src/app/focus-after-move.ts` | "Library" in the header on its own page | F |
| `contract/api.json`, `src/api/generated/**` | | R1, R2 |
| `src/api/generated-mocks.test.ts:21-37` | `schemaOfMock`, one line per operation that answers a body: 10 and 8 | R1, R2 |
| `src/api/library-mock-scenarios.ts` | `mockEmptyLibrary`, `mockFilledLibrary`: typed as `LibraryResponseDto`, so they **stop compiling when the seven lists are added**. R1 adds empty lists. C fills them and adds 36 operations to `LibraryOperationName`, `defaultCallAnswers`, `acceptedCalls` and the handlers, by a general table | R1, C |
| `src/api/library-calls.ts`, `index.ts`, `library-calls.test.tsx`, `library-mock-scenarios.test.ts` | | C |
| `src/features/library/library-screen.test.tsx:32-36` | The headings of the page in order, the texts of an empty library | F (links), C (sections) |
| `src/app/user-data-rule.test.tsx` | One empty text; no change expected | none |
| `e2e/library.ts` and the specs of Phase 4 | Parts by heading. A page now has two navigation landmarks; `language.spec.ts:72` looks inside the header and is safe | E |

### Docs and records

Domain README lines 14, 67, 93, 95; DAL README 46; Application README 14; Application.Abstractions README 47-49; API README
557-574, 585-593, 642, 697; API.Abstractions README 53-73; IntegrationTests README 26; `src/backend/docs/user-data.md` line 3;
`src/backend/docs/code-architecture.md:332`; `src/backend/AGENTS.md:72` (a link to the new record 0010);
`CompositionRoot/docs/README.md:107`; `src/frontend/user-app/docs/README.md` (62-137 the library, 281-282 the texts, 301-309 the
calls, 343-348 the mock, 395-430 the browser tests). Plan 21 of Phase 4 reads the same documents again, so the line numbers
will move. **The body bound stands in a third document:** `docs/architecture/decisions/0004-error-codes-and-request-protection.md:144`
("A request body over 16384 bytes answers `413`"). It is a statement of an accepted record: change the number there and name
record 0010 as the reason.

No rule of `docs/rules.md`, no row of `docs/rule-matrix.md` and no proof in `tooling/proofs/` names a kind or a file of the
library. None has to change, and no check is weakened.

## Plans that can run side by side (question 6)

Each plan works in a worktree of its own. The table names every file that two plans could want.

| Wave | Plans | Owner of the shared files | Why they do not meet |
|------|-------|---------------------------|----------------------|
| 1 | **D** domain; **T** texts and privacy | D: `Domain`, the five files of `Application`, ten test files. T: locales, the test files with changed words, the privacy version on both sides | Both touch `IntegrationTests`: T only `TestAccounts.cs` and `HostSettingsTests.cs` |
| 2 | **S** data access; **F** page foundation | S: `DAL`, the migration, `LibraryFiller`, `ChangeLogTests`, `AccountStoreTests`. F: `src/features/library/**`, `src/app/**` | Backend and app |
| 3 | **R1** five flat kinds; **V** fields and checks | R1: backend, `contract/api.json`, `src/api/generated/**`, `generated-mocks.test.ts`, the two fixtures of `library-mock-scenarios.ts`. V: **new files only**, in `src/features/library/` | V must not import a type of a new kind from `@/api`: it is not there yet. Its request types are plain interfaces, as `RoleRequest` is today, and the seven levels are a list of its own. The section plans assign them to the generated types, so a difference fails the type check |
| 4 | **R2** groups and own sections | as R1 | alone; the contract has one owner |
| 5 | **C** calls, mocks, empty sections | `src/api/*.ts`, `library-screen.tsx`, `library-rows.ts`, nine stub files | alone |
| 6 | **K1** summaries and projects; **K2** education and certifications; **K3** languages and skills; **K4** own sections | Each only the files of its kinds | No plan touches `src/api`, the locales, `library-screen.tsx` or `item-card.module.css`. A missing text or a fault in a shared part is reported, not fixed on the side |
| 7 | **E** browser proofs | `e2e/**`, ports 5081 and 5174 | alone |
| 8 | **W** docs, record 0010 | every document | alone |

Notes for the planner:

- **Ports.** The component tests use one fixed port (63315): two plans of wave 6 that run them at the same moment get "no
  tests" and have to run again. Playwright has 5081 and 5174: only T (wave 1, the sign-up spec) and E use them. R1 and R2
  start the backend on a free port and run `pnpm run contract:write` against it; the default address is
  `http://localhost:5080` [VERIFIED: tooling/write-contract.ts].
- **R1 is the largest plan:** five services, five endpoint classes, 15 contract types, 20 rows, the order table. If it has
  to be cut, cut it by layer: first all nine use cases with the ports and `LibraryDto` (backend only, can run beside V),
  then the routes. That adds one wave and takes work out of R2.
- **K3 needs the group card, K4 too.** The card with a list inside belongs to C or F, not to both of them: put it into F,
  proved with the test page `LibraryTestPage`, or the two plans write it twice.
- **F is the second largest** and changes files that plan 19 just wrote. Its tests are the existing ones: the contacts, the
  jobs, the roles and the bullets behave as before.
- **After each merge** run the type check and the duplication check once on the merged tree: two plans of wave 6 can each
  be clean and hold the same seven lines together.

## A page with up to 2,000 items (question 7)

By reading, not measured on a page:

| Cost | Where | What to do |
|------|-------|------------|
| Every press that opens, closes or moves something draws every item again | State of the page lives in `LibraryParts`; no memo, and no React Compiler in `vite.config.ts` | Accept first, measure once (below). `memo` alone does nothing, because the object `page` is new at each drawing |
| `useItemOrder.movesOf` builds the new order of the whole list for both buttons of every item **while drawing** | `use-item-order.ts`, `moveTo`: `const ids = items.map(…)` before the returned function | Move the three lines into the function that runs on the press. 200 items cost about 400 list copies per drawing today |
| `MoveProblem` makes the texts before it knows that there is nothing to show; `useLibraryTexts` makes an `Intl.NumberFormat` | `move-problem.tsx`, `library-texts.ts` | Decide first, draw an inner part only when there is a problem. Smallest and surest gain: one per item and drawing |
| `isIn` builds all rows each time | `library-rows.ts` | Fine at 2,000; do not call it per item |
| About 8,000 buttons and as many Tab stops | Four per item | The section links and the headings are the way past them; the design contract accepts it |
| Typing | Stays in the form | No cost |
| Each change reads the whole library twice: in the store and by the page | Record 0009 accepts it | No change. A library of 2,000 items with 300 characters each is about 1 MB of JSON [ASSUMED: estimate] |

**One measurement in the phase:** a component test in F or E with a mock library of 2,000 items that opens a form and types a
word, with a generous bound (default taken here: the form is there within 2 seconds on this machine and in CI). It is a guard
against a fault of a higher order, not a promise. Do not add paging, folding or a virtual list: CONTEXT keeps every section
open, and the browser's search must find each item.

The bounds themselves are safe: `MaxItemsInList = 200` and `MaxItemsInLibrary = 2000` [VERIFIED:
Domain/Library/LibraryLimits.cs] are checked per list and for all kinds together by `LibraryList.CheckRoom`, with no change.

## Common Pitfalls

### Pitfall 1: a kind that is mapped but not filled
**What goes wrong:** `ChangeLogTests` (two tests over all values of `ChangedItemKind`) and `AccountStoreTests` fail in a plan
that only wanted to add a mapping. **How to avoid:** S does all nine kinds: mapping, writer, filler, tests, migration.

### Pitfall 2: the contract changes and the app no longer compiles
**What goes wrong:** R1 regenerates the client, and `library-mock-scenarios.ts` has a type error; the library page shows its
error in every test, because the answer no longer passes the schema. **How to avoid:** the two fixtures are in R1's files.

### Pitfall 3: seven equal import lines
See Pattern 4. **Warning sign:** the report names line 1 of two new files.

### Pitfall 4: the address and the JSON name of a list are not the same word
`skill-groups` and `skillGroups`; the items of an own section are `items` in the answer, `/custom-sections/{id}/items` to add
and `/custom-items/{id}` to edit. Every helper that joins one string for both breaks: `LibraryOrderTests`, `_deletions`.

### Pitfall 5: an empty text stored as a list
An optional text that was cleared arrives as `[]`, as null, as no member, or as runs of blanks. All four have to end as null in
the item, in the column and in the record, or "the same save changes nothing" breaks. One test for each of the four, and one that
saves the same values twice and counts the change sets.

### Pitfall 6: the null of an optional text in `Edit`
`Bullet.Edit` compares with `Text.Equals(other: text)`. With an optional text both sides can be null. Compare with
`Equals(objA, objB)`.

### Pitfall 7: the guard is asked for a move inside the page
`useBlocker` calls `shouldBlockFn` for every push, also when only the part after `#` differs. It gets `{ current, next }` with
`pathname` in both [VERIFIED: node_modules/@tanstack/react-router, `useBlocker.d.ts`]. `use-leaving-guard.ts` takes no argument
today. Use `({ current, next }) => current.pathname !== next.pathname && isSignedIn() && openPart.hold()`.

### Pitfall 8: the first load of `/library#skills`
The router scrolls to `document.getElementById(hash)` when the page is drawn [VERIFIED: router-core,
`src/scroll-restoration.ts`, `onRendered`]. At that moment the library is still loading and no section exists, so nothing
happens. The page does it itself, once, when the library is first shown. A second press on the same link makes no new entry
in the history, so the handler of the link moves view and focus too. An `id` on the `section` and another one on the heading
(for focus) are both needed.

### Pitfall 9: the level in the contract
A contract enum starts with `Unknown = 0` and names its values (`ContractTypeTests`). The generated schema then accepts
`"Unknown"`; the select must not offer it, and an item with a level the app does not know shows no level. A level that is
missing binds to `Unknown` and has to answer `Invalid` at `level`, as the type of a contact does.

### Pitfall 10: the order route before the item route in the mock
`/projects/order` also matches `/projects/:projectId`. The list of handlers keeps the order route first, as for the contacts.
On the server `{projectId:guid}` prevents it.

### Pitfall 11: a test that finds "Skills" or "Languages" twice
Each section name is now a link and a heading. Steps in the browser tests ask for the role. The names of the buttons join
the item: two items with the same name have the same button name, which is accepted (nothing has to be unique), so tests use
different names.

### Pitfall 12: the words "projects" and "language"
`language` is a column of every item (the language of its text, null in v1). The column of the spoken language needs another
name, such as `spoken_language_name`. The state in the change log is written under the column names, so a collision would
write one member twice.

## Code Examples

### The level, three times

```csharp
// Domain/Library/LanguageLevel.cs: stored, pinned (CONTEXT)
public enum LanguageLevel { A1 = 1, A2 = 2, B1 = 3, B2 = 4, C1 = 5, C2 = 6, Native = 7 }

// API.Abstractions/Library/LanguageLevel.cs: contract, as ContactType does it
public enum LanguageLevel
{
    [JsonStringEnumMemberName("Unknown")] Unknown = 0,
    [JsonStringEnumMemberName("A1")] A1 = 1,
    // ... the same numbers
}
```

The application layer has an enum of its own, as it has for `ContactType`. Map by name, never by a cast, and split the two
directions from `LibraryMapping`.

### Columns of a kind

```csharp
public void Configure(EntityTypeBuilder<Education> builder)
{
    builder.Property(propertyExpression: education => education.Qualification)
            .HasColumnName(name: "education_qualification")
            .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
    builder.Property(propertyExpression: education => education.Start)
            .HasColumnName(name: "education_start")
            .HasConversion<PartialDateConverter>()
            .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
    builder.Property(propertyExpression: education => education.Text)
            .HasColumnName(name: "education_text")
            .HasConversion<FormattedTextConverter>();
}
```

Column names by kind and field (28): `summary_text`, `summary_label`; `skill_group_name`; `skill_name`;
`education_qualification`, `_institution`, `_location`, `_start`, `_end`, `_text`; `spoken_language_name`, `_level`;
`project_name`, `_link`, `_start`, `_end`, `_text`; `certification_name`, `_issuer`, `_issued`, `_expires`, `_link`;
`custom_section_title`; `custom_item_title`, `_subtitle`, `_start`, `_end`, `_text`.

### The state of an optional text

```csharp
json.WritePropertyName(propertyName: "education_text");
if (education.Text is FormattedText text)
{
    json.WriteRawValue(json: _converter.ConvertToProviderTyped(text));
}
else
{
    json.WriteNullValue();
}
```

Four kinds need it, so it is one helper beside the writers.

### The greatest body

2,000 characters of text and 2,000 of link addresses in signs of three bytes are 12,000 bytes; 80 runs add about 36 each
(2,880); a name of 200 and a link of 1,000 add 3,600. Together about 18,500 bytes: over 16,384, under 24,576. The new test
sends this project, and a custom item and an education entry of the greatest size.

## State of the Art

| Old approach | Current approach | Impact |
|--------------|------------------|--------|
| One filter per entity in EF Core | Named filters (EF Core 10), already in use as `owner` and `deleted` | A new kind inherits both from the root type |
| `useBlocker(fn, condition)` | `useBlocker({ shouldBlockFn })` | Already used; only the two paths are new |
| A fixed header with anchors | `scroll-margin-top` on the target | The 16 px of the design contract |

## Assumptions Log

| # | Claim | Section | Risk if wrong |
|---|-------|---------|---------------|
| A1 | A library of 2,000 items is about 1 MB of JSON, and the page draws it in well under a second on a present machine | A page with up to 2,000 items | The measurement shows it; then only the items whose state changed are drawn again, which is a change inside `ItemRow` |
| A2 | The router scrolls to the section on Back and Forward without code of the app | Pitfall 8 | Read in its source, not run. The browser proof of E shows it; else the page does it in the same function as the first load |
| A3 | Mapping handlers through a variable of type `Delegate` keeps the published document word for word | Pattern 3 | The comparison of the committed copy shows it at once. Then keep the four `Map…` calls in each endpoint class, as today |
| A4 | The names of parts and files of plan 19 are as its plan says | App table, Pattern 4 | F reads the merged code first; only names move |
| A5 | 24 entities in the model: 15 today and nine kinds | Tests | The test names the right number |

## Open Questions (RESOLVED)

1. **Where the group card is built.** **RESOLVED:** in the foundation of the page, before the kinds that need it (`05-CONTEXT.md`, "Corrected after the research", "The card with a list inside … belongs to the foundation of the page").
2. **The name of the new privacy version.** **RESOLVED:** `2027-01-draft-2` (`05-CONTEXT.md`, "Corrected after the
   research", "The privacy version stands in more places than named below").
3. **Whether a role moves to the shared date fields.** **RESOLVED:** yes, and the texts of a role stay its own (`05-CONTEXT.md`,
   "Corrected after the research", "Dates of a role move to the shared date fields and keep their own texts").

## Environment Availability

| Dependency | Required by | Available | Version | Fallback |
|------------|-------------|-----------|---------|----------|
| .NET SDK | Backend | yes | 10.0.404 | none needed |
| `dotnet-ef`, local tool | The migration | yes, restored in the trial | 10.0.16 | none needed |
| Node, pnpm | App | yes | 24.22.1, 12.15.0 | none needed |
| Chromium and WebKit, headless | Component and browser tests | yes | with Playwright 1.64.1 | none needed |
| Firefox | Browser tests | does not start on this machine | | CI runs it |
| Docker, a database server | nothing | no | | not needed |

Seven tooling proofs fail on this machine for reasons of the machine (symbolic links, `pnpm` as a child process), so `pnpm check`
stops at `test:tooling`: run the steps one by one. A new worktree needs `pnpm install --frozen-lockfile`.

Missing with no fallback: nothing.

## What CONTEXT and the design contract leave out or get wrong

| Point | Smallest correction |
|-------|---------------------|
| CONTEXT: the body bound stands "in both docs that name it" | There is a third, `docs/architecture/decisions/0004-error-codes-and-request-protection.md:144` |
| CONTEXT: the privacy version stands in the setting, in the app and in the test accounts | It also stands in the eight places of the tables above, among them `CompositionRoot/docs/README.md:107` and `e2e/sign-up.spec.ts:57` |
| CONTEXT: the mocks belong to wave 5 | The two fixtures have to get seven empty lists in wave 3, or the app does not compile |
| CONTEXT: wave 3 "field groups … which need no client" | True only when their request types are written as plain interfaces and the levels as an own list |
| CONTEXT: "a plan adds rows" to the walks | True for `RouteSamples`. `LibraryOrderTests` has to be rebuilt around a table first, because one string is address and JSON name |
| CONTEXT: a field error "by kind and field" | Right for the app. On the server the enum `LibraryField` gets general names, because a value per kind passes the limit of complexity |
| Design contract: 118 new texts | `locales.test.ts` lists and counts all keys: 130 becomes 248 |
| Design contract: the links to the sections | As it says, but the first load needs code of the page: the router looks for the section before the library is there |

## Validation Architecture

### Test framework

| Property | Value |
|----------|-------|
| Backend | xUnit v3 on Microsoft.Testing.Platform, Shouldly; the real host in process, one SQLite file per host |
| App, components | Vitest 5 in the browser (Chromium; WebKit with `COMPONENT_BROWSER=webkit`), fixed port 63315 |
| App, tooling | Vitest project `tooling` |
| Browser | Playwright 1.64.1, ports 5081 and 5174, real backend |
| Quick run, backend | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*Name"` from `src/backend/resume-constructor-core` |
| Quick run, app | `pnpm exec vitest run --project component <path>` from `src/frontend/user-app` |
| Full, backend | The three commands of `docs/workflow/verification.md` (restore locked, build, test) |
| Full, app | `pnpm check:full`; on this machine the steps one by one, because `test:tooling` stops on proofs that need Linux |

While the phase is built only the narrow command of the area runs. The full suites run once at the end, by the caller. After a
fix only the tests that failed run again.

### Narrowest command per area

| Plan | Command (backend from the solution folder, app from `src/frontend/user-app`) |
|------|------------------------------------------------------------------------------|
| D | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*ItemRuleTests" "*UserLibraryTests"` and, for the moved callers, `--filter-namespace ResumeConstructor.Core.IntegrationTests.Library` once |
| T | `pnpm run check:translations && pnpm exec vitest run --project component src/shared/i18n src/shared/formatted-text src/features/legal src/features/library src/api/account-calls.test.ts src/api/http-client.test.ts && pnpm exec vitest run --project tooling tooling/document-versions.test.ts`; backend `--filter-class "*HostSettingsTests" "*SignUpTests" "*SignUpRulesTests" "*GoogleSignUpTests"`; `pnpm exec playwright test --project=chromium --project=webkit e2e/sign-up.spec.ts` |
| S | `--filter-class "*MigrationChainTests" "*ChangeLogTests" "*OwnedModelTests" "*OwnedContextTests" "*OwnedSaveTests" "*AccountStoreTests"`, then once the namespaces `Library` and `Protection`, which use the filler |
| F | `pnpm run typecheck && pnpm exec eslint --max-warnings 0 src/features/library src/app && pnpm exec vitest run --project component src/features/library src/app && pnpm run duplication` |
| R1, R2 | `--filter-class "*<Kind>Tests" "*LibraryOrderTests" "*LibraryReadTests" "*WrongUserTests" "*ChangeLogRouteTests" "*LibraryChangeLimitTests" "*LibrarySecretLogTests" "*RequestHeaderTests" "*RequestBodyLimitTests" "*ApiContractTests" "*LibraryUseCase*"`; architecture tests; `pnpm run typecheck && pnpm exec vitest run --project component src/api` |
| V | `pnpm run typecheck && pnpm exec vitest run --project component src/features/library/<kind>` |
| C | `pnpm run typecheck && pnpm exec vitest run --project component src/api src/features/library/library-screen.test.tsx src/features/library/library-rows.test.ts && pnpm run duplication` |
| K1 to K4 | `pnpm run typecheck && pnpm exec eslint --max-warnings 0 src/features/library && pnpm exec vitest run --project component src/features/library/<kind> && pnpm run duplication` |
| E | `pnpm exec playwright test --project=chromium --project=webkit e2e/library-sections.spec.ts` (and the other new specs by name) |
| W | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release`; `pnpm run format:check && pnpm run check:matrix` |

### Phase requirements and their proof

| Req | Behavior | Type | Automated command | File exists? |
|-----|----------|------|-------------------|--------------|
| LIB-05 | Several summaries: add, edit, delete, move, read after a reload | browser | `playwright test e2e/library-sections.spec.ts -g summar` | no, E |
| LIB-06 | Groups with skills; a group deletes its skills; the last skill can go | browser, integration | the same with `-g skill`; `*SkillTests` | no, E, R2 |
| LIB-07 | Education with no date, an end alone, a start alone | browser, integration, component | `-g education`; `*EducationTests` | no, E, R1, K2 |
| LIB-08 | A level is required and read back | browser, integration | `-g language`; `*SpokenLanguageTests` | no, E, R1 |
| LIB-09 | A project with link, dates, text; the greatest body | browser, integration | `-g project`; `*ProjectTests`, `*RequestBodyLimitTests` | no, E, R1 |
| LIB-10 | A certification; an expiry before the issue date refused | browser, integration | `-g certification`; `*CertificationTests` | no, E, R1 |
| LIB-11 | An own section with items | browser, integration | `-g "own section"`; `*CustomSectionTests`, `*CustomItemTests` | no, E, R2 |
| criterion 5 | Order, private, recorded, for every route | integration | `*LibraryOrderTests`, `*WrongUserTests`, `*ChangeLogRouteTests`, `*ChangeLogTests` | yes, grow |
| criterion 5 | An existing library keeps its rows through the migration | integration | `*MigrationChainTests` | grows, S |
| page | Section links: view, 16 px, focus, Back, an open form stays; 320 px in both languages; keyboard only with every kind filled | browser | `playwright test e2e/library-section-links.spec.ts e2e/library-narrow.spec.ts` | partly (plan 20 of Phase 4), E |

### Sampling rate

- **Per task:** the narrow command of the plan.
- **Per plan, app:** once before the summary the whole component suite, the type check and the duplication check.
- **Per merged wave:** build with no warning, architecture tests, type check, duplication check.
- **End of the phase:** both full suites, once, by the caller.

### Wave 0 gaps

- [ ] A table of lists for `LibraryOrderTests` and `WrongUserTests` (address, JSON path, delete address): R1, before the first kind
- [ ] `section-cases.tsx`: the shared cases of a section (empty text, one item, move, delete, names of the buttons): F
- [ ] A migration test with a filled library: S
- [ ] Framework install: none

## Security Domain

### Applicable ASVS categories (level 1)

| ASVS category | Applies | Standard control |
|---------------|---------|------------------|
| V2 Authentication | no change | Sessions of Phases 2 and 3 |
| V3 Session management | no change | 401, `Cache-Control: no-store` come with the group |
| V4 Access control | yes | The filter `owner`, keys with the owner, the check on save, one 404, `libraryId` in the seven root adds, one row per route |
| V5 Input validation | yes | `XValues.Check` in the domain, bounds per field, `PartialDate`, `LinkAddress.IsWebAddress`, strict JSON contract, body bound 24,576 |
| V6 Cryptography | no | Nothing new |
| V7 Errors and logging | yes | `LibrarySecretLogTests` gets a body for each new route |
| V13 API | yes | Request header on every change, the limit per account, the published contract |

### Known threat patterns

| Pattern | STRIDE | Mitigation and proof |
|---------|--------|----------------------|
| A skill added to the group of another user, or under an item of another kind | Tampering, disclosure | `Add<TItem, TParent>` finds only a parent of the right kind in the own library: 404. Key (`account_id`, `parent_id`). `WrongUserTests`, plus one test with an own contact as the parent |
| A form of account A saved into account B | Tampering | `libraryId` of the add of a root kind; ids of the others |
| A link with another scheme in a project or a certification | Elevation | The rule of a contact link on the server, `isSafeWebLink` before it is shown, `noopener` in a new tab. One test with a stored wrong scheme per kind that shows a link |
| Script in a text | Elevation | Runs as React text, no raw HTML (lint) |
| A larger body, 1.5 times as much per request | Denial of service | Bound in one constant, checked while reading; limit per account |
| A kind that leaves no record | Repudiation | A kind without a state writer fails `OwnedModelTests`; a route without an action fails `ChangeLogRouteTests` |
| Personal data in a log | Disclosure | New texts are never logged; the secret log test sends them |
| The policy does not name what is stored | Compliance | The changed sentence and version are in wave 1, before any route stores the data. Whether users must accept it again is for the owner (CONTEXT: no) |

## Project Constraints (from the repository guide `AGENTS.md` and the docs it indexes)

- Rules are enforced by tools; a check is never weakened. An exemption stands with its reason at the place the rule names.
- Every change goes through a feature branch and a pull request; the owner merges.
- "Versions" (v1, v2), never the other word. Docs are tool-neutral.
- Every relative link points at something that exists, in the same casing. Each doc is reached from `AGENTS.md`.
- A decision record is `NNNN-short-name.md` with `Status:`, Context, Decision, Consequences: the next one of the backend is
  0010.
- Backend: named arguments in the style of the code, XML comments on public members, one type per file, no raw SQL in a
  migration, migration files stay as scaffolded, no bulk write and no lifted filter in product code.
- App: no `any`, typed text keys, a module is imported through its `index`, every exported part has a comment, at most three
  optional props, 60 lines per function, no copied block of 6 lines.
- The app's texts exist in English and Spanish at the same time.

## Sources

### Primary (HIGH confidence)
- The repository at `965ae3c`: the files named above, opened and read
- Installed sources: `@tanstack/react-router` (`useBlocker.d.ts`, `useBlocker.tsx`), router-core (`scroll-restoration.ts`,
  `router.ts`), jscpd 5.4.2 (run on two sample files with the settings of the repository)
- A throwaway project with EF Core 10.0.16 on SQLite and `dotnet-ef` 10.0.16: SQL of both directions, runs on an empty and a
  filled database; the same project held the shape of Pattern 1. Deleted after the run
- `05-CONTEXT.md`, `05-UI-SPEC.md`, the summaries and plans of Phase 4, `ROADMAP.md`

### Secondary (MEDIUM confidence)
- None used. No question needed a web search

### Tertiary (LOW confidence)
- The estimates A1 and A2

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH, nothing is installed
- Architecture: HIGH for the backend, whose general parts exist; MEDIUM for the app, until plan 19 is merged
- Pitfalls: HIGH for those with a path; MEDIUM for the speed of a very large page

**Research date:** 2027-01-01
**Valid until:** 2027-01-31, or until the merge of plans 19 to 21 of Phase 4, whichever comes first for names and line numbers
