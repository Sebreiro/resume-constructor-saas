# Phase 4 — UI Review

**Audited:** 2027-01-01, commit `a7fb6b5`
**Baseline:** `04-UI-SPEC.md` (approved design contract, with its rows added after the code review), on top of
`02-UI-SPEC.md` and `03-UI-SPEC.md`
**Screenshots:** captured in Chromium and WebKit: about 60 states, most of them in English and Spanish, at 320, 768 and
1280 px. Firefox does not start on this machine
**Interaction captures:** captured (focus, running requests, failures and refusals, driven by a script)

Method: a throwaway Playwright script started the real backend and the built app, as the browser tests do. Conflicts
and gone items came from real second changes; running and failed requests, and a full list, were made by answering the
request in the browser. Every state was also measured: sizes, colors, contrast and what stands outside the window; gaps,
focus and scroll position in chosen states. About half of the Chromium states were looked at in some widths, and a few
pictures of WebKit; the rest were only measured. Code paths below are relative to `src/frontend/user-app/src`. The
findings of the two frontend reviews and the decisions of `04-CONTEXT.md` are not repeated.

Severity: **blocker** stops a user from finishing a task; **major** is a plain defect or a visible difference from
the contract; **minor** is small, hard to reach or set by the contract itself.

---

## Pillar Scores

| Pillar | Score | Key Finding |
|--------|-------|-------------|
| 1. Copywriting | 4/4 | All 134 new and changed texts match the contract in both languages |
| 2. Visuals | 3/4 | Built as drawn; the focus ring of the page title is 1120 px wide around two words |
| 3. Color | 3/4 | Only tokens, lowest text contrast 5.63:1; with forced colors "Save" loses its shape and "Bold" its state |
| 4. Typography | 4/4 | Exactly 13 / 15 / 32 px and 400 / 700; nothing cut, no sideways scroll in any measured state |
| 5. Spacing | 3/4 | In a wide window the actions stand 206 px from the text column, where the contract says 24 px |
| 6. Experience Design | 2/4 | A failed or refused save can show nothing in the window; a long bullet opens with its cursor out of sight |

**Overall: 19/24**

No blocker. Two major findings, six minor findings, three matters of taste.

---

## Top 3 Priority Fixes

1. **Bring the result of a request into view** (major, `features/library/use-form-voice.ts:67-72`) — after Enter in a
   field the save fails or meets a conflict, and nothing in the window changes — scroll the message into view for every
   problem and for `form.changedSince`, not only for `form.finishFirst`; do the same for the delete question and a move.
2. **Show the cursor when a long bullet opens** (major, `features/library/use-item-save.ts:189-191`) — the user does
   not see where the typing goes — scroll the cursor, not the area, into view after the form takes focus.
3. **Keep "Save" in sight after `form.finishFirst` in WebKit** (minor, `features/library/use-form-voice.ts:67-72`) —
   the message says "Save it or press Cancel", and both buttons are above the window — scroll the buttons into view
   after the message.

---

## Detailed Findings

### Pillar 1: Copywriting (4/4)

A script compared the 134 rows of the contract with the translation files: 0 differences in either language. Open
messages, questions and error lines follow a change of language. Names with quotes, `{{x}}`, `<b>`, emoji and Arabic
letters are shown as typed. No defect.

### Pillar 2: Visuals (3/4)

One `h1`; no filled button at rest and one while a form or a question is open. Cards, hairlines, the order of the page,
the place of the delete question and the conflict block are as drawn. The disc of a bullet leaves with its open form.

- Minor — `shared/ui/page-title.module.css:1`. The contract says that the box of a heading that takes focus is as wide as
  its text. The headings of this page follow it (`item-heading.module.css`); the page title does not, and it takes focus
  each time the page is reached by a link. Its ring is 1120 px wide. Smallest fix: `width: fit-content;
  max-width: 100%` on `.title`. It changes every page.
- Taste — at 320 px each bullet has two rows of buttons in both languages, 80 px under a text that is often one line
  long. The contract wants the row always visible. The page of the sample library is about 3,800 px high.
- Taste — "Profile", "Contacts", "Work experience", a company and a role title look the same (15 px / 700). The contract
  chose three sizes; leave it for the owner's design.

### Pillar 3: Color (3/4)

Blue stays on its five uses and red is on the confirming button only. Lowest measured text contrast: 5.63:1 (error line
on a card). Unavailable labels have 5.67:1 and now look different from working ones. The app has a light theme only.

- Minor — `shared/ui/button.module.css:8` and `shared/formatted-text/formatted-text-field.module.css:25`. Seen with
  the browser's emulation of forced colors (a contrast theme of the system): "Save" and "Cancel" have no border and
  become plain words, and a pressed "Bold" looks like one that is not pressed. Smallest fix: `border: 1px solid
  transparent` on `.button` (the system paints it), and in `@media (forced-colors: active)` a `Highlight` border for
  the pressed toggle. The first part concerns every page since Phase 1.
- Carried over and accepted: the 1.60:1 border of fields and outlined buttons.

### Pillar 4: Typography (4/4)

Measured sizes are 13, 15 and 32 px, weights 400 and 700. A company of 200 letters without a space, an address of 1,000
characters and a bullet of 2,000 wrap inside their columns in both languages. The page was as wide as the window in
every measurement, in both engines. No defect. The machine has no "Noto Sans", so these are the line breaks of the
fallback font.

### Pillar 5: Spacing (3/4)

Measured at 1280 px, in the library at rest:

| Where | Measured |
|-------|----------|
| Title to sentence; sentence to "Profile" | 8, 32 px |
| Heading to card; card padding; label to value | 16, 16, 4 px |
| Profile card to "Contacts"; contact to hairline and from it | 24 px each |
| Contacts card to "Add a contact"; this button to "Work experience" | 16, 48 px |
| Company to description; title to dates; dates to location | 4 px each |
| Text to action row below 960 px | 8 px |
| Target size: button at rest, form button and field | 36, 40 px high |

- Minor — `features/library/item-card.module.css:54`. From 960 px on the contract puts the action column 24 px right
  of the text column. `justify-content: space-between` pushes it to the far side: the gap is 24 px at a window of
  960 px and 206 px at 1280 px (190 px for a bullet). From "Led a team of four" to its "Edit" the eye crosses more than
  600 px. What speaks for the code: the action columns of bullets and roles line up. Smallest fix that keeps this: say
  it in the contract. To follow the contract instead, remove the line; the actions of bullets then stand 16 px further
  right than the others.

### Pillar 6: Experience Design (2/4)

Seen working: loading, failed, offline and saved-but-not-read; each form, new and edit, with its field errors; running,
failed and full; `form.changedSince`; the choice after a conflict through a failed retry; gone item and gone parent; the
delete question with its failure, its changed item and the last role; moves that run, fail, are refused or reach the
end. In Chromium focus was where the contract puts it in each step that was read.

- **Major** — `features/library/use-form-voice.ts:67-72`, with `delete-question.tsx:118` and `move-problem.tsx:34`.
  Only `form.finishFirst` is scrolled into view. Every other result stands 16 px under the buttons and stays where it
  is, also below the window. Measured with the form of a role, Enter in "Role title" (focus then stays in the field):

  | Window | Engine | Message starts at | "Save mine over it" starts at |
  |--------|--------|-------------------|-------------------------------|
  | 320 by 568 | Chromium | 839 px | 1118 px |
  | 375 by 667 | WebKit | 704 px | 982 px |
  | 1280 by 720 | WebKit | 812 px | 1020 px |

  At 320 px the picture after a refused save is the same as before it: no text, no error, not even the grey "Save". A
  user may leave believing that it was saved. With "Save" pressed at the lower edge of the window the same happens at all
  three sizes, and also for a failed delete and a failed move, where the item jumps back without a visible reason. In
  larger windows, or with the form higher up, the message is visible. A screen reader hears it. Smallest fix: scroll
  the message into view (`block: "nearest"`) whenever a problem or `form.changedSince` appears, in the form, the
  question and the move, and give the contract a row for it. For a conflict, scroll the whole block when it fits.
  The pressed button then moves, but only after the answer.
- **Major** — `features/library/use-item-save.ts:189-191`. The form of a bullet opens with the cursor at the end of the
  text, and the plain `focus()` of the area does not bring that end into view. A bullet of 900 characters in a window
  of 375 by 667 px: the cursor is at 859 px, in both engines. With 2,000 characters it is out of sight at every measured
  size but one (WebKit at 1280 by 800 px, opened with the keyboard). Bullets of 400 characters were always fine.
  `focus` of the handle (`shared/formatted-text/formatted-text-editor.tsx:185-188`) scrolls the area too, and not the
  cursor. Smallest fix: let this handle scroll the selection into view with the editor's own command, and let the bullet
  form call it when it opens.
- Minor — `features/library/use-form-voice.ts:67-72`, WebKit only. With a changed profile form open, a press on "Add a
  job" far below brings the message to the upper edge of the window, and "Save" ends at −56 to −16 px: it has focus and
  is not visible. Chromium shows both. The likely cause is that the scroll of the message replaces the one of the
  focus. Smallest fix: scroll the focused button into view after the message.
- Minor — `features/library/use-library-focus.ts:79-86`, WebKit only. After the delete of a bullet far down in a role,
  focus goes to the role title, but the page does not follow: the title was 2,713 px above the window, still after three
  seconds. The next Tab scrolls up there without a warning. A plain `focus()` on the same heading does scroll, so
  something in the step of the delete stops it; the cause was not found. Smallest fix to try:
  `element.scrollIntoView({ block: "nearest" })` after `element.focus()`.
- Minor — WebKit gives a button no focus when it is pressed with the mouse, so after a failed save or a conflict
  focus is on the page and not on "Save", as the contract says. This is the habit of that browser. Smallest fix:
  name it in the contract as a limit.
- Taste — after the delete of the last of 200 bullets focus and page go to the role title, more than 10,000 px up. The
  contract chose the heading. The bullet that took the place, or "Add a bullet", would keep the user where they were.

Registry audit: skipped, the app has no `components.json`.

---

## Not looked at

- Firefox: it does not start on this machine.
- Dark look: the app has none.
- In pictures: another account in the same browser, the end of the session with a form open, the browser's question on
  reload, the text for too many attempts, a move whose job or role is gone, and the two changed paragraphs of `/privacy`.
  The code reviews and the browser tests cover part of these.
- WebKit with 200 bullets at 320 px: the page is too high for a picture there.

## Only a person can judge

1. Screen reader: whether the hidden announcements, the refused moves and the delete question are read well.
2. A real phone: a form with its keyboard open leaves less room, so the first major finding shows more often.
3. Safari on a Mac or a phone: the WebKit of this machine is a build for tests on Windows.
4. The pages with "Noto Sans" installed.
5. The Spanish texts, read by a reader of Spanish.

---

## Files Audited

Under `src/frontend/user-app/src/`:

- `features/library/`: the CSS modules, `library-screen`, `library-load`, `item-view`, `headed-item`, `item-heading`,
  `item-actions`, `item-form`, `open-form`, `form-place`, `add-item`, `profile-part`, `contact-item`, `contact-fields`,
  `role-item`, `role-fields`, `bullet-item`, `bullets-list`, `bullet-form` (`.tsx`), `use-form-voice.ts`,
  `use-library-focus.ts`, `use-leaving-guard.ts`, `use-open-part.ts`, `keep-form-in-place.ts`, and parts of
  `delete-question.tsx`, `move-problem.tsx` and `use-item-save.ts`
- `shared/formatted-text/`: `formatted-text`, `formatted-text-field`, `formatted-text-editor`, `link-part`, and the CSS
  modules
- `shared/ui/`: `button`, `form-message`, `field-error-line`, `text-link`, `page-title`, and the CSS modules of the
  fields
- `app/`: `global.css`, `root-layout.module.css`, `page-header.module.css`
- `shared/i18n/locales/`: the English and Spanish files `common`, `library` and `legal`

Context read: `04-UI-SPEC.md`, `03-UI-REVIEW.md`, the notes of the run, and the headings, the results and the fixes of
the two frontend reviews; of `04-CONTEXT.md` the lines added after the reviews.

## Fixes

- **Major, a result outside the window** — fixed in `27fd5c3`. One function (`answer-in-sight.ts`) serves the form, the
  delete question and the message of a move. While a form or a question is open, the message of a move does not scroll
  the page: what is open keeps its place, as the contract decided before.
- **Major, the cursor of a long bullet** — fixed in `05c54e3`. The form opens through the handle of the field, which
  scrolls the cursor into the window.
- **Minor, "Save" above the window after `form.finishFirst` (WebKit)** — fixed in `27fd5c3` with the first one: the
  message and "Save" come into the window together.
- **Minor, the heading after a delete far down (WebKit)** — fixed in `ca90c61`. The cause is the browser's own: it
  scrolls to a focused element only after the running step, and drops that scroll when the page gets shorter in the same
  step. So the page asks for the scroll itself.
- **Minor, contrast themes** — fixed in `f1b8b73`. A button has a transparent border, which the system paints, and a
  pressed "Bold" has a border of 3 px in the color `Highlight`. No size changed. "Link" has no pressed state.
- **Minor, the box of the page title** — fixed in `f7f80be`.
- **Minor, the place of the action column** — decided otherwise: the contract follows the code now.
- **Minor, no focus on a button pressed with the mouse in WebKit** — left: a known limit of that browser.
- **The three matters of taste** (two rows of buttons at 320 px, three equal headings, the focus after the last of many
  bullets) — left for the owner's design or as decided in the contract.
- `d9de6f9` adds a browser test for the cursor, the message of a far press and the heading, in a window of a phone.
