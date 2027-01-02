---
phase: "6"
slug: "resume-selection"
status: approved
reviewed_at: "2027-01-02"
shadcn_initialized: false
preset: none
created: "2027-01-02"
---

# Phase 6 — UI Design Contract

> Visual and interaction contract for the frontend work of Phase 6: the page `/resumes` with the list of resumes, the
> page `/resumes/{id}` where a user ticks and orders what one resume shows and sees its content, the header link, the
> page after sign-in, one sentence in the delete question of the library, and the privacy policy that names resumes.
> The look is a placeholder until the owner gives a product design.
>
> **This contract is an addition to `02-UI-SPEC.md`, `04-UI-SPEC.md` and `05-UI-SPEC.md` (all approved).** What they
> fix holds without a change and is not written again. Written out here is only what is new or different. Where they
> differ, this one holds, and the difference is a row of "Changes to the earlier contracts".

Source keys: **CONTEXT** = a locked decision of `.planning/phases/06-resume-selection/06-CONTEXT.md`; **P1** to **P5** =
fixed by the contract of that phase; **code** = a value that exists in `src/frontend/user-app/src` today; **default** =
chosen by this contract with the safest value, inside the plan's discretion. The owner answered no question in this run.
What Phase 5 shows was not built yet when this was written: it is taken from `05-UI-SPEC.md`.

Words used in this contract, not on the screens:

| Word | Meaning |
|------|---------|
| composer | The page `/resumes/{id}` |
| choice | One library item in the composer: a checkbox with its text and its place for actions |
| shown | In the content: ticked, and everything above it is ticked. A job, a skill group and an own section also need a shown child |
| head | Name, location and contacts |
| section | A fixed kind of the library (summaries to certifications), or **one** own section of the user. In the library all own sections stand under one heading; in a resume each is a section of its own (CONTEXT) |
| list | The items of one kind under one parent, or the sections |
| bar | The line that stays at the top of the window in the composer |

---

## New at a Glance

| New | Where it is fixed |
|-----|-------------------|
| The list of resumes, its empty state, and the state with an empty library | "The list of resumes" |
| The composer: choices and content, beside each other from 960 px and one under the other below it | "The composer" |
| The bar: saving, saved, not saved with "Try again"; the links to the sections and to the content | "The bar" |
| What a choice shows per kind, and how its checkbox and its buttons are named | "The choices" |
| One place beside each choice that holds the mark "New", the move buttons or the sentence "Not shown", and keeps its room when it is empty | "The place for actions" |
| The first tick of a parent, a tick under a parent that is not ticked, taking a parent out | "A tick" |
| "Leave out", "Leave out all new items" | "New items" |
| Moves that pass what is not shown, and that do not wait for each other | "A move" |
| The content, and the place Phase 7 takes over | "The content, and the seam for Phase 7" |
| Changes that are saved without a button: a failure, a `404`, a `409`, a `429`, a deleted resume, another tab | "Saving without a button" |
| What a screen reader is told, and what it is not told | "What is announced" |
| 71 new texts, 2 changed texts | "Copywriting Contract" |

Taken from the earlier contracts as they are. A plan reads these sections there:

| Rule | Section |
|------|---------|
| The card, the action row, the two columns of an item from 960 px (list of resumes only) | `04`, "Layout and Visual Hierarchy" |
| The frame of a form, its buttons, its message; submit, checks, waiting, a failed request | `04`, "An open form", "Saving a form" |
| The delete question, and the order of its parts | `04`, "The delete question" |
| One open form or question, and a changed form that holds other presses and links (list of resumes only) | `04`, "One thing is open at a time", "Leaving the page with unsaved text". The guard holds a move to another path only: `05` |
| Two tabs change one name: the saved text and the two choices | `04`, "A change that is refused because the library moved on", rows for an edit `409` and a delete |
| The load block, a failed load with "Try again", saved but not read again | `04`, "The states of the page" |
| Another account, a session that ended, a page the browser kept | `04`, "The page and the library", "When the session ends with a form open" |
| The links to the sections: element, look, press, focus, history, an address with a section | `05`, "The links to the sections" |
| The lines of each kind in the content | `04`, rows "Contact" and "Dates of a role"; `05`, "How an item reads" |
| Long texts: they wrap, may break anywhere and are never cut, but for the beginning of a text in a choice and in a name (see the changes); `dir="auto"` | `04`, "Long texts and narrow windows" |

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
image, no dialog, no menu, no tab, no folded part, no drag and drop, no animation, no smooth scrolling.

---

## Component Inventory

Enumerated by `ls src/shared/ui/*.tsx | grep -v '\.test\.tsx$' | wc -l` (run in `src/frontend/user-app`) — 13 components — user-app `src/shared/ui`@543d209 (the app's own module at that commit; it is not an installed package and has no package version) — 2027-01-02.
Mismatch: `grep -c '^export {' src/shared/ui/index.ts` reported 12, filesystem has 13.

The thirteenth file, `field-frame.tsx`, is an inner part of the fields and is not exported. This list is non-exhaustive:
it is what exists today, not a closed allowlist.

| Component | Import path | Notes for this phase |
|-----------|-------------|----------------------|
| `PageTitle` | `@/shared/ui` | `list.title`; in the composer the name of the resume |
| `PrimaryButton` | `@/shared/ui` | "Create the resume", "Save" of a rename, "Try again" in a load block and in the bar |
| `Button` | `@/shared/ui` | `tonal`: "New resume", "Cancel", "Keep it", the two choices of a conflict. `outlined` with `size="compact"`: "Rename", "Delete", "Move up", "Move down", "Leave out", "Leave out all new items", "Go to the first new item", "Got it". `danger`: "Delete the resume" |
| `TextField` | `@/shared/ui` | The name of a resume, the one field of this phase |
| `CheckboxField` | `@/shared/ui` | A choice. Its label takes several lines, and it needs a description from outside (the mark "New", the sentence "Not shown"), which the part does not join today: it sets `aria-describedby` itself. Extend it or write the row of a choice beside it; the look (16 px box, 8 px gap, the box at the first line) stays the same |
| `FormMessage` | `@/shared/ui` | The message of each form, question and load block. **Not the bar**: its `status` element would be read after every tick |
| `TextLink`, `textLinkClassName` | `@/shared/ui` | Links in the content, with `newTab`; the look for every link inside the app |
| `ScreenReaderText` | `@/shared/ui` | The announcement region |
| `SelectField`, `NarrowTextField`, `PasswordField`, `FieldErrorLine` | `@/shared/ui` | Not used directly |

From other shared modules: `FormattedText` of `@/shared/formatted-text` for the content, the form hooks of
`@/shared/forms`. Used again after their move to `src/shared` (CONTEXT): the announcement region, the load block, the
action row, the texts of dates, contact kinds and levels, the safe link.

New parts of the feature `resumes`; names and props are the plan's choice: the row of a choice, the bar, the block of a
section, the content. The content gets a `ResolvedResume` and nothing else.

---

## Spacing Scale

Declared values, the set of Phase 4, all multiples of 4. The table lists only the uses this phase adds.

| Token | Value | New usage in this phase | Source |
|-------|-------|-------------------------|--------|
| xs | 4px | One choice to the next; the first line of a choice to its second; the heading of a section in the content to its hairline | default |
| sm | 8px | Box to text of a choice; one button to the next in the place for actions; below 600 px the text of a choice to this place; padding above and below the line of the bar; the name of a resume to its date; side padding of the mark "New"; the line on new items to its buttons | P2, P4 |
| md | 16px | The sentence of the composer to its two links, these to the bar, the bar to the columns; a heading to its card; card padding; the text of a choice to the place for actions beside it; the hairline between two jobs or two skill groups to what is above and under it; one link of the bar to the next; the sentence of the list page to "New resume", and this to the list | P4, default |
| lg | 24px | The choices to the content beside them; the indent of a child under its parent from a window width of 600 px; one section of the content to the next; one resume to the hairline of the next | P4, default |
| xl | 32px | One section of the choices to the next; the section links to the first section | default |
| 2xl | 48px | Below 960 px: the end of the choices to the heading of the content | P4 |
| 3xl | 64px | Not used in this phase | — |

Exceptions: none. Below 600 px the indent of a child is 16 px, so that three levels fit 320 px.

Sizes that are not spacing steps. Existing: the 1120 px page box, 560 px for a text, 400 px for a form, the 16 px box of
a checkbox, the 36 px and 40 px controls, the 6 px radius, the 8 px dot, the breakpoint 960 px, the 320 px action column
(list of resumes only). New: a place for actions of 176 px width and at least 40 px height; a breakpoint at 600 px for
that place; two columns of 11 to 9.

---

## Typography

Three sizes and two weights, unchanged since Phase 1. No new size and no new weight.

| Role | Size | Weight | Line Height | Color | Used for in this phase | Source |
|------|------|--------|-------------|-------|------------------------|--------|
| Display | 32px | 700 | 1.25 | `--bright` | The title of each page, also a resume name of 200 characters | P1 |
| Heading | 15px | 700 | 1.55 | `--bright` | "Choose items" and "Content" (`h2`); a section of the choices (`h3`); in the content the name of the person (`h3`), a section (`h4`), an item with a name line (`h5`), a role (`h6`); the company of a job and the name of a skill group in the choices (no heading, bold text of the label); the title line of a form | P4, default |
| Body | 15px | 400 | 1.55 | `--text` | The first line of every other choice, sentences, the line of the bar, the content. In `--blue`: every link, the name of a resume in the list included | P4 |
| Label | 13px | 400 | 1.55 | `--muted` | The second and third line of a choice, the date of a resume, the sentence "Not shown", the kind of a contact. In `--on-chip`: the mark "New" | P4, default |

Sizes: 13, 15, 32. Weights: 400, 700. Underline keeps its one meaning, a link. Bold words of a formatted text are bold in
the content and plain in a choice.

---

## Color

| Role | Value | Usage | Source |
|------|-------|-------|--------|
| Dominant (60%) | `--bg` `#f5f6f8` | The page background, and the bar, which covers what passes under it | P1, default |
| Secondary (30%) | `--surface` `#ffffff` | Header, cards, inputs, compact outlined buttons, the card of the content. Card border, hairlines, the lower edge of the bar: `--line` `#e1e4e9`. Tonal buttons and the mark "New": `--chip` `#d3ddec` with `--on-chip` `#142a45` | P4, default |
| Accent (10%) | `--blue` `#0b62c4` (hover `--blue-hover` `#0954a8`, text on it `--on-blue` `#ffffff`) | The five reserved uses below | P2 |
| Destructive | `--red` `#c0303d` (hover `--red-hover` `#a82834`, text on it `--on-red` `#ffffff`) | The one button that confirms the delete of a resume | P4 |

Accent reserved for the same five things as in Phases 4 and 5: the one filled button of the page ("Create the resume",
"Save" or "Try again"); the focus ring; the border of a field or a compact outlined button under the pointer; a text
link; the fill of a ticked checkbox. In the composer the ticked boxes are the blue that the eye finds first: they say
what the resume shows.

Status dots of Phase 2, in the bar: `--muted` while something is being saved, `--green` `#18763a` when all is saved,
`--red` when the last changes are not saved. The text says the same; the dot is hidden from assistive technology.

Every pair of colors exists in an earlier contract: `--on-chip` on `--chip` 10.59:1, `--muted` on `--surface` 6.66:1,
`--text` on `--bg` 13.55:1, `--blue` on `--surface` 5.90:1 and on `--bg` 5.46:1 (calculated there).

---

## The List of Resumes

`/resumes`, for a signed-in user. Title first, then the one tonal button, then the card. At rest the page has no filled
button. The focal point is the title, then the names of the resumes as links.

```
Your resumes                                                             h1
Your experience stays whole in your library. A resume is a selection ...  15/400, max 560px
                                                                         (16px)
( New resume )                                                           tonal; its form takes its place
                                                                         (16px)
+----------------------------------------------------------------------+ one card, the newest first
| Backend roles                                  [ Rename ] [ Delete ]  | name: text link to the composer
| Made on January 2, 2027, 14:05                                        | 13/400 --muted
| -------------------------------------------------------------------- | hairline, 24px above and below
| Team lead, Spain                               [ Rename ] [ Delete ]  |
| Made on December 28, 2026, 09:12                                      |
+----------------------------------------------------------------------+
```

| Point | Contract | Source |
|-------|----------|--------|
| Order | The newest first, as the server answers. No move buttons, no search, no paging: at most 200 | CONTEXT |
| The name | A text link to `/resumes/{id}`, 15/400. It is the one way in; there is no "Open" | default |
| The date | Day, month, year and time in the time zone of the browser. Names may repeat (CONTEXT), and the time tells two resumes of one day apart. Months come from the translation files (P4) | default |
| "New resume" | Above the list, because the new one will stand at its top. The press opens the form in its place, in a card: one field `field.name` with `hint.name`, "Create the resume", "Cancel" | CONTEXT, default |
| Saved | The app moves to the composer of the new resume; focus is on its title. Nothing is announced: the title says it | CONTEXT, default |
| "Rename" | The form "Rename resume" takes the place of the name, the date and the buttons: the same field, "Save", "Cancel" | CONTEXT |
| "Delete" | The question of Phase 4 in place, with `delete.question`: it names the resume and its date, and says that the library stays | CONTEXT |
| Names of the buttons | "Rename Backend roles", "Delete Backend roles", each described by the line with the date | P4, default |
| Checks of the name | Empty or blanks only: `fieldError.nameRequired`. Longer than 200: `library:fieldError.tooLong`. A character that cannot be stored: `library:fieldError.character` | CONTEXT, P4 |
| No room | 200 resumes exist: the form shows `problem.full` as an `alert` and keeps the name | CONTEXT |
| A rename meets another rename (`409`) | The conflict of Phase 4 with its texts; the block "Saved now" shows the stored name | CONTEXT |
| A rename of a deleted resume (`404`) | After the account was checked (P4): `problem.goneName`. "Save" is unavailable, "Cancel" reads the list again | P4, default |
| A delete that is refused | `409`: `library:conflict.deleteChanged`. `404`: it counts as done (P4) | P4 |
| A `404` to "Create the resume" | The list belongs to another account now: the rule of Phase 4 for an add with no parent | P4 |
| `list.unsaved`, `list.dropped` | One of them stands under the date, as an `alert` when it comes: the first while the app holds changes of this resume that may not be saved, the second after changes that were refused. See "Leaving the composer" | default |
| When the list is asked | Each time the page opens, and after each change. Not when the browser shows the tab again (P4) | P4 |

States:

| State | Under the sentence | Source |
|-------|--------------------|--------|
| Loading, failed | The load block of Phase 4 with `list.loading`. "New resume" is not there yet | P4 |
| A change is saved, but the list was not read again | The same block with `list.savedNotShown` | P4 |
| No resume, and the library has an item | `list.empty` takes the place of the card, above "New resume", 16 px apart | CONTEXT, default |
| No resume, and the library has no item | `list.emptyLibrary`, then the link "Go to your library" to `/library`, then "New resume", 16 px apart each. A name alone counts as an empty library: a resume needs something to tick. "New resume" stays, nothing is forbidden | CONTEXT, default |
| How the page knows | It asks for the library only when it has no resume to show. The load block waits for both answers. When only the library fails, `list.empty` shows and no failure is said | default |

---

## The Composer

The eye takes the page in this order: the title (focal point, the largest and darkest element); the ticked boxes, which
are blue; the card of the content; then the quiet outlined buttons. There is no filled button but "Try again" after a
failure.

From a window width of 960 px:

```
Backend roles                                                            h1, the name of the resume
Tick what this resume shows. Each tick and each move is saved at once.   15/400
Back to your resumes   Edit your library                                 text links
==========================================================================  the bar, stays at the top of the window
● All changes are saved.                                To the sections
==========================================================================
Choose items                                 h2  | Content                          h2
3 items are new since this resume was made. ...  | +----------------------------------+ stays in the window
[ Go to the first new item ] [ Leave out all ... | | Ana Pérez                        | and scrolls in itself
Name and contacts  Summaries  Work experience .. | | Lisbon                           |
                                          (32px) | | E-mail  ana@example.com          |
Name and contacts                            h3  | |                                  |
+---------------------------------------------+  | | Work experience                  |
| Ana Pérez, Lisbon     always at the top      |  | | -------------------------------- |
| [x] E-mail                [Move up][Move down]  | | Acme Corp                        |
|     ana@example.com                          |  | |   Senior engineer                |
| [ ] Phone                                    |  | |   March 2021 – present           |
|     +351 ...                                 |  | |   • Cut the build time by half   |
+---------------------------------------------+  | |                                  |
Work experience             [Move up][Move down] | | Skills                           |
+---------------------------------------------+  | | ...                              |
| [x] Acme Corp             [Move up][Move down]  | +----------------------------------+
|     A maker of everything                    |
|     [x] Senior engineer                      |   one shown role: no move buttons
|         March 2021 – present, Lisbon         |
|         [x] Cut the build time by half with  |
|             new tests     [Move up][Move down]
|         [ ] Led a team of four   New [Leave out]
| ------------------------------------------- |   hairline between two jobs
| [ ] Globex                                   |
|     [x] Engineer          Not shown: tick its job too.
+---------------------------------------------+
```

Below 960 px, one column: title, sentence, links, bar, the choices, and 48 px under them the content.

| Part | Contract | Source |
|------|----------|--------|
| Title | The name of the resume. Until it is known `composer.title`; after a move from the list the name is known at once. It is renamed in the list; the link `composer.toList` leads there | CONTEXT, default |
| Columns | Inside the 1120 px page box: choices and content 11 to 9, 24 px apart (603 and 493 px in a wide window, 488 and 400 px at 960 px, calculated and rounded). Each a region named by its `h2` | CONTEXT, default |
| What scrolls | The choices scroll with the page. From 960 px the content stands still beside them, 16 px under the bar, at most as high as the window leaves, and scrolls in itself when it is longer. That area can take focus (`tabIndex={0}`) and is named "Content", so the arrow keys scroll it. Below 960 px nothing scrolls in itself | default |
| What stays in view | The bar at every width; from 960 px the content too | CONTEXT |
| Nothing is folded, nothing is left to be loaded later | All choices are in the document, also 2,000 of them, so the search of the browser, the headings of a screen reader and the section links reach every one. A way of drawing that breaks one of these three is not allowed | CONTEXT, default |
| At the end of the choices | `choices.fromLibrary` and the link "Edit your library" | CONTEXT, default |

States of the page. The title is there in each of them; but for the last one, so are the sentence and the two links:

| State | Under the links | Source |
|-------|-----------------|--------|
| Loading, failed | The load block of Phase 4 with `composer.loading`: one wait for the session, the library and the resume. A failure of any of them shows its shared text and "Try again", which asks for what failed. No bar, no heading, no choice | P4, default |
| The library has no item to tick | The bar. Under "Choose items" `choices.emptyLibrary` and the link "Edit your library"; no line on new items, no section links, no section. Under "Content" the head and `content.nothing` | default |
| Nothing is shown: nothing is ticked, as in every new resume, or each ticked item waits for one that is not ticked | The choices. Under "Content" the head and `content.nothing`, which is true in both cases | CONTEXT, default |
| Something is shown | The drawing above | CONTEXT |
| The resume does not exist | See "Saving without a button" | CONTEXT |

### The bar

One strip in the page box, `--bg`, 1 px `--line` under it, `position: sticky` at the top of the window for as long as
choices or content are in view. On the left the saving line; on the right the links `bar.toSections` and, below 960 px
only, `bar.toContent`. They wrap under the line when the row is too narrow, as at 320 px.

| State | Dot and text | Button |
|-------|--------------|--------|
| At rest, also before the first change | Green, `save.saved` | none |
| A change is sent or waits | Muted, `library:form.saving` ("Saving…") | none; while "Try again" runs that button stays and waits |
| A change failed | Red, `save.failed`, then the sentence of the reason. The trace id line under it (P2: under a request text only) | "Try again", under the text |
| After a `404` or a `409` | Red, `save.changedElsewhere` | `save.close` ("Got it"), a compact outlined button under the text: it puts the bar at rest, so a long text does not stay on a phone |

- The line says "saved" only when nothing is sent and nothing waits. No delay is added to make "Saving…" visible.
- "To the sections" leads to the heading "Choose items": under it stand the line on new items and the section links. "To
  the content" leads to the heading "Content". So below 960 px the bar is the link to the content at the top and the way
  back (CONTEXT). Both are links like the section links of Phase 5, with the addresses `#choices` and `#content`, and
  put focus on the heading.
- **The bar never covers what has focus or what a link leads to.** The page keeps the height of the bar plus 16 px free
  at its top for every scrolling of the browser, such as by `scroll-padding-top`, which follows the height of the bar.
- **The bar does not push the rows, unless it would cover what has focus.** When its text gets longer or shorter, the page
  is scrolled by the difference in the same step, so the choice under the pointer stays there (the rule of Phase 4 for
  what comes above an open form). When the control with focus would then lie under the bar, the page is scrolled by the
  least that frees it, with the 16 px. This second rule wins over the first. The browser's own keeping of the scroll position
  is off on this page, so that only one of the two moves it.
- It is never higher than half the window. A longer text then scrolls inside the bar; that happens only after a failure,
  in a very low window or with enlarged text.

### How a user finds a section or an item

| Way | Contract | Source |
|-----|----------|--------|
| Links to the sections | The navigation of Phase 5, named `choices.sections`, under the line on new items. It names every section that stands in the choices, in the order of the resume, the head first. The own sections are in it by their titles: here each is a section like the others. A press, the focus, the 16 px, the history and an address with a section follow Phase 5 | CONTEXT (discretion), default |
| Addresses | `contacts`, `summaries`, `experience`, `education`, `skills`, `languages`, `projects`, `certifications`, as in the library; an own section `section-` and its id | default |
| "To the sections" in the bar | From anywhere in 2,000 items one press leads back to these links | default |
| "Go to the first new item" | Puts focus on the checkbox of the first new item in the order of the page | default |
| Headings | `h3` per section, for a screen reader | P4 |

---

## The Choices

### The blocks

| Block | Contract | Source |
|-------|----------|--------|
| The head | Always first, with no move buttons of its own: the heading `head.heading`, `head.text`, in the card the name and the location as plain text with no checkbox, then the contacts as choices. No name in the library: `head.noName` in their place | CONTEXT |
| A fixed section | The heading of the library (`library:summaries.heading` to `library:certifications.heading`), 16 px under it one card with its choices | CONTEXT |
| An own section | Its checkbox stands in the heading row and its label is the title, which is the `h3`; the card holds its items. No card when it has none. The heading row has one place for actions, as every choice: the mark "New", the move buttons of the section, or the sentence "Not shown". The words "Your own sections" are not in the composer | default |
| Order | The order of the resume. A fixed section that has no item in the library is left out, and comes when it gets one. An own section with nothing in it stays: it is an item itself. A tick never changes an order, so nothing jumps when the user ticks | CONTEXT, default |
| Move buttons of a section | In the heading row, at the right edge, over the place for actions of the choices. They show while the section is shown and at least two sections are | CONTEXT, default |
| Children | A `ul` inside the `li` of its parent, named by the parent, indented by one step. Every list keeps its list role | CONTEXT, default |
| Hairline | Between two jobs and between two skill groups. Other choices are 4 px apart | default |

### What a choice shows

The label is the text of the item. It is plain: bold words and links are not drawn in it, because a link inside a label
is two controls in one. The whole label ticks the box. A part that is not filled is left out. Nothing is cut; only
"beginning" is a short form on purpose.

**The beginning of a text** is its first 60 characters, cut at the last space before the end, with "…" after it. A text of
60 characters or fewer is whole.

| Kind | First line | Under it, 13/400 `--muted`, parts of one line joined by ", " | Short name, for its buttons and for what is announced |
|------|------------|--------------------------------------------------------------|--------------------------------------------------------|
| Contact | The value: address, number or link | Above it the kind, for "Other" the user's own label | Kind and value: "E-mail ana@example.com" |
| Summary | The text in full | Above it the label, when it has one | The label, else the beginning of the text |
| Job | The company, bold | The description. Without one: title and dates of its first role in the library | The company |
| Role | The title | Dates, location | The title |
| Bullet | The text in full | — | The beginning of the text |
| Education | The qualification | Institution, dates, location. Next line: the beginning of the details | The qualification |
| Skill group | The name, bold | — | The name |
| Skill | The name | — | The name |
| Language | The name | The level, in the words of the library | The name |
| Project | The name | Dates, link address. Next line: the beginning of the description | The name |
| Certification | The name | Issuer, "Issued …", "Valid until …", link address | The name |
| Own section | The title, bold, as the heading | — | The title |
| Item of an own section | The title | Organization or place, dates. Next line: the beginning of the description | The title |

So two items of one list differ in what stands beside their boxes unless they are the same in all of these parts. Two
that are the same, such as one skill entered twice, read the same here and in the library.

How names are built:

| Control | Its name | Its description |
|---------|----------|-----------------|
| Checkbox | Everything its label shows, in the order of the lines: "Senior engineer March 2021 – present, Lisbon" | "New", or the sentence "Not shown: …", when one stands beside it |
| "Move up", "Move down", "Leave out" | Its own text, then the short name: "Move up Senior engineer", "Leave out Led a team of four". The visible text comes first (P4) | — |
| Move buttons of a section | The same with its heading: "Move up Skills" | — |
| The list under a parent | The short name of the parent | — |

### The place for actions

Each choice has one place for what belongs to it. It always keeps its room, so **a tick moves nothing**: the next
checkbox is where it was, and a fast second press never lands on a button that just came.

| The choice is | The place holds | Source |
|---------------|-----------------|--------|
| Not ticked, and not new | Nothing | CONTEXT |
| New | The mark "New" and "Leave out" | CONTEXT |
| Shown, and its list has at least two shown items | "Move up" and "Move down" | CONTEXT, default |
| Shown, the only shown one of its list | Nothing | P4, default |
| Ticked, and not shown | One sentence from the table below. It has no move buttons: a move would change nothing that is seen | CONTEXT, default |

- From a window width of 600 px the place stands beside the text, at the right edge, 176 px wide, its top at the first
  line. Below 600 px it stands 8 px under the text. It is at least 40 px high in both: a button has 36 px, a sentence
  takes two lines of the Label role. So a skill takes 40 px, and about 71 px on a phone.
- The mark "New": `--chip`, `--on-chip`, 13/400, radius 6 px, 8 px side padding, one line. It is a text and no button.

The sentence beside a ticked item that is not shown says what to do:

| Why it is not shown | Key |
|---------------------|-----|
| The nearest item above it that is not ticked is its job, its role, its group, its own section | `notShown.job`, `notShown.role`, `notShown.group`, `notShown.section` |
| It is a job with no shown role, a group with no shown skill, an own section with no shown item | `notShown.needsRole`, `notShown.needsSkill`, `notShown.needsItem` |
| It is a group or an own section with nothing in it in the library | `notShown.empty` |

It is not an error: no red, no `alert`.

---

## Interaction Contract

### A tick

| Press | What happens at once, on both sides of the page | Source |
|-------|--------------------------------------------------|--------|
| Tick an item without children | It is ticked and stands in the content | CONTEXT |
| Tick a job, role, group or own section while the resume has **no word** on anything under it: nothing under it was ever ticked or left out | Everything under it is ticked with it. This is called the first tick | CONTEXT |
| Tick such an item while the resume has a word on at least one item under it, by a tick, by taking it out or by "Leave out" | Only its own box changes. What is ticked under it counts again, what was left out stays out, and what is new keeps its mark. With nothing shown under it, its sentence `notShown.needs…` comes | CONTEXT |
| Tick a child whose parent is not ticked | The parents are ticked too, and nothing else under them | CONTEXT |
| Take out an item without children | It leaves the content. Its box stays where it is in the choices | CONTEXT |
| Take out a parent | It leaves the content with everything under it. The ticks under it stay, each with its sentence `notShown.…` | CONTEXT |
| Take out the last shown child of a job, group or own section | The parent stays ticked, leaves the content and gets its sentence `notShown.needs…` | CONTEXT |

- No press asks a question and no box waits: every checkbox works while changes are sent (CONTEXT). A box is ticked or
  not; there is no third look for "some of them".
- Space ticks, as in every browser. Enter does nothing. Focus stays on the box.
- "Saved at once" has no undo until Phase 16. The way back is the same box, and taking a parent out loses no tick.

### New items

- Above the section links stands `new.count` with the number of new items, and under it "Go to the first new item" and
  "Leave out all new items". All three are there only when the resume has a new item when it is opened or read again.
- The mark leaves with a tick and with "Leave out" (CONTEXT). The number follows each of them.
- At zero the line says `new.none`, its buttons leave, and the line keeps the height it had until the page is opened
  again. So the last tick of a new item does not pull the page up.
- A new job with new roles and bullets counts each of them. "Leave out" at a parent leaves out the parent only; what is
  new under it keeps its mark. A tick of the parent takes everything under it only as a first tick, so not after one item
  under it was left out.
- "Leave out all new items" asks nothing: it deletes nothing, and each item can be ticked afterwards.
- In a new resume nothing is new: what the library holds already was there (CONTEXT).

### A move

| Point | Contract | Source |
|-------|----------|--------|
| A press | The item, with everything under it, goes past the next **shown** item of its list, and past those between that are not shown. So each press changes the content. A section goes past the next shown section | CONTEXT |
| Ends | "Move up" of the first shown item and "Move down" of the last one are unavailable (`aria-disabled="true"`) and keep their place | P4 |
| The mark "New" | A move leaves it at every item of the list (CONTEXT) | CONTEXT |
| While it is sent | The buttons keep working. The next press counts from what the page shows | CONTEXT |
| The window | The page is scrolled so that the pressed button stays where it was in the window, as far as the page can scroll. So it can be pressed again without looking for it, also when a section of 200 items went past | default |
| Focus | It stays on the pressed button, also when that one has become unavailable because the item reached the end. So one more press does nothing and never moves the item back | CONTEXT, P4 |
| A key that is held down | Counts once. Otherwise a held Enter would send a row of orders and run to the end of the list | default |

### The content, and the seam for Phase 7

| Point | Contract | Source |
|-------|----------|--------|
| What it is | The content as headings, lists and texts of the page, in one card, `--surface`, 16 px padding. No paper, no page edge, no page number, no print font: it must not look like the file | CONTEXT |
| What it gets | A `ResolvedResume` and nothing else | CONTEXT |
| The head | The name (`h3`), the location, the contacts: each one line, kind and value. No name: `head.noName` | CONTEXT |
| A section | `h4` with a hairline under it: the heading of the library, for an own section its title. Level words, months and "present" are those of the screens; what a resume prints is settled later (CONTEXT) | P5, CONTEXT |
| An item | The lines of its kind from "How an item reads" of `05-UI-SPEC.md` and the layout of `04-UI-SPEC.md`, without an action row. Its headings have the levels given here, not those there: name line `h5`, role `h6`. Skills are a list with discs. A summary has no label: it is private | P4, P5 |
| Links | In a new tab, after the check of the scheme (P4) | P4 |
| Nothing shown | Under the head `content.nothing` | default |
| After a press | It changes in the same step as the choices, before the request is sent | CONTEXT |
| In sight | From 960 px, when the area scrolls in itself, it is scrolled by the least that shows the first place where the new value differs from the one before. Only this area scrolls, never the page, with no animation. The part finds the place by comparing the two values, so it needs no word about the press | default |

**The seam for Phase 7** is the region "Content" with its heading, its place in the grid and its size rules. The composer
gives this place one `ResolvedResume` per change and knows nothing else about it: no choice, no bar and no focus rule
reads what is drawn inside. Phase 7 puts the rendered page there, or beside the text view in the same region. Three
things are promised to it: the value comes once per change, from one place; the region can be as high as the window; the
text view needs nothing of Phase 7, so it can stay for a browser that cannot build the page and for a screen reader.

### Saving without a button

| Situation | What the user sees | Source |
|-----------|--------------------|--------|
| A press | The new state at once; the bar says "Saving…" until the last answer is there | CONTEXT |
| An answer comes while newer changes wait | The page keeps showing them on top of it. An older answer changes nothing | CONTEXT |
| A change **fails**: no connection, no answer in time, an answer that cannot be read, a refused one with no known code | The change and everything that waited behind it go back in one step. The bar shows `save.failed`, the shared text of the kind, the trace id line when there is one, and "Try again". After an answer that cannot be read the shared text is left out: it tells the user to reload the page, and a reload would lose the changes. **The text says "may"**, because after no answer in time the server may have stored the change. Sending it a second time does no harm: a tick says which items are in or out, and an order names the whole list | CONTEXT, P1, default |
| **`429`** | The same with `account:problem.rateLimited` as the reason and no trace id line. Nothing is sent again by itself | CONTEXT, P2 |
| "Try again" | The changes come back on the page and are sent in their order; the bar says "Saving…", and the button stays and waits (`aria-disabled`). Saved: the button leaves. Failed again: as above, with a new `alert` | CONTEXT |
| A new tick or move while "Try again" is offered | The new press counts from what the page shows. The changes that failed come back on the page with it and are sent before it, and `announce.sentAgain` says so. For an item that the new press names, and for a list that it orders, only the new one counts: the failed one for it is dropped. A press that ticks a child names the items above it too, so a failed removal of its parent does not come back. Everything else that was pressed is kept | default |
| A new tick or move while the read after a `404` or `409` has failed | The box shows the press at once and the page is read again first. Then the press is applied to what came and is sent; when its item is gone, the press is dropped and `save.changedElsewhere` stays. The changes that got the `404` or `409` are not sent again. When the read fails again, the new press waits with it under "Try again" | default |
| **`404` or `409`** to a change: an item was deleted, a list has other items now, or the resume is gone | The bar keeps "Saving…" while the session, the library and the resume are asked again (P4: another account drops the page). Then, in one step, the page shows what is stored and the bar shows `save.changedElsewhere`. The change and everything behind it are gone: no "Try again" | CONTEXT |
| The read after it fails | The last changes go back; the bar shows `save.failed` with the reason of the read. "Try again" reads again and sends nothing that was refused; when it went well: `save.changedElsewhere` | default |
| The text leaves | With the next change. A failure also leaves when "Try again" went well, `save.changedElsewhere` also with "Got it". Never by time | P4, default |
| One press was cut into several requests, and a later one fails | What was stored stays, and the page shows it. "Try again" sends the rest | CONTEXT, default |
| The session ended | As in Phase 4: the sign-in page, and back to this resume afterwards, without the section. What was not saved is lost | P4, CONTEXT |
| "Sign out" | Never held (P2). What was not saved is lost | P2 |

**The resume does not exist.** It was deleted in another tab, the address is wrong, or it is the resume of another
account: all three look the same, so nothing is told about other accounts. The page drops choices, content and bar, and
shows the title `gone.title`, `gone.text` and the link `composer.toList`. Focus goes to the title. Changes that waited
are dropped, and nothing asks before the tab closes. It comes on the first load, when the page is read again, and after
a change that got a `404`.

**Another tab or device.** The page reads the library and the resume again when it opens and when the browser shows the
tab again, after the session (CONTEXT, P4). The answer replaces what is shown in one step, with the waiting changes on
top of it. The choice at the top of the window stays where it is. Ticks that another tab made come with the next answer
too. Nothing visible is said: the boxes show it. When this read fails, the page stays as it is and says nothing.

### Leaving the composer

- No link and no Back is held: there is no typed text, and the sending goes on (CONTEXT).
- Reload, closing the tab and another site bring the question of the browser while a change is being sent, waits, or was
  not saved and can be tried again. This holds on every page of the app, for as long as the app holds such a change.
- A change that fails after the user left: the list of resumes shows `list.unsaved` at that resume. The composer, when
  it is opened again, shows the stored state and the failure in the bar with "Try again". No other page says it.
- A change that got a `404` or a `409` after the user left: the list shows `list.dropped` at that resume, and the composer,
  when it is opened again, `save.changedElsewhere` in the bar. "Got it" or the next change there ends both. When the
  resume itself is gone, it is not in the list, and nothing more is said.
- A delete of a resume in the list that went well, or that got a `404`, drops every change the app still holds for it, so
  nothing asks before the tab closes. After a refused or failed delete they stay.

### Where focus goes

"Where focus goes" of `04-UI-SPEC.md` holds for the forms and questions of the list, with these rows:

| After | Focus is on | Source |
|-------|-------------|--------|
| A page is reached by a link or a move of the app; "Try again" of a load block went well | The page title; with a section in the address its heading (P5) | P2, P5 |
| "New resume", saved | The title of the composer | CONTEXT |
| "New resume", cancelled | "New resume" | P4 |
| Rename saved or cancelled | "Rename" of that resume | P4 |
| Delete, done | The page title: the list has no other heading | P4 |
| A tick | The same checkbox | default |
| "Leave out" | The checkbox of that item: the button leaves. A screen reader says the item and "not checked", which is the answer | default |
| "Leave out all new items" | The heading "Choose items" | default |
| "Go to the first new item" | Its checkbox | default |
| A move | The pressed button, also at the end of the list (P4) | CONTEXT, P4 |
| A change failed and went back | Where it was. A move button that is not there any more: the checkbox of the item | default |
| A button of the bar leaves: "Try again" saved, or ended in a `404` or `409`; "Got it" pressed | The link "To the sections" beside it, when focus was still on the button: it is in the bar, so the page does not scroll | default |
| A section link, "To the sections", "To the content" | The heading | P5 |
| A read brought another state and the control with focus is gone | The checkbox of the item; when that is gone too, the heading of its section, else "Choose items" | P4, default |
| The resume does not exist | The page title | default |

Tab order is the reading order: title links, the bar, the line on new items, the section links, then per choice its
checkbox and its buttons, a parent before its children, and last the content. Keyboard use is proved by tests in a
browser: create a resume, tick a job, take out one bullet, move a role and a section, try again after a failure.

### What is announced

Two places speak in the composer, and no other: the announcement region of Phase 4 after the title (one hidden
`status`), and the `alert` of the bar. The saving line at rest and while it saves is plain text and **no live region**.
The content is no live region.

| Event | What is said | By |
|-------|--------------|----|
| A tick that changed only its own item | Nothing more: the browser says "checked" or "not checked" | the checkbox |
| The first tick of a parent took others with it | `announce.alsoTicked` with the short name of the parent and the number | region |
| A tick also ticked its parents | `announce.parentsTicked` with their short names | region |
| A ticked item is not shown | Its sentence `notShown.…` | region |
| A parent was taken out and left ticked items under it | `announce.notShownNow` with the short name of the parent and the number | region |
| The last shown child was taken out | `announce.parentNotShown` with the short name of the parent | region |
| "Leave out" | Nothing more | focus on the checkbox |
| "Leave out all new items" | `announce.leftOut` with the number | region |
| A move | `library:announce.moved` with the short name, the place and the number, both counted among the **shown** items | region |
| "Saving…", "All changes are saved." | Nothing | — |
| A change failed, `404`, `409`, `429` | The text of the bar, once for all changes that went back | `alert`, a new element each time |
| "Try again" went well | `save.saved` | region |
| A new press took the changes that had failed with it | `announce.sentAgain` | region |
| A read or an answer brought something the page did not show: from another tab or device, an edit in the library, or an own change that was stored without an answer | `announce.elsewhere`, once per answer | region |
| The resume does not exist | Its title | focus |
| Opening the composer | Its title | focus |

**Quick ticking does not flood the reader.** A tick that changes only its own item has
no text here at all. The other texts go into the region half a second after the last press. A new press empties the
region and starts the half second again; a text that still waits stays and is joined with the next one, at most the last
three. A new press on the same item, or a move of the same list, replaces the waiting text of the press before it, so no
text tells what is not true any more. A press that does nothing, such as on an
unavailable button, leaves the region and the waiting texts alone. A failure drops them: its `alert` does not wait and
says what holds now.

### Narrow windows and long texts

| What | Contract at 320 px, in both languages, with no sideways scroll | Source |
|------|-----------------------------------------------------------------|--------|
| The header | Four items wrap into two rows beside the language select (P2 lets them wrap) | P2, default |
| The bar | The saving line, and the two links under it. After a failure the text, the trace id line and "Try again" under one another; after a `404` or a `409` the text and "Got it" | default |
| A choice | A bullet under a role under a job has 182 px for its text and its buttons (calculated); "Move up" and "Move down" fit one row there. The test at 320 px proves it | default |
| A section heading | Its move buttons wrap under it. Their room is kept, as at a choice | default |
| The section links | Wrap, as in Phase 5. With many own sections this block is long; a known limit | P5 |
| A resume name or a company of 200 characters with no space | Breaks anywhere, in the title, in the list, in the question and in the choices | P4 |
| A bullet of 2,000 characters | Shown whole in the choices and in the content | P4 |
| The content | Its area has no sideways scroll either; an address breaks anywhere | P4 |

### Changes to the earlier contracts

| Earlier | From this phase on | Why |
|---------|--------------------|-----|
| **Header**, signed in: "Library", "Account", "Sign out" (P4) | "Resumes", "Library", "Account", "Sign out". "Resumes" is underlined, with `aria-current="page"`, on `/resumes` and on `/resumes/{id}` | CONTEXT |
| **The page after sign-in**, and after every sign-up that signs in, is `/account`; a return address that is no page of the app gives `/account`; a signed-in user on `/sign-in` or `/sign-up` is sent to `/account` (P2, P3) | `/resumes` in all of these. `/account` stays a return address, and a trip to connect Google still ends there | CONTEXT |
| A return address is one of a fixed list of paths (P2) | The list gets `/resumes`, and one pattern for the path of a single resume | CONTEXT |
| **The delete question of the library** asks, counts and says that it cannot be undone (P4, P5) | Each of its questions, for all kinds, is followed in the same paragraph by `library:delete.leavesResumes`. It is a part of the text that focus reads. The nine texts keep their words | CONTEXT |
| **The privacy policy** names the library (P5) | Rows 71 and 73 name resumes; a new version name in the app's constant, the backend setting and the tests in one change, such as `2027-01-draft-3` | CONTEXT |
| Nothing is saved before "Save" is pressed (P4) | Holds for every typed text. Ticks and moves of a resume are saved at once | CONTEXT |
| While a move runs the move buttons of its list wait (P4) | In the composer they do not | CONTEXT |
| A move passes one item; all items of the list have move buttons (P4) | In the composer it passes what is not shown, and only shown items have them | CONTEXT |
| After a move the button is scrolled into view (P4) | In the composer it stays where it was in the window | A list with items that are not shown moves by more than one row |
| The new place is announced after the move was saved (P4) | In the composer half a second after the press; a failure is an `alert` afterwards | Changes are not waited for |
| A failed move shows its text under the item (P4) | In the composer every failure stands in the bar | Several changes can fail together |
| The announcement region is emptied by a press on a button (P4) | In the composer by a press on a checkbox too, but not by a press that does nothing; its texts wait half a second, and waiting ones are joined | Quick ticking |
| The green dot is not used on `/library` (P4); each waiting text is a `status` (P2) | The bar has the green dot, and its calm texts are no live region | The bar stays in view and changes with every tick |
| The data of a page is not asked again when the browser shows the tab (P4) | The composer asks for the library and the resume again. `/library` and `/resumes` keep the rule | CONTEXT |
| `beforeunload` is set while an open form is changed (P4) | Also while the app holds a change of a resume that is not saved, on every page | CONTEXT |
| The action row goes beside the text from 960 px (P4) | The place for actions of a choice does so from 600 px, and is 176 px wide | The choices share the window with the content |
| No text is shortened with "…" (P4) | In a choice, a **further** text (details, description) and the short name of a text are its first 60 characters. The text that makes the item itself stays whole, in the choices and in the content | A choice has to be told apart, not read |
| A bullet and a summary without a label are named by their number: "Bullet 2", "Summary 2" (P4, P5) | In the composer by the beginning of the text | A number of the library would be another one in the order of the resume |
| A contact is announced by its kind (P4) | In the composer by kind and value | Two e-mail addresses stand in one list |
| The titles of own sections are no links among the sections (P5) | In the composer they are | There each is a section of its own, moved among the others |
| Nothing stays at the top of the window while the page scrolls (P1, P5) | The bar of the composer does | CONTEXT |
| The app has 11 routes | 13 | CONTEXT |

---

## Copywriting Contract

Every text lives in the translation files, in English and in Spanish. Spanish is the neutral `es` with the informal
"tú". All are drafts (the questions of this phase in `.planning/QUESTIONS.md`).

| Element | Copy |
|---------|------|
| Primary CTA | "New resume" / "Nuevo currículum" on the list; the filled button of its form is "Create the resume" / "Crear el currículum" |
| Empty state heading | The title of the page stays: "Your resumes" / "Tus currículums"; in the composer "Choose items" / "Elige elementos" |
| Empty state body | No resume: `list.empty`. Empty library: `list.emptyLibrary` with the link `list.toLibrary`; in the composer `choices.emptyLibrary` with the link `composer.toLibrary`. Nothing shown: `content.nothing`. Each says the next step |
| Error state | Each says the problem and the way out: `save.failed` with its reason and "Try again", `save.changedElsewhere`, `gone.text`, `problem.full`, `problem.goneName`, and the texts of Phases 1 to 4 |
| Destructive confirmation | Delete a resume: a question in place that names it with its date, says that the library stays and that it cannot be undone; the red button "Delete the resume" / "Eliminar el currículum"; "Keep it" / "Conservar" (P4). Taking an item out of a resume is no deletion and asks nothing |

### All new texts

File `resumes` is new. The numbers continue those of Phase 5, which ended at 362.

| # | File | Key | Element | English | Spanish |
|---|------|-----|---------|---------|---------|
| 363 | common | `header.resumes` | Header link | Resumes | Currículums |
| 364 | library | `delete.leavesResumes` | After each delete question of the library | It also disappears from every resume that shows it. | También desaparece de los currículums que incluyen este elemento. |
| 365 | resumes | `list.title` | Page title | Your resumes | Tus currículums |
| 366 | resumes | `list.sentence` | Sentence under the title | Your experience stays whole in your library. A resume is a selection from it. | Tu experiencia queda completa en tu biblioteca. Un currículum es una selección de ella. |
| 367 | resumes | `list.loading` | Load block | Loading your resumes… | Cargando tus currículums… |
| 368 | resumes | `list.savedNotShown` | Load block: saved, but not read again | Your change is saved, but your resumes could not be loaded again. Try again. | Tu cambio está guardado, pero no se pudieron volver a cargar tus currículums. Vuelve a intentarlo. |
| 369 | resumes | `list.empty` | Empty text | No resumes yet. Make one for each kind of job you look for, and tick what it shows. | Aún no hay currículums. Crea uno para cada tipo de empleo que buscas y marca lo que muestra. |
| 370 | resumes | `list.emptyLibrary` | Empty text, empty library | Your library is empty, so a resume has nothing to show yet. Enter your experience there first. | Tu biblioteca está vacía, así que un currículum aún no tiene nada que mostrar. Escribe primero tu experiencia allí. |
| 371 | resumes | `list.toLibrary` | Link | Go to your library | Ir a tu biblioteca |
| 372 | resumes | `list.new` | Button; form title | New resume | Nuevo currículum |
| 373 | resumes | `list.create` | Filled button of the form | Create the resume | Crear el currículum |
| 374 | resumes | `list.rename` | Button | Rename | Cambiar nombre |
| 375 | resumes | `list.renameTitle` | Form title | Rename resume | Cambiar el nombre del currículum |
| 376 | resumes | `list.made` | Line under the name | Made on {{date}} | Creado el {{date}} |
| 377 | resumes | `list.moment` | The date in this line and in the question | {{month}} {{day}}, {{year}}, {{time}} | {{day}} de {{month}} de {{year}}, {{time}} |
| 378 | resumes | `list.unsaved` | At a resume whose last changes failed | The last changes to this resume may not be saved. Open it and press “Try again”. | Puede que los últimos cambios de este currículum no estén guardados. Ábrelo y pulsa «Volver a intentar». |
| 379 | resumes | `field.name` | Field label | Name of the resume | Nombre del currículum |
| 380 | resumes | `hint.name` | Hint line | Only for you, to tell your resumes apart. No resume prints it. | Solo para ti, para distinguir tus currículums. Ningún currículum lo imprime. |
| 381 | resumes | `fieldError.nameRequired` | Field error | Enter a name for the resume. | Escribe un nombre para el currículum. |
| 382 | resumes | `problem.full` | Problem: 200 resumes | There is no room for another resume. An account can hold {{max}}. Delete one you no longer need first. | No hay sitio para otro currículum. Una cuenta puede tener {{max}}. Elimina primero uno que ya no necesites. |
| 383 | resumes | `problem.goneName` | Problem: a rename was refused, 404 | This resume no longer exists, so its new name cannot be saved. Press Cancel. | Este currículum ya no existe, así que su nuevo nombre no se puede guardar. Pulsa Cancelar. |
| 384 | resumes | `delete.question` | Question | Delete “{{name}}”, made on {{date}}? Your library stays as it is. You cannot undo this. | ¿Eliminar «{{name}}», creado el {{date}}? Tu biblioteca queda como está. No podrás deshacerlo. |
| 385 | resumes | `delete.confirm` | Red button | Delete the resume | Eliminar el currículum |
| 386 | resumes | `composer.title` | Page title until the name is known | Resume | Currículum |
| 387 | resumes | `composer.loading` | Load block | Loading this resume… | Cargando este currículum… |
| 388 | resumes | `composer.sentence` | Sentence under the title | Tick what this resume shows. Each tick and each move is saved at once. | Marca lo que muestra este currículum. Cada marca y cada movimiento se guardan al instante. |
| 389 | resumes | `composer.toList` | Link | Back to your resumes | Volver a tus currículums |
| 390 | resumes | `composer.toLibrary` | Link | Edit your library | Editar tu biblioteca |
| 391 | resumes | `gone.title` | Page title | Resume not found | Currículum no encontrado |
| 392 | resumes | `gone.text` | Sentence under it | This resume no longer exists, or the address is wrong. Your library is as it was. | Este currículum ya no existe o la dirección no es correcta. Tu biblioteca sigue como estaba. |
| 393 | resumes | `save.saved` | Bar; announced after “Try again” | All changes are saved. | Todos los cambios están guardados. |
| 394 | resumes | `save.failed` | Bar, before the reason | Your last changes may not be saved. The page shows what was saved before them. | Puede que tus últimos cambios no estén guardados. La página muestra lo que estaba guardado antes. |
| 395 | resumes | `save.changedElsewhere` | Bar, after a 404 or a 409 | This resume or your library was changed in another tab or on another device. The page now shows what is saved. Your last changes are not part of it: make them again if you still want them. | Este currículum o tu biblioteca cambió en otra pestaña o en otro dispositivo. La página muestra ahora lo que está guardado. Tus últimos cambios no están incluidos: vuelve a hacerlos si aún los quieres. |
| 396 | resumes | `bar.toSections` | Link in the bar | To the sections | A las secciones |
| 397 | resumes | `bar.toContent` | Link in the bar, below 960 px | To the content | Al contenido |
| 398 | resumes | `choices.heading` | Heading | Choose items | Elige elementos |
| 399 | resumes | `choices.sections` | Name of the navigation, not shown | Sections of this resume | Secciones de este currículum |
| 400 | resumes | `choices.emptyLibrary` | In place of the choices | Your library has nothing to tick yet. Enter your experience there first. | Tu biblioteca aún no tiene nada para marcar. Escribe primero tu experiencia allí. |
| 401 | resumes | `choices.fromLibrary` | After the last choice | Everything you can tick comes from your library. Add or change an item there. | Todo lo que puedes marcar viene de tu biblioteca. Añade o cambia los elementos allí. |
| 402 | resumes | `head.heading` | Heading and link | Name and contacts | Nombre y contactos |
| 403 | resumes | `head.text` | Under the heading | Your name and your location always stand at the top. A contact is shown only when you tick it. | Tu nombre y tu ubicación siempre van al principio. Un contacto solo se muestra si lo marcas. |
| 404 | resumes | `head.noName` | In place of the name, in choices and content | No name yet. Enter it in your library. | Aún no hay nombre. Escríbelo en tu biblioteca. |
| 405 | resumes | `new.mark` | Mark | New | Nuevo |
| 406 | resumes | `new.count_one` | Line on new items, one | {{count}} item is new since this resume was made. It is shown only when you tick it. | {{count}} elemento es nuevo desde que creaste este currículum. Solo se muestra si lo marcas. |
| 407 | resumes | `new.count_other` | Line on new items, other numbers | {{count}} items are new since this resume was made. They are shown only when you tick them. | {{count}} elementos son nuevos desde que creaste este currículum. Solo se muestran si los marcas. |
| 408 | resumes | `new.none` | The same line at zero | No new items are left. | Ya no quedan elementos nuevos. |
| 409 | resumes | `new.first` | Button | Go to the first new item | Ir al primer elemento nuevo |
| 410 | resumes | `new.leaveOut` | Button at a new item | Leave out | Dejar fuera |
| 411 | resumes | `new.leaveOutAll` | Button | Leave out all new items | Dejar fuera todos los nuevos |
| 412 | resumes | `notShown.job` | Beside a ticked item | Not shown: tick its job too. | No se muestra: marca también su empleo. |
| 413 | resumes | `notShown.role` | Beside a ticked item | Not shown: tick its role too. | No se muestra: marca también su puesto. |
| 414 | resumes | `notShown.group` | Beside a ticked item | Not shown: tick its group too. | No se muestra: marca también su grupo. |
| 415 | resumes | `notShown.section` | Beside a ticked item | Not shown: tick its section too. | No se muestra: marca también su sección. |
| 416 | resumes | `notShown.needsRole` | Beside a ticked job | Not shown: tick a role under it. | No se muestra: marca uno de sus puestos. |
| 417 | resumes | `notShown.needsSkill` | Beside a ticked group | Not shown: tick a skill under it. | No se muestra: marca una habilidad. |
| 418 | resumes | `notShown.needsItem` | Beside a ticked own section | Not shown: tick an item under it. | No se muestra: marca un elemento. |
| 419 | resumes | `notShown.empty` | Beside a ticked group or own section with nothing in it | Not shown: there is nothing in it. | No se muestra: no contiene nada. |
| 420 | resumes | `content.heading` | Heading, name of the region | Content | Contenido |
| 421 | resumes | `content.nothing` | Under the head, nothing shown | Nothing is shown yet. Tick an item to see it here. | Aún no se muestra nada. Marca un elemento para verlo aquí. |
| 422 | resumes | `announce.alsoTicked_one` | Announced, one | {{name}}: {{count}} item under it is ticked too. | {{name}}: también se marcó {{count}} elemento que contiene. |
| 423 | resumes | `announce.alsoTicked_other` | Announced, other numbers | {{name}}: {{count}} items under it are ticked too. | {{name}}: también se marcaron {{count}} elementos que contiene. |
| 424 | resumes | `announce.parentsTicked` | Announced | Also ticked: {{names}}. | También se marcó: {{names}}. |
| 425 | resumes | `announce.notShownNow_one` | Announced, one | {{name}}: {{count}} ticked item under it is no longer shown. | {{name}}: {{count}} elemento marcado que contiene ya no se muestra. |
| 426 | resumes | `announce.notShownNow_other` | Announced, other numbers | {{name}}: {{count}} ticked items under it are no longer shown. | {{name}}: {{count}} elementos marcados que contiene ya no se muestran. |
| 427 | resumes | `announce.parentNotShown` | Announced | {{name}} is no longer shown, because nothing under it is shown. | {{name}} ya no se muestra, porque no se muestra nada de lo que contiene. |
| 428 | resumes | `announce.leftOut_one` | Announced, one | {{count}} new item is left out. | Se dejó fuera {{count}} elemento nuevo. |
| 429 | resumes | `announce.leftOut_other` | Announced, other numbers | {{count}} new items are left out. | Se dejaron fuera {{count}} elementos nuevos. |
| 430 | resumes | `announce.elsewhere` | Announced | The page now shows newer saved changes. | La página muestra ahora cambios guardados más recientes. |
| 431 | resumes | `list.dropped` | At a resume whose last changes were refused after the user left it | Some of your last changes to this resume were not saved, because it or your library was changed in another tab or on another device. Open it to see what is saved. | Algunos de tus últimos cambios en este currículum no se guardaron, porque este o tu biblioteca cambió en otra pestaña o en otro dispositivo. Ábrelo para ver lo que está guardado. |
| 432 | resumes | `announce.sentAgain` | Announced | Your earlier changes are being sent again too. | También se envían de nuevo tus cambios anteriores. |
| 433 | resumes | `save.close` | Button in the bar, after a 404 or a 409 | Got it | Entendido |

### Changed texts

| # | Key | What is new | English, the changed words | Spanish, the changed words |
|---|-----|-------------|----------------------------|----------------------------|
| 71 | `legal:privacy.s1Text` | One sentence after the one on the library | We also store your resumes: their names, which items of your library each one shows or leaves out, and their order. | También guardamos tus currículums: sus nombres, qué elementos de tu biblioteca muestra o deja fuera cada uno, y su orden. |
| 73 | `legal:privacy.s2Text` | The part on the library | Old: "to keep your library so that you can build resumes from it". New: "to keep your library and the resumes you build from it" | Old: "para conservar tu biblioteca y que puedas crear currículums a partir de ella". New: "para conservar tu biblioteca y los currículums que creas a partir de ella" |

All other words of the two rows stay. The sentence of row 71 on earlier wordings and deleted items stays last: it is true
for resumes too, whose changes are in the same history (CONTEXT).

### Texts that are used again, unchanged

- `common`: the four request texts, `request.tryAgain`, `request.traceId`. `account`: `problem.rateLimited`.
- `library`: `form.saving`, `form.deleting`, `form.finishFirst`, `form.changedSince`, `action.moveUp`,
  `action.moveDown`, `action.delete`, `action.save`, `action.cancel`, `action.keep`, `conflict.changed`,
  `conflict.savedNow`, `conflict.useSaved`, `conflict.saveMine`, `conflict.deleteChanged`, `fieldError.tooLong`,
  `fieldError.character`, `announce.saved`, `announce.deleted`, `announce.moved`, `contactKind.*`, `level.*` but
  `level.none`, `month.*` but `month.none`, `date.*`, and the headings of the sections. Whether they move to a shared
  file is the plan's choice; their words do not change, and a move adds no key to the count.

Rules for the texts, beside those of Phases 4 and 5:

- **Counts.** 71 new keys (rows 363 to 433), 1 in `common`, 1 in `library` and
  69 in `resumes`, and 2 changed keys of `legal`, each in two languages.
- **Placeholders** are the same in both languages. `{{name}}` and `{{names}}` are texts of the user and are shown as
  typed; `{{names}}` are short names joined by ", ", the nearest parent last. `{{date}}` takes the finished text of
  `list.moment`. `{{time}}` is hours and minutes with two digits each, 24 hours, in both languages. `{{max}}` and
  `{{count}}` are numbers in the format of the language.
- **The bar joins two finished sentences** with a space: `save.failed`, then the reason.
- **Words.** A resume "shows" an item; an item is "ticked", "left out" or "new". The words composition, override,
  statement and resolver are in no text. Spanish says "marcar" for tick, "dejar fuera" for leave out and "currículum"
  for a resume, never "resumen", which is a summary.
- **A text quotes another one**: `list.unsaved` quotes `common:request.tryAgain`. They change together.
- **"You cannot undo this"** is true until Phase 16, as in Phase 4.

Roles and names a test can rely on: on `/resumes` a heading of level 1, links named by the names of the resumes, buttons
by the rule above, a `form` named by its title line, a `group` named by the question. In the composer: a heading of
level 1 with the name of the resume; two regions named by `choices.heading` and `content.heading`; the `navigation`
named by `choices.sections`; headings of level 3 per section; checkboxes named by their whole label; the buttons by the
table "How names are built". A name of an item is in both regions, so a test looks inside one of them. At rest the
composer has one `status`, which is empty, and no `alert`.

---

## Defaults Chosen Without the Owner

| # | Open point | Default taken |
|---|------------|---------------|
| 1 | What a choice shows | All of a text, plain; the facts that tell two items apart; the first 60 characters of a further text |
| 2 | Room for the buttons beside an item that has none | Kept empty, so a tick moves nothing. The price is a longer page on a phone |
| 3 | What stays in view | The bar at every width; the content from 960 px |
| 4 | The content follows the press inside its own area | Yes, by the least scrolling |
| 5 | Sections without an item in the library | Left out of the choices |
| 6 | The own sections among the section links | Yes, by their titles |
| 7 | The saving line for a screen reader | Silent unless something failed |
| 8 | How long a text waits while the user ticks | Half a second |
| 9 | A new change after a failure | Takes the failed ones with it and says so; it counts from what the page shows |
| 10 | A failure after the user left the composer | Shown at the resume in the list, and in the composer when it is opened again |
| 11 | A resume that is gone, and a wrong address | The same page |
| 12 | The time in the list | Shown with the date, because names may repeat |
| 13 | "New resume" | Tonal and above the list; the page has no filled button at rest |
| 14 | A third look of a checkbox for "some under it" | None |
| 15 | The line on new items at zero | Stays with its height until the page is opened again |
| 16 | The wording of every new and changed text | The drafts of this contract |
| 17 | A change without an answer in time | The text says "may not be saved"; the change can be sent twice without harm |
| 18 | The bar grows while a control under it has focus | The control is freed, even when the rows move |

Limits this contract accepts and does not hide: a bullet stands twice on the page, whole, in the choices and in the
content; a list of 2,000 choices is a long way to scroll and has many stops of the Tab key, and the links, the headings
and the search of the browser are the ways past it; after a failure the next tick brings back changes that had just left
the page; of more than three quick presses that each changed other items too, a screen reader hears the last three;
two windows side by side do not follow each other; changes that were not saved are lost when the user signs out, when
the session ends, and when the question of the browser is answered with "leave".

---

## UI Considerations

Applicable state considerations resolved: 60 / 60 (0 unresolved, 0 unclassified). The probe raised 60 states for these
elements, and each has its answer in the row of its element; the copy is in the Copywriting Contract.

| Element | Kind | States this contract fixes |
|---------|------|----------------------------|
| E1 Header link "Resumes" | nav | populated: first of the account items, for a signed-in user only, underlined on both new pages. loading and error: the header rules of Phase 2. overflow and long-text: the row wraps at 320 px |
| E2 List of resumes | list-collection | empty: two texts, by the state of the library. loading and error: the load block with "Try again"; saved but not read again. populated: name, date, two buttons, the newest first. partial: a resume whose last changes may not be saved or were refused has one more line. zero-one-many: 1 to 200 with the same look, no paging. overflow: a name of 200 characters breaks anywhere |
| E3 Form for the name of a resume, new and rename | form | empty: one empty field; "Create the resume" says what is missing. partial: not applicable, it has one field. loading: "Saving…", the buttons of the page wait. error: field errors, no room, changed elsewhere with two choices, gone, the four request kinds. long-text: the name scrolls inside its field |
| E4 Delete question of a resume | interactive-control | loading: "Deleting…". error: changed elsewhere, the four kinds; already gone counts as done. long-text: the name wraps |
| E5 Load block of the composer | interactive-control | loading: one text for session, library and resume. error: the four kinds with "Try again"; a resume that does not exist has its own page. long-text: wraps inside 560 px |
| E6 Bar with the saving line, "Try again" and two links | interactive-control, nav | loading: "Saving…". error: may not be saved, with a reason and "Try again"; changed elsewhere with "Got it"; too many changes. Also fixed: saved, at rest. overflow: never higher than half the window. long-text: wraps, and the page is scrolled by the difference |
| E7 Links to the sections of the resume | nav | loading and error: not on the page. populated: the head and every section that stands in the choices, in the order of the resume. overflow and long-text: wrap |
| E8 Choices with their children | list-collection | empty: an empty library shows its text and a link; a section with no item is left out; an own section or a group with nothing in it has its sentence. loading and error: as E5 and E6, a press counts at once and goes back after a failure. populated: checkbox, lines per kind, one place for actions. partial: ticked and not shown, each case with its sentence; parts that are not filled are left out. zero-one-many: one shown item has no move buttons; 2,000 items are all on the page. overflow: long texts wrap, nothing is cut |
| E9 New items: the line, the mark, "Leave out", "Leave out all new items" | interactive-control, static-content | loading and error: as every change. Also fixed: none at opening shows nothing; the last one gone shows a text at the same height; one and many have their own forms. overflow: the mark and its button keep to the place for actions, at 320 px under the text. long-text: the buttons wrap under each other |
| E10 Move buttons of an item and of a section | interactive-control | loading: they keep working. error: the order goes back, the text is in the bar. Also fixed: unavailable at the ends, focus, the window stays. long-text: fixed words |
| E11 Content | list-collection, static-content | empty: name and location with a text under them; no name has its text. loading: the page waits as a whole; afterwards it is never behind the choices. error: it shows what is stored after a failure. populated: sections in the order of the resume. partial: a section, a job, a group with nothing shown is not there. zero-one-many: no difference in look. overflow and long-text: it scrolls in itself from 960 px, and wraps |
| E12 The page for a resume that does not exist | static-content | long-text and overflow: wraps inside 560 px |
| E13 Announcement region | static-content | empty: at rest and after each press that does something. long-text: a short name is at most 200 characters, or 60 of a text. overflow: hidden from sight, takes no room |
| E14 Delete question of the library with one more sentence | static-content | overflow and long-text: wraps inside 560 px as before |
| E15 Privacy page: two changed paragraphs and a new version name | static-content | overflow and long-text: wraps inside 560 px |

---

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|----------|-------------|-------------|
| none | none | not applicable — no component registry is initialized or used, and no third-party block enters this phase |

This phase adds no package.

---

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS
- [x] Dimension 7 Inventory Provenance: PASS

**Approval:** approved 2027-01-02, after two checks
