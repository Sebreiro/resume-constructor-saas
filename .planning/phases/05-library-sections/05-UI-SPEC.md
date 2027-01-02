---
phase: "5"
slug: "library-sections"
status: approved
reviewed_at: "2027-01-01"
shadcn_initialized: false
preset: none
created: "2027-01-01"
---

# Phase 5 — UI Design Contract

> Visual and interaction contract for the frontend work of Phase 5: seven new sections on the page `/library`
> (summaries, education, skills, languages, projects, certifications, the user's own sections), a list of links to all
> sections, and the privacy policy that names the new data. The look is a placeholder until the owner gives a product
> design.
>
> **This contract is an addition to `04-UI-SPEC.md` (approved).** Everything that contract fixes for a form, a refusal,
> two tabs, a move, a deletion, focus, an announcement or a live region holds for each new kind without a change and
> is not written again. Written out here is only what is new or different. Where the two differ, this one holds, and
> the difference is listed in "Changes to the earlier contracts".

Source keys: **CONTEXT** = a locked decision of `05-CONTEXT.md`; **P1** to **P4** = fixed by the approved contract of
that phase; **code** = a value that exists in `src/frontend/user-app/src` today; **default** = chosen by this contract
with the safest value, inside the plan's discretion. The owner answered no question in this run.

Words: an **item**, a **list** and a **change** mean what they mean in Phase 4, now for 14 kinds. A **section** is a
part of the page with a heading of level 2. A **parent** is a job, a role, a skill group or an own section.

---

## New at a Glance

| New | Where it is fixed |
|-----|-------------------|
| The links to the sections: place, names, addresses, focus, 320 px, and the guard against leaving | "The links to the sections" |
| Nine sections in a fixed order, also when nearly all are empty | "The order of the page" |
| What an item of each kind looks like, and the two cards with items inside: skill group, own section | "How an item reads" |
| Adding skills quickly | "Adding skills one after another" |
| The fields of nine forms: label, hint, bound and the text of each error, per kind | "The forms of the new kinds" |
| The select of the language level | "The level of a language" |
| Two dates that may both be missing, with a box for "still going on" | "Dates that may be missing" |
| A form that mixes one-line fields and a formatted text that may stay empty | "The forms of the new kinds" |
| 118 new texts, 4 changed texts | "Copywriting Contract" |

Taken from Phase 4. A plan reads these sections there. Two of them have changes, which are named in their rows and
listed in "Changes to the earlier contracts"; the rest holds word for word:

| Rule | Section of `04-UI-SPEC.md` |
|------|----------------------------|
| The card, the action row, the move buttons, the add button, the two columns from 960 px | "Layout and Visual Hierarchy" |
| The frame of a form, and where it stands | "An open form" |
| The field for formatted text with "Bold", "Link" and the link part | "The bullet field" |
| The delete question | "The delete question" |
| Loading, a failed load, saved but not read again | "The states of the page" |
| Another account, a `404`, a library that is read again while a form is open | "The page and the library" |
| One open form or question, a changed form that holds other presses | "One thing is open at a time" |
| A link, Back, a reload, "Sign out" while a form is changed | "Leaving the page with unsaved text". Changed: it holds a move to another path only |
| The place of focus after every action | "Where focus goes". Changed: a first load with a section in the address, "Try again" then, and an answer that comes after the user went to another place of the page |
| The session ends with a form open | "When the session ends with a form open" |
| Submit, checks, waiting, a failed request, no room | "Saving a form" |
| Two tabs: the saved text, the two choices, gone, every refusal | "A change that is refused because the library moved on" |
| A move: the order at once, the old order after a failure | "Moving an item" |
| Live regions, and what moves when a message comes | "What is announced …", "No message moves a control …" |
| Long texts | "Long texts and narrow windows" |

One sentence of Phase 4 changed while it was built, and this contract follows the changed one: "Save" on the empty form
of a **new** item checks the fields and says what is missing. Only the unchanged form of a stored item closes.

---

## Design System

| Property | Value | Source |
|----------|-------|--------|
| Tool | none (manual design system: CSS Modules, the custom properties of `src/app/global.css`, the components of `src/shared/ui`) | P1, P4 |
| Preset | not applicable | — |
| Component library | none | P4 |
| Icon library | none. Every button and every link has a text | P2, P4 |
| Font | `"Noto Sans", sans-serif`, as `global.css` sets it on `body` | code |
| Styling | One `*.module.css` beside each component; colors only through `var(--token)`; sizes in `px` | P1 |
| Color scheme | Light only | code |
| Form checks | In the browser on submit; the server checks every rule again and is the authority | P2 |

Design system gate: the app has no `components.json`. Phase 4 locked "no form library and no component library", so
nothing was installed and no registry is used. No new dependency, no new custom property in `global.css`, no icon, no
image, no dialog, no menu, no tab, no folded part, no animation, no smooth scrolling.

---

## Component Inventory

Enumerated by `ls src/shared/ui/*.tsx | grep -v '\.test\.tsx$' | wc -l` (run in `src/frontend/user-app`) — 13 components — user-app `src/shared/ui`@01be4fd (the app's own module at that commit; it is not an installed package and has no package version) — 2027-01-01.
Mismatch: `grep -c '^export {' src/shared/ui/index.ts` reported 12, filesystem has 13.

The thirteenth file, `field-frame.tsx`, is an inner part of the fields and is not exported. This list is non-exhaustive:
it is what exists today, not a closed allowlist.

| Component | Import path | Notes for this phase |
|-----------|-------------|----------------------|
| `PageTitle` | `@/shared/ui` | Unchanged |
| `PrimaryButton` | `@/shared/ui` | "Save" of each new form |
| `Button` | `@/shared/ui` | `tonal`: the seven new add buttons outside a card. `outlined` with `size="compact"`: every button inside a card, "Add a skill" and "Add an item" included. `danger`: the confirmation of a delete |
| `TextField` | `@/shared/ui` | Every new one-line field; its `hint` carries the hints of this phase |
| `NarrowTextField` | `@/shared/ui` | The year of a date, 96 px, with `FieldErrorLine` under month and year |
| `SelectField` | `@/shared/ui` | The month of a date; the level of a language |
| `CheckboxField` | `@/shared/ui` | The box for "still going on" |
| `FieldErrorLine` | `@/shared/ui` | The error line of a date |
| `FormMessage` | `@/shared/ui` | The message of each form, question and failed move |
| `TextLink` | `@/shared/ui` | The link of a project and of a certification, with `newTab`; its look (`textLinkClassName`) for the links to the sections, which stay in the tab |
| `ScreenReaderText` | `@/shared/ui` | The name of a summary without a label, for the names of its buttons |
| `PasswordField` | `@/shared/ui` | Not used in this phase |

From other shared modules: `FormattedText` and `FormattedTextField` of `@/shared/formatted-text`, and the form hooks of
`@/shared/forms`.

**No new part of `shared/ui`.** New parts of the library feature; names and props are the plan's choice:

| Part | What it is |
|------|------------|
| Section links | The navigation under the page sentence |
| General list part | One list with its heading or parent, its empty text, its items and its add button. It is told the texts, the form, the calls and how an item reads (CONTEXT). Contacts and the seven new sections use it |
| Date group | A group line, then the fields of one date or of two with the box |
| Level field | The select field with its seven levels |

---

## Spacing Scale

Declared values, the set of Phase 4, all multiples of 4. The table lists only the uses this phase adds; every use of
Phase 4 stands.

| Token | Value | New usage in this phase | Source |
|-------|-------|-------------------------|--------|
| xs | 4px | One line of an item to the next (name, organisation, dates, location, link); the label of a summary to its text; a group line of a form to its hint; the padding above and below the text of a section link | P4, default |
| sm | 8px | The last line of an item to its formatted text; one skill to the next from a window width of 960 px | default |
| md | 16px | The page sentence to the section links; one section link to the next in a row; one skill to the next below 960 px; the name of a group to its first skill; the last skill to "Add a skill"; a group line, or its hint, to the first field under it; the room above a heading that a section link brought into view | default |
| lg | 24px | One item of a flat section, and one item of an own section, to the hairline of the next and from it | P4 |
| xl | 32px | The section links to the heading "Profile" | default |
| 2xl | 48px | One section to the heading of the next | P4 |
| 3xl | 64px | Not used in this phase | — |

Exceptions: none.

Sizes that are not spacing steps are those of Phase 4: 560 px for a text, 400 px for one-line fields, the 320 px action
column, the 96 px year field, the 40 px and 36 px controls, the 6 px radius. A section link is about 31 px high (one
line of text and its padding, calculated), which is above the least target of 24 px.

---

## Typography

Four sizes and two weights. The size of 20 px is new, for the headings of the sections alone. It was added after the
review of the screens (`05-UI-REVIEW.md`): with nine sections and up to three levels of names, a heading of 15 px could
not be told from the names under it. The other three sizes and the weights are unchanged since Phase 1.

| Role | Size | Weight | Line Height | Color | Used for in this phase | Source |
|------|------|--------|-------------|-------|------------------------|--------|
| Display | 32px | 700 | 1.25 | `--bright` | The page title | P1 |
| Section heading | 20px | 700 | 1.4 (28px) | `--bright` | The heading of each of the nine sections (`h2`) | Review |
| Heading | 15px | 700 | 1.55 | `--bright` | "Contacts" (`h3`); the name of a skill group, of an own section and of an item of a flat section (`h3`); the title of an item of an own section (`h4`); the title line of a form and a group line in it (each a `p`, no heading) | P4 |
| Body | 15px | 400 | 1.55 | `--text` | Organisations, dates, levels, links, formatted texts, a skill, empty texts. A section link, in `--blue` | P4 |
| Label | 13px | 400 | 1.55 | `--muted` | Field labels, hint lines, the label of a summary, the location of an education entry. An error line: `--red` | P4 |

Sizes: 13, 15, 20, 32. Weights: 400, 700. Underline keeps its one meaning, a link.

---

## Color

Unchanged. No new token, no new use of a color but the section links.

| Role | Value | Usage | Source |
|------|-------|-------|--------|
| Dominant (60%) | `--bg` `#f5f6f8` | The page background, under the section links too | P1 |
| Secondary (30%) | `--surface` `#ffffff` | Header, cards, inputs, selects, the area of a formatted text, compact outlined buttons. Card border and hairlines: `--line` `#e1e4e9`. Tonal buttons: `--chip` `#d3ddec` with `--on-chip` `#142a45` | P4 |
| Accent (10%) | `--blue` `#0b62c4` (hover `--blue-hover` `#0954a8`, text on it `--on-blue` `#ffffff`) | The five reserved uses below | P2 |
| Destructive | `--red` `#c0303d` (hover `--red-hover` `#a82834`, text on it `--on-red` `#ffffff`) | The one button that confirms a delete | P4 |

Accent reserved for the same five things as in Phase 4: the one filled button of the page ("Save" or "Try again"); the
focus ring; the border of a field or a compact outlined button under the pointer; a **text link**; the fill of a ticked
checkbox. A section link, and the link of a project or a certification, are text links: no sixth use.

Contrast of the one new pair: a section link on `--bg` has 5.46:1, under the pointer 6.83:1 (calculated from the token
values).

---

## Layout and Visual Hierarchy

The order in which the eye should take the page: the title, which is the focal point (the largest and darkest element);
the links to the sections; the headings of the sections; the cards with their names in bold; the texts; then the
buttons. When a form is open, its blue "Save" is the only filled block and becomes the action anchor.

```
Your library                                                             h1
Enter your experience here once. Each item has its own Save button ...   15/400
                                                                         (16px)
Profile   Summaries   Work experience   Education   Skills   Languages   NEW: nav, text links, 16px apart,
Projects   Certifications   Your own sections                            they wrap
                                                                         (32px)
Profile                                                                  h2, with Contacts (h3) as in Phase 4
                                                                         (48px)
Summaries                                                                h2   NEW
+----------------------------------------------------------------------+ one card for the whole list
| Backend roles                                  [ Edit ] [ Move up ] [ Move down ] [ Delete ]   13/400 label
| Engineer with **nine years** in payment ...                           | the text in full
| -------------------------------------------------------------------- | hairline, 24px above and below
| Team lead who ...                              [ Edit ] [ Move up ] [ Move down ] [ Delete ]   no label
+----------------------------------------------------------------------+
( Add a summary )                                                        tonal, 16px under the card
                                                                         (48px)
Work experience                                                          h2, as in Phase 4
                                                                         (48px)
Education                                                                h2   NEW
| BSc in Physics                                 [ Edit ] ...           | h3
| University of Lisbon                                                  | 15/400
| 2012 – June 2016                                                      | 15/400
| Lisbon                                                                | 13/400 --muted
| Graduated with **honours** ...                                        | formatted text, 8px above
                                                                         (48px)
Skills                                                                   h2   NEW
+----------------------------------------------------------------------+ one card per group, 16px apart
| Programming languages                          [ Edit ] [ Move up ] [ Move down ] [ Delete ]   h3
|   • C#                                         [ Edit ] [ Move up ] [ Move down ] [ Delete ]
|   • TypeScript                                 [ Edit ] [ Move up ] [ Move down ] [ Delete ]
| [ Add a skill ]                                outlined, 16px under the last skill
+----------------------------------------------------------------------+
( Add a skill group )                                                    tonal
                                                                         (48px)
Languages, Projects, Certifications                                      h2 each, one card each   NEW
                                                                         (48px)
Your own sections                                                        h2   NEW
+----------------------------------------------------------------------+ one card per own section
| Volunteering                                   [ Edit ] [ Move up ] [ Move down ] [ Delete ]   h3
| -------------------------------------------------------------------- |
| Trainer                                        [ Edit ] [ Move up ] [ Move down ] [ Delete ]   h4
| Red Cross, Porto                                                      |
| 2019 – present                                                        |
| Taught first aid to ...                                               |
| -------------------------------------------------------------------- |
| [ Add an item ]                                outlined, last in the card
+----------------------------------------------------------------------+
( Add a section )                                                        tonal
```

### The order of the page

| Part | Contract | Source |
|------|----------|--------|
| Order | Title, sentence, section links, then: Profile (with Contacts), Summaries, Work experience, Education, Skills, Languages, Projects, Certifications, Your own sections | CONTEXT |
| Fixed | The order is the same for every user and every state. A section with items never moves up, and an empty one never moves down or leaves: the user finds a section where it was the last time | CONTEXT, default |
| An empty section | Its heading, 16 px under it its empty text, 16 px under that its add button. No card. So it takes about 123 px (28 px of them the heading), and the sections that have items stand out by their cards | CONTEXT, P4 |
| Nearly everything is empty | Nothing else changes: no start text, no numbered steps, no "not filled yet" mark at a section link, no count. The empty texts say what belongs where, and every add button has the same rank, because no section has to be filled | default |
| One item in a section | The card with one item and no move buttons (P4) | P4 |
| The title, the page sentence and the texts of the profile | Unchanged | P4 |

### The links to the sections

| Point | Contract | Source |
|-------|----------|--------|
| Place | Under the page sentence, above "Profile". Not fixed to the top of the window and not repeated lower on the page | CONTEXT |
| When | With the library only. While it loads and after a failed load nothing stands under the sentence but the load block (P4): a link would have no target | P4, default |
| Element | A `nav` named by `sections.label`, in it a list (`ul` with `role="list"`) of nine links. The navigation of the page header keeps having no name, so the two can be told apart and no earlier screen changes | CONTEXT, default |
| Names | Each link has the text of its heading, by the same key, so the two can never differ. "Contacts" has no link: it is a part of "Profile". The titles of the user's own sections are no links: there can be 200 of them with 200 characters each | CONTEXT, default |
| Look | The text link of Phase 2: 15 px, `--blue`, underlined, `--blue-hover` under the pointer, the global focus ring. 16 px between two links in a row, no room between two rows but the padding of the links. No mark for the section that is in view | default |
| Address | A real link, `/library#<id>`, so it can be copied and opened in a new tab. The ids, English in both languages and never changed: `profile`, `summaries`, `experience`, `education`, `skills`, `languages`, `projects`, `certifications`, `own-sections`. The id stands on the `section` element, because the heading already has an id of its own for the focus | CONTEXT, default |
| A press | The heading of the section comes to the top of the window with 16 px above it, or as near as the page can scroll, at once and without an animation. Keyboard focus goes to the heading (`tabIndex={-1}`, as the headings of Phase 4). So a screen reader says the name and the level, and Tab goes on with the first control of that section. Pressing the same link again does the same again | CONTEXT, default |
| Announcement | None. Focus reads the heading | default |
| 320 px | The links wrap between two links; about five rows in both languages by estimate, 272 px wide. A name wraps inside itself only when it is wider than the row, as with enlarged text. No sideways scroll | CONTEXT, default |
| From 1120 px | One row by estimate in both languages; when it is too narrow, the links wrap | default |
| Order of the Tab key | After the header, before the first button of the profile: nine stops. No extra link that skips them: the headings of the page are the way past them | default |

What a press does to the rest of the page:

| Situation | Contract | Source |
|-----------|----------|--------|
| A changed form is open | The form stays open with its text, `form.finishFirst` is not shown, the guard does not ask. The user can look something up in another section and come back | CONTEXT |
| An unchanged form or a delete question is open | It stays open too. A section link is no button of the page, so it closes nothing | default |
| A request runs | The link works, and the form, the question or the move goes on. When the answer comes, focus moves only when it is still in the form, in the question or on the pressed button, or was lost with it. Else focus and the view stay where the user went; the announcement region says the result as always | default |
| The guard against leaving (P4) | It holds a move to another **path** only. A move inside `/library` is never held: a section link, Back and Forward between places of the page, "Library" in the header. Today the guard is asked for these moves too, so it has to compare the two paths | CONTEXT, code |
| Back and Forward between places of the page | Each press of a section link to another section is an entry in the history, as for every link. The view goes to the section the address names, with the same 16 px above its heading, or to the top of the page when it names none. No focus moves (P2: a change of the fragment moves no focus), and an open form or question stays. The router does this by itself (read in its source, not run). The 16 px have to hold for its scrolling too, for example by `scroll-margin-top` on the element with the id. A test in a browser proves the view, the 16 px, the focus and the open form | P2, default |
| "Library" in the header is pressed on `/library` or `/library#…` | The view goes to the top, focus goes to the page title, the address is `/library`. An open form stays with its text, an open question stays, and nothing is asked. `src/app/focus-after-move.ts` does nothing here today, because it looks only at moves whose path changes, so this needs code of its own | default |
| A section is typed into the address while the library is shown | The same as a press on its link: view and focus go to the heading, an open form stays. The app gets the same event as for Back; the two can be told apart because the browser gives a typed address a new entry with no state of the router (read in its source, not run). When Back later leads to such an entry, focus may move to the heading too: accepted | default |

Coming to the page with a section in the address (`/library#skills`, typed, from a bookmark, or from a link of a later
phase):

| Situation | Contract | Source |
|-----------|----------|--------|
| The library is shown for the first time in this visit, also after "Try again" | The view and the focus go to the heading of the section, once. Until then the rules of Phase 4 hold: after a move of the app the page title has focus. "Try again" and the page title do not count as another place: focus that is on one of them, or was lost with the button, goes to the heading and not to the title. Only when the user has put focus somewhere else meanwhile, such as in the header, nothing moves | default |
| The page drops to another account | The page title, as in Phase 4. The section is not followed a second time | P4, default |
| The name after `#` is no section | The page opens as without it; no message | default |
| A visitor | The sign-in page, and after it `/library` without the section: a return address is a path only (code). A known limit | code |

### How an item reads

Every part that is not filled is left out, with no label and no dash. From 960 px the text stands beside the action
column, and its first line stands on one line with the labels of the buttons. Below 960 px the action row is under the
text (P4).

| Kind | Lines, in this order | Name line | Source |
|------|----------------------|-----------|--------|
| Summary | The label (13/400, `--muted`) when it has one; the text in full | none | CONTEXT |
| Education | Qualification; institution; dates; location (13/400, `--muted`); details (formatted) | `h3`, the qualification | CONTEXT, default |
| Skill group | Name; under it its skills | `h3`, the name | CONTEXT |
| Skill | The name, 15/400, one point of a `ul` with the browser's disc and 16 px indent, as a bullet | none | default |
| Language | Name; the level as a word with its code, such as "Advanced (C1)" | `h3`, the name | CONTEXT, default |
| Project | Name; dates; link; description (formatted) | `h3`, the name | CONTEXT, default |
| Certification | Name; issuer; "Issued …"; "Valid until …"; link | `h3`, the name | CONTEXT, default |
| Own section | Title; under it its items | `h3`, the title | CONTEXT |
| Item of an own section | Title; organisation or place; dates; description (formatted) | `h4`, the title | CONTEXT, default |

- **Card.** A flat section (summaries, education, languages, projects, certifications) is one card with a hairline
  between two items, as the contacts. A skill group and an own section are one card each, as a job (CONTEXT).
- **Skill group.** It has the look of a role with its bullets: the name with its action row, 16 px under it the skills,
  16 px under the last one "Add a skill". Two skills are 16 px apart below a window width of 960 px and 8 px from there,
  where each is one row of 36 px.
- **Own section.** It has the look of a job with its roles: a hairline above each item and above "Add an item".
- **An empty group or own section** shows `skill.empty` or `ownItem.empty` in the place of its items, above its add
  button. It keeps its actions. The last child can be deleted like any other, so "Delete" is never left out (CONTEXT).
- **Link.** The address is the text, a link in a new tab when its scheme passes the check, else plain text, as the link
  of a contact (P4).
- **Formatted text.** Shown in full, with bold words and links, as a bullet (P4). A certification, a skill group,
  a skill, a language and an own section have none.
- **A level the app does not know** is left out like a part that is not filled. The code of it is never shown.

Names and places that the rules of Phase 4 ask for:

| Kind | Stands under | "Heading of the list" | Its name in the names of its buttons and in `announce.moved` |
|------|--------------|-----------------------|-------------------------------------------------------------|
| Summary | the section | "Summaries" | its label, such as "Edit Backend roles"; without one `summaries.name`, such as "Edit Summary 2", which is not shown. Its move is then announced by `announce.movedSummary` |
| Education | the section | "Education" | the qualification |
| Skill group | the section | "Skills" | the name |
| Skill | its group | the name of the group | the name of the skill |
| Language | the section | "Languages" | the name of the language |
| Project | the section | "Projects" | the name |
| Certification | the section | "Certifications" | the name |
| Own section | the section | "Your own sections" | the title |
| Item of an own section | its own section | the title of the own section | the title of the item |

"Add a skill" is joined with the name of its group and "Add an item" with the title of its section ("Add a skill
Programming languages"). The nearest thing around a list that is gone: for skills "Skills", for items of an own section
"Your own sections". Each skill group, each own section and each item of an own section is a `group` with its name, as a
job and a role. An item of a flat section is a list item and no group.

---

## The Forms of the New Kinds

The frame, the buttons, the message and the place of a form are those of Phase 4. An add form takes the place of its add
button; outside a card it is drawn in a card of its own. The form of a skill group and of an own section holds the name
only, and its skills or items stay under it while it is open. In a conflict the saved item is shown without them.

**Width.** A form without a formatted text is 400 px wide. A form with one is 560 px wide, and in it only the field for
the formatted text is that wide: every one-line field, date, select and box keeps 400 px.

**Order.** The field that names the item is first and takes focus. A field that may stay empty says "(optional)" in its
label, or its group line says it. Every other field is required and carries `required`.

### Fields, hints, bounds and errors, per kind

The fields stand in the order of the form. "Name" is the name of the field in the request. Every text is given by its
key; the words are in "All new texts". "P4" marks a text that exists. A bound is in characters. The texts for a text
that is too long (`fieldError.tooLong`) and for a character that cannot be stored (`fieldError.character`) are those of
Phase 4 and hold wherever the columns say "long" and "character".

| Kind | Field (name) | Label | Hint | Bound | Empty | Other errors |
|------|--------------|-------|------|-------|-------|--------------|
| **Summary** | Text (`runs`) | `field.summaryText` | `format.hint` (changed) | 2,000; see "formatted text" | `fieldError.summaryRequired` | see "formatted text" |
| | Label (`label`) | `field.summaryLabel` | `hint.summaryLabel` | 200 | allowed | long, character |
| **Education** | Qualification (`qualification`) | `field.qualification` | `hint.qualification` | 200 | `fieldError.qualificationRequired` | long, character |
| | Institution (`institution`) | `field.institution` | none | 200 | `fieldError.institutionRequired` | long, character |
| | Location (`location`) | `field.locationOptional` (P4) | none | 200 | allowed | long, character |
| | Dates (`start`, `end`) | group `field.datesOptional`, box `field.studiesHere` | `hint.dates` | 1900 to 2100 | allowed | see "Dates that may be missing" |
| | Details (`runs`) | `field.detailsOptional` | `format.hint` (changed) | 2,000 | allowed | see "formatted text" |
| **Skill group** | Name (`name`) | `field.groupName` | `hint.groupName` | 200 | `fieldError.groupNameRequired` | long, character |
| **Skill** | Name (`name`) | `field.skill` | none | 200 | `fieldError.skillRequired` | long, character |
| **Language** | Name (`name`) | `field.languageName` | none | 200 | `fieldError.languageRequired` | long, character |
| | Level (`level`) | `field.level` | `hint.level` | one of seven | `fieldError.levelRequired` | `fieldError.levelRequired` |
| **Project** | Name (`name`) | `field.projectName` | none | 200 | `fieldError.projectRequired` | long, character |
| | Link (`link`) | `field.linkOptional` | `link.hint` (P4) | 1,000 | allowed | long, else `fieldError.contactLinkInvalid` (P4) |
| | Dates (`start`, `end`) | group `field.datesOptional`, box `field.worksOnIt` | `hint.dates` | 1900 to 2100 | allowed | see "Dates that may be missing" |
| | Description (`runs`) | `field.descriptionOptional` | `format.hint` (changed) | 2,000 | allowed | see "formatted text" |
| **Certification** | Name (`name`) | `field.certificationName` | none | 200 | `fieldError.certificationRequired` | long, character |
| | Issuer (`issuer`) | `field.issuerOptional` | none | 200 | allowed | long, character |
| | Issued (`issued`) | group `field.issuedOptional`: `field.month`, `field.year` | none | 1900 to 2100 | allowed | `fieldError.yearMissing`, `fieldError.yearInvalid` (P4) |
| | Expires (`expires`) | group `field.expiresOptional`: `field.month`, `field.year` | none | 1900 to 2100 | allowed | the same two, and `fieldError.expiresBeforeIssued` |
| | Link (`link`) | `field.linkOptional` | `link.hint` (P4) | 1,000 | allowed | long, else `fieldError.contactLinkInvalid` (P4) |
| **Own section** | Title (`title`) | `field.sectionTitle` | `hint.sectionTitle` | 200 | `fieldError.sectionTitleRequired` | long, character |
| **Item of an own section** | Title (`title`) | `field.itemTitle` | none | 200 | `fieldError.itemTitleRequired` | long, character |
| | Organisation or place (`subtitle`) | `field.subtitleOptional` | none | 200 | allowed | long, character |
| | Dates (`start`, `end`) | group `field.datesOptional`, box `field.goesOn` | `hint.dates` | 1900 to 2100 | allowed | see "Dates that may be missing" |
| | Description (`runs`) | `field.descriptionOptional` | `format.hint` (changed) | 2,000 | allowed | see "formatted text" |

- **Blanks only** count as empty, for a required field and for an optional one (P4, CONTEXT).
- **By kind and field.** `name`, `title`, `label`, `link`, `start`, `end` and `runs` mean something else in each kind,
  so an error text is found by the kind and the field together, never by the field alone (CONTEXT).
- **Codes of the server.** `Required` shows the text of "Empty", `TooLong` the text for "long" with the number of the
  server, `Invalid` the other text of the field. For `level` both `Required` and `Invalid` show
  `fieldError.levelRequired`. `Invalid` on `end` or on `expires` means an end before its start when the year is a year,
  else `fieldError.yearInvalid` (as P4 for a role). Any other code: `account:fieldError.unknown`. An error for a field
  the form does not have: `failed` with the trace id line (P4).
- **Attributes.** `autoComplete="off"` on every new field. A link field also gets `inputMode="url"`,
  `autoCapitalize="none"` and `spellCheck={false}`, and `https://` in front when no scheme was typed (P4). No field has
  a `maxLength`, and there is no counter (P4).

### The formatted text in the new forms

The field of Phase 4 is used as it is: the buttons, the keys, the link part, Enter that saves, paste, no scrolling
inside. New is only this:

| Point | Contract | Source |
|-------|----------|--------|
| Label | Comes from the form: `field.summaryText`, `field.detailsOptional` or `field.descriptionOptional` | CONTEXT |
| Hint | The changed text of `format.hint`, which names no bullet, with the bound 2,000 | CONTEXT |
| Optional | Education, a project and an item of an own section may have no text. The area stays empty, and nothing is stored | CONTEXT |
| Where it stands | Last in the form of education, a project and an item of an own section. In a summary it is first, before the label, because it is what the user came to write | default |

| Error of a formatted text | Text |
|---------------------------|------|
| Empty | Summary: `fieldError.summaryRequired`. Elsewhere allowed |
| More than 2,000 characters | `fieldError.tooLong` |
| More than 80 parts, or more than 4,000 characters with the link addresses | `fieldError.bulletTooMixed` (changed) |
| A character that cannot be stored | `fieldError.character` |
| A link address in it: empty, more than 1,000 characters, not allowed | `fieldError.linkRequired`, `fieldError.tooLong`, `fieldError.bulletLinkInvalid`, all three of P4. The words of the last one name no bullet and stay |

### The level of a language

```
Name of the language
[ Spanish                        ]
Level
[ Choose a level               v ]            select, 400px, nothing chosen in a new form
A1 is the first step and C2 the highest. ...  hint line
```

- The choices, in this order: `level.none` ("Choose a level"), A1, A2, B1, B2, C1, C2, Native. Each level is a word with
  its code, such as "Advanced (C1)"; "Native" has no code (CONTEXT).
- `level.none` is chosen in a new form and can be chosen again; it is no level. "Save" with it shows
  `fieldError.levelRequired` under the select, and focus goes there when it is the first error.
- The edit form has the stored level chosen. The item shows the same words as the select.
- It is the select of the browser: typing a letter finds a level, and a phone shows its own list. Enter on it does what
  the browser does.
- The word is the language of the screens; what a resume prints is settled later (CONTEXT), so nothing here promises it.

### Dates that may be missing

Education, a project and an item of an own section have one group with two dates and a box:

```
Dates (optional)                              group line, 15/700, names the group
Give a year, with a month if you know it. ... hint line, 13/400, 4px under it
                                              (16px)
Start month          Start year
[ No month       v ] [        ]
[ ] I study here now                          the box; its words follow the kind
End month            End year
[ June           v ] [ 2016   ]               not in the form while the box is ticked
```

- The line `field.datesOptional` names a `group`, and the hint describes it. The labels of the four fields are those of
  a role (P4) and do not repeat "(optional)". The two year fields do not carry `required`.
- The box is not ticked in a new form. In an edit form it is ticked when the item has a start and no end. While it is
  ticked the two end fields are not in the form; what was typed in them comes back when it is unticked (P4).

What each combination means, and what "Save" does with it:

| Start | End | Box | Meaning | On "Save" | The item shows |
|-------|-----|-----|---------|-----------|----------------|
| — | — | not ticked | No date is known | Saved with no dates | no date line |
| given | given | not ticked | From, to | Saved; an end before the start is refused: `fieldError.endBeforeStart` (P4) under the end | "2012 – June 2016" (`date.range`) |
| — | given | not ticked | Finished then, such as a year of graduation | Saved | "June 2016", the date alone |
| given | — | ticked | Still going on | Saved | "2021 – present" (`date.range`, `date.present`) |
| given | — | not ticked | Not clear | Refused: `fieldError.endForBox` under the end, which names the box. The form asks for one of the two and guesses nothing (CONTEXT); the text also names the third way out, to remove the start, for a user who does not know the end | — |
| — | not in the form | ticked | Would be lost: with no start nothing says "still going on" | Refused: `fieldError.startForBox` under the start, which names the box | — |

- **A month without a year** is refused in every one of these dates: `fieldError.yearMissing` under that date. It comes
  before every other rule of the table. A year that is no number from 1900 to 2100: `fieldError.yearInvalid` (P4).
- `{{box}}` in the two texts is the finished text of the box of that kind, so the words in the message and beside the
  box are the same. For a role nothing changes: its start is required, and it keeps its own texts.
- Changing the box takes the error lines of both dates away; changing a date takes its own away.
- The server takes a start without an end, and stores no flag (CONTEXT). An item that another client stored so opens
  with the box ticked.
- A date in the future is accepted, such as an expected graduation. Only the years are compared when one of the two has
  no month (P4).

A certification has two dates of their own and no box. Each is a `group` named by its line, `field.issuedOptional` and
`field.expiresOptional`, 15/700, with the fields "Month" and "Year" under it. The short labels keep the year field at
96 px in both languages, and a screen reader says the name of the group with them. No expiry date means that none is
known or that it does not expire; the item then shows no second line. An expiry date before the issue date is refused
under the expiry date: `fieldError.expiresBeforeIssued`. An expiry date in the past is accepted and shown in the same
words, which fit both.

### Adding skills one after another

| Step | What happens |
|------|--------------|
| "Add a skill" is pressed, by the pointer or by Enter | The form "New skill" with its one field takes the place of the button; focus is in the field |
| A skill is typed, Enter | It is saved, as in every form. While the request runs a second Enter sends nothing (P4) |
| It is saved | The skill stands at the end of the group, the form closes, and focus is on "Add a skill", which is scrolled into view when it is outside. The region says "Added." |
| Enter | The form is open again. So each further skill needs Enter, the word, Enter |
| The user is done | Tab goes on from "Add a skill" to the next card |

- The form does not stay open after a save, and it has no second "Save and add another" button: one rule for every
  form. Commas do not split a text: "C#, SQL" becomes one skill (CONTEXT defers the splitting, and the field does not
  promise it).
- The same skill twice is accepted without a word (CONTEXT).
- A new group is saved first. Focus goes to its name, as for a new job; "Add a skill" is then the last stop in its card.

---

## Interaction Contract

Everything of Phase 4 holds but what "Changes to the earlier contracts" lists. Its table "Where focus goes" gets the
rows below. The other parts of this section say what its rules mean for the new kinds; they add no rule but those named
there.

### Where focus goes, for the new kinds

| After | Focus is on | Source |
|-------|-------------|--------|
| A section link was pressed | The heading of the section | CONTEXT |
| "Library" in the header was pressed on the library page | The page title | default |
| Back or Forward between places of the page | Where it was | P2 |
| The library is first shown for an address with a section, also after "Try again" | The heading of the section, see "The links to the sections" | default |
| An add form was opened | Its first field; for a summary the area of the text | P4 |
| **Add, saved**: a summary, an education entry, a skill, a language, a project, a certification, an item of an own section | The add button of that list: the next step is often another one | CONTEXT, P4 |
| **Add, saved**: a skill group, an own section | Its name (`h3`): the next step is under it | P4 |
| **Delete, done** | The heading of the list, by the table of names above. For a skill the name of its group, for an item of an own section the title of its section | P4 |
| Every other row of Phase 4 (edit, cancel, refusals, moves, conflicts) | As there | P4 |
| An answer came after the user left the form or the question for another place of the page | Focus stays where the user is | default |

### Deletions

| Deleted | Question | Red button | Source |
|---------|----------|------------|--------|
| A skill group with skills, an own section with items | `delete.itemWithParts`: names it and counts what goes with it, by what the page shows | `delete.confirmSkillGroup`, `delete.confirmOwnSection` | CONTEXT |
| The same with nothing in it; a skill, an education entry, a language, a project, a certification, an item of an own section | `delete.item`: names it | one per kind, `delete.confirm…` | P4, default |
| A summary | With a label `delete.item`, which names it by the label; without one `delete.summary` | `delete.confirmSummary` | default |

Every one of them asks. No deletion of this phase is refused because something is the last one: `problem.lastRole`
belongs to roles only.

### Refusals

- **The parent is gone.** An add of a skill whose group is gone, and of an item whose own section is gone, shows
  `gone.parent` with its new, general words. The other seven kinds have no parent. A `404` to their add
  means that the library on the screen may be the one of another account, so the app first asks the session again, while
  the message keeps `form.saving`, as for a contact and a job (P4). Another account: the page drops everything and loads
  the library of that account. `failed` with the trace id line shows only when the account is the same or the session
  cannot be read; "Save" works again then.
- **A parent that leaves while a child's form is open**: the form shows `gone.parent` for a new child, `gone.item` for a
  stored one, and keeps its place until "Cancel" (P4).
- **No room**: `problem.full` of Phase 4. Its words name no kind.

### Live regions

No new live region. The announcement region says `announce.added`, `announce.saved`, `announce.deleted` and
`announce.savedTextKept` for every kind, `announce.moved` with the name of the item, and `announce.movedSummary` for a
summary without a label. A section link writes nothing into it and does not empty it.

### Narrow windows and long texts

The rules of Phase 4 hold for every new text a user typed: it wraps, may break anywhere, and is never cut. New to check
at 320 px, in both languages, with no sideways scroll:

| What | Contract |
|------|----------|
| The section links | Wrap, see their table |
| A skill | 222 px beside its disc; its action row under it takes two rows. Long lists of skills are long there, a known limit |
| The dates | The year drops under the month when the row is narrower than 248 px (P4) |
| The select of the level | As wide as its column. The longest level is "Upper intermediate (B2)" |
| The longest field label, "Details, such as a grade or a thesis (optional)" | Wraps above its field |
| The longest red button, "Eliminar la certificación" | One line in the 238 px of a card. "Add a skill group" is short in Spanish ("Añadir un grupo") so that it fits the 272 px under a card. Both are calculated; the test at 320 px proves them |
| A name of 200 characters with no space, as a name line, in the delete question and in the conflict block | Breaks inside the card |

### Changes to the earlier contracts

| Earlier | From this phase on | Why |
|---------|--------------------|-----|
| `/library` holds the profile, the contacts and the work experience; the heading "Work experience" follows the contacts | Nine sections; "Summaries" stands between them | CONTEXT |
| 32 px from the page sentence to "Profile" | 16 px to the section links, and 32 px from them to "Profile" | The links stand there |
| "Leaving the page with unsaved text": the guard holds every link of the app and every Back while a form is changed | It holds a move to another path only. Reload, closing the tab and "Sign out" stay as they are | CONTEXT: a section link does not leave the page |
| On a first load the app moves no focus | It does when the address names a section of `/library`, and only to that heading | The address asks for that place |
| After "Try again" went well focus goes to the page title | To the heading of the section, when the address names one and the library was not shown yet in this visit. Else the title, as before | The same |
| "Library" in the header does nothing on its own page, and is held while a form is changed | It goes to the top and puts focus on the title; it is not held | With nine sections a way to the top is needed, and nothing is lost |
| "Where focus goes": after a save or a delete focus always goes to its place | Only when focus is still in the form or the question, or was lost with it. A user who went to another place of the page meanwhile stays there: a section link, "Library" in the header, a typed section, or a button, also one that waits for the save | Only now can a user go elsewhere while a request runs without leaving the page |
| The heading of a section ("Profile", "Work experience") has 15 px / 700 and a line of 23 px | 20 px / 700 and a line of 28 px. "Contacts", a company and a role title keep 15 px | Review: among nine sections the eye has to find where one starts |
| From 960 px the action column has its top at the top of the first line of the text | The first line and the labels of the buttons stand on one line | Review: the text stood 6 px higher than the labels, and skills are rows close to each other |
| A page has one navigation landmark | `/library` has two, the second with a name | CONTEXT |
| A form with a formatted text is 560 px wide and holds nothing else | It is 560 px wide, its other fields 400 px | New forms have both |
| A field that may stay empty says "(optional)" in its label | For dates the line of the group says it once | The word in every label would not fit the year field of 96 px |
| Both dates of a form are asked for, except an end while the box is ticked | Both may be missing for education, projects and items of an own section | CONTEXT |
| Three texts of `library` name a bullet, a job or a role; the privacy policy names three kinds of data | General texts; the policy names every kind | See "Changed texts" |

---

## Copywriting Contract

Every text lives in the translation files, in English and in Spanish. Spanish is the neutral `es` with the informal
"tú". All are drafts.

| Element | Copy |
|---------|------|
| Primary CTA | The add button of each section: "Add a summary" / "Añadir un resumen", "Add an education entry" / "Añadir una formación", "Add a skill group" / "Añadir un grupo", "Add a language" / "Añadir un idioma", "Add a project" / "Añadir un proyecto", "Add a certification" / "Añadir una certificación", "Add a section" / "Añadir una sección"; inside a card "Add a skill" / "Añadir una habilidad" and "Add an item" / "Añadir un elemento". The filled button of an open form is "Save" / "Guardar" (P4) |
| Empty state heading | The heading of each section stays |
| Empty state body | One per section, and one for an empty group and an empty own section; each says what belongs there |
| Error state | Each says the problem and the way out: the field errors below, the changed `gone.parent`, and the texts of Phase 4 |
| Destructive confirmation | Each of the nine kinds: a question in place that names the item and what goes with it and says that it cannot be undone, a red button that names the kind, and "Keep it" (P4) |

### Changed texts of Phase 4

The keys keep their names, so no code changes for a text alone; a better name for a key is the plan's choice. The words
fit a bullet, a job and a role as before.

| # | Key | Old English | New English | Old Spanish | New Spanish |
|---|-----|-------------|-------------|-------------|-------------|
| 183 | `library:format.hint` | Select words, then press Bold or Link. A bullet is one paragraph of at most {{max}} characters. | Select words, then press Bold or Link. The text is one paragraph of at most {{max}} characters. | Selecciona palabras y pulsa Negrita o Enlace. Una viñeta es un solo párrafo de {{max}} caracteres como máximo. | Selecciona palabras y pulsa Negrita o Enlace. El texto es un solo párrafo de {{max}} caracteres como máximo. |
| 219 | `library:gone.parent` | The job or the role this belongs to is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel. | This belongs to something that is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel. | El empleo o el puesto al que pertenece ya no está en tu biblioteca, así que tu texto no se puede guardar. Copia lo que aún necesites y después pulsa Cancelar. | Esto pertenece a algo que ya no está en tu biblioteca, así que tu texto no se puede guardar. Copia lo que aún necesites y después pulsa Cancelar. |
| 232 | `library:fieldError.bulletTooMixed` | This bullet has too many bold parts and links. Use fewer of them. | This text has too many bold parts and links. Use fewer of them. | Esta viñeta tiene demasiadas partes en negrita y demasiados enlaces. Usa menos. | Este texto tiene demasiadas partes en negrita y demasiados enlaces. Usa menos. |
| 71 | `legal:privacy.s1Text` | … We also store what you enter in your library: your name, your location, your contacts and your work history. … | … We also store what you enter in your library: your name, your location, your contacts, your work history, your summaries, your education, your skills, the languages you speak, your projects, your certifications and the sections you make yourself. … | … También guardamos lo que escribes en tu biblioteca: tu nombre, tu ubicación, tus contactos y tu historial laboral. … | … También guardamos lo que escribes en tu biblioteca: tu nombre, tu ubicación, tus contactos, tu historial laboral, tus resúmenes, tu formación, tus habilidades, los idiomas que hablas, tus proyectos, tus certificaciones y las secciones que creas. … |

In row 71 only this sentence changes; "…" stands for the words before and after it, which stay as they are. The policy
gets a new version name in the app's constant, the backend setting and the tests in one change (CONTEXT), such as
`2027-01-draft-2`: `2027-01-draft` is taken by Phase 4. `legal:privacy.s2Text` names the library as a whole and stays.

Looked at and kept, because they are shown for that one kind only: `bullet.*`, `job.*`, `role.*`, `work.empty`,
`field.bulletText`, `field.worksHere`, `delete.job`, `delete.jobWithBullets`, `delete.role`, `delete.roleWithBullets`,
`delete.contact`, `delete.bullet`, `problem.lastRole`, `announce.movedBullet`, `fieldError.bulletRequired`,
`fieldError.titleRequired` ("Enter the title of the role."), `fieldError.startRequired`, `fieldError.endRequired` (it
names "I work here now") and `fieldError.labelRequired`. Already general, and used for the new kinds as they are:
`page.sentence`, `form.*`, `conflict.*`, `gone.item`, `problem.full`, `link.*`, `format.bold`, `format.link`,
`action.*`, `month.*`, `date.range`, `date.present`, `date.monthYear`, `field.startMonth` to `field.endYear`,
`field.locationOptional`, `announce.added`, `announce.saved`, `announce.deleted`, `announce.moved`,
`announce.savedTextKept`, `fieldError.tooLong`, `fieldError.character`, `fieldError.linkRequired`,
`fieldError.contactLinkInvalid`, `fieldError.bulletLinkInvalid`, `fieldError.yearInvalid` and
`fieldError.endBeforeStart`.

### All new texts

All in the file `library`. The numbers continue those of Phase 4, which ended at 244.

| # | Key | Element | English | Spanish |
|---|-----|---------|---------|---------|
| 245 | `sections.label` | Name of the navigation, not shown | Sections of your library | Secciones de tu biblioteca |
| 246 | `summaries.heading` | Heading and link | Summaries | Resúmenes |
| 247 | `summaries.empty` | Empty text | No summaries yet. A summary says in a few lines who you are; keep one for each kind of job you look for. | Aún no hay resúmenes. Un resumen cuenta en pocas líneas quién eres; guarda uno para cada tipo de empleo que buscas. |
| 248 | `summaries.add` | Add button | Add a summary | Añadir un resumen |
| 249 | `summaries.new` | Form title | New summary | Nuevo resumen |
| 250 | `summaries.edit` | Form title | Edit summary | Editar resumen |
| 251 | `summaries.name` | Name of a summary without a label in the names of its buttons, not shown | Summary {{number}} | Resumen {{number}} |
| 252 | `education.heading` | Heading and link | Education | Formación |
| 253 | `education.empty` | Empty text | No education yet. Add a degree, a diploma or a course of study. | Aún no hay formación. Añade una carrera, un diploma o un programa de estudios. |
| 254 | `education.add` | Add button | Add an education entry | Añadir una formación |
| 255 | `education.new` | Form title | New education entry | Nueva formación |
| 256 | `education.edit` | Form title | Edit education entry | Editar formación |
| 257 | `skillGroups.heading` | Heading and link | Skills | Habilidades |
| 258 | `skillGroups.empty` | Empty text | No skills yet. Make a group, such as Design tools, and then add the skills in it. | Aún no hay habilidades. Crea un grupo, como Herramientas de diseño, y después añade sus habilidades. |
| 259 | `skillGroups.add` | Add button | Add a skill group | Añadir un grupo |
| 260 | `skillGroups.new` | Form title | New skill group | Nuevo grupo de habilidades |
| 261 | `skillGroups.edit` | Form title | Edit skill group | Editar grupo de habilidades |
| 262 | `skill.empty` | Empty text of a group | No skills in this group yet. Add them one at a time. | Aún no hay habilidades en este grupo. Añádelas de una en una. |
| 263 | `skill.add` | Add button in a group | Add a skill | Añadir una habilidad |
| 264 | `skill.new` | Form title | New skill | Nueva habilidad |
| 265 | `skill.edit` | Form title | Edit skill | Editar habilidad |
| 266 | `languages.heading` | Heading and link | Languages | Idiomas |
| 267 | `languages.empty` | Empty text | No languages yet. Add each language you speak, with your level. | Aún no hay idiomas. Añade cada idioma que hablas, con tu nivel. |
| 268 | `languages.add` | Add button | Add a language | Añadir un idioma |
| 269 | `languages.new` | Form title | New language | Nuevo idioma |
| 270 | `languages.edit` | Form title | Edit language | Editar idioma |
| 271 | `projects.heading` | Heading and link | Projects | Proyectos |
| 272 | `projects.empty` | Empty text | No projects yet. Add work you want to show that is not part of a job. | Aún no hay proyectos. Añade trabajos que quieras mostrar y que no sean parte de un empleo. |
| 273 | `projects.add` | Add button | Add a project | Añadir un proyecto |
| 274 | `projects.new` | Form title | New project | Nuevo proyecto |
| 275 | `projects.edit` | Form title | Edit project | Editar proyecto |
| 276 | `certifications.heading` | Heading and link | Certifications | Certificaciones |
| 277 | `certifications.empty` | Empty text | No certifications yet. Add a certificate or a license, with its dates and its link if it has them. | Aún no hay certificaciones. Añade un certificado o una licencia, con sus fechas y su enlace si los tiene. |
| 278 | `certifications.add` | Add button | Add a certification | Añadir una certificación |
| 279 | `certifications.new` | Form title | New certification | Nueva certificación |
| 280 | `certifications.edit` | Form title | Edit certification | Editar certificación |
| 281 | `ownSections.heading` | Heading and link | Your own sections | Secciones propias |
| 282 | `ownSections.empty` | Empty text | No sections of your own yet. Add one for anything else, such as volunteering, awards or publications. | Aún no hay secciones propias. Añade una para todo lo demás, como voluntariado, premios o publicaciones. |
| 283 | `ownSections.add` | Add button | Add a section | Añadir una sección |
| 284 | `ownSections.new` | Form title | New section | Nueva sección |
| 285 | `ownSections.edit` | Form title | Edit section | Editar sección |
| 286 | `ownItem.empty` | Empty text of an own section | Nothing in this section yet. Add its first item. | Aún no hay nada en esta sección. Añade su primer elemento. |
| 287 | `ownItem.add` | Add button in an own section | Add an item | Añadir un elemento |
| 288 | `ownItem.new` | Form title | New item | Nuevo elemento |
| 289 | `ownItem.edit` | Form title | Edit item | Editar elemento |
| 290 | `level.none` | First choice of the level select | Choose a level | Elige un nivel |
| 291 | `level.a1` | Level | Beginner (A1) | Principiante (A1) |
| 292 | `level.a2` | Level | Elementary (A2) | Elemental (A2) |
| 293 | `level.b1` | Level | Intermediate (B1) | Intermedio (B1) |
| 294 | `level.b2` | Level | Upper intermediate (B2) | Intermedio alto (B2) |
| 295 | `level.c1` | Level | Advanced (C1) | Avanzado (C1) |
| 296 | `level.c2` | Level | Very advanced (C2) | Muy avanzado (C2) |
| 297 | `level.native` | Level | Native | Nativo |
| 298 | `field.summaryText` | Field label | Text of the summary | Texto del resumen |
| 299 | `field.summaryLabel` | Field label | Label (optional) | Etiqueta (opcional) |
| 300 | `field.qualification` | Field label | Qualification | Título o estudios |
| 301 | `field.institution` | Field label | Institution | Institución |
| 302 | `field.detailsOptional` | Field label, education | Details, such as a grade or a thesis (optional) | Detalles, como una nota o una tesis (opcional) |
| 303 | `field.groupName` | Field label | Name of the group | Nombre del grupo |
| 304 | `field.skill` | Field label | Skill | Habilidad |
| 305 | `field.languageName` | Field label | Name of the language | Nombre del idioma |
| 306 | `field.level` | Field label | Level | Nivel |
| 307 | `field.projectName` | Field label | Name of the project | Nombre del proyecto |
| 308 | `field.linkOptional` | Field label, project and certification | Link address (optional) | Dirección del enlace (opcional) |
| 309 | `field.descriptionOptional` | Field label, project and item of an own section | Description (optional) | Descripción (opcional) |
| 310 | `field.certificationName` | Field label | Name of the certification | Nombre de la certificación |
| 311 | `field.issuerOptional` | Field label | Issued by (optional) | Emitida por (opcional) |
| 312 | `field.issuedOptional` | Group line, certification | Issue date (optional) | Fecha de emisión (opcional) |
| 313 | `field.expiresOptional` | Group line, certification | Expiry date (optional) | Fecha de caducidad (opcional) |
| 314 | `field.month` | Field label inside these two groups | Month | Mes |
| 315 | `field.year` | Field label inside these two groups | Year | Año |
| 316 | `field.sectionTitle` | Field label | Title of the section | Título de la sección |
| 317 | `field.itemTitle` | Field label | Title | Título |
| 318 | `field.subtitleOptional` | Field label | Organization or place (optional) | Organización o lugar (opcional) |
| 319 | `field.datesOptional` | Group line, education, project and item of an own section | Dates (optional) | Fechas (opcional) |
| 320 | `field.studiesHere` | Checkbox, education | I study here now | Estudio aquí actualmente |
| 321 | `field.worksOnIt` | Checkbox, project | I still work on it | Sigo trabajando en él |
| 322 | `field.goesOn` | Checkbox, item of an own section | It is still going on | Sigue en curso |
| 323 | `hint.summaryLabel` | Hint line | Only for you, to tell your summaries apart. No resume prints it. | Solo para ti, para distinguir tus resúmenes. Ningún currículum la imprime. |
| 324 | `hint.qualification` | Hint line | A degree, a diploma or a course of study, such as BSc in Physics. | Una carrera, un diploma o un programa de estudios, como Licenciatura en Física. |
| 325 | `hint.groupName` | Hint line | Such as Programming languages or Design tools. | Por ejemplo, Lenguajes de programación o Herramientas de diseño. |
| 326 | `hint.sectionTitle` | Hint line | Such as Volunteering, Awards or Publications. You choose the words. | Por ejemplo, Voluntariado, Premios o Publicaciones. Tú eliges las palabras. |
| 327 | `hint.level` | Hint line | A1 is the first step and C2 the highest. Choose Native for a language you grew up with. | A1 es el primer nivel y C2 el más alto. Elige Nativo para un idioma con el que creciste. |
| 328 | `hint.dates` | Hint line | Give a year, with a month if you know it. An end alone is enough when only that date matters. | Indica un año, con el mes si lo sabes. Basta con el fin cuando solo importa esa fecha. |
| 329 | `date.issued` | Line of a certification | Issued {{date}} | Emitida en {{date}} |
| 330 | `date.validUntil` | Line of a certification | Valid until {{date}} | Válida hasta {{date}} |
| 331 | `count.skills_one` | Part of the question, one skill | {{count}} skill | {{count}} habilidad |
| 332 | `count.skills_other` | Part of the question, other numbers | {{count}} skills | {{count}} habilidades |
| 333 | `count.items_one` | Part of the question, one item | {{count}} item | {{count}} elemento |
| 334 | `count.items_other` | Part of the question, other numbers | {{count}} items | {{count}} elementos |
| 335 | `delete.itemWithParts` | Question, skill group and own section | Delete “{{name}}” with {{parts}}? You cannot undo this. | ¿Eliminar «{{name}}» con {{parts}}? No podrás deshacerlo. |
| 336 | `delete.item` | Question, every named item | Delete “{{name}}”? You cannot undo this. | ¿Eliminar «{{name}}»? No podrás deshacerlo. |
| 337 | `delete.summary` | Question, summary without a label | Delete this summary? You cannot undo this. | ¿Eliminar este resumen? No podrás deshacerlo. |
| 338 | `delete.confirmSummary` | Red button | Delete the summary | Eliminar el resumen |
| 339 | `delete.confirmEducation` | Red button | Delete the education entry | Eliminar la formación |
| 340 | `delete.confirmSkillGroup` | Red button | Delete the group | Eliminar el grupo |
| 341 | `delete.confirmSkill` | Red button | Delete the skill | Eliminar la habilidad |
| 342 | `delete.confirmLanguage` | Red button | Delete the language | Eliminar el idioma |
| 343 | `delete.confirmProject` | Red button | Delete the project | Eliminar el proyecto |
| 344 | `delete.confirmCertification` | Red button | Delete the certification | Eliminar la certificación |
| 345 | `delete.confirmOwnSection` | Red button | Delete the section | Eliminar la sección |
| 346 | `delete.confirmOwnItem` | Red button | Delete the item | Eliminar el elemento |
| 347 | `fieldError.summaryRequired` | Field error | Enter the text of the summary. | Escribe el texto del resumen. |
| 348 | `fieldError.qualificationRequired` | Field error | Enter the qualification. | Escribe el título o los estudios. |
| 349 | `fieldError.institutionRequired` | Field error | Enter the institution. | Escribe la institución. |
| 350 | `fieldError.groupNameRequired` | Field error | Enter the name of the group. | Escribe el nombre del grupo. |
| 351 | `fieldError.skillRequired` | Field error | Enter the skill. | Escribe la habilidad. |
| 352 | `fieldError.languageRequired` | Field error | Enter the name of the language. | Escribe el nombre del idioma. |
| 353 | `fieldError.levelRequired` | Field error | Choose a level. | Elige un nivel. |
| 354 | `fieldError.projectRequired` | Field error | Enter the name of the project. | Escribe el nombre del proyecto. |
| 355 | `fieldError.certificationRequired` | Field error | Enter the name of the certification. | Escribe el nombre de la certificación. |
| 356 | `fieldError.sectionTitleRequired` | Field error | Enter the title of the section. | Escribe el título de la sección. |
| 357 | `fieldError.itemTitleRequired` | Field error | Enter the title. | Escribe el título. |
| 358 | `fieldError.yearMissing` | Field error, every date of this phase | Enter the year too, or choose “No month”. | Escribe también el año o elige «Sin mes». |
| 359 | `fieldError.endForBox` | Field error, a start with no end | Enter the year it ended, or tick “{{box}}”. If you do not know the end, remove the start. | Escribe el año en que terminó o marca «{{box}}». Si no sabes el fin, quita el inicio. |
| 360 | `fieldError.startForBox` | Field error, the box with no start | Enter the year it started, or untick “{{box}}”. | Escribe el año en que empezó o desmarca «{{box}}». |
| 361 | `fieldError.expiresBeforeIssued` | Field error | The expiry date is before the issue date. Check both dates. | La fecha de caducidad es anterior a la de emisión. Revisa las dos fechas. |
| 362 | `announce.movedSummary` | Announced, not shown | Summary: now {{position}} of {{total}}. | Resumen: ahora en el lugar {{position}} de {{total}}. |

Rules for the texts, beside those of Phase 4:

- **Counts.** 118 new keys (rows 245 to 362, all in `library`) and 4 changed keys (rows 71, 183, 219 and 232), each in
  two languages.
- **Placeholders** are the same in both languages. `{{name}}` is a text the user typed and is shown as typed.
  `{{parts}}` takes the finished text of `count.skills` or `count.items`, `{{box}}` that of the box, `{{date}}` that of
  a date ("March 2024" or "2024"). "{{count}} skill" has the two forms `_one` and `_other`.
- **Two texts quote another one**: `fieldError.yearMissing` quotes `month.none`, and `hint.level` names `level.native`.
  They change together.
- **Words.** "Resumen" is a summary and "currículum" a resume; no Spanish text uses "resumen" for a resume. The field is
  "Name of the language", because the header already has a select called "Language". English says "organization" and
  "license" on the screens.
- **The names of the levels** are the app's own words beside the code. The code is what counts; the words are a draft.

Roles and names a test can rely on, beside those of Phase 4: a `navigation` named by `sections.label` with nine links;
in the header the `navigation` without a name; nine headings of level 2; headings of level 3 and 4 by "How an item
reads"; a `group` per skill group, per own section and per item of an own section; a `form` named by its title line; a
`group` named by `field.datesOptional`, `field.issuedOptional` or `field.expiresOptional` inside it; a select named by
`field.level`; a checkbox named by the box of the kind. The headings "Languages" and "Skills" and the links with the
same names are found by their roles.

---

## Defaults Chosen Without the Owner

| # | Open point | Default taken |
|---|------------|---------------|
| 1 | What the section links name | The nine sections; not the contacts and not the titles of the user's own sections |
| 2 | The section in view | Not marked, and no "back to the top" link |
| 3 | History of the section links | Each press is an entry, as the browser does it; Back and Forward move the view and no focus |
| 4 | An address with a section on a first load | The view and the focus go to it once the library is there |
| 5 | A section link while something is open | It closes nothing and is never held |
| 6 | Names of items in a flat section | Headings of level 3, so a screen reader can go from entry to entry |
| 7 | The label of a summary | After the text in the form, above it in the list |
| 8 | Focus after a new item of an own section | The add button, not the title of the item |
| 9 | The box ticked with no start | Refused, because nothing of it could be stored |
| 10 | An end without a start | The date alone, with no word such as "until" |
| 11 | The words for an expiry date | "Valid until", which fits a past and a future date |
| 12 | The words of the levels | Beginner, elementary, intermediate, upper intermediate, advanced, very advanced, native |
| 13 | The name of the last section | "Your own sections" / "Secciones propias" |
| 14 | A start text for an empty library | None |
| 15 | The wording of every new and changed text | The drafts of this contract |
| 16 | "Library" in the header on its own page | To the top, with focus on the title; nothing is held or closed |

Limits this contract accepts and does not hide: after a sign-in the page opens at its top, whatever section the address
named; on a phone each skill takes its own two rows of buttons, so a long list of skills is a long way to scroll, and a
section link is the way past it; "ticked, but no start" and "a start, but no end" each cost the user one more press on
"Save"; something that is over, with a known start and an end the user does not know, cannot be saved with its start: it
is saved with no dates, or the user enters an estimated end.

---

## UI Considerations

The state probe ran on the approved contract: 10 elements, 46 applicable considerations, all resolved: 45 fixed, 1
dismissed. The first table says what each state is, the second where it is fixed. The copy is in the Copywriting
Contract.

| Element | Kind | States this contract fixes |
|---------|------|----------------------------|
| E1 Links to the sections | nav | loading and error: not on the page, the load block stands there. populated: always nine, also for an empty library. overflow and long-text: the links wrap at 320 px, about five rows, no sideways scroll |
| E2 Flat sections: summaries, education, languages, projects, certifications | list-collection | empty: heading, its empty text, its add button, no card. populated: one card, the lines of the kind in a fixed order, four actions. zero-one-many: one item has no move buttons; up to 200 items, no paging. partial: a part that is not filled is left out with its label; a summary without a label is named by its number. loading and error: as the contacts of Phase 4. overflow: a name of 200 characters and an address of 1,000 break anywhere, a text of 2,000 is shown whole |
| E3 Skill groups with their skills | list-collection | empty: no group shows the empty text of the section, a group without a skill its own empty text with "Add a skill". populated: one card per group. zero-one-many: one group or one skill has no move buttons, and the last skill can be deleted. partial: dismissed, see below. loading and error: as Phase 4. overflow: long names wrap; a skill takes three rows at 320 px |
| E4 The user's own sections with their items | list-collection | empty: as E3, with its own two texts. populated: one card per section, a hairline above each item. zero-one-many: as E3. partial: an item with a title only. loading and error: as Phase 4. overflow: a title of 200 characters wraps |
| E5 Forms of the nine kinds | form | empty: empty fields, no level chosen, no box ticked; "Save" says what is missing. partial: an optional field stays empty without a word; each date rule has its text. loading: as Phase 4. error: one text per field and kind, `gone.parent` in general words, everything else as Phase 4. long-text: labels, hints and errors wrap in 400 px, the formatted text in 560 px |
| E6 Dates with the box | form | empty: no dates is a complete answer. partial: a start with no end, the box with no start and a month with no year are refused, each with its text. error: an end before its start, a year that is none. loading: the fields stay editable. long-text: the error line is as wide as the form and names the box |
| E7 Select of the level | interactive-control | loading: as every field, it stays editable while a save runs. error: no level chosen shows its text under the select. long-text: as wide as its column, the longest level fits |
| E8 "Add a skill", one after another | interactive-control | loading: a second Enter sends nothing. error: the form stays with its text and "Save" is the retry. long-text: the label fits one line |
| E9 Delete question of the nine kinds | interactive-control | loading and error: as Phase 4; no refusal for a last child. Also fixed: a group and an own section count what goes with them, none leaves the count out. long-text: the name wraps inside 560 px |
| E10 Privacy page: one changed sentence and a new version name | static-content | overflow and long-text: wraps inside 560 px |

| State | Element | Status | Where it is fixed, or why it is dismissed |
|-------|---------|--------|-------------------------------------------|
| loading | E1 | fixed | "The links to the sections", row "When" |
| error | E1 | fixed | The same row: after a failed load no link is on the page |
| overflow | E1 | fixed | The same section, rows "320 px" and "From 1120 px" |
| long-text | E1 | fixed | The same rows; the names are the fixed texts of the headings |
| empty | E2 | fixed | "The order of the page", row "An empty section"; one text per section |
| loading | E2 | fixed | "The links to the sections", row "When"; "The states of the page" and "Moving an item" of Phase 4 |
| error | E2 | fixed | The same two sections of Phase 4: a failed load, a failed or refused move |
| populated | E2 | fixed | "How an item reads", the table of the lines and "Card" |
| partial | E2 | fixed | "How an item reads", its first sentence; `summaries.name` for a summary without a label |
| overflow | E2 | fixed | "Narrow windows and long texts"; "Long texts and narrow windows" of Phase 4 |
| zero-one-many | E2 | fixed | "The order of the page", rows "An empty section" and "One item in a section"; 200 items stand on the page with no paging (P4) |
| empty | E3 | fixed | "How an item reads", "An empty group or own section"; `skillGroups.empty`, `skill.empty` |
| loading | E3 | fixed | As E2 |
| error | E3 | fixed | As E2; the place of the text of a move by the table of names in "How an item reads" |
| populated | E3 | fixed | "How an item reads", "Skill group" |
| partial | E3 | dismissed | A group and a skill have one field each, and it is required, so neither can be half filled. A group without a skill is complete; what it shows is the state "empty" |
| overflow | E3 | fixed | "Narrow windows and long texts", rows "A skill" and "A name of 200 characters" |
| zero-one-many | E3 | fixed | The move buttons of Phase 4 per list; "An empty group or own section" for the last skill; the plural forms of `count.skills` |
| empty | E4 | fixed | "How an item reads", "An empty group or own section"; `ownSections.empty`, `ownItem.empty` |
| loading | E4 | fixed | As E2 |
| error | E4 | fixed | As E3 |
| populated | E4 | fixed | "How an item reads", "Own section" |
| partial | E4 | fixed | "How an item reads", its first sentence: an item may have a title only |
| overflow | E4 | fixed | "Narrow windows and long texts", row "A name of 200 characters" |
| zero-one-many | E4 | fixed | As E3, with `count.items` |
| empty | E5 | fixed | "Fields, hints, bounds and errors, per kind", column "Empty"; the sentence on "Save" in "New at a Glance" |
| loading | E5 | fixed | "Saving a form" of Phase 4 |
| error | E5 | fixed | The same table, column "Other errors"; "Refusals"; the refusals of Phase 4 |
| partial | E5 | fixed | The same table: "allowed" in the column "Empty"; "Dates that may be missing" |
| long-text | E5 | fixed | "Width" in "The Forms of the New Kinds"; "Narrow windows and long texts" |
| empty | E6 | fixed | "Dates that may be missing", first row of the table |
| loading | E6 | fixed | "Saving a form" of Phase 4: the fields stay editable |
| error | E6 | fixed | The same table, second row; the sentences on a month without a year and on a year that is none |
| partial | E6 | fixed | The same table, its last two rows: `fieldError.endForBox`, `fieldError.startForBox`; `fieldError.yearMissing` |
| long-text | E6 | fixed | The error line of a date is as wide as the form ("An open form" of Phase 4) |
| loading | E7 | fixed | "Saving a form" of Phase 4: the fields stay editable |
| error | E7 | fixed | "The level of a language", `fieldError.levelRequired` |
| long-text | E7 | fixed | "Narrow windows and long texts", row "The select of the level" |
| loading | E8 | fixed | "Adding skills one after another", second step |
| error | E8 | fixed | "Saving a form" of Phase 4: the form stays, "Save" is the retry |
| long-text | E8 | fixed | The label is a fixed text that fits one line in both languages |
| loading | E9 | fixed | "The delete question" of Phase 4: `form.deleting`, the red button waits |
| error | E9 | fixed | The rows of a delete in the refusals of Phase 4; "Deletions": no refusal for a last child |
| long-text | E9 | fixed | "Narrow windows and long texts", row "A name of 200 characters" |
| overflow | E10 | fixed | The document page of Phase 2: the column of 560 px wraps and scrolls with the page |
| long-text | E10 | fixed | The same: nothing is cut |

---

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|----------|-------------|-------------|
| none | none | not applicable — no component registry is initialized or used, and no third-party block enters this phase |

This phase adds no package. The editor of Phase 4 is used as it is.

---

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS
- [x] Dimension 7 Inventory Provenance: PASS

**Approval:** approved 2027-01-01, after one round of corrections. Changed 2027-01-02 after the review of the screens: the
size of a section heading, see "Typography"
