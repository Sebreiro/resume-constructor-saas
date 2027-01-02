# Phase 5 — UI Review

**Audited:** 2027-01-02, commit `6b12765`
**Baseline:** `05-UI-SPEC.md` (approved design contract), on top of `04-UI-SPEC.md`, with the decisions of
`05-CONTEXT.md`
**Screenshots:** captured in Chromium and WebKit, in English and Spanish
**Interaction captures:** captured (forms, failures, refusals, links, keyboard, driven by a script)

Method: a throwaway Playwright script drove the real backend and the built app. Five libraries were filled: empty, one
item per section, a usual one (two or three items per section), a large one (701 buttons) and one with the longest
texts. Each was measured at 320, 414, 640, 768, 960 and 1200 px. 640 px stands for 200 percent zoom of 1280 px. The
add form, edit form and delete question of each of the nine kinds went through every state at 1280 by 720 and 320 by
568 px. The conflicts and the gone group came from real changes in a second tab; failed requests were cut off in the
browser. Everything was measured; about 50 pictures were looked at, the rest was not. Code paths are relative to
`src/frontend/user-app/src`.

Two later decisions are taken as right: a save takes no focus from a button the user went to, and the page may stand
one pixel off after a form closes.

Severity: **blocker** stops a user from finishing a task; **major** should be repaired; **minor** is small.

---

## Pillar Scores

| Pillar | Score | Key Finding |
|--------|-------|-------------|
| 1. Copywriting | 4/4 | All 122 new and changed texts match the contract in both languages |
| 2. Visuals | 3/4 | In a wide window a text stands 6 px higher than the buttons of its own row |
| 3. Color | 3/4 | Only tokens, lowest contrast 5.46:1; with forced colors unavailable buttons look like working ones |
| 4. Typography | 3/4 | A section heading looks like the names inside it, so sections are hard to tell apart |
| 5. Spacing | 4/4 | Every measured gap is the one of the contract; nothing leaves the window at any width |
| 6. Experience Design | 3/4 | In WebKit the first wrong field is cut at the top of the window, without its label |

**Overall: 20/24**

No blocker. Two major findings, four minor findings, three matters of taste.

---

## Top 3 Priority Fixes

1. **Show the first wrong field whole** (major, `shared/forms/use-error-lines.ts:98`) — in WebKit the user sees half a
   field and no label after "Save" — scroll the field into view after the focus, with room for its label.
2. **Make a section heading differ from a name** (major, `features/library/item-heading.module.css:6`) — with all
   sections filled the eye finds no start of a section — give the headings of level 2 a larger size. This needs a
   change of the contract.
3. **Put the text and the buttons of a row on one line** (minor, `features/library/item-card.module.css:53`) — skills
   are rows 44 px apart, and the offset makes the far buttons harder to match — `align-items: baseline`.

---

## Detailed Findings

### Pillar 1: Copywriting (4/4)

A script compared the 122 rows of the contract (118 new, 4 changed) with the translation files: 0 differences in either
language. The errors of the dates name the box of their kind and the way out. The question before the delete of a group
says "with 5 skills". The privacy page shows the new sentence. No defect.

- Taste — a summary without a label is asked about with "Delete this summary?", which does not say which. The question
  stands under its text, so this is clear to the eye. The contract chose it.

### Pillar 2: Visuals (3/4)

The order of the page, the cards, the hairlines, the empty sections and the place of each form and question are as
drawn. An empty section has no card, so a filled one stands out. At rest no button is filled with blue; an open form
has one.

- Minor — `features/library/item-card.module.css:53`. From 960 px on the middle of "Triage" is at 2880 px and the
  middle of its "Edit" at 2886 px, in both engines; it is the same for the names of all kinds. At 1280 px the buttons
  also start about 700 px to the right of a short word, and skills have no hairline between them. Smallest fix:
  `align-items: baseline` in place of `start`, so the first line of the text and the labels share one line.
- Taste — the page is long and full of buttons. The usual library has 158 buttons. It is 5,587 px high at 1200 px and
  8,886 px at 320 px in English (7,920 px in Spanish, where the four buttons of an item fit one row). In English
  "Delete" falls into a second row at 320 px for every item, not only for skills and bullets. The links to the sections
  are the way through, and they work. But there is no way back up except the browser and "Library" in the header. The
  contract accepts both; look at it again with the owner's design.

### Pillar 3: Color (3/4)

Blue stays on its five uses, red on the confirming button. The lowest contrast of a text is 5.46:1, a section link on
the page background, as the contract calculated. The app has a light look only, also when the system asks for a dark
one.

- Minor — `shared/ui/button.module.css:63-78`. With forced colors (a contrast theme of the system, as Chromium
  emulates it) "Move up" of the first item has the same text color and border as a working button. The same holds for
  "Save" while it waits. A press then does nothing, and nothing says why. Smallest fix: in
  `@media (forced-colors: active)` give `:disabled` and `[aria-disabled="true"]` the color and the border `GrayText`.
  It concerns every page since Phase 1.

### Pillar 4: Typography (3/4)

Measured sizes are 13, 15 and 32 px, weights 400 and 700, as declared. Names of 200 letters without a space, addresses
of 1,000 characters and texts of 2,000 wrap in every section.

- **Major** — `features/library/item-heading.module.css:6`. The contract wants the eye to go to the links, then to the
  headings of the sections, then to the cards. On the page "Skills", "Clinical skills", "Languages" and "Portuguese" are
  all 15 px / 700 in the same color; only the page background and 48 px of room mark a section. In Phase 4, with two
  sections, this was a matter of taste. With nine sections and up to three levels of names a user who scrolls cannot
  see where a section starts. A screen reader is told the levels and has no such trouble. Smallest fix: one more size
  for a heading of level 2, such as 20 px / 700. The code follows the contract, so "Typography" there changes first;
  this is a decision for the owner or the run. "Contacts" is a heading of level 3 and stays.

### Pillar 5: Spacing (4/4)

Measured at 1280 and 414 px, the same in both engines:

| Where | Measured |
|-------|----------|
| Page sentence to the links; links to "Profile" | 16, 32 px |
| Section heading to card; one section to the next heading | 16, 48 px |
| Name to institution; location to the formatted text | 4, 8 px |
| One skill row to the next, from 960 px | 8 px |

There was no sideways scroll and nothing outside the window in any of the 120 measured pages at rest, nor in the forms,
errors, conflicts and questions at 320 px. The links take four rows at 320 px in Spanish. No defect.

### Pillar 6: Experience Design (3/4)

Seen working in both engines, unless it says otherwise:

- **Forms of all nine kinds:** the first field has focus; an empty "Save" names each missing field; a failed save keeps
  the text and shows its message in the window; a conflict shows the saved item and the two choices; a far press and
  "Account" bring "Save" and the notice on unsaved text into the window; every message was inside the window.
- **Dates:** a start alone, the box alone, a month alone and an end before the start each give their own text.
- **Links:** each heading stops 16 px under the top, in all three windows, and has focus. The address follows. Back and
  Forward move the view and leave the focus. A changed form stays open and nothing is asked. "Library" in the header
  goes to the title. A typed section, a first load, a reload and "Try again" after a failed load end at the heading. An
  unknown name opens the page at its top. An answer that came after a link was pressed moved nothing.
- **Keyboard:** the order is the order of the page, every stop has a ring, and focus goes to the add button, the new
  name, the heading or the pressed button as the contract says. Two skills were added with Enter, word, Enter.
- **Screen reader, by the tree of the browser:** sections, headings of level 1 to 4, groups and the named navigation
  are right, and results are announced.
- **Large library:** a form is open in 0.1 to 0.2 seconds.

Findings:

- **Major** — `shared/forms/use-error-lines.ts:98`, WebKit only. After "Save" with an error in a one-line field above
  the window, the field stands at −11 to 29 px: its upper edge, its ring and its label are cut. It was the same for
  education, project, certification, own item and job, at both window sizes, with the mouse and the keyboard, still
  after 1.5 seconds. Only the error line under it says which field it is. Chromium puts the field in the middle. The
  browser seems to scroll to the line of the cursor and not to the field. Smallest fix: after `input?.focus()` call
  `input?.scrollIntoView({ block: "nearest" })`, and give `.input` in `shared/ui/text-field.module.css` a
  `scroll-margin-block` of 32 px, which leaves room for the label. Forms of other pages use the same code.
- Minor — `shared/ui/button.module.css:2`. A button that takes focus can stand exactly at the edge of the window, and
  the ring, which reaches 4 px outside it, is cut on that side. Seen with Tab at the lower edge, and at the
  upper edge after "Save mine over it", and in WebKit after "Cancel". The headings already have
  `scroll-margin-block: 4px`. Smallest fix: the same line on `.button`.
- Minor — names of buttons, `features/library/item-actions.tsx`. Each button names its item, but two items with one
  name sound the same in a list of buttons: "Edit Bullet 1" three times, "Edit Nurse" twice, and the same skill in two
  groups. Each group has a name, so a user who walks through the page hears the place. The contract chose these names.
  Smallest fix: let the name of a child end with the name of its parent, as "Add a skill Clinical skills" does.
- Taste — while a save runs every button of the page turns grey, for a moment, also for one small skill. The contract of
  Phase 4 asks for it. With 158 buttons and many skills one after another it is a visible flicker.
- Known limit, as in Phase 4 — in WebKit a pressed button takes no focus from the mouse, so after a failed delete focus
  is on the question and not on the red button.

Registry audit: skipped, the app has no `components.json`.

---

## Not looked at

- Firefox: not run in this review.
- Dark look: the app has none.
- Pictures of WebKit for 12 of the 60 pages at rest: they are too high for it. They were measured.
- Real browser zoom: a window of 640 px stands for it.
- In this review: a full list, the end of the session with a form open, another account in the same browser, the
  browser's question on reload, a gone stored item, and a move that is refused by another tab.

## Only a person can judge

1. Whether a screen reader says the announcements and the questions well.
2. A real phone with its keyboard open, and Safari itself: the WebKit here is a build for tests on Windows.
3. The pages with "Noto Sans" installed: this machine shows the fallback font.
4. The Spanish texts, read by a reader of Spanish.

---

## Files Audited

Under `src/frontend/user-app/src/`:

- `features/library/`: the CSS modules, `library-part`, `item-heading`, `item-group-card` (`.tsx`), and parts of the
  other files by search
- `shared/ui/` and `shared/formatted-text/`: the CSS modules
- `shared/forms/use-error-lines.ts`, by search
- `app/`: `global.css`, `focus-after-move.ts`
- `shared/i18n/locales/`: the English and Spanish files `library` and `legal`

Context read: `05-UI-SPEC.md`, `05-CONTEXT.md`, `04-UI-REVIEW.md`, parts of `04-UI-SPEC.md`, and the headings of the two
frontend reviews of this phase.

---

## Fixes

Made on 2027-01-02, each with a test that was seen failing first. The scores above are those of the audit.

| Finding | Severity | Commit | What was done |
|---------|----------|--------|---------------|
| The first wrong field is cut, WebKit | major | `ff454bd` | See under the table |
| A section heading looks like the names in it | major | `1d33f92` | 20 px / 700, line of 28 px, for level 2 on the library page alone. The contract says so in "Typography" |
| The text stands 6 px above its buttons | minor | `4e7bab3` | `align-items: baseline`, for names of one line and of several. The discs of the lists follow their text |
| Forced colors, unavailable buttons | minor | `823a6e1` | `GrayText` for the text and the border, also under the pointer |
| The ring is cut at the edge of the window | minor | `cbe22b0` | `scroll-margin-block: 4px` on `.button` |

**The first wrong field.** The proposal of this review was tried. It showed the field, but it also moved the page by 8 px
when the field and its label stood in the window already, because a margin of 32 px is more than the label needs. So
`use-error-lines.ts` measures the field and its label. When one of them is cut or outside, both go to the middle of the
window, where Chromium puts a field by itself, with room for the error line. Else nothing moves. It holds for a line, a
select, a formatted text and a box, in every form that uses these lines. A formatted text that is higher than the
window with its label is left where the browser shows its cursor.

These stay, by decision:

| Finding | Severity | Why it stays |
|---------|----------|--------------|
| Equal names of buttons for equal items | minor | Each button stands in a group with a name |
| The question for a summary without a label | taste | It stands under the text it asks about |
| The length of the page | taste | The links to the sections are the way through it |
| Grey buttons while a save runs | taste | The contract asks for it |
| In WebKit a pressed button takes no focus from the mouse | known limit | It is the way of that browser, as in Phase 4 |

The contrast theme was measured in Chromium alone, the only engine of the tests that can show one. Firefox does not
start on the machine of these repairs, so its run is the one of CI.
