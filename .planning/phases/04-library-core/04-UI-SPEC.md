---
phase: "4"
slug: "library-core"
status: approved
reviewed_at: "2027-01-01"
shadcn_initialized: false
preset: none
created: "2027-01-01"
---

# Phase 4 — UI Design Contract

> Visual and interaction contract for the frontend work of Phase 4: the page `/library` with the profile, the contacts,
> the jobs, their roles and their bullets; the header link to it; the small text editor for a bullet; and the privacy
> policy that names the new data. The look is a placeholder until the owner gives a product design
> (`.planning/QUESTIONS.md`, entries 9 and 98). This contract builds on the approved contracts of Phases 1 to 3: every
> token, component, text rule, focus rule and alert rule of theirs stands, and only what is new or changed is written
> here. The "Source" columns say where a value comes from.

Scope of the UI in this phase:

- One new page, `/library`, for a signed-in user, and the link "Library" in the header.
- On it: a profile (name, location), a list of contacts, a list of jobs, in each job a list of roles, in each role a
  list of bullets. Every item is shown as text and is edited in place. Every list can be reordered with two buttons.
- Three new parts of `src/shared/ui` (a select field, a red button, a text for screen readers only), one new shared
  module for formatted text (display and editor), and two changed looks of existing parts.
- Two changed paragraphs of `/privacy`.
- Nothing else. No icon, no image, no dialog, no menu, no drag and drop, no animation, no toast, no component library
  and no form library, no new custom property in `global.css`. One new dependency, the editor packages (CONTEXT).

Source keys used in the tables: **CONTEXT** = a locked decision of `04-CONTEXT.md`; **P1**, **P2**, **P3** = fixed by
the approved contract of that phase; **review** = a finding of `02-UI-REVIEW.md` or `03-UI-REVIEW.md` that new screens
must not repeat; **code** = a value that exists in `src/frontend/user-app/src` today; **default** = chosen by this
contract with the safest value, inside the plan's discretion. The owner answered no question in this run; the defaults
that matter are listed again in "Defaults chosen without the owner".

Words used below: an **item** is the profile, a contact, a job, a role or a bullet. A **list** is the contacts, the
jobs, the roles of one job, or the bullets of one role. A **change** is an add, a save of an edit, a delete or a move.
Texts are named by their key, such as `gone.item`; the one table in "Copywriting Contract" holds every text.

---

## Design System

| Property | Value | Source |
|----------|-------|--------|
| Tool | none (manual design system: CSS Modules, the custom properties of `src/app/global.css`, the components of `src/shared/ui`) | P1, P2, P3 |
| Preset | not applicable | — |
| Component library | none. The editor packages bring no visual component: the app draws the field and its buttons itself | CONTEXT |
| Icon library | none. Every button has a text label | P2, CONTEXT |
| Font | `"Noto Sans", sans-serif`, as `global.css` sets it on `body`. No font file is added | code |
| Styling | One `*.module.css` beside each component; colors only through `var(--token)`; sizes written in `px` | P1 |
| Editor styles | The editor's own style injection is switched off; its look comes from a CSS module | CONTEXT |
| Color scheme | Light only (`color-scheme: light`). No dark theme | code |
| Form checks | React state and Zod in the browser; the server checks every rule again and is the authority | P2 |

Design system gate: the app has no `components.json`. The question "initialize a preset component system?" is
answered "no" by CONTEXT ("No form library and no component library is added"), so nothing was installed and no registry
is used.

`global.css` gets no new custom property and no changed value. The tokens `--red-hover` and `--on-red` exist there and
are used for the first time.

---

## Component Inventory

Enumerated by `ls src/shared/ui/*.tsx | grep -v '\.test\.tsx$' | wc -l` (run in `src/frontend/user-app`) — 9 components — user-app `src/shared/ui`@0f5a6bf (the app's own module at that commit; it is not an installed package and has no package version) — 2027-01-01.
Mismatch: `grep -c '^export {' src/shared/ui/index.ts` reported 8, filesystem has 9.

The ninth file, `field-error-line.tsx`, is an inner part of the fields and is not exported. This list is
non-exhaustive: it is what exists today, not a closed allowlist.

| Component | Import path | Notes for this phase |
|-----------|-------------|----------------------|
| `PageTitle` | `@/shared/ui` | The one `h1`, `page.title`, the same in every state; takes focus from code (`focusPageTitle`) |
| `PrimaryButton` | `@/shared/ui` | "Save" of the open form, and "Try again" |
| `Button` | `@/shared/ui` | `tonal` (40 px): the add buttons outside a card, "Cancel", "Keep it", the two choices after a conflict, the buttons of the link part. `outlined` with `size="compact"` (36 px): every button inside a card at rest, and "Bold" and "Link". First use of `outlined`; its look changes, see "Changes to the earlier contracts" |
| `TextField` | `@/shared/ui` | Every one-line field |
| `CheckboxField` | `@/shared/ui` | "I work here now" |
| `FormMessage` | `@/shared/ui` | The message of the load block, of the open form, of the open delete question, and of a move that failed |
| `TextLink` | `@/shared/ui` | A link inside a bullet and the address of a link contact, with `newTab` |
| `PasswordField` | `@/shared/ui` | Not used in this phase |

New parts. This contract fixes how they look and behave; file names, component names and props are the plan's choice.

| Part | Where | What it is |
|------|-------|------------|
| Select field | `shared/ui` | The text field with a native `select` in place of the `input`: label above, error line under it, the look of the language select (40 px, `--surface`, 1 px `--line-strong`, radius 6 px) at the full width of its column |
| Red button | `shared/ui` | A variant of `Button` for the one button that confirms a delete: `--red` background, `--on-red` text, `--red-hover` under the pointer, 40 px, 15 px / 700. The waiting look is the one of every button |
| Text for screen readers | `shared/ui` | A text that is hidden from sight by clipping, not by `display: none`. It carries the announcement region of the page |
| Formatted text, display | new shared module | Shows runs as text, `strong` and links. Before it makes a link it checks the scheme again and shows plain text when the check fails (CONTEXT) |
| Formatted text, editor | the same module | The bullet field: label, the buttons "Bold" and "Link", the editing area, the link part, the error line and the hint line |

The card, the action row, the delete question and the forms are parts of the library feature, not of `shared/ui`.
Used again and not copied, after their move to a shared module (CONTEXT): the request hook of a form, the hook of the
error lines, the texts of field errors, "Try again", the status block of a loading page.

---

## Spacing Scale

Declared values (multiples of 4, the standard set only). The table lists the uses this phase adds.

| Token | Value | New usage in this phase | Source |
|-------|-------|-------------------------|--------|
| xs | 4px | A label to its value in the profile and in a contact; a company to its description; a role title to its dates; the dates to the location | default, P2 |
| sm | 8px | The title to the sentence under it; the text of an item to its action row; one button of an action row to the next, and the row gap of a wrapped row; the label of the bullet field to its two buttons, and these to the editing area; month field to year field; padding inside the editing area; side padding of a compact outlined button | default, P2 |
| md | 16px | A heading outside a card to what is under it; card padding; one card to the next; a list to its add button; one bullet to the next; the action row to the delete question; the question to its buttons; a button row to its message; a message to the saved text, and this to the two choices; field to field; the left indent of the bullets; "Save" to "Cancel" | default, P2, P3 |
| lg | 24px | The title of a form to its first field, and the last field to "Save"; one contact, and one role, to the hairline of the next and from it; the profile card to the heading "Contacts"; the text column to the action column in a wide window; the page sentence to the load block | default, P2 |
| xl | 32px | The page sentence to the heading "Profile" | default |
| 2xl | 48px | The profile part (with the contacts) to the heading "Work experience" | default |
| 3xl | 64px | Not used in this phase | — |

Exceptions: none in new CSS. A button of 40 px keeps its own inner metrics; the compact outlined button has 8 px side
padding.

Sizes that are not spacing steps, all existing but three: 1 px borders, the 8 px dot, the 16 px checkbox, the 40 px
control height, the 36 px compact button, the 6 px radius, the 400 px form column, the 560 px text measure, the
1120 px page box. New: the 96 px least height of the editing area, the 96 px width of a year field and the 320 px
action column of a wide window.

---

## Typography

Three sizes and two weights, the same as Phases 1 to 3. No new size and no new weight: the levels of the page are told
apart by the cards and the hairlines, not by a fourth size.

| Role | Size | Weight | Line Height | Color | Used for in this phase | Source |
|------|------|--------|-------------|-------|------------------------|--------|
| Display | 32px | 700 | 1.25 | `--bright` | The page title (`h1`) | P1 |
| Heading | 15px | 700 | 1.55 | `--bright` | "Profile" and "Work experience" (`h2`), "Contacts" (`h3`), a company (`h3`), a role title (`h4`), the title line of a form (a `p`, no heading), "First role" and "Saved now" (each a `p`). Button labels at 40 px are also 15 px / 700, inside `Button` | P2, default |
| Body | 15px | 400 | 1.55 | `--text` | Values, descriptions, dates, bullets, the text in a field and in the editor, sentences, messages, the delete question. Bold words in a bullet are 15 px / 700 | P2, default |
| Label | 13px | 400 | 1.55 | `--muted` | Field labels, hint lines, the labels of the profile values, the kind of a contact, the location of a role. In `--text`: the label of a compact outlined button. An error line: `--red` | P2, default |

- Sizes: 13, 15, 32. Weights: 400, 700. Underline keeps its one meaning, a link.
- Changed in Phase 5: the heading of a section (`h2`) has 20 px / 700. See "Typography" in `05-UI-SPEC.md`.
- No text is cut with an ellipsis or clipped, whatever its length. See "Long texts and narrow windows".
- A button label stays on one line (code: `Button` sets it).

---

## Color

| Role | Value | Usage | Source |
|------|-------|-------|--------|
| Dominant (60%) | `--bg` `#f5f6f8` | The page background, and the space between the cards | P1 |
| Secondary (30%) | `--surface` `#ffffff` | The header bar, the cards, the inputs, the select, the editing area, the compact outlined buttons. A card has a 1 px `--line` `#e1e4e9` border and a 6 px radius: the look of the draft note of Phase 2. The hairline between two contacts or two roles is 1 px `--line`. Tonal buttons and a pressed "Bold" use `--chip` `#d3ddec` with `--on-chip` `#142a45` | P2, default |
| Accent (10%) | `--blue` `#0b62c4` (hover `--blue-hover` `#0954a8`, text on it `--on-blue` `#ffffff`) | The five reserved uses of Phase 2, listed below | P2 |
| Destructive | `--red` `#c0303d` (hover `--red-hover` `#a82834`, text on it `--on-red` `#ffffff`) | The background of the one button that confirms a delete. First use as a button color | default |

Accent reserved for exactly these five things, unchanged in number:

1. The background of the one filled button of the page: "Save", or "Try again".
2. The focus ring: the global `:focus-visible` outline. The editing area and the headings that take focus show it too.
3. The border of an input, a select, the editing area and a compact outlined button while the pointer is over it. A
   field with an error keeps its `--red` border.
4. A text link: in a bullet, in the editing area, in a link contact, always underlined.
5. The fill of a ticked checkbox.

The add buttons are tonal, "Edit", "Move up", "Move down" and "Delete" are outlined, and "Delete" in an action row is
not red: the red appears only after the user asked to delete. At most one form or one delete question is open on the
page, so the page has at most one filled button, blue or red. At rest it has none.

Status colors as in Phase 2: the muted dot while a request runs, the red dot for a problem, `--red` for the border and
the error line of a field. The green dot is not used: a change that went well shows the changed item itself.

Contrast of the new pairs, calculated from the token values:

| Pair | Ratio |
|------|-------|
| `--on-red` on `--red` / on `--red-hover` (the button that confirms) | 5.63 / 6.96 |
| `--text` / `--muted` / `--red` / `--blue` on `--surface` (texts on a card) | 14.65 / 6.66 / 5.63 / 5.90 |
| `--muted` on `--surface-2` (a button that waits or is unavailable) | 5.67 |
| `--on-chip` on `--chip` (a pressed "Bold") | 10.59 |
| `--line-strong` on `--surface` (the border of an outlined button, a field and the editing area) | 1.60 |

Known limit, carried over from Phase 1: the 1.60:1 border. Every button has a text label and every field a visible
label.

---

## Layout and Visual Hierarchy

The screen is one `section` in the page box of the root layout, left-aligned with the title. It uses the full page box
(1120 px) for the cards, and the two widths of Phase 2 inside them: **560 px** for every text and message, **400 px**
for a form. One exception: the bullet form is 560 px wide, so a bullet wraps while it is written as it will be read.

Hierarchy, in the order the eye should take it: the title (focal point, the largest and darkest element); the headings
of the two parts; the cards with their names in bold; the texts; then the buttons. When a form is open, its blue "Save"
is the only accent-colored block and becomes the action anchor.

```
Your library                                                             h1
Enter your experience here once. Each item has its own Save button ...   15/400, 8px under, max 560px
                                                                         (32px)
Profile                                                                  h2, 15/700
+----------------------------------------------------------------------+ card: --surface, 1px --line,
| Full name                                      [ Edit ]               | radius 6px, padding 16px,
| Ana Pérez                                                             | 16px under the heading
| Location                                                              |
| Lisbon                                                                |
+----------------------------------------------------------------------+
                                                                         (24px)
Contacts                                                                 h3, 15/700
+----------------------------------------------------------------------+
| E-mail                                         [ Edit ] [ Move up ] [ Move down ] [ Delete ]
| ana@example.com                                                       |
| -------------------------------------------------------------------- | hairline, 24px above and below
| LinkedIn                                       [ Edit ] [ Move up ] [ Move down ] [ Delete ]
| https://linkedin.com/in/ana                                           |
+----------------------------------------------------------------------+
( Add a contact )                                                        tonal, 16px under the card
                                                                         (48px)
Work experience                                                          h2
+----------------------------------------------------------------------+ one card per job, 16px apart
| Acme Corp                                      [ Edit ] [ Move up ] [ Move down ] [ Delete ]   h3
| A maker of everything                                                 |
| -------------------------------------------------------------------- |
| Senior engineer                                [ Edit ]                h4 (the only role: no Delete)
| March 2021 – present                                                  |
| Lisbon                                         13/400 --muted          |
|   • Cut the build time by **half** with ...    [ Edit ] [ Move up ] [ Move down ] [ Delete ]
|   • Led a team of four                         [ Edit ] [ Move up ] [ Move down ] [ Delete ]
| [ Add a bullet ]                               outlined, 16px under the last bullet
| -------------------------------------------------------------------- |
| [ Add a role ]                                 outlined, last in the card
+----------------------------------------------------------------------+
( Add a job )                                                            tonal, 16px under the last card
```

| Part | Contract | Source |
|------|----------|--------|
| Order of the page | Title, sentence, Profile, Contacts (inside the profile part), Work experience. Fixed; no tabs and nothing folded away | CONTEXT, default |
| Card | One for the profile, one for all contacts, one per job. A role and a bullet have no card of their own | default |
| Text and actions | From a window width of 960 px: two columns, the text (at most 560 px, less when the card is narrower) and an action column of 320 px at the right edge of the card, at least 24 px from the text, its top at the first line of the text (since Phase 5: the first line of the text and the labels of the buttons stand on one line). So the action columns of contacts, roles and bullets stand under one another (made clear after the review of the screens). Below 960 px the action row is 8 px under the text. The order in the document is the same: text, then actions | default |
| Action row | In this order: "Edit", "Move up", "Move down", "Delete". Always visible, never only under the pointer, because a touch screen has none. Compact outlined buttons, 8 px apart, the row wraps | CONTEXT, default |
| Move buttons | Not shown while the list has one item. In a longer list every item has both; "Move up" of the first and "Move down" of the last are unavailable (`aria-disabled="true"`, the unavailable look) and stay in the tab order, so focus is never lost when an item reaches an end | CONTEXT, default |
| "Delete" of a role | Not shown while the job has one role, because a job always has one (CONTEXT). The job has its own "Delete". The profile has no "Delete" | CONTEXT, default |
| Add button | After the list, in the place where the new item will be: a new item goes to the end. Outside a card tonal, inside a card compact outlined | CONTEXT, default |
| Profile | A description list: "Full name" and the name; "Location" and the location. A location that is not entered is left out, with its label | default |
| Contact | The kind (label style; for the kind "Other" the user's own label), 4 px, the value. The value of LinkedIn, GitHub, Website and Other is a link in a new tab when its scheme passes the check, else plain text. An e-mail address and a phone number are plain text | CONTEXT, default |
| Dates of a role | `date.range` with the two dates: "March 2021 – present", "2019 – June 2020" | CONTEXT |
| Bullets | A `ul` with the browser's disc, 16 px indent. The bullets of a role are 16 px apart | default |
| Groups and names | Each job is a `group` named by its company and each role a `group` named by its title. A list without markers keeps its list role in WebKit (`role="list"`) | default |

### An open form

The form takes the place of what it edits: the text and the action row of the item. Under a job's form its roles stay,
under a role's form its bullets stay. An add form takes the place of the add button. A form outside a card (a new
contact, a new job, the first profile) is drawn in a card of its own.

```
Edit role                                     15/700, names the form
                                              (24px)
Role title
[ Senior engineer                ]
Location (optional)
[ Lisbon                         ]
Start month          Start year
[ March          v ] [ 2021   ]               month grows, year 96px, 8px apart
[x] I work here now
                                              (24px)
( Save )  ( Cancel )                          PrimaryButton, tonal; 16px apart
● Saving…                                     form message, 16px under the two buttons
```

| Form | Fields, in this order | Source |
|------|----------------------|--------|
| Profile | Full name; Location (optional) | CONTEXT |
| Contact | Kind (select, "E-mail" chosen in a new one); Label, only for the kind "Other"; the value, whose label follows the kind: "E-mail address", "Phone number" or "Link address". A change of the kind keeps what was typed | CONTEXT, default |
| Job, edit | Company; One-line description (optional) | CONTEXT |
| Job, new | Company; One-line description (optional); the line "First role"; then the fields of a role | CONTEXT |
| Role | Role title; Location (optional); Start month and Start year; "I work here now"; End month and End year | CONTEXT, default |
| Bullet | The bullet field | CONTEXT |

- Every form is a native `form` with `noValidate`, named by its title line. A field that may stay empty says
  "(optional)" in its label; every other field is required and carries `required`.
- The month select starts with "No month" and lists the twelve months. The year is a text input with
  `inputMode="numeric"`. The two stand side by side; when the row is narrower than 248 px the
  year drops under the month with a 16 px gap. The error line of a date stands 4 px under the lower of the two and is as
  wide as the form (changed while building: in the 96 px of the year field a sentence took up to six lines). The year
  field is still the one that is marked invalid, described by the line and given focus.
- An end before its start is refused; when one of the two has no month, only the years are compared (CONTEXT).
- An address typed without a scheme gets `https://` in front before it is checked, in a contact and in the link part
  (CONTEXT). The hint line `link.hint` stands under both fields.
- "I work here now" is not ticked in a new role. While it is ticked the two end fields are not in the form; what was
  typed in them comes back when it is unticked, and is not sent.
- `autoComplete`: `name` for the full name; `email`, `tel` and `url` for the value of a contact; `off` elsewhere.
  Addresses get `autoCapitalize="none"` and `spellCheck={false}`. No field has a `maxLength`: a pasted text is never cut
  silently, and the check says so.

### The bullet field

```
Text of the bullet                            label
[ Bold ]  [ Link ]                            outlined, compact; Bold is pressed inside bold text
+--------------------------------------------+
| Cut the build time by half with ...        | editing area: --surface, 1px --line-strong, radius 6px,
|                                            | padding 8px, least height 96px, grows with its text
+--------------------------------------------+
Link address                                  the link part, only while it is open, 16px under the area
[ https://example.com                       ]
Without https:// at the start, the app adds it.
( Set the link )  ( Remove the link )  ( Back to the text )
Select words, then press Bold or Link. ...    hint line, 4px under the area or its error line
```

| Part | Contract | Source |
|------|----------|--------|
| Editing area | A `textbox` named by its label, described by its error line and its hint line, with the border, the hover, the error border and the focus ring of an input. It never scrolls inside itself. The user sees bold words bold and links as links, and no markup sign | CONTEXT, default |
| Keys | Ctrl+B or Cmd+B for bold, the browser's and the editor's usual keys for undo and redo. Enter saves the form, as Enter in every field does (P2); Enter that ends the input of a composed character does not. Tab leaves the area | default |
| Bold | A toggle with `aria-pressed`; pressed: `--chip` background, `--on-chip` text. After a press focus is in the editing area and the selection is kept | CONTEXT, default |
| Link | Opens the link part. With nothing selected and the cursor outside a link it is unavailable (`aria-disabled`) and is described by the hint line, which says what to do | CONTEXT, default |
| Link part | Its field holds the address of the link the cursor is in, else nothing. "Set the link" checks the address and puts the link on the selected words. "Remove the link" shows only inside a link. "Back to the text" and the Escape key close the part and change nothing. Enter in the field sets the link and never saves the form | default |
| "Save" with the link part open | Counts as "Set the link" first. An address that fails its check stops the save and shows its error line; an empty field is ignored | default |
| A link in the editing area | A press puts the cursor there and opens no page | default |
| Paste | Keeps text, bold and allowed links. Line breaks become spaces | CONTEXT |
| Loading | The editor's code arrives with the page, before the library is shown. Opening a form never shows a second wait | default |

### The delete question

```
Acme Corp                                     [ Edit ] [ Move up ] [ Move down ] [ Delete ]
                                              (16px)
Delete “Acme Corp” with 2 roles and 9 bullets? You cannot undo this.
                                              (16px)
( Delete the job )  ( Keep it )               red button, tonal
● Deleting…                                   form message, 16px under the two buttons
```

It opens under the text and the action row of the item, which both stay. The red button is never where "Delete" was
pressed: the question stands between them, so a double press deletes nothing. The block is a `group` named by the
question. The numbers count what the page shows; for a job with no bullets, and a role with none, the text leaves them
out.

### The states of the page

| State | Title and sentence | Under them | Source |
|-------|--------------------|------------|--------|
| First load: the session is not known yet, or the library is asked | Shown | One status block, 24 px under the sentence: the muted dot and `load.loading`. One text for both waits. No heading, no empty text, no card, no skeleton | P2, default |
| The first load failed | Shown | The status block: the red dot and the shared text of the kind as an `alert`, the trace id line when there is one, and 16 px under it "Try again". It asks the request that failed, the session or the library. While it runs: `load.loading`, the trace id line stays, the button waits | P2, P3 |
| The library is empty | Shown | All three headings. Under each, 16 px lower, its own empty text and, 16 px under that, its add button: `profile.empty` with `profile.add`, `contacts.empty` with `contacts.add`, `work.empty` with `work.add`. No card. Each text leaves when its own list has an item | default |
| A role has no bullet | — | `bullet.empty` in the place of the bullets, above "Add a bullet" | default |
| Loaded | Shown | The layout above | CONTEXT |
| A change was saved, but the library could not be read again | Shown | The status block of a failed load, with the text `load.savedNotShown`, in place of everything under the sentence: rows that are known to be old are never shown (P3) | P3, default |
| The read after "Cancel" of a form that shows `gone.item` or `gone.parent` failed | Shown | The status block of a failed load, with the shared text of that failure. Never `load.savedNotShown`: nothing was saved | default |

---

## Interaction Contract

### The page and the library

| Behaviour | Contract | Source |
|-----------|----------|--------|
| Who sees it | A signed-in user. A visitor is sent to `/sign-in` with `/library` as the return address, and comes back after signing in | CONTEXT, P2 |
| Header | Signed in: "Library", "Account", "Sign out", in this order, before the language select. The link of the open page is underlined and has `aria-current="page"` | CONTEXT, default |
| Document title | Stays "Resume Constructor" | P2 |
| When the library is asked | Each time the page opens, and again after every change. Not on window focus and not on reconnect, so the page never moves by itself. An answer of an earlier visit to the page is not shown while the new one is awaited | P2, default |
| After a change went well | The app reads the library again. The form or the question stays, with its progress text, until that answer is there; then it closes and the page shows the answer, in one step. For a move see "Moving an item" | CONTEXT, P3 |
| The library is read again while a form is open | The form keeps its typed values and the version it was opened with; only "Save mine over it" carries the version just read. It happens when a form is opened while a move still runs. When the answer no longer holds the item of the form, or the job or role a new item belongs to, the form shows `gone.item` or `gone.parent`, focus stays where it is, and the answer is not put on the page before "Cancel", so the form keeps its place; a move that was refused by the same answer puts the old order back and shows no text of its own. An open delete question whose item is gone closes, and focus that was in it goes to the heading of the list | CONTEXT, default |
| What is shown | What the server answered, not what was typed: spaces may be joined, an address may have `https://` in front | CONTEXT |
| Another account | One rule for every answer. It starts when the session answer names another account, and when **any** answer of the library has a `libraryId` that is not the one on the page. The page drops everything at once, an open form with its text and an open question included; no message is shown and the announcement region stays empty, so no result of the old page is said; focus goes to the page title; the load block shows `load.loading` while the app asks the session again and loads the library of that account. A session that is signed out, or an answer that fails, is handled as on a first load | CONTEXT |
| A page that needs a session opens | The app asks the session again, each time, and shows no data of a user before that answer: the title is there at once, and the load block holds `load.loading`. The requests for the data may run beside it. So a tab that still knows the last account never shows the data of the next one under its name. A session request that fails is handled as on a first load (added after the code review) | CONTEXT |
| The browser shows the tab again | The app asks the session again, each time, and keeps what it shows until the answer is there. The same user, and a request that fails: nothing changes, an open form keeps its text and nothing is said. Another user: the page starts anew with that user's data. No user: the sign-in page. The library itself is not asked again (added after the security audit) | default |
| A `404` to any change | It can mean two things: the item is gone, or the browser is signed in to another account. So nothing is said about the item before the account is known. A delete and a move read the library at once, and its `libraryId` tells. An edit and an add, after which the library is not read, ask the session first, while the message keeps `form.saving`. Only when the account is the same do the rows of the refusal table below hold. A session answer that cannot be read counts as the same account for `gone.item` and `gone.parent`: the text stays, and the read after "Cancel" checks the `libraryId` again | CONTEXT, default |
| The browser shows a kept page (Back from another site) | Every answer is dropped and asked again (code), an open form goes too: it may be another person's page by now | code, P3 |

### One thing is open at a time

- The page holds at most one open form or one open delete question.
- A form is **changed** when a field differs from what it held when it opened. A link part with a typed address counts.
  A form that shows `gone.item` or `gone.parent` counts as changed too, also when nothing was typed in it.
- Pressing "Edit", "Delete", "Move up", "Move down" or an add button elsewhere closes an open question or an unchanged
  form, and does what was pressed.
- While the open form is changed, such a press does nothing else than this: the message of the open form shows
  `form.finishFirst` as an `alert`, a new one for each press, focus goes to its "Save", and the page is scrolled so that
  the message and "Save" are both in the window. Nothing typed is ever lost by pressing another button of the page.
- When the open form shows the two choices of a conflict, `gone.item` or `gone.parent`, the text of its message stays
  and is announced again in place of `form.finishFirst`, and focus goes to "Cancel": "Save" cannot be used there.
- Pressing "Delete" again while its question is open puts focus back on the question.
- "Cancel" closes the form at once and drops what was typed, without a question. The Escape key does not cancel a form.
- The language select works with a form open: the texts change and what was typed stays.

### Leaving the page with unsaved text

| Way out | Contract | Source |
|---------|----------|--------|
| A link of the app, and the browser's Back | Held while the open form is changed, also while its request runs: the page stays, and the form does what it does for a press elsewhere (above). While the request runs the message keeps `form.saving` | default |
| Reload, closing the tab, another site | The browser's own question (`beforeunload`), set only while the open form is changed. Its words are the browser's | default |
| "Sign out" | Never held and never asks (P2): signing out must always work. What was typed is lost | P2, default |
| The move of a guard | Never held, see "When the session ends" | P2 |

### When the session ends with a form open

The rule of Phase 2 holds without a change: a `401` with the code "not signed in" makes the app ask the session again;
while it asks, the form and what was typed stay, its message keeps the progress text and "Save" waits. When the answer
says "signed out", every cached answer with user data is dropped and the guard moves to `/sign-in` with `/library` as
the return address. No message is shown, the move is not held, and **what was typed is lost**: a text of a signed-out
person must not stay on the screen of a shared computer, nor wait there for the next person. After signing in the user
is on `/library` with the saved library and no open form. When the session answer names the same
account after all, or cannot be read, the form shows the shared text `failed` with the trace id line, and the button
that was pressed works again. An open delete question follows the same rule.

### Saving a form

| Step | Contract | Source |
|------|----------|--------|
| Submit | Enter in a field and a press on "Save" both submit. The unchanged form of a stored item sends nothing: it closes as after "Cancel". The form of a new item is always checked, so "Save" on an empty one shows which fields are missing (changed after plan 17: closing without a word looked like a save) | P2, CONTEXT |
| Checks in the browser | On submit only, never while typing or on leaving a field. Each failed field gets its error line and focus goes to the first of them; the alert rule for a field that already has focus is the one of Phase 2. A line leaves when its field changes | P2 |
| While it runs | The form message holds `form.saving` (a delete: `form.deleting`), the form has `aria-busy="true"`, and every button of the page under the title has `aria-disabled="true"` and ignores a press. The fields stay editable, and "Bold", "Link" and the link part of a bullet belong to its field, so they work too (made clear after the code review). Header and footer are not touched | P2, P3 |
| Went well | See "After a change went well" and "Where focus goes" | CONTEXT |
| Went well, and a field was changed while it ran | The form stays open with what the fields hold now, and its message shows `form.changedSince` as a `status`. The page behind it shows the answer, "Save" and "Cancel" work again, focus stays where it is, and nothing is announced beside that message. From now on the form edits the stored item with the version just stored: the form of a new item becomes the form of the item that was made, so a second "Save" never adds it twice. "Cancel" drops only what came after the save. When the values are the same as the ones that were sent, the row above holds. When the library cannot be read after the save, the page says so in place of the list, as after every save, and the later text goes with the form (added after the code review) | CONTEXT |
| Field errors of the server | On their fields, with the same texts; a number in a text is the server's. `role.title` and the like belong to the fields under "First role". An error for a field the form does not have: `failed` with the trace id line | P2, CONTEXT |
| The answer is in sight | When a message of a form appears after a request (a failure, a conflict with its two choices, `gone.item`, `gone.parent`, `form.changedSince`), the page scrolls as little as it takes to show it. A conflict is shown whole when the window has the height for it; otherwise its text is shown from its first line. The same holds for the message of a delete question and of a move. Focus does not move for it. A field error needs nothing: focus goes to the field. The button that was pressed may move then, but only after the answer (added after the review of the screens) | default |
| A failed request | The four kinds show their Phase 1 texts with the trace id line. The button that was pressed works again and is the retry: "Save", or "Save mine over it" while the two choices of a conflict are shown ("Save" stays unavailable then). Nothing typed is lost. "Too many attempts", should a route ever answer it: its Phase 2 text | P1, P2 |
| Enter while "Save" is unavailable | Sends nothing, like a press on "Save" | default |
| No room | The code for a full list or library: `problem.full`, with the two limits of the app's constants, written in the number format of the language | CONTEXT |

Which check shows which text:

| Field | Empty | Too long | Otherwise wrong |
|-------|-------|----------|-----------------|
| Full name, company, role title, label of a contact | `fieldError.nameRequired`, `companyRequired`, `titleRequired`, `labelRequired` | `fieldError.tooLong` (200) | `fieldError.character` |
| Location, description | — | `fieldError.tooLong` (200, 300) | `fieldError.character` |
| E-mail address | `fieldError.emailRequired` | `account:fieldError.emailInvalid` | `account:fieldError.emailInvalid` |
| Phone number | `fieldError.phoneRequired` | `fieldError.tooLong` (50) | `fieldError.character` |
| Link address of a contact | `fieldError.linkRequired` | `fieldError.tooLong` (1,000) | `fieldError.contactLinkInvalid` |
| Link address in a bullet | `fieldError.linkRequired` | `fieldError.tooLong` (1,000) | `fieldError.bulletLinkInvalid` |
| Start year (also for an error on the start) | `fieldError.startRequired`, also when only the month is chosen | — | `fieldError.yearInvalid` |
| End year (also for an error on the end) | `fieldError.endRequired`, when "I work here now" is not ticked | — | `fieldError.yearInvalid` when the year is no number from 1900 to 2100, else `fieldError.endBeforeStart` |
| Bullet | `fieldError.bulletRequired` | `fieldError.tooLong` (2,000) | `fieldError.bulletTooMixed` for more than 80 runs or 4,000 characters with the addresses; else `fieldError.character` |

Any other field code shows `account:fieldError.unknown`.

### A change that is refused because the library moved on

Two tabs or two devices. The meanings are fixed; the names of the codes are the plan's choice.

| Refused | What the user sees | What the buttons do | Source |
|---------|--------------------|---------------------|--------|
| **Edit, `409`**: the item was changed since the form opened. Also the first save of the profile ("Add your profile"), when another tab made the profile meanwhile | The form keeps what was typed. The app reads the library again (the message keeps `form.saving`), then the message shows `conflict.changed` as an `alert`; 16 px under it the **conflict block**: the line `conflict.savedNow`, the stored item as its normal text, without actions, and 16 px under that the two tonal buttons | "Save" stays in its place and is unavailable, described by the message: a second fast press must not save over the other text. "Use the saved text" closes the form and shows the stored item. "Save mine over it": see the next table. "Cancel" works as always | CONTEXT, default |
| Edit, `409`, and the stored item says exactly what the form says | Nothing to choose: the form closes as after a save. It is the usual end of a save whose answer was lost | — | default |
| **Edit, `404`**, or an edit refused with `409` whose item is missing from the read after it: the item is gone | The form stays where it is and keeps what was typed; the message shows `gone.item` as an `alert`. A conflict block that was shown leaves | "Save" is unavailable. "Cancel" reads the library again: the message shows `load.loading` and the buttons wait, then the form closes and the item leaves the page in one step. No answer without the item is put on the page before that, so the form keeps its place | CONTEXT, default |
| **Add, `404`**: the job or the role it belongs to is gone | The same, with `gone.parent` | The same | CONTEXT, default |
| **Save of the profile, add of a contact or a job, `404`**: the library on the screen is not the one of the account that is signed in now | The app asks the session again; the message keeps `form.saving`. The answer names another account, so the rule "Another account" drops the page with the form and loads the library of that account. What was typed is lost: it belongs to another person | "Save" waits. When the session answer names the same account after all, or cannot be read: `failed` with the trace id line, and "Save" works again. There is no `gone.parent` here: nothing these three belong to can be deleted | CONTEXT |
| **Delete, `409`**: the item was changed | The library is read again, the item shows its new text, the question stays and its message shows `conflict.deleteChanged` as an `alert` | The red button works and now carries the version just read | CONTEXT, default |
| **Delete, `404`**, or a delete refused with `409` or as the last role whose item is missing from the read after it | The library is read again (the message keeps `form.deleting`). When the answer has the same `libraryId`, what the user wanted is so: the same as after a delete that went well, `announce.deleted` included. When it has another one: "Another account", and nothing is said to be deleted | The red button waits | CONTEXT, default |
| **Delete, last role of a job** | The library is read again; the question stays with `problem.lastRole` as an `alert` | The red button is unavailable while the role is the only one. "Keep it" closes the question | CONTEXT |
| **Move, `409` or `404`**: the list has other items now, or its job or role is gone | The library is read again. When the answer has the same `libraryId`, the list shows the stored order and the text `conflict.listChanged` is an `alert`, both in one step. Its place: under the action row of the moved item; when that item is gone, 16 px under the heading of the list; when the job or role of the list is gone too, 16 px under the nearest thing around it that is still there, which is the company, else "Work experience" | The move buttons work again | CONTEXT, default |

"Heading of the list" means "Contacts", "Work experience", the company for its roles, and the role title for its
bullets.

"Save mine over it" sends the typed values with the version just read. The conflict block, with the saved text and both
buttons, stays on the page through all of this:

| "Save mine over it" | What the user sees | Focus |
|---------------------|--------------------|-------|
| Runs | The message shows `form.saving`; both buttons wait with `aria-disabled="true"`, as every button of the page does | Stays on "Save mine over it" |
| Saved | The form closes, as after every save | "Edit" of the item |
| A check of the browser fails | Nothing is sent and the message stays; the error line shows on its field | The first field with an error |
| A field error of the server | The error line shows on its field, and the message shows `conflict.changed` again | The first field with an error |
| `409` again | The library is read again; the message shows `conflict.changed` as a new `alert` and the block shows the item just read. When that item now says what the form says, the form closes as after a save | Stays on "Save mine over it", which is the retry with the version just read |
| A failed request, or a failed read after a `409` | The message shows the shared text with the trace id line; the block shows the item of the last read | Stays on "Save mine over it", which is the retry with the version of the last read |
| `404`, or the item is missing from the read after a `409` | The state `gone.item`; the block leaves | "Save", which is unavailable |

"Save" stays unavailable in every row but the second.

**When the read after a refusal fails** (after any refusal, of an edit, a delete or a move), nothing is said about the
item: the shared text of that failure, with the trace id line, stands where the text of the refusal would stand, and the
button that was pressed works again. An edit keeps its form and a delete its question; a move puts the old order back.
The read after "Cancel" of `gone.item` or `gone.parent` is the one exception, see "The states of the page".

### Moving an item

- A press moves the item by one place. The new order is on the page at once; the request carries the ids of the whole
  list in the new order.
- While it runs, the move buttons of that list have `aria-disabled="true"` and ignore a press. Nothing else waits, and
  no progress text is shown.
- Went well: the new place is announced. When the read after it fails nothing is shown, because the page already shows
  the stored order.
- A failed request: the list goes back to its old order, and in the same step the shared text of the kind, with the
  trace id line, is an `alert` 16 px under the action row of the item.
- A form or a question may open while a move still runs. The alert of the move then keeps its place under the moved
  item. When the open form or question is on that very item, the alert stands 16 px under the message of the form or
  question. In the same step the page is scrolled by the height that came or went above the open form, so the form stays
  where it is on the screen; the same holds for the order and the items that come with the read after a move. A page too
  short to scroll is the known limit.
- The message of a move leaves when the same list is moved again, when a form or a question opens or closes after it
  came, and when the page is left.

### Where focus goes

| After | Focus is on | Source |
|-------|-------------|--------|
| The page is reached by a link or a move of the app | The page title (P2). On a first load: nowhere | P2 |
| "Try again" went well | The page title | P2 |
| Another account: the page dropped everything | The page title | CONTEXT |
| "Edit" or an add button opened a form | Its first field; in the bullet form the editing area, with the cursor at the end of the text. The cursor is in the window, also in a text that is higher than the window (added after the review of the screens) | default |
| **Add, saved**: a contact or a bullet | The add button of that list, which is back in its place: the next step is often another one | default |
| **Add, saved**: a job or a role | The name of the new job or role (its heading): the next step is under it | default |
| **Save of an edit**, and the first save of the profile | The "Edit" button of that item | default |
| **Cancel** of an edit / of an add | The "Edit" button of the item / the add button. "Cancel" of "Add your profile" when there is a profile by now, after a conflict or for any other reason: "Edit" of the profile | default |
| **Cancel** after `gone.item` or `gone.parent` | It stays on "Cancel" while the library is read. An answer with the same `libraryId`: the heading of the list, or of the nearest thing around it that is still there. An answer with another one, and a read that fails: the page title | default |
| "Delete" opened the question | The question itself, so it is read; Tab reaches the red button, then "Keep it". A second Enter does nothing | default |
| "Keep it" | The "Delete" button of the item; when it has none any more, as after the refusal of the last role, its "Edit" button | default |
| **Delete, done** | The heading of the list; when that is gone too, the nearest thing around it that is still there. Never another "Delete". The heading is in the window (added after the review of the screens) | P3, default |
| **A refused or failed delete** | It stays on the red button, also while that is unavailable | P2, P3 |
| **Move up, move down** | The pressed button, also when it has become unavailable at the end of the list. The app sets focus again after the move, because moving an element in the page can drop it, and the button is scrolled into view | CONTEXT |
| A move that was refused or failed | The pressed button. When it is gone: the heading of the list; when that is gone too, the nearest thing around it that is still there | default |
| The answer of any move, when the user has gone on | Focus moves as above only when it is still on the pressed button or was lost with it. Else it stays where the user put it, such as in a form opened meanwhile | default |
| **A refused save**: field errors, of the browser or the server | The first field with an error | P2 |
| **A refused save**: every problem in the message (`409`, `404`, no room, a failed request) | It stays on "Save", also while "Save" is unavailable. Known limit: Safari gives a button no focus when it is pressed with the mouse, so focus is nowhere then, as on every page of the web in that browser | P2, P3 |
| "Use the saved text" / "Save mine over it", saved | The "Edit" button of the item; after "Add your profile", "Edit" of the profile | default |
| "Save mine over it", not saved | "Save mine over it", or the first field with an error, or "Save" when the item is gone: see its table | default |
| A press elsewhere, or a link, while the form is changed | "Save" of the open form; "Cancel" when the form shows the two choices, `gone.item` or `gone.parent` | default |
| The library could not be read after a change that was saved | The page title | P3 |
| "Set the link", "Remove the link", "Back to the text", "Bold" | The editing area, with the selection it had | default |

The headings that take focus (`tabIndex={-1}`) are never a stop of the Tab key, and show the global ring by the
browser's own rule. Their box is as wide as their text (review). This holds for the page title too (review of the screens).

Tab order follows the reading order: in an item the links of its text, then "Edit", "Move up", "Move down", "Delete",
then an open question. In a form the fields, "Save", "Cancel", and after a conflict the two choices. In the bullet form
"Bold", "Link", the editing area, the link part, "Save", "Cancel".

Keyboard use is proved by tests in a browser: a job with its role added, a bullet added with bold text and a link, a
bullet moved twice with focus still on the button, and a contact deleted, each with the keyboard alone.

### What is announced, and where the live regions stand

| Region | Where it stands | What it says |
|--------|-----------------|--------------|
| The announcement region: one `status`, hidden from sight | Directly after the page title, from the first render, in every state of the page. It takes no room | `announce.added`, `announce.saved`, `announce.deleted`, `announce.moved`, `announce.movedBullet`, `announce.savedTextKept`. It is emptied when the next button is pressed, so the same text twice is announced twice. `announce.deleted` after a `404` is written only when the read after it has the same `libraryId`. It stays empty when the page drops to another account |
| The `status` of the load block | In the block under the sentence, while no library is shown: on the first load, after a failed read and after a change of the account | `load.loading` |
| The `alert` of the load block | Beside it, a new element for every failure | The four request texts, `load.savedNotShown` |
| The `status` of the open form or question | 16 px under its buttons, from the moment it opens | `form.saving`, `form.deleting`, and `load.loading` after "Cancel" of a gone item |
| The `alert` of the open form or question | Beside it, a new element for every answer and for every held press | `form.finishFirst`, the texts of `conflict.*`, `gone.*` and `problem.*`, the request texts |
| The `alert` of a field | The error line under the field, only when focus was already on that field (P2) | The field's error |
| The `alert` of a move | Under the action row of the moved item; under the open form or question when that is on the item; under the nearest heading still there when the item is gone. Added only when a move is refused or fails. At rest an item holds no live region | `conflict.listChanged`, the request texts |

Not announced by a region, because focus reads it: an opened form (its first field, inside a form with a name), the
delete question, an error line whose field takes focus. The trace id line is outside every region (P2). Opening the
page with a library announces nothing but the title.

### No message moves a control that is about to be pressed

- Every message of a form or a question stands under its buttons, so "Save", "Cancel", the red button and "Keep it"
  never move when a text comes or goes. The two choices after a conflict stand under the message and appear
  together with it, in one step. While they are shown the message never gets lower than it was, so "Save mine over it"
  stays when its message turns into `form.saving`. A longer text, and another saved text after a second `409`, push it
  down: known limits.
- The error line of a field does push what is under it. It comes only on submit and leaves only while its field is
  edited. No check runs on leaving a field, so a press on "Save" never finds "Save" moved.
- What is under an open form or question moves when its message comes. At that moment the other buttons wait, or focus
  was just sent to the form.
- The message of a move stands under the action row of the item, so the four buttons of that item stay. It comes in the
  same step as the order that is put back, and an open form stays in its place on the screen ("Moving an item").
- Going well shows no visible message, so nothing moves after a change but the changed list itself.
- "Try again" stands under its message. The trace id line stays while it runs (P3), and the known limit of Phase 3
  remains: it moves by the difference when the two texts take a different number of lines.
- The library is read again only after a change or "Cancel" of a gone item, never by itself while the user reads.

### Long texts and narrow windows

- At a window width of 320 px the page has no sideways scroll, in English and in Spanish, at rest, with each form open,
  with the link part open, with the delete question and with a conflict shown. A card leaves 238 px for its content, a
  bullet 222 px.
- Every text a user typed wraps and may break anywhere (`overflow-wrap: anywhere`), and every flex or grid child that
  holds one has `min-width: 0`: a name, a company of 200 characters with no space, a role title, a label, a location, a
  description, an address of 1,000 characters, a bullet and its links, the text in the editing area, and the same texts
  inside the delete question and the conflict block. `PageTitle` gets the same rule.
- Nothing is cut, clipped, folded or shortened. A bullet of 2,000 characters is shown whole.
- Under 960 px the action row is under the text and wraps into two rows at 320 px. Two buttons of a form that do not fit
  side by side wrap with an 8 px row gap. Each button label fits 222 px on one line; the longest is "Eliminar el
  contacto".
- A select is as wide as its column and never wider than it.
- An input shows a long text on one line and scrolls inside itself, as the browser does.
- Texts in another writing direction, emoji and texts that look like code are shown as typed: text from a user is
  shown with `dir="auto"` and never read as markup or as a placeholder of the translation library.

### Changes to the earlier contracts

Stated openly, so nothing is changed by accident. Everything else of the three contracts stands.

| Earlier | From this phase on | Why |
|---------|--------------------|-----|
| `Button` `outlined`: 34 px, side padding 14 px, 14 px text, `--surface-2` background; no screen used it | 36 px through `size="compact"`, side padding 8 px, 13 px text, `--surface` background. The unavailable look (`--surface-2`, `--muted`) does not change and now differs from the look at rest | Three text sizes stay three; an unavailable button must not look like a working one (Phase 3 review) |
| `Button` has three variants | A fourth, red, for the button that confirms a delete | First destructive action |
| Destructive: none used | `--red` as a button background | The same |
| "No card, no panel" on the earlier screens | Cards on `/library`, in the look of the draft note | A page with five kinds of things needs groups |
| "No required word: every field is required" | A field that may stay empty says "(optional)" | The first optional fields |
| Form column 400 px | The bullet form is 560 px wide | A bullet is a paragraph |
| A result that went well is written in the form message with the green dot | On `/library` the changed item shows it, and a hidden region announces it. The form is gone by then | A visible text would move the list |
| The trace id line stands under the four request texts only | Also under `load.savedNotShown` | It stands in for a request text |
| Header, signed in: "Account", "Sign out" | "Library", "Account", "Sign out" | CONTEXT |
| Ten routes | Eleven; `/library` is a return address | CONTEXT |
| Rows 71 and 73 of the privacy policy | New texts, and a new version name in the app's constant and the backend setting together | The product stores a library and its history (CONTEXT) |
| `PageTitle` sets no rule for long words | `overflow-wrap: anywhere` | Phase 2 review, fix 6 |
| The blue border under the pointer: an input and the language select | Also the new select field, the editing area and a compact outlined button. The count of five accent uses does not change | The same kind of edge on the new controls; `Button` has this rule for `outlined` already (code) |
| Only the document links of the consent label open a new tab; every other link stays in the tab | The links in a bullet and in a contact open a new tab, with `noopener noreferrer` | They leave the app, and the library page stays open (CONTEXT) |
| While a request runs, a message under its control says so | A move shows no progress text and no `aria-busy`; its move buttons wait | The new order is on the page at once and says it. A text that comes and goes under the item would move everything below it twice for each press |

---

## Copywriting Contract

Every text lives in the translation files, in English and in Spanish; none is a literal in a component. Spanish is one
neutral variant under `es`, with the informal "tú". The texts are drafts (`.planning/QUESTIONS.md`, entry 100).

| Element | Copy |
|---------|------|
| Primary CTA | The add buttons are the way in: "Add your profile" / "Añadir tu perfil", "Add a contact" / "Añadir un contacto", "Add a job" / "Añadir un empleo", "Add a role" / "Añadir un puesto", "Add a bullet" / "Añadir una viñeta". The filled button of an open form is "Save" / "Guardar" (CONTEXT names it) |
| Empty state heading | The heading of each part stays: "Profile", "Contacts", "Work experience" |
| Empty state body | One per part, each with the next step: `profile.empty`, `contacts.empty`, `work.empty`, `bullet.empty` |
| Error state | Each a problem and a way out: the four request texts of Phase 1, `load.savedNotShown`, the texts of `fieldError.*`, `conflict.*`, `gone.*` and `problem.*` |
| Destructive confirmation | Delete a job, a role, a contact or a bullet: a question in the item that names what goes with it and says that it cannot be undone (`delete.*`), a red button that names the thing ("Delete the job"), and "Keep it" |

### All texts of this phase

File is the translation file: `common`, `legal`, or the new `library`. The numbers continue those of Phase 3, which
ended at 113; the last two rows keep the numbers of Phase 2 and take the place of the texts there.

| # | File | Key | Element | English | Spanish |
|---|------|-----|---------|---------|---------|
| 114 | common | `header.library` | Header link, signed in | Library | Biblioteca |
| 115 | library | `page.title` | Page title | Your library | Tu biblioteca |
| 116 | library | `page.sentence` | Sentence under the title | Enter your experience here once. Each item has its own Save button, and nothing is saved before you press it. | Escribe aquí tu experiencia una sola vez. Cada elemento tiene su propio botón Guardar, y nada se guarda hasta que lo pulsas. |
| 117 | library | `load.loading` | Load block: waiting | Loading your library… | Cargando tu biblioteca… |
| 118 | library | `load.savedNotShown` | Load block: saved, but not read again | Your change is saved, but your library could not be loaded again. Try again. | Tu cambio está guardado, pero no se pudo volver a cargar tu biblioteca. Vuelve a intentarlo. |
| 119 | library | `profile.heading` | Heading | Profile | Perfil |
| 120 | library | `profile.empty` | Empty text | No name yet. Your name and your location stand at the top of every resume. | Aún no hay nombre. Tu nombre y tu ubicación van al principio de cada currículum. |
| 121 | library | `profile.add` | Add button; title of the first profile form | Add your profile | Añadir tu perfil |
| 122 | library | `profile.edit` | Title of the profile form | Edit profile | Editar perfil |
| 123 | library | `contacts.heading` | Heading | Contacts | Contactos |
| 124 | library | `contacts.empty` | Empty text | No contacts yet. Add an e-mail address, a phone number or a link. | Aún no hay contactos. Añade un correo electrónico, un número de teléfono o un enlace. |
| 125 | library | `contacts.add` | Add button | Add a contact | Añadir un contacto |
| 126 | library | `contacts.new` | Form title | New contact | Nuevo contacto |
| 127 | library | `contacts.edit` | Form title | Edit contact | Editar contacto |
| 128 | library | `contactKind.email` | Kind of a contact | E-mail | Correo electrónico |
| 129 | library | `contactKind.phone` | Kind of a contact | Phone | Teléfono |
| 130 | library | `contactKind.linkedIn` | Kind of a contact | LinkedIn | LinkedIn |
| 131 | library | `contactKind.gitHub` | Kind of a contact | GitHub | GitHub |
| 132 | library | `contactKind.website` | Kind of a contact | Website | Sitio web |
| 133 | library | `contactKind.other` | Kind of a contact, in the select | Other | Otro |
| 134 | library | `work.heading` | Heading | Work experience | Experiencia laboral |
| 135 | library | `work.empty` | Empty text | No jobs yet. Add a job with its first role, and then the bullets that say what you did. | Aún no hay empleos. Añade un empleo con su primer puesto y después las viñetas que cuentan lo que hiciste. |
| 136 | library | `work.add` | Add button | Add a job | Añadir un empleo |
| 137 | library | `job.new` | Form title | New job | Nuevo empleo |
| 138 | library | `job.edit` | Form title | Edit job | Editar empleo |
| 139 | library | `job.firstRole` | Line above the role fields of a new job | First role | Primer puesto |
| 140 | library | `role.add` | Add button | Add a role | Añadir un puesto |
| 141 | library | `role.new` | Form title | New role | Nuevo puesto |
| 142 | library | `role.edit` | Form title | Edit role | Editar puesto |
| 143 | library | `bullet.empty` | Empty text of a role | No bullets yet. Say what you did in this role and what came of it. | Aún no hay viñetas. Cuenta qué hiciste en este puesto y qué resultado tuvo. |
| 144 | library | `bullet.add` | Add button | Add a bullet | Añadir una viñeta |
| 145 | library | `bullet.new` | Form title | New bullet | Nueva viñeta |
| 146 | library | `bullet.edit` | Form title | Edit bullet | Editar viñeta |
| 147 | library | `bullet.name` | Name of a bullet in the names of its buttons, not shown | Bullet {{number}} | Viñeta {{number}} |
| 148 | library | `field.fullName` | Field label; label of the value | Full name | Nombre completo |
| 149 | library | `field.location` | Label of the value in the profile | Location | Ubicación |
| 150 | library | `field.locationOptional` | Field label, profile and role | Location (optional) | Ubicación (opcional) |
| 151 | library | `field.contactKind` | Field label | Kind | Tipo |
| 152 | library | `field.contactLabel` | Field label, kind "Other" | Label | Etiqueta |
| 153 | library | `field.phone` | Field label | Phone number | Número de teléfono |
| 154 | library | `field.link` | Field label, contact and link part | Link address | Dirección del enlace |
| 155 | library | `field.company` | Field label | Company | Empresa |
| 156 | library | `field.description` | Field label | One-line description (optional) | Descripción en una línea (opcional) |
| 157 | library | `field.roleTitle` | Field label | Role title | Nombre del puesto |
| 158 | library | `field.startMonth` | Field label | Start month | Mes de inicio |
| 159 | library | `field.startYear` | Field label | Start year | Año de inicio |
| 160 | library | `field.worksHere` | Checkbox | I work here now | Trabajo aquí actualmente |
| 161 | library | `field.endMonth` | Field label | End month | Mes de fin |
| 162 | library | `field.endYear` | Field label | End year | Año de fin |
| 163 | library | `field.bulletText` | Field label | Text of the bullet | Texto de la viñeta |
| 164 | library | `month.none` | First choice of a month select | No month | Sin mes |
| 165 | library | `month.january` | Month | January | enero |
| 166 | library | `month.february` | Month | February | febrero |
| 167 | library | `month.march` | Month | March | marzo |
| 168 | library | `month.april` | Month | April | abril |
| 169 | library | `month.may` | Month | May | mayo |
| 170 | library | `month.june` | Month | June | junio |
| 171 | library | `month.july` | Month | July | julio |
| 172 | library | `month.august` | Month | August | agosto |
| 173 | library | `month.september` | Month | September | septiembre |
| 174 | library | `month.october` | Month | October | octubre |
| 175 | library | `month.november` | Month | November | noviembre |
| 176 | library | `month.december` | Month | December | diciembre |
| 177 | library | `date.monthYear` | A date with a month | {{month}} {{year}} | {{month}} de {{year}} |
| 178 | library | `date.range` | Dates of a role | {{start}} – {{end}} | {{start}} – {{end}} |
| 179 | library | `date.present` | In place of the end of a current role | present | actualidad |
| 180 | library | `format.group` | Name of the group of the two buttons, not shown | Text format | Formato del texto |
| 181 | library | `format.bold` | Button of the bullet field | Bold | Negrita |
| 182 | library | `format.link` | Button of the bullet field | Link | Enlace |
| 183 | library | `format.hint` | Hint line of the bullet field | Select words, then press Bold or Link. A bullet is one paragraph of at most {{max}} characters. | Selecciona palabras y pulsa Negrita o Enlace. Una viñeta es un solo párrafo de {{max}} caracteres como máximo. |
| 184 | library | `link.hint` | Hint line of a link address, contact and link part | Without https:// at the start, the app adds it. | Si falta https:// al principio, la aplicación lo añade. |
| 185 | library | `link.set` | Button of the link part | Set the link | Poner el enlace |
| 186 | library | `link.remove` | Button of the link part | Remove the link | Quitar el enlace |
| 187 | library | `link.back` | Button of the link part | Back to the text | Volver al texto |
| 188 | library | `action.edit` | Action row | Edit | Editar |
| 189 | library | `action.moveUp` | Action row | Move up | Subir |
| 190 | library | `action.moveDown` | Action row | Move down | Bajar |
| 191 | library | `action.delete` | Action row | Delete | Eliminar |
| 192 | library | `action.save` | Form, filled button | Save | Guardar |
| 193 | library | `action.cancel` | Form | Cancel | Cancelar |
| 194 | library | `action.keep` | Delete question | Keep it | Conservar |
| 195 | library | `form.saving` | Form message: waiting | Saving… | Guardando… |
| 196 | library | `form.deleting` | Message of the delete question: waiting | Deleting… | Eliminando… |
| 197 | library | `form.finishFirst` | Form message: another button or a link was pressed | This text is not saved yet. Save it or press Cancel first. | Este texto aún no está guardado. Guárdalo o pulsa Cancelar primero. |
| 198 | library | `count.roles_one` | Part of the question, one role | {{count}} role | {{count}} puesto |
| 199 | library | `count.roles_other` | Part of the question, other numbers | {{count}} roles | {{count}} puestos |
| 200 | library | `count.bullets_one` | Part of the question, one bullet | {{count}} bullet | {{count}} viñeta |
| 201 | library | `count.bullets_other` | Part of the question, other numbers | {{count}} bullets | {{count}} viñetas |
| 202 | library | `delete.jobWithBullets` | Question, job | Delete “{{name}}” with {{roles}} and {{bullets}}? You cannot undo this. | ¿Eliminar «{{name}}» con {{roles}} y {{bullets}}? No podrás deshacerlo. |
| 203 | library | `delete.job` | Question, job with no bullets | Delete “{{name}}” with {{roles}}? You cannot undo this. | ¿Eliminar «{{name}}» con {{roles}}? No podrás deshacerlo. |
| 204 | library | `delete.roleWithBullets` | Question, role | Delete “{{name}}” with {{bullets}}? You cannot undo this. | ¿Eliminar «{{name}}» con {{bullets}}? No podrás deshacerlo. |
| 205 | library | `delete.role` | Question, role with no bullets | Delete “{{name}}”? You cannot undo this. | ¿Eliminar «{{name}}»? No podrás deshacerlo. |
| 206 | library | `delete.contact` | Question, contact | Delete this contact? You cannot undo this. | ¿Eliminar este contacto? No podrás deshacerlo. |
| 207 | library | `delete.bullet` | Question, bullet | Delete this bullet? You cannot undo this. | ¿Eliminar esta viñeta? No podrás deshacerlo. |
| 208 | library | `delete.confirmJob` | Red button | Delete the job | Eliminar el empleo |
| 209 | library | `delete.confirmRole` | Red button | Delete the role | Eliminar el puesto |
| 210 | library | `delete.confirmContact` | Red button | Delete the contact | Eliminar el contacto |
| 211 | library | `delete.confirmBullet` | Red button | Delete the bullet | Eliminar la viñeta |
| 212 | library | `conflict.changed` | Problem: an edit was refused, 409 | This was changed in another tab or on another device after you opened it. Your text is not saved yet. Choose which one to keep. | Esto se cambió en otra pestaña o en otro dispositivo después de que lo abrieras. Tu texto aún no está guardado. Elige cuál conservar. |
| 213 | library | `conflict.savedNow` | Line above the stored item | Saved now | Guardado ahora |
| 214 | library | `conflict.useSaved` | Button | Use the saved text | Usar lo guardado |
| 215 | library | `conflict.saveMine` | Button | Save mine over it | Guardar lo mío |
| 216 | library | `conflict.deleteChanged` | Problem: a delete was refused, 409 | This was changed in another tab or on another device. Read it again above before you delete it. | Esto se cambió en otra pestaña o en otro dispositivo. Vuelve a leerlo arriba antes de eliminarlo. |
| 217 | library | `conflict.listChanged` | Problem: a move was refused, 409 or 404 | This list was changed in another tab or on another device. It is now shown as it is saved. Move the item again if you still want to. | Esta lista se cambió en otra pestaña o en otro dispositivo. Ahora se muestra como está guardada. Vuelve a mover el elemento si aún quieres hacerlo. |
| 218 | library | `gone.item` | Problem: an edit was refused, 404 | This is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel. | Esto ya no está en tu biblioteca, así que tu texto no se puede guardar. Copia lo que aún necesites y después pulsa Cancelar. |
| 219 | library | `gone.parent` | Problem: an add was refused, 404 | The job or the role this belongs to is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel. | El empleo o el puesto al que pertenece ya no está en tu biblioteca, así que tu texto no se puede guardar. Copia lo que aún necesites y después pulsa Cancelar. |
| 220 | library | `problem.lastRole` | Problem: the last role of a job | This is the only role of the job, so it cannot be deleted. Delete the whole job, or add another role first. | Este es el único puesto del empleo, así que no se puede eliminar. Elimina el empleo entero o añade otro puesto primero. |
| 221 | library | `problem.full` | Problem: the list or the library is full | There is no room for another item. A list can hold {{list}} items and the library {{library}}. Delete something you no longer need first. | No hay sitio para otro elemento. Una lista puede tener {{list}} elementos y la biblioteca {{library}}. Elimina primero algo que ya no necesites. |
| 222 | library | `fieldError.nameRequired` | Field error | Enter your name. | Escribe tu nombre. |
| 223 | library | `fieldError.companyRequired` | Field error | Enter the company. | Escribe la empresa. |
| 224 | library | `fieldError.titleRequired` | Field error | Enter the title of the role. | Escribe el nombre del puesto. |
| 225 | library | `fieldError.labelRequired` | Field error | Enter a label, such as Portfolio. | Escribe una etiqueta, como Portafolio. |
| 226 | library | `fieldError.emailRequired` | Field error | Enter an e-mail address. | Escribe un correo electrónico. |
| 227 | library | `fieldError.phoneRequired` | Field error | Enter a phone number. | Escribe un número de teléfono. |
| 228 | library | `fieldError.linkRequired` | Field error | Enter a link address. | Escribe la dirección del enlace. |
| 229 | library | `fieldError.contactLinkInvalid` | Field error | Enter a web address, such as https://example.com. | Escribe una dirección web, como https://example.com. |
| 230 | library | `fieldError.bulletLinkInvalid` | Field error | Enter a web address or an e-mail link, such as https://example.com or mailto:name@example.com. | Escribe una dirección web o un enlace de correo, como https://example.com o mailto:nombre@example.com. |
| 231 | library | `fieldError.bulletRequired` | Field error | Enter the text of the bullet. | Escribe el texto de la viñeta. |
| 232 | library | `fieldError.bulletTooMixed` | Field error | This bullet has too many bold parts and links. Use fewer of them. | Esta viñeta tiene demasiadas partes en negrita y demasiados enlaces. Usa menos. |
| 233 | library | `fieldError.tooLong` | Field error | This can have {{max}} characters at most. | Esto puede tener {{max}} caracteres como máximo. |
| 234 | library | `fieldError.character` | Field error | This text holds a character that cannot be saved. Delete the text and type it again. | Este texto contiene un carácter que no se puede guardar. Borra el texto y vuelve a escribirlo. |
| 235 | library | `fieldError.startRequired` | Field error | Enter the year you started. | Escribe el año en que empezaste. |
| 236 | library | `fieldError.endRequired` | Field error | Enter the year you finished, or tick “I work here now”. | Escribe el año en que terminaste o marca «Trabajo aquí actualmente». |
| 237 | library | `fieldError.yearInvalid` | Field error | Enter a year from {{min}} to {{max}}. | Escribe un año entre {{min}} y {{max}}. |
| 238 | library | `fieldError.endBeforeStart` | Field error | The end is before the start. Check both dates. | El fin es anterior al inicio. Revisa las dos fechas. |
| 239 | library | `announce.added` | Announced, not shown | Added. | Se añadió. |
| 240 | library | `announce.saved` | Announced, not shown | Saved. | Se guardó. |
| 241 | library | `announce.deleted` | Announced, not shown | Deleted. | Se eliminó. |
| 242 | library | `announce.moved` | Announced, not shown | {{name}}: now {{position}} of {{total}}. | {{name}}: ahora en el lugar {{position}} de {{total}}. |
| 243 | library | `announce.movedBullet` | Announced, not shown | Bullet: now {{position}} of {{total}}. | Viñeta: ahora en el lugar {{position}} de {{total}}. |
| 244 | library | `announce.savedTextKept` | Announced, not shown | The saved text is kept. | Se conservó el texto guardado. |
| 245 | library | `form.changedSince` | Form message: saved, but a field was changed while the save ran | What you wrote first is saved. What you changed after that is not saved yet. | Lo que escribiste primero está guardado. Lo que cambiaste después aún no está guardado. |
| 71 | legal | `privacy.s1Text` | Privacy, section 1: text (changed) | Your e-mail address, a protected form of your password when you have one (never the password itself), the identifier of your connected Google account when you have one (no name and no picture from Google), the interface language you chose, which version of each document you accepted and when, and a count of recent failed sign-ins. We also store what you enter in your library: your name, your location, your contacts and your work history. Earlier wordings and deleted items stay stored as the history of your changes until your account is deleted. | Tu correo electrónico, una forma protegida de tu contraseña si tienes una (nunca la contraseña misma), el identificador de tu cuenta de Google conectada si tienes una (ningún nombre ni foto de Google), el idioma de la interfaz que elegiste, qué versión de cada documento aceptaste y cuándo, y un recuento de los inicios de sesión fallidos recientes. También guardamos lo que escribes en tu biblioteca: tu nombre, tu ubicación, tus contactos y tu historial laboral. Los textos anteriores y los elementos eliminados se conservan como historial de tus cambios hasta que se elimine tu cuenta. |
| 73 | legal | `privacy.s2Text` | Privacy, section 2: text (changed) | To let you sign in, to send you the e-mails of your account, to keep your library so that you can build resumes from it, and to keep a record that you accepted these documents. | Para que puedas iniciar sesión, para enviarte los correos de tu cuenta, para conservar tu biblioteca y que puedas crear currículums a partir de ella, y para dejar constancia de que aceptaste estos documentos. |

### Texts that come back unchanged

From `common`: the four request texts (`request.failed`, `request.offline`, `request.timedOut`,
`request.invalidResponse`), `request.tryAgain`, `request.traceId`. From `account`: `field.email` (the label of an e-mail
contact's value), `fieldError.emailInvalid`, `fieldError.unknown`, `problem.rateLimited`. Whether the last four move to
`common` with the shared form code is the plan's choice; their words do not change, and a move adds no key to the count.

Rules for the texts:

- **Counts.** 132 new keys (rows 114 to 245: 131 in `library`, 1 in `common`) and 2
  changed keys of `legal` (rows 71 and 73): **134 keys in all**, each in two languages.
- **Placeholders** are the same in both languages. `{{name}}` is a text the user typed: it is shown as typed, also when
  it holds `{{x}}`, `$t(x)` or `<b>`. `{{roles}}` and `{{bullets}}` take the finished texts of `count.roles` and
  `count.bullets`. `{{list}}`, `{{library}}` and `{{max}}` are numbers in the format of the language. `{{total}}` is not
  called `count`, so the library does not look for a plural form.
- **Plural forms.** `count.roles` and `count.bullets` have the two forms `_one` and `_other` in both languages.
- **Names of buttons.** A button that is on the page many times has a name that says which item it belongs to: its own
  text, then the name of the item, joined through `aria-labelledby`, such as "Edit Acme Corp", "Delete Bullet 2",
  "Move up E-mail ana@example.com", "Edit Profile". The visible text comes first, so voice control finds it. "Add a
  role" is joined with the company and "Add a bullet" with the role title. A bullet is named by
  `bullet.name`, which is not shown.
- **`announce.moved`** takes the company, the role title, or the kind of the contact (for "Other" its label); a bullet
  has its own text.
- **Months** are written in lower case in Spanish, in the select too. They come from the translation files, not from the
  browser, so each language has one spelling.
- **"You cannot undo this"** is true until Phase 16 builds the undo; that phase changes the texts of `delete.*`.
- **Words.** Spanish says "empleo" for a job, "puesto" for a role and "viñeta" for a bullet. English says "kind" for the
  type of a contact.
- Sentences end with a full stop or a question mark; headings, labels, values and buttons do not. The ellipsis is the
  single character "…", the dash between two dates is "–" with a space on each side.

Roles and names a test can rely on: one heading of level 1 named by `page.title`; headings of level 2 named by
`profile.heading` and `work.heading`, of level 3 named by `contacts.heading` and by each company, of level 4 named by
each role title; a `group` per job and per role with the same names; the buttons by the rule above; a `form` named by
its title line; text boxes named by the field labels, a checkbox named by `field.worksHere`, selects named by
`field.contactKind`, `field.startMonth` and `field.endMonth`; a `group` named by the delete question; in the header a
link named by `header.library` inside the `navigation` landmark. The page always holds more than one `status`: a test
finds a message inside its form or group, or by its text.

---

## Defaults chosen without the owner

The owner answered no question in this run. Each open point was settled with the safest value; any of them can be
changed without touching the HTTP contract.

| # | Open point | Default taken |
|---|------------|---------------|
| 1 | The order and the look of the page | Profile, contacts, work experience; one card per job; no fourth text size |
| 2 | How many forms can be open | One form or one delete question; a changed form holds other presses |
| 3 | Leaving with unsaved text | Links and Back are held, reload and close show the browser's question, "Sign out" is never held |
| 4 | The session ends with a form open | The sign-in page, and the typed text is lost |
| 5 | The saved text after a conflict | Shown in full above the two choices; "Save" is unavailable until one is picked |
| 6 | "Use the saved text" | Closes the form; it does not put the saved text into it |
| 7 | An item that is gone | The form stays for copying; no "add it again" button |
| 8 | Focus after an add | The add button for a contact and a bullet, the new heading for a job and a role |
| 9 | Focus after a delete | The heading of the list |
| 10 | A change that went well | No visible message; a hidden text announces it |
| 11 | The only role of a job | It has no "Delete", and no sentence says why; the server's refusal has a text |
| 12 | "I work here now" in a new role | Not ticked: a role without an end must be said, not assumed |
| 13 | Enter in the bullet field | Saves, as in every field |
| 14 | A counter of characters | None; the check on "Save" says the limit |
| 15 | The cached library on a second visit to the page | Not shown; the page asks again and waits |
| 16 | The contact's link | Opens in a new tab; an e-mail address and a phone number are plain text |
| 17 | The wording of every new and changed text | The drafts of this contract (`QUESTIONS.md`, entry 100) |

For the owner's eye, as limits this contract accepts and does not hide: what was typed is lost when the session ends or
the user signs out; an add whose answer was lost (no connection, a timeout) may have been stored, so a second "Save" can
make the item twice, and the user deletes one; the numbers in the delete question count what the page shows, not what
another tab added a moment ago; the move buttons of a list look unavailable for the moment a move runs; a link in a
bullet opens a new tab and no text says so; when another tab of the same browser signs in to another account, a form
open here learns it only from the next answer about the session or the library, or from its own refused save, and its
text is lost then.

---

## UI Considerations

The state probe ran on the approved contract: 12 elements, 52 applicable considerations, all resolved. 50 of them have
an explicit truth in the table and 2 are dismissed with a reason. The copy of each state is in the Copywriting
Contract and is not repeated here.

| Element | Kind | States this contract fixes |
|---------|------|----------------------------|
| E1 Header link "Library" | nav | populated: before "Account", for a signed-in user only, underlined on its page. loading and error: the header rules of Phase 2. overflow and long-text: the row wraps at 320 px |
| E2 Load block of the library page: a status line with "Try again" | interactive-control | loading: one text for the session and the library, nothing else under the sentence. error: the four request kinds with the trace id line and the button, also after "Cancel" of a gone item; `load.savedNotShown` after a saved change. long-text: wraps inside 560 px |
| E3 Profile: name and location, with "Edit" | static-content, interactive-control | empty: its text and "Add your profile". partial: a location that is not entered is left out with its label. long-text and overflow: wraps and breaks anywhere. loading and error: nothing of it is drawn before the library is there; the load block (E2) stands in its place |
| E4 List of contacts | list-collection | empty: its text and the add button. populated: kind, value, four actions, in the user's order. zero-one-many: with one item no move buttons; up to 200 items on the page, with no paging. error: a move that failed. loading: the moved order at once. partial: a label only for "Other". overflow: an address of 1,000 characters breaks anywhere |
| E5 List of jobs, each with a list of roles | list-collection | empty: its text and "Add a job"; a job always has a role. populated: one card per job. zero-one-many: one job or one role has no move buttons, and one role has no "Delete". partial: no description, no location, no end ("present"), a year without a month. error and loading: as E4. overflow: long names wrap in the card |
| E6 List of the bullets of a role | list-collection | empty: its text and "Add a bullet". populated: bold and links as they will print. zero-one-many, error, loading: as E4. overflow: 2,000 characters are shown whole. partial: dismissed, a bullet has one required field and cannot be half filled |
| E7 Forms of the profile, a contact, a job and a role | form | empty: a new form with empty fields, "E-mail" chosen, the box not ticked. partial: checks on "Save" only, an error line per field. loading: `form.saving`, all buttons of the page wait, the fields stay editable. error: field errors, no room, the four kinds, changed elsewhere (two choices, which stay through a retry), gone (copy and cancel), another account (everything dropped), held by unsaved text. long-text: messages wrap inside the form |
| E8 Bullet form: the editing area with "Bold", "Link" and the link part | form, interactive-control | empty: an empty area with its hint. partial: "Link" unavailable with nothing selected; a wrong address stops the save. loading and error: as E7. long-text: the area grows and never scrolls inside itself |
| E9 Delete question | interactive-control | populated: names the item and counts what goes with it. loading: `form.deleting`. error: changed elsewhere, last role, the four kinds; already gone counts as done once the library is known to be the same. long-text: the name wraps inside 560 px |
| E10 Move buttons | interactive-control | loading: the move buttons of the list wait. error: the order goes back with a text under the item; the list, or the job or role around it, changed elsewhere. Also fixed: unavailable at the ends, focus stays, the place is announced. long-text: the labels are fixed words of at most nine letters; the button row wraps at 320 px |
| E11 Announcement region | static-content | empty: at rest and after the next press. long-text: a long name is read whole. overflow: dismissed, the region is hidden from sight and takes no room |
| E12 Privacy page: two changed paragraphs and a new version name | static-content | overflow and long-text: wraps inside 560 px |

---

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|----------|-------------|-------------|
| none | none | not applicable — no component registry is initialized or used, and no third-party block enters this phase |

The design system is manual: CSS Modules, the tokens of `global.css` and the app's own `shared/ui`. The editor packages
(Tiptap, pinned to `3.35.1` by CONTEXT) are an npm dependency and not a registry block: they bring no visual component,
and their own style injection is switched off. CONTEXT asks for a proof of the package before the editor is built and
names two fallbacks; neither changes this contract, except that the last one, a plain text field with the two buttons,
cannot show bold words as bold while typing.

---

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS
- [x] Dimension 7 Inventory Provenance: PASS

**Approval:** approved 2027-01-01, after one round of corrections
