---
phase: 05-library-sections
part: frontend-kinds
reviewed: 2027-01-02
head: 2726ada
status: issues_found
counts: { critical: 0, warning: 1, info: 8 }
---

# Review of phase 5, part `frontend-kinds`

Everything here comes from reading the code. No test, build or program was run. Paths are relative to
`src/frontend/user-app`; `L/` stands for `src/features/library/`.

## Critical

None.

## Warnings

### W-01: A date choice made while a save runs can be lost, and the page says "Saved."

- **Severity:** warning
- **Where:** `L/education-form.tsx:50`, `L/project-form.tsx:37`, `L/own-item-form.tsx:64`,
  `L/certification-form.tsx:145`. The cause is in `L/date-fields.tsx:274-278` and `L/field-rules.ts:91-94`. The rule
  that is broken is written at `L/use-item-save.ts:58-63`.

**What goes wrong.** After a save the form asks whether the user typed on. It compares `requestOf` of the values that
were sent with `requestOf` of the values there are now (`L/use-item-send.ts:87` and `:111`). `requestOf` has to give one
more member for everything that is typed and can be in no request yet. The four forms do that for a half-typed link
(`isLinkTyped`) and not for their dates. Three changes make no difference in the request:

- a month whose year is still empty;
- the tick of "I study here now" (or the box of a project or an own item) while no start is given;
- the same box unticked while a start and no end is given. The start alone is the request both with and without the
  tick. A certification has no box, so only the first change applies to it.

**Sequence.**

1. Open a stored education entry without dates, change the location and press Enter. The form says "Saving…", and its
   fields stay open for typing, as designed.
2. Choose "June" as the start month. It is the first field of the date, so this is the normal first step.
3. The answer arrives. Both requests are equal, so `isTypedOn` is false. The form closes and says "Saved."
4. The choice is gone, and nothing told the user so.

With the third change the user unticks "I study here now" to type the end, and the form closes under the hand.

The comparison after a conflict (`L/use-item-send.ts:98`) uses the same function. There the form can end as "same" and
close in the same way.

A role is right: a month without a year gives `-06`, which is a difference.

No test covers it. The shared cases type only into a text field, and the cases for education, projects and summaries
cover only the link address.

**Smallest fix.** Add the unsent part of the dates to `requestOf` only, never to the body that is sent. For example, in
`date-fields.tsx`:

```ts
/** What the dates hold that no request can carry yet, so that it counts as a difference. */
export const unsentDatesOf = ({ goesOn, startMonth, startYear, endMonth, endYear }: DateRangeValues) => ({
  goesOn,
  startMonth: toSingleLine(startYear) === "" ? startMonth : "",
  endMonth: !goesOn && toSingleLine(endYear) === "" ? endMonth : "",
});
```

The education, project and own item forms spread it beside `isLinkTyped`. The certification form adds the month of each
date whose year is empty. `goesOn` is safe to compare with a stored item, because `dateRangeValuesOf` derives it in the
same way as a checked form has it. Add one case for a month and one for the box: hold the save, make the choice, release
the save, and expect the form with the text "What you wrote first is saved. …" and the choice still in it.

## Info

### I-01: The narrow-window test measures against the window and not against the card

- **Severity:** info
- **Where:** `e2e/library-narrow.spec.ts:154-180`

`readMisfits` reports an element only when it leaves the window. The gutter of the page (24 px) and the padding of the
card (16 px) lie between the card's content and the window edge, so a text that runs out of its card by less than about
40 px passes here. Component tests close most of this gap with `rightmostIn`: education, projects, certifications,
groups, skills, own sections and own items. I saw no such measure for a summary or for the name of a language.

**Smallest fix:** one component case each for a summary label and a language name of 200 characters, with
`rightmostIn`.

### I-02: "Focus stays" is checked at one moment, right after the answer

- **Severity:** info
- **Where:** `e2e/library-section-links.spec.ts:284-288`

`expectFocusOnHeading` and `expectAtTop` are true before the save ends. They therefore pass at once, as soon as "Saved."
is on the page. A focus move that came one drawing later would not be seen. The code does not do that today: `leaveFor`
(`L/use-item-save.ts:222-229`) decides in the same step.

**Smallest fix:** wait for two animation frames after `expectTold`, and then check.

### I-03: The watcher of the isolation test has no proof that it sees anything

- **Severity:** info
- **Where:** `e2e/library-isolation.spec.ts:66-80`, used at `:114-124`

The test expects an empty list from a `MutationObserver`. If the observer did not run, the list would be empty too. The
test does prove first that every text of the first user was on the page, and the end state is checked directly. So only
the claim "not even for a moment" stands without a control. The watcher is older than this phase.

**Smallest fix:** add one word of the second user to the watched words, and expect exactly that word.

### I-04: Names say "bullet" or "work" for what every kind uses

- **Severity:** info
- **Where:** `L/library-limits.ts:20-27` (`bulletText`, `bulletRuns`, `bulletCharacters`), `L/library-runs.ts:5`,
  `L/field-texts.ts:31` and `:128` (`bulletTooMixed`), `L/work-part.module.css` (used by ten components)

Summaries, details and descriptions use these limits, this error key and these classes. A change made "for bullets" would
change all of them.

**Smallest fix:** rename them when phase 6 moves the views, for example to `formattedText…` and `item-text.module.css`.

### I-05: The same list style stands twice

- **Severity:** info
- **Where:** `L/skills-section.module.css:1-16` and `L/bullets-list.module.css:1-16`

`.list`, `.item` and `.item:has(form)` are equal, line by line.

**Smallest fix:** keep them in one file, and leave only the narrower gap of the skills in the other.

### I-06: Two small differences between fields and lines of the same kind

- **Severity:** info
- **Where:** `L/date-fields.tsx:350-357`, `L/certification-view.tsx:42`

- The design contract asks for `autoComplete="off"` on every new field. The box of the dates has none. I know of no
  effect a user would see.
- The link line of a project has `dir="auto"` (`L/project-view.tsx:24`), and the one of a certification has not. In a
  page that reads from left to right an address that starts with `https://` looks the same.

**Smallest fix:** add both attributes.

### I-07: Three tests of `contacts-part.test.tsx` fail in WebKit

- **Severity:** info
- **Where:** `L/contacts-part.test.tsx:606`, and the two cases with a broken connection

CI runs the component tests in Chromium only, so nothing is red there. The cause is in the tests and not in the app: see
the answers below.

**Smallest fix:** allow half a pixel at line 606 (`window.innerHeight + 0.5`), as `isInSight` already allows a part of a
pixel. Record beside the two connection cases that they hold for Chromium only.

### I-08: A name can hold signs that turn the direction of text around

- **Severity:** info; the effect on the screen is not proved
- **Where:** the questions of `L/delete-question.tsx:110-112`, whose text holds the name of the item

The app and the server both accept direction signs such as U+202E in a name. In the item itself `dir="auto"` keeps them
inside their own element. In the question before a delete the name stands inside the sentence, so such a sign could turn
the rest of the sentence around. Only the owner of the library sees it, and only with text they entered themselves.

**Smallest fix, if wanted:** put the name between U+2068 and U+2069 when the sentence is made. This also helps with
ordinary Arabic or Hebrew names.

## Questions of the builders, answered

1. **`optionalMember` is private, so some forms leave out empty members by themselves.** Settled: it is exported since
   f59b1b9, and the certification form and the others use it.
2. **The views use `work-part.module.css`, which is named after the jobs.** Only the name is wrong (I-04). Rename it in
   phase 6, and move `DatedTextLines` into a file of its own then, so that a view does not load the text field.
3. **A level newer than the app makes the whole library fail to load. Is that right?** Yes, for now. The app and the API
   are released together, so only a tab that stayed open during a release can meet it, and a reload cures it. A partly
   read library would be worse, because a later save could work on a list with holes. The guard in
   `L/language-view.tsx:21` costs nothing, has a test, and can stay. A new contact kind behaves in the same way.
4. **Three shared cases expect focus on a button that was pressed with the pointer, which Safari does not give.** Settled
   in the tests: since 35d0a62 they press with the keyboard (`pressSaveByKey` in `L/item-form-cases.tsx`, `{Tab}{Enter}`
   in `L/section-cases.tsx`). A user of Safari should lose nothing after a delete that fails: the question stays, it can
   hold focus itself (`tabIndex={-1}`), and the next Tab goes on from there. I read that and did not run it.
5. **Three tests of `contacts-part.test.tsx` fail in WebKit.** No fault of the product. Two come from the service worker
   of the mock, which the app does not have: WebKit reports its broken connection with other words. The third is a
   sixteenth of a pixel (500.0625 in a window of 500). See I-07.
6. **`leaveFor` keeps focus where the user went while a save ran, and no test proves it for a save.** The browser test at
   `e2e/library-section-links.spec.ts:272-289` now proves the first half, with the limit of I-02. I found no case in my
   part for the second half, where focus is on a waiting button and goes to the saved item. The reviewer of the general
   form decides on that one.
7. **Import lists in groups because of the duplication check.** This is already row 171 of the questions for the owner.
   I add nothing to it.
8. **Not in my part:** the one-pixel tolerance of `noteScroll`, a cheaper way to make all buttons wait, and the write
   into the cache after a sign-out. The reviewer of the general form, the page and `src/api` has them.

## Checked and found right

- **Forms against the design contract.** Fields, order, labels, hints, required marks, widths and first focus of all nine
  new forms. A summary opens in its text, and every other form in its first input. Enter in the text saves. The level
  select has "Choose a level" first and then the seven levels in order.
- **Dates.** All rows of the rule table: a month without a year, a start without an end, the box without a start, an end
  before the start, years outside 1900 to 2100, and an expiry before the issue. Both texts about the box quote the same
  key as the box itself. The box hides the end and gives it back.
- **App check and server check.** Lines (white space, refused characters, 200, 300 and 50), dates, formatted text
  (2,000, 80, 4,000 and 1,000), missing values, and `https://` before an address agree for every field. I did not prove
  that both sides read unusual host names alike. When they do not, the server refuses, and its text stands at the field.
- **Stored item into the form and out.** With and without dates, with a start or an end alone, without a month, without a
  link, and with null members. "Save" without a change closes the form and sends nothing.
- **Hostile text.** Only http and https addresses become links, and `mailto` inside texts. Every other address is plain
  text. Links carry `rel="noopener noreferrer"`. No text is read as HTML. Names and texts break anywhere and have
  `dir="auto"`.
- **English and Spanish texts.** Meaning, plurals, gender, months and levels. `locales.test.ts` holds both languages to
  the same list of 249 keys and refuses a tag or a nested text.
- **Privacy text.** It names every kind that is stored. The version `2027-01-draft-2` is the same in the app, in the
  server settings and in the tests, and `legal-screens.test.tsx` checks each fact in both languages.
- **Clean-up commits f59b1b9 and 88f5bb9.** No form lost a hint, a required mark, an autocomplete value or an error line.
  The name of the profile keeps `autocomplete="name"`. `rightmostIn` is endless when there is nothing to measure, and the
  Spanish width case of the contacts now measures an item it has found.
- **Browser specs.** The specs of the sections read the items again after a reload. The keyboard specs check each stop,
  the focus ring, the stored text and that no pointer was used. The narrow spec does not measure before the text field is
  there: the page waits for the code of the editor (`L/library-screen.tsx:134-142`), so an open form has its text at
  once. The moved helpers of `library-two-tabs.spec.ts` are unchanged, and its new case for a skill of a deleted group
  proves that the typed text stays.
- **Component tests of the kinds.** Each kind runs the shared cases for its form and its list, and has its own cases for
  each error of the server. Their weak point is W-01: none of them changes a date while a save runs.

## Fixes

- **W-01:** fixed in `cc780a4`. The forms compare the box and a month without its year, and never send them. Cases for
  each date of the four kinds stand in `use-item-send.test.tsx`.
- **I-01:** two cases in `26eddbb`. `rightmostIn` measures boxes and not a text that runs out of its box, so each case also
  looks at the width of the page, as the cases of the other kinds do.
- **I-02:** fixed in `26eddbb`: the check waits for two drawings.
- **I-03:** fixed in `26eddbb`: the watcher also has to see a text of the second user.
- **I-04:** left. The names change when Phase 8 moves these files; the style file has its new name in `d69ab76`.
- **I-05:** fixed in `d69ab76`.
- **I-06:** fixed in `bb3c1be`.
- **I-07:** fixed in `9a4235c`. The whole suite had 181 failures in WebKit and not three. The library has none now. The 54
  that are left, of the account pages, the sign-up and the header, are explained at `COMPONENT_BROWSER` in
  `vitest.config.ts`.
- **I-08:** left. It is decided once for all names in sentences, in Phase 6.
